namespace Yawha.Production
{
    // 시설 하나에 걸린 주문: 무엇을 몇 개 (또는 무한). 위에서부터 차례로 만든다.
    public sealed class ProductionOrder
    {
        public const int Infinite = -1;

        public ProductionOrder(RecipeDef recipe, int remaining)
        {
            Recipe = recipe;
            Remaining = remaining;
        }

        public RecipeDef Recipe { get; }
        public int Remaining { get; set; }      // -1이면 무한
        public bool IsInfinite => Remaining == Infinite;
        public bool IsDone => !IsInfinite && Remaining <= 0;

        public void OnMade()
        {
            if (!IsInfinite) Remaining--;
        }
    }
}
