using NUnit.Framework;
using WhereTheSoundingsEnd.Narrative;

namespace WhereTheSoundingsEnd.Tests.EditMode
{
    public sealed class NewPlayerGuideTests
    {
        private static readonly GuideStepId[] OrderedSteps =
        {
            GuideStepId.CastOff,
            GuideStepId.CheckChartAndReadiness,
            GuideStepId.CastAndFish,
            GuideStepId.OpenCargoHold,
            GuideStepId.InspectFieldJournal,
            GuideStepId.ReturnToMarket,
            GuideStepId.Complete
        };

        [Test]
        public void GetStepInfo_AllSixStepsHaveValidMetadata()
        {
            for (int i = 0; i < 6; i++)
            {
                GuideStepId step = OrderedSteps[i];
                GuideStepInfo info = NewPlayerGuidePolicy.GetStepInfo(step);

                Assert.That(info.Id, Is.EqualTo(step));
                Assert.That(info.StepNumber, Is.EqualTo(i + 1));
                Assert.That(info.TotalSteps, Is.EqualTo(NewPlayerGuidePolicy.TotalGuideSteps));
                Assert.That(info.Title, Is.Not.Empty);
                Assert.That(info.Instruction, Is.Not.Empty);
                Assert.That(info.KeyHint, Is.Not.Empty);
                Assert.That(info.IconKey, Is.Not.Empty);
            }
        }

        [Test]
        public void GetProgressRatio_IsStrictlyIncreasingAndReachesOneAtComplete()
        {
            float previous = -1f;
            for (int i = 0; i < OrderedSteps.Length; i++)
            {
                float ratio = NewPlayerGuidePolicy.GetProgressRatio(OrderedSteps[i]);
                Assert.That(ratio, Is.GreaterThanOrEqualTo(0f));
                Assert.That(ratio, Is.LessThanOrEqualTo(1f));
                Assert.That(ratio, Is.GreaterThan(previous));
                previous = ratio;
            }

            Assert.That(NewPlayerGuidePolicy.GetProgressRatio(GuideStepId.CastOff), Is.EqualTo(0f));
            Assert.That(NewPlayerGuidePolicy.GetProgressRatio(GuideStepId.Complete), Is.EqualTo(1f));
        }

        [Test]
        public void AdvanceStep_ProgressesInOrderAndClampsAtComplete()
        {
            GuideStepId current = GuideStepId.CastOff;
            for (int i = 1; i < OrderedSteps.Length; i++)
            {
                current = NewPlayerGuidePolicy.AdvanceStep(current);
                Assert.That(current, Is.EqualTo(OrderedSteps[i]));
            }

            Assert.That(NewPlayerGuidePolicy.AdvanceStep(GuideStepId.Complete), Is.EqualTo(GuideStepId.Complete));
        }

        [Test]
        public void FormatStepHeader_FormatsActiveAndCompleteHeaders()
        {
            GuideStepInfo first = NewPlayerGuidePolicy.GetStepInfo(GuideStepId.CastOff);
            Assert.That(
                NewPlayerGuidePolicy.FormatStepHeader(first),
                Is.EqualTo("GUIDE 1/6  ·  CAST OFF"));

            GuideStepInfo last = NewPlayerGuidePolicy.GetStepInfo(GuideStepId.ReturnToMarket);
            Assert.That(
                NewPlayerGuidePolicy.FormatStepHeader(last),
                Is.EqualTo("GUIDE 6/6  ·  RETURN TO MARKET"));

            GuideStepInfo done = NewPlayerGuidePolicy.GetStepInfo(GuideStepId.Complete);
            Assert.That(
                NewPlayerGuidePolicy.FormatStepHeader(done),
                Does.StartWith("GUIDE COMPLETE"));
        }

        [Test]
        public void IconKeys_ResolveToKnownUiIconPaths()
        {
            for (int i = 0; i < OrderedSteps.Length; i++)
            {
                GuideStepInfo info = NewPlayerGuidePolicy.GetStepInfo(OrderedSteps[i]);
                string resolved = GameArtCatalog.ResolveUiIconPath(info.IconKey);
                Assert.That(resolved, Is.Not.Null.And.Not.Empty, "Unresolved IconKey for step " + info.Id);
                Assert.That(resolved, Does.StartWith("Art/ui/"));
            }
        }
    }
}
