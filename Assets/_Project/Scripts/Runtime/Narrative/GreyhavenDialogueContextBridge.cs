using UnityEngine;
using Yarn.Unity;
using WhereTheSoundingsEnd.World;

namespace WhereTheSoundingsEnd.Narrative
{
    /// <summary>
    /// Pushes live world/vessel context into Yarn variables before resident dialogue starts
    /// so dialogue lines can react to harshness, hull damage, cargo load, and active threats.
    /// Does not modify any saved NPC or clue contract variables.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class GreyhavenDialogueContextBridge : MonoBehaviour
    {
        public const string HarshnessVar = "$world_harshness";
        public const string HullIntegrityVar = "$vessel_hull_integrity";
        public const string CargoCountVar = "$vessel_cargo_count";
        public const string PredatorAlertVar = "$predator_nearby";

        [SerializeField] private DialogueRunner dialogueRunner;
        [SerializeField] private SeaStateDirector seaState;
        [SerializeField] private VesselConditionController vesselCondition;
        [SerializeField] private MaritimeEventDirector eventDirector;
        [SerializeField] private WhereTheSoundingsEnd.Inventory.SpatialCargoHold cargoHold;

        public void SyncContextToDialogue(bool predatorNearby)
        {
            if (dialogueRunner == null || dialogueRunner.VariableStorage == null) return;
            var storage = dialogueRunner.VariableStorage;

            float harshness = eventDirector != null ? eventDirector.CurrentHarshness : 0f;
            float hull = vesselCondition != null ? vesselCondition.HullIntegrity : 100f;
            float cargoCount = cargoHold != null ? cargoHold.Placements.Count : 0f;

            storage.SetValue(HarshnessVar, harshness);
            storage.SetValue(HullIntegrityVar, hull);
            storage.SetValue(CargoCountVar, cargoCount);
            storage.SetValue(PredatorAlertVar, predatorNearby);
        }
    }
}
