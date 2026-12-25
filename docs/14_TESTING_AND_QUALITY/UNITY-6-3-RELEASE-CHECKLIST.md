# Unity 6.3 Release Checklist — `WHERE-THE-SOUNDINGS-END`

> **Engine Target:** Unity 6.3 LTS (`6000.3.28f1`)  
> **Platform Target:** Windows 64-bit (Mono)  
> **Status:** Pre-import static audit complete — Unity Editor import, tests, build, and manual smoke test pending  
> **Companion Doc:** [UNITY-PLAYABLE-VALIDATION.md](UNITY-PLAYABLE-VALIDATION.md)

Use this checklist as the release gate when bringing the repository into a fresh Unity `6000.3.28f1` checkout. Do **not** conflate static checks, Editor compile, automated tests, standalone build, and manual playtest—sign off each gate only with its own evidence.

---

## 1. Clean Import & Asset Serialization (`6000.3.28f1`)

- [ ] Install **Unity Editor `6000.3.28f1`** via Unity Hub with **Windows Build Support (Mono)**.
- [ ] Open the repository root folder in Unity Hub on a clean checkout of `main` (never hand-author `.meta`, `.unity`, or `Packages/packages-lock.json`).
- [ ] Confirm package resolution succeeds against `Packages/manifest.json`:
  - `com.unity.addressables` `2.10.3`
  - `com.unity.inputsystem` `1.20.1`
  - `com.unity.render-pipelines.universal` `17.3.0`
  - `com.unity.test-framework` `1.4.6`
  - `dev.yarnspinner.unity` (`v3.2.8` via Git URL)
- [ ] Verify Unity generates **`Packages/packages-lock.json`** (currently absent from the repo).
- [ ] Verify Unity generates **`.meta` files** for all remaining unimported assets under `Assets/_Project/`:
  - Static baseline: **234** non-`.meta` files, **1** committed `.meta` (`HistoricalArtifact.cs.meta`), **233** missing `.meta` (`169 .cs`, `56 .png`, `4 .asmdef`, `1 .inputactions`, `1 .yarnproject`, `1 .md`, `1 .yarn`).
  - Confirm `HistoricalArtifact.cs.meta` reconciles cleanly with zero duplicate-GUID or script-binding warnings.
- [ ] Confirm **0 C# compilation errors** and clean assembly-definition resolution (Runtime, Editor, Edit Mode, Play Mode).
- [ ] Confirm Yarn project source glob resolves to at least one `.yarn` file.

---

## 2. Foundation Setup (`ProjectFoundationSetup`)

On a fresh checkout missing `Assets/_Project/Scenes/Greyhaven_Blockout.unity`, `ProjectFirstOpenBootstrap` (`AssetPostprocessor`) schedules `ProjectFoundationSetup.InitializeForAutomation()` automatically after domain reload.

- [ ] Verify bootstrap completed—or run manually via **Tools > WHERE THE SOUNDINGS END > Initialize Project Foundation**.
- [ ] Confirm rendering & player settings (`DefaultRenderer.asset`, `DefaultPipeline.asset`, Linear color space, Input System Package active, `1600x900` windowed).
- [ ] Confirm `GeneratedMaritimeAssetsCreator.GenerateAll()` produced under `Assets/_Project/Art/Generated/`:
  - [ ] **12 `.mat` materials** (`Mat_TimberWeathered`, `Mat_TimberWet`, `Mat_BasaltDry`, `Mat_BasaltWet`, `Mat_OxidizedIron`, `Mat_SaltCanvas`, `Mat_TarredRope`, `Mat_CloudedGlass`, `Mat_ChippedCeramic`, `Mat_WarmPaper`, `Mat_BeaconAmber`, `Mat_HazardSignalRed`)
  - [ ] **13 `.prefab` prefabs** (`PF_Lighthouse`, `PF_TimberBoathouse`, `PF_PierModule`, `PF_QuayDavitCrane`, `PF_BasaltIslandOutcrop`, `PF_MarketStall`, `PF_NavigationBuoy`, `PF_CoastalAccentCluster`, `PF_CrateAndBarrelCluster`, `PF_MooringFloatLine`, `PF_Artifact_SurveyEquipment`, `PF_Artifact_Map`, `PF_Artifact_Photograph`)
- [ ] Confirm all **9 scenes** are generated and registered in Build Settings:
  - `Greyhaven_Blockout.unity` (persistent gameplay scene)
  - 6 additive Greyhaven area scenes
  - 2 Deep Ocean survey sandbox scenes
- [ ] Run **Tools > WHERE THE SOUNDINGS END > Validate Project References** (`ProjectReferenceIntegrityValidator`) and confirm:
  - [ ] Zero missing `MonoBehaviour` scripts across all 9 scenes
  - [ ] Zero unresolved project asset dependencies
  - [ ] All 6 streamed-area roots and content revisions valid
  - [ ] Vessel Input Actions asset and core gameplay graph connected
  - [ ] Both Addressables transient prefabs inactive, keyed, and carrying required visual controllers

---

## 3. Automated Test Verification

Static inventory baseline: **53 Edit Mode** `.cs` test files (`Assets/_Project/Tests/EditMode/`) and **2 Play Mode** `.cs` test files (`Assets/_Project/Tests/PlayMode/`, **4 `[UnityTest]`** methods).

### Edit Mode (`53` test files)
- [ ] Open **Window > General > Test Runner > EditMode** and run **Run All** → **53/53 suites green, 0 failures**.
- [ ] Spot-check key release suites:
  - [ ] `GameArtCatalogTests` — verifies all **47** catalog entries exist under `Assets/_Project/Resources/Art/` (core plates, 8 portraits, 6 regions, 8 artifacts, 16 equipment/seafood items, 6 structures)
  - [ ] `AddressablePoolPolicyTests` & `AddressableRuntimeContentBuilderTests`
  - [ ] `AreaStreamingPolicyTests`
  - [ ] `BoatPhysicsTests`, `BoatVisualModelTests`, `BoatMotorTelemetryTests`
  - [ ] `SaveFileServiceTests`, `CatchLegalityCargoSaveTests`, `HarbourmasterContractSaveTests`, `HarbourmasterResearchSaveTests`, `RegionalChartSaveTests`, `SmartGraphicsMemorySaveTests`
  - [ ] `GreyhavenTerrainProfileTests`, `GreyhavenQuestControllerTests`, `GreyhavenEnvironmentalArtifactTests`
  - [ ] `EconomyPolicyTests`, `EconomyRuntimeIntegrationTests`, `MaraMarketTransactionTests`, `SeafoodMarketPolicyTests`
  - [ ] `FieldJournalPolicyTests`, `FieldDiscoveryPolicyTests`, `OpeningCinematicPolicyTests`, `PlayerSettingsAndHudTests`

### Play Mode (`2` test files / `4` `[UnityTest]` methods)
- [ ] Switch to **Test Runner > PlayMode** and run **Run All** → **4/4 tests green, 0 failures**:
  - [ ] `AddressablePrefabPoolPlayModeTests.WarmPool_RentsReturnsAndEnforcesCapacityWithoutDuplicateRentals`
  - [ ] `GreyhavenAreaStreamingPlayModeTests.GreyhavenStartsWithPlayerControlledVesselAndCoreLoop`
  - [ ] `GreyhavenAreaStreamingPlayModeTests.AdditiveAreasPreloadAndRetireWhilePersistentGameplaySceneStaysLoaded`
  - [ ] `GreyhavenAreaStreamingPlayModeTests.ExplicitAreaRequestsWakeStandbyScenesAndReleaseReturnsThemToDistancePolicy`

---

## 4. Art Pack & UI Smoke Test

Static asset inventory: **47 `.png` files** under `Assets/_Project/Resources/Art/` (**10,465.7 KB / 10.22 MB**): 3 core plates, 8 `artifacts/`, 8 `equipment/`, 8 `portraits/`, 6 `regions/`, 8 `seafood/`, 6 `structures/`.

Press Play in `Greyhaven_Blockout.unity` and verify visually (no missing white boxes, stretched aspect ratios, or `Resources.Load` nulls in Console):

- [ ] **Title backdrop** (`GreyhavenFrontEndUI.cs:135` → `GameArtCatalog.LoadTitleBackdrop()` → `Art/title_backdrop.png`, 1,394.4 KB) renders crisply behind the front-end menu.
- [ ] **Chart background** (`GreyhavenRuntimeUI.cs:433` → `GameArtCatalog.LoadChartBackground()` → `Art/chart_background.png`, 1,445.0 KB) renders properly inside the nautical chart view with readable overlays.
- [ ] **NPC portraits** (`GreyhavenRuntimeUI.cs:1663–1667` → `ResolvePortraitPath`) display correctly for all 8 canon roles (`Harbourmaster`, `Lighthouse Keeper`, `Mara`, `Tomas`, `Inez`, `Elder Fisherman`, `Village Doctor`, `Protagonist`).
- [ ] **Field Journal artwork** (`GreyhavenRuntimeUI.cs:1315–1317, 1347, 1363`) resolves item/catch thumbnails and falls back cleanly to regional plates (`greyhaven`, `the_shallows`, `blackrock_reach`, `the_outer_shoals`, `the_drowned_parish`, `the_hollow_trench`).
- [ ] **`F2` settings drawer workboat preview** (`ReadyToPlayHudOverlay.cs:209` → `GameArtCatalog.LoadWorkboatCard()` → `Art/workboat_card.png`, 1,337.7 KB) opens via `F2`, renders cleanly without clipping, and closes cleanly.
- [ ] Confirm **0 magenta/invisible shaders** on boat motor wake particles, atmosphere fog/effects, ocean surface, and seabirds.
- [ ] Confirm Console has zero `ArgumentNullException`, missing script, or missing shader errors during a short play loop (steering/throttle, docking, dialogue, fishing, chart, save/reload).

---

## 5. Windows Development Build & Addressables Gates

- [ ] Build local **Addressables content** cleanly for generated runtime prefabs (verify `runtime.panic.shadow` resolves in Play Mode and player build).
- [ ] Run **Windows 64-bit Development Build** (Mono) — confirm `BuildPipeline` succeeds and includes all **9 enabled scenes**.
- [ ] Confirm **runtime `Shader.Find()` stripping check** in the standalone Player (no custom shaders exist in `Assets/_Project/Shaders/`; runtime scripts look up shaders dynamically):
  - `BoatMotorEffects.cs:272–274` (`Universal Render Pipeline/Particles/Unlit` → `Particles/Standard Unlit` → `Sprites/Default`)
  - `FishermanAtmosphereDirector.cs:242` (`Universal Render Pipeline/Unlit` → `Unlit/Color`)
  - `SeaStateDirector.cs:397, 445` (`Universal Render Pipeline/Lit` → `Standard`)
  - If any runtime effect renders magenta or invisible in the build, add the URP shader to **Always Included Shaders** or bind via a serialized material reference.
- [ ] Extract the Windows build to a clean folder (outside the repo) and launch it directly. Verify:
  - [ ] No missing-scene, missing-package, shader, or Input System error
  - [ ] Title backdrop, chart, portraits, Field Journal, and `F2` workboat preview all load from built `Resources/Art/`
  - [ ] Core loop works end-to-end: steer/throttle, dock/NPC interaction, fishing, dredging, Sounding Rig, chart, market sell/buy/repair/refuel, manual save/load, autosave, restart recovery

---

## 6. Known Environment Constraints & Open Items

| Item | Severity | Notes |
| --- | --- | --- |
| Missing `.meta` files (233) & `Packages/packages-lock.json` | High (Expected pre-import) | Must be generated by Unity `6000.3.28f1` on first open. Reconcile the 1 pre-existing `HistoricalArtifact.cs.meta` cleanly. |
| Runtime `Shader.Find()` calls without custom shaders | Medium | `BoatMotorEffects`, `FishermanAtmosphereDirector`, and `SeaStateDirector` use `Shader.Find()`. Must verify no shader stripping in the Windows standalone build. |
| Duplicated large core PNGs (~4.08 MB in repo) | Low | `title_backdrop.png`, `chart_background.png`, and `workboat_card.png` in `Resources/Art/` mirror `Art/ConceptAndUI/`. Only `Resources/Art/` ships in player builds, so runtime impact is none, though repo size is duplicated. |
| Remaining **3 art sheets** pending quota reset | Low / Open | Tracked outside this pass; integrate and re-run `GameArtCatalogTests` once added. |
| Unverified self-hosted CI / Unity execution | High | No Unity `6000.3.28f1` editor run has been executed in this environment yet; all Editor, Test Runner, Addressables, and Windows Build gates remain pending. |
| Optional merged branch cleanup | Low | Numerous historical/merged `origin/*` branches remain on remote and can be pruned after release sign-off. |
| Prototype scope boundary | Info | Full campaign progression, creature AI/population sim, walkable interiors, inter-region travel, and non-Greyhaven physical markets remain outside this Greyhaven playable gate. |
