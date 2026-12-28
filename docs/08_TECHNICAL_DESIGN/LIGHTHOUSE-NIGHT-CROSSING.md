# Lighthouse Night Crossing

> Project: WHERE THE SOUNDINGS END
> Status: Source implemented; Unity acceptance pending
> Owner: Project lead
> Version: 0.1

## Player promise

The Lighthouse Keeper's side contract is a deliberate night crossing. Darkness alone is not completion. The player prepares a seaworthy vessel at the main dock, departs after dusk, crosses the harbour approach, and moors at the Western Lighthouse while maintaining the existing readiness band.

## Authored route contract

| Route point | X/Z | Access radius |
|---|---:|---:|
| Main Dock departure | (0, 12) | 26 m |
| Western Lighthouse arrival | (-86, -22) | 27 m |

The player must be at or below 0.85 m/s to arm departure or complete arrival. The generated DocksideHub reads these same route constants.

## Preconditions and transitions

- The action-driven sea clock must report night.
- The vessel must pass the existing `ExpeditionReadinessPolicy.CanSafelyAttemptOuterWaters`: hull at least 65%, engine at least 60%, fuel at least 45%, and night harshness below the existing 0.65 cutoff.
- The vessel holds position at Main Dock inside its authored radius and below 0.85 m/s. This arms the crossing but awards no progress.
- The vessel must leave the Main Dock radius. Only then is the crossing active.
- The vessel must enter the Western Lighthouse radius and slow to 0.85 m/s or below while it is still night and remains ready. That completes the objective.
- Dawn or loss of readiness cancels an attempt. Returning to Main Dock while night/readiness remain valid allows retry.
- A completed Quest Log objective is authoritative and terminal.

The route stage is transient rather than separately saved. Saving mid-crossing preserves the last objective amount; a fresh attempt begins at Main Dock after loading.

## Failure cases

- Waiting at the lighthouse without first arming and leaving Main Dock never completes the contract.
- Passing the lighthouse at speed does not complete it.
- Daylight and loss of readiness abort an attempt.
- Invalid/non-finite coordinates or speeds cannot arm or complete the route.

## Verification

Edit Mode tests cover departure, route order, mooring speed, readiness loss, dawn, retry, terminal completion and invalid coordinates. Unity Play Mode must still verify the route in generated Greyhaven, real boat movement, action-clock progression, sea harshness, and Quest Log save/reload.
