using System;
using UnityEngine;

namespace ShakaLaka.Device
{
    /// <summary>
    /// The real camera permission on Android. Unity's Android.Permission API is used directly, so
    /// the project needs no extra plugin; every other platform (including the Editor) reports the
    /// camera as allowed because there is no runtime permission to grant there.
    ///
    /// The ARCore plugin adds the CAMERA permission to the built manifest. That, the dialog and
    /// "don't ask again" behaviour can only be checked on a phone.
    /// </summary>
    public sealed class CameraPermissionBackend : ICameraPermissionBackend
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        private UnityEngine.Android.PermissionCallbacks _callbacks;
#endif

        public bool IsGranted
        {
            get
            {
#if UNITY_ANDROID && !UNITY_EDITOR
                return UnityEngine.Android.Permission.HasUserAuthorizedPermission(
                    UnityEngine.Android.Permission.Camera);
#else
                return true;
#endif
            }
        }

        public void Request(Action<bool> completed)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (IsGranted)
            {
                if (completed != null)
                {
                    completed(true);
                }

                return;
            }

            // Held in a field so it is not collected while the system dialog is open.
            _callbacks = new UnityEngine.Android.PermissionCallbacks();
            _callbacks.PermissionGranted += delegate(string name)
            {
                Complete(name, true, completed);
            };
            _callbacks.PermissionDenied += delegate(string name)
            {
                Complete(name, false, completed);
            };

            UnityEngine.Android.Permission.RequestUserPermission(
                UnityEngine.Android.Permission.Camera,
                _callbacks);
#else
            if (completed != null)
            {
                completed(true);
            }
#endif
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        private void Complete(string permissionName, bool granted, Action<bool> completed)
        {
            if (permissionName != UnityEngine.Android.Permission.Camera)
            {
                return;
            }

            _callbacks = null;

            if (completed != null)
            {
                completed(granted);
            }
        }
#endif
    }
}
