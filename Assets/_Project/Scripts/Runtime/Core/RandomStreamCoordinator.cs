using UnityEngine;
using WhereTheSoundingsEnd.Persistence;

namespace WhereTheSoundingsEnd.Core
{
    /// <summary>
    /// Scene-level owner of deterministic, save-persistent PCG32 streams.
    /// Automatically discovered by SaveGameCoordinator via ISaveParticipant.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class RandomStreamCoordinator : MonoBehaviour, ISaveParticipant, ISaveDataValidator
    {
        [SerializeField] private string initialWorldSeed = string.Empty;
        [SerializeField] private bool showDebugSeedOverlay;

        private SeededRandomRegistry _registry;
        private GUIStyle _cachedSeedStyle;

        public string WorldSeed => Registry.WorldSeed;

        public SeededRandomRegistry Registry
        {
            get
            {
                if (_registry == null)
                    _registry = new SeededRandomRegistry(initialWorldSeed);
                return _registry;
            }
        }

        public Pcg32Random GetStream(string streamId)
        {
            return Registry.GetStream(streamId);
        }

        public Pcg32Random CreateKeyed(string eventKey)
        {
            return SeededRandomRegistry.CreateKeyed(Registry.WorldSeed, eventKey);
        }

        public void SetShowDebugSeedOverlay(bool visible)
        {
            showDebugSeedOverlay = visible;
        }

        private void OnGUI()
        {
            if (!showDebugSeedOverlay && !Debug.isDebugBuild) return;
            if (_cachedSeedStyle == null)
            {
                _cachedSeedStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 11,
                    alignment = TextAnchor.LowerRight,
                    normal = { textColor = new Color(0.75f, 0.80f, 0.78f, 0.85f) }
                };
            }
            GUI.Label(
                new Rect(Screen.width - 300f, Screen.height - 20f, 288f, 18f),
                "SEED: " + Registry.WorldSeed,
                _cachedSeedStyle);
        }

        public void CaptureSaveData(SaveGameData data)
        {
            Registry.CaptureSaveData(data);
        }

        public bool TryValidateSaveData(SaveGameData data, out string error)
        {
            return Registry.TryValidateSaveData(data, out error);
        }

        public void RestoreSaveData(SaveGameData data)
        {
            Registry.RestoreSaveData(data);
        }
    }
}
