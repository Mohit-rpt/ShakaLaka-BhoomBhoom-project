using System;
using System.Collections.Generic;
using NUnit.Framework;
using ShakaLaka.App;
using ShakaLaka.Device;
using ShakaLaka.Layout;
using ShakaLaka.Settings;
using UnityEngine;

namespace ShakaLaka.Tests
{
    /// <summary>
    /// EditMode cover for Phase 8: the backend address, the stored setting, the camera permission
    /// decisions and the safe-area layout maths. No device, no PlayerPrefs, no Android: the camera
    /// and storage pieces are faked.
    /// </summary>
    public class Phase8Tests
    {
        private sealed class MemoryStorage : ISettingsStorage
        {
            public readonly Dictionary<string, string> Values = new Dictionary<string, string>();
            public bool Saved;

            public string GetString(string key, string fallback)
            {
                string value;
                return Values.TryGetValue(key, out value) ? value : fallback;
            }

            public void SetString(string key, string value)
            {
                Values[key] = value;
            }

            public void DeleteKey(string key)
            {
                Values.Remove(key);
            }

            public void Save()
            {
                Saved = true;
            }
        }

        private sealed class FakeCamera : ICameraPermissionBackend
        {
            public bool Granted;
            public int Requests;
            public Action<bool> Pending;

            public bool IsGranted
            {
                get { return Granted; }
            }

            public void Request(Action<bool> completed)
            {
                Requests++;
                Pending = completed;
            }

            public void Answer(bool granted)
            {
                Granted = granted;
                if (Pending != null)
                {
                    Pending(granted);
                    Pending = null;
                }
            }
        }

        // ---------------------------------------------------------------- backend address

        [Test]
        public void TheDefaultAddressIsTheDocumentedOne()
        {
            Assert.AreEqual("http://10.0.2.2:8080", BackendAddress.Default);
            Assert.IsTrue(BackendAddress.TryNormalize("http://192.168.1.20:8080", out _, out _));
        }

        [Test]
        public void AGoodAddressIsTrimmedAndLosesTrailingSlashes()
        {
            string normalized;
            string error;

            Assert.IsTrue(BackendAddress.TryNormalize("  http://192.168.1.20:8080//  ", out normalized, out error));
            Assert.AreEqual("http://192.168.1.20:8080", normalized);
            Assert.IsNull(error);
        }

        [Test]
        public void HttpsIsAllowed()
        {
            string normalized;
            string error;

            Assert.IsTrue(BackendAddress.TryNormalize("https://helper.example.com:8443", out normalized, out error));
            Assert.AreEqual("https://helper.example.com:8443", normalized);
        }

        [Test]
        public void BadAddressesAreRefusedWithAReason()
        {
            string[] bad =
            {
                "",
                "   ",
                "192.168.1.20:8080",
                "ftp://192.168.1.20",
                "http://",
                "http://my computer:8080",
                "http://192.168.1.20:8080/?x=1",
            };

            foreach (string input in bad)
            {
                string normalized;
                string error;
                Assert.IsFalse(BackendAddress.TryNormalize(input, out normalized, out error), input);
                Assert.IsNull(normalized, input);
                Assert.IsFalse(string.IsNullOrWhiteSpace(error), input);
            }
        }

        // ---------------------------------------------------------------- stored setting

        [Test]
        public void AnUnsetSettingUsesTheDefault()
        {
            var store = new AppSettingsStore(new MemoryStorage());

            Assert.AreEqual(BackendAddress.Default, store.BackendUrl);
        }

        [Test]
        public void SavingStoresTheNormalizedAddressAndSavesPreferences()
        {
            var storage = new MemoryStorage();
            var store = new AppSettingsStore(storage);

            string error;
            Assert.IsTrue(store.TrySetBackendUrl(" http://192.168.0.5:8080/ ", out error));
            Assert.IsNull(error);
            Assert.AreEqual("http://192.168.0.5:8080", store.BackendUrl);
            Assert.IsTrue(storage.Saved);
        }

        [Test]
        public void AnInvalidAddressIsNotStored()
        {
            var storage = new MemoryStorage();
            var store = new AppSettingsStore(storage);
            string error;

            Assert.IsTrue(store.TrySetBackendUrl("http://192.168.0.5:8080", out error));
            Assert.IsFalse(store.TrySetBackendUrl("not an address", out error));

            Assert.IsFalse(string.IsNullOrWhiteSpace(error));
            Assert.AreEqual("http://192.168.0.5:8080", store.BackendUrl, "a bad edit must not lose the good address");
        }

        [Test]
        public void ResettingGoesBackToTheDefault()
        {
            var storage = new MemoryStorage();
            var store = new AppSettingsStore(storage);
            string error;
            store.TrySetBackendUrl("http://192.168.0.5:8080", out error);

            store.ResetBackendUrl();

            Assert.AreEqual(BackendAddress.Default, store.BackendUrl);
            Assert.IsTrue(storage.Saved);
        }

        // ---------------------------------------------------------------- camera permission

        [Test]
        public void AGrantedCameraStartsReady()
        {
            var backend = new FakeCamera { Granted = true };
            var gate = new CameraPermissionGate(backend, delegate { return 0f; });

            Assert.AreEqual(CameraPermissionState.Granted, gate.State);
            Assert.IsTrue(gate.HasPermission);
        }

        [Test]
        public void AnUnknownCameraIsNotUsableYet()
        {
            var backend = new FakeCamera();
            var gate = new CameraPermissionGate(backend, delegate { return 0f; });

            Assert.AreEqual(CameraPermissionState.Unknown, gate.State);
            Assert.IsFalse(gate.HasPermission);
        }

        [Test]
        public void AskingMovesToRequestingAndOnlyAsksOnce()
        {
            var backend = new FakeCamera();
            var gate = new CameraPermissionGate(backend, delegate { return 0f; });

            gate.Request();
            gate.Request();

            Assert.AreEqual(CameraPermissionState.Requesting, gate.State);
            Assert.AreEqual(1, backend.Requests);
        }

        [Test]
        public void AllowingTheCameraUnlocksPlacement()
        {
            var backend = new FakeCamera();
            var gate = new CameraPermissionGate(backend, delegate { return 0f; });
            var states = new List<CameraPermissionState>();
            gate.StateChanged += delegate(CameraPermissionState state) { states.Add(state); };

            gate.Request();
            backend.Answer(true);

            Assert.AreEqual(CameraPermissionState.Granted, gate.State);
            Assert.IsTrue(gate.HasPermission);
            CollectionAssert.AreEqual(
                new[] { CameraPermissionState.Requesting, CameraPermissionState.Granted },
                states);
        }

        [Test]
        public void RefusingTheCameraIsRememberedAsDenied()
        {
            var backend = new FakeCamera();
            var gate = new CameraPermissionGate(backend, delegate { return 0f; });

            gate.Request();
            backend.Answer(false);

            Assert.AreEqual(CameraPermissionState.Denied, gate.State);
            Assert.IsFalse(gate.HasPermission);
            StringAssert.Contains("grown-up", CameraPermissionText.For(CameraPermissionState.Denied));
        }

        [Test]
        public void ADroppedAnswerTimesOutInsteadOfWaitingForever()
        {
            var backend = new FakeCamera();
            float now = 0f;
            var gate = new CameraPermissionGate(backend, delegate { return now; });

            gate.Request();
            now = CameraPermissionGate.RequestTimeoutSeconds + 1f;
            gate.Poll();

            Assert.AreEqual(CameraPermissionState.Denied, gate.State);
        }

        [Test]
        public void ReturningFromPhoneSettingsCanUnlockTheCamera()
        {
            var backend = new FakeCamera();
            var gate = new CameraPermissionGate(backend, delegate { return 0f; });
            gate.Request();
            backend.Answer(false);
            Assert.AreEqual(CameraPermissionState.Denied, gate.State);

            backend.Granted = true;
            gate.Refresh();

            Assert.AreEqual(CameraPermissionState.Granted, gate.State);
        }

        [Test]
        public void EveryPermissionStateHasSomethingToSay()
        {
            foreach (CameraPermissionState state in Enum.GetValues(typeof(CameraPermissionState)))
            {
                Assert.IsFalse(string.IsNullOrWhiteSpace(CameraPermissionText.For(state)), state.ToString());
                Assert.IsFalse(string.IsNullOrWhiteSpace(CameraPermissionText.ActionLabel(state)), state.ToString());
            }

            Assert.AreEqual("Try again", CameraPermissionText.ActionLabel(CameraPermissionState.Denied));
        }

        // ---------------------------------------------------------------- safe area

        [Test]
        public void AFullScreenNeedsNoInsets()
        {
            SafeAreaInsets insets = SafeAreaMath.Compute(new Rect(0f, 0f, 1080f, 1920f), 1080f, 1920f);

            Assert.IsTrue(insets.IsFullScreen);
        }

        [Test]
        public void ANotchAndAGestureBarAreKeptClear()
        {
            SafeAreaInsets insets = SafeAreaMath.Compute(new Rect(0f, 120f, 1080f, 1800f), 1080f, 1920f);

            Assert.AreEqual(0f, insets.AnchorMin.x, 0.0001f);
            Assert.AreEqual(120f / 1920f, insets.AnchorMin.y, 0.0001f);
            Assert.AreEqual(1f, insets.AnchorMax.x, 0.0001f);
            Assert.AreEqual(1f, insets.AnchorMax.y, 0.0001f);
            Assert.IsFalse(insets.IsFullScreen);
        }

        [Test]
        public void ABrokenSafeAreaFallsBackToTheWholeScreen()
        {
            Assert.IsTrue(SafeAreaMath.Compute(new Rect(0f, 0f, 0f, 0f), 1080f, 1920f).IsFullScreen);
            Assert.IsTrue(SafeAreaMath.Compute(new Rect(0f, 0f, 200f, 300f), 0f, 0f).IsFullScreen);
            Assert.IsTrue(SafeAreaMath.Compute(new Rect(10f, 10f, 0f, 500f), 1080f, 1920f).IsFullScreen);
        }

        [Test]
        public void OddScreenShapesScaleByAUsefulAxis()
        {
            Assert.AreEqual(0.5f, ScreenLayout.MatchWidthOrHeight(1080f, 1920f), 0.0001f);
            Assert.AreEqual(0f, ScreenLayout.MatchWidthOrHeight(1080f, 2400f), 0.0001f);
            Assert.AreEqual(1f, ScreenLayout.MatchWidthOrHeight(1920f, 1080f), 0.0001f);
            Assert.AreEqual(0.5f, ScreenLayout.MatchWidthOrHeight(0f, 0f), 0.0001f);
        }

        // ---------------------------------------------------------------- flow

        [Test]
        public void SettingsIsReachableFromHomeAndReturnsThere()
        {
            Assert.IsTrue(AppFlow.CanTransition(AppScreenId.Home, AppScreenId.Settings));
            Assert.IsTrue(AppFlow.CanTransition(AppScreenId.Settings, AppScreenId.Home));
            Assert.IsFalse(AppFlow.CanTransition(AppScreenId.Settings, AppScreenId.Drawing));
            Assert.IsFalse(AppFlow.CanTransition(AppScreenId.Splash, AppScreenId.Settings));
        }
    }
}
