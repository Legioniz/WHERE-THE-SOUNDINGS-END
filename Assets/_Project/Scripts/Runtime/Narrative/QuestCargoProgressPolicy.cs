using System;
using WhereTheSoundingsEnd.Inventory;

namespace WhereTheSoundingsEnd.Narrative
{
    /// <summary>
    /// Provenance-based eligibility for regional seafood side-quest objectives.
    /// These checks deliberately use the landed cargo record, not only species name
    /// or the broadest possible depth of a catalogue entry.
    /// </summary>
    public static class QuestCargoProgressPolicy
    {
        public static bool ShouldCountMaraFreshHaul(
            string regionId,
            CargoItemCategory category,
            bool isLegal,
            bool isAberrant)
        {
            return IsRegion(regionId, "greyhaven") &&
                   isLegal &&
                   !isAberrant &&
                   IsCoastalSeafood(category);
        }

        public static bool ShouldCountInezBaitAndNet(
            string regionId,
            CargoItemCategory category,
            bool isLegal,
            bool isAberrant)
        {
            return IsRegion(regionId, "the_shallows") &&
                   isLegal &&
                   !isAberrant &&
                   IsSeafood(category);
        }

        public static bool ShouldCountDoctorColdSpecimen(
            string regionId,
            CargoItemCategory category,
            bool isAberrant)
        {
            return IsRegion(regionId, "the_outer_shoals") &&
                   isAberrant &&
                   IsCoastalSeafood(category);
        }

        public static bool ShouldCountDeepCatchLedger(
            string regionId,
            CargoItemCategory category,
            FishHabitat habitats,
            float catchDepthMetres,
            float speciesMinimumDepthMetres,
            float speciesMaximumDepthMetres,
            bool isLegal,
            bool isAberrant)
        {
            return IsRegion(regionId, "the_hollow_trench") &&
                   category == CargoItemCategory.Fish &&
                   (habitats & FishHabitat.DeepWater) != 0 &&
                   IsFinite(catchDepthMetres) &&
                   catchDepthMetres >= 120f &&
                   IsFinite(speciesMinimumDepthMetres) &&
                   IsFinite(speciesMaximumDepthMetres) &&
                   speciesMinimumDepthMetres >= 0f &&
                   speciesMaximumDepthMetres >= speciesMinimumDepthMetres &&
                   catchDepthMetres >= speciesMinimumDepthMetres &&
                   catchDepthMetres <= speciesMaximumDepthMetres &&
                   isLegal &&
                   !isAberrant;
        }

        private static bool IsCoastalSeafood(CargoItemCategory category)
        {
            return category == CargoItemCategory.Fish ||
                   category == CargoItemCategory.Shellfish ||
                   category == CargoItemCategory.Cephalopod;
        }

        private static bool IsSeafood(CargoItemCategory category)
        {
            return IsCoastalSeafood(category) || category == CargoItemCategory.Seaweed;
        }

        private static bool IsRegion(string actual, string expected)
        {
            return !string.IsNullOrWhiteSpace(actual) &&
                   string.Equals(actual.Trim(), expected, StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsFinite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }
    }
}
