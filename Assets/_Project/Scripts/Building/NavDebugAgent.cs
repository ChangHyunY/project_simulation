namespace Yawha.Building
{
    using UnityEngine;
    using UnityEngine.InputSystem;

    // 길찾기 확인용: 입구에 캡슐 하나를 세우고, 건설 모드가 아닐 때 T를 누르면 마우스 위치로 격자 길을 따라 걷는다.
    public sealed class NavDebugAgent : MonoBehaviour
    {
        [SerializeField] private ShopFloor floor;
        [SerializeField] private BuildController build;
        [SerializeField] private Camera cam;

        private GridMover mover;
        private LineRenderer line;

        private void Start()
        {
            if (floor == null) floor = FindFirstObjectByType<ShopFloor>();
            if (build == null) build = FindFirstObjectByType<BuildController>();
            if (cam == null) cam = Camera.main;

            var go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            go.name = "NavDebugAgent";
            Destroy(go.GetComponent<Collider>());
            go.transform.localScale = new Vector3(0.5f, 0.8f, 0.5f);
            go.GetComponent<Renderer>().material.color = new Color32(0x4f, 0xd1, 0xb5, 0xff);

            mover = go.AddComponent<GridMover>();
            mover.speed = 2.5f;
            mover.height = 0.8f;
            mover.Warp(floor.EntranceWorld);

            line = go.AddComponent<LineRenderer>();
            line.widthMultiplier = 0.06f;
            line.material = new Material(Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default"));
            line.material.color = new Color32(0x4f, 0xd1, 0xb5, 0xff);
            line.positionCount = 0;
        }

        private void OnDestroy()
        {
            if (line != null) Destroy(line.material);
            if (mover != null) Destroy(mover.gameObject);
        }

        private void Update()
        {
            if (mover == null) return;
            if (mover.Moving)
            {
                var path = mover.Path;
                int from = mover.PathIndex;
                line.positionCount = path.Count - from + 1;
                line.SetPosition(0, mover.transform.position + Vector3.down * 0.75f);
                for (int i = from; i < path.Count; i++) line.SetPosition(i - from + 1, path[i] + Vector3.up * 0.05f);
            }
            else line.positionCount = 0;

            var kb = Keyboard.current;
            if (kb == null || !kb.tKey.wasPressedThisFrame || Mouse.current == null) return;
            if (build != null && build.IsActive) return;

            var ray = cam.ScreenPointToRay(Mouse.current.position.ReadValue());
            if (!new Plane(Vector3.up, floor.Grid.Origin).Raycast(ray, out float enter)) return;
            var target = ray.GetPoint(enter);
            if (!GridNav.IsWalkable(target))
            {
                Debug.Log("[NavDebug] 그곳은 걸을 수 없어요");
                return;
            }
            if (!mover.SetDestination(target)) Debug.Log("[NavDebug] 길 없음");
        }
    }
}
