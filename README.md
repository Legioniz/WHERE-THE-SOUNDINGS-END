# WHERE THE SOUNDINGS END

> **Some waters should never be disturbed.**

A single-player, 2.5D open-world fishing survival-horror prototype for Windows PC. The player works around an isolated island village tied to a missing fisherman, where ordinary seamanship, marine ecology, acoustic signals, and unexplained events become increasingly difficult to distinguish.

## Current project baseline

| Area | Decision |
|---|---|
| Engine | Unity 6.3 LTS — 6000.3.28f1 |
| Rendering | Universal Render Pipeline 17.3.0 |
| Gameplay language | C# |
| Input | Unity Input System 1.20.1 |
| First platform | Windows 64-bit |
| Mode | Single-player |
| Presentation | 2.5D with a 3D world and elevated camera |
| Horror | Systemic, atmosphere- and audio-led |
| Production | Solo-first, AI-assisted |
| Status | Connected gameplay prototype; not a complete game |

## Getting the project running

1. Install Unity Hub and Unity Editor **6000.3.28f1** with Windows Build Support.
2. Clone this repository and open the repository root in Unity Hub.
3. Let Unity resolve packages and finish importing assets. On a fresh checkout, the Editor automatically generates the Greyhaven starter scene, additive area scenes, survey sandboxes, and initial URP settings after import.
4. Open `Assets/_Project/Scenes/Greyhaven_Blockout.unity` and press Play.

If the first-open bootstrap is interrupted or the generated starter scene is missing, run **Tools > WHERE THE SOUNDINGS END > Initialize Project Foundation**. Existing generated areas that are stale or invalid still require an explicit rebuild confirmation in the normal Editor; unattended CI uses the non-interactive setup entry point.

The setup command creates the starter URP assets and generates the Greyhaven gameplay scene, six static additive area scenes, and two deep-water survey scenes as needed:

- `Greyhaven_Blockout.unity` — harbour, village, starter boat, Harbourmaster, fishing/salvage prototype, and shallow survey profile.
- `OuterShoals_SurveySandbox.unity` — deep bathymetry profile, a diel scattering layer, authored phenomenon sites, Sounding Rig, and site inspection.
- `HollowTrench_SurveySandbox.unity` — trench profile, authored brine-pool/seep/hydrate/whale-fall evidence sites, Sounding Rig, and site inspection.

The six Greyhaven area scenes are registered in Build Settings and loaded additively around the vessel. Initialization checks each generated area's root, stable ID, content revision and render-asset references; missing or stale scenes trigger an explicit rebuild prompt. The two deep-water scenes are isolated test ranges included in Build Settings. There is **no in-game region-travel system yet**. They are functional survey prototypes, not finished levels or complete deep-ocean hazard simulations.

Use **Tools > WHERE THE SOUNDINGS END > Rebuild Greyhaven Environment** after changing the Greyhaven builder. Use **Tools > WHERE THE SOUNDINGS END > Rebuild Deep Ocean Survey Sandboxes** to regenerate the two deep-water test scenes. Rebuild operations replace generated scenes and warn before discarding manual scene edits.

## Current prototype controls

| Action | Keyboard | Gamepad |
|---|---|---|
| Move / steer boat | W A S D | Left stick |
| Interact / inspect nearby site or open a dockside location | E | South face button |
| Start fishing | F | West face button |
| Start dredging | G | Right trigger |
| Sounding pulse | Q | Right shoulder |
| Fishing hook/fight / salvage pull | Space / Enter | East face button |
| Foghorn echo pulse | H | — |
| Toggle phantom short-wave radio | V | — |
| Toggle bilge pump | P | — |
| Pause | Esc | Start |
| Inventory | I | North face button |
| Field Journal | J | HUD button / pointer |
| Quest Log (Main & Side) | L | HUD button / pointer |
| Catch & Creature Catalog | C | HUD button / pointer |
| Fish Bounties & Batch Orders | B | HUD button / pointer |
| Regional chart | M | HUD button / pointer |
| New player guide | F1 | — |
| Settings & expedition readiness | F2 | — |

The shared Harvest Beat Input System action handles fishing strikes/fight pulls and dredging beats for keyboard and gamepad. The fishing loadout is selected through the on-screen panel; tiered tackle unlocks after five and twelve landed fish. The current Greyhaven habitat/depth resolver is a local-coordinate prototype approximation, not live bathymetry. At a stationary shore approach, Interact opens the Greyhaven dockside hub: select a location, inspect its furniture, and speak with its assigned resident without leaving the vessel. Escape or gamepad Start closes the dockside menu; inventory, chart, dialogue, pause and dockside panels are mutually exclusive. The regional chart opens with M after the vessel physically visits a region; unknown regions and undiscovered sites have no map marks, labels, bearings or compass guidance. Boat movement now uses inertia and water forces instead of direct velocity changes; its buoyancy is a lightweight four-point approximation, not a full fluid simulation.

## Implemented runtime foundations

- Force-driven Rigidbody workboat movement with forward/reverse thrust, braking, speed-dependent rudder, prop wash, lateral resistance, and quadratic drag.
- Four-point spring buoyancy sampled from the same moving ocean surface used by rendering and the velocity-aware orthographic follow camera.
- Movement/action-driven sea time: the day advances while the boat is genuinely moving or the player is performing a supported harvesting or survey action.
- Multi-stage fishing encounters with selectable rod, line, hook, reel, bait and seven techniques; cast/deployment, variable bite waits, hook windows, multi-beat fish fights, tension/line failure, species-specific resistance and burst behavior, catch grading/size and spatial cargo storage.
- Greyhaven fish profiles with habitat/depth eligibility, bait and technique preferences, per-habitat aggregate populations, catch depletion, daily recovery and six-hour habitat migration; loadout, lifetime catches and fish stocks use existing save data. Dredging remains a separate reservation-based minigame.
- Cargo hold geometry, blocked/damaged cells, item placement, salvage-site depletion, and vessel hull/engine condition.
- Day/night lighting and fog response, panic pressure, dead-calm and wrong-way-swell incidents, distant hull knocks, false navigation lights, and other restrained maritime omens.
- Rare unexplained warning flashes: a brief, non-directional broken-corner indicator with no text, sound, map mark, journal note, or gameplay effect.
- A Sounding Rig with regional bathymetry approximations, a day/night biological scattering-layer return, signal confidence, independent-ping verification, authored site discovery, and save persistence.
- Four Greyhaven residents with action-clock daily schedules, short waypoint movement, stable NPC IDs, persistent individual trust scores, seven-tier reactive Yarn dialogue, character-specific everyday facts and sayings, and trust-gated personal topics.
- A boat-operated Greyhaven dockside hub with seven location menus, furniture inspections, cargo and vessel diagnostics, existing resident dialogue, and a guest-ledger checkpoint through the current autosave service.
- Six additive static Greyhaven area scenes with distance-based preload, standby reactivation, grace-period unload, explicit on-demand request/release APIs, validated scene roots, and throttled idle unused-asset cleanup. The explicit APIs are ready for future gameplay/region callers; current Greyhaven areas stream by vessel distance. This is local scenery streaming, not inter-region travel.
- An event-driven acoustic listener that scores signals by range, loudness, sensitivity, and background noise, deduplicates heard events, adds environmental disturbance, and exposes a scored event for future creature perception.
- Close-range inspection of authored phenomenon sites with persistent field-note records, plus close-range reading of stable-ID historical artifacts: letters, logs, maps, photographs, tools and recovered survey equipment.
- Greyhaven, Outer Shoals, and Hollow Trench survey scenes generated by Editor tooling.
- A deterministic Greyhaven maritime art pass with assembled harbour fittings, working-yard equipment, mangrove/root and reed variants, shoreline wrack, weathering, and a keeper weather station; generated assets remain static and collider-free.
- Expanded Greyhaven physical-history dressing: a collapsed lower-inlet landing, partial former-settlement foundation and exposed outer-channel wreck framing. The other five regions have a physical-remains design specification but are not yet implemented as playable areas.
- Six Greyhaven historical artifact records and corresponding props: a working chart, repair tool roll, unposted letter, keeper's weather ledger, glass-plate photograph and recovered bottom recorder. The chart, tool roll, ledger and photograph use existing dockside archive entries; the letter and recorder are direct boat inspections. Reads persist separately from sonar-site inspection and do not create chart marks or sea disturbance.
- A fog-of-war regional chart that unlocks a region only after physical entry, plots the vessel locally and marks only Sounding Rig-discovered sites; it does not provide GPS, compass or inter-region routes.
- Five manual JSON save slots, backup recovery, a separate autosave file, schema migrations, and autosave lifecycle/checkpoint triggers.

### Recent major update additions

- **Art Pack & Presentation (`93` runtime PNGs in `Assets/_Project/Resources/Art/`):** painted title backdrop, nautical chart background, workboat card, 8 NPC/protagonist dialogue portraits, 6 regional mood plates, 8 historical artifacts, 8 equipment & supply items, 8 seafood/creature sprites, 6 legendary creature cards, 14 total black silhouette PNGs (`Art/silhouettes/`), 6 structures, 8 procedural maritime UI icons, and 18 procedural junk/bait/rod/net/boat-upgrade icons — centralized through `GameArtCatalog` and auto-configured by `ConceptAndUiArtImporter`.
- **Mythical & Legendary Creatures (`6` legends):** *Oarfish Sovereign*, *Blackrock Wyrm*, *Shoals Kraken*, *The Bell-Keeper*, *The Pale Leviathan*, and *The Trench Lantern* integrated with `MythicalCreatureEncounterDirector` and the progressive `[C]` catalog & black silhouettes.
- **Caught Fish 3D Model & Trophy Card:** `CaughtFishVisualPresenter` spawns a rotating, collider-free procedural 3D specimen prop above deck (distinct fish, crustacean, squid, kelp, and junk geometry) alongside a painterly catch card on landing.
- **Gear, Junk & Upgrade Catalog (`24` entries):** junk debris, bait upgrades (`1.00×`–`1.45×` quality bonus, reduced junk snagging), rods, nets, tackle, and boat upgrades via `GearAndJunkCatalogPolicy`.
- **Catch Freshness & Ice-Hold:** `CatchFreshnessMonitor` tracks spoilage with ice-pack (`-70%`) and kelp packing (`-30%`) bonuses across `Prime`, `Fresh`, `Soft`, and `Spoiled` grades.
- **Fish Bounties & Batch Orders (`B`):** 5 trophy bounties and 5 bulk market deliveries wired directly to `SpatialCargoHold` and `EconomyWalletController`.
- **Main Story (Acts I–IV) & 8 Side Quests (`L`):** `QuestCatalogAndTrackerPolicy` and `QuestLogOverlay` synced with `GreyhavenQuestController` inside existing save data.
- **Voyage Rank & Unified Coordinator:** `MajorUpdateCoordinator` links landed catches to side-quest progress, catch-streak multipliers (up to `+25%`), bilge warnings, and 5 Voyage Ranks (`Deckhand` → `Abyssal Watcher`).
- **New Player Guide (`F1`):** 6-step auto-advancing interactive onboarding card persisted in `PlayerPrefs`, paired with [New Player Guide](docs/01_GAME_DESIGN/NEW-PLAYER-GUIDE.md).
- **Seamanship & Survival:** smoothed low-speed rudder authority, sea-state camera damping with `ReducedMotion` tilt gating, **Foghorn echoes (`H`)**, and **Bilge pump & flooding (`P`)**.
- **Maritime Horror & Tiered VFX:** **Phantom short-wave radio (`V`)** with canon `11.0s` deep-water echo delay, distant fog apparitions & subtle compass drift, deck anomalies (`ColdSpot` down to `-7.5°C`, `PhantomBell`, `WrongDepthEcho`, `BioluminescentWake`, `HullKnock`), and procedural screen-space VFX (`Minor` → `Abyssal`) honoring `ReducedMotion`.
- Full summary: [Major Update Release Notes](docs/13_PRODUCTION_MANAGEMENT/MAJOR-UPDATE-RELEASE-NOTES.md).

## Save and load foundation

Runtime saves are stored outside the project in `Application.persistentDataPath/Saves/`:

- `slot_01.json` through `slot_05.json`
- `autosave.json`
- corresponding `.bak` recovery files

Save schema v10 preserves boat transform/velocity, cargo (including sale quantity and estimated catch-depth provenance), vessel condition, daily salvage depletion, sea time, weather intensity and remaining duration, weather cooldown, hallucination cooldown, pending seabird events, the latest omen, maritime incident countdown/caption/hush/false-light state, Sounding Rig discoveries and opportunities, acoustic hearing history, separately inspected survey-site and historical-artifact IDs, bounded per-NPC relationship-event memory, physically visited chart regions, and the integer-cent USD wallet with permanent semantic transaction IDs plus a 256-entry recent UUID-operation ledger. Schema v9 and older saves migrate; legacy catch depth is initialized to 0 (unknown). Save participants are discovered by the scene coordinator.

The title/pause front end includes a player-facing manual save/load screen for five slots plus the separate autosave. It also presents a skippable in-world opening record on first launch, a fresh-voyage prologue when no save can be restored, and a short camera/name-card introduction before each resident's first dialogue in a session; the opening record can be replayed from the title menu. Cross-scene restore, mid-dialogue resume, and persistence adapters for future creature/population/quest/economy systems are not complete.

## Project status and verification boundary

The repository contains a connected prototype, not a complete 20-hour game. Full creature AI and population simulation, an interconnected regional travel network, the complete quest campaign, and site-specific physical hazard simulations remain incomplete. The economy is now connected in source: the generated 155-item seafood catalogue, catch legality and provenance, harvest permits, destination-specific market stock/pricing, atomic sales and purchases, fuel, repairs, equipment, contracts, research and expedition telemetry use the existing vessel, cargo, NPC and save systems. Greyhaven is the only generated market scene; physical terminals in the other destinations, Unity runtime validation and measured expedition-balance playtests remain open. Deep-ocean site markers are survey evidence; they do not yet implement the heat/chemistry/pressure/entanglement effects of vents, seeps, hydrates, brine pools, or wreck hazards.

The repository currently contains **76 Edit Mode** and **2 Play Mode** test files plus static scaffold and safeguard checks (`validate_project.py`, `validate_safeguards.py --self-test`). Step-by-step clean-import, `.meta` / `packages-lock.json` generation, and Windows build verification are tracked in [Unity 6.3 Release Checklist](docs/14_TESTING_AND_QUALITY/UNITY-6-3-RELEASE-CHECKLIST.md).

The static checks are:

```bash
python tools/validate_project.py
python tools/validate_csharp.py
python tools/validate_safeguards.py --self-test
```

The existing GitHub Actions workflow runs repository-integrity, C# syntax and safeguard checks. Those checks are **not** a Unity compilation or player build. A separate manually dispatched [Unity verification workflow](.github/workflows/unity-verification.yml) runs the full Edit/Play Mode suite and, after tests pass, creates a Windows Development Build on a locally licensed Windows self-hosted runner. The Unity license stays on that runner and is not passed through repository secrets. Setup instructions and the acceptance boundary are documented in [Unity Playable Validation](docs/14_TESTING_AND_QUALITY/UNITY-PLAYABLE-VALIDATION.md).

A successful automated build proves that Unity compiled and packaged the project in the runner environment. The resulting Windows artifact must still be launched and played on a Windows machine before the project can be called manually play-verified.

## Repository safeguards

The repository includes code-owner review routing, a pull-request checklist, least-privilege/pinned GitHub Actions, weekly Dependabot checks for GitHub Actions, a security reporting policy, and a repository safeguard validator.

Run **python tools/validate_safeguards.py --self-test** locally. Read [Repository Safeguards](docs/14_TESTING_AND_QUALITY/REPOSITORY-SAFEGUARDS.md) for the automated coverage, limitations, and required GitHub main-branch ruleset. Branch protection and GitHub secret-scanning settings must still be enabled in repository Settings by an administrator; committing files does not activate those account-level controls.

## Production target and agent instructions

The current production baseline targets a commercial Windows release around **November 2028**, using a 24-month planning horizon and an assumed 25–40 development hours per week. This is an estimate, not a guaranteed ship date. The aggressive scenario is 18–20 months; the conservative contingency is 30–36 months. The game targets 20+ hours of play, subject to validation through a complete vertical slice and playtesting.

- [Repository-wide coding agent instructions](AGENTS.md)
- [GitHub Copilot instructions](.github/copilot-instructions.md)
- [Development Roadmap](docs/13_PRODUCTION_MANAGEMENT/DEVELOPMENT-ROADMAP.md)
- [Production Plan](docs/13_PRODUCTION_MANAGEMENT/PRODUCTION-PLAN.md)
- [Project Milestones](docs/13_PRODUCTION_MANAGEMENT/PROJECT-MILESTONES.md)
- [Implementation Audit](docs/13_PRODUCTION_MANAGEMENT/IMPLEMENTATION-AUDIT.md)
- [Task Backlog](docs/13_PRODUCTION_MANAGEMENT/TASK-BACKLOG.md)
- [Feature Priorities](docs/13_PRODUCTION_MANAGEMENT/FEATURE-PRIORITIES.md)
- [AI-Assisted Development Workflow](docs/13_PRODUCTION_MANAGEMENT/AI-ASSISTED-DEVELOPMENT.md)

AI agents must read `AGENTS.md` before modifying the project. Planned content and documented mechanics are not implementation evidence; report only tests and builds actually executed.

## Design and technical references

- [New Player Guide](docs/01_GAME_DESIGN/NEW-PLAYER-GUIDE.md)
- [Major Update Release Notes](docs/13_PRODUCTION_MANAGEMENT/MAJOR-UPDATE-RELEASE-NOTES.md)
- [Unity 6.3 Release Checklist](docs/14_TESTING_AND_QUALITY/UNITY-6-3-RELEASE-CHECKLIST.md)
- [Game Design Document](docs/01_GAME_DESIGN/GAME-DESIGN-DOCUMENT.md)
- [World Bible](docs/02_LORE_AND_WORLD/WORLD-BIBLE.md)
- [Lore Guide](docs/02_LORE_AND_WORLD/LORE.md)
- [Island History](docs/02_LORE_AND_WORLD/ISLAND-HISTORY.md) · [Timeline](docs/02_LORE_AND_WORLD/TIMELINE.md)
- [Supernatural Lore](docs/02_LORE_AND_WORLD/SUPERNATURAL-LORE.md)
- [Character Arcs](docs/03_STORY_AND_NARRATIVE/CHARACTER-ARCS.md)
- [Maritime Horror Director](docs/06_GAMEPLAY_SYSTEMS/MARITIME-HORROR-DIRECTOR.md)
- [Save and Load](docs/06_GAMEPLAY_SYSTEMS/SAVE-AND-LOAD.md)
- [Boat Movement and Hydrodynamics](docs/06_GAMEPLAY_SYSTEMS/BOAT-MOVEMENT.md)
- [Sounding Rig algorithms](docs/07_GAME_RULES_AND_BALANCING/SOUNDING-RIG-ALGORITHMS.md)
- [Technical Design](docs/08_TECHNICAL_DESIGN/TECHNICAL-DESIGN-DOCUMENT.md)
- [Deep-Ocean Survey Implementation](docs/08_TECHNICAL_DESIGN/DEEP-OCEAN-SURVEY-IMPLEMENTATION.md)
- [Testing Strategy](docs/14_TESTING_AND_QUALITY/TESTING-STRATEGY.md)
- [Documentation Index](docs/README.md)

Documents distinguish established science, engineering approximations, designer tuning, placeholders, and fictional anomalies. A design specification does not mean its system has been implemented.

## Local machine data and generated files

Unity editor output and local machine state must stay outside version control. The repository ignore rules exclude Unity `Library/`, `Temp/`, `Obj/`, `Logs/`, build folders, editor caches, local environment files, and common signing/key files. Keep Unity `.meta` files tracked because their GUIDs are part of asset identity.

Runtime saves are written under Unity's `Application.persistentDataPath/Saves/`, outside the project source tree. Do not commit player saves, local diagnostic logs, real credentials, signing certificates, private keys, or machine-specific path inventories.

If a real credential is accidentally committed, revoke or rotate it and assess all affected history. A current-branch deletion alone does not remove earlier copies. Follow the destructive-operation safeguards in `AGENTS.md`; do not rewrite shared history without an explicit, carefully scoped procedure.

### Greyhaven narrative content update — 2026-11-13

The four resident conversations now contain a connected but deliberately unresolved evidence thread: the silent bell's log history, unusual cold-centred catches, unexplained hull scoring, and an empty but untorn net. Each clue is recorded in Yarn state and can be compared through resident dialogue. Personal details further distinguish the Harbourmaster, Mara, Tomas and Inez. This is authored dialogue content; it does not mean the full quest campaign or the Choir's cause is implemented. Yarn/Unity runtime verification remains pending.

- Deterministic Greyhaven decorative artifact dressing across the harbour, village, estuary, lighthouse and outer-channel wreck; these visual props remain static and non-interactive.

- [Regional Histories and Maritime Tales](docs/05_WORLD_AND_LEVEL_DESIGN/REGIONAL-HISTORIES-AND-MARITIME-TALES.md)
- [Historical Artifacts and Archival Evidence](docs/05_WORLD_AND_LEVEL_DESIGN/HISTORICAL-ARTIFACTS-AND-ARCHIVAL-EVIDENCE.md)