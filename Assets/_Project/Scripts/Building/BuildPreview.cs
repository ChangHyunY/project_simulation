namespace Yawha.Building
{
    using UnityEngine;

    public sealed class BuildPreview : MonoBehaviour
    {
        [SerializeField] private BuildController controller;
        [SerializeField] private Material validMaterial;    // 반투명 초록
        [SerializeField] private Material invalidMaterial;   // 반투명 빨강

        private GameObject ghost;
        private Renderer[] renderers;
        private bool? lastValid;

        private void OnEnable()
        {
            if (controller == null) return;
            controller.SelectionChanged += OnSelectionChanged;
        }

        private void OnDisable()
        {
            if (ghost != null) Destroy(ghost);
            if (controller == null) return;
            controller.SelectionChanged -= OnSelectionChanged;
        }

        private void OnSelectionChanged(FacilityDef def) // 이전 ghost Destroy → def가 있으면 새로 만들기
        {
            if (ghost != null) Destroy(ghost);
            ghost = def != null ? CreateGhost(def) : null;
            lastValid = null;
        }

        private GameObject CreateGhost(FacilityDef def)   // 프리팹 있으면 Instantiate, 없으면 큐브
        {
            GameObject go;
            if (def.Prefab != null)
                go = Instantiate(def.Prefab, transform);
            else
            {
                go = new GameObject($"Ghost_{def.Id}");
                go.transform.SetParent(transform, false);
                var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
                cube.transform.SetParent(go.transform, false);
                cube.transform.localScale = new Vector3(def.Size.x, 0.5f, def.Size.y);
                cube.transform.localPosition = new Vector3(0f, 0.25f, 0f);
            }

            foreach (var col in go.GetComponentsInChildren<Collider>()) col.enabled = false;
            renderers = go.GetComponentsInChildren<Renderer>();
            go.SetActive(false);
            return go;
        }

        private void LateUpdate() // ghost.SetActive(HasTarget), 위치·회전 맞추기
        {
            if (controller == null || ghost == null) return;
            ghost.SetActive(controller.HasTarget);
            ghost.transform.SetPositionAndRotation(controller.TargetPosition, controller.TargetRotation);

            if (controller.IsValid != lastValid)
            {
                lastValid = controller.IsValid;
                ApplyMaterial(controller.IsValid);
            }
        }

        private void ApplyMaterial(bool valid)
        {
            if(validMaterial == null || invalidMaterial == null) return;

            foreach (var r in renderers)
            {
                var mats = r.sharedMaterials;
                var mat = valid ? validMaterial : invalidMaterial;
                for (int i = 0; i < mats.Length; ++i)
                    mats[i] = mat;
                r.sharedMaterials = mats;
            }
        }
    }
}