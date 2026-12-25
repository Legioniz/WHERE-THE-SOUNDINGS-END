using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using WhereTheSoundingsEnd.Boat;
using WhereTheSoundingsEnd.Inventory;
using WhereTheSoundingsEnd.World;

namespace WhereTheSoundingsEnd.Narrative
{
    /// <summary>
    /// Progressive Bestiary &amp; Catch Catalog overlay [C].
    /// Shows pure black silhouette PNGs when unlock conditions are not yet met,
    /// gradually revealing name -> full artwork &amp; habitat/behavior -> full field record
    /// as the player catches specimens or stays close to creatures for enough seconds.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class BestiaryCatalogOverlay : MonoBehaviour
    {
        public const string ProgressPrefsKey = "wse.bestiaryProgress";

        private const float CreatureScanIntervalSeconds = 0.25f;
        private const float CreatureCacheRefreshIntervalSeconds = 2.0f;
        private const float SaveThrottleIntervalSeconds = 2.0f;
        private const float ToastHoldSeconds = 2.8f;
        private const float ToastFadeSeconds = 1.2f;
        private const float ToastTotalSeconds = ToastHoldSeconds + ToastFadeSeconds;

        [SerializeField, Min(4f)] private float creatureObservationRadiusMeters = 36f;
        [SerializeField, Min(0.5f)] private float creatureExitHysteresisMeters = 4f;

        private bool isOpen;
        private int selectedIndex;
        private Vector2 scrollPos;

        private readonly Dictionary<string, int> encounterCounts =
            new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, float> closeTimeSeconds =
            new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> observedPlacementIds =
            new HashSet<string>(StringComparer.Ordinal);
        private readonly HashSet<int> creaturesInRange = new HashSet<int>();
        private bool seededPlacements;

        private SpatialCargoHold cargoHold;
        private DreadAndApparitionDirector dreadDirector;
        private BoatPrototypeController playerBoat;
        private IntelligentCreatureController[] cachedCreatures = Array.Empty<IntelligentCreatureController>();

        private float nextCreatureCacheRefreshTime;
        private float nextCreatureScanTime;
        private float lastCreatureScanTime = -1f;

        private bool progressDirty;
        private float nextSaveAllowedTime;

        private string lastToastMessage = string.Empty;
        private float toastRemainingSeconds;

        private GUIStyle headerStyle;
        private GUIStyle titleStyle;
        private GUIStyle bodyStyle;
        private GUIStyle mutedStyle;
        private GUIStyle toastStyle;
        private Texture2D whitePixel;

        public bool IsOpen => isOpen;
        public string LastToastMessage => lastToastMessage;

        private void Awake()
        {
            LoadProgress();
            cargoHold = FindFirstObjectByType<SpatialCargoHold>();
            dreadDirector = FindFirstObjectByType<DreadAndApparitionDirector>();
            playerBoat = FindFirstObjectByType<BoatPrototypeController>();
            RefreshCreatureCache();
            SeedPlacements();
        }

        private void OnDisable()
        {
            if (progressDirty)
                SaveProgress(true);
        }

        private void OnDestroy()
        {
            if (progressDirty)
                SaveProgress(true);

            if (whitePixel != null)
            {
                Destroy(whitePixel);
                whitePixel = null;
            }
        }

        private void Update()
        {
            if (Keyboard.current != null && Keyboard.current.cKey.wasPressedThisFrame)
                isOpen = !isOpen;

            if (toastRemainingSeconds > 0f)
                toastRemainingSeconds = Mathf.Max(0f, toastRemainingSeconds - Time.unscaledDeltaTime);

            PollCargoCatches();
            PollCreatureCloseObservation();
        }

        public void Toggle()
        {
            isOpen = !isOpen;
        }

        public void RecordEncounter(string entryId, float deltaCloseSeconds = 0f)
        {
            BestiaryEntryDefinition entry;
            if (!BestiaryCatalogPolicy.TryGetById(entryId, out entry)) return;

            BestiaryUnlockTier before = BestiaryCatalogPolicy.EvaluateTier(
                entry, GetEncounterCount(entry.EntryId), GetCloseTime(entry.EntryId));

            int count;
            encounterCounts.TryGetValue(entry.EntryId, out count);
            encounterCounts[entry.EntryId] = count + 1;

            if (!float.IsNaN(deltaCloseSeconds) && !float.IsInfinity(deltaCloseSeconds) && deltaCloseSeconds > 0f)
            {
                float cur;
                closeTimeSeconds.TryGetValue(entry.EntryId, out cur);
                closeTimeSeconds[entry.EntryId] = cur + deltaCloseSeconds;
            }

            progressDirty = true;
            CheckTierAdvance(entry, before);
            SaveProgress(true);
        }

        public void AddCloseTime(string entryId, float deltaSeconds)
        {
            if (float.IsNaN(deltaSeconds) || float.IsInfinity(deltaSeconds) || deltaSeconds <= 0f) return;
            BestiaryEntryDefinition entry;
            if (!BestiaryCatalogPolicy.TryGetById(entryId, out entry)) return;

            BestiaryUnlockTier before = BestiaryCatalogPolicy.EvaluateTier(
                entry, GetEncounterCount(entry.EntryId), GetCloseTime(entry.EntryId));

            float cur;
            closeTimeSeconds.TryGetValue(entry.EntryId, out cur);
            closeTimeSeconds[entry.EntryId] = cur + deltaSeconds;

            progressDirty = true;
            CheckTierAdvance(entry, before);
            SaveProgress(false);
        }

        public void ResetCatalogProgress()
        {
            encounterCounts.Clear();
            closeTimeSeconds.Clear();
            creaturesInRange.Clear();
            lastToastMessage = string.Empty;
            toastRemainingSeconds = 0f;
            progressDirty = false;
            PlayerPrefs.DeleteKey(ProgressPrefsKey);
            PlayerPrefs.Save();
        }

        public BestiaryUnlockTier GetTier(string entryId)
        {
            BestiaryEntryDefinition entry;
            if (!BestiaryCatalogPolicy.TryGetById(entryId, out entry)) return BestiaryUnlockTier.Unknown;
            return BestiaryCatalogPolicy.EvaluateTier(entry, GetEncounterCount(entry.EntryId), GetCloseTime(entry.EntryId));
        }

        public int GetEncounterCount(string entryId)
        {
            int c;
            return !string.IsNullOrEmpty(entryId) && encounterCounts.TryGetValue(entryId, out c) ? c : 0;
        }

        public float GetCloseTime(string entryId)
        {
            float t;
            return !string.IsNullOrEmpty(entryId) && closeTimeSeconds.TryGetValue(entryId, out t) ? t : 0f;
        }

        public static string SerializeProgress(Dictionary<string, int> counts, Dictionary<string, float> times)
        {
            var keys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (counts != null)
            {
                foreach (string key in counts.Keys)
                {
                    if (IsValidSerializedKey(key)) keys.Add(key.Trim());
                }
            }
            if (times != null)
            {
                foreach (string key in times.Keys)
                {
                    if (IsValidSerializedKey(key)) keys.Add(key.Trim());
                }
            }

            if (keys.Count == 0) return string.Empty;

            var sortedKeys = new List<string>(keys);
            sortedKeys.Sort(StringComparer.OrdinalIgnoreCase);

            var sb = new StringBuilder();
            for (int i = 0; i < sortedKeys.Count; i++)
            {
                string key = sortedKeys[i];
                int c = 0;
                if (counts != null && counts.TryGetValue(key, out int rawCount) && rawCount > 0)
                    c = rawCount;

                float t = 0f;
                if (times != null && times.TryGetValue(key, out float rawTime) &&
                    !float.IsNaN(rawTime) && !float.IsInfinity(rawTime) && rawTime > 0f)
                {
                    t = rawTime;
                }

                if (c <= 0 && t <= 0f) continue;

                if (sb.Length > 0) sb.Append(';');
                sb.Append(key);
                sb.Append(':');
                sb.Append(c.ToString(CultureInfo.InvariantCulture));
                sb.Append(':');
                sb.Append(t.ToString("0.###", CultureInfo.InvariantCulture));
            }

            return sb.ToString();
        }

        public static void DeserializeProgress(string raw, Dictionary<string, int> counts, Dictionary<string, float> times)
        {
            if (counts == null && times == null) return;
            if (string.IsNullOrWhiteSpace(raw)) return;

            string[] tokens = raw.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < tokens.Length; i++)
            {
                string[] parts = tokens[i].Split(':');
                if (parts.Length != 3) continue;

                string id = parts[0].Trim();
                if (!IsValidSerializedKey(id)) continue;

                if (!int.TryParse(parts[1].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int c))
                    continue;
                if (!float.TryParse(parts[2].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out float t))
                    continue;

                if (c < 0) c = 0;
                if (float.IsNaN(t) || float.IsInfinity(t) || t < 0f) t = 0f;
                if (c == 0 && t <= 0f) continue;

                if (counts != null) counts[id] = c;
                if (times != null) times[id] = t;
            }
        }

        private static bool IsValidSerializedKey(string key)
        {
            return !string.IsNullOrWhiteSpace(key) &&
                   key.IndexOf(':') < 0 &&
                   key.IndexOf(';') < 0;
        }

        private void LoadProgress()
        {
            encounterCounts.Clear();
            closeTimeSeconds.Clear();
            string raw = PlayerPrefs.GetString(ProgressPrefsKey, string.Empty);
            DeserializeProgress(raw, encounterCounts, closeTimeSeconds);
            progressDirty = false;
        }

        private void SaveProgress(bool force)
        {
            if (!force && !progressDirty) return;
            if (!force && Time.unscaledTime < nextSaveAllowedTime) return;

            string serialized = SerializeProgress(encounterCounts, closeTimeSeconds);
            PlayerPrefs.SetString(ProgressPrefsKey, serialized);
            PlayerPrefs.Save();
            progressDirty = false;
            nextSaveAllowedTime = Time.unscaledTime + SaveThrottleIntervalSeconds;
        }

        private void CheckTierAdvance(BestiaryEntryDefinition entry, BestiaryUnlockTier before)
        {
            BestiaryUnlockTier after = BestiaryCatalogPolicy.EvaluateTier(
                entry, GetEncounterCount(entry.EntryId), GetCloseTime(entry.EntryId));
            if (after <= before) return;

            lastToastMessage = "CATALOG UPDATED  ·  " + entry.DisplayName + "  [" + after.ToString().ToUpperInvariant() + "]";
            toastRemainingSeconds = ToastTotalSeconds;
            SaveProgress(true);
        }

        private void RefreshCreatureCache()
        {
            if (playerBoat == null)
                playerBoat = FindFirstObjectByType<BoatPrototypeController>();

            cachedCreatures = FindObjectsByType<IntelligentCreatureController>(FindObjectsSortMode.None);

            if (creaturesInRange.Count > 0)
            {
                var liveIds = new HashSet<int>();
                for (int i = 0; i < cachedCreatures.Length; i++)
                {
                    if (cachedCreatures[i] != null)
                        liveIds.Add(cachedCreatures[i].GetInstanceID());
                }
                creaturesInRange.IntersectWith(liveIds);
            }

            nextCreatureCacheRefreshTime = Time.time + CreatureCacheRefreshIntervalSeconds;
        }

        private void SeedPlacements()
        {
            if (cargoHold == null || cargoHold.Placements == null) return;
            observedPlacementIds.Clear();
            IReadOnlyList<CargoPlacement> list = cargoHold.Placements;
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i] != null && !string.IsNullOrEmpty(list[i].instanceId))
                    observedPlacementIds.Add(list[i].instanceId);
            }
            seededPlacements = true;
        }

        private void PollCargoCatches()
        {
            if (cargoHold == null)
            {
                cargoHold = FindFirstObjectByType<SpatialCargoHold>();
                if (cargoHold == null) return;
            }
            if (!seededPlacements)
            {
                SeedPlacements();
                return;
            }

            IReadOnlyList<CargoPlacement> placements = cargoHold.Placements;
            if (placements == null) return;

            for (int i = 0; i < placements.Count; i++)
            {
                CargoPlacement p = placements[i];
                if (p == null || string.IsNullOrEmpty(p.instanceId)) continue;
                if (!observedPlacementIds.Add(p.instanceId)) continue;

                CargoItemDefinition def = cargoHold.GetItemDefinition(p.itemId);
                string matchKey = (p.itemId ?? string.Empty) + " " + (def != null ? def.DisplayName : string.Empty);
                string entryId = BestiaryCatalogPolicy.MatchEntryId(matchKey);
                if (!string.IsNullOrEmpty(entryId))
                    RecordEncounter(entryId, 3.5f);
            }
        }

        private void PollCreatureCloseObservation()
        {
            if (Time.timeScale <= 0.0001f) return;

            if (dreadDirector != null && dreadDirector.ActiveApparition != ApparitionKind.None)
            {
                if (GetEncounterCount("abyssal_predator") == 0)
                    RecordEncounter("abyssal_predator", Time.unscaledDeltaTime);
                else
                    AddCloseTime("abyssal_predator", Time.unscaledDeltaTime);
            }

            float now = Time.time;
            if (now >= nextCreatureCacheRefreshTime)
                RefreshCreatureCache();

            if (now < nextCreatureScanTime) return;

            float scanDt = lastCreatureScanTime >= 0f
                ? Mathf.Clamp(now - lastCreatureScanTime, 0f, 1.0f)
                : CreatureScanIntervalSeconds;
            lastCreatureScanTime = now;
            nextCreatureScanTime = now + CreatureScanIntervalSeconds;

            if (cachedCreatures == null || cachedCreatures.Length == 0) return;

            Vector3 observerPos = playerBoat != null ? playerBoat.transform.position : transform.position;
            float enterRadiusSqr = creatureObservationRadiusMeters * creatureObservationRadiusMeters;
            float exitRadius = creatureObservationRadiusMeters + creatureExitHysteresisMeters;
            float exitRadiusSqr = exitRadius * exitRadius;

            for (int i = 0; i < cachedCreatures.Length; i++)
            {
                IntelligentCreatureController creature = cachedCreatures[i];
                if (creature == null || !creature.isActiveAndEnabled) continue;

                float distSqr = (creature.transform.position - observerPos).sqrMagnitude;
                int instanceId = creature.GetInstanceID();

                if (distSqr <= enterRadiusSqr)
                {
                    string entryId = BestiaryCatalogPolicy.MatchEntryId(creature.CreatureId) ?? "abyssal_predator";
                    if (creaturesInRange.Add(instanceId))
                        RecordEncounter(entryId, scanDt);
                    else
                        AddCloseTime(entryId, scanDt);
                }
                else if (distSqr > exitRadiusSqr)
                {
                    creaturesInRange.Remove(instanceId);
                }
            }
        }

        private void EnsureStyles()
        {
            if (whitePixel == null)
            {
                whitePixel = new Texture2D(1, 1, TextureFormat.RGBA32, false);
                whitePixel.SetPixel(0, 0, Color.white);
                whitePixel.Apply();
            }

            if (headerStyle == null)
            {
                headerStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 14,
                    fontStyle = FontStyle.Bold,
                    normal = { textColor = GameColorSystem.UiArtifactAccent }
                };
                titleStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 14,
                    fontStyle = FontStyle.Bold,
                    normal = { textColor = GameColorSystem.UiTextPrimary }
                };
                bodyStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 11,
                    wordWrap = true,
                    normal = { textColor = GameColorSystem.UiTextPrimary }
                };
                mutedStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 10,
                    wordWrap = true,
                    normal = { textColor = GameColorSystem.UiTextMuted }
                };
                toastStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 11,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleCenter,
                    normal = { textColor = GameColorSystem.UiTextPrimary }
                };
            }
        }

        private void OnGUI()
        {
            if (Event.current == null) return;

            bool showToast = toastRemainingSeconds > 0f && !string.IsNullOrEmpty(lastToastMessage);
            if (!isOpen && !showToast) return;

            EnsureStyles();

            if (isOpen)
                DrawCatalogWindow();

            if (showToast)
                DrawToastBanner();
        }

        private void DrawCatalogWindow()
        {
            float w = Mathf.Min(680f, Screen.width - 40f);
            float h = Mathf.Min(470f, Screen.height - 70f);
            float x = (Screen.width - w) * 0.5f;
            float y = (Screen.height - h) * 0.5f;

            DrawSolid(new Rect(x, y, w, h), GameColorSystem.UiPanelBackground);
            DrawBorder(new Rect(x, y, w, h), GameColorSystem.UiPanelBorder, 1.5f);

            GUI.Label(new Rect(x + 16f, y + 12f, w - 120f, 22f), "CATCH & CREATURE CATALOG  [C]", headerStyle);
            if (GUI.Button(new Rect(x + w - 74f, y + 12f, 58f, 24f), "Close"))
                isOpen = false;

            // Left list
            float listW = 220f;
            float listTop = y + 46f;
            float listH = h - 62f;
            BestiaryEntryDefinition[] entries = BestiaryCatalogPolicy.Entries;
            Rect viewRect = new Rect(0f, 0f, listW - 22f, entries.Length * 42f);

            scrollPos = GUI.BeginScrollView(new Rect(x + 14f, listTop, listW, listH), scrollPos, viewRect);
            for (int i = 0; i < entries.Length; i++)
            {
                BestiaryEntryDefinition e = entries[i];
                BestiaryUnlockTier tier = BestiaryCatalogPolicy.EvaluateTier(e, GetEncounterCount(e.EntryId), GetCloseTime(e.EntryId));
                string label = BestiaryCatalogPolicy.GetVisibleTitle(e, tier) + "  [" + tier.ToString().ToUpperInvariant() + "]";
                if (GUI.Button(new Rect(0f, i * 42f, viewRect.width, 36f), label))
                    selectedIndex = i;
            }
            GUI.EndScrollView();

            // Right detail pane
            selectedIndex = Mathf.Clamp(selectedIndex, 0, entries.Length - 1);
            BestiaryEntryDefinition sel = entries[selectedIndex];
            int count = GetEncounterCount(sel.EntryId);
            float closeSec = GetCloseTime(sel.EntryId);
            BestiaryUnlockTier selTier = BestiaryCatalogPolicy.EvaluateTier(sel, count, closeSec);
            bool silhouette = BestiaryCatalogPolicy.ShouldShowSilhouette(selTier);

            float dx = x + listW + 30f;
            float dw = w - listW - 46f;
            Rect artBox = new Rect(dx, listTop, dw, 178f);

            // Light muted backing behind pure black silhouettes so silhouettes read clearly
            DrawSolid(artBox, silhouette ? new Color(0.58f, 0.62f, 0.62f, 0.90f) : new Color(0.06f, 0.09f, 0.11f, 0.95f));
            DrawBorder(artBox, selTier == BestiaryUnlockTier.Studied ? GameColorSystem.UiArtifactAccent : GameColorSystem.UiPanelBorder, 1.5f);

            string artPath = silhouette ? sel.SilhouetteResourcePath : sel.ArtResourcePath;
            Texture2D tex = GameArtCatalog.LoadTexture(artPath);
            if (tex != null)
            {
                Color prev = GUI.color;
                GUI.color = silhouette ? Color.black : Color.white;
                GUI.DrawTexture(new Rect(artBox.x + 12f, artBox.y + 8f, artBox.width - 24f, artBox.height - 16f), tex, ScaleMode.ScaleToFit, true);
                GUI.color = prev;
            }

            float ty = artBox.yMax + 12f;
            GUI.Label(new Rect(dx, ty, dw, 22f), BestiaryCatalogPolicy.GetVisibleTitle(sel, selTier), titleStyle);
            GUI.Label(new Rect(dx, ty + 22f, dw, 18f),
                BestiaryCatalogPolicy.FormatProgressHint(sel, selTier, count, closeSec), mutedStyle);

            GUI.Label(new Rect(dx, ty + 48f, dw, 36f),
                "HABITAT: " + BestiaryCatalogPolicy.GetVisibleHabitat(sel, selTier), bodyStyle);
            GUI.Label(new Rect(dx, ty + 88f, dw, 42f),
                "BEHAVIOR: " + BestiaryCatalogPolicy.GetVisibleBehavior(sel, selTier), bodyStyle);
            GUI.Label(new Rect(dx, ty + 134f, dw, 44f),
                "FIELD NOTE: " + BestiaryCatalogPolicy.GetVisibleFieldRecord(sel, selTier), bodyStyle);
        }

        private void DrawToastBanner()
        {
            float alpha = toastRemainingSeconds > ToastFadeSeconds
                ? 1f
                : Mathf.Clamp01(toastRemainingSeconds / ToastFadeSeconds);

            float tw = Mathf.Min(460f, Screen.width - 40f);
            float th = 32f;
            float tx = (Screen.width - tw) * 0.5f;
            float ty = Screen.height - 54f;
            Rect rect = new Rect(tx, ty, tw, th);

            Color bg = GameColorSystem.UiPanelBackground;
            bg.a *= alpha;
            Color border = GameColorSystem.UiArtifactAccent;
            border.a *= alpha;
            Color text = GameColorSystem.UiTextPrimary;
            text.a *= alpha;

            DrawSolid(rect, bg);
            DrawBorder(rect, border, 1.5f);

            toastStyle.normal.textColor = text;
            GUI.Label(rect, lastToastMessage, toastStyle);
        }

        private void DrawSolid(Rect rect, Color color)
        {
            Color prev = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, whitePixel);
            GUI.color = prev;
        }

        private void DrawBorder(Rect rect, Color color, float thickness)
        {
            DrawSolid(new Rect(rect.x, rect.y, rect.width, thickness), color);
            DrawSolid(new Rect(rect.x, rect.yMax - thickness, rect.width, thickness), color);
            DrawSolid(new Rect(rect.x, rect.y, thickness, rect.height), color);
            DrawSolid(new Rect(rect.xMax - thickness, rect.y, thickness, rect.height), color);
        }
    }
}
