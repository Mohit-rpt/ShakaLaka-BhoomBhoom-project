namespace ShakaLaka.AR
{
    /// <summary>
    /// The rules for when a tap may place a character. Pure C# on purpose: a double tap, a tap
    /// with no surface, or a second placement can be tested without AR Foundation or a device.
    /// </summary>
    public sealed class PlacementRules
    {
        private readonly bool _singlePlacement;

        public PlacementRules(bool singlePlacement = true)
        {
            _singlePlacement = singlePlacement;
        }

        /// <summary>When true (the default), only the first placement is accepted.</summary>
        public bool SinglePlacement
        {
            get { return _singlePlacement; }
        }

        public bool HasPlaced { get; private set; }

        /// <summary>
        /// Whether a tap would place something: it needs a surface under the finger, and (unless
        /// re-placement is allowed) nothing may already be placed.
        /// </summary>
        public bool CanPlace(bool hasSurface)
        {
            if (!hasSurface)
            {
                return false;
            }

            return !_singlePlacement || !HasPlaced;
        }

        /// <summary>
        /// Records a placement if the rules allow it. Returns false for a duplicate or a tap that
        /// hit nothing, so a stray second tap cannot move or duplicate the character.
        /// </summary>
        public bool TryRecordPlacement(bool hasSurface)
        {
            if (!CanPlace(hasSurface))
            {
                return false;
            }

            HasPlaced = true;
            return true;
        }

        public void Reset()
        {
            HasPlaced = false;
        }
    }
}
