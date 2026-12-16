using UnityEngine;

namespace DuskDrift
{
    /// <summary>Smooth follow with look-ahead, zooms out with speed, shakes on impacts.</summary>
    [RequireComponent(typeof(Camera))]
    public class CameraFollow : MonoBehaviour
    {
        public Transform target;
        public Rigidbody2D targetBody;
        public float smoothTime = 0.15f;
        public float lookAhead = 0.35f;
        public float baseSize = 8f;
        public float sizePerSpeed = 0.18f;
        public float zoomLerp = 2f;

        Camera cam;
        Vector3 basePos, vel;
        float shake;

        void Awake() => cam = GetComponent<Camera>();

        public void Snap()
        {
            if (target == null) return;
            basePos = new Vector3(target.position.x, target.position.y, -10f);
            transform.position = basePos;
            vel = Vector3.zero;
            if (cam == null) cam = GetComponent<Camera>();
            cam.orthographicSize = baseSize;
        }

        public void Shake(float amount) => shake = Mathf.Max(shake, amount);

        void LateUpdate()
        {
            if (target == null) return;
            Vector2 v = targetBody != null ? targetBody.GetVelocity() : Vector2.zero;
            Vector3 desired = (Vector2)target.position + v * lookAhead;
            desired.z = -10f;
            basePos = Vector3.SmoothDamp(basePos, desired, ref vel, smoothTime);

            shake = Mathf.MoveTowards(shake, 0f, Time.deltaTime * 3f);
            transform.position = basePos + (Vector3)(Random.insideUnitCircle * shake * 0.4f);
            cam.orthographicSize = Mathf.Lerp(cam.orthographicSize, baseSize + v.magnitude * sizePerSpeed, zoomLerp * Time.deltaTime);
        }
    }
}
