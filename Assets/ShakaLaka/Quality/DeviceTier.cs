namespace ShakaLaka.Quality
{
    /// <summary>
    /// How much phone the app is running on. The tier is decided from the memory and core count
    /// Android reports, and it changes only numbers that are safe to change: the frame rate, how
    /// many thumbnails are decoded at once, and how large a thumbnail may be. Nothing that would
    /// remove a feature is tied to the tier, so a small phone can still draw, recognise, place and
    /// save.
    /// </summary>
    public enum DeviceTier
    {
        Low = 0,
        Medium = 1,
        High = 2
    }

    /// <summary>Where the tier boundaries sit. Kept here so the tests and the profile agree.</summary>
    public static class DeviceTierRules
    {
        /// <summary>Below this much RAM a phone is treated as low end (3 GB).</summary>
        public const int LowMemoryMegabytes = 3072;

        /// <summary>At or above this much RAM a phone is treated as high end (6 GB).</summary>
        public const int HighMemoryMegabytes = 6144;

        /// <summary>Fewer than four cores is low end however much RAM is reported.</summary>
        public const int LowCoreCount = 4;

        /// <summary>
        /// Zero means "the platform did not tell us", which happens in the editor and on a few
        /// devices. Unknown hardware must never be treated as the worst possible phone.
        /// </summary>
        public static DeviceTier Classify(int memoryMegabytes, int processorCount)
        {
            if (memoryMegabytes <= 0 && processorCount <= 0)
            {
                return DeviceTier.Medium;
            }

            if (processorCount > 0 && processorCount < LowCoreCount)
            {
                return DeviceTier.Low;
            }

            if (memoryMegabytes > 0 && memoryMegabytes < LowMemoryMegabytes)
            {
                return DeviceTier.Low;
            }

            if (memoryMegabytes >= HighMemoryMegabytes)
            {
                return DeviceTier.High;
            }

            return DeviceTier.Medium;
        }
    }
}
