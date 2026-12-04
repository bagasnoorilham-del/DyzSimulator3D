using UnityEngine;
using WarnetTycoon.CameraSystem;

namespace WarnetTycoon.Player
{
    /// <summary>First-person movement with keyboard/editor controls and a touch virtual joystick.</summary>
    [RequireComponent(typeof(CharacterController))]
    public sealed class PlayerController : MonoBehaviour
    {
        [SerializeField] private float moveSpeed = 4.2f;
        [SerializeField] private float joystickRadius = 105f;
        private CharacterController characterController;
        private FirstPersonCamera viewCamera;
        private Vector2 joystickOrigin;
        private Vector2 joystickValue;
        private bool joystickVisible;
        private int joystickFinger = -1;

        private void Awake()
        {
            characterController = GetComponent<CharacterController>();
            viewCamera = GetComponentInChildren<FirstPersonCamera>();
        }

        private void Update()
        {
            joystickValue = Vector2.zero;
            joystickVisible = false;
            if (Application.isMobilePlatform) ReadTouchControls();

            Vector2 input = Application.isMobilePlatform
                ? joystickValue
                : new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
            input = Vector2.ClampMagnitude(input, 1f);
            Vector3 movement = transform.right * input.x + transform.forward * input.y;
            characterController.SimpleMove(movement * moveSpeed);
        }

        private void ReadTouchControls()
        {
            for (int i = 0; i < Input.touchCount; i++)
            {
                Touch touch = Input.GetTouch(i);
                bool inLeftControlArea = touch.position.x < Screen.width * 0.48f && touch.position.y < Screen.height * 0.82f;
                if (touch.phase == TouchPhase.Began && inLeftControlArea && joystickFinger < 0)
                {
                    joystickFinger = touch.fingerId;
                    joystickOrigin = touch.position;
                }

                if (touch.fingerId == joystickFinger)
                {
                    joystickVisible = true;
                    Vector2 offset = Vector2.ClampMagnitude(touch.position - joystickOrigin, joystickRadius);
                    joystickValue = offset / joystickRadius;
                    if (touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled)
                    {
                        joystickFinger = -1;
                        joystickValue = Vector2.zero;
                        joystickVisible = false;
                    }
                }
                else if (touch.position.x >= Screen.width * 0.48f && viewCamera != null)
                {
                    viewCamera.AddLookInput(touch.deltaPosition);
                }
            }
        }

        private void OnGUI()
        {
            if (!Application.isMobilePlatform) return;
            float y = Screen.height - joystickRadius * 2f - 30f;
            Rect baseRect = joystickVisible
                ? new Rect(joystickOrigin.x - joystickRadius, Screen.height - joystickOrigin.y - joystickRadius, joystickRadius * 2f, joystickRadius * 2f)
                : new Rect(28f, y, joystickRadius * 2f, joystickRadius * 2f);
            Color previous = GUI.color;
            GUI.color = new Color(0.12f, 0.14f, 0.18f, 0.55f);
            GUI.Box(baseRect, GUIContent.none);
            Vector2 knob = joystickVisible ? joystickValue * joystickRadius : Vector2.zero;
            GUI.color = new Color(0.30f, 0.55f, 0.95f, 0.8f);
            GUI.Box(new Rect(baseRect.center.x - 26f + knob.x, baseRect.center.y - 26f - knob.y, 52f, 52f), GUIContent.none);
            GUI.color = previous;
        }
    }
}
