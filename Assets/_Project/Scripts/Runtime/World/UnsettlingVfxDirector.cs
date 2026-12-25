using UnityEngine;
using WhereTheSoundingsEnd.CameraSystem;

namespace WhereTheSoundingsEnd.World
{
    /// <summary>
    /// Procedural, zero-shader-stripping screen-space VFX director layering minor-to-major
    /// unsettling maritime effects: feathered vignette, salt-mist grain, cold lens frost,
    /// dread pulse, cyan anomaly shimmer, radio static tear bands, distant cold lightning,
    /// and subtle atmosphere whispers. Honors ReducedMotion automatically.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class UnsettlingVfxDirector : MonoBehaviour
    {
        [SerializeField, Min(12f)] private float whisperIntervalSeconds = 32f;
        [SerializeField, Min(2f)] private float whisperDurationSeconds = 4.6f;

        private SeaStateDirector seaState;
        private DreadAndApparitionDirector dreadDirector;
        private AnomalySignatureObserver anomalyObserver;
        private PhantomRadioController phantomRadio;
        private SmartHapticsAndCameraFxController hapticsFx;

        private Texture2D vignetteTexture;
        private Texture2D frostEdgeTexture;
        private Texture2D whitePixel;
        private GUIStyle whisperStyle;

        private float nextWhisperAtTime = 18f;
        private float whisperRemaining;
        private string activeWhisper = string.Empty;
        private int whisperSeed;

        public UnsettlingVfxFrameState CurrentState { get; private set; }
        public UnsettlingVfxTier CurrentTier => CurrentState.Tier;

        private void Awake()
        {
            seaState = FindFirstObjectByType<SeaStateDirector>();
            dreadDirector = FindFirstObjectByType<DreadAndApparitionDirector>();
            anomalyObserver = FindFirstObjectByType<AnomalySignatureObserver>();
            phantomRadio = FindFirstObjectByType<PhantomRadioController>();
            hapticsFx = FindFirstObjectByType<SmartHapticsAndCameraFxController>();
            BuildTextures();
        }

        private void OnDestroy()
        {
            DestroyTex(ref vignetteTexture);
            DestroyTex(ref frostEdgeTexture);
            DestroyTex(ref whitePixel);
        }

        private static void DestroyTex(ref Texture2D tex)
        {
            if (tex == null) return;
            Destroy(tex);
            tex = null;
        }

        private void BuildTextures()
        {
            whitePixel = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            whitePixel.SetPixel(0, 0, Color.white);
            whitePixel.Apply();

            const int size = 128;
            vignetteTexture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            frostEdgeTexture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };

            Color[] vigPixels = new Color[size * size];
            Color[] frostPixels = new Color[size * size];

            for (int y = 0; y < size; y++)
            {
                float ny = (y / (float)(size - 1)) * 2f - 1f;
                for (int x = 0; x < size; x++)
                {
                    float nx = (x / (float)(size - 1)) * 2f - 1f;
                    float dist = Mathf.Sqrt(nx * nx + ny * ny);
                    float vigAlpha = Mathf.SmoothStep(0.55f, 1.38f, dist);
                    vigPixels[y * size + x] = new Color(0.02f, 0.04f, 0.055f, vigAlpha);

                    // Cold crystalline frost hugging edges/corners
                    float edge = Mathf.Max(Mathf.Abs(nx), Mathf.Abs(ny));
                    float noise = Mathf.Abs(Mathf.Sin(x * 12.9898f + y * 78.233f) * 43758.5453f) % 1f;
                    float frostAlpha = Mathf.SmoothStep(0.68f, 1.02f, edge) * (0.45f + 0.55f * noise);
                    frostPixels[y * size + x] = new Color(0.76f, 0.88f, 0.92f, frostAlpha);
                }
            }

            vignetteTexture.SetPixels(vigPixels);
            vignetteTexture.Apply();
            frostEdgeTexture.SetPixels(frostPixels);
            frostEdgeTexture.Apply();
        }

        private void Update()
        {
            if (Time.timeScale <= 0.0001f) return;

            float panic = seaState != null ? seaState.PanicLevel : 0f;
            float storm = seaState != null ? seaState.SeaDisturbance : 0f;
            bool isNight = seaState != null && seaState.IsNight;
            float dread = dreadDirector != null ? dreadDirector.CurrentDread01 : 0f;
            float anomaly = anomalyObserver != null ? anomalyObserver.AnomalyIntensity01 : 0f;
            float tempDrop = anomalyObserver != null ? anomalyObserver.TemperatureDropCelsius : 0f;
            float radio = phantomRadio != null ? phantomRadio.StaticIntensity : 0f;
            bool reducedMotion = hapticsFx != null && hapticsFx.ReducedMotion;

            CurrentState = UnsettlingVfxPolicy.EvaluateState(
                panic, dread, anomaly, storm, radio, tempDrop, Time.unscaledTime, isNight, reducedMotion);

            if (whisperRemaining > 0f)
                whisperRemaining = Mathf.Max(0f, whisperRemaining - Time.unscaledDeltaTime);

            if (CurrentState.Tier >= UnsettlingVfxTier.Minor && Time.unscaledTime >= nextWhisperAtTime)
            {
                whisperSeed++;
                activeWhisper = UnsettlingVfxPolicy.SelectAtmosphereWhisper(whisperSeed, CurrentState.Tier);
                whisperRemaining = whisperDurationSeconds;
                float paceScale = Mathf.Lerp(1.2f, 0.6f, CurrentState.CombinedScore01);
                nextWhisperAtTime = Time.unscaledTime + whisperIntervalSeconds * paceScale;
            }
        }

        private void OnGUI()
        {
            if (Event.current == null || whitePixel == null) return;
            if (CurrentState.Tier == UnsettlingVfxTier.None && whisperRemaining <= 0f) return;

            Color prev = GUI.color;
            Rect full = new Rect(0f, 0f, Screen.width, Screen.height);

            // Minor: feathered cold vignette + subtle dread pulse darkening
            float totalVig = Mathf.Clamp01(CurrentState.VignetteAlpha + CurrentState.DreadPulse01 * 0.22f);
            if (vignetteTexture != null && totalVig > 0.01f)
            {
                GUI.color = new Color(1f, 1f, 1f, totalVig);
                GUI.DrawTexture(full, vignetteTexture, ScaleMode.StretchToFill);
            }

            // Minor: subtle salt-mist wash
            if (CurrentState.LensMistAlpha > 0.01f)
            {
                GUI.color = new Color(0.56f, 0.66f, 0.70f, CurrentState.LensMistAlpha * 0.14f);
                GUI.DrawTexture(full, whitePixel);
            }

            // Moderate: cold frost creeping in from screen edges
            if (frostEdgeTexture != null && CurrentState.EdgeFrostAlpha > 0.02f)
            {
                GUI.color = new Color(1f, 1f, 1f, CurrentState.EdgeFrostAlpha * 0.55f);
                GUI.DrawTexture(full, frostEdgeTexture, ScaleMode.StretchToFill);
            }

            // Moderate: eerie pale-cyan shimmer around border during anomalies
            if (CurrentState.CyanShimmerAlpha > 0.01f)
            {
                GUI.color = new Color(0.44f, 0.80f, 0.84f, CurrentState.CyanShimmerAlpha * 0.25f);
                GUI.DrawTexture(new Rect(0f, 0f, Screen.width, 3f), whitePixel);
                GUI.DrawTexture(new Rect(0f, Screen.height - 3f, Screen.width, 3f), whitePixel);
            }

            // Major: horizontal radio-static tear bands during phantom transmissions
            if (CurrentState.StaticTearAlpha > 0.02f)
            {
                float t = Time.unscaledTime;
                GUI.color = new Color(0.76f, 0.84f, 0.86f, CurrentState.StaticTearAlpha * 0.28f);
                for (int i = 0; i < 3; i++)
                {
                    float bandY = Mathf.Repeat(Mathf.Sin(t * 9.1f + i * 2.7f) * 43758.5f, 1f) * Screen.height;
                    GUI.DrawTexture(new Rect(0f, bandY, Screen.width, 2f + i), whitePixel);
                }
            }

            // Major: rare restrained cold-slate distant lightning flash
            if (CurrentState.LightningFlashAlpha > 0.01f)
            {
                GUI.color = new Color(0.74f, 0.82f, 0.88f, CurrentState.LightningFlashAlpha);
                GUI.DrawTexture(full, whitePixel);
            }

            // Restrained atmosphere whisper line (bottom-center above controls strip)
            if (whisperRemaining > 0f && !string.IsNullOrEmpty(activeWhisper))
            {
                if (whisperStyle == null)
                {
                    whisperStyle = new GUIStyle(GUI.skin.label)
                    {
                        alignment = TextAnchor.MiddleCenter,
                        fontSize = 12,
                        fontStyle = FontStyle.Italic,
                        wordWrap = true,
                        normal = { textColor = new Color(0.78f, 0.84f, 0.84f, 0.85f) }
                    };
                }
                float fade = Mathf.Clamp01(whisperRemaining / 1.1f);
                GUI.color = new Color(1f, 1f, 1f, fade);
                GUI.Label(new Rect(Screen.width * 0.5f - 280f, Screen.height - 96f, 560f, 22f), activeWhisper, whisperStyle);
            }

            GUI.color = prev;
        }
    }
}
