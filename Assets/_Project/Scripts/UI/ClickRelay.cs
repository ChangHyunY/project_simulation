namespace Yawha.UI
{
    using System;
    using UnityEngine;
    using UnityEngine.EventSystems;

    // 왼쪽·오른쪽 클릭을 따로 받는다 (우선순위 칸: 왼쪽 올림, 오른쪽 내림)
    public sealed class ClickRelay : MonoBehaviour, IPointerClickHandler
    {
        public Action<bool> OnClick;   // true = 왼쪽

        public void OnPointerClick(PointerEventData e)
        {
            if (e.button == PointerEventData.InputButton.Left) OnClick?.Invoke(true);
            else if (e.button == PointerEventData.InputButton.Right) OnClick?.Invoke(false);
        }
    }
}
