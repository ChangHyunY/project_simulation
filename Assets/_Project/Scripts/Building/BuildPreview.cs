namespace Yawha.Building
{
    using UnityEngine;

    public sealed class BuildPreview : MonoBehaviour
    {
        [SerializeField] private BuildController controller;
        [SerializeField] private Material validMaterial;    // 반투명 초록
        [SerializeField] private Material invalidMaterial;   // 반투명 빨강

        [SerializeField] private GameObject arrowPrefab;    // 비어 있으면 큐브로 임시 화살표
        [SerializeField] private Material arrowMaterial;    // 노랑 (앞면 Gizmos와 같은 색)

        private GameObject ghost;
        private Renderer[] renderers;
        private bool? lastValid;
        private GameObject arrow;
        private PlacedFacility highlighted;
        private readonly System.Collections.Generic.List<FacilityView> edgeGhosts = new();

        private void Awake()
        {
            arrow = CreateArrow();
        }

        private void OnEnable()
        {
            if (controller == null) return;
            controller.SelectionChanged += OnSelectionChanged;
            controller.DemolishTargetChanged += OnDemolishTargetChanged;
        }

        private void OnDisable()
        {
            if (ghost != null) Destroy(ghost);
            ClearEdgeGhosts();
            if (controller == null) return;
            controller.SelectionChanged -= OnSelectionChanged;
            controller.DemolishTargetChanged -= OnDemolishTargetChanged;
            OnDemolishTargetChanged(null);
        }

        // 철거 도구로 가리킨 가구를 빨갛게
        private void OnDemolishTargetChanged(PlacedFacility f)
        {
            if (highlighted != null && highlighted.View != null) highlighted.View.SetHighlight(null);
            highlighted = f;
            if (highlighted != null && highlighted.View != null) highlighted.View.SetHighlight(invalidMaterial);
        }

        private void OnDestroy()
        {
            if (arrow != null) Destroy(arrow);
        }

        private void OnSelectionChanged(FacilityDef def)
        {
            if (ghost != null) Destroy(ghost);
            ClearEdgeGhosts();
            ghost = def != null && !def.IsEdge ? CreateGhost(def) : null;
            lastValid = null;
        }

        private void ClearEdgeGhosts()
        {
            foreach (var g in edgeGhosts)
                if (g != null) Destroy(g.gameObject);
            edgeGhosts.Clear();
        }

        // 벽·문 줄 미리보기. 엣지마다 하나씩 재사용한다.
        private void UpdateEdgeGhosts()
        {
            var line = controller.EdgeLine;
            var results = controller.EdgeResults;
            var def = controller.Selected;
            var grid = controller.Floor.Grid;

            while (edgeGhosts.Count < line.Count)
            {
                var dummy = new PlacedFacility(0, def, default);
                var v = FacilityView.Create(dummy, transform, Vector3.zero, Quaternion.identity, null);
                v.SetPlanned(false);
                edgeGhosts.Add(v);
            }

            for (int i = 0; i < edgeGhosts.Count; i++)
            {
                var v = edgeGhosts[i];
                bool on = i < line.Count;
                v.gameObject.SetActive(on);
                if (!on) continue;
                var e = line[i];
                v.transform.SetPositionAndRotation(grid.EdgeToWorldCenter(e), Quaternion.identity);
                v.FitToEdge(e.Axis, grid.CellSize);
                v.SetHighlight(results[i] == PlaceResult.Ok ? validMaterial : invalidMaterial);
            }
        }

        private GameObject CreateGhost(FacilityDef def)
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

        private GameObject CreateArrow()
        {
            GameObject go;
            if (arrowPrefab != null)
                go = Instantiate(arrowPrefab, transform);
            else
            {
                go = new GameObject($"Arrow");
                go.transform.SetParent(transform, false);
                var shaft = GameObject.CreatePrimitive(PrimitiveType.Cube);
                shaft.transform.SetParent(go.transform, false);
                shaft.transform.localScale = new Vector3(0.12f, 0.02f, 0.5f);
                shaft.transform.localPosition = new Vector3(0f, 0f, -0.1f);

                var head = GameObject.CreatePrimitive(PrimitiveType.Cube);
                head.transform.SetParent(go.transform, false);
                head.transform.localScale = new Vector3(0.3f, 0.02f, 0.3f);
                head.transform.SetLocalPositionAndRotation(new Vector3(0f, 0f, 0.2f), Quaternion.Euler(0f, 45f, 0f));
            }

            foreach (var col in go.GetComponentsInChildren<Collider>()) col.enabled = false;
            if(arrowMaterial != null)
                foreach (var r in go.GetComponentsInChildren<Renderer>()) r.sharedMaterial = arrowMaterial;
            go.SetActive(false);
            return go;
        }

        private void LateUpdate()
        {
            if (controller != null && controller.IsEdgeMode)
            {
                arrow.SetActive(false);
                UpdateEdgeGhosts();
                return;
            }

            if (controller == null || ghost == null)
            {
                arrow.SetActive(false);
                return;
            }
            ghost.SetActive(controller.HasTarget);
            ghost.transform.SetPositionAndRotation(controller.TargetPosition, controller.TargetRotation);

            if (controller.IsValid != lastValid)
            {
                lastValid = controller.IsValid;
                ApplyMaterial(controller.IsValid);
            }

            bool show = controller.HasTarget;
            arrow.SetActive(show);
            arrow.transform.SetPositionAndRotation(controller.FrontPosition + Vector3.up * 0.2f, controller.FrontRotation);
        }

        private void ApplyMaterial(bool valid)
        {
            if (validMaterial == null || invalidMaterial == null) return;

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