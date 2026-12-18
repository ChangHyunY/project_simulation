namespace Yawha.UI
{
    using UnityEngine;
    using UnityEngine.SceneManagement;
    using Yawha.Staff;

    // 직원 화면(시작 직원 만들기, 지원자 창, 입구 옆 지원자 무리)을 씬에 붙인다.
    // 씬 파일을 고치지 않아도 되게, 씬을 열 때마다 StaffManager가 있으면 HUD 오브젝트에 컴포넌트를 더한다.
    public static class StaffUiBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Init()
        {
            SceneManager.sceneLoaded -= OnLoaded;
            SceneManager.sceneLoaded += OnLoaded;
        }

        private static void OnLoaded(Scene scene, LoadSceneMode mode)
        {
            if (Object.FindFirstObjectByType<StaffManager>() == null) return;
            var host = HudCanvas.Find().gameObject;
            if (host.GetComponent<StartStaffView>() == null) host.AddComponent<StartStaffView>();
            if (host.GetComponent<ApplicantPanelView>() == null) host.AddComponent<ApplicantPanelView>();
            if (host.GetComponent<ApplicantGroupView>() == null) host.AddComponent<ApplicantGroupView>();
        }
    }
}
