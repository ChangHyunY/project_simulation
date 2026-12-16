namespace Yawha.Core
{
    public sealed class InputManager : Singleton<InputManager>
    {
        public GameInput Actions { get; private set; }

        protected override void Awake()
        {
            base.Awake();
            if (Instance != this) return;
            Actions = new GameInput();
            Actions.Camera.Enable();
            Actions.Shortcuts.Enable();
        }

        protected override void OnDestroy()
        {
            if (Instance == this)
            {
                Actions.Shortcuts.Disable();
                Actions.Camera.Disable();
                Actions.Dispose();
            }
            base.OnDestroy();
        }
    }
}