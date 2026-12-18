namespace Yawha.UI
{
    using System.Collections.Generic;
    using UnityEngine;
    using UnityEngine.InputSystem;
    using Yawha.Building;
    using Yawha.Staff;

    // 가게 입구 옆에 무리 지어 선 지원자 3명과 머리 위 느낌표 (UI 화면 모음 "상시 HUD · 스케치 배치" 지원자 무리).
    // 지원자나 느낌표를 누르면 지원자 창이 열린다. 모델이 생기기 전까지는 캡슐로 그린다.
    public sealed class ApplicantGroupView : MonoBehaviour
    {
        private readonly List<GameObject> people = new();
        private readonly List<Material> materials = new();
        private GameObject group;
        private Transform bubble;
        private Camera cam;
        private BuildController build;

        private void Start()
        {
            cam = Camera.main;
            build = FindFirstObjectByType<BuildController>();
            var sm = StaffManager.Instance;
            if (sm != null) sm.ApplicantsChanged += Rebuild;
            Rebuild();
        }

        private void OnDestroy()
        {
            var sm = StaffManager.Instance;
            if (sm != null) sm.ApplicantsChanged -= Rebuild;
            Clear();
        }

        private void Clear()
        {
            foreach (var m in materials) if (m != null) Destroy(m);
            materials.Clear();
            people.Clear();
            if (group != null) Destroy(group);
            group = null;
            bubble = null;
        }

        private void Rebuild()
        {
            Clear();
            var sm = StaffManager.Instance;
            if (sm == null || !sm.HasApplicants) return;

            group = new GameObject("Applicants");
            group.transform.position = sm.ApplicantSpot;
            var list = sm.Applicants;
            for (int i = 0; i < list.Count; i++)
            {
                var go = new GameObject("Applicant_" + list[i].Name);
                go.transform.SetParent(group.transform, false);
                go.transform.localPosition = new Vector3((i - 1) * 0.8f, 0f, i == 1 ? -0.35f : 0f);
                var col = go.AddComponent<CapsuleCollider>();
                col.radius = 0.3f;
                col.height = 1.6f;
                col.center = new Vector3(0f, 0.8f, 0f);
                var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                Destroy(body.GetComponent<Collider>());
                body.transform.SetParent(go.transform, false);
                body.transform.localScale = new Vector3(0.5f, 0.8f, 0.5f);
                body.transform.localPosition = new Vector3(0f, 0.8f, 0f);
                Paint(body, list[i].Color);
                people.Add(go);
            }

            // 느낌표 말풍선: 노란 공 + 검은 막대·점
            var b = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            b.name = "Bubble";
            b.transform.SetParent(group.transform, false);
            b.transform.localPosition = new Vector3(0f, 2.4f, 0f);
            b.transform.localScale = Vector3.one * 0.6f;
            b.GetComponent<Collider>().isTrigger = false;
            Paint(b, UiKit.Gold);
            var bar = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(bar.GetComponent<Collider>());
            bar.transform.SetParent(b.transform, false);
            bar.transform.localPosition = new Vector3(0f, 0.12f, -0.45f);
            bar.transform.localScale = new Vector3(0.12f, 0.38f, 0.12f);
            Paint(bar, UiKit.Ink);
            var dot = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(dot.GetComponent<Collider>());
            dot.transform.SetParent(b.transform, false);
            dot.transform.localPosition = new Vector3(0f, -0.22f, -0.45f);
            dot.transform.localScale = Vector3.one * 0.12f;
            Paint(dot, UiKit.Ink);
            bubble = b.transform;
        }

        private void Paint(GameObject go, Color c)
        {
            var r = go.GetComponent<Renderer>();
            var m = r.material;
            m.color = c;
            materials.Add(m);
        }

        private void Update()
        {
            if (group == null) return;
            if (bubble != null)
            {
                // 살짝 떠다니고, 느낌표가 늘 카메라 쪽을 본다
                var p = bubble.localPosition;
                p.y = 2.4f + Mathf.Sin(Time.unscaledTime * 3f) * 0.08f;
                bubble.localPosition = p;
                if (cam != null)
                {
                    var f = cam.transform.forward;
                    f.y = 0f;
                    if (f.sqrMagnitude > 0.001f) bubble.rotation = Quaternion.LookRotation(f);
                }
            }

            var mouse = Mouse.current;
            if (mouse == null || cam == null || !mouse.leftButton.wasPressedThisFrame || UiKit.PointerOverUI()) return;
            if (build != null && build.IsActive) return;
            var ray = cam.ScreenPointToRay(mouse.position.ReadValue());
            if (!Physics.Raycast(ray, out var hit, 200f) || !hit.collider.transform.IsChildOf(group.transform)) return;
            var panel = FindFirstObjectByType<ApplicantPanelView>();
            if (panel != null) panel.OpenIfAny();
        }
    }
}
