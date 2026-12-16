namespace Yawha.Building
{
    using UnityEngine;

    // 놓인 가구의 3D 모델. 건설 예정이면 반투명 재질과 진행 막대를 보여 준다.
    public sealed class FacilityView : MonoBehaviour
    {
        private Transform model;
        private Renderer[] renderers;
        private Material[][] originals;
        private Transform bar;
        private Transform barFill;
        private Material plannedMaterial;
        private Material highlightMaterial;
        private bool planned;

        public PlacedFacility Facility { get; private set; }

        // 루트(위치·회전) 아래에 모델과 진행 막대를 둔다. 모델 크기를 바꿔도 막대는 그대로.
        public static FacilityView Create(PlacedFacility facility, Transform parent, Vector3 position, Quaternion rotation,
                                          Material plannedMaterial)
        {
            var def = facility.Def;
            var root = new GameObject($"{def.Id}#{facility.Id}");
            root.transform.SetParent(parent, false);
            root.transform.SetPositionAndRotation(position, rotation);

            GameObject model;
            if (def.Prefab != null)
            {
                model = Instantiate(def.Prefab, root.transform, false);
            }
            else
            {
                model = new GameObject("Model");
                model.transform.SetParent(root.transform, false);
                var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
                cube.transform.SetParent(model.transform, false);
                bool edge = def.IsEdge;
                cube.transform.localScale = edge ? new Vector3(1f, 2.4f, 0.14f) : new Vector3(def.Size.x, 0.5f, def.Size.y);
                cube.transform.localPosition = new Vector3(0f, cube.transform.localScale.y * 0.5f, 0f);
                Destroy(cube.GetComponent<Collider>());
            }
            foreach (var col in model.GetComponentsInChildren<Collider>()) col.enabled = false;

            var view = root.AddComponent<FacilityView>();
            view.Facility = facility;
            view.model = model.transform;
            view.plannedMaterial = plannedMaterial;
            view.renderers = model.GetComponentsInChildren<Renderer>();
            view.originals = new Material[view.renderers.Length][];
            for (int i = 0; i < view.renderers.Length; i++)
                view.originals[i] = view.renderers[i].sharedMaterials;
            view.CreateBar(def);
            facility.View = view;
            return view;
        }

        // 벽·문 모델을 엣지 하나에 맞춘다: 긴 쪽을 엣지 방향으로 돌리고, 길이를 칸 크기에 맞추고, 바닥에 붙인다.
        // 루트는 엣지 중심에 회전 없이 있다고 본다.
        public void FitToEdge(EdgeAxis axis, float length)
        {
            model.localPosition = Vector3.zero;
            model.localRotation = Quaternion.identity;
            model.localScale = Vector3.one;
            var b = ModelBounds();
            if (b.size == Vector3.zero) return;

            bool longX = b.size.x >= b.size.z;
            bool wantX = axis == EdgeAxis.H;     // H 엣지는 x 방향, V 엣지는 z 방향으로 뻗는다.
            float yaw = longX == wantX ? 0f : 90f;
            float len = longX ? b.size.x : b.size.z;
            float k = len > 0.01f ? length / len : 1f;
            var scale = longX ? new Vector3(k, 1f, 1f) : new Vector3(1f, 1f, k);

            var rot = Quaternion.Euler(0f, yaw, 0f);
            model.localScale = scale;
            model.localRotation = rot;
            var c = rot * Vector3.Scale(b.center, scale);
            model.localPosition = new Vector3(-c.x, -b.min.y, -c.z);
            bar.localPosition = new Vector3(0f, b.size.y + 0.4f, 0f);
        }

        // 루트 기준(모델 변환을 초기화한 상태)의 모델 경계
        private Bounds ModelBounds()
        {
            bool any = false;
            var bounds = new Bounds();
            var toRoot = transform.worldToLocalMatrix;
            foreach (var r in renderers)
            {
                if (r == null) continue;
                var wb = r.bounds;
                var lb = new Bounds(toRoot.MultiplyPoint3x4(wb.center), Vector3.zero);
                var e = wb.extents;
                for (int i = 0; i < 8; i++)
                {
                    var corner = wb.center + new Vector3((i & 1) == 0 ? -e.x : e.x, (i & 2) == 0 ? -e.y : e.y, (i & 4) == 0 ? -e.z : e.z);
                    lb.Encapsulate(toRoot.MultiplyPoint3x4(corner));
                }
                if (!any) { bounds = lb; any = true; }
                else bounds.Encapsulate(lb);
            }
            return bounds;
        }

        // 모델만 숨기거나 보인다 (가게 외벽을 마을 모델이 대신 그릴 때).
        public void SetVisible(bool on) => model.gameObject.SetActive(on);

        public void SetPlanned(bool on)
        {
            planned = on;
            bar.gameObject.SetActive(on);
            ApplyMaterials();
        }

        public void SetProgress(float t)
        {
            var s = barFill.localScale;
            s.x = Mathf.Clamp01(t);
            barFill.localScale = s;
            barFill.localPosition = new Vector3((s.x - 1f) * 0.5f, 0f, 0f);
        }

        // 철거 대상 표시. null이면 끈다.
        public void SetHighlight(Material material)
        {
            highlightMaterial = material;
            ApplyMaterials();
        }

        private void ApplyMaterials()
        {
            var over = highlightMaterial != null ? highlightMaterial : planned ? plannedMaterial : null;
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] == null || renderers[i].transform.IsChildOf(bar)) continue;
                if (over == null)
                {
                    renderers[i].sharedMaterials = originals[i];
                    continue;
                }
                var mats = new Material[originals[i].Length];
                for (int m = 0; m < mats.Length; m++) mats[m] = over;
                renderers[i].sharedMaterials = mats;
            }
        }

        private void CreateBar(FacilityDef def)
        {
            // 가구 위에 떠 있는 얇은 막대. 카메라가 돌아도 읽히게 넓적하게 만든다.
            bar = new GameObject("BuildProgress").transform;
            bar.SetParent(transform, false);
            bar.localPosition = new Vector3(0f, 1.6f, 0f);
            float w = Mathf.Max(0.8f, Mathf.Min(def.Size.x, def.Size.y) * 0.9f);
            bar.localScale = new Vector3(w, 0.08f, 0.18f);

            var back = GameObject.CreatePrimitive(PrimitiveType.Cube);
            back.name = "Back";
            Destroy(back.GetComponent<Collider>());
            back.transform.SetParent(bar, false);
            back.GetComponent<Renderer>().material.color = new Color32(0x2a, 0x1d, 0x14, 0xff);

            var fill = GameObject.CreatePrimitive(PrimitiveType.Cube);
            fill.name = "Fill";
            Destroy(fill.GetComponent<Collider>());
            barFill = fill.transform;
            barFill.SetParent(bar, false);
            barFill.localScale = new Vector3(0f, 1.2f, 1.2f);
            fill.GetComponent<Renderer>().material.color = new Color32(0xe0, 0xb0, 0x4a, 0xff);

            SetProgress(0f);
        }

        private void OnDestroy()
        {
            // 막대에 만든 재질 인스턴스 정리
            if (bar == null) return;
            foreach (var r in bar.GetComponentsInChildren<Renderer>())
                Destroy(r.material);
        }

        private void LateUpdate()
        {
            if (!planned) return;
            var cam = Camera.main;
            if (cam == null) return;
            // 막대가 항상 화면 가로로 보이게 카메라 방향으로 돌린다.
            var f = cam.transform.forward;
            f.y = 0f;
            if (f.sqrMagnitude > 0.0001f) bar.rotation = Quaternion.LookRotation(f.normalized, Vector3.up);
        }
    }
}
