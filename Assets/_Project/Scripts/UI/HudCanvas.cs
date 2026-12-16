namespace Yawha.UI
{
    using UnityEngine;

    // 게임 HUD를 담는 화면 캔버스 하나. 다른 HUD 뷰가 여기 붙는다.
    [DefaultExecutionOrder(-50)]
    public sealed class HudCanvas : MonoBehaviour
    {
        [SerializeField] private int sortingOrder = 10;

        private Canvas canvas;

        public RectTransform Root => (RectTransform)Canvas.transform;

        public Canvas Canvas
        {
            get
            {
                if (canvas == null)
                {
                    canvas = UiKit.CreateCanvas("HudCanvas", sortingOrder);
                    canvas.transform.SetParent(transform, false);
                }
                return canvas;
            }
        }

        public static HudCanvas Find()
        {
            var hud = FindFirstObjectByType<HudCanvas>();
            if (hud == null) hud = new GameObject("HUD").AddComponent<HudCanvas>();
            return hud;
        }
    }
}
