using System;
using System.Collections.Generic;
using NUnit.Framework;
using ShakaLaka.App;
using ShakaLaka.Layout;
using ShakaLaka.Quality;
using ShakaLaka.Settings;
using UnityEngine;

namespace ShakaLaka.Tests
{
    /// <summary>
    /// EditMode cover for Phase 9: device tiering, bounded thumbnails, the offline monitor, the
    /// retry budget, the comfort settings, contrast and finger-target maths, and the one extra
    /// screen transition that makes "Try again" possible. No device and no GPU: resampling is
    /// plain array maths and storage is faked.
    /// </summary>
    public class Phase9Tests
    {
        private sealed class MemoryStorage : ISettingsStorage
        {
            public readonly Dictionary<string, string> Values = new Dictionary<string, string>();
            public bool Saved;

            public string GetString(string key, string fallback)
            {
                string value;
                return Values.TryGetValue(key, out value) ? value : fallback;
            }

            public void SetString(string key, string value)
            {
                Values[key] = value;
            }

            public void DeleteKey(string key)
            {
                Values.Remove(key);
            }

            public void Save()
            {
                Saved = true;
            }
        }

        // ---------------------------------------------------------------- device tier

        [Test]
        public void UnknownHardwareIsTreatedAsANormalPhone()
        {
            Assert.AreEqual(DeviceTier.Medium, DeviceTierRules.Classify(0, 0));
            Assert.AreEqual(DeviceTier.Medium, DeviceTierRules.Classify(-1, -1));
        }

        [Test]
        public void FewerThanFourCoresIsLowEnd()
        {
            Assert.AreEqual(DeviceTier.Low, DeviceTierRules.Classify(8192, 2));
            Assert.AreEqual(DeviceTier.Low, DeviceTierRules.Classify(0, 3));
        }

        [Test]
        public void ThreeGigabytesIsLowEnd()
        {
            Assert.AreEqual(DeviceTier.Low, DeviceTierRules.Classify(2048, 8));
            Assert.AreEqual(DeviceTier.Low, DeviceTierRules.Classify(3071, 8));
        }

        [Test]
        public void SixGigabytesIsHighEnd()
        {
            Assert.AreEqual(DeviceTier.High, DeviceTierRules.Classify(6144, 8));
            Assert.AreEqual(DeviceTier.High, DeviceTierRules.Classify(8192, 8));
        }

        [Test]
        public void FourGigabytesIsTheMiddle()
        {
            Assert.AreEqual(DeviceTier.Medium, DeviceTierRules.Classify(4096, 8));
        }

        [Test]
        public void ForDeviceMatchesTheTierItClassified()
        {
            Assert.AreEqual(DeviceTier.Low, PerformanceProfile.ForDevice(2048, 8).Tier);
            Assert.AreEqual(DeviceTier.Medium, PerformanceProfile.ForDevice(4096, 8).Tier);
            Assert.AreEqual(DeviceTier.High, PerformanceProfile.ForDevice(8192, 8).Tier);
        }

        // ---------------------------------------------------------------- performance profile

        [Test]
        public void TheLowTierCapsTheFrameRateAndTheDecodingWork()
        {
            PerformanceProfile profile = PerformanceProfile.ForTier(DeviceTier.Low);

            Assert.AreEqual(30, profile.TargetFrameRate);
            Assert.AreEqual(8, profile.MaxThumbnails);
            Assert.AreEqual(512, profile.MaxThumbnailSize);
        }

        [Test]
        public void TheHighTierAllowsMoreButNotUnbounded()
        {
            PerformanceProfile profile = PerformanceProfile.ForTier(DeviceTier.High);

            Assert.AreEqual(60, profile.TargetFrameRate);
            Assert.AreEqual(20, profile.MaxThumbnails);
            Assert.AreEqual(1024, profile.MaxThumbnailSize);
        }

        [Test]
        public void NoTierRemovesAFeature()
        {
            foreach (DeviceTier tier in Enum.GetValues(typeof(DeviceTier)))
            {
                PerformanceProfile profile = PerformanceProfile.ForTier(tier);
                Assert.GreaterOrEqual(profile.TargetFrameRate, 30, tier.ToString());
                Assert.Greater(profile.MaxThumbnails, 0, tier.ToString());
                Assert.Greater(profile.MaxThumbnailSize, 0, tier.ToString());
                Assert.IsTrue(profile.AnimateTurntable, tier.ToString());
            }
        }

        [Test]
        public void ReducingMotionTurnsOffTheTurntableButKeepsTheProfile()
        {
            PerformanceProfile original = PerformanceProfile.ForTier(DeviceTier.Medium);
            PerformanceProfile reduced = original.WithMotion(false);

            Assert.IsFalse(reduced.AnimateTurntable);
            Assert.AreEqual(original.Tier, reduced.Tier);
            Assert.AreEqual(original.TargetFrameRate, reduced.TargetFrameRate);
            Assert.AreEqual(original.MaxThumbnails, reduced.MaxThumbnails);
            Assert.AreEqual(original.MaxThumbnailSize, reduced.MaxThumbnailSize);
        }

        [Test]
        public void AllowingMotionLeavesTheProfileUntouched()
        {
            PerformanceProfile original = PerformanceProfile.ForTier(DeviceTier.High);

            Assert.AreSame(original, original.WithMotion(true));
        }

        // ---------------------------------------------------------------- thumbnail plan

        [Test]
        public void ALargeLandscapeDrawingIsShrunkAndKeepsItsShape()
        {
            ThumbnailSize size = ThumbnailPlan.Fit(2000, 1000, 512);

            Assert.AreEqual(512, size.Width);
            Assert.AreEqual(256, size.Height);
            Assert.IsTrue(size.NeedsResize);
        }

        [Test]
        public void ALargePortraitDrawingIsShrunkAndKeepsItsShape()
        {
            ThumbnailSize size = ThumbnailPlan.Fit(1000, 2000, 512);

            Assert.AreEqual(256, size.Width);
            Assert.AreEqual(512, size.Height);
            Assert.IsTrue(size.NeedsResize);
        }

        [Test]
        public void ASmallDrawingIsNeverEnlarged()
        {
            ThumbnailSize size = ThumbnailPlan.Fit(400, 300, 768);

            Assert.AreEqual(400, size.Width);
            Assert.AreEqual(300, size.Height);
            Assert.IsFalse(size.NeedsResize);
        }

        [Test]
        public void AnEmptyDrawingHasNoPlan()
        {
            Assert.IsTrue(ThumbnailPlan.Fit(0, 500, 512).IsEmpty);
            Assert.IsTrue(ThumbnailPlan.Fit(500, 0, 512).IsEmpty);
            Assert.IsTrue(ThumbnailPlan.Fit(-1, -1, 512).IsEmpty);
        }

        [Test]
        public void AMissingLimitFallsBackToTheDefault()
        {
            ThumbnailSize size = ThumbnailPlan.Fit(2000, 1000, 0);

            Assert.AreEqual(ThumbnailPlan.DefaultMaxSize, size.Width);
            Assert.AreEqual(ThumbnailPlan.DefaultMaxSize / 2, size.Height);
        }

        // ---------------------------------------------------------------- resampling

        [Test]
        public void ShrinkingToHalfAveragesEachBlock()
        {
            var source = new[]
            {
                new Color32(0, 0, 0, 255),
                new Color32(10, 20, 30, 255),
                new Color32(20, 30, 40, 255),
                new Color32(30, 40, 50, 255),
            };

            Color32[] result = TextureResampler.Downscale(source, 2, 2, 1, 1);

            Assert.AreEqual(1, result.Length);
            Assert.AreEqual(15, result[0].r);
            Assert.AreEqual(22, result[0].g);
            Assert.AreEqual(30, result[0].b);
            Assert.AreEqual(255, result[0].a);
        }

        [Test]
        public void ShrinkingToOneColumnKeepsEveryRow()
        {
            var source = new[]
            {
                new Color32(0, 0, 0, 255),
                new Color32(100, 100, 100, 255),
                new Color32(200, 200, 200, 255),
                new Color32(40, 40, 40, 255),
            };

            Color32[] result = TextureResampler.Downscale(source, 2, 2, 1, 2);

            Assert.AreEqual(2, result.Length);
            Assert.AreEqual(50, result[0].r);
            Assert.AreEqual(120, result[1].r);
        }

        [Test]
        public void NothingIsDoneWhenThereIsNothingToDo()
        {
            var source = new[] { new Color32(1, 2, 3, 255) };

            Assert.AreSame(source, TextureResampler.Downscale(source, 1, 1, 1, 1));
            Assert.AreSame(source, TextureResampler.Downscale(source, 1, 1, 4, 4));
            Assert.AreSame(source, TextureResampler.Downscale(source, 1, 1, 0, 1));
            Assert.IsNull(TextureResampler.Downscale(null, 1, 1, 1, 1));
        }

        [Test]
        public void AShortPixelBufferIsReturnedUntouchedInsteadOfCrashing()
        {
            var source = new[] { new Color32(1, 2, 3, 255) };

            Assert.AreSame(source, TextureResampler.Downscale(source, 4, 4, 1, 1));
        }

        // ---------------------------------------------------------------- connection monitor

        [Test]
        public void OneFailureIsNotEnoughToSayOffline()
        {
            var monitor = new ConnectionMonitor();

            monitor.RecordTransportFailure(10f);

            Assert.AreEqual(ConnectionState.Unknown, monitor.State);
            Assert.IsNull(monitor.HomeNotice);
        }

        [Test]
        public void TwoFailuresInARowAnnounceOfflineOnHome()
        {
            var monitor = new ConnectionMonitor();

            monitor.RecordTransportFailure(10f);
            monitor.RecordTransportFailure(20f);

            Assert.IsTrue(monitor.IsOffline);
            Assert.IsTrue(monitor.HomeNotice.Contains("still draw"));
        }

        [Test]
        public void AnAnswerEvenAnUnhappyOneProvesTheHelperIsThere()
        {
            var monitor = new ConnectionMonitor();
            monitor.RecordTransportFailure(10f);
            monitor.RecordTransportFailure(20f);

            monitor.RecordResponse(30f);

            Assert.AreEqual(ConnectionState.Online, monitor.State);
            Assert.AreEqual(0, monitor.ConsecutiveFailures);
            Assert.IsNull(monitor.HomeNotice);
        }

        [Test]
        public void ResetForgetsEverything()
        {
            var monitor = new ConnectionMonitor();
            monitor.RecordTransportFailure(10f);
            monitor.RecordTransportFailure(20f);

            monitor.Reset();

            Assert.AreEqual(ConnectionState.Unknown, monitor.State);
            Assert.AreEqual(0, monitor.ConsecutiveFailures);
        }

        // ---------------------------------------------------------------- retry budget

        [Test]
        public void ThreeRetriesAreAvailableThenTheBudgetIsSpent()
        {
            var budget = new RetryBudget();

            Assert.IsTrue(budget.TryConsume(0f));
            Assert.IsTrue(budget.TryConsume(RetryBudget.CooldownSeconds));
            Assert.IsTrue(budget.TryConsume(RetryBudget.CooldownSeconds * 2f));
            Assert.IsFalse(budget.TryConsume(RetryBudget.CooldownSeconds * 3f));
            Assert.AreEqual(0, budget.Remaining);
            StringAssert.Contains("new drawing", budget.WaitMessage);
        }

        [Test]
        public void TheCooldownStopsAChildHammeringTheButton()
        {
            var budget = new RetryBudget();

            Assert.IsTrue(budget.TryConsume(100f));
            Assert.IsFalse(budget.TryConsume(101f));
            Assert.IsFalse(budget.TryConsume(100f));
            Assert.AreEqual(1, budget.Used);
            StringAssert.Contains("wait", budget.WaitMessage);
        }

        [Test]
        public void ANewDrawingRestoresTheBudget()
        {
            var budget = new RetryBudget();
            for (int i = 0; i < RetryBudget.MaxRetries; i++)
            {
                budget.TryConsume(i * RetryBudget.CooldownSeconds);
            }

            budget.Reset();

            Assert.AreEqual(RetryBudget.MaxRetries, budget.Remaining);
            Assert.IsTrue(budget.TryConsume(999f));
        }

        // ---------------------------------------------------------------- comfort settings

        [Test]
        public void TheComfortDefaultsAreNeutral()
        {
            var settings = new AccessibilitySettings(new MemoryStorage());

            Assert.AreEqual(1f, settings.TextScale, 0.0001f);
            Assert.IsFalse(settings.ReduceMotion);
        }

        [Test]
        public void LargerTextRoundTripsAndIsSaved()
        {
            var storage = new MemoryStorage();
            var settings = new AccessibilitySettings(storage);

            settings.SetTextScale(AccessibilitySettings.LargeTextScale);

            Assert.AreEqual(1.3f, settings.TextScale, 0.0001f);
            Assert.IsTrue(storage.Saved);
        }

        [Test]
        public void ASillyTextScaleIsClampedInsteadOfBreakingTheLayout()
        {
            var settings = new AccessibilitySettings(new MemoryStorage());

            settings.SetTextScale(0.1f);
            Assert.AreEqual(AccessibilitySettings.MinimumTextScale, settings.TextScale, 0.0001f);

            settings.SetTextScale(9f);
            Assert.AreEqual(AccessibilitySettings.MaximumTextScale, settings.TextScale, 0.0001f);

            Assert.AreEqual(1f, AccessibilitySettings.ClampTextScale(float.NaN), 0.0001f);
        }

        [Test]
        public void ReduceMotionRoundTrips()
        {
            var settings = new AccessibilitySettings(new MemoryStorage());

            settings.SetReduceMotion(true);
            Assert.IsTrue(settings.ReduceMotion);

            settings.SetReduceMotion(false);
            Assert.IsFalse(settings.ReduceMotion);
        }

        [Test]
        public void ResettingTheComfortOptionsGoesBackToTheDefaults()
        {
            var storage = new MemoryStorage();
            var settings = new AccessibilitySettings(storage);
            settings.SetTextScale(AccessibilitySettings.LargeTextScale);
            settings.SetReduceMotion(true);

            settings.Reset();

            Assert.AreEqual(1f, settings.TextScale, 0.0001f);
            Assert.IsFalse(settings.ReduceMotion);
            Assert.IsTrue(storage.Saved);
        }

        // ---------------------------------------------------------------- contrast

        [Test]
        public void BlackOnWhiteIsTheMaximumRatio()
        {
            Assert.AreEqual(21f, ContrastRatio.Between(Color.black, Color.white), 0.001f);
            Assert.AreEqual(21f, ContrastRatio.Between(Color.white, Color.black), 0.001f);
        }

        [Test]
        public void AColourAgainstItselfIsOneToOne()
        {
            Assert.AreEqual(1f, ContrastRatio.Between(AppUi.Surface, AppUi.Surface), 0.001f);
        }

        [Test]
        public void TheBodyPaletteIsReadable()
        {
            Assert.IsTrue(ContrastRatio.MeetsBodyText(
                ContrastRatio.Between(AppUi.Background, AppUi.TextColor)));
            Assert.IsTrue(ContrastRatio.MeetsBodyText(
                ContrastRatio.Between(AppUi.Background, AppUi.Muted)));
            Assert.IsTrue(ContrastRatio.MeetsBodyText(
                ContrastRatio.Between(AppUi.Card, AppUi.Muted)));
        }

        [Test]
        public void ButtonInkIsChosenSoTheAccentStaysReadable()
        {
            Color ink = AppUi.LegibleText(AppUi.Accent, AppUi.TextColor);

            Assert.IsTrue(ContrastRatio.MeetsBodyText(ContrastRatio.Between(AppUi.Accent, ink)));
            Assert.IsTrue(ContrastRatio.MeetsBodyText(ContrastRatio.Between(AppUi.Surface, AppUi.LegibleText(AppUi.Surface, AppUi.TextColor))));
        }

        // ---------------------------------------------------------------- finger targets

        [Test]
        public void FortyEightDpGrowsWithTheScreenDensity()
        {
            Assert.AreEqual(48f, TouchTargets.MinimumPixels(160f), 0.001f);
            Assert.AreEqual(96f, TouchTargets.MinimumPixels(320f), 0.001f);
            Assert.AreEqual(144f, TouchTargets.MinimumPixels(480f), 0.001f);
        }

        [Test]
        public void AMissingDensityFallsBackToTheDesignValue()
        {
            Assert.AreEqual(48f, TouchTargets.MinimumPixels(0f), 0.001f);
            Assert.AreEqual(48f, TouchTargets.MinimumPixels(-1f), 0.001f);
        }

        [Test]
        public void TheReferenceCanvasGivesAChildsFinger144Units()
        {
            Assert.AreEqual(144f, TouchTargets.MinimumReferenceUnits(1920f), 0.001f);
            Assert.AreEqual(
                TouchTargets.MinimumDp,
                TouchTargets.MinimumReferenceUnits(0f),
                0.001f);
        }

        // ---------------------------------------------------------------- flow

        [Test]
        public void TryingAgainGoesBackThroughProcessing()
        {
            Assert.IsTrue(AppFlow.CanTransition(AppScreenId.Preview, AppScreenId.Processing));
            Assert.IsFalse(AppFlow.CanTransition(AppScreenId.Home, AppScreenId.Processing));
            Assert.IsFalse(AppFlow.CanTransition(AppScreenId.Drawing, AppScreenId.Preview));
        }
    }
}
