namespace Yawha.UI
{
    using System.Collections.Generic;
    using UnityEngine;
    using Yawha.Building;

    // HUD 버튼으로 여는 창 (직원·연구·마을·통계·지도·저장·로그·메뉴).
    public interface IHudWindow
    {
        bool IsOpen { get; }
        void Show(bool on);
    }

    // 창은 한 번에 하나만 연다. 창을 열면 건설 모드와 정보창을 닫는다.
    public static class HudWindows
    {
        private static readonly List<IHudWindow> all = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatic() => all.Clear();

        public static void Register(IHudWindow w)
        {
            if (w != null && !all.Contains(w)) all.Add(w);
        }

        public static void Unregister(IHudWindow w) => all.Remove(w);

        public static bool AnyOpen
        {
            get
            {
                foreach (var w in all)
                    if (w != null && w.IsOpen) return true;
                return false;
            }
        }

        public static void CloseAll(IHudWindow except = null)
        {
            foreach (var w in all.ToArray())
                if (w != null && w != except && w.IsOpen) w.Show(false);
        }

        public static void Open(IHudWindow w)
        {
            if (w == null) return;
            CloseAll(w);
            var build = Object.FindFirstObjectByType<BuildController>();
            if (build != null && build.IsActive) build.SetActive(false);
            var info = Object.FindFirstObjectByType<InfoPanelView>();
            if (info != null) info.Clear();
            w.Show(true);
        }

        public static void Toggle(IHudWindow w)
        {
            if (w == null) return;
            if (w.IsOpen) w.Show(false);
            else Open(w);
        }

        public static void Toggle<T>() where T : MonoBehaviour, IHudWindow => Toggle(Object.FindFirstObjectByType<T>());

        // Esc로 가장 위 창 하나를 닫았으면 true
        public static bool CloseTop()
        {
            for (int i = all.Count - 1; i >= 0; i--)
                if (all[i] != null && all[i].IsOpen)
                {
                    all[i].Show(false);
                    return true;
                }
            return false;
        }
    }
}
