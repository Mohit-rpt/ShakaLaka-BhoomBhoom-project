using System;
using System.Globalization;

namespace ShakaLaka.Creations
{
    /// <summary>
    /// The few words the creations list needs. Kept out of the UI so "today" and "yesterday" can be
    /// checked without building a screen or waiting until tomorrow.
    /// </summary>
    public static class CreationLabels
    {
        public const string EmptyTitle = "Nothing saved yet.";
        public const string EmptyHint = "Draw a creature and tap Keep it.";

        public static string DescribeDate(DateTime createdUtc, DateTime localNow)
        {
            DateTime local = createdUtc.ToLocalTime();

            if (local.Date == localNow.Date)
            {
                return "Made today";
            }

            if (local.Date == localNow.Date.AddDays(-1d))
            {
                return "Made yesterday";
            }

            return "Made on " + local.ToString("d MMMM", CultureInfo.InvariantCulture);
        }

        public static string Count(int count)
        {
            if (count <= 0)
            {
                return EmptyTitle;
            }

            return count == 1 ? "1 creation" : count + " creations";
        }
    }
}
