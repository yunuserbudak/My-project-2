using UnityEngine;
using UnityEngine.InputSystem;

namespace EkibenStation
{
    public enum StationCameraMode
    {
        Counter,
        Kitchen,
        Platform
    }

    public class StationCameraController : MonoBehaviour
    {
        public static StationCameraController Instance { get; private set; }
        public StationCameraMode CurrentMode { get; private set; } = StationCameraMode.Counter;

        private readonly Vector3 counterViewPos = new Vector3(0.32f, 2.02f, 2.98f);
        private readonly Vector3 counterViewRot = new Vector3(26.0f, 180f, 0f);

        private readonly Vector3 kitchenViewPos = new Vector3(-0.38f, 2.14f, 2.22f);
        private readonly Vector3 kitchenViewRot = new Vector3(25.0f, 0f, 0f);

        private readonly Vector3 platformViewPos = new Vector3(0.28f, 2.18f, 3.25f);
        private readonly Vector3 platformViewRot = new Vector3(14.5f, 180f, 0f);

        private Vector3 targetPos;
        private Vector3 targetEuler;

        private float punchTimer = 0f;
        private float punchIntensity = 0f;
        private float rumbleTimer = 0f;

        private void Awake()
        {
            Instance = this;
            targetPos = counterViewPos;
            targetEuler = counterViewRot;
            transform.position = targetPos;
            transform.rotation = Quaternion.Euler(targetEuler);
        }

        public void SetCameraMode(StationCameraMode mode)
        {
            CurrentMode = mode;
            switch (mode)
            {
                case StationCameraMode.Kitchen:
                    targetPos = kitchenViewPos;
                    targetEuler = kitchenViewRot;
                    break;
                case StationCameraMode.Platform:
                    targetPos = platformViewPos;
                    targetEuler = platformViewRot;
                    break;
                default:
                    targetPos = counterViewPos;
                    targetEuler = counterViewRot;
                    break;
            }
        }

        public void ToggleView()
        {
            if (CurrentMode == StationCameraMode.Counter)
                SetCameraMode(StationCameraMode.Platform);
            else
                SetCameraMode(CurrentMode == StationCameraMode.Kitchen ? StationCameraMode.Platform : StationCameraMode.Counter);
        }

        public void ToggleKitchenView()
        {
            SetCameraMode(CurrentMode == StationCameraMode.Kitchen ? StationCameraMode.Counter : StationCameraMode.Kitchen);
        }

        public void TriggerPunch(float intensity = 0.015f)
        {
            punchIntensity = intensity;
            punchTimer = 0.22f;
        }

        public void TriggerTrainRumble(float duration = 1.6f)
        {
            rumbleTimer = Mathf.Max(rumbleTimer, duration);
        }

        private void Update()
        {
            var kb = Keyboard.current;
            var mouse = Mouse.current;

            bool modalOpen = EkibenUI.Instance != null && EkibenUI.Instance.IsAnyModalOpen;
            if (!modalOpen)
            {
                if (kb != null && kb.kKey.wasPressedThisFrame)
                    ToggleKitchenView();

                bool toggleKey = kb != null && kb.cKey.wasPressedThisFrame;
                bool toggleMouse = mouse != null && mouse.rightButton.wasPressedThisFrame;
                if (toggleKey || toggleMouse)
                    ToggleView();
            }

            // Gentle ambient breathing
            float breatheX = Mathf.Sin(Time.time * 0.75f) * 0.012f;
            float breatheY = Mathf.Cos(Time.time * 1.05f) * 0.010f;

            // Subtle mouse parallax (±1.0 deg)
            float parallaxYaw = 0f;
            float parallaxPitch = 0f;
            if (mouse != null && Screen.width > 0 && Screen.height > 0)
            {
                Vector2 mp = mouse.position.ReadValue();
                float nx = Mathf.Clamp((mp.x / Screen.width - 0.5f) * 2f, -1f, 1f);
                float ny = Mathf.Clamp((mp.y / Screen.height - 0.5f) * 2f, -1f, 1f);
                parallaxYaw = nx * 1.0f;
                parallaxPitch = -ny * 0.75f;
            }

            // Impact punch offset
            Vector3 punchOffset = Vector3.zero;
            if (punchTimer > 0f)
            {
                punchTimer = Mathf.Max(0f, punchTimer - Time.deltaTime);
                float p = punchTimer / 0.22f;
                punchOffset = new Vector3(0f, -Mathf.Sin(p * Mathf.PI) * punchIntensity, -Mathf.Sin(p * Mathf.PI) * punchIntensity * 0.8f);
            }

            // Subtle station vibration when express trains roll past
            Vector3 rumbleOffset = Vector3.zero;
            if (rumbleTimer > 0f)
            {
                rumbleTimer = Mathf.Max(0f, rumbleTimer - Time.deltaTime);
                float fade = Mathf.Clamp01(rumbleTimer / 0.6f);
                rumbleOffset = new Vector3(
                    Mathf.Sin(Time.time * 42f) * 0.004f * fade,
                    Mathf.Cos(Time.time * 55f) * 0.003f * fade,
                    0f
                );
            }

            Vector3 finalPos = targetPos + new Vector3(breatheX, breatheY, 0f) + punchOffset + rumbleOffset;
            Quaternion finalRot = Quaternion.Euler(targetEuler.x + parallaxPitch, targetEuler.y + parallaxYaw, targetEuler.z);

            transform.position = Vector3.Lerp(transform.position, finalPos, Time.deltaTime * 4.5f);
            transform.rotation = Quaternion.Slerp(transform.rotation, finalRot, Time.deltaTime * 4.5f);
        }
    }
}
