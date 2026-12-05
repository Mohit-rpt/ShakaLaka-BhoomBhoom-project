namespace ShakaLaka.AR
{
    /// <summary>
    /// How much bigger or smaller a child may pinch a placed creature, as a multiplier of the
    /// size it had when it was placed. Pure data on purpose: the clamp can be tested without a
    /// device, and a wild pinch can never turn the creature into a speck or a mountain.
    /// </summary>
    public readonly struct ManipulationLimits
    {
        /// <summary>Half size to twice size. Small enough to be gentle, wide enough to be fun.</summary>
        public static ManipulationLimits Default
        {
            get { return new ManipulationLimits(0.5f, 2f); }
        }

        public ManipulationLimits(float minScale, float maxScale)
        {
            // A broken pair must not make the creature un-touchable: fall back to something sane.
            if (minScale <= 0f)
            {
                minScale = 0.1f;
            }

            if (maxScale < minScale)
            {
                maxScale = minScale;
            }

            MinScale = minScale;
            MaxScale = maxScale;
        }

        public float MinScale { get; }

        public float MaxScale { get; }

        /// <summary>Brings any pinch multiplier back inside the allowed range.</summary>
        public float Clamp(float multiplier)
        {
            if (multiplier < MinScale)
            {
                return MinScale;
            }

            if (multiplier > MaxScale)
            {
                return MaxScale;
            }

            return multiplier;
        }
    }
}
