namespace Yawha.Building
{
    using UnityEngine;

    // 놓인 가구의 3D 모델. 건설 예정이면 반투명 재질과 진행 막대를 보여 준다.
    public sealed class FacilityView : MonoBehaviour
    {
        private Renderer[] renderers;
        private Material[][] originals;
        private Transform bar;
        private Transform barFill;
        private Material plannedMaterial;
        private Material highlightMaterial;
        private bool planned;

        public PlacedFacility Facility { get; private set; }

        public static FacilityView Create(PlacedFacility facility, Transform parent, Vector3 position, Quaternion rotation,
                                          Material plannedMaterial)
        {
            GameObject go;
            var def = facility.Def;
            if (def.Prefab != null)
            {
                go = Instantiate(def.Prefab, position, rotation, parent);
            }
            else
            {
                go = new GameObject();
                go.transform.SetParent(parent, false);
                go.transform.SetPositionAndRotation(position, rotation);
                var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
                cube.transform.SetParent(go.transform, false);
                cube.transform.localScale = new Vector3(def.Size.x, 0.5f, def.Size.y);
                cube.transform.localPosition = new Vector3(0f, 0.25f, 0f);
                Destroy(cube.GetComponent<Collider>());
            }
            go.name = $"{def.Id}#{facility.Id}";

            var view = go.AddComponent<FacilityView>();
            view.Facility = facility;
            view.plannedMaterial = plannedMaterial;
            view.renderers = go.GetComponentsInChildren<Renderer>();
            view.originals = new Material[view.renderers.Length][];
            for (int i = 0; i < view.renderers.Length; i++)
                view.originals[i] = view.renderers[i].sharedMaterials;
            view.CreateBar(def);
            facility.View = view;
            return view;
        }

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
