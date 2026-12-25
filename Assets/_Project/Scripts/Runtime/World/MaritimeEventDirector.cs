using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using WhereTheSoundingsEnd.Core;
using WhereTheSoundingsEnd.Economy;
using WhereTheSoundingsEnd.Inventory;

namespace WhereTheSoundingsEnd.World
{
    public enum MaritimeEventPolarity
    {
        Positive,
        Neutral,
        Negative
    }

    public enum MaritimeEventKind
    {
        CalmCurrentSurge,
        FloatingSalvageCache,
        ClearWaterLull,
        FalseBearingDrift,
        TideSlackShift,
        UnmarkedRadioStatic,
        HullBreachFlooding,
        CargoWashover,
        HarbourFineSeizure,
        RogueSquall
    }

    public sealed class ActiveMaritimeEvent
    {
        public readonly string EventId;
        public readonly MaritimeEventKind Kind;
        public readonly MaritimeEventPolarity Polarity;
        public readonly string Title;
        public readonly string PreventionHint;
        public float RemainingRealSeconds;
        public bool Prevented;
        public bool Resolved;

        public ActiveMaritimeEvent(
            string eventId,
            MaritimeEventKind kind,
            MaritimeEventPolarity polarity,
            string title,
            string preventionHint,
            float durationRealSeconds)
        {
            EventId = eventId;
            Kind = kind;
            Polarity = polarity;
            Title = title;
            PreventionHint = preventionHint;
            RemainingRealSeconds = Mathf.Max(0.5f, durationRealSeconds);
        }
    }

    public readonly struct MaritimeEventPenalty
    {
        public readonly float HullLoss;
        public readonly float EngineLoss;
        public readonly float PanicDelta;
        public readonly bool WashOverFishAndCargo;
        public readonly float WalletLossFraction;
        public readonly bool CanSinkRun;

        public MaritimeEventPenalty(
            float hullLoss,
            float engineLoss,
            float panicDelta,
            bool washOverFishAndCargo,
            float walletLossFraction,
            bool canSinkRun)
        {
            HullLoss = Mathf.Max(0f, hullLoss);
            EngineLoss = Mathf.Max(0f, engineLoss);
            PanicDelta = panicDelta;
            WashOverFishAndCargo = washOverFishAndCargo;
            WalletLossFraction = Mathf.Clamp01(walletLossFraction);
            CanSinkRun = canSinkRun;
        }
    }

    /// <summary>Pure deterministic resolution rules for multi-event outcomes.</summary>
    public static class MaritimeEventOutcomePolicy
    {
        public static MaritimeEventPenalty CalculateFailurePenalty(
            MaritimeEventKind kind,
            float harshness,
            bool prevented)
        {
            if (prevented) return default(MaritimeEventPenalty);
            float h = float.IsNaN(harshness) || float.IsInfinity(harshness) ? 0f : Mathf.Clamp01(harshness);

            switch (kind)
            {
                case MaritimeEventKind.HullBreachFlooding:
                    return new MaritimeEventPenalty(
                        Mathf.Lerp(32f, 100f, h), Mathf.Lerp(18f, 55f, h), 0.22f,
                        h >= 0.55f, 0f, h >= 0.70f);
                case MaritimeEventKind.CargoWashover:
                    return new MaritimeEventPenalty(
                        Mathf.Lerp(10f, 34f, h), Mathf.Lerp(0f, 12f, h), 0.14f,
                        true, 0f, false);
                case MaritimeEventKind.HarbourFineSeizure:
                    return new MaritimeEventPenalty(
                        0f, 0f, 0.10f,
                        false, Mathf.Lerp(0.30f, 1.0f, h), false);
                case MaritimeEventKind.RogueSquall:
                    return new MaritimeEventPenalty(
                        Mathf.Lerp(22f, 68f, h), Mathf.Lerp(18f, 58f, h), 0.20f,
                        h >= 0.48f, 0f, h >= 0.90f);
                default:
                    return default(MaritimeEventPenalty);
            }
        }
    }

    /// <summary>
    /// Real-time escalating multi-event director.
    /// Fires 1, rarely 2, or very rarely 3 simultaneous positive/neutral/negative events.
    /// Severe negative events have warning timers and active prevention (press R to brace/mitigate).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MaritimeEventDirector : MonoBehaviour
    {
        public const string EventStreamId = "world.events";

        [SerializeField] private SeaStateDirector seaState;
        [SerializeField] private VesselConditionController vesselCondition;
        [SerializeField] private SpatialCargoHold cargoHold;
        [SerializeField] private EconomyWalletController wallet;
        [SerializeField] private RegionalChartController regionalChart;
        [SerializeField] private Vector3 harbourOrigin;

        private readonly List<ActiveMaritimeEvent> activeEvents = new List<ActiveMaritimeEvent>();
        private RandomStreamCoordinator randomCoordinator;
        private GameIntelligenceDirector intelligenceDirector;
        private Pcg32Random fallbackRng;
        private float nextEventCountdownGameSeconds = 260f;
        private float currentHarshness;
        private string latestEventNotice = string.Empty;
        private float noticeRemaining;
        private GUIStyle cachedHeaderStyle;
        private GUIStyle cachedRowStyle;
        private GUIStyle cachedNoticeStyle;

        public float CurrentHarshness => currentHarshness;
        public IReadOnlyList<ActiveMaritimeEvent> ActiveEvents => activeEvents;
        public event Action RunLost;

        private Pcg32Random GetRandom()
        {
            if (randomCoordinator == null)
                randomCoordinator = FindFirstObjectByType<RandomStreamCoordinator>();
            if (randomCoordinator != null)
                return randomCoordinator.GetStream(EventStreamId);
            if (fallbackRng == null)
                fallbackRng = new Pcg32Random(SeededRandomRegistry.Hash64(EventStreamId), 71UL);
            return fallbackRng;
        }

        private void Awake()
        {
            if (seaState == null) seaState = FindFirstObjectByType<SeaStateDirector>();
            if (vesselCondition == null) vesselCondition = GetComponent<VesselConditionController>();
            if (cargoHold == null) cargoHold = GetComponent<SpatialCargoHold>();
            if (wallet == null) wallet = GetComponent<EconomyWalletController>();
            if (regionalChart == null) regionalChart = GetComponent<RegionalChartController>();
            if (intelligenceDirector == null) intelligenceDirector = FindFirstObjectByType<GameIntelligenceDirector>();
        }

        private void Update()
        {
            if (Time.timeScale <= 0.0001f) return;

            if (noticeRemaining > 0f) noticeRemaining -= Time.deltaTime;
            UpdateHarshness();
            TickActiveEvents(Time.deltaTime);

            // Real-time counterplay/prevention input for active negative events.
            if (activeEvents.Count > 0 && Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame)
                PreventNextNegativeEvent();

            if (seaState == null) return;
            float gameDelta = Mathf.Max(0f, seaState.LastGameDeltaSeconds);
            if (gameDelta <= 0f) return;

            nextEventCountdownGameSeconds -= gameDelta;
            if (nextEventCountdownGameSeconds > 0f) return;

            Pcg32Random rng = GetRandom();
            int count = WorldEscalationPolicy.RollSimultaneousEventCount(currentHarshness, rng.NextFloat());
            for (int i = 0; i < count; i++)
                SpawnRandomEvent(rng);

            float pacingMultiplier = intelligenceDirector != null
                ? Mathf.Max(0.55f, intelligenceDirector.CurrentPacing.PacingMultiplier)
                : 1f;
            // Higher pacing multiplier (skilled player) shortens the interval between events.
            nextEventCountdownGameSeconds = WorldEscalationPolicy.CalculateEventIntervalGameSeconds(
                currentHarshness, 180f, 460f, rng.NextFloat()) / pacingMultiplier;
        }

        public bool PreventNextNegativeEvent()
        {
            for (int i = 0; i < activeEvents.Count; i++)
            {
                ActiveMaritimeEvent evt = activeEvents[i];
                if (!evt.Resolved && !evt.Prevented && evt.Polarity == MaritimeEventPolarity.Negative)
                {
                    evt.Prevented = true;
                    evt.Resolved = true;
                    if (intelligenceDirector != null) intelligenceDirector.RecordEventPrevented();
                    ShowNotice("PREVENTED: " + evt.Title);
                    return true;
                }
            }
            return false;
        }

        private void UpdateHarshness()
        {
            int day = seaState != null ? seaState.DayNumber : 1;
            float panic = seaState != null ? seaState.PanicLevel : 0f;
            float disturbance = seaState != null ? seaState.SeaDisturbance : 0f;
            string region = regionalChart != null ? regionalChart.CurrentRegionId : "greyhaven";
            float dist = Vector3.Distance(
                new Vector3(transform.position.x, 0f, transform.position.z),
                new Vector3(harbourOrigin.x, 0f, harbourOrigin.z));

            currentHarshness = WorldEscalationPolicy.CalculateHarshness(day, dist, region, panic, disturbance);
        }

        private void SpawnRandomEvent(Pcg32Random rng)
        {
            // Keep maximum simultaneous active events capped at 3.
            if (activeEvents.Count >= 3) return;

            float roll = rng.NextFloat();
            // Positive chance shrinks as harshness climbs; negative chance climbs sharply.
            float positiveCutoff = Mathf.Lerp(0.32f, 0.12f, currentHarshness);
            float neutralCutoff = positiveCutoff + Mathf.Lerp(0.34f, 0.22f, currentHarshness);

            MaritimeEventKind kind;
            MaritimeEventPolarity polarity;
            string title;
            string hint;
            float duration;

            if (roll < positiveCutoff)
            {
                polarity = MaritimeEventPolarity.Positive;
                int pick = rng.NextInt(0, 3);
                if (pick == 0) { kind = MaritimeEventKind.CalmCurrentSurge; title = "Calm Current Surge"; hint = "Hull stress easing"; }
                else if (pick == 1) { kind = MaritimeEventKind.FloatingSalvageCache; title = "Floating Salvage Cache"; hint = "Found drift credit"; }
                else { kind = MaritimeEventKind.ClearWaterLull; title = "Clear-Water Lull"; hint = "Panic recovering"; }
                duration = 4f;
            }
            else if (roll < neutralCutoff)
            {
                polarity = MaritimeEventPolarity.Neutral;
                int pick = rng.NextInt(0, 3);
                if (pick == 0) { kind = MaritimeEventKind.FalseBearingDrift; title = "False Bearing Drift"; hint = "Fog shifting"; }
                else if (pick == 1) { kind = MaritimeEventKind.TideSlackShift; title = "Tide Slack Shift"; hint = "Sea state settling"; }
                else { kind = MaritimeEventKind.UnmarkedRadioStatic; title = "Unmarked Radio Static"; hint = "Acoustic burst emitted"; }
                duration = 5f;
            }
            else
            {
                polarity = MaritimeEventPolarity.Negative;
                int pick = rng.NextInt(0, 4);
                if (pick == 0) { kind = MaritimeEventKind.HullBreachFlooding; title = "Hull Breach / Flooding"; hint = "[R] BRACE & PUMP"; }
                else if (pick == 1) { kind = MaritimeEventKind.CargoWashover; title = "Cargo Washover"; hint = "[R] SECURE HOLD"; }
                else if (pick == 2) { kind = MaritimeEventKind.HarbourFineSeizure; title = "Debtor Lien / Seizure"; hint = "[R] CONTEST / MITIGATE"; }
                else { kind = MaritimeEventKind.RogueSquall; title = "Rogue Squall"; hint = "[R] HEAVE TO"; }
                duration = Mathf.Lerp(9.5f, 4.0f, currentHarshness);
            }

            activeEvents.Add(new ActiveMaritimeEvent(
                Guid.NewGuid().ToString("N"), kind, polarity, title, hint, duration));
        }

        private void TickActiveEvents(float deltaTime)
        {
            for (int i = activeEvents.Count - 1; i >= 0; i--)
            {
                ActiveMaritimeEvent evt = activeEvents[i];
                if (evt.Resolved)
                {
                    activeEvents.RemoveAt(i);
                    continue;
                }

                evt.RemainingRealSeconds -= deltaTime;
                if (evt.RemainingRealSeconds <= 0f)
                {
                    ResolveEvent(evt);
                    evt.Resolved = true;
                    activeEvents.RemoveAt(i);
                }
            }
        }

        private void ResolveEvent(ActiveMaritimeEvent evt)
        {
            if (evt.Polarity == MaritimeEventPolarity.Positive)
            {
                if (evt.Kind == MaritimeEventKind.FloatingSalvageCache && wallet != null)
                {
                    long bonusCents = Mathf.RoundToInt(Mathf.Lerp(1500f, 6500f, currentHarshness));
                    wallet.TryApplyTransaction("event.salvage." + evt.EventId, bonusCents);
                    ShowNotice("[+] " + evt.Title + " (+$" + (bonusCents / 100m).ToString("0.00") + ")");
                }
                else if (evt.Kind == MaritimeEventKind.ClearWaterLull && seaState != null)
                {
                    seaState.AddPanic(-0.12f);
                    ShowNotice("[+] " + evt.Title + " (panic eased)");
                }
                else if (vesselCondition != null)
                {
                    vesselCondition.RepairHull(8f);
                    ShowNotice("[+] " + evt.Title + " (+hull margin)");
                }
                return;
            }

            if (evt.Polarity == MaritimeEventPolarity.Neutral)
            {
                if (evt.Kind == MaritimeEventKind.UnmarkedRadioStatic)
                {
                    AcousticEventBus.Publish(new AcousticSignal(
                        "event.static." + evt.EventId,
                        AcousticEventKind.EnvironmentalReturn,
                        regionalChart != null ? regionalChart.CurrentRegionId : "greyhaven",
                        transform.position, 0.78f, 320f,
                        seaState != null ? seaState.ElapsedGameSeconds : 0.0));
                }
                else if (seaState != null)
                {
                    seaState.AddDisturbance(evt.Kind == MaritimeEventKind.FalseBearingDrift ? 0.05f : -0.04f);
                }
                ShowNotice("[=] " + evt.Title);
                return;
            }

            MaritimeEventPenalty penalty = MaritimeEventOutcomePolicy.CalculateFailurePenalty(
                evt.Kind, currentHarshness, evt.Prevented);

            if (vesselCondition != null && (penalty.HullLoss > 0f || penalty.EngineLoss > 0f))
                vesselCondition.ApplyWear(penalty.HullLoss, penalty.EngineLoss, evt.Title);

            if (seaState != null && penalty.PanicDelta != 0f)
                seaState.AddPanic(penalty.PanicDelta);

            if (penalty.WashOverFishAndCargo && cargoHold != null)
                WashOverAllNonCriticalCargo();

            if (penalty.WalletLossFraction > 0f && wallet != null && wallet.WalletCents > 0L)
            {
                long loss = (long)Math.Round(wallet.WalletCents * penalty.WalletLossFraction);
                if (loss > 0L)
                    wallet.TryApplyTransaction("event.seizure." + evt.EventId, -loss);
            }

            if (intelligenceDirector != null) intelligenceDirector.RecordEventFailure();
            ShowNotice("[!] " + evt.Title + " struck!");

            if (penalty.CanSinkRun && vesselCondition != null && vesselCondition.HullIntegrity <= 0.01f)
            {
                ShowNotice("VESSEL LOST — ALL CARGO & FUNDS FORFEITED.");
                if (cargoHold != null) WashOverAllNonCriticalCargo();
                if (wallet != null && wallet.WalletCents > 0L)
                    wallet.TryApplyTransaction("event.sunk." + evt.EventId, -wallet.WalletCents);
                RunLost?.Invoke();
            }
        }

        private void WashOverAllNonCriticalCargo()
        {
            IReadOnlyList<CargoPlacement> placements = cargoHold.Placements;
            List<string> ids = new List<string>(placements.Count);
            for (int i = 0; i < placements.Count; i++)
            {
                CargoPlacement p = placements[i];
                CargoItemDefinition def = p == null ? null : cargoHold.GetItemDefinition(p.itemId);
                if (def != null && !def.IsQuestCritical)
                    ids.Add(p.instanceId);
            }
            for (int i = 0; i < ids.Count; i++)
            {
                CargoPlacement removed;
                cargoHold.TryRemove(ids[i], out removed);
            }
        }

        private void ShowNotice(string text)
        {
            latestEventNotice = text;
            noticeRemaining = 4.5f;
        }

        private void OnGUI()
        {
            if (activeEvents.Count == 0 && noticeRemaining <= 0f) return;

            if (cachedHeaderStyle == null)
            {
                cachedHeaderStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 12,
                    fontStyle = FontStyle.Bold,
                    normal = { textColor = new Color(0.92f, 0.84f, 0.68f) }
                };
                cachedRowStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 12,
                    wordWrap = true,
                    normal = { textColor = Color.white }
                };
                cachedNoticeStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 14,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleCenter,
                    normal = { textColor = new Color(1f, 0.66f, 0.42f) }
                };
            }

            if (activeEvents.Count > 0)
            {
                float x = Screen.width - 332f;
                float y = 20f;
                float height = 28f + activeEvents.Count * 38f;
                GUI.Box(new Rect(x, y, 314f, height), GUIContent.none);
                GUI.Label(new Rect(x + 10f, y + 6f, 294f, 20f),
                    "SEA EVENTS  ·  HARSHNESS " + Mathf.RoundToInt(currentHarshness * 100f) + "%",
                    cachedHeaderStyle);

                for (int i = 0; i < activeEvents.Count; i++)
                {
                    ActiveMaritimeEvent evt = activeEvents[i];
                    string tag = evt.Polarity == MaritimeEventPolarity.Positive ? "[+]" :
                                 evt.Polarity == MaritimeEventPolarity.Neutral ? "[=]" : "[!]";
                    GUI.Label(new Rect(x + 10f, y + 26f + i * 38f, 294f, 34f),
                        tag + " " + evt.Title + " (" + evt.RemainingRealSeconds.ToString("0.0") + "s)\n" + evt.PreventionHint,
                        cachedRowStyle);
                }
            }

            if (noticeRemaining > 0f && !string.IsNullOrEmpty(latestEventNotice))
            {
                GUI.Label(new Rect(Screen.width * 0.5f - 280f, 148f, 560f, 26f),
                    latestEventNotice, cachedNoticeStyle);
            }
        }
    }
}
