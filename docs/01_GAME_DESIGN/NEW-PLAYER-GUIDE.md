# New Player Guide

> Project: WHERE THE SOUNDINGS END  
> Status: Working baseline  
> Owner: Game Design & Onboarding  
> Version: 0.1  
> Last reviewed: 2026-12-25

Welcome aboard. You are running a working fishing boat out of **Greyhaven**, a harbour town perched upslope from an old inlet. Your job is simple on paper: read the water, haul legal catches, keep your boat seaworthy, and make sense of what the charts no longer agree on.

This guide is **spoiler-free**. It covers your first five minutes on the water, every core control, how to read the HUD, basic survival and economy habits, and a brief overview of the six regions.

---

## Your First 5 Minutes

1. **Cast Off from Greyhaven**  
   Use `WASD` to leave the dock and move through Greyhaven's sheltered harbour waters. Inside roughly 45 metres of harbour, conditions stay forgiving while you get a feel for the helm.
2. **Check the Chart & Readiness (`M` / `F2`)**  
   Open the regional chart with `M` to orient yourself and confirm your permits before venturing beyond the outer marker. Press `F2` to open **Settings & Expedition Readiness**, which checks your hull, engine, fuel, bait, and whether outer waters are marked **CLEARED** or **HOLD**.
3. **Fish & Play the Timing Bar (`F` / `Space`)**  
   Over a fishing ground, press `F` to begin fishing. When the **sweet-spot timing bar** and **line tension bar** appear above the bottom of the screen, watch the moving marker and press `Space` or `F` when it passes through the highlighted green-teal window. Keep an eye on the tension bar beneath it—pushing too hard turns it from `PLAYING LINE` to `LINE STRAINING`.
4. **Stow the Catch in Your Cargo Hold (`I`)**  
   Open your spatial cargo hold with `I` to arrange landed fish, supplies, and equipment. Press `R` while holding a selected item in the hold to rotate it and fit more into your grid.
5. **Review Your Field Journal (`J`)**  
   Open the Field Journal with `J` to track discovered specimens, sounding findings, and archive notes. Unread entries count toward your regional ledger.
6. **Return to Mara, Tomas, and Inez**  
   Head back into Greyhaven before dusk or before your fuel dips low:
   - **Mara** (Fishmonger / Market): Sell ordinary, legal catches for coin. She will not buy aberrant or quest-critical specimens as regular market fish.
   - **Tomas** (Boat Mechanic / Repair Shed): Inspect wear and repair your hull and engine before heading into rougher water.
   - **Inez** (Net Mender): Restock bait and keep your fishing gear sorted for the next run.

---

## Controls

| Key | Action | Context |
|---|---|---|
| `WASD` | Helm / steer boat | On the water |
| `F` | Start fishing / set hook | Over water or during a hook window |
| `Space` | Set hook / advance dialogue | Fishing hook window (`SET HOOK [SPACE / F]`) or dialogue |
| `I` | Toggle Cargo Hold (Inventory) | In harbour or at sea |
| `J` | Toggle Field Journal | In harbour or at sea (also closes with `Esc`) |
| `M` | Toggle Regional Chart | In harbour or at sea (also closes with `Esc`) |
| `R` | Rotate selected cargo / prevent active event | Rotates item in Cargo Hold; responds to active maritime events when outside the hold |
| `F1` | Quick Guide | Opens/toggles the new-player reference guide |
| `F2` | Settings & Expedition Readiness | Cycles graphics tier, haptics, reduced motion, world seed, controls bar, volume, and live readiness report |
| `Esc` | Close active overlay or menu | Closes Cargo Hold, Field Journal, Chart, or dockside menus |

*Additional helm & dockside actions shown on the compact controls strip:* `E` Interact, `G` Dredge, `Q` Sonar, and `1–5` to choose dialogue options.

---

## Reading the HUD

- **Sweet-Spot Timing Bar (above the tension bar)**  
  Appears during a hook window or active fight. A bright vertical marker sweeps across the bar; aim to hit `Space` or `F` inside the shaded teal window for a clean set and steadier fight.
- **Line Tension Bar (bottom-center during fishing)**  
  Shows how close your line is to snapping. Calm white means safe control (`PLAYING LINE`); warning amber and critical red signal heavy strain (`LINE STRAINING`).
- **Pacing & Warning Lead-Time Badge (top-center)**  
  Displays two live readings side by side:
  - **Pressure band & percentage**: `PRESSURE` rises as risk builds, shifting from muted text to warning amber (**Strained**) and red (**Critical**), paired with a sonar or hazard icon.
  - **Sea tension & warning window**: Shows the current water band (`Sheltered Waters`, `Uneasy Swell`, `Strained Reach`, `Hostile Sea`, or `Abyssal Dread`) and an approximate lead time before a hazard peaks—from `~13.5s warning` in sheltered water down to a hard floor of `~3.5s warning` in harsher seas.
- **Diegetic Mood Cues (lower-center italic text)**  
  When sea state, hull wear, fuel, predators, or artifacts shift, the game surfaces brief bracketed atmosphere notes (for example, `[MOOD] ...`) instead of loud arcade pop-ups. Treat them as early nautical warnings.
- **Region-Entry Nameplate (upper-center)**  
  Entering a new region briefly fades in a compass icon, the region's name, and a short summary of what defines that water.
- **Caught Fish Card**  
  Landing a catch displays its icon, identity, and basic status so you can tell at a glance whether you have pulled an ordinary market fish, a new Field Journal specimen, or something marked **ABERRANT**.

---

## Survival & Economy Tips

- **Keep a Fuel Margin**  
  Treat **45% fuel** as your turnaround line for outer trips. Below **20%**, only a low-power reserve remains, and the `F2` Readiness drawer flags a critical warning.
- **Watch Hull & Engine Wear**  
  Below **65% hull integrity**, outer squalls risk breaching your boat. Below **35% hull** or **40% engine condition**, thrust, steering authority, and survivability drop sharply—repair at **Tomas's shed** before sailing far.
- **Respect the Dark**  
  Night itself is manageable close to harbour, but **night paired with harsh waters** raises predator activity and pushes your `F2` risk score up. If the drawer says **Outer waters: HOLD**, run a shorter loop or wait for daylight.
- **Know Legal vs. Aberrant Catches**  
  - Ordinary sales at Mara's market require catches that are **legal**: taken from a recognized fishing ground inside the species' range, at or above the minimum landing weight, using permitted gear/techniques, and with any required harvest permit.
  - **Aberrant** and quest-critical catches are **not eligible for ordinary sale** at the fish market. Keep them in your hold for the Harbourmaster or journal records rather than expecting quick coin.
  - **The Hollow Trench** is closed to unpermitted harvesting—expect heavy fines if you fish there without the required permit.
- **Check Port Prices Before You Haul**  
  Each of the six regions pays different multipliers depending on the seafood class. Don't dump everything out of habit if you're already planning a run toward a port that pays more for your catch:
  - **Greyhaven** pays solid baseline rates across most everyday catches.
  - **The Shallows** and **The Drowned Parish** lean higher on select shallow/local classes.
  - **Blackrock Reach**, **The Outer Shoals**, and **The Hollow Trench** increasingly favour deeper or offshore catches—but carry steeper risk and fuel burn to reach.

---

## Greyhaven & the Six Regions (Spoiler-Free)

| Region | Feel & Risk | What to Expect |
|---|---|---|
| **Greyhaven** | Sheltered harbour (starting zone) | Working docks upslope from the old inlet, anchored by the west-headland lighthouse. Home to Mara's market, Tomas's repair shed, Inez's net bench, and the Harbourmaster. |
| **The Shallows** | Gentle coastal water | Working reef flats and the Glass Channel where shifting currents test old charts—ideal for your first real fishing loops and learning ordinary sea baselines. |
| **Blackrock Reach** | Moderate, enclosed water | Basalt walls and the Glass Cave where natural tide echoes complicate sonar and sounding returns until verified by bearing. |
| **The Outer Shoals** | Exposed, rougher banks | Open flats north of the Long Ridge scattered with drifted markers and older survey plates. Bring plenty of fuel and a sound hull. |
| **The Drowned Parish** | Sombre, submerged ruins | The flooded lower district abandoned decades ago. Quiet, tangled structures reward patient navigation and careful record-keeping. |
| **The Hollow Trench** | Deep, unforgiving canyon edge | The farthest and harshest water on the chart, where reliable soundings begin to give way. Unpermitted harvesting is closed here—treat every trip as a major expedition. |

---

## Related Documentation

- [Core Game Loop](file:///C:/Users/Ryan%20Caspillo/.gemini/antigravity/scratch/WHERE-THE-SOUNDINGS-END/docs/01_GAME_DESIGN/CORE-GAME-LOOP.md)
- [Game Design Document](file:///C:/Users/Ryan%20Caspillo/.gemini/antigravity/scratch/WHERE-THE-SOUNDINGS-END/docs/01_GAME_DESIGN/GAME-DESIGN-DOCUMENT.md)
- [Player Experience](file:///C:/Users/Ryan%20Caspillo/.gemini/antigravity/scratch/WHERE-THE-SOUNDINGS-END/docs/01_GAME_DESIGN/PLAYER-EXPERIENCE.md)
