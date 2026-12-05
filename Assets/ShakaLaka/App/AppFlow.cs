using System;

namespace ShakaLaka.App
{
    public enum AppScreenId
    {
        Splash = 0,
        Home = 1,
        Drawing = 2,
        Processing = 3,
        Preview = 4,
        Placement = 5,
        Creations = 6,
        Settings = 7
    }

    /// <summary>
    /// The allowed screen transitions, kept separate from the UI so the flow can be tested
    /// without building a canvas. Illegal transitions are refused rather than forced, which is
    /// what stops a double tap from jumping from Splash straight into Preview.
    /// </summary>
    public sealed class AppFlow
    {
        public AppFlow(AppScreenId start = AppScreenId.Splash)
        {
            Current = start;
        }

        public AppScreenId Current { get; private set; }

        /// <summary>Raised once per accepted transition, never for a refused one.</summary>
        public event Action<AppScreenId> Changed;

        public static bool CanTransition(AppScreenId from, AppScreenId to)
        {
            if (from == to)
            {
                return false;
            }

            switch (from)
            {
                case AppScreenId.Splash:
                    return to == AppScreenId.Home;

                case AppScreenId.Home:
                    return to == AppScreenId.Drawing
                        || to == AppScreenId.Creations
                        || to == AppScreenId.Settings;

                case AppScreenId.Drawing:
                    return to == AppScreenId.Processing || to == AppScreenId.Home;

                case AppScreenId.Processing:
                    return to == AppScreenId.Preview
                        || to == AppScreenId.Drawing
                        || to == AppScreenId.Home;

                case AppScreenId.Preview:
                    // Processing is reachable again so "Try again" can resend the same drawing
                    // without making the child draw it a second time.
                    return to == AppScreenId.Drawing
                        || to == AppScreenId.Home
                        || to == AppScreenId.Placement
                        || to == AppScreenId.Processing;

                case AppScreenId.Placement:
                    return to == AppScreenId.Preview || to == AppScreenId.Home;

                case AppScreenId.Creations:
                    return to == AppScreenId.Home
                        || to == AppScreenId.Preview
                        || to == AppScreenId.Drawing;

                case AppScreenId.Settings:
                    return to == AppScreenId.Home;

                default:
                    return false;
            }
        }

        public bool Go(AppScreenId next)
        {
            if (!CanTransition(Current, next))
            {
                return false;
            }

            Current = next;

            Action<AppScreenId> handler = Changed;
            if (handler != null)
            {
                handler(next);
            }

            return true;
        }
    }
}
