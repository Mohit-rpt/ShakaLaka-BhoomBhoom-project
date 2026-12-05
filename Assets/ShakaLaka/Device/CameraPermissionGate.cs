using System;
using UnityEngine;

namespace ShakaLaka.Device
{
    /// <summary>What the app knows about the camera permission right now.</summary>
    public enum CameraPermissionState
    {
        /// <summary>Not asked yet on this launch.</summary>
        Unknown = 0,

        /// <summary>The system dialog is showing (or the request is in flight).</summary>
        Requesting = 1,

        /// <summary>The camera may be used.</summary>
        Granted = 2,

        /// <summary>The child (or a grown-up) said no, or the request timed out.</summary>
        Denied = 3
    }

    /// <summary>The wording shown around the camera request. Testable and in one place.</summary>
    public static class CameraPermissionText
    {
        public const string Rationale =
            "To put your creature in your room, Shaka Laka needs to use the camera. " +
            "The picture stays on this phone.";

        public const string Denied =
            "The camera is off, so your creature cannot visit the room. Ask a grown-up to allow " +
            "the camera for Shaka Laka in the phone's Settings, then come back.";

        public const string Waiting = "Waiting for the camera...";

        public static string For(CameraPermissionState state)
        {
            switch (state)
            {
                case CameraPermissionState.Denied:
                    return Denied;

                case CameraPermissionState.Requesting:
                    return Waiting;

                default:
                    return Rationale;
            }
        }

        public static string ActionLabel(CameraPermissionState state)
        {
            if (state == CameraPermissionState.Requesting)
            {
                return "Waiting...";
            }

            return state == CameraPermissionState.Denied ? "Try again" : "Allow camera";
        }
    }

    /// <summary>
    /// The platform piece: ask for the camera and report an answer. Tests use a fake, and other
    /// platforms report the camera as already allowed because no runtime permission exists there.
    /// </summary>
    public interface ICameraPermissionBackend
    {
        bool IsGranted { get; }

        void Request(Action<bool> completed);
    }

    /// <summary>
    /// Decides when to ask for the camera, without talking to Android itself. The app calls
    /// <see cref="Poll"/> once a frame; this class only reports state and never shows UI.
    /// </summary>
    public sealed class CameraPermissionGate
    {
        /// <summary>If no answer arrives in this long, treat the request as refused rather than wait forever.</summary>
        public const float RequestTimeoutSeconds = 25f;

        private readonly ICameraPermissionBackend _backend;
        private readonly Func<float> _now;
        private float _requestedAt;
        private bool _requesting;

        public CameraPermissionGate(ICameraPermissionBackend backend)
            : this(backend, null)
        {
        }

        public CameraPermissionGate(ICameraPermissionBackend backend, Func<float> now)
        {
            if (backend == null)
            {
                throw new ArgumentNullException(nameof(backend));
            }

            _backend = backend;
            _now = now ?? new Func<float>(() => Time.unscaledTime);
            State = backend.IsGranted ? CameraPermissionState.Granted : CameraPermissionState.Unknown;
        }

        public CameraPermissionState State { get; private set; }

        public event Action<CameraPermissionState> StateChanged;

        /// <summary>The platform's current answer; the authority for whether AR may start.</summary>
        public bool HasPermission
        {
            get { return _backend.IsGranted; }
        }

        /// <summary>Re-reads the platform without showing a dialog (e.g. after returning from Settings).</summary>
        public void Refresh()
        {
            if (_backend.IsGranted)
            {
                _requesting = false;
                SetState(CameraPermissionState.Granted);
            }
        }

        /// <summary>Asks the platform once. A second tap while the dialog is up does nothing.</summary>
        public void Request()
        {
            if (_backend.IsGranted)
            {
                SetState(CameraPermissionState.Granted);
                return;
            }

            if (_requesting)
            {
                return;
            }

            _requesting = true;
            _requestedAt = _now();
            SetState(CameraPermissionState.Requesting);
            _backend.Request(HandleAnswer);
        }

        /// <summary>Called once a frame so a dropped answer cannot leave the app waiting forever.</summary>
        public void Poll()
        {
            if (_backend.IsGranted)
            {
                _requesting = false;
                SetState(CameraPermissionState.Granted);
                return;
            }

            if (_requesting && _now() - _requestedAt > RequestTimeoutSeconds)
            {
                _requesting = false;
                SetState(CameraPermissionState.Denied);
            }
        }

        private void HandleAnswer(bool granted)
        {
            _requesting = false;
            SetState(granted || _backend.IsGranted
                ? CameraPermissionState.Granted
                : CameraPermissionState.Denied);
        }

        private void SetState(CameraPermissionState state)
        {
            if (State == state)
            {
                return;
            }

            State = state;

            Action<CameraPermissionState> handler = StateChanged;
            if (handler != null)
            {
                handler(state);
            }
        }
    }
}
