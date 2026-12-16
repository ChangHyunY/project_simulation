namespace Yawha.Production
{
    using System;
    using System.Collections.Generic;
    using UnityEngine;

    [Serializable]
    public struct ItemAmount
    {
        public ItemDef item;
        public int count;

        public ItemAmount(ItemDef item, int count)
        {
            this.item = item;
            this.count = count;
        }
    }

    // 시설에서 만드는 법 하나 (정제·조제·조리). 기획서의 "청사진"은 물약 레시피.
    [CreateAssetMenu(menuName = "Yawha/Production/Recipe Def", fileName = "RecipeDef")]
    public sealed class RecipeDef : ScriptableObject
    {
        [SerializeField] private string id;
        [SerializeField] private List<ItemAmount> inputs = new();
        [SerializeField] private ItemDef output;
        [SerializeField] private int outputCount = 1;
        [Tooltip("한 개 만드는 데 드는 게임 분")]
        [SerializeField] private float minutes = 30f;
        [Tooltip("꺼져 있으면 주문 창에 잠김으로 보인다 (연구로 열 예정)")]
        [SerializeField] private bool unlocked = true;

        public string Id => id;
        public IReadOnlyList<ItemAmount> Inputs => inputs;
        public ItemDef Output => output;
        public int OutputCount => outputCount;
        public float Minutes => minutes;
        public bool Unlocked => unlocked;
        public string DisplayName => output != null ? output.DisplayName : name;

        private void OnValidate()
        {
            outputCount = Mathf.Max(1, outputCount);
            minutes = Mathf.Max(1f, minutes);
        }
    }
}
