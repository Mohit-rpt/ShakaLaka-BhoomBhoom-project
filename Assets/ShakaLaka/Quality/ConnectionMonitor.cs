using System;

namespace ShakaLaka.Quality
{
    public enum ConnectionState
    {
        /// <summary>Nothing has been tried yet: the app must not claim the helper is down.</summary>
        Unknown = 0,
        Online = 1,
        Offline = 2
    }

    /// <summary>
    /// Remembers whether the drawing helper could actually be reached, so Home can say so before
    /// the child draws something and waits. Only transport failures count: a 422 ("I do not know
    /// that drawing") proves the helper answered and must never be shown as offline.
    ///
    /// Two failures in a row are needed before it says offline, because one dropped packet on a
    /// home Wi-Fi network is not the same as an unplugged computer.
    /// </summary>
    public sealed class ConnectionMonitor
    {
        public const int FailuresBeforeOffline = 2;

        public const string OfflineHomeMessage =
            "The drawing helper cannot be reached right now. You can still draw - a grown-up can check Settings.";

        public ConnectionState State { get; private set; }

        public int ConsecutiveFailures { get; private set; }

        public float LastSuccessTime { get; private set; }

        public float LastFailureTime { get; private set; }

        /// <summary>True only when a previous answer was a real HTTP response.</summary>
        public void RecordResponse(float now)
        {
            State = ConnectionState.Online;
            ConsecutiveFailures = 0;
            LastSuccessTime = now;
        }

        /// <summary>A request that never got an HTTP response: no server, DNS, Wi-Fi or timeout.</summary>
        public void RecordTransportFailure(float now)
        {
            ConsecutiveFailures++;
            LastFailureTime = now;

            if (ConsecutiveFailures >= FailuresBeforeOffline)
            {
                State = ConnectionState.Offline;
            }
        }

        /// <summary>The one line Home shows, or null when there is nothing worth saying.</summary>
        public string HomeNotice
        {
            get { return State == ConnectionState.Offline ? OfflineHomeMessage : null; }
        }

        public bool IsOffline
        {
            get { return State == ConnectionState.Offline; }
        }

        public void Reset()
        {
            State = ConnectionState.Unknown;
            ConsecutiveFailures = 0;
            LastSuccessTime = 0f;
            LastFailureTime = 0f;
        }

        public override string ToString()
        {
            return "ConnectionMonitor(" + State + ", failures=" + ConsecutiveFailures + ")";
        }
    }
}
