namespace Yawha.Building
{
    using UnityEngine;

    [CreateAssetMenu(menuName = "Yawha/Building/Facility Def", fileName = "FacilityDef")]
    public class FacilityDef : ScriptableObject
    {
        [Header("식별")]
        [SerializeField] private string id;
        [SerializeField] private string displayName;

        [Header("수치 (나중에 시트로 덮어쓸 수 있는 값)")]
        [SerializeField] private Vector2Int size = Vector2Int.one;
        [Tooltip("0:+Z, 1:+X, 2:-Z, 3:-X")]
        [SerializeField, Range(0, 3)] private int frontSide = 0;
        [SerializeField] private int cost;
        [SerializeField] private float buildMinutes;

        [Header("에셋")]
        [SerializeField] private GameObject prefab;

        public string Id => id;
        public string DisplayName => displayName;
        public Vector2Int Size => size;
        public int FrontSide => frontSide;
        public int Cost => cost;
        public float BuildMinutes => buildMinutes;
        public GameObject Prefab => prefab;

        private void OnValidate()
        {
            size = Vector2Int.Max(size, Vector2Int.one);
            cost = Mathf.Max(0, cost);
            buildMinutes = Mathf.Max(0f, buildMinutes);

            if (string.IsNullOrWhiteSpace(id))
                Debug.LogWarning($"{name}: id가 비어 있어요", this);
        }
    }
}