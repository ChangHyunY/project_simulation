namespace Yawha.Building
{
    using System;
    using UnityEngine;
    using UnityEngine.InputSystem;
    using Yawha.Core;

    public sealed class BuildController : MonoBehaviour
    {
        private GameInput input;

        public bool IsActive { get; private set; }
        public FacilityDef Selected { get; private set; }
        public int Rot { get; private set; }

        public event Action<bool> ModeChanged;          // 켜짐/꺼짐
        public event Action<FacilityDef> SelectionChanged;

        private void Awake() => input = InputManager.Instance.Actions;

        private void OnEnable()
        {
            if (InputManager.Instance == null) return;
            input.Shortcuts.ToggleBuild.performed += OnToggleBuild;
            input.Build.Rotate.performed += OnRotate;
            input.Build.Cancel.performed += OnCancel;
            input.Build.Place.performed += OnPlace;
        }

        private void OnDisable()
        {
            if (InputManager.Instance == null) return;
            input.Shortcuts.ToggleBuild.performed -= OnToggleBuild;
            input.Build.Rotate.performed -= OnRotate;
            input.Build.Cancel.performed -= OnCancel;
            input.Build.Place.performed -= OnPlace;
        }

        public void SetActive(bool on)
        {
            if (IsActive == on) return;
            IsActive = on;

            if (on) input.Build.Enable();
            else
            {
                input.Build.Disable();
                Select(null);
            }

            Debug.Log($"건설 모드 {(input.Build.enabled ? "켜짐" : "꺼짐")}");
            ModeChanged?.Invoke(IsActive);
        }

        // 나중에 건설 패널 버튼이 부를 함수
        public void Select(FacilityDef def)
        {
            if (def != null && !IsActive) return;
            if (Selected == def) return;
            Selected = def;
            SelectionChanged?.Invoke(def);
        }

        private void OnToggleBuild(InputAction.CallbackContext ctx) =>
            SetActive(!IsActive);

        private void OnRotate(InputAction.CallbackContext ctx)
        {
            if (Selected == null) return;
            Rot = Footprint.NormalizeRot(Rot + 1);
        }

        private void OnCancel(InputAction.CallbackContext ctx)
        {
            if (Selected != null) Select(null);
            else SetActive(false);
        }

        // 지금은 로그만 (실제 놓기는 5단계)
        private void OnPlace(InputAction.CallbackContext ctx)
        {
            Vector2 screenPos = input.Build.Point.ReadValue<Vector2>();
            Debug.Log($"Place: {screenPos}");
        }
    }
}