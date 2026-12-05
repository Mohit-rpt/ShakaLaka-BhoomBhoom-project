namespace ShakaLaka.Quality
{
    /// <summary>
    /// The numbers the app runs with on this phone. A profile is a plain value produced from the
    /// reported hardware, so the decision can be tested without a device, and the app only has to
    /// apply the result once at startup.
    /// </summary>
    public sealed class PerformanceProfile
    {
        private PerformanceProfile(
            DeviceTier tier,
            int targetFrameRate,
            int maxThumbnails,
            int maxThumbnailSize,
            bool animateTurntable)
        {
            Tier = tier;
            TargetFrameRate = targetFrameRate;
            MaxThumbnails = maxThumbnails;
            MaxThumbnailSize = maxThumbnailSize;
            AnimateTurntable = animateTurntable;
        }

        public DeviceTier Tier { get; private set; }

        /// <summary>The cap passed to Application.targetFrameRate.</summary>
        public int TargetFrameRate { get; private set; }

        /// <summary>How many saved drawings are decoded for the creations list at once.</summary>
        public int MaxThumbnails { get; private set; }

        /// <summary>The longest side of a decoded thumbnail, in pixels.</summary>
        public int MaxThumbnailSize { get; private set; }

        /// <summary>Whether the preview turns the creature. Cheap, but a child can switch it off.</summary>
        public bool AnimateTurntable { get; private set; }

        public static PerformanceProfile ForTier(DeviceTier tier)
        {
            switch (tier)
            {
                case DeviceTier.Low:
                    // A 30 fps cap leaves a slow phone room to keep touch input responsive.
                    return new PerformanceProfile(DeviceTier.Low, 30, 8, 512, true);

                case DeviceTier.High:
                    return new PerformanceProfile(DeviceTier.High, 60, 20, 1024, true);

                default:
                    return new PerformanceProfile(DeviceTier.Medium, 60, 12, 768, true);
            }
        }

        /// <summary>
        /// Classifies the reported hardware and returns the matching profile. Values of zero mean
        /// the platform did not answer; that is treated as a normal phone, never as a broken one.
        /// </summary>
        public static PerformanceProfile ForDevice(int memoryMegabytes, int processorCount)
        {
            return ForTier(DeviceTierRules.Classify(memoryMegabytes, processorCount));
        }

        /// <summary>The profile after the child's reduce-motion setting, which only stops motion.</summary>
        public PerformanceProfile WithMotion(bool motionAllowed)
        {
            if (motionAllowed || !AnimateTurntable)
            {
                return this;
            }

            return new PerformanceProfile(Tier, TargetFrameRate, MaxThumbnails, MaxThumbnailSize, false);
        }

        public override string ToString()
        {
            return "PerformanceProfile(" + Tier + ", " + TargetFrameRate + " fps, " +
                MaxThumbnails + " thumbnails @" + MaxThumbnailSize + "px)";
        }
    }
}
