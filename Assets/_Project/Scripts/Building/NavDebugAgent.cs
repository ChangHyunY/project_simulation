namespace Yawha.Building
{
    using UnityEngine;
    using UnityEngine.AI;
    using UnityEngine.InputSystem;

    // NavMesh 확인용: 입구에 캡슐 하나를 세우고, 건설 모드가 아닐 때 T를 누르면 마우스 위치로 걷는다.
    public sealed class NavDebugAgent : MonoBehaviour
    {
        [SerializeField] private ShopFloor floor;
        [SerializeField] private BuildController build;
        [SerializeField] private Camera cam;

        private NavMeshAgent agent;
        private LineRenderer line;
        private NavMeshPath path;   // 생성자에서 만들면 안 됨 (Unity 예외) → 처음 쓸 때 만든다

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
            go.transform.position = floor.EntranceWorld;

            agent = go.AddComponent<NavMeshAgent>();
            agent.radius = 0.25f;
            agent.height = 1.6f;
            agent.baseOffset = 0.8f;
            agent.speed = 2.5f;
            agent.angularSpeed = 720f;

            line = go.AddComponent<LineRenderer>();
            line.widthMultiplier = 0.06f;
            line.material = new Material(Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default"));
            line.material.color = new Color32(0x4f, 0xd1, 0xb5, 0xff);
            line.positionCount = 0;
        }

        private void OnDestroy()
        {
            if (line != null) Destroy(line.material);
            if (agent != null) Destroy(agent.gameObject);
        }

        private void Update()
        {
            if (agent == null || !agent.isOnNavMesh) return;
            if (agent.hasPath)
            {
                var corners = agent.path.corners;
                line.positionCount = corners.Length;
                for (int i = 0; i < corners.Length; i++) line.SetPosition(i, corners[i] + Vector3.up * 0.05f);
            }
            else line.positionCount = 0;

            var kb = Keyboard.current;
            if (kb == null || !kb.tKey.wasPressedThisFrame || Mouse.current == null) return;
            if (build != null && build.IsActive) return;

            var ray = cam.ScreenPointToRay(Mouse.current.position.ReadValue());
            if (!new Plane(Vector3.up, floor.Grid.Origin).Raycast(ray, out float enter)) return;
            var target = ray.GetPoint(enter);
            if (!NavMesh.SamplePosition(target, out var hit, 1f, NavMesh.AllAreas))
            {
                Debug.Log("[NavDebug] 그곳은 걸을 수 없어요");
                return;
            }
            path ??= new NavMeshPath();
            agent.CalculatePath(hit.position, path);
            if (path.status != NavMeshPathStatus.PathComplete)
            {
                Debug.Log($"[NavDebug] 길 없음 ({path.status})");
                return;
            }
            agent.SetPath(path);
        }
    }
}
