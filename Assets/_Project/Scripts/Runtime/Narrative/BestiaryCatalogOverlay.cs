using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using WhereTheSoundingsEnd.Inventory;
using WhereTheSoundingsEnd.World;

namespace WhereTheSoundingsEnd.Narrative
{
    /// <summary>
    /// Progressive Bestiary & Catch Catalog overlay [C].
    /// Shows pure black silhouette PNGs when unlock conditions are not yet met,
    /// gradually revealing name -> full artwork & habitat/behavior -> full field record
    /// as the player catches specimens or stays close to creatures for enough seconds.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class BestiaryCatalogOverlay : MonoBehaviour
    {
        [SerializeField, Min(4f)] private float creatureObservationRadiusMeters = 36f;

        private bool isOpen;
        private int selectedIndex;
        private Vector2 scrollPos;

        private readonly Dictionary<string, int> encounterCounts =
            new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, float> closeTimeSeconds =
            new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> observedPlacementIds =
            new HashSet<string>(StringComparer.Ordinal);
        private bool seededPlacements;

        private SpatialCargoHold cargoHold;
        private DreadAndApparitionDirector dreadDirector;

        private GUIStyle headerStyle;
        private GUIStyle titleStyle;
        private GUIStyle bodyStyle;
        private GUIStyle mutedStyle;
        private Texture2D whitePixel;

        public bool IsOpen => isOpen;

        private void Awake()
        {
            cargoHold = FindFirstObjectByType<SpatialCargoHold>();
            dreadDirector = FindFirstObjectByType<DreadAndApparitionDirector>();
            SeedPlacements();
        }

        private void OnDestroy()
        {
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

            int count;
            encounterCounts.TryGetValue(entry.EntryId, out count);
            encounterCounts[entry.EntryId] = count + 1;

            if (!float.IsNaN(deltaCloseSeconds) && !float.IsInfinity(deltaCloseSeconds) && deltaCloseSeconds > 0f)
                AddCloseTime(entry.EntryId, deltaCloseSeconds);
        }

        public void AddCloseTime(string entryId, float deltaSeconds)
        {
            if (float.IsNaN(deltaSeconds) || float.IsInfinity(deltaSeconds) || deltaSeconds <= 0f) return;
            BestiaryEntryDefinition entry;
            if (!BestiaryCatalogPolicy.TryGetById(entryId, out entry)) return;

            float cur;
            closeTimeSeconds.TryGetValue(entry.EntryId, out cur);
            closeTimeSeconds[entry.EntryId] = cur + deltaSeconds;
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
            }
        }

        private void OnGUI()
        {
            if (!isOpen || Event.current == null) return;
            EnsureStyles();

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
