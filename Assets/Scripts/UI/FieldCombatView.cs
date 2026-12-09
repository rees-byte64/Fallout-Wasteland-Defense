using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using WastelandDefense.Combat;
using WastelandDefense.Data;

namespace WastelandDefense.UI
{
    internal sealed class FieldCombatView : IDisposable
    {
        private sealed class Actor
        {
            public readonly RectTransform root;
            public readonly Image shadow, body, health, healthTrack;
            public readonly Text tier;
            public readonly int sortOrder;
            public float pose, kick;
            public float previousProgress = -1, drawnProgress;
            public int facing = 1;

            public Actor(RectTransform parent, string name, bool builtTower = false)
            {
                sortOrder = parent.childCount;
                root = FieldUi.Child(parent, name);
                FieldUi.Place(root, .5f, .5f, 0, 0);
                shadow = FieldUi.Image(root, "Ground shadow", new Color(0, 0, 0, .38f));
                shadow.sprite = ShadowSprite();
                var bodyRect = FieldUi.Child(root, "Sprite");
                body = builtTower ? bodyRect.gameObject.AddComponent<Image>() : bodyRect.gameObject.AddComponent<FieldCutout>();
                body.raycastTarget = false;
                body.rectTransform.pivot = new Vector2(.5f, .05f);
                if (builtTower)
                {
                    tier = FieldUi.Label(root, "Tier", "", 14, FieldUi.Paper);
                    var edge = tier.gameObject.AddComponent<Outline>();
                    edge.effectColor = FieldUi.Coal;
                    edge.effectDistance = new Vector2(2, -2);
                }
                else
                {
                    healthTrack = FieldUi.Image(root, "Health track", new Color(.12f, .09f, .06f, .9f));
                    health = FieldUi.Image(healthTrack.rectTransform, "Health", FieldUi.Alert);
                }
                root.gameObject.SetActive(false);
            }

            public void Place(Vector2 location, Sprite sprite, float height, float scale)
            {
                float width = height * sprite.rect.width / sprite.rect.height;
                FieldUi.Place(root, location.x, location.y, 0, 0);
                if (body.sprite != sprite)
                    body.sprite = sprite;
                FieldUi.Place(body.rectTransform, .5f, .5f, width, height);
                FieldUi.Place(shadow.rectTransform, .5f, .5f, width * .82f, 13 * scale);
                if (healthTrack != null)
                    FieldUi.Place(healthTrack.rectTransform, .5f, .5f, 30 * scale, 5 * scale, 0, height + 6 * scale);
                if (tier != null)
                    FieldUi.Place(tier.rectTransform, .5f, .5f, 29, 21, width * .52f, 2);
            }

            public void SetHealth(float ratio, bool visible)
            {
                Toggle(healthTrack.gameObject, visible);
                var fill = health.rectTransform;
                fill.anchorMax = new Vector2(Mathf.Clamp01(ratio), 1);
                fill.offsetMax = new Vector2(-1, -1);
                fill.offsetMin = Vector2.one;
            }
        }

        private sealed class Pulse
        {
            public readonly FieldStreak stroke;
            public readonly Text text;
            public readonly Image fallen;
            public float time, duration;
            public Vector2 location;
            public bool hasFallen;
            public bool hasText => text.gameObject.activeSelf;

            public Pulse(RectTransform parent)
            {
                stroke = FieldUi.Child(parent, "Impact").gameObject.AddComponent<FieldStreak>();
                stroke.raycastTarget = false;
                text = FieldUi.Label(parent, "Hit amount", "", 21, FieldUi.Alert);
                var outline = text.gameObject.AddComponent<Outline>();
                outline.effectColor = new Color(.18f, .07f, .04f, .95f);
                outline.effectDistance = new Vector2(1.7f, -1.7f);
                fallen = FieldUi.Image(parent, "Defeated enemy", Color.white);
                fallen.rectTransform.pivot = new Vector2(.5f, .05f);
                Hide();
            }

            public void Hide()
            {
                Toggle(stroke.gameObject, false);
                Toggle(text.gameObject, false);
                Toggle(fallen.gameObject, false);
                hasFallen = false;
            }
        }

        private static Sprite shadow;
        private readonly MegatonSimulation sim;
        private readonly FieldArt art;
        private readonly RectTransform board;
        private readonly MissionBoard geometry;
        private readonly FieldPlate closedGate;
        private readonly Text closedCaption;
        private int selectedPad = -1, shownClosure = -1;
        private readonly FieldMarks marks;
        private readonly Actor[] enemies, towers, guards;
        private readonly Image[] pads;
        private readonly Text[] padSigns;
        private readonly Button[] pickers;
        private readonly Pulse[] pulses = new Pulse[32];
        private readonly string[] damageLabels = new string[300];
        private readonly List<Actor> ordered;
        private readonly int[] displayedTier;
        private readonly RectTransform actors;
        private int pulseCursor;

        public FieldCombatView(RectTransform parent, FieldArt art, MapDefinition map, MegatonSimulation sim, Action<int> select)
        {
            this.art = art;
            this.sim = sim;
            geometry = new MissionBoard(map);
            var picture = FieldUi.Picture(parent, "Battlefield Art", art.Board, AspectRatioFitter.AspectMode.FitInParent);
            picture.uvRect = geometry.Crop;
            picture.GetComponent<AspectRatioFitter>().aspectRatio /= geometry.Crop.height;
            board = picture.rectTransform;
            board.gameObject.AddComponent<RectMask2D>();
            marks = FieldUi.Child(board, "Lane coverage").gameObject.AddComponent<FieldMarks>();
            marks.raycastTarget = false;
            closedGate = FieldUi.Plate(board, "Closed Route Barrier", new Color32(103, 49, 32, 255));
            closedCaption = FieldUi.Label(closedGate.rectTransform, "Closure Sign", "", 13, FieldUi.Paper);
            closedGate.gameObject.SetActive(false);
            pads = new Image[sim.pads.Length];
            padSigns = new Text[pads.Length];
            for (int i = 0; i < pads.Length; i++)
            {
                pads[i] = FieldUi.Image(board, "Foundation " + (i + 1), Color.white, art.Get("build_pad"));
                padSigns[i] = FieldUi.Label(pads[i].rectTransform, "Build marker", "+", 24, FieldUi.Brass);
                var outline = padSigns[i].gameObject.AddComponent<Outline>();
                outline.effectColor = FieldUi.Coal;
            }

            actors = FieldUi.Child(board, "Battlefield actors");
            actors.gameObject.AddComponent<Canvas>();
            enemies = new Actor[sim.enemies.Length];
            towers = new Actor[sim.pads.Length];
            guards = new Actor[sim.pads.Length];
            displayedTier = new int[towers.Length];
            ordered = new List<Actor>(enemies.Length + towers.Length + guards.Length);
            for (int i = 0; i < towers.Length; i++)
            {
                towers[i] = new Actor(actors, "Tower " + (i + 1), true);
                guards[i] = new Actor(actors, "Sentry " + (i + 1));
            }
            for (int i = 0; i < enemies.Length; i++)
                enemies[i] = new Actor(actors, "Enemy " + i);

            var effects = FieldUi.Child(board, "Combat effects");
            effects.gameObject.AddComponent<Canvas>();
            for (int i = 0; i < pulses.Length; i++)
                pulses[i] = new Pulse(effects);
            for (int i = 0; i < damageLabels.Length; i++)
                damageLabels[i] = "−" + i;

            pickers = new Button[pads.Length];
            var pickerRects = new RectTransform[pads.Length];
            for (int i = 0; i < pickers.Length; i++)
            {
                int index = i;
                var target = FieldUi.Image(board, "Build Pad " + (i + 1), Color.clear);
                target.raycastTarget = true;
                var button = target.gameObject.AddComponent<Button>();
                var navigation = button.navigation;
                navigation.mode = Navigation.Mode.None;
                button.navigation = navigation;
                button.transition = Selectable.Transition.None;
                button.targetGraphic = target;
                button.onClick.AddListener(() => select(index));
                pickers[i] = button;
                pickerRects[i] = target.rectTransform;
                var filter = target.gameObject.AddComponent<PadRaycastFilter>();
                filter.Targets = pickerRects;
                filter.Index = i;
            }
            sim.CombatFeedback += OnFeedback;
        }

        public void Dispose() => sim.CombatFeedback -= OnFeedback;

        public void Select(int selected)
        {
            selectedPad = selected;
            var tower = selected < 0 ? null : sim.pads[selected].tower;
            float halfRange = tower == null ? 0 : tower.id == "tower_guard_post" ? .3f : tower.range;
            marks.SetSelection(geometry, selected, halfRange, sim.ClosedLane);
        }

        public void Draw(float delta)
        {
            float scale = Mathf.Max(.01f, board.rect.width / 600);
            ordered.Clear();
            int closure = sim.ClosedLane;
            if (shownClosure != closure)
            {
                shownClosure = closure;
                Toggle(closedGate.gameObject, closure >= 0);
                if (closure >= 0)
                    closedCaption.text = geometry.Map.lanes[closure].name.ToUpperInvariant() + " CLOSED";
                Select(selectedPad);
            }
            if (closure >= 0)
            {
                var gate = geometry.OnLane(closure, sim.RouteLength(closure) * .19f);
                FieldUi.Place(closedGate.rectTransform, gate.x, gate.y, 143 * scale, 30 * scale);
            }
            for (int i = 0; i < towers.Length; i++)
            {
                var pad = sim.pads[i];
                var anchor = geometry.Pads[i];
                FieldUi.Place(pads[i].rectTransform, anchor.x, anchor.y, 78 * scale, 56 * scale, 0, 6 * scale);
                var hitSize = Mathf.Max(88, 82 * scale);
                FieldUi.Place((RectTransform)pickers[i].transform, anchor.x, anchor.y, hitSize, hitSize, 0, 15 * scale);
                var tower = towers[i];
                Toggle(padSigns[i].gameObject, pad.tower == null);
                Toggle(tower.root.gameObject, pad.tower != null);
                if (pad.tower == null)
                {
                    displayedTier[i] = 0;
                    tower.kick = 0;
                    Toggle(guards[i].root.gameObject, false);
                    continue;
                }

                var sprite = art.Tower(pad.tower.assetId, pad.tier);
                float height = (pad.tower.id == "tower_guard_post" ? 84 : 104) * scale;
                tower.Place(anchor, sprite, height + (pad.tier - 1) * 7 * scale, scale);
                tower.body.color = pad.tower.slowPercent > 0 ? new Color(.65f, .94f, 1f) :
                    pad.tower.splashRadius > 0 ? new Color(1f, .76f, .52f) : Color.white;
                if (displayedTier[i] != pad.tier)
                {
                    displayedTier[i] = pad.tier;
                    tower.tier.text = pad.tier == 1 ? "I" : "II";
                    tower.tier.color = pad.tier == 1 ? FieldUi.Muted : FieldUi.Acid;
                }
                tower.kick = Mathf.MoveTowards(tower.kick, 0, delta * 6);
                tower.body.rectTransform.localRotation = Quaternion.Euler(0, 0, tower.kick * 5);
                ordered.Add(tower);

                var guard = guards[i];
                bool guardReady = pad.tower.id == "tower_guard_post" && pad.guardHealth > 0;
                Toggle(guard.root.gameObject, guardReady);
                if (!guardReady)
                    continue;

                int guardLane = pad.engagedLane >= 0 ? pad.engagedLane : pad.PrimaryLane;
                Vector2 choke = geometry.OnLane(guardLane, pad.coverage[guardLane]);
                Vector2 location = Vector2.Lerp(choke, anchor, pad.engaged > 0 ? .10f : .42f);
                guard.Place(location, art.Get("sentry"), 47 * scale, scale);
                guard.kick = Mathf.MoveTowards(guard.kick, 0, delta * 6);
                guard.body.rectTransform.localRotation = Quaternion.Euler(0, 0, guard.kick * 9);
                guard.body.rectTransform.localScale = new Vector3(anchor.x > choke.x ? -1 : 1, 1, 1);
                guard.SetHealth(pad.guardHealth / (150 * pad.tier), pad.engaged > 0);
                ordered.Add(guard);
            }

            for (int i = 0; i < enemies.Length; i++)
            {
                var e = sim.enemies[i];
                var actor = enemies[i];
                Toggle(actor.root.gameObject, e.active);
                if (!e.active)
                {
                    actor.previousProgress = -1;
                    actor.kick = 0;
                    continue;
                }

                bool fresh = actor.previousProgress < 0 || e.progress < actor.previousProgress;
                if (fresh)
                    actor.drawnProgress = e.progress;
                bool moving = e.progress > actor.drawnProgress + .0001f || e.attackTimer <= 0;
                actor.drawnProgress = Mathf.MoveTowards(actor.drawnProgress, e.progress, delta * e.definition.speed * 1.2f);
                var point = geometry.OnLane(e.lane, actor.drawnProgress);
                var tangent = geometry.OnLane(e.lane, actor.drawnProgress + .08f) - geometry.OnLane(e.lane, actor.drawnProgress - .08f);
                float side = (i % 3 - 1) * .012f;
                point += new Vector2(side, 0);
                if (fresh)
                {
                    actor.pose = i * 1.93f;
                    actor.facing = 1;
                }
                if (Mathf.Abs(tangent.x) > .002f)
                    actor.facing = tangent.x < 0 ? -1 : 1;
                actor.pose += delta * (moving ? 14f : 4f);
                actor.previousProgress = e.progress;

                float height = EnemyHeight(e) * scale;
                actor.Place(point, art.Get(e.definition.assetId), height, scale);
                var body = actor.body.rectTransform;
                actor.kick = Mathf.MoveTowards(actor.kick, 0, delta * 5);
                float stride = Mathf.Sin(actor.pose);
                float lift = moving ? Mathf.Abs(stride) * 3 : 0;
                body.anchoredPosition = new Vector2(actor.kick * actor.facing * 4, lift * scale);
                body.localScale = new Vector3(actor.facing * (1 + .025f * stride), 1 - .027f * stride, 1);
                body.localRotation = Quaternion.Euler(0, 0, (stride * (moving ? 3 : 1) + actor.kick * 8) * actor.facing);
                ((FieldCutout)actor.body).SetStride(moving ? stride : 0);
                var (baseTint, _) = EnemyVisual(e.definition.id);
                var enemyTint = e.slowTimer > 0 ? Color.Lerp(baseTint, new Color(.55f, .86f, 1f), .75f) : baseTint;
                actor.body.color = Color.Lerp(enemyTint, new Color(1, .62f, .48f), actor.kick * .55f);
                actor.SetHealth(e.health / e.definition.maxHealth, e.health < e.definition.maxHealth || e.definition.boss);
                ordered.Add(actor);
            }

            ordered.Sort(CompareDepth);
            for (int i = 0; i < ordered.Count; i++)
            {
                if (ordered[i].root.GetSiblingIndex() == actors.childCount - ordered.Count + i)
                    continue;
                foreach (var actor in ordered)
                    actor.root.SetAsLastSibling();
                break;
            }

            foreach (var pulse in pulses)
            {
                if (pulse.time <= 0)
                    continue;
                pulse.time -= delta;
                float remaining = Mathf.Clamp01(pulse.time / pulse.duration);
                if (remaining == 0)
                {
                    pulse.Hide();
                    continue;
                }
                Toggle(pulse.stroke.gameObject, remaining > .62f);
                if (pulse.hasText)
                {
                    FieldUi.Place(pulse.text.rectTransform, pulse.location.x, pulse.location.y, 170, 24,
                        0, (60 - 27 * remaining) * scale);
                    var tint = pulse.text.color;
                    tint.a = Mathf.Min(1, remaining * 2);
                    pulse.text.color = tint;
                }
                if (pulse.hasFallen)
                {
                    pulse.fallen.color = new Color(.78f, .70f, .62f, remaining);
                    pulse.fallen.rectTransform.localRotation = Quaternion.Euler(0, 0, Mathf.Lerp(72, 9, remaining));
                }
            }
        }

        private void OnFeedback(MegatonSimulation.Feedback hit)
        {
            var pulse = pulses[pulseCursor];
            pulseCursor = (pulseCursor + 1) % pulses.Length;
            pulse.Hide();
            pulse.duration = pulse.time = hit.Kind == MegatonSimulation.FeedbackKind.Breach ? .85f : .44f;
            var target = geometry.OnLane(hit.Target.lane, hit.Target.progress);
            int index = Array.IndexOf(sim.enemies, hit.Target);
            target.x += (index % 3 - 1) * .012f;
            float scale = Mathf.Max(.01f, board.rect.width / 600);
            float bodyOffset = EnemyHeight(hit.Target) * .48f / 600 * board.rect.width / Mathf.Max(board.rect.height, 1);
            bool breach = hit.Kind == MegatonSimulation.FeedbackKind.Breach;
            bool guardDamage = hit.Kind == MegatonSimulation.FeedbackKind.GuardDamaged;
            bool energy = hit.Source?.tower?.damageType == "Energy";
            Vector2 start = target + new Vector2(0, bodyOffset);
            Vector2 end = start;

            if (hit.Source != null)
            {
                int padIndex = Array.IndexOf(sim.pads, hit.Source);
                if (hit.Kind == MegatonSimulation.FeedbackKind.TowerHit)
                {
                    float mountHeight = (hit.Source.tier == 2 ? 86 : 80) * scale;
                    start = geometry.Pads[padIndex] + new Vector2(0, mountHeight / Mathf.Max(board.rect.height, 1));
                    towers[padIndex].kick = 1;
                }
                else
                {
                    var choke = geometry.OnLane(hit.Target.lane, hit.Source.coverage[hit.Target.lane]);
                    var sentry = Vector2.Lerp(choke, geometry.Pads[padIndex], .10f);
                    start = sentry + new Vector2(0, 19 * scale / Mathf.Max(board.rect.height, 1));
                    guards[padIndex].kick = 1;
                    if (guardDamage)
                        (start, end) = (end, start);
                }
            }

            pulse.location = end;
            var beamTint = energy && hit.Source.tier == 2 ? FieldUi.Acid : new Color(.57f, 1f, .93f);
            pulse.stroke.Set(start, end, breach ? FieldUi.Alert : energy ? beamTint : FieldUi.Brass, energy, breach);
            Toggle(pulse.stroke.gameObject, true);
            Toggle(pulse.text.gameObject, true);
            pulse.text.color = breach ? FieldUi.Alert : energy ? Color.Lerp(beamTint, Color.white, .3f) : FieldUi.Brass;
            pulse.text.text = breach ? "GATE BREACH" : damageLabels[Mathf.Clamp(Mathf.RoundToInt(hit.Amount), 1, damageLabels.Length - 1)];
            if (!guardDamage && !breach)
                enemies[index].kick = 1;

            if (hit.Fatal && !guardDamage && !breach)
            {
                var sprite = art.Get(hit.Target.definition.assetId);
                var height = EnemyHeight(hit.Target) * scale;
                pulse.fallen.sprite = sprite;
                FieldUi.Place(pulse.fallen.rectTransform, target.x, target.y, height * sprite.rect.width / sprite.rect.height, height);
                pulse.hasFallen = true;
                Toggle(pulse.fallen.gameObject, true);
            }
        }

        private static int CompareDepth(Actor a, Actor b)
        {
            int byLine = b.root.anchorMin.y.CompareTo(a.root.anchorMin.y);
            return byLine != 0 ? byLine : a.sortOrder.CompareTo(b.sortOrder);
        }

        private static float EnemyHeight(MegatonSimulation.Enemy e)
        {
            float baseHeight = e.definition.assetId switch
            {
                "boss_behemoth" => 116,
                "boss_mirelurk_king" => 100,
                "boss_powder_ganger_demolisher" => 74,
                "enemy_molerat" => 37,
                "enemy_super_mutant_brute" => 89,
                "enemy_super_mutant" => 65,
                "enemy_mirelurk" => 48,
                "enemy_ghoul" => 53,
                _ => 54
            };
            var (_, scale) = EnemyVisual(e.definition.id);
            return baseHeight * scale;
        }

        private static (Color tint, float scale) EnemyVisual(string enemyId) => enemyId switch
        {
            "enemy_raider_psycho" => (new Color(1f, .70f, .62f), .95f),
            "enemy_ghoul_roamer" => (new Color(.82f, .96f, .74f), 1.08f),
            "enemy_mirelurk_hunter" => (new Color(.72f, .92f, .98f), 1.15f),
            "enemy_talon_merc" => (new Color(.72f, .78f, .86f), 1.06f),
            "enemy_enclave_hellfire" => (new Color(.68f, .72f, .80f), 1.12f),
            "enemy_super_mutant_overlord" => (new Color(.86f, .96f, .68f), 1.14f),
            "enemy_powder_ganger" => (new Color(.78f, .85f, 1f), 1.0f),
            "enemy_gecko" => (new Color(1f, .66f, .44f), 1.08f),
            "enemy_giant_radscorpion" => (new Color(.96f, .76f, .54f), 1.18f),
            "enemy_fiend" => (new Color(.96f, .72f, .96f), .98f),
            "enemy_legion_decanus" => (new Color(1f, .68f, .60f), 1.08f),
            "enemy_legion_centurion" => (new Color(1f, .72f, .56f), 1.14f),
            "enemy_securitron_mk2" => (new Color(.74f, .94f, 1f), 1.10f),
            "enemy_fiend_driver" => (new Color(.92f, .68f, 1f), 1.08f),
            _ => (Color.white, 1f)
        };

        private static void Toggle(GameObject go, bool show)
        {
            if (go.activeSelf != show)
                go.SetActive(show);
        }

        private static Sprite ShadowSprite()
        {
            if (shadow != null)
                return shadow;
            const int size = 24;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.name = "Soft footprint";
            texture.wrapMode = TextureWrapMode.Clamp;
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                var point = new Vector2((x + .5f) / size * 2 - 1, (y + .5f) / size * 2 - 1);
                float alpha = Mathf.Clamp01(1 - point.sqrMagnitude);
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)(255 * alpha * alpha));
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            shadow = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(.5f, .5f));
            return shadow;
        }
    }

    // Overlapping touch targets resolve to the closest foundation, not draw order.
    internal sealed class PadRaycastFilter : MonoBehaviour, ICanvasRaycastFilter
    {
        public RectTransform[] Targets;
        public int Index;

        public bool IsRaycastLocationValid(Vector2 screenPoint, Camera eventCamera)
        {
            Vector2 center = RectTransformUtility.WorldToScreenPoint(eventCamera, Targets[Index].TransformPoint(Targets[Index].rect.center));
            float distance = (screenPoint - center).sqrMagnitude;
            for (int i = 0; i < Targets.Length; i++)
            {
                var other = Targets[i];
                if (i == Index || other == null || !other.gameObject.activeInHierarchy ||
                    !RectTransformUtility.RectangleContainsScreenPoint(other, screenPoint, eventCamera)) continue;
                Vector2 otherCenter = RectTransformUtility.WorldToScreenPoint(eventCamera, other.TransformPoint(other.rect.center));
                float otherDistance = (screenPoint - otherCenter).sqrMagnitude;
                if (otherDistance < distance || (otherDistance == distance && i < Index)) return false;
            }
            return true;
        }
    }
}

