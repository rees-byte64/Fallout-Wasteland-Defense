# Fallout: Wasteland Defense — Master Build Plan & GDD (v1.0)

**Target Platform:** Mobile-Only (Android-first APK sideload, upright portrait)  
**Engine & Stack:** Unity 6 (URP 2D), C#, uGUI (Canvas), JSON Data-Driven Architecture  
**Art & Animation Pipeline:** Blender (`bpy`) Rigged/Cutout → Pre-Rendered 2D Sprite Sheets (3/4 Oblique)  
**Primary Executor:** OpenAI Codex (with Unity CLI batchmode + Blender CLI available)  

---

## 1. Executive Summary & Core Pillars

**Fallout: Wasteland Defense** is a personal, single-player 2D tower defense game (*Kingdom Rush* lineage) uniting **Fallout 3 (Capital Wasteland)** and **Fallout: New Vegas (Mojave Wasteland)** locations, enemies, towers, and hero companions.

### Core Design Pillars
1. **Recognizable Landmarks, Readable Lanes:** Fixed build pads on hand-crafted wasteland maps paired with physical road blockers (Guard Post squads + Movable Hero Companions).
2. **Full-Color Wasteland Aesthetic:** Rich, weathered full-color UI and environments—rusted corrugated steel, Vault-Tec blue/yellow accents, desert ochre, olive drab, and scorched concrete (no monochrome CRT overlays).
3. **Tactical Damage Types:** Lightweight resistance tags (`Ballistic`, `Energy`, `Explosive`, `True`) reward mixed tower loadouts without bloating v1 with V.A.T.S. or faction-swapping.
4. **Codex-First Data-Driven Architecture:** Every tower, enemy, hero, wave, map, and asset reference lives in version-controlled JSON under `Assets/StreamingAssets/Data/`. Zero fragile `.asset` ScriptableObject dependencies for game balance.
5. **Deterministic Blender → Unity Art Pipeline:** A reusable `bpy` script batch-renders right-facing 3/4 oblique sprite sheets + JSON slice descriptors so Codex can generate, rig, and verify placeholder and production sprites without manual Unity `.psb` skin-weighting.

---

## 2. Technical Architecture (Unity 6 URP 2D)

### 2.1 Project & Mobile Configuration
- **Unity Version:** Unity 6 (URP 2D template, IL2CPP + ARM64 for Android APK).
- **Orientation:** Upright `ScreenOrientation.Portrait`.
- **Responsive Scaling:**
  - **Camera roadmap:** Orthographic 2D camera with dynamic bounds clamping for tall phones and portrait tablets. The current Megaton board fits proportionally in the portrait viewport.
  - **Touch Controls:**
    - 1-finger drag: Pan camera within map bounds.
    - 2-finger pinch: Zoom between `minOrthoSize` (close-up tactical) and `maxOrthoSize` (full-map overview).
    - Tap build pad: Opens full-color radial build/upgrade wheel (clamped inside screen safe area).
    - Tap Hero or Hero portrait → Tap road: Rally Hero to target point.
  - **UI Scaling:** `CanvasScaler` uses `Scale With Screen Size` (`720×1280` reference, `Match = 0.5`). The safe frame follows `Screen.safeArea`.

### 2.2 Repository Directory Structure
```text
FalloutWastelandDefense/
├── Assets/
│   ├── Art/
│   │   ├── ConceptArt/              # Imported reference JPEGs from Google Drive
│   │   ├── Sprites/
│   │   │   ├── Maps/                # Full-color 2D map backgrounds & overlays
│   │   │   ├── Towers/              # Blender-rendered tower sprite sheets + .json
│   │   │   ├── Enemies/             # Blender-rendered enemy sprite sheets + .json
│   │   │   ├── Heroes/              # Blender-rendered hero sprite sheets + .json
│   │   │   ├── Projectiles/         # Bullets, lasers, plasma, mini-nukes, cryo
│   │   │   └── UI/                  # Weathered metal frames, icons, radial wheel
│   │   └── Materials/               # Hit-flash shader, outline, Bloody Mess VFX
│   ├── Audio/
│   │   ├── SFX/                     # Procedural fallback + custom .ogg/.wav slots
│   │   └── Music/                   # Optional ambient wasteland loops
│   ├── Prefabs/                     # Lightweight shell prefabs driven by JSON IDs
│   ├── Scenes/
│   │   ├── Boot.unity               # Service init, JSON validation, save load
│   │   ├── WorldMap.unity           # Capital/Mojave selector, S.P.E.C.I.A.L. shop
│   │   └── Gameplay.unity           # Dynamic map loader + combat simulation
│   ├── Scripts/
│   │   ├── Core/                    # ServiceLocator, GameState, ObjectPool, EventBus
│   │   ├── Data/                    # JSON DTOs, DataRegistry, AssetManifestLoader
│   │   ├── Combat/                  # DamageResolver, StatusEffects, Targeting
│   │   ├── Entities/                # Tower, BlockerUnit, HeroUnit, EnemyUnit, Projectile
│   │   ├── Map/                     # WaypointPath, BuildPad, WaveSpawner, CameraRig
│   │   ├── UI/                      # RadialMenu, HudController, FloatingText, DebugOverlay
│   │   ├── Audio/                   # AudioManager, ProceduralSfxSynth
│   │   └── Persistence/             # SaveSystem (Application.persistentDataPath)
│   ├── StreamingAssets/
│   │   └── Data/
│   │       ├── AssetManifest.json
│   │       ├── AudioCatalog.json
│   │       ├── Towers.json
│   │       ├── Enemies.json
│   │       ├── Heroes.json
│   │       ├── Upgrades.json
│   │       └── Maps/
│   │           ├── map_01_megaton.json
│   │           ├── map_02_rivet_city.json
│   │           ├── map_03_jefferson_memorial.json
│   │           ├── map_04_goodsprings.json
│   │           ├── map_05_novac.json
│   │           └── map_06_hoover_dam.json
│   └── Tests/
│       ├── EditMode/                # JSON schema, damage math, economy, wave tests
│       └── PlayMode/                # Spawning, pathing, blocking, pooling, win/loss
├── tools/
│   └── blender/
│       ├── render_spritesheet.py    # Deterministic bpy orthographic batch renderer
│       ├── generate_proxy_rig.py    # Generates stylized 3D/cutout rigs from specs
│       └── batch_build_assets.py    # Reads AssetManifest.json & renders all missing sheets
└── BUILD_PLAN.md
```

### 2.3 Performance & Zero-GC Rules (Locked 60 FPS Android)
- **Object Pooling (`ObjectPool<T>`):** Mandatory for all `EnemyUnit`, `Projectile`, `VfxInstance`, `FloatingDamageText`, and `BloodyMessParticle`. Pre-warm pools on map load.
- **Zero Per-Frame Allocations:** No LINQ in `Update()`/`FixedUpdate()`, no string concatenation for HUD counters (cache formatted strings or use `TMP_Text.SetText` with numeric overloads), and reuse pre-allocated `List<EnemyUnit>` buffers for AoE/targeting queries.
- **Sprite Atlas Packing:** Pack UI icons and projectiles into Unity Sprite Atlases; keep unit sprite sheets POT-aligned (`1024×1024` or `2048×2048` max).

---

## 3. Blender (`bpy`) → Unity Sprite-Sheet Pipeline

Because Codex has Blender CLI available, all animated 2D characters, enemies, heroes, and towers are produced via a deterministic Blender render contract—eliminating manual Unity `.psb` rigging.

### 3.1 Render Contract (`tools/blender/render_spritesheet.py`)
- **Camera:** Orthographic camera at **3/4 oblique angle** (`X: 55°`, `Y: 0°`, `Z: 0°` or slight `15°` side turn), transparent background (`RGBA`, `film_transparent = True`), crisp toon/flat-shaded full-color lighting matching wasteland palettes.
- **Facing:** All units render **facing Right (+X)**. Unity flips horizontally via `SpriteRenderer.flipX = (velocity.x < -0.01f)`.
- **Frame Resolution:**
  - Standard Units, Heroes & Towers: **`256×256 px`** per frame.
  - Bosses (Super Mutant Behemoth, Legate Lanius): **`512×512 px`** per frame.
- **Animation Clips (`12 FPS`):**
  - `Idle`: 4 frames (row 0)
  - `Walk` (or `Active` for towers): 6 frames (row 1)
  - `Attack`: 6 frames (row 2)
  - `Death` (or `Upgrade` for towers): 6 frames (row 3)
- **Output Artifacts per Entity:**
  1. `<entity_id>_sheet.png` — 6 columns × 4 rows (`1536×1024 px` standard; `3072×2048 px` boss).
  2. `<entity_id>_sheet.json` — Slice metadata consumed by Unity's `SpriteSheetAnimator`:
```json
{
  "id": "enemy_super_mutant",
  "frameWidth": 256,
  "frameHeight": 256,
  "fps": 12,
  "pivot": { "x": 0.5, "y": 0.15 },
  "clips": {
    "idle":   { "row": 0, "frames": 4, "loop": true },
    "walk":   { "row": 1, "frames": 6, "loop": true },
    "attack": { "row": 2, "frames": 6, "loop": false },
    "death":  { "row": 3, "frames": 6, "loop": false }
  }
}
```
- **Unity Runtime Playback:** A lightweight `SpriteSheetAnimator` component slices the loaded `Texture2D` once on load into cached `Sprite[]` arrays per clip and steps frames at `12 FPS` (scaled by `Time.timeScale` for 1x/2x speed).

---

## 4. Core Gameplay Systems & Combat Math

### 4.1 Damage Types & Resistance Resolver
Every attack deals one of four damage types: `Ballistic`, `Energy`, `Explosive`, or `True`.  
Every enemy defines a resistance multiplier per type (default `1.0`; `< 1.0` = resistant, `> 1.0` = vulnerable).

$$\text{FinalDamage} = \max\left(1,\; \text{BaseDamage} \times \text{ResistMultiplier}(\text{type}) \times (1 - \text{ArmorShredBonus})\right)$$

- **Visual Feedback:**
  - `ResistMultiplier <= 0.65`: Show **Shield Bounce** icon + muted gray damage number.
  - `ResistMultiplier >= 1.25`: Show **Armor Crack / Energy Surge** icon + bright gold/cyan damage number.
  - Critical Hit: Larger bold number + brief hit-flash shader (`0.08s`).

### 4.2 Blocking & Engagement (Guard Post + Hero)
- **Engagement:** When an unblocked enemy enters a `BlockerUnit` or `HeroUnit` engagement radius, the enemy stops advancing and enters melee combat (`Attack` clip) with the blocker.
- **Capacity:** Guard Post troopers engage 1 enemy each; Hero Companions engage up to 2–3 enemies (configurable per hero).
- **Respawn:** Dead Guard Post troopers respawn automatically after `respawnSeconds`. Dead Heroes respawn at their rally point after `heroRespawnSeconds` (default `15s`).

### 4.3 Hero Companion Loop
- **Selection:** Player selects **1 Hero** before launching a map (4 total in v1).
- **Controls:** Tap Hero portrait (bottom-left) or tap Hero directly → tap any road/walkable point to move & set rally point.
- **Active Ability:** Dedicated cooldown button next to Hero portrait (glows when ready; tap to fire/cast).
- **In-Match Leveling (`Lv 1 → Lv 5`):** Heroes earn XP from nearby enemy kills and personal kills. Leveling up grants immediate `+15% Max HP`, `+15% Damage`, and full heal, resetting each match.

### 4.4 Economy, Waves & Meta-Progression
- **In-Match Currency:** **Bottle Caps** (starting caps per map + enemy kill bounties + early wave-call bonus caps).
- **Lives:** **20 Settlement Lives** per map (`Normal` = 20, `Hard` = 10, Boss leak = instant 20-life loss).
- **Star Rating:** 1 Star (Clear), 2 Stars (12+ lives), 3 Stars (18+ lives).
- **Vault-Tec / S.P.E.C.I.A.L. Upgrade Shop:** Earned stars act as spendable points (freely refundable/respeccable) across 7 categories:
  - **S**trength (Guard Post HP & Melee Damage)
  - **P**erception (Ballistic & Energy Tower Range)
  - **E**ndurance (Hero Max HP & Respawn Speed)
  - **C**harisma (Tower Sell Refund % & Early-Call Cap Bonus)
  - **I**ntelligence (Explosive AoE Radius & Cryo/Debuff Duration)
  - **A**gility (Global Tower Fire Rate)
  - **L**uck (Global Critical Hit Chance & Cap Drop Bonus)
- **Endless / Horde Mode:** Unlocked per map after clearing `Normal`. Scales enemy HP/count exponentially per wave (`HP × 1.12^wave`), tracking personal best wave in local save JSON.

---

## 5. Complete v1 Game Content Roster

### 5.1 Campaign Maps (7 Total: 3 FO3 + 4 FNV)

The current portrait campaign contains missions 1–7. Megaton has three waves; every later mission has ten waves. A clear unlocks the next mission, and the campaign selector remembers each mission's best star rating locally. Novac, Hoover Dam, and Camp McCarran add two-lane routes, eight build foundations each, and a named final-wave boss.
| # | Map ID | Wasteland | Location | Lanes / Tactical Hook | Boss (Final Wave) |
|---|---|---|---|---|---|
| 1 | `map_01_megaton` | Capital (FO3) | **Megaton Gate** | Single-lane crater approach; teaches blocking & choke points | Super Mutant Brute (Mini-Boss) |
| 2 | `map_02_rivet_city` | Capital (FO3) | **Rivet City Bridge** | Narrow retractable bridge choke + Mirelurk water-flank ramp | Mirelurk King |
| 3 | `map_03_jefferson_memorial` | Capital (FO3) | **Jefferson Memorial** | 2-lane rotunda siege converging at Project Purity entrance | **Super Mutant Behemoth** |
| 4 | `map_04_goodsprings` | Mojave (FNV) | **Goodsprings** | Dual-path ranch & saloon crossroads; open sightlines | Powder Ganger Demolisher |
| 5 | `map_05_novac` | Mojave (FNV) | **Novac / Dinky the T-Rex** | Winding highway loop around Dinky (high-value center sniper pads) | Deathclaw Mother |
| 6 | `map_06_hoover_dam` | Mojave (FNV) | **Hoover Dam** | Multi-lane dam deck & intake tower gauntlet | **Legate Lanius** |
| 7 | `map_07_camp_mccarran` | Mojave (FNV) | **Camp McCarran** | Dual airfield approaches converge at the guarded terminal gate | Enclave Commander |

### 5.2 Core Towers (6 Archetypes, 3 Tiers + Branching Tier 3A / 3B)

The current portrait battle tray offers Guard Post, Ballistic Turret, Energy Pylon, Explosive Mortar, and Cryo / Chem Sprayer. The Mortar uses a 0.8 route-unit splash radius. Cryo / Chem slows its target by 45% for 1.75 seconds. RobCo remains catalogued but is not currently offered in the battle tray.
| Tower ID | Base Role | Damage Type | Tier 3A Branch | Tier 3B Branch |
|---|---|---|---|---|
| `tower_guard_post` | **Wasteland Guard Post** (Spawns 2–3 road blockers) | Ballistic / Melee | **NCR Ranger Veterans** (High range + armor-piercing rifle) | **BoS Power Armor Paladins** (Massive HP + melee cleave) |
| `tower_ballistic` | **Ballistic Turret** (Fast single-target DPS) | Ballistic | **Minigun Shredder** (Extreme fire rate, shreds unarmored swarms) | **Anti-Materiel Sniper** (Huge range, high crit, executes elites) |
| `tower_energy` | **Energy Pylon** (Anti-armor specialist) | Energy | **Gatling Laser** (Sustained beam, ramps damage on single target) | **Plasma Caster** (High burst + Acid/Melt DoT) |
| `tower_explosive` | **Explosive Mortar** (Long-range AoE splash) | Explosive | **Fat Man Launcher** (Massive mini-nuke AoE + radiation DoT) | **Thump-Thump Grenade Launcher** (Faster fire rate + cluster stun) |
| `tower_cryo_chem` | **Cryo / Chem Sprayer** (Crowd control & debuff) | Energy / True | **Cryolator Turret** (Heavy slow + periodic freeze) | **Heavy Flamer** (Cone incendiary burn + armor melt) |
| `tower_robco` | **RobCo Support Node** (Utility & economy) | Energy | **Securitron Mk. II** (Missile volley + nearby tower fire-rate aura) | **Cap Scavenger / Tesla** (Chain-lightning stun + bonus caps per kill) |

### 5.3 Playable Hero Companions (4 Total)
| Hero ID | Name | Role | Attack Type | Active Ability (Cooldown) |
|---|---|---|---|---|
| `hero_fawkes` | **Fawkes** | Tanky Ranged/Melee Bruiser | Energy (Gatling Laser) | **Gatling Overdrive** (`18s`): 2x fire rate + AoE suppression for 5s |
| `hero_boone` | **Craig Boone** | Long-Range Crit Sniper | Ballistic (Hunting Rifle) | **Spotter's Execute** (`16s`): Guaranteed crit headshot dealing 4x damage to highest-HP target |
| `hero_veronica` | **Veronica** | Fast Melee Blocker (Blocks 2) | Ballistic / Melee (Power Fist) | **Power Fist Shockwave** (`14s`): AoE knockback + 2.5s stun around Veronica |
| `hero_ede` | **ED-E** | Flying Support Drone (Cannot be melee-blocked) | Energy (Zap Laser) | **EMP Pulse** (`20s`): AoE Energy burst + applies `-30%` Armor/Resistance debuff for 6s |

### 5.4 Enemy Roster
- **Swarm / Fast:** Raider (`01_raider.jpg`), Feral Ghoul (`07_ghoul.jpg`), Molerat (`19_enemy_molerat.jpg`), Bloatfly (`22_enemy_bloatfly.jpg` — flying).
- **Bruisers / Mid-Tier:** Super Mutant (`04_super_mutant.jpg`), Glowing One (`08_ghoul_glowing.jpg` — heals nearby ghouls), Centaur (`06_centaur.jpg` — spits slow), Yao Guai (`12_yao_guai.jpg`), Mirelurk (`14_mirelurk.jpg` — high Ballistic resist).
- **Armored / Elite:** Enclave Soldier (`03_enclave.jpg` — Ballistic resist, Energy weak), Protectron (`09_robot_protectron.jpg`), Sentry Bot (`10_robot_sentry.jpg` — heavy Explosive/Ballistic resist, Energy weak), Albino Radscorpion (`25_enemy_albino_radscorpion.jpg`), Deathclaw (`13_deathclaw.jpg` — fast, high melee DPS, ignores 50% blocker armor).
- **Bosses:** **Super Mutant Behemoth** (`05_behemoth.jpg` — Jefferson Memorial), **Legate Lanius** (Hoover Dam — high speed, rallies nearby enemies).
- **Campaign additions:** Night Stalker, Cazador, and NCR Ranger; Deathclaw Matriarch (Novac), and Enclave Commander (Camp McCarran).
- New campaign entries reuse supported portrait cutouts where dedicated enemy sprites are not yet available.

---

## 6. Asset Manifest & Google Drive Concept Art Mapping

Your Google Drive `Fallout Concept Art` folder provides direct visual reference for Capital Wasteland maps and shared FO3/FNV enemies. Copy those JPEGs into `Assets/Art/ConceptArt/` and reference them via `Assets/StreamingAssets/Data/AssetManifest.json`.

### 6.1 Mapped Existing Drive Concept Art
| Asset ID | Category | Drive Reference Filename | Blender Render Target |
|---|---|---|---|
| `map_01_megaton` | Map | `01_settlement_megaton.jpg` | `Maps/megaton_bg.png` |
| `map_02_rivet_city` | Map | `02_settlement_rivet.jpg` | `Maps/rivet_city_bg.png` |
| `map_03_jefferson_memorial` | Map | `C_loc_jefferson_memorial.jpg` | `Maps/jefferson_memorial_bg.png` |
| `enemy_raider` | Enemy | `01_raider.jpg` | `Enemies/enemy_raider_sheet.png` |
| `enemy_enclave` | Enemy | `03_enclave.jpg` | `Enemies/enemy_enclave_sheet.png` |
| `enemy_super_mutant` | Enemy | `04_super_mutant.jpg` | `Enemies/enemy_super_mutant_sheet.png` |
| `boss_behemoth` | Boss | `05_behemoth.jpg` | `Enemies/boss_behemoth_sheet.png` (512px) |
| `enemy_centaur` | Enemy | `06_centaur.jpg` | `Enemies/enemy_centaur_sheet.png` |
| `enemy_ghoul` | Enemy | `07_ghoul.jpg` | `Enemies/enemy_ghoul_sheet.png` |
| `enemy_glowing_one` | Enemy | `08_ghoul_glowing.jpg` | `Enemies/enemy_glowing_one_sheet.png` |
| `enemy_protectron` | Enemy | `09_robot_protectron.jpg` | `Enemies/enemy_protectron_sheet.png` |
| `enemy_sentry_bot` | Enemy | `10_robot_sentry.jpg` | `Enemies/enemy_sentry_bot_sheet.png` |
| `enemy_yao_guai` | Enemy | `12_yao_guai.jpg` | `Enemies/enemy_yao_guai_sheet.png` |
| `enemy_deathclaw` | Enemy | `13_deathclaw.jpg` | `Enemies/enemy_deathclaw_sheet.png` |
| `enemy_mirelurk` | Enemy | `14_mirelurk.jpg` | `Enemies/enemy_mirelurk_sheet.png` |
| `enemy_molerat` | Enemy | `19_enemy_molerat.jpg` | `Enemies/enemy_molerat_sheet.png` |
| `enemy_bloatfly` | Enemy | `22_enemy_bloatfly.jpg` | `Enemies/enemy_bloatfly_sheet.png` |
| `enemy_albino_radscorpion` | Enemy | `25_enemy_albino_radscorpion.jpg` | `Enemies/enemy_albino_radscorpion_sheet.png` |

### 6.2 Missing Concept Art Slots (Codex Generates Stylized Blender Proxies Until Swapped)
- **Mojave Maps (4):** `map_04_goodsprings`, `map_05_novac`, `map_06_hoover_dam`, `map_07_camp_mccarran`
- **Boss (1):** `boss_legate_lanius`
- **Hero Companions (4):** `hero_fawkes`, `hero_boone`, `hero_veronica`, `hero_ede`
- **Towers (6 + Tier 3A/3B variants):** `tower_guard_post`, `tower_ballistic`, `tower_energy`, `tower_explosive`, `tower_cryo_chem`, `tower_robco`

---

## 7. UI, Audio & Persistence Specifications

### 7.1 Full-Color Wasteland HUD & Combat Feel
- **Visual Style:** Inked three-quarter illustrations, ochre ground, worn steel, phosphor-green controls, brass prices, and warm red damage and breach cues.
- **Current portrait HUD:** Lives, caps, wave count, and Restart above the battlefield. The bottom tray shows build cards for a selected foundation or upgrade and sell for its tower, next to Start Wave.
- **Future HUD:** Speed, pause/settings, early wave bonus, and hero controls will be placed in the portrait safe area as their systems land.
  - **Settings Menu:** Master/SFX/Music sliders, **Bloody Mess** gore particle toggle (ON/OFF), Debug Overlay toggle.
- **On-Device Debug Overlay:** Collapsible corner drawer with `FPS / Pool Count`, `+500 Caps`, `Spawn Next Wave`, `Kill All Enemies`, `Force Win (3 Stars)`, and `Toggle God Mode`.

### 7.2 Audio Architecture (`AudioCatalog.json`)
- Ships with `ProceduralSfxSynth.cs` generating lightweight retro-futuristic/ballistic/laser/explosion placeholder audio clips at runtime so the build has immediate tactile feedback.
- `AudioManager` checks `Assets/Audio/SFX/<clip_name>` first and falls back to procedural SFX if no `.wav`/`.ogg` file is present—allowing drop-in audio upgrades with zero code edits.

### 7.3 Local Save System (`SaveSystem.cs`)
- Stored at `Application.persistentDataPath/wasteland_defense_save.json` with atomic write (`.tmp` → rename) and schema version field (`"schemaVersion": 1`).
- Persists: unlocked map IDs, per-map star ratings (`Normal` & `Hard`), Endless high-wave per map, allocated S.P.E.C.I.A.L. upgrade ranks, selected Hero ID, and user settings.

---

## 8. Phased Codex Implementation Roadmap & Verification

Codex should execute strictly phase-by-phase, running the verification gate at the end of each phase before proceeding.

### Phase 1: Project Scaffold, Data Schemas & Blender Pipeline
- **Deliverables:**
  1. Unity 6 URP 2D folder structure, `Boot`/`WorldMap`/`Gameplay` scenes, `DataRegistry`, and all JSON files (`Towers.json`, `Enemies.json`, `Heroes.json`, `Upgrades.json`, `AssetManifest.json`, `AudioCatalog.json`, and `map_01_megaton.json`).
  2. `tools/blender/render_spritesheet.py`, `generate_proxy_rig.py`, and `batch_build_assets.py` generating full-color 3/4 oblique proxy sprite sheets + `.json` slice files for all v1 entities.
- **Verification Gate:**
  - Run `blender --background --python tools/blender/batch_build_assets.py` → confirm zero errors and valid `256×256` / `512×512` PNG + JSON pairs.
  - Run Unity EditMode NUnit tests validating all JSON schemas, cross-references (every wave enemy ID exists in `Enemies.json`, every asset ID exists in `AssetManifest.json`).

### Phase 2: Core Combat Simulation & Touch Camera (Megaton Vertical Slice)
- **Deliverables:**
  1. `CameraRig` (portrait bounds clamping, 1-finger pan, 2-finger pinch zoom).
  2. `WaypointPath`, `WaveSpawner`, `EnemyUnit`, `ObjectPool<T>`, `SpriteSheetAnimator`.
  3. `BuildPad`, `Tower`, `Projectile`, `DamageResolver` (Ballistic/Energy/Explosive/True + resistance icons), and `BlockerUnit` (Guard Post engagement & respawn).
  4. Full-color `RadialMenu` for building, upgrading (Tier 1 → 2 → 3A/3B), and selling towers.
- **Verification Gate:**
  - Run Unity PlayMode tests: spawn wave on `map_01_megaton`, build Guard Post + Ballistic + Energy towers, verify enemy blocking, damage resistance math, pooling reuse (zero instantiations after warm-up), and win/loss triggers.

### Phase 3: Hero Companions, Combat Feel & Audio
- **Deliverables:**
  1. `HeroUnit` with tap-to-rally pathing, 4 Hero definitions (`Fawkes`, `Boone`, `Veronica`, `ED-E`), in-match leveling (`Lv 1 → 5`), and Active Ability cooldown buttons.
  2. `FloatingDamageText` (pooled), hit-flash shader, `1x/2x` speed toggle, early wave-call bonus, **Bloody Mess** toggle, and `ProceduralSfxSynth` + `AudioCatalog.json`.
  3. On-device `DebugOverlay`.
- **Verification Gate:**
  - PlayMode tests verifying Hero rally movement, Active Ability cooldowns, XP leveling, and Bloody Mess particle pooling.

### Phase 4: Full 6-Map Campaign, S.P.E.C.I.A.L. Shop & Endless Mode
- **Deliverables:**
  1. Author remaining 5 map JSONs (`map_02_rivet_city`, `map_03_jefferson_memorial`, `map_04_goodsprings`, `map_05_novac`, `map_06_hoover_dam`) with tuned 10–15 wave curves and 2 Boss encounters (`Super Mutant Behemoth`, `Legate Lanius`).
  2. `WorldMap` scene with Capital Wasteland / Mojave Wasteland tabs, Hero selector, Normal/Hard/Endless toggles, and S.P.E.C.I.A.L. star upgrade shop.
  3. `SaveSystem.cs` with atomic JSON persistence.
- **Verification Gate:**
  - Full EditMode + PlayMode NUnit suite via Unity CLI batchmode:
    ```bash
    Unity -batchmode -nographics -projectPath . -runTests -testPlatform EditMode -testResults TestResults_Edit.xml
    Unity -batchmode -nographics -projectPath . -runTests -testPlatform PlayMode -testResults TestResults_Play.xml
    ```
  - Android APK build check via Unity CLI batchmode (`BuildTarget.Android`, IL2CPP, ARM64) + manual sideload smoke test at 60 FPS.
