// ============================================================
//  CameraController.cs
//  Smoothly pans the camera toward a target transform.
//  Mirrors "✨ FX → Camera Controller" from CF.
//
//  In CF: a "Camera" object was created at MiddleOfFrame and a
//  "Camera FInal" object was created at the target.  The Camera
//  chased Camera FInal with increasing speed each frame.
// ============================================================

using UnityEngine;

namespace HexTactics.FX
{
    [RequireComponent(typeof(Camera))]
    public class CameraController : MonoBehaviour
    {
        [SerializeField] private float smoothSpeed  = 5f;
        [SerializeField] private float zoomSpeed    = 2f;
        [SerializeField] private float minOrthoSize = 4f;
        [SerializeField] private float maxOrthoSize = 10f;

        private Transform _target;
        private Camera    _cam;
        private bool      _following;

        private void Awake() => _cam = GetComponent<Camera>();

        // ── Public API ───────────────────────────────────────
        /// <summary>Pan the camera to a world-space position.</summary>
        public void PanTo(Vector3 worldPos)
        {
            _targetPosition = new Vector3(worldPos.x, worldPos.y, transform.position.z);
            _following      = true;
        }

        /// <summary>Pan the camera to follow a Transform.</summary>
        public void Follow(Transform target)
        {
            _target    = target;
            _following = true;
        }

        public void StopFollowing()
        {
            _target    = null;
            _following = false;
        }

        // ── Update ───────────────────────────────────────────
        private Vector3 _targetPosition;

        private void Update()
        {
            if (!_following) return;

            if (_target != null)
                _targetPosition = new Vector3(_target.position.x,
                                              _target.position.y,
                                              transform.position.z);

            transform.position = Vector3.Lerp(
                transform.position, _targetPosition, Time.deltaTime * smoothSpeed);

            // Stop following once close enough.
            if (Vector3.Distance(transform.position, _targetPosition) < 0.05f)
            {
                transform.position = _targetPosition;
                if (_target == null) _following = false;
            }

            // Mouse-wheel zoom.
            float scroll = UnityEngine.Input.GetAxis("Mouse ScrollWheel");
            if (Mathf.Abs(scroll) > 0.01f)
            {
                _cam.orthographicSize = Mathf.Clamp(
                    _cam.orthographicSize - scroll * zoomSpeed,
                    minOrthoSize, maxOrthoSize);
            }
        }
    }
}
