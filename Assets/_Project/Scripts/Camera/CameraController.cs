namespace Yawha.Camera
{
    using UnityEngine;
    using Yawha.Core;

    public class CameraController : MonoBehaviour
    {
        [SerializeField] private Transform pivot;
        [SerializeField] private Transform cam;

        private GameInput input;

        [Header("Move")]
        [SerializeField] private float moveSpeed = 10f;

        [Header("Zoom")]
        [SerializeField] float zoomStep = 2f;
        [SerializeField] float minDist = 5f, maxDist = 30f;
        private float dist = 10f;

        [Header("Rotate")]
        [SerializeField] float rotateSpeed = 45f;

        // TODO: 맵이 생성되면 카메라의 이동 제약 걸기.

        private void Awake()
        {
            input = new GameInput();
            dist = cam.localPosition.magnitude;
        }

        private void OnEnable() { input.Camera.Enable(); }

        private void OnDisable()
        {
            input.Camera.Disable();
            input.Dispose();
        }

        private void Update()
        {
            Vector2 move = input.Camera.Move.ReadValue<Vector2>();
            if (move != Vector2.zero)
            {
                Vector3 dir = Quaternion.Euler(0, pivot.eulerAngles.y, 0) * new Vector3(move.x, 0, move.y);
                pivot.position += dir * moveSpeed * Time.unscaledDeltaTime;
            }

            float scroll = input.Camera.Zoom.ReadValue<float>();
            if (scroll != 0f) dist = Mathf.Clamp(dist - Mathf.Sign(scroll) * zoomStep, minDist, maxDist);
            Vector3 target = -cam.forward * dist;
            cam.localPosition = Vector3.Lerp(cam.localPosition, cam.parent.InverseTransformDirection(target), 10f * Time.unscaledDeltaTime);

            float rotate = input.Camera.Rotate.ReadValue<float>();
            if (rotate != 0) pivot.Rotate(0f, rotate * rotateSpeed * Time.unscaledDeltaTime, 0f, Space.World);
        }
    }
}