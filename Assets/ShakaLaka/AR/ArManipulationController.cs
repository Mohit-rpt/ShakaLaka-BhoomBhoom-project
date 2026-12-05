using System.Collections.Generic;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

namespace ShakaLaka.AR
{
    /// <summary>
    /// Phase 6 interaction. Once a creature is standing on the floor it can be dragged along the
    /// surface with one finger, resized with a two-finger pinch and turned with a two-finger
    /// twist. A reset puts it back exactly where it was placed.
    ///
    /// It manipulates the character inside the placed (anchored) stage, never the stage itself:
    /// ARCore's anchor keeps owning the stage transform, so the two never fight over it. All AR
    /// Foundation types stay inside this assembly; the app only starts, resets and stops it.
    /// Two-finger gestures need a real touch screen; a mouse can drag in the Editor.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ArManipulationController : MonoBehaviour
    {
        private static readonly TrackableType Surfaces =
            TrackableType.PlaneWithinPolygon | TrackableType.PlaneWithinBounds;

        private readonly PlacedManipulation _state = new PlacedManipulation();
        private readonly List<ARRaycastHit> _hits = new List<ARRaycastHit>();

        private ARRaycastManager _raycast;
        private XROrigin _origin;
        private Camera _camera;
        private Transform _content;
        private bool _active;

        private bool _dragArmed;
        private bool _dragging;
        private Vector2 _dragOrigin;
        private Vector3 _dragOffset;

        private bool _pinching;
        private float _pinchDistance;
        private Vector2 _pinchAxis;
        private float _pinchScale;
        private float _pinchYaw;

        public bool IsActive
        {
            get { return _active; }
        }

        public PlacedManipulation State
        {
            get { return _state; }
        }

        /// <summary>
        /// Starts listening for gestures on an already-placed character. The transform passed in
        /// is the creature inside the anchored stage; its current local pose becomes "back where
        /// it started".
        /// </summary>
        public void Begin(Transform character)
        {
            if (character == null)
            {
                return;
            }

            _content = character;
            _state.SetBase(character.localPosition, character.localRotation, character.localScale);
            _active = true;
            ResetGestures();
        }

        /// <summary>Stops listening and forgets the character. Safe to call when inactive.</summary>
        public void Stop()
        {
            _active = false;
            _content = null;
            ResetGestures();
        }

        /// <summary>
        /// Undoes every drag, pinch and twist, returning the creature to the pose it was placed in.
        /// The anchor is left alone, so it stays world-locked afterwards.
        /// </summary>
        public void ResetPlacement()
        {
            if (!_active || _content == null || !_state.HasBase)
            {
                return;
            }

            ResetGestures();
            _state.Reset();
            Apply();
        }

        private void Update()
        {
            if (!_active || _content == null)
            {
                return;
            }

            Resolve();

            int touches = Input.touchCount;
            if (touches >= 2)
            {
                HandlePinch(Input.GetTouch(0), Input.GetTouch(1));
                return;
            }

            if (_pinching)
            {
                _pinching = false;
            }

            if (touches == 1)
            {
                Touch touch = Input.GetTouch(0);
                bool ended = touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled;
                HandleDrag(touch.position, touch.phase == TouchPhase.Began, ended, touch.fingerId);
                return;
            }

            // Editor and mouse devices: press and drag. Pinches need two real fingers.
            HandleDrag(
                Input.mousePosition,
                Input.GetMouseButtonDown(0),
                Input.GetMouseButtonUp(0),
                -1);
        }

        /// <summary>
        /// One finger moves the creature across the floor. It follows the surface hit of the
        /// finger, offset by wherever the finger first grabbed it, so it never jumps at the start.
        /// A small wobble is ignored so a tap cannot nudge it.
        /// </summary>
        private void HandleDrag(Vector2 point, bool began, bool ended, int pointerId)
        {
            if (began)
            {
                _dragging = false;
                _dragArmed = !IsPointerOverUi(pointerId);
                _dragOrigin = point;
                _dragOffset = Vector3.zero;

                Pose startPose;
                if (_dragArmed && TryHit(point, out startPose))
                {
                    _dragOffset = _content.position - startPose.position;
                }
            }

            if (_dragArmed && !_dragging &&
                GestureMath.ShouldStartDrag(_dragOrigin, point, GestureMath.DragStartPixels))
            {
                _dragging = true;
            }

            if (_dragging)
            {
                Pose hitPose;
                if (TryHit(point, out hitPose))
                {
                    _state.MoveTo(ToLocal(hitPose.position + _dragOffset));
                    Apply();
                }
            }

            if (ended)
            {
                _dragging = false;
                _dragArmed = false;
            }
        }

        /// <summary>
        /// Two fingers resize and turn. The baseline is captured when the gesture starts, so a
        /// pinch that begins with the fingers together cannot make the creature explode in size.
        /// </summary>
        private void HandlePinch(Touch first, Touch second)
        {
            Vector2 axis = second.position - first.position;
            float distance = axis.magnitude;

            if (!_pinching)
            {
                // A pinch that starts on a button must not reach the creature.
                if (IsPointerOverUi(first.fingerId) || IsPointerOverUi(second.fingerId))
                {
                    return;
                }

                _pinching = true;
                _dragArmed = false;
                _dragging = false;
                CapturePinchBaseline(axis, distance);
                return;
            }

            if (distance < GestureMath.MinimumPinchDistance ||
                _pinchDistance < GestureMath.MinimumPinchDistance)
            {
                // Fingers too close to measure: slide the baseline along instead of dividing by ~0.
                CapturePinchBaseline(axis, distance);
                return;
            }

            _state.ScaleTo(_pinchScale * GestureMath.PinchScale(_pinchDistance, distance));

            // Screen up is up on the phone, world up is +Y, so a screen turn is the opposite sign
            // of a yaw. The twist therefore subtracts.
            float turn = GestureMath.TwistDegrees(_pinchAxis, axis);
            _state.RotateTo(_pinchYaw - turn);

            Apply();
        }

        private void CapturePinchBaseline(Vector2 axis, float distance)
        {
            _pinchAxis = axis;
            _pinchDistance = distance;
            _pinchScale = _state.ScaleMultiplier;
            _pinchYaw = _state.YawDegrees;
        }

        private void Apply()
        {
            if (_content == null)
            {
                return;
            }

            _content.localPosition = _state.Position;
            _content.localRotation = _state.Rotation;
            _content.localScale = _state.LocalScale;
        }

        /// <summary>World point to a position inside the anchored stage.</summary>
        private Vector3 ToLocal(Vector3 worldPosition)
        {
            Transform parent = _content.parent;
            return parent != null ? parent.InverseTransformPoint(worldPosition) : worldPosition;
        }

        private bool TryHit(Vector2 screenPoint, out Pose pose)
        {
            pose = new Pose();

            if (_raycast == null)
            {
                return false;
            }

            if (!_raycast.Raycast(screenPoint, _hits, Surfaces) || _hits.Count == 0)
            {
                return false;
            }

            pose = _hits[0].pose;
            _hits.Clear();
            return true;
        }

        private static bool IsPointerOverUi(int pointerId)
        {
            if (EventSystem.current == null)
            {
                return false;
            }

            return pointerId >= 0
                ? EventSystem.current.IsPointerOverGameObject(pointerId)
                : EventSystem.current.IsPointerOverGameObject();
        }

        private void ResetGestures()
        {
            _dragArmed = false;
            _dragging = false;
            _pinching = false;
        }

        /// <summary>Resolves the scene references from this rig, which the scene builder builds.</summary>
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
    }
}
