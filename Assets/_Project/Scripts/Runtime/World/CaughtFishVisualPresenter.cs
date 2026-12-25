using System;
using System.Collections.Generic;
using UnityEngine;
using WhereTheSoundingsEnd.Inventory;
using WhereTheSoundingsEnd.Narrative;

namespace WhereTheSoundingsEnd.World
{
    /// <summary>
    /// Watches cargo acquisitions from fishing and presents a brief, collider-free
    /// procedural 3D specimen prop above the deck alongside a painterly trophy card.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CaughtFishVisualPresenter : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private FishingSystemDirector fishingDirector;
        [SerializeField] private SpatialCargoHold cargoHold;

        [Header("Presentation")]
        [SerializeField] private Vector3 deckHoverOffset = new Vector3(0f, 1.9f, 1.1f);
        [SerializeField, Min(0f)] private float spinDegreesPerSecond = 42f;
        [SerializeField, Min(0f)] private float bobAmplitude = 0.09f;
        [SerializeField, Min(0f)] private float bobFrequency = 1.6f;

        private readonly HashSet<string> knownPlacementIds = new HashSet<string>(StringComparer.Ordinal);
        private readonly List<Material> activeMaterials = new List<Material>(4);
        private bool seededKnownPlacements;

        private GameObject activeSpecimenRoot;
        private CaughtSpecimenProfile activeProfile;
        private float displayElapsed;
        private float displayDuration;
        private string activeTitle = string.Empty;
        private string activeWeightLine = string.Empty;
        private bool activeIsAberrant;
        private bool activeIsLegal = true;
        private Texture2D activeArtwork;
        private Texture2D whitePixel;
        private GUIStyle titleStyle;
        private GUIStyle subtitleStyle;
        private GUIStyle eyebrowStyle;

        public bool IsDisplayingCatch
        {
            get { return activeSpecimenRoot != null && displayElapsed < displayDuration; }
        }

        private void Awake()
        {
            if (fishingDirector == null)
                fishingDirector = FindFirstObjectByType<FishingSystemDirector>();
            if (cargoHold == null)
                cargoHold = FindFirstObjectByType<SpatialCargoHold>();
            SeedExistingPlacements();
        }

        private void Update()
        {
            PollCargoForNewCatch();

            if (!IsDisplayingCatch)
            {
                if (activeSpecimenRoot != null)
                    ClearActiveSpecimen();
                return;
            }

            displayElapsed += Time.deltaTime;
            if (displayElapsed >= displayDuration)
            {
                ClearActiveSpecimen();
                return;
            }

            UpdateSpecimenTransform();
        }

        private void OnDestroy()
        {
            ClearActiveSpecimen();
            if (whitePixel != null)
            {
                Destroy(whitePixel);
                whitePixel = null;
            }
        }

        public void ShowSpecimenPreview(
            string itemId,
            string displayName,
            float weightKg,
            bool isAberrant,
            bool isLegal)
        {
            ClearActiveSpecimen();

            string lookupKey = !string.IsNullOrWhiteSpace(itemId) ? itemId : displayName;
            CaughtSpecimenArchetype archetype = isAberrant
                ? CaughtSpecimenArchetype.AberrantFish
                : CaughtFishModelPolicy.ResolveArchetype(lookupKey);
            activeProfile = CaughtFishModelPolicy.GetProfile(archetype);

            activeTitle = CaughtFishModelPolicy.FormatCatchCardTitle(displayName, isAberrant);
            activeWeightLine = CaughtFishModelPolicy.FormatCatchWeightLine(weightKg, isLegal);
            activeIsAberrant = isAberrant;
            activeIsLegal = isLegal;

            string artPath = GameArtCatalog.ResolveGearOrJunkPath(itemId);
            if (string.IsNullOrEmpty(artPath))
                artPath = GameArtCatalog.ResolveItemOrCatchPath(itemId);
            if (string.IsNullOrEmpty(artPath))
                artPath = GameArtCatalog.ResolveGearOrJunkPath(displayName);
            if (string.IsNullOrEmpty(artPath))
                artPath = GameArtCatalog.ResolveItemOrCatchPath(displayName);
            activeArtwork = !string.IsNullOrEmpty(artPath) ? GameArtCatalog.LoadTexture(artPath) : null;

            displayElapsed = 0f;
            displayDuration = Mathf.Max(0.5f, activeProfile.HoldDisplaySeconds);

            activeSpecimenRoot = BuildSpecimenModel(activeProfile, displayName);
            UpdateSpecimenTransform();
        }

        private void SeedExistingPlacements()
        {
            if (cargoHold == null || cargoHold.Placements == null) return;
            knownPlacementIds.Clear();
            IReadOnlyList<CargoPlacement> placements = cargoHold.Placements;
            for (int i = 0; i < placements.Count; i++)
            {
                CargoPlacement p = placements[i];
                if (p != null && !string.IsNullOrEmpty(p.instanceId))
                    knownPlacementIds.Add(p.instanceId);
            }
            seededKnownPlacements = true;
        }

        private void PollCargoForNewCatch()
        {
            if (cargoHold == null)
            {
                cargoHold = FindFirstObjectByType<SpatialCargoHold>();
                if (cargoHold == null) return;
            }

            if (!seededKnownPlacements)
            {
                SeedExistingPlacements();
                return;
            }

            IReadOnlyList<CargoPlacement> placements = cargoHold.Placements;
            if (placements == null) return;

            CargoPlacement newestCatch = null;
            CargoItemDefinition newestDefinition = null;

            for (int i = 0; i < placements.Count; i++)
            {
                CargoPlacement p = placements[i];
                if (p == null || string.IsNullOrEmpty(p.instanceId)) continue;
                if (knownPlacementIds.Contains(p.instanceId)) continue;

                knownPlacementIds.Add(p.instanceId);

                CargoItemDefinition def = cargoHold.GetItemDefinition(p.itemId);
                if (def != null && IsCatchableCategory(def.Category))
                {
                    newestCatch = p;
                    newestDefinition = def;
                }
            }

            if (newestCatch != null && newestDefinition != null)
            {
                float weight = newestCatch.catchSizeKg > 0f ? newestCatch.catchSizeKg : newestCatch.saleQuantity;
                ShowSpecimenPreview(
                    newestDefinition.ItemId,
                    newestDefinition.DisplayName,
                    weight,
                    newestDefinition.IsAberrant,
                    newestCatch.catchLegal);
            }
        }

        private static bool IsCatchableCategory(CargoItemCategory category)
        {
            return category == CargoItemCategory.Fish ||
                   category == CargoItemCategory.Shellfish ||
                   category == CargoItemCategory.Cephalopod ||
                   category == CargoItemCategory.Seaweed;
        }

        private void UpdateSpecimenTransform()
        {
            if (activeSpecimenRoot == null) return;

            Vector3 anchor = fishingDirector != null
                ? fishingDirector.transform.position + fishingDirector.transform.TransformDirection(deckHoverOffset)
                : transform.position + transform.TransformDirection(deckHoverOffset);

            float bob = Mathf.Sin(displayElapsed * bobFrequency * Mathf.PI * 2f) * bobAmplitude;
            activeSpecimenRoot.transform.position = anchor + Vector3.up * bob;
            activeSpecimenRoot.transform.rotation = Quaternion.Euler(
                Mathf.Sin(displayElapsed * 1.1f) * 6f,
                displayElapsed * spinDegreesPerSecond,
                Mathf.Cos(displayElapsed * 0.9f) * 4f);

            float fadeIn = Mathf.Clamp01(displayElapsed / 0.25f);
            float fadeOut = Mathf.Clamp01((displayDuration - displayElapsed) / 0.35f);
            float scaleFactor = Mathf.Min(fadeIn, fadeOut);
            activeSpecimenRoot.transform.localScale = Vector3.one * Mathf.Lerp(0.75f, 1.0f, scaleFactor);
        }

        private GameObject BuildSpecimenModel(CaughtSpecimenProfile profile, string displayName)
        {
            string label = string.IsNullOrWhiteSpace(displayName) ? profile.Archetype.ToString() : displayName;
            GameObject root = new GameObject("CaughtSpecimen_" + label);

            Material bodyMat = CreateSpecimenMaterial(profile.BodyColor, 0.08f, 0.42f, Color.black);
            Color emission = profile.HasBioluminescence ? profile.AccentColor * 0.65f : Color.black;
            Material accentMat = CreateSpecimenMaterial(profile.AccentColor, 0.04f, 0.36f, emission);
            Material eyeMat = CreateSpecimenMaterial(
                profile.HasBioluminescence ? profile.AccentColor : new Color(0.06f, 0.07f, 0.08f),
                0.2f,
                0.85f,
                profile.HasBioluminescence ? profile.AccentColor * 0.9f : Color.black);

            activeMaterials.Add(bodyMat);
            activeMaterials.Add(accentMat);
            activeMaterials.Add(eyeMat);

            switch (profile.Archetype)
            {
                case CaughtSpecimenArchetype.Crustacean:
                    BuildCrustaceanGeometry(root.transform, profile, bodyMat, accentMat, eyeMat);
                    break;
                case CaughtSpecimenArchetype.Squid:
                    BuildSquidGeometry(root.transform, profile, bodyMat, accentMat, eyeMat);
                    break;
                case CaughtSpecimenArchetype.Kelp:
                    BuildKelpGeometry(root.transform, profile, bodyMat, accentMat);
                    break;
                case CaughtSpecimenArchetype.Junk:
                    AddPart(root.transform, "ScrapBody", PrimitiveType.Cube,
                        Vector3.zero, new Vector3(12f, 18f, -8f), profile.BodyScale, bodyMat);
                    AddPart(root.transform, "RustBand", PrimitiveType.Cube,
                        new Vector3(0f, 0.04f, 0f), new Vector3(12f, 18f, -8f),
                        new Vector3(profile.BodyScale.x * 1.06f, profile.BodyScale.y * 0.25f, profile.BodyScale.z * 1.06f), accentMat);
                    break;
                default:
                    BuildFishGeometry(root.transform, profile, bodyMat, accentMat, eyeMat);
                    break;
            }

            return root;
        }

        private static void BuildFishGeometry(
            Transform parent,
            CaughtSpecimenProfile profile,
            Material bodyMat,
            Material accentMat,
            Material eyeMat)
        {
            Vector3 s = profile.BodyScale;
            float f = profile.FinScale;

            // Main body
            AddPart(parent, "Body", PrimitiveType.Sphere,
                Vector3.zero, Vector3.zero, s, bodyMat);

            // Rear taper
            AddPart(parent, "TailPeduncle", PrimitiveType.Capsule,
                new Vector3(0f, 0f, -s.z * 0.42f), new Vector3(90f, 0f, 0f),
                new Vector3(s.x * 0.55f, s.z * 0.24f, s.y * 0.62f), bodyMat);

            // Dorsal fin
            AddPart(parent, "DorsalFin", PrimitiveType.Cube,
                new Vector3(0f, s.y * 0.56f, -s.z * 0.05f), new Vector3(-18f, 0f, 0f),
                new Vector3(0.018f, 0.14f * f, s.z * 0.42f), accentMat);

            // Forked caudal fin
            AddPart(parent, "CaudalUpper", PrimitiveType.Cube,
                new Vector3(0f, 0.055f * f, -s.z * 0.68f), new Vector3(26f, 0f, 0f),
                new Vector3(0.016f, 0.16f * f, 0.12f * f), accentMat);
            AddPart(parent, "CaudalLower", PrimitiveType.Cube,
                new Vector3(0f, -0.055f * f, -s.z * 0.68f), new Vector3(-26f, 0f, 0f),
                new Vector3(0.016f, 0.14f * f, 0.11f * f), accentMat);

            // Pectoral fins
            AddPart(parent, "PectoralLeft", PrimitiveType.Cube,
                new Vector3(-s.x * 0.48f, -s.y * 0.12f, s.z * 0.08f), new Vector3(0f, -28f, -24f),
                new Vector3(0.14f * f, 0.014f, 0.08f * f), accentMat);
            AddPart(parent, "PectoralRight", PrimitiveType.Cube,
                new Vector3(s.x * 0.48f, -s.y * 0.12f, s.z * 0.08f), new Vector3(0f, 28f, 24f),
                new Vector3(0.14f * f, 0.014f, 0.08f * f), accentMat);

            // Eyes
            float eyeSize = Mathf.Max(0.025f, s.y * 0.16f);
            AddPart(parent, "EyeLeft", PrimitiveType.Sphere,
                new Vector3(-s.x * 0.34f, s.y * 0.16f, s.z * 0.30f), Vector3.zero,
                Vector3.one * eyeSize, eyeMat);
            AddPart(parent, "EyeRight", PrimitiveType.Sphere,
                new Vector3(s.x * 0.34f, s.y * 0.16f, s.z * 0.30f), Vector3.zero,
                Vector3.one * eyeSize, eyeMat);
        }

        private static void BuildCrustaceanGeometry(
            Transform parent,
            CaughtSpecimenProfile profile,
            Material bodyMat,
            Material accentMat,
            Material eyeMat)
        {
            Vector3 s = profile.BodyScale;

            AddPart(parent, "Carapace", PrimitiveType.Capsule,
                new Vector3(0f, 0f, s.z * 0.08f), new Vector3(90f, 0f, 0f),
                new Vector3(s.x, s.z * 0.30f, s.y), bodyMat);

            AddPart(parent, "Abdomen", PrimitiveType.Capsule,
                new Vector3(0f, -0.01f, -s.z * 0.24f), new Vector3(84f, 0f, 0f),
                new Vector3(s.x * 0.72f, s.z * 0.22f, s.y * 0.78f), bodyMat);

            AddPart(parent, "TailFan", PrimitiveType.Cube,
                new Vector3(0f, -0.02f, -s.z * 0.46f), Vector3.zero,
                new Vector3(s.x * 0.85f, 0.018f, 0.14f), accentMat);

            // Two forward claws
            AddPart(parent, "ClawLeft", PrimitiveType.Capsule,
                new Vector3(-s.x * 0.56f, 0f, s.z * 0.38f), new Vector3(90f, -18f, 0f),
                new Vector3(0.08f, 0.14f, 0.06f), accentMat);
            AddPart(parent, "ClawRight", PrimitiveType.Capsule,
                new Vector3(s.x * 0.56f, 0f, s.z * 0.38f), new Vector3(90f, 18f, 0f),
                new Vector3(0.08f, 0.14f, 0.06f), accentMat);

            AddPart(parent, "EyeLeft", PrimitiveType.Sphere,
                new Vector3(-s.x * 0.20f, s.y * 0.36f, s.z * 0.34f), Vector3.zero,
                Vector3.one * 0.028f, eyeMat);
            AddPart(parent, "EyeRight", PrimitiveType.Sphere,
                new Vector3(s.x * 0.20f, s.y * 0.36f, s.z * 0.34f), Vector3.zero,
                Vector3.one * 0.028f, eyeMat);
        }

        private static void BuildSquidGeometry(
            Transform parent,
            CaughtSpecimenProfile profile,
            Material bodyMat,
            Material accentMat,
            Material eyeMat)
        {
            Vector3 s = profile.BodyScale;

            // Mantle
            AddPart(parent, "Mantle", PrimitiveType.Capsule,
                new Vector3(0f, 0f, s.z * 0.18f), new Vector3(90f, 0f, 0f),
                new Vector3(s.x, s.z * 0.42f, s.y), bodyMat);

            // Side fins
            AddPart(parent, "FinLeft", PrimitiveType.Cube,
                new Vector3(-s.x * 0.62f, 0f, s.z * 0.36f), new Vector3(0f, 24f, 0f),
                new Vector3(0.14f, 0.014f, 0.18f), accentMat);
            AddPart(parent, "FinRight", PrimitiveType.Cube,
                new Vector3(s.x * 0.62f, 0f, s.z * 0.36f), new Vector3(0f, -24f, 0f),
                new Vector3(0.14f, 0.014f, 0.18f), accentMat);

            // Tentacles
            for (int i = 0; i < 6; i++)
            {
                float angle = (i / 6f) * Mathf.PI * 2f;
                Vector3 offset = new Vector3(
                    Mathf.Cos(angle) * s.x * 0.28f,
                    Mathf.Sin(angle) * s.y * 0.28f,
                    -s.z * 0.36f);
                AddPart(parent, "Tentacle_" + i, PrimitiveType.Capsule,
                    offset, new Vector3(90f + Mathf.Sin(angle) * 10f, Mathf.Cos(angle) * 10f, 0f),
                    new Vector3(0.026f, 0.22f, 0.026f), accentMat);
            }

            AddPart(parent, "EyeLeft", PrimitiveType.Sphere,
                new Vector3(-s.x * 0.42f, 0.02f, -s.z * 0.08f), Vector3.zero,
                Vector3.one * 0.04f, eyeMat);
            AddPart(parent, "EyeRight", PrimitiveType.Sphere,
                new Vector3(s.x * 0.42f, 0.02f, -s.z * 0.08f), Vector3.zero,
                Vector3.one * 0.04f, eyeMat);
        }

        private static void BuildKelpGeometry(
            Transform parent,
            CaughtSpecimenProfile profile,
            Material bodyMat,
            Material accentMat)
        {
            Vector3 s = profile.BodyScale;

            // Stem
            AddPart(parent, "Stem", PrimitiveType.Capsule,
                new Vector3(0f, 0f, -s.z * 0.10f), new Vector3(90f, 0f, 0f),
                new Vector3(0.028f, s.z * 0.42f, 0.028f), bodyMat);

            // Three gently angled fronds
            AddPart(parent, "FrondCenter", PrimitiveType.Cube,
                new Vector3(0f, 0f, s.z * 0.12f), new Vector3(6f, 0f, 4f),
                new Vector3(s.x * 0.72f, 0.014f, s.z * 0.68f), accentMat);
            AddPart(parent, "FrondLeft", PrimitiveType.Cube,
                new Vector3(-0.11f, 0.02f, 0f), new Vector3(0f, -16f, 12f),
                new Vector3(s.x * 0.56f, 0.012f, s.z * 0.58f), bodyMat);
            AddPart(parent, "FrondRight", PrimitiveType.Cube,
                new Vector3(0.11f, -0.02f, -0.06f), new Vector3(0f, 18f, -10f),
                new Vector3(s.x * 0.54f, 0.012f, s.z * 0.56f), bodyMat);
        }

        private static GameObject AddPart(
            Transform parent,
            string partName,
            PrimitiveType primitiveType,
            Vector3 localPos,
            Vector3 localEuler,
            Vector3 localScale,
            Material material)
        {
            GameObject part = GameObject.CreatePrimitive(primitiveType);
            part.name = partName;
            part.transform.SetParent(parent, false);
            part.transform.localPosition = localPos;
            part.transform.localEulerAngles = localEuler;
            part.transform.localScale = localScale;

            Collider col = part.GetComponent<Collider>();
            if (col != null)
            {
                if (Application.isPlaying)
                    Destroy(col);
                else
                    DestroyImmediate(col);
            }

            Renderer renderer = part.GetComponent<Renderer>();
            if (renderer != null && material != null)
            {
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.receiveShadows = false;
            }

            return part;
        }

        private static Material CreateSpecimenMaterial(
            Color baseColor,
            float metallic,
            float smoothness,
            Color emissionColor)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
                shader = Shader.Find("Standard");

            Material mat = new Material(shader);
            mat.color = baseColor;
            if (mat.HasProperty("_BaseColor"))
                mat.SetColor("_BaseColor", baseColor);
            if (mat.HasProperty("_Metallic"))
                mat.SetFloat("_Metallic", Mathf.Clamp01(metallic));
            if (mat.HasProperty("_Smoothness"))
                mat.SetFloat("_Smoothness", Mathf.Clamp01(smoothness));
            if (emissionColor.maxColorComponent > 0.001f && mat.HasProperty("_EmissionColor"))
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", emissionColor);
            }
            return mat;
        }

        private void ClearActiveSpecimen()
        {
            if (activeSpecimenRoot != null)
            {
                if (Application.isPlaying)
                    Destroy(activeSpecimenRoot);
                else
                    DestroyImmediate(activeSpecimenRoot);
                activeSpecimenRoot = null;
            }

            for (int i = 0; i < activeMaterials.Count; i++)
            {
                if (activeMaterials[i] == null) continue;
                if (Application.isPlaying)
                    Destroy(activeMaterials[i]);
                else
                    DestroyImmediate(activeMaterials[i]);
            }
            activeMaterials.Clear();
            displayElapsed = 0f;
            displayDuration = 0f;
        }

        private void OnGUI()
        {
            if (!IsDisplayingCatch || Event.current == null) return;

            EnsureGuiResources();

            float fadeIn = Mathf.Clamp01(displayElapsed / 0.25f);
            float fadeOut = Mathf.Clamp01((displayDuration - displayElapsed) / 0.35f);
            float alpha = Mathf.Min(fadeIn, fadeOut);
            if (alpha <= 0.01f) return;

            float cardWidth = Mathf.Min(340f, Screen.width - 32f);
            float cardHeight = 96f;
            Rect cardRect = new Rect(
                (Screen.width - cardWidth) * 0.5f,
                Screen.height - cardHeight - 48f,
                cardWidth,
                cardHeight);

            Color previousColor = GUI.color;

            Color bg = GameColorSystem.UiPanelBackground;
            bg.a *= alpha;
            DrawSolidRect(cardRect, bg);

            Color border = activeIsAberrant
                ? GameColorSystem.UiSonarReturn
                : GameColorSystem.UiPanelBorder;
            border.a *= alpha;
            DrawBorder(cardRect, border, 1.5f);

            float textLeft = cardRect.x + 14f;
            if (activeArtwork != null)
            {
                Rect iconRect = new Rect(cardRect.x + 12f, cardRect.y + 12f, 72f, 72f);
                Color artTint = new Color(1f, 1f, 1f, alpha);
                GUI.color = artTint;
                GUI.DrawTexture(iconRect, activeArtwork, ScaleMode.ScaleToFit, true);
                textLeft = iconRect.xMax + 14f;
            }

            float textWidth = Mathf.Max(80f, cardRect.xMax - textLeft - 14f);

            Color eyebrowColor = activeIsAberrant
                ? GameColorSystem.UiSonarReturn
                : GameColorSystem.UiTextMuted;
            eyebrowColor.a *= alpha;
            eyebrowStyle.normal.textColor = eyebrowColor;
            GUI.color = Color.white;
            GUI.Label(new Rect(textLeft, cardRect.y + 16f, textWidth, 16f), "SPECIMEN LANDED", eyebrowStyle);

            Color titleColor = GameColorSystem.UiTextPrimary;
            titleColor.a *= alpha;
            titleStyle.normal.textColor = titleColor;
            GUI.Label(new Rect(textLeft, cardRect.y + 34f, textWidth, 26f), activeTitle, titleStyle);

            Color weightColor = activeIsLegal
                ? GameColorSystem.UiPositive
                : GameColorSystem.UiCritical;
            weightColor.a *= alpha;
            subtitleStyle.normal.textColor = weightColor;
            GUI.Label(new Rect(textLeft, cardRect.y + 62f, textWidth, 20f), activeWeightLine, subtitleStyle);

            GUI.color = previousColor;
        }

        private void EnsureGuiResources()
        {
            if (whitePixel == null)
            {
                whitePixel = new Texture2D(1, 1, TextureFormat.RGBA32, false);
                whitePixel.SetPixel(0, 0, Color.white);
                whitePixel.Apply();
            }

            if (eyebrowStyle == null)
            {
                eyebrowStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 10,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleLeft
                };
            }

            if (titleStyle == null)
            {
                titleStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 16,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleLeft
                };
            }

            if (subtitleStyle == null)
            {
                subtitleStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 12,
                    fontStyle = FontStyle.Normal,
                    alignment = TextAnchor.MiddleLeft
                };
            }
        }

        private void DrawSolidRect(Rect rect, Color color)
        {
            Color prev = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, whitePixel);
            GUI.color = prev;
        }

        private void DrawBorder(Rect rect, Color color, float thickness)
        {
            DrawSolidRect(new Rect(rect.x, rect.y, rect.width, thickness), color);
            DrawSolidRect(new Rect(rect.x, rect.yMax - thickness, rect.width, thickness), color);
            DrawSolidRect(new Rect(rect.x, rect.y, thickness, rect.height), color);
            DrawSolidRect(new Rect(rect.xMax - thickness, rect.y, thickness, rect.height), color);
        }
    }
}
