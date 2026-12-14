namespace Yawha.Building
{
    using UnityEngine;

    public sealed class BuildPreview : MonoBehaviour
    {
        [SerializeField] private BuildController controller;
        private GameObject ghost;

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
            go.SetActive(false);
            return go;
        }

        private void LateUpdate() // ghost.SetActive(HasTarget), 위치·회전 맞추기
        {
            if (controller == null || ghost == null) return;
            ghost.SetActive(controller.HasTarget);
            ghost.transform.SetPositionAndRotation(controller.TargetPosition, controller.TargetRotation);
        }
    }
}