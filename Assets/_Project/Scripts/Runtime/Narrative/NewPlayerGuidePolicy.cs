using System;

namespace WhereTheSoundingsEnd.Narrative
{
    public enum GuideStepId
    {
        CastOff = 0,
        CheckChartAndReadiness = 1,
        CastAndFish = 2,
        OpenCargoHold = 3,
        InspectFieldJournal = 4,
        ReturnToMarket = 5,
        Complete = 6
    }

    public readonly struct GuideStepInfo
    {
        public readonly GuideStepId Id;
        public readonly int StepNumber;
        public readonly int TotalSteps;
        public readonly string Title;
        public readonly string Instruction;
        public readonly string KeyHint;
        public readonly string IconKey;

        public GuideStepInfo(
            GuideStepId id,
            int stepNumber,
            int totalSteps,
            string title,
            string instruction,
            string keyHint,
            string iconKey)
        {
            Id = id;
            StepNumber = stepNumber;
            TotalSteps = totalSteps;
            Title = title ?? string.Empty;
            Instruction = instruction ?? string.Empty;
            KeyHint = keyHint ?? string.Empty;
            IconKey = iconKey ?? string.Empty;
        }
    }

    /// <summary>
    /// Pure presentation and progression policy for the optional new-player onboarding guide.
    /// Keeps step text, progression math, and formatting testable outside Unity scenes.
    /// </summary>
    public static class NewPlayerGuidePolicy
    {
        public const int TotalGuideSteps = 6;

        public static GuideStepInfo GetStepInfo(GuideStepId step)
        {
            switch (step)
            {
                case GuideStepId.CastOff:
                    return new GuideStepInfo(
                        GuideStepId.CastOff,
                        1,
                        TotalGuideSteps,
                        "Cast Off",
                        "Ease the throttle away from the Greyhaven pilings to clear the harbour mouth.",
                        "WASD",
                        "anchor");

                case GuideStepId.CheckChartAndReadiness:
                    return new GuideStepInfo(
                        GuideStepId.CheckChartAndReadiness,
                        2,
                        TotalGuideSteps,
                        "Check Chart & Readiness",
                        "Open your chart or readiness drawer to verify hull, fuel, and weather before running out.",
                        "M / F2",
                        "compass");

                case GuideStepId.CastAndFish:
                    return new GuideStepInfo(
                        GuideStepId.CastAndFish,
                        3,
                        TotalGuideSteps,
                        "Cast & Fish",
                        "Cast your line in open water, then strike inside the sweet spot when the float dips.",
                        "F / SPACE",
                        "sonar");

                case GuideStepId.OpenCargoHold:
                    return new GuideStepInfo(
                        GuideStepId.OpenCargoHold,
                        4,
                        TotalGuideSteps,
                        "Open Cargo Hold",
                        "Check how your catch, bait, and supplies sit inside the vessel hold.",
                        "I",
                        "hull");

                case GuideStepId.InspectFieldJournal:
                    return new GuideStepInfo(
                        GuideStepId.InspectFieldJournal,
                        5,
                        TotalGuideSteps,
                        "Inspect Field Journal",
                        "Review recorded species, regional sightings, and recovered harbour notes.",
                        "J",
                        "journal");

                case GuideStepId.ReturnToMarket:
                    return new GuideStepInfo(
                        GuideStepId.ReturnToMarket,
                        6,
                        TotalGuideSteps,
                        "Return to Market",
                        "Dock softly near the quay and open the harbour hub to sell catches, refuel, and repair.",
                        "E",
                        "lantern");

                case GuideStepId.Complete:
                default:
                    return new GuideStepInfo(
                        GuideStepId.Complete,
                        TotalGuideSteps,
                        TotalGuideSteps,
                        "Ready for the Soundings",
                        "Fair winds. Press F1 anytime to reopen or restart this quick guide.",
                        "F1",
                        "anchor");
            }
        }

        public static GuideStepId AdvanceStep(GuideStepId current)
        {
            switch (current)
            {
                case GuideStepId.CastOff: return GuideStepId.CheckChartAndReadiness;
                case GuideStepId.CheckChartAndReadiness: return GuideStepId.CastAndFish;
                case GuideStepId.CastAndFish: return GuideStepId.OpenCargoHold;
                case GuideStepId.OpenCargoHold: return GuideStepId.InspectFieldJournal;
                case GuideStepId.InspectFieldJournal: return GuideStepId.ReturnToMarket;
                case GuideStepId.ReturnToMarket: return GuideStepId.Complete;
                case GuideStepId.Complete:
                default:
                    return GuideStepId.Complete;
            }
        }

        public static float GetProgressRatio(GuideStepId step)
        {
            switch (step)
            {
                case GuideStepId.CastOff: return 0f;
                case GuideStepId.CheckChartAndReadiness: return 1f / TotalGuideSteps;
                case GuideStepId.CastAndFish: return 2f / TotalGuideSteps;
                case GuideStepId.OpenCargoHold: return 3f / TotalGuideSteps;
                case GuideStepId.InspectFieldJournal: return 4f / TotalGuideSteps;
                case GuideStepId.ReturnToMarket: return 5f / TotalGuideSteps;
                case GuideStepId.Complete:
                default:
                    return 1f;
            }
        }

        public static string FormatStepHeader(GuideStepInfo info)
        {
            string title = string.IsNullOrWhiteSpace(info.Title)
                ? string.Empty
                : info.Title.Trim().ToUpperInvariant();

            if (info.Id == GuideStepId.Complete)
                return string.IsNullOrEmpty(title) ? "GUIDE COMPLETE" : "GUIDE COMPLETE  ·  " + title;

            int total = info.TotalSteps > 0 ? info.TotalSteps : TotalGuideSteps;
            int number = info.StepNumber < 1 ? 1 : (info.StepNumber > total ? total : info.StepNumber);
            return "GUIDE " + number + "/" + total + "  ·  " + title;
        }
    }
}
