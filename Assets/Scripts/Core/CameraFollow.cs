using UnityEngine;

namespace CyberSurvivor
{
    /// <summary>
    /// Smooth top-down tactical camera follow with subtle aim lead and screen-shake support.
    /// </summary>
    public sealed class CameraFollow : MonoBehaviour
    {
        public static CameraFollow Instance { get; private set; }

        public Transform Target;
        public Vector3 Offset = new Vector3(0f, 19f, -13.5f);
        public float SmoothSpeed = 7.5f;

        private float _shakeIntensity;
        private float _shakeTimer;
        private Camera _cam;
        private Vector3 _smoothedPos;

        public Camera UnityCamera => _cam;

        private void Awake()
        {
            Instance = this;
            _cam = GetComponent<Camera>();
            if (_cam != null)
            {
                _cam.fieldOfView = 48f;
                _cam.nearClipPlane = 0.3f;
                _cam.farClipPlane = 200f;
                _cam.clearFlags = CameraClearFlags.SolidColor;
                _cam.backgroundColor = new Color(0.035f, 0.047f, 0.086f);
            }

            _smoothedPos = transform.position;
        }

        public static CameraFollow EnsureCamera()
        {
            Camera cam = Camera.main;
            if (cam == null)
            {
                GameObject camObj = new GameObject("Main Camera");
                camObj.tag = "MainCamera";
                cam = camObj.AddComponent<Camera>();
                camObj.AddComponent<AudioListener>();
            }

            CameraFollow follow = cam.GetComponent<CameraFollow>();
            if (follow == null)
            {
                follow = cam.gameObject.AddComponent<CameraFollow>();
            }

            return follow;
        }

        public void ResetToTarget(Vector3 targetPos)
        {
            _smoothedPos = targetPos + Offset;
            transform.position = _smoothedPos;
            transform.LookAt(targetPos + new Vector3(0f, 0.8f, 0.8f));
            _shakeTimer = 0f;
            _shakeIntensity = 0f;
        }

        public void Shake(float intensity, float duration)
        {
            if (intensity > _shakeIntensity || _shakeTimer <= 0f)
            {
                _shakeIntensity = intensity;
                _shakeTimer = duration;
            }
        }

        private void LateUpdate()
        {
            Vector3 desired = Target != null ? Target.position + Offset : Offset;
            _smoothedPos = Vector3.Lerp(_smoothedPos, desired, Mathf.Clamp01(SmoothSpeed * Time.unscaledDeltaTime));

            Vector3 finalPos = _smoothedPos;
            if (_shakeTimer > 0f)
            {
                _shakeTimer -= Time.unscaledDeltaTime;
                float fade = Mathf.Clamp01(_shakeTimer * 4f);
                finalPos += new Vector3(
                    Random.Range(-1f, 1f) * _shakeIntensity * fade,
                    Random.Range(-0.5f, 0.5f) * _shakeIntensity * fade,
                    Random.Range(-1f, 1f) * _shakeIntensity * fade);
            }

            transform.position = finalPos;
            Vector3 lookPoint = Target != null ? Target.position + new Vector3(0f, 0.8f, 0.8f) : new Vector3(0f, 0.8f, 0f);
            transform.rotation = Quaternion.LookRotation(lookPoint - _smoothedPos, Vector3.up);
        }
    }
}
