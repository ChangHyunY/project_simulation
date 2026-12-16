namespace Yawha.Production
{
    using UnityEngine;

    public enum ItemCategory
    {
        Herb,       // 약초 (베리 포함)
        Refined,    // 정제한 재료
        Potion,     // 물약
        Food,       // 음식
    }

    // 아이템 정의. 런타임 수량은 Inventory가 들고 있다.
    [CreateAssetMenu(menuName = "Yawha/Production/Item Def", fileName = "ItemDef")]
    public sealed class ItemDef : ScriptableObject
    {
        [SerializeField] private string id;
        [SerializeField] private string displayName;
        [SerializeField] private ItemCategory category;
        [Tooltip("물약 기본 가격 (다른 아이템은 0)")]
        [SerializeField] private int price;
        [Tooltip("음식: 먹으면 줄어드는 배고픔")]
        [SerializeField] private int nutrition;
        [Tooltip("아이콘이 없을 때 칸 색")]
        [SerializeField] private Color color = Color.white;

        public string Id => id;
        public string DisplayName => string.IsNullOrEmpty(displayName) ? name : displayName;
        public ItemCategory Category => category;
        public int Price => price;
        public int Nutrition => nutrition;
        public Color Color => color;

        private void OnValidate()
        {
            price = Mathf.Max(0, price);
            if (string.IsNullOrWhiteSpace(id)) Debug.LogWarning($"{name}: id가 비어 있어요", this);
        }
    }
}
