namespace Yawha.Building
{
    public enum PlaceResult
    {
        Ok,
        OutOfArea,
        Overlap,
        FrontBlocked,       // 내 앞면이 막힘
        BlocksFront,        // 놓인 가구의 앞면을 막음
        NotEnoughGold,      // 금액이 충분하지 않음
    }
}