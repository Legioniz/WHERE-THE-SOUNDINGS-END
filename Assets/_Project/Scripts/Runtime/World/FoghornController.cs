using UnityEngine;
using UnityEngine.InputSystem;

namespace WhereTheSoundingsEnd.World
{
    /// <summary>
    /// Vessel foghorn controller bound to the H key. Computes acoustic echo delay back to
    /// Greyhaven harbour origin (0, 0, 0) or the nearest active beacon transform, publishes
    /// an acoustic signal on the world bus, and displays a diegetic echo notice via OnGUI.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class FoghornController : MonoBehaviour
    {
        private const float CooldownSeconds = 4.5f;
        private const float BlastDecayWindowSeconds = 25f;
        private const float NoticeVisibleDurationSeconds = 5.5f;
        private const string ListeningMessage = "FOGHORN SOUNDED · LISTENING...";

        [Header("References")]
        [SerializeField] private SeaStateDirector seaState;
        [SerializeField] private Transform[] activeBeacons = System.Array.Empty<Transform>();

        [Header("Tuning")]
        [SerializeField, Min(1f)] private float speedOfSoundMetersPerSec = FoghornAndBeaconPolicy.DefaultSpeedOfSoundMetersPerSec;
        [SerializeField, Min(0.5f)] private float blastCooldownSeconds = CooldownSeconds;
        [SerializeField, Min(1f)] private float noticeDurationSeconds = NoticeVisibleDurationSeconds;

        private float cooldownRemaining;
        private float echoCountdown;
        private float noticeRemaining;
        private float timeSinceLastBlast;
        private int consecutiveBlasts;
        private float attractionRisk;
        private float lastEchoDelaySeconds;
        private float lastEchoIntensity;
        private bool echoPending;
        private string pendingEchoNote = string.Empty;
        private string lastEchoNote = string.Empty;
        private string displayedNotice = string.Empty;

        private GUIStyle panelStyle;
        private GUIStyle labelStyle;
        private GUIStyle subLabelStyle;
        private Texture2D panelTexture;
        private Texture2D borderTexture;

        public bool CanBlast => cooldownRemaining <= 0f;
        public float AttractionRisk => attractionRisk;
        public string LastEchoNote => lastEchoNote;
        public float LastEchoDelaySeconds => lastEchoDelaySeconds;
        public float LastEchoIntensity => lastEchoIntensity;
        public float CooldownRemaining => cooldownRemaining;
        public int ConsecutiveBlasts => consecutiveBlasts;

        public void Configure(SeaStateDirector director, Transform[] beacons = null)
        {
            seaState = director;
            if (beacons != null)
                activeBeacons = beacons;
        }

        private void Awake()
        {
            if (seaState == null)
                seaState = FindFirstObjectByType<SeaStateDirector>();
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (IsFinite(dt) && dt > 0f)
            {
                if (cooldownRemaining > 0f)
                    cooldownRemaining = Mathf.Max(0f, cooldownRemaining - dt);

                timeSinceLastBlast += dt;
                if (consecutiveBlasts > 0 && timeSinceLastBlast >= BlastDecayWindowSeconds)
                {
                    consecutiveBlasts = Mathf.Max(0, consecutiveBlasts - 1);
                    timeSinceLastBlast = 0f;
                    attractionRisk = FoghornAndBeaconPolicy.CalculatePredatorAttractionRisk(
                        consecutiveBlasts, ReadSeaDisturbance01());
                }

                if (echoPending)
                {
                    echoCountdown -= dt;
                    if (echoCountdown <= 0f)
                    {
                        echoPending = false;
                        lastEchoNote = pendingEchoNote;
                        displayedNotice = pendingEchoNote;
                        noticeRemaining = noticeDurationSeconds;
                    }
                }
                else if (noticeRemaining > 0f)
                {
                    noticeRemaining = Mathf.Max(0f, noticeRemaining - dt);
                    if (noticeRemaining <= 0f)
                        displayedNotice = string.Empty;
                }
            }

            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.hKey.wasPressedThisFrame && CanBlast)
            {
                BlastFoghorn();
            }
        }

        /// <summary>
        /// Sounds the vessel foghorn if off cooldown. Safe against null dependencies
        /// and non-finite world positions.
        /// </summary>
        public bool BlastFoghorn()
        {
            if (!CanBlast)
                return false;

            float safeCooldown = IsFinite(blastCooldownSeconds) && blastCooldownSeconds > 0f
                ? blastCooldownSeconds
                : CooldownSeconds;
            cooldownRemaining = safeCooldown;

            consecutiveBlasts++;
            timeSinceLastBlast = 0f;

            float disturbance = ReadSeaDisturbance01();
            float fogDensity01 = ReadFogDensity01();
            attractionRisk = FoghornAndBeaconPolicy.CalculatePredatorAttractionRisk(consecutiveBlasts, disturbance);

            Vector3 vesselPosition = SanitizeVector3(transform.position);
            Vector3 vesselForward = SanitizeForward(transform.forward);
            Vector3 targetPosition = ResolveEchoTargetPosition(vesselPosition);

            Vector3 toTarget = new Vector3(
                targetPosition.x - vesselPosition.x,
                0f,
                targetPosition.z - vesselPosition.z);

            float distance = toTarget.magnitude;
            if (!IsFinite(distance))
                distance = 0f;

            float relativeAngle = distance > 0.001f
                ? Vector3.SignedAngle(vesselForward, toTarget.normalized, Vector3.up)
                : 0f;

            lastEchoDelaySeconds = FoghornAndBeaconPolicy.CalculateEchoDelaySeconds(distance, speedOfSoundMetersPerSec);
            lastEchoIntensity = FoghornAndBeaconPolicy.CalculateEchoIntensity(distance, fogDensity01);
            pendingEchoNote = FoghornAndBeaconPolicy.FormatEchoBearingNote(distance, relativeAngle);
            lastEchoNote = pendingEchoNote;

            echoPending = true;
            echoCountdown = lastEchoDelaySeconds;
            displayedNotice = ListeningMessage;
            noticeRemaining = lastEchoDelaySeconds + noticeDurationSeconds;

            double timestamp = seaState != null ? seaState.ElapsedGameSeconds : Time.unscaledTimeAsDouble;
            AcousticEventBus.Publish(new AcousticSignal(
                "foghorn_blast",
                AcousticEventKind.SoundingPulse,
                string.Empty,
                vesselPosition,
                Mathf.Clamp01(0.65f + attractionRisk * 0.35f),
                Mathf.Max(300f, distance + 150f),
                timestamp));

            return true;
        }

        private Vector3 ResolveEchoTargetPosition(Vector3 vesselPosition)
        {
            Vector3 bestTarget = Vector3.zero;
            float bestDistSq = (bestTarget - vesselPosition).sqrMagnitude;
            if (!IsFinite(bestDistSq))
                bestDistSq = float.MaxValue;

            if (activeBeacons == null || activeBeacons.Length == 0)
                return bestTarget;

            for (int i = 0; i < activeBeacons.Length; i++)
            {
                Transform beacon = activeBeacons[i];
                if (beacon == null || !beacon.gameObject.activeInHierarchy)
                    continue;

                Vector3 candidate = beacon.position;
                if (!IsFiniteVector3(candidate))
                    continue;

                float distSq = (candidate - vesselPosition).sqrMagnitude;
                if (IsFinite(distSq) && distSq < bestDistSq)
                {
                    bestDistSq = distSq;
                    bestTarget = candidate;
                }
            }

            return bestTarget;
        }

        private float ReadSeaDisturbance01()
        {
            if (seaState == null)
                return 0f;

            float value = seaState.SeaDisturbance;
            return IsFinite(value) ? Mathf.Clamp01(value) : 0f;
        }

        private static float ReadFogDensity01()
        {
            float density = RenderSettings.fogDensity;
            if (!IsFinite(density) || density <= 0f)
                return 0f;

            return Mathf.Clamp01(density / 0.04f);
        }

        private static Vector3 SanitizeVector3(Vector3 value)
        {
            return IsFiniteVector3(value) ? value : Vector3.zero;
        }

        private static Vector3 SanitizeForward(Vector3 forward)
        {
            if (!IsFiniteVector3(forward))
                return Vector3.forward;

            Vector3 flat = new Vector3(forward.x, 0f, forward.z);
            return flat.sqrMagnitude > 0.0001f ? flat.normalized : Vector3.forward;
        }

        private static bool IsFiniteVector3(Vector3 v)
        {
            return IsFinite(v.x) && IsFinite(v.y) && IsFinite(v.z);
        }

        private static bool IsFinite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }

        private void EnsureGuiStyles()
        {
            if (panelStyle != null && labelStyle != null && subLabelStyle != null)
                return;

            if (panelTexture == null)
            {
                panelTexture = new Texture2D(1, 1);
                panelTexture.hideFlags = HideFlags.HideAndDontSave;
                panelTexture.SetPixel(0, 0, GameColorSystem.UiPanelBackground);
                panelTexture.Apply();
            }

            if (borderTexture == null)
            {
                borderTexture = new Texture2D(1, 1);
                borderTexture.hideFlags = HideFlags.HideAndDontSave;
                borderTexture.SetPixel(0, 0, GameColorSystem.UiPanelBorder);
                borderTexture.Apply();
            }

            panelStyle = new GUIStyle(GUI.skin.box)
            {
                padding = new RectOffset(14, 14, 8, 8)
            };
            panelStyle.normal.background = panelTexture;

            labelStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 13,
                fontStyle = FontStyle.Bold,
                wordWrap = false
            };
            labelStyle.normal.textColor = GameColorSystem.UiSonarReturn;

            subLabelStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 10,
                fontStyle = FontStyle.Normal,
                wordWrap = false
            };
            subLabelStyle.normal.textColor = GameColorSystem.UiTextMuted;
        }

        private void OnGUI()
        {
            if (string.IsNullOrEmpty(displayedNotice) && !echoPending)
                return;

            EnsureGuiStyles();

            const float width = 340f;
            const float height = 46f;
            Rect rect = new Rect((Screen.width - width) * 0.5f, 152f, width, height);

            Color previousColor = GUI.color;
            GUI.color = Color.white;
            GUI.DrawTexture(new Rect(rect.x - 1f, rect.y - 1f, rect.width + 2f, rect.height + 2f), borderTexture);
            GUI.Box(rect, GUIContent.none, panelStyle);

            if (echoPending)
            {
                labelStyle.normal.textColor = GameColorSystem.UiTextPrimary;
                GUI.Label(new Rect(rect.x + 8f, rect.y + 6f, rect.width - 16f, 20f), displayedNotice, labelStyle);
                subLabelStyle.normal.textColor = GameColorSystem.UiTextMuted;
                GUI.Label(
                    new Rect(rect.x + 8f, rect.y + 24f, rect.width - 16f, 16f),
                    $"AWAITING RETURN ({Mathf.Max(0f, echoCountdown):0.0}s)",
                    subLabelStyle);
            }
            else
            {
                Color accent = attractionRisk >= 0.75f
                    ? GameColorSystem.UiCritical
                    : attractionRisk >= 0.4f
                        ? GameColorSystem.UiWarning
                        : GameColorSystem.UiSonarReturn;

                labelStyle.normal.textColor = accent;
                GUI.Label(new Rect(rect.x + 8f, rect.y + 6f, rect.width - 16f, 20f), displayedNotice, labelStyle);

                string riskTag = attractionRisk >= 0.75f
                    ? "HIGH ATTRACTION"
                    : attractionRisk >= 0.4f
                        ? "ELEVATED DRAW"
                        : "FAINT DRAW";
                subLabelStyle.normal.textColor = GameColorSystem.UiTextMuted;
                GUI.Label(
                    new Rect(rect.x + 8f, rect.y + 24f, rect.width - 16f, 16f),
                    $"DELAY {lastEchoDelaySeconds:0.00}s · SIGNAL {Mathf.RoundToInt(lastEchoIntensity * 100f)}% · {riskTag}",
                    subLabelStyle);
            }

            GUI.color = previousColor;
        }

        private void OnDestroy()
        {
            if (panelTexture != null)
            {
                Destroy(panelTexture);
                panelTexture = null;
            }
            if (borderTexture != null)
            {
                Destroy(borderTexture);
                borderTexture = null;
            }
        }
    }
}
