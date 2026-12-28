# Major Update Release Notes

> Project: **WHERE THE SOUNDINGS END**
> Engine baseline: Unity `6000.3.28f1`, URP `17.3.0`, Input System `1.20.1`, Addressables `2.10.3`, Yarn Spinner `v3.2.8`
> Save schema at this historical major-update baseline: **`v9`**. Current main has advanced to schema **`v10`** through an ordered v9-to-v10 migration.

## Highlights

### 1. Art & Visual Production (`73` Runtime Art Assets)
- Added cohesive North Atlantic painted art pack under `Assets/_Project/Resources/Art/`:
  - **3 full-frame plates:** title backdrop, nautical chart background, workboat card
  - **8 NPC & protagonist portraits** wired into Yarn dialogue headers
  - **6 regional environment mood plates** (`Greyhaven` → `The Hollow Trench`)
  - **8 historical artifacts**, **8 equipment & supplies**, **8 seafood/creature sprites**, **6 structure plates**
  - **8 procedural maritime UI icons** (`compass`, `hull`, `fuel`, `lantern`, `sonar`, `journal`, `anchor`, `hazard`)
  - **18 procedural junk, bait upgrade, rod, net, & boat upgrade icons**
- Added **`GameArtCatalog`** + **`ConceptAndUiArtImporter`** + **`CaughtFishVisualPresenter`** (procedural rotating 3D specimen props + painterly trophy cards when landing fish/junk).

### 2. Core Gameplay, Economy & Progression
- **Fishing & Catch Loop:** bait-tier junk-catch scaling, bait quality bonuses (`1.00×`–`1.45×`), catch-streak multiplier (up to `+25%`), timing sweet-spot bar + tension urgency bar, `HarvestingMinigameController` safety hardening.
- **Gear & Junk Catalog (`24` entries):** junk debris, bait upgrades, rods, nets, tackle, and boat upgrades (`GearAndJunkCatalogPolicy`).
- **Catch Freshness & Ice-Hold:** spoilage rates, ice/kelp packing bonuses, `Prime` / `Fresh` / `Soft` / `Spoiled` payout grading (`CatchFreshnessMonitor`).
- **Fish Bounties & Batch Orders (`[B]`):** 5 trophy bounties + 5 bulk deliveries wired directly to `SpatialCargoHold` and `EconomyWalletController`.
- **Boat Handling & Bilge Flooding (`[P]`):** smoothed rudder steering/low-speed authority, sea-state camera damping, `ReducedMotion` tilt gating, hull-breach seawater ingress, speed penalty, and bilge pump drainage.
- **Foghorn & Acoustic Echo (`[H]`):** timed round-trip echoes back to Greyhaven / active beacons with predator-attraction risk on repeated blasts.
- **Voyage Rank & Integration Hub:** `MajorUpdateCoordinator` automatically links landed catches to side-quest progress, catch streaks, freshness telemetry, and Captain's Rank (`Deckhand` → `Abyssal Watcher`).

### 3. Quests, Lore & Onboarding
- **Main Story (Acts I–IV) & 8 Harbour Side Quests (`[L]`):** `QuestCatalogAndTrackerPolicy` + `QuestLogOverlay` synced to `GreyhavenQuestController`.
- **New Player Guide (`[F1]`):** 6-step auto-advancing interactive onboarding card persisted in `PlayerPrefs`, plus `docs/01_GAME_DESIGN/NEW-PLAYER-GUIDE.md`.
- **Regional History & Chart/Journal Polish:** canon dates (`Year -40`, `-11`, `-8`, `0`), region overviews on chart & entry banners, and spoiler-free Field Journal progress summaries.

### 4. Maritime Horror, Unsettling Elements & VFX
- **Phantom Radio (`[V]`):** short-wave static, haunting non-spoiler transmissions, and canon `11.0s` deep-water echo returns.
- **Dread & Fog Apparitions:** distant collider-free silhouettes fading on the horizon + subtle slow compass drift (`±22°` cap) in high-dread waters.
- **Deck Anomalies:** `ColdSpot` (down to `-7.5°C`), `PhantomBell`, `WrongDepthEcho`, `BioluminescentWake`, and `HullKnock` (safe near harbour).
- **Tiered Unsettling VFX (`Minor` → `Abyssal`):** zero-shader-stripping procedural vignette, salt-mist grain, edge frost, dread pulse, pale-cyan border shimmer, radio-static tear bands, rare distant lightning flashes, and atmosphere whispers (honoring `ReducedMotion`).

### 5. Mythical & Legendary Creatures (`93` Total Runtime Art Assets)
- Added 6 legendary encounters driven by `MythicalCreatureEncounterDirector`: *Oarfish Sovereign*, *Blackrock Wyrm*, *Shoals Kraken*, *The Bell-Keeper*, *The Pale Leviathan*, and *The Trench Lantern*, integrated with the progressive `[C]` catalog and black silhouettes.
- Added **12 new PNG assets** (6 legendary creature cards + 6 corresponding black silhouette PNGs under `Assets/_Project/Resources/Art/silhouettes/`), bringing the runtime art pack to **`93` total PNGs**.

## Verification Gates
- Static validators passing (`validate_project.py`, `validate_safeguards.py --self-test`).
- **76 Edit Mode** + **2 Play Mode** test files ready for Unity `6000.3.28f1` clean import and execution per [UNITY-6-3-RELEASE-CHECKLIST.md](../14_TESTING_AND_QUALITY/UNITY-6-3-RELEASE-CHECKLIST.md).
