using UnityEngine;

namespace WarnetTycoon.CameraSystem
{
    /// <summary>Mouse look in the editor and right-side drag look on touch devices.</summary>
    public sealed class FirstPersonCamera : MonoBehaviour
    {
        [SerializeField] private float mouseSensitivity = 2.2f;
        [SerializeField] private float touchSensitivity = 0.12f;
        [SerializeField] private float minimumPitch = -78f;
        [SerializeField] private float maximumPitch = 78f;
        private Transform yawRoot;
        private float pitch;

        private void Awake()
        {
            yawRoot = transform.parent;
        }

        private void Update()
        {
            if (!Application.isMobilePlatform)
            {
                float yaw = Input.GetAxis("Mouse X") * mouseSensitivity;
                float lookY = Input.GetAxis("Mouse Y") * mouseSensitivity;
                ApplyLook(yaw, lookY);
                if (Input.GetMouseButtonDown(0)) Cursor.lockState = CursorLockMode.Locked;
                if (Input.GetKeyDown(KeyCode.Escape)) Cursor.lockState = CursorLockMode.None;
            }
        }

        public void AddLookInput(Vector2 screenDelta)
        {
            ApplyLook(screenDelta.x * touchSensitivity, screenDelta.y * touchSensitivity);
        }

        private void ApplyLook(float yaw, float lookY)
        {
            if (yawRoot != null) yawRoot.Rotate(0f, yaw, 0f, Space.Self);
            pitch = Mathf.Clamp(pitch - lookY, minimumPitch, maximumPitch);
            transform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        }
    }
}
