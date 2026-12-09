using System;
using WastelandDefense.Data;

namespace WastelandDefense.Combat
{
    public static class DamageResolver
    {
        public static float Resolve(float damage, string type, EnemyEntry enemy)
        {
            float resistance = type == "Ballistic" ? enemy.ballistic : type == "Energy" ? enemy.energy : type == "Explosive" ? enemy.explosive : 1f;
            return Math.Max(1f, damage * resistance);
        }
    }

    // Simulation state is separate from rendering so combat can be tested without a scene.
    public sealed class MegatonSimulation
    {
        public sealed class Enemy
        {
            public EnemyEntry definition;
            public float health, progress, attackTimer, slowTimer, slowMultiplier = 1f;
            public int lane;
            public bool active;
        }
        public sealed class Pad
        {
            public readonly float[] coverage;
            public TowerEntry tower;
            public int tier;
            public float fireTimer, guardHealth, guardRespawn, guardAttackTimer;
            public int engaged;
            public int engagedLane = -1;
            public int PrimaryLane { get; }
            public int UpgradeCost => tower == null ? 0 : tower.cost * tier;
            public int SellRefund => tower == null ? 0 : tower.cost * (1 + (tier >= 2 ? 1 : 0) + (tier >= 3 ? 2 : 0)) / 2;
            public Pad(float[] coverage)
            {
                this.coverage = coverage;
                PrimaryLane = Array.FindIndex(coverage, center => center >= 0);
            }

            public bool Covers(Enemy enemy, float radius) =>
                enemy.lane < coverage.Length && coverage[enemy.lane] >= 0 &&
                Math.Abs(enemy.progress - coverage[enemy.lane]) <= radius;
        }
        public enum FeedbackKind { TowerHit, GuardHit, GuardDamaged, Breach }
        public readonly struct Feedback
        {
            public readonly FeedbackKind Kind;
            public readonly Pad Source;
            public readonly Enemy Target;
            public readonly float Amount;
            public readonly bool Fatal;

            public Feedback(FeedbackKind kind, Pad source, Enemy target, float amount, bool fatal)
            {
                Kind = kind;
                Source = source;
                Target = target;
                Amount = amount;
                Fatal = fatal;
            }
        }
        public enum Outcome { Playing, Victory, Defeat }
        public const float LaneLength = 11.5f;
        public event Action<Feedback> CombatFeedback;
        public readonly Enemy[] enemies;
        public readonly Pad[] pads;
        public int Caps { get; private set; }
        public int Lives { get; private set; }
        public int Wave { get; private set; }
        public Outcome Result { get; private set; }
        public bool WaveActive { get; private set; }
        public int ClosedLane { get; private set; } = -1;
        public string NextClosure => Wave < map.waves.Length ? map.waves[Wave].closedLane : null;
        private readonly MapDefinition map;
        private readonly EnemyCatalog catalog;
        private int spawnGroup, spawnedInGroup;
        private float spawnTimer;
        public MegatonSimulation(MapDefinition map, EnemyCatalog catalog, int capacity = 128)
        {
            this.map = map; this.catalog = catalog; Caps = map.startingCaps; Lives = map.lives;
            enemies = new Enemy[capacity]; for (int i=0; i<capacity; i++) enemies[i] = new Enemy();
            pads = map.foundations == null
                ? Array.ConvertAll(new[] { 1.8f, 3.8f, 5.8f, 7.8f, 9.8f }, center => new Pad(new[] { center }))
                : Array.ConvertAll(map.foundations, foundation => new Pad(foundation.coverage));
        }
        public float RouteLength(int lane) => map.lanes == null ? LaneLength : map.lanes[lane].length;

        public bool Build(int index, TowerEntry tower)
        {
            if (index < 0 || index >= pads.Length || tower == null || pads[index].tower != null || Caps < tower.cost || Result != Outcome.Playing) return false;
            Caps -= tower.cost; var pad=pads[index]; pad.tower=tower; pad.tier=1; pad.guardHealth=150; return true;
        }
        public bool Upgrade(int index)
        {
            if (index < 0 || index >= pads.Length) return false;
            var p=pads[index]; if (p.tower == null || p.tier >= 2 || Result != Outcome.Playing) return false;
            int cost=p.UpgradeCost; if (Caps < cost) return false;
            Caps-=cost; p.tier++; if (p.guardRespawn<=0) p.guardHealth=150*p.tier; return true;
        }
        public bool Sell(int index)
        {
            if (index < 0 || index >= pads.Length) return false;
            var p=pads[index]; if (p.tower == null || Result != Outcome.Playing) return false;
            Caps+=p.SellRefund;
            p.tower=null; p.tier=0; p.fireTimer=0; p.guardRespawn=0; p.guardAttackTimer=0;
            p.guardHealth=0; p.engaged=0; p.engagedLane=-1; return true;
        }
        public bool StartWave()
        {
            if (WaveActive || Wave >= map.waves.Length || Result != Outcome.Playing) return false;
            string closure = NextClosure;
            ClosedLane = string.IsNullOrEmpty(closure) ? -1 : Array.FindIndex(map.lanes, lane => lane.name == closure);
            Wave++; WaveActive=true; spawnGroup=0; spawnedInGroup=0; spawnTimer=0; return true;
        }
        public void Step(float dt)
        {
            if (Result != Outcome.Playing || dt<=0) return;
            if (WaveActive) Spawn(dt);
            for (int p=0; p<pads.Length; p++)
            {
                var pad=pads[p]; if (pad.tower==null) continue;
                pad.engaged=0; pad.engagedLane=-1; pad.guardAttackTimer-=dt;
                if (pad.guardRespawn>0) { pad.guardRespawn-=dt; if (pad.guardRespawn<=0) pad.guardHealth=150*pad.tier; }
                pad.fireTimer-=dt;
                if (pad.tower.id=="tower_guard_post" || pad.fireTimer>0) continue;
                Enemy target = null;
                float nearestExit = float.PositiveInfinity;
                foreach (var enemy in enemies)
                {
                    if (!enemy.active || !pad.Covers(enemy, pad.tower.range)) continue;
                    float remaining = RouteLength(enemy.lane) - enemy.progress;
                    if (remaining >= nearestExit) continue;
                    target = enemy;
                    nearestExit = remaining;
                }
                if (target!=null)
                {
                    if (pad.tower.splashRadius > 0)
                    {
                        float splash = pad.tower.splashRadius;
                        foreach (var enemy in enemies)
                            if (enemy.active && enemy.lane == target.lane && Math.Abs(enemy.progress - target.progress) <= splash)
                                Hit(pad, enemy, pad.tower.damage * pad.tier, pad.tower.damageType, FeedbackKind.TowerHit);
                    }
                    else
                        Hit(pad, target, pad.tower.damage * pad.tier, pad.tower.damageType, FeedbackKind.TowerHit);
                    if (pad.tower.slowPercent > 0 && target.active)
                    {
                        target.slowMultiplier = Math.Min(target.slowTimer > 0 ? target.slowMultiplier : 1f,
                            1f - Math.Min(.9f, pad.tower.slowPercent));
                        target.slowTimer = Math.Max(target.slowTimer, pad.tower.slowDuration);
                    }
                    pad.fireTimer=pad.tower.cooldown;
                }
            }
            for (int i=0;i<enemies.Length;i++)
            {
                var e=enemies[i]; if (!e.active) continue;
                float slowedTime = Math.Min(e.slowTimer, dt);
                float movementTime = dt - slowedTime + slowedTime * e.slowMultiplier;
                e.slowTimer = Math.Max(0, e.slowTimer - dt);
                if (e.slowTimer == 0) e.slowMultiplier = 1f;
                Pad guard=null;
                for (int p=0;p<pads.Length;p++) { var pad=pads[p]; if (pad.tower!=null && pad.tower.id=="tower_guard_post" && pad.guardHealth>0 && pad.engaged<2 && pad.Covers(e, .3f)) { guard=pad; break; } }
                if (guard!=null)
                {
                    guard.engaged++; guard.engagedLane=e.lane; e.attackTimer-=dt;
                    if (e.attackTimer<=0)
                    {
                        guard.guardHealth-=e.definition.meleeDamage;
                        e.attackTimer=1f;
                        CombatFeedback?.Invoke(new Feedback(FeedbackKind.GuardDamaged, guard, e, e.definition.meleeDamage, guard.guardHealth<=0));
                    }
                    if (guard.guardHealth>0 && guard.guardAttackTimer<=0) { Hit(guard, e, 24*guard.tier, "Ballistic", FeedbackKind.GuardHit); guard.guardAttackTimer=1f; }
                    if (guard.guardHealth<=0) guard.guardRespawn=8;
                }
                else
                {
                    e.progress += e.definition.speed * movementTime;
                }
                if (e.active && e.progress>=RouteLength(e.lane))
                {
                    e.active=false;
                    var loss=Math.Max(1, e.definition.leakDamage);
                    Lives-=loss;
                    CombatFeedback?.Invoke(new Feedback(FeedbackKind.Breach, null, e, loss, Lives<=0));
                    if (Lives<=0) { Lives=0; Result=Outcome.Defeat; return; }
                }
            }
            if (WaveActive && spawnGroup>=map.waves[Wave-1].spawns.Length)
            {
                bool any=false; for (int i=0;i<enemies.Length;i++) if (enemies[i].active) { any=true; break; }
                if (!any) { WaveActive=false; ClosedLane=-1; if (Wave==map.waves.Length) Result=Outcome.Victory; }
            }
        }
        private void Spawn(float dt)
        {
            var groups=map.waves[Wave-1].spawns; if (spawnGroup>=groups.Length) return;
            spawnTimer-=dt; if (spawnTimer>0) return;
            Enemy slot=null; for (int i=0;i<enemies.Length;i++) if (!enemies[i].active) { slot=enemies[i]; break; }
            if (slot==null) return;
            var group=groups[spawnGroup]; EnemyEntry def=null;
            for (int i=0;i<catalog.enemies.Length;i++) if (catalog.enemies[i].id==group.enemyId) { def=catalog.enemies[i]; break; }
            if (def==null) throw new InvalidOperationException("Unknown enemy: "+group.enemyId);
            slot.definition=def; slot.health=def.maxHealth; slot.progress=0; slot.attackTimer=0; slot.slowTimer=0; slot.slowMultiplier=1f; slot.lane=group.lane; slot.active=true;
            spawnedInGroup++; if (spawnedInGroup>=group.count) { spawnGroup++; spawnedInGroup=0; } spawnTimer=.8f;
        }
        private void Hit(Pad source, Enemy e, float damage, string type, FeedbackKind kind)
        {
            float amount=DamageResolver.Resolve(damage,type,e.definition);
            e.health-=amount;
            if (e.health<=0) { e.active=false; Caps+=e.definition.bounty; }
            CombatFeedback?.Invoke(new Feedback(kind, source, e, amount, !e.active));
        }
    }
}
