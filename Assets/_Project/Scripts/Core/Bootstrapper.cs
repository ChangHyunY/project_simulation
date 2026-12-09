namespace Yawha.Core
{
    using UnityEngine;

    public static class Bootstrapper
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Init()
        {
            var prefab = Resources.Load<GameObject>("Managers");
            var go = Object.Instantiate(prefab);
            go.name = "Managers";
            Object.DontDestroyOnLoad(go);
        }
    }
}