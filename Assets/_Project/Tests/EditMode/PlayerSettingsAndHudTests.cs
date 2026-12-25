using NUnit.Framework;
using WhereTheSoundingsEnd.Core;
using WhereTheSoundingsEnd.Narrative;

namespace WhereTheSoundingsEnd.Tests.EditMode
{
    public sealed class PlayerSettingsAndHudTests
    {
        [Test]
        public void CycleGraphicsTier_LoopsThroughAllQualityLevels()
        {
            GraphicsQualityTier t = GraphicsQualityTier.Low;
            t = PlayerSettingsAndHudPolicy.CycleGraphicsTier(t);
            Assert.That(t, Is.EqualTo(GraphicsQualityTier.Medium));
            t = PlayerSettingsAndHudPolicy.CycleGraphicsTier(t);
            Assert.That(t, Is.EqualTo(GraphicsQualityTier.High));
            t = PlayerSettingsAndHudPolicy.CycleGraphicsTier(t);
            Assert.That(t, Is.EqualTo(GraphicsQualityTier.UltraRayTraced));
            t = PlayerSettingsAndHudPolicy.CycleGraphicsTier(t);
            Assert.That(t, Is.EqualTo(GraphicsQualityTier.Low));
        }

        [Test]
        public void PlayerSettingsState_ClampsInvalidValuesAndFormatsHudStrings()
        {
            PlayerSettingsState state = new PlayerSettingsState(
                GraphicsQualityTier.High, true, float.NaN, false, 2.5f, false, true);
            Assert.That(state.HapticIntensity, Is.EqualTo(1.0f));
            Assert.That(state.MasterVolume, Is.EqualTo(1.0f));
            Assert.That(PlayerSettingsAndHudPolicy.FormatCompactControlsLine(), Does.Contain("F2 Settings"));
            Assert.That(PlayerSettingsAndHudPolicy.FormatGraphicsTierLabel(GraphicsQualityTier.UltraRayTraced), Does.Contain("RT"));
        }
    }
}
