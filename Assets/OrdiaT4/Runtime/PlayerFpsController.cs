using UnityEngine;
using UnityEngine.InputSystem;

namespace Ordia.T4
{
    [RequireComponent(typeof(CharacterController))]
    public class PlayerFpsController : MonoBehaviour
    {
        public float moveSpeed = 5.2f;
        public float sprintSpeed = 7.6f;
        public float jumpHeight = 1.2f;
        public float gravity = -22f;
        public float lookSensitivity = 0.12f;
        public float SpeedMultiplier = 1f;
        public bool InputEnabled;

        private CharacterController controller;
        private Transform cameraTransform;
        private float yaw;
        private float pitch;
        private float verticalVelocity;

        public void Init(Transform cam)
        {
            cameraTransform = cam;
            controller = GetComponent<CharacterController>();
            yaw = transform.eulerAngles.y;
            pitch = 0f;
        }

        public void Teleport(Vector3 position, float yawDegrees)
        {
            if (controller == null) controller = GetComponent<CharacterController>();
            controller.enabled = false;
            transform.position = position;
            yaw = yawDegrees;
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            controller.enabled = true;
            verticalVelocity = 0f;
            pitch = 0f;
            if (cameraTransform != null) cameraTransform.localRotation = Quaternion.Euler(0f, 0f, 0f);
        }

        void Update()
        {
            if (!InputEnabled) return;
            if (controller == null) controller = GetComponent<CharacterController>();
            var kb = Keyboard.current;
            var mouse = Mouse.current;
            if (kb == null) return;

            float dt = Time.deltaTime;

            if (mouse != null && Cursor.lockState == CursorLockMode.Locked)
            {
                Vector2 delta = mouse.delta.ReadValue();
                yaw += delta.x * lookSensitivity;
                pitch = Mathf.Clamp(pitch - delta.y * lookSensitivity, -85f, 85f);
                transform.rotation = Quaternion.Euler(0f, yaw, 0f);
                if (cameraTransform != null) cameraTransform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
            }

            Vector2 mv = Vector2.zero;
            if (kb.wKey.isPressed) mv.y += 1f;
            if (kb.sKey.isPressed) mv.y -= 1f;
            if (kb.dKey.isPressed) mv.x += 1f;
            if (kb.aKey.isPressed) mv.x -= 1f;
            if (mv.sqrMagnitude > 1f) mv.Normalize();

            Vector3 dir = transform.right * mv.x + transform.forward * mv.y;
            float speed = (kb.leftShiftKey.isPressed ? sprintSpeed : moveSpeed) * Mathf.Max(0.05f, SpeedMultiplier);

            if (controller.isGrounded && verticalVelocity < 0f) verticalVelocity = -2f;
            if (kb.spaceKey.wasPressedThisFrame && controller.isGrounded)
            {
                verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
            }
            verticalVelocity += gravity * dt;

            controller.Move((dir * speed + Vector3.up * verticalVelocity) * dt);
        }
    }
}
