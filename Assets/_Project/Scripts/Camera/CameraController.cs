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

        private Transform follow;

        public Vector3 PivotPosition => pivot.position;

        public void SetPivot(Vector3 p)
        {
            follow = null;
            pivot.position = p;
        }

        // 정보창 ◎ 버튼: 그 자리로 카메라를 옮긴다 (높이는 그대로).
        public void FocusOn(Vector3 world)
        {
            follow = null;
            pivot.position = PivotFor(world);
        }

        // 피벗 높이는 그대로 두고, 화면 가운데에 world가 보이도록 하는 피벗 위치
        private Vector3 PivotFor(Vector3 world)
        {
            var f = cam.forward;
            if (f.y > -0.05f) return new Vector3(world.x, pivot.position.y, world.z);
            float t = (world.y - pivot.position.y) / f.y;
            return new Vector3(world.x - f.x * t, pivot.position.y, world.z - f.z * t);
        }

        // 직원 따라가기. 키로 카메라를 움직이면 멈춘다.
        public void Follow(Transform target) => follow = target;

        public bool IsFollowing(Transform target) => target != null && follow == target;

        private void Awake()
        {
            input = InputManager.Instance.Actions;
            dist = cam.localPosition.magnitude;
        }

        private void Update()
        {
            Vector2 move = input.Camera.Move.ReadValue<Vector2>();
            if (move != Vector2.zero)
            {
                Vector3 dir = Quaternion.Euler(0, pivot.eulerAngles.y, 0) * new Vector3(move.x, 0, move.y);
                pivot.position += dir * moveSpeed * Time.unscaledDeltaTime;
                follow = null;
            }
            else if (follow != null)
            {
                pivot.position = Vector3.Lerp(pivot.position, PivotFor(follow.position), 8f * Time.unscaledDeltaTime);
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