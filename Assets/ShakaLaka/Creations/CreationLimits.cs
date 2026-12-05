namespace ShakaLaka.Creations
{
    /// <summary>
    /// How many creations may be kept and how big one drawing may be. Pure data, so the rules can
    /// be tested with tiny numbers instead of filling a real device.
    /// </summary>
    public readonly struct CreationLimits
    {
        /// <summary>100 creations at up to 8 MB each: generous for a child, bounded for storage.</summary>
        public static CreationLimits Default
        {
            get { return new CreationLimits(100, 8 * 1024 * 1024); }
        }

        public CreationLimits(int maxCreations, int maxDrawingBytes)
        {
            MaxCreations = maxCreations < 1 ? 1 : maxCreations;
            MaxDrawingBytes = maxDrawingBytes < 1 ? 1 : maxDrawingBytes;
        }

        public int MaxCreations { get; }

        public int MaxDrawingBytes { get; }
    }
}
