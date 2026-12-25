using System;
using System.Collections.Generic;

namespace WhereTheSoundingsEnd.Narrative
{
    public enum CinematicMilestone
    {
        OpeningRecord,
        FirstDeparture,
        AllCluesGathered,
        FirstPredatorContact,
        VesselLost
    }

    public enum CinematicShotPreset
    {
        WideHorizon,
        BowLowAngle,
        LighthousePan,
        OverheadHold
    }

    public readonly struct CinematicCueSpec
    {
        public readonly CinematicMilestone Milestone;
        public readonly CinematicShotPreset ShotPreset;
        public readonly float DurationSeconds;
        public readonly bool UseStaticFadeWhenReducedMotion;
        public readonly string TitleCard;

        public CinematicCueSpec(
            CinematicMilestone milestone,
            CinematicShotPreset shotPreset,
            float durationSeconds,
            bool useStaticFadeWhenReducedMotion,
            string titleCard)
        {
            Milestone = milestone;
            ShotPreset = shotPreset;
            DurationSeconds = Math.Max(0.5f, durationSeconds);
            UseStaticFadeWhenReducedMotion = useStaticFadeWhenReducedMotion;
            TitleCard = titleCard ?? string.Empty;
        }
    }

    /// <summary>
    /// Session-level presentation rules for one-time resident introductions and milestone cinematics.
    /// This state is deliberately cosmetic and is not campaign progression.
    /// </summary>
    public static class CinematicSequencePolicy
    {
        public const int MaximumNpcIdLength = 128;

        public static CinematicCueSpec GetMilestoneCue(CinematicMilestone milestone, bool reducedMotion)
        {
            switch (milestone)
            {
                case CinematicMilestone.FirstDeparture:
                    return new CinematicCueSpec(
                        milestone, CinematicShotPreset.WideHorizon,
                        reducedMotion ? 2.0f : 4.2f, reducedMotion,
                        "BEYOND THE BREAKWATER");
                case CinematicMilestone.AllCluesGathered:
                    return new CinematicCueSpec(
                        milestone, CinematicShotPreset.LighthousePan,
                        reducedMotion ? 2.2f : 5.0f, reducedMotion,
                        "FOUR ACCOUNTS, NO ANSWER");
                case CinematicMilestone.FirstPredatorContact:
                    return new CinematicCueSpec(
                        milestone, CinematicShotPreset.BowLowAngle,
                        reducedMotion ? 1.8f : 3.6f, reducedMotion,
                        "SOMETHING FOLLOWED THE WAKE");
                case CinematicMilestone.VesselLost:
                    return new CinematicCueSpec(
                        milestone, CinematicShotPreset.OverheadHold,
                        reducedMotion ? 2.8f : 5.5f, reducedMotion,
                        "WHERE THE SOUNDINGS END");
                default:
                    return new CinematicCueSpec(
                        CinematicMilestone.OpeningRecord, CinematicShotPreset.WideHorizon,
                        reducedMotion ? 2.5f : 5.0f, reducedMotion,
                        "GREYHAVEN");
            }
        }

        public static bool TryRegisterFirstContact(ISet<string> seenNpcIds, string npcId)
        {
            if (seenNpcIds == null)
                throw new ArgumentNullException(nameof(seenNpcIds));

            if (string.IsNullOrWhiteSpace(npcId) ||
                !string.Equals(npcId, npcId.Trim(), StringComparison.Ordinal) ||
                npcId.Length > MaximumNpcIdLength)
                return false;

            return seenNpcIds.Add(npcId);
        }

        public static int GetVisibleCharacterCount(float elapsedSeconds, int textLength, float charactersPerSecond)
        {
            if (textLength <= 0)
                return 0;

            if (float.IsNaN(elapsedSeconds) || float.IsInfinity(elapsedSeconds))
                elapsedSeconds = 0f;
            if (float.IsNaN(charactersPerSecond) || float.IsInfinity(charactersPerSecond))
                charactersPerSecond = 0f;

            double elapsed = Math.Max(0d, elapsedSeconds);
            double rate = Math.Max(0d, charactersPerSecond);
            double reveal = elapsed * rate;
            if (double.IsNaN(reveal) || reveal <= 0d)
                return 0;
            if (double.IsInfinity(reveal) || reveal >= textLength)
                return textLength;

            return (int)Math.Floor(reveal);
        }
    }
}
