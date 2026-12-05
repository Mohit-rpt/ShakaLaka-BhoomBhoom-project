using System;
using System.Collections.Generic;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

namespace ShakaLaka.AR
{
    /// <summary>
    /// Phase 5 placement. While it is running, it raycasts against detected planes, shows a disc
    /// where the creature would stand, and on a tap moves the character onto that surface and
    /// adds an <see cref="ARAnchor"/> so ARCore keeps it in place as the phone moves.
    ///
    /// It owns no UI and knows nothing about the catalog: the app hands it a transform to place
    /// and listens to <see cref="StatusChanged"/> and <see cref="Placed"/>. All AR Foundation
    /// types stay inside this assembly.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ArPlacementController : MonoBehaviour
    {
        private static readonly TrackableType PlacementSurfaces =
            TrackableType.PlaneWithinPolygon | TrackableType.PlaneWithinBounds;

        private readonly PlacementRules _rules = new PlacementRules(singlePlacement: true);
        private readonly List<ARRaycastHit> _hits = new List<ARRaycastHit>();

        private ARRaycastManager _raycast;
        private XROrigin _origin;
        private Camera _camera;
        private ArReticle _reticle;
        private Transform _content;

        private bool _running;
        private Pose _targetPose;
        private ArStatus _status = ArStatus.NotStarted;

        /// <summary>Raised when the status changes, never once per frame.</summary>
        public event Action<ArStatus> StatusChanged;

        /// <summary>Raised once with the placed content after it has been anchored.</summary>
        public event Action<Transform> Placed;

        public ArStatus Status
        {
            get { return _status; }
        }

        public bool HasPlaced
        {
            get { return _rules.HasPlaced; }
        }

        public bool IsRunning
        {
            get { return _running; }
        }

        /// <summary>
        /// Starts looking for a surface and places <paramref name="content"/> on the first tap.
        /// The transform is moved as a whole, so a character parented under it comes along.
        /// </summary>
        public void Begin(Transform content)
        {
            _content = content;
            _rules.Reset();
            _running = true;
            SetStatus(ArStatus.NotStarted);
            EnsureReticle();
            Resolve();
        }

        /// <summary>Stops raycasting and hides the reticle. Safe to call when not running.</summary>
        public void Stop()
        {
            _running = false;
            _content = null;
            if (_reticle != null)
            {
                _reticle.Hide();
            }
        }

        private void Update()
        {
            if (!_running)
            {
                return;
            }

            if (_rules.HasPlaced)
            {
                SetStatus(ArStatus.Placed);
                return;
            }

            Resolve();

            ArStatus sessionStatus = ReadSessionStatus();
            if (sessionStatus != ArStatus.Searching)
            {
                SetStatus(sessionStatus);
                ClearTarget();
                return;
            }

            if (_raycast == null || _camera == null)
            {
                SetStatus(ArStatus.Unavailable);
                ClearTarget();
                return;
            }

            Vector2 aimPoint = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
            Vector2 tapPoint = aimPoint;
            bool tapped = false;

            if (Input.touchCount > 0)
            {
                Touch touch = Input.GetTouch(0);
                aimPoint = touch.position;
                if (touch.phase == TouchPhase.Ended)
                {
                    tapped = true;
                    tapPoint = touch.position;
                }
            }
            else
            {
                // Editor and mouse-driven devices: press to aim, release to place.
                aimPoint = Input.mousePosition;
                if (Input.GetMouseButtonUp(0))
                {
                    tapped = true;
                    tapPoint = Input.mousePosition;
                }
            }

            Pose aimPose;
            if (TryHit(aimPoint, out aimPose))
            {
                _targetPose = aimPose;
                if (_reticle != null)
                {
                    _reticle.Show(_targetPose.position, _targetPose.rotation);
                }

                SetStatus(ArStatus.ReadyToPlace);
            }
            else
            {
                ClearTarget();
                SetStatus(ArStatus.Searching);
            }

            if (!tapped || IsPointerOverUi())
            {
                return;
            }

            Pose tapPose;
            if (TryHit(tapPoint, out tapPose))
            {
                Place(tapPose);
            }
        }

        /// <summary>
        /// Reads AR Foundation's session state and reduces it to the statuses the screen knows.
        /// Only SessionTracking can find surfaces, so everything else clears the reticle.
        /// </summary>
        private static ArStatus ReadSessionStatus()
        {
            switch (ARSession.state)
            {
                case ARSessionState.Unsupported:
                case ARSessionState.NeedsInstall:
                    return ArStatus.Unsupported;

                case ARSessionState.CheckingAvailability:
                case ARSessionState.Installing:
                case ARSessionState.SessionInitializing:
                case ARSessionState.Ready:
                    return ArStatus.Starting;

                case ARSessionState.SessionTracking:
                    return ArStatus.Searching;

                default:
                    return ArStatus.TrackingLost;
            }
        }

        private void Place(Pose pose)
        {
            if (_content == null || !_rules.TryRecordPlacement(true))
            {
                return;
            }

            _content.SetPositionAndRotation(pose.position, pose.rotation);

            // Holding a character over a moving room is the phone's job. An anchor is the piece
            // that survives the phone moving; adding the component is the documented AR Foundation
            // way to create one at runtime.
            if (_content.GetComponent<ARAnchor>() == null)
            {
                _content.gameObject.AddComponent<ARAnchor>();
            }

            ClearTarget();
            SetStatus(ArStatus.Placed);

            Action<Transform> handler = Placed;
            if (handler != null)
            {
                handler(_content);
            }
        }

        private bool TryHit(Vector2 screenPoint, out Pose pose)
        {
            pose = new Pose();

            if (_raycast == null)
            {
                return false;
            }

            if (!_raycast.Raycast(screenPoint, _hits, PlacementSurfaces) || _hits.Count == 0)
            {
                return false;
            }

            Pose hitPose = _hits[0].pose;
            pose = new Pose(
                hitPose.position,
                PlacementOrientation.FaceCamera(hitPose.rotation, hitPose.position, _camera.transform.position));
            _hits.Clear();
            return true;
        }

        /// <summary>A tap on a button must not also drop the character into the floor.</summary>
        private static bool IsPointerOverUi()
        {
            if (EventSystem.current == null)
            {
                return false;
            }

            if (Input.touchCount > 0)
            {
                return EventSystem.current.IsPointerOverGameObject(Input.GetTouch(0).fingerId);
            }

            return EventSystem.current.IsPointerOverGameObject();
        }

        private void ClearTarget()
        {
            if (_reticle != null)
            {
                _reticle.Hide();
            }
        }

        private void EnsureReticle()
        {
            if (_reticle == null)
            {
                _reticle = gameObject.GetComponent<ArReticle>();
                if (_reticle == null)
                {
                    _reticle = gameObject.AddComponent<ArReticle>();
                }
            }

            _reticle.Hide();
        }

        /// <summary>Resolves the scene references from this rig, so the scene builder only has to
        /// put the components in one place.</summary>
        private void Resolve()
        {
            if (_origin == null)
            {
                _origin = GetComponentInChildren<XROrigin>(true);
            }

            if (_camera == null && _origin != null)
            {
                _camera = _origin.Camera;
            }

            if (_camera == null)
            {
                _camera = Camera.main;
            }

            if (_raycast == null)
            {
                _raycast = GetComponentInChildren<ARRaycastManager>(true);
            }
        }

        private void SetStatus(ArStatus status)
        {
            if (_status == status)
            {
                return;
            }

            _status = status;

            Action<ArStatus> handler = StatusChanged;
            if (handler != null)
            {
                handler(status);
            }
        }

        private void OnDestroy()
        {
            if (_reticle != null)
            {
                _reticle.Dispose();
            }
        }
    }
}
