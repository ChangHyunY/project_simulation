namespace Yawha.UI
{
    using UnityEngine;
    using UnityEngine.InputSystem;
    using UnityEngine.UI;
    using Yawha.Building;
    using Yawha.Core;
    using Yawha.Customers;
    using Yawha.Production;
    using Yawha.Staff;

    // 오른쪽 위 (UI 화면 모음 "상시 HUD · 스케치 배치"): 로그(ToastView) 아래 시계, 시계 옆 톱니 → 메뉴 창, 그 아래 목표 카드.
    // 시계는 ClockHud 프리팹(픽셀 나무 시계)을 그대로 쓰고 위치와 크기만 옮긴다.
    public sealed class HudTopRightView : MonoBehaviour, IHudWindow
    {
        private const float ClockW = 448f;          // 톱니 버튼 자리를 뺀 시계 폭
        private const float PrefabW = 860f, PrefabTopGap = 21f;

        private GameObject menu;
        private Button quitButton, restartButton;
        private Text helpText;
        private bool pausedByMenu;
        private float armedUntil;
        private string armed;

        private Text goalStep, goalTitle, goalHint;
        private Image[] goalBar;
        private float timer;
        private bool buildWasActive;
        private BuildController build;

        public bool IsOpen => menu != null && menu.activeSelf;

        private void Start()
        {
            var root = HudCanvas.Find().Root;
            PlaceClock();

            var gear = UiKit.Button("Menu", root, new Color32(0x6b, 0x44, 0x29, 0xff), new Color32(0x14, 0x0b, 0x05, 0xff), () => HudWindows.Toggle(this));
            gear.GetComponent<RectTransform>().TR(1862, 152, 46, 52);
            UiKit.Label("Gear", gear.transform, "⚙", 24, UiKit.Parch, TextAnchor.MiddleCenter, FontStyle.Bold).rectTransform.Fill();

            BuildGoal(root);
            BuildMenu(root);
            HudWindows.Register(this);
        }

        private void OnDestroy() => HudWindows.Unregister(this);

        // 시계 프리팹: 위 가운데 860×120 → 오른쪽 위 로그 아래 (나무 틀 윗변이 y 152)
        private static void PlaceClock()
        {
            var clock = FindFirstObjectByType<ClockHudView>();
            if (clock == null) return;
            var hud = clock.transform.Find("Hud") as RectTransform;
            if (hud == null) return;
            float s = ClockW / PrefabW;
            hud.anchorMin = hud.anchorMax = new Vector2(1, 1);
            hud.pivot = new Vector2(1, 1);
            hud.localScale = new Vector3(s, s, 1f);
            hud.anchoredPosition = new Vector2(-(12f + 46f + 6f), -(152f - PrefabTopGap * s));
        }

        // ---- 목표 카드 ----
        // 튜토리얼 16단계는 아직 Unity에 없어서, 지금 플레이 루프를 따라가는 임시 목표 5개를 보여 준다.
        private static readonly (string title, string hint)[] Goals =
        {
            ("약초 가공대 건설", "아래 [포션] 버튼 → 약초 가공대를 골라 가게 바닥에 놓으세요. 직원이 와서 지어요."),
            ("물약 제조대 건설", "[포션] → 물약 제조대를 지으세요. 제조대를 눌러 [제작] 탭에서 회복 물약을 주문해요."),
            ("포션 거치대와 가판대 건설", "[판매]에서 포션 거치대와 가판대를 지으세요. 둘 다 있으면 손님이 와요."),
            ("첫 손님 응대", "직원이 물약을 거치대에 진열하고 가판대에서 손님을 받아요."),
            ("주민 한 명 만족시키기", "손님을 눌러 만족 조건을 확인하세요. 세 조건을 모두 채우면 만족 주민이 늘어요."),
        };

        private void BuildGoal(RectTransform root)
        {
            var card = UiKit.Panel("Goal", root, UiKit.WoodLight, UiKit.Edge, 2f).rectTransform;
            card.TR(1578, 336, 330, 168);
            var chip = UiKit.Panel("Step", card, UiKit.Edge).rectTransform;
            chip.At(12, 10, 86, 20);
            goalStep = UiKit.Label("T", chip, "", 12, UiKit.Light, TextAnchor.MiddleCenter, FontStyle.Bold);
            goalStep.rectTransform.Fill();
            goalBar = new Image[Goals.Length];
            float bw = (330 - 12 - 106) / (float)Goals.Length;
            for (int i = 0; i < Goals.Length; i++)
            {
                goalBar[i] = UiKit.Panel("Seg" + i, card, UiKit.WoodDark, new Color32(0x5a, 0x3e, 0x25, 0xff), 1f);
                goalBar[i].rectTransform.At(106 + i * bw, 17, bw - 3, 6);
            }
            goalTitle = UiKit.Label("Title", card, "", 19, new Color32(0xf2, 0xc1, 0x4e, 0xff), TextAnchor.MiddleLeft, FontStyle.Bold);
            goalTitle.rectTransform.At(12, 34, 306, 28);
            var hintBox = UiKit.Panel("Hint", card, UiKit.Parch).rectTransform;
            hintBox.At(12, 66, 306, 76);
            goalHint = UiKit.Label("T", hintBox, "", 13, UiKit.Ink, TextAnchor.UpperLeft);
            goalHint.rectTransform.Fill(8, 6, 8, 4);
            UiKit.Label("Note", card, "임시 목표 · 튜토리얼 16단계는 이후 단계에서 채워요", 11, new Color32(0xa8, 0x91, 0x6b, 0xff))
                .rectTransform.At(12, 144, 306, 20);
        }

        private static int GoalIndex()
        {
            var pm = ProductionManager.Instance;
            var cm = CustomerManager.Instance;
            if (!HasBench(pm, JobType.Refine)) return 0;
            if (!HasBench(pm, JobType.Brew)) return 1;
            if (pm == null || !pm.AnyBuilt(FacilityRole.Display) || !pm.AnyBuilt(FacilityRole.Counter)) return 2;
            if (cm == null || cm.SalesCount == 0) return 3;
            if (cm.SatisfiedCount == 0) return 4;
            return Goals.Length;
        }

        private static bool HasBench(ProductionManager pm, JobType t)
        {
            if (pm == null) return false;
            foreach (var s in pm.OfRole(FacilityRole.Workbench))
                if (s.Def.WorkType == t && s.Facility.IsBuilt) return true;
            return false;
        }

        private void RefreshGoal()
        {
            int g = GoalIndex();
            for (int i = 0; i < goalBar.Length; i++)
                goalBar[i].color = i < g ? new Color32(0x5f, 0xbf, 0x6a, 0xff) : i == g ? UiKit.Gold : UiKit.WoodDark;
            if (g >= Goals.Length)
            {
                goalStep.text = "목표 완료";
                goalTitle.text = "임시 목표를 모두 마쳤어요";
                goalHint.text = "남은 주민도 만족시켜 보세요. [마을]에서 주민별 목표를 볼 수 있어요.";
                return;
            }
            goalStep.text = $"목표 {g + 1}/{Goals.Length}";
            goalTitle.text = Goals[g].title;
            goalHint.text = Goals[g].hint;
        }

        // ---- 메뉴 (톱니) ----
        private void BuildMenu(RectTransform root)
        {
            menu = UiKit.Backdrop("MenuBack", root, 0.55f, () => Show(false));
            var p = UiKit.Panel("Menu", menu.transform, UiKit.WoodLight, UiKit.Edge, 2f).rectTransform;
            p.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 20), new Vector2(420, 520));
            UiKit.Label("Title", p, "메뉴", 28, UiKit.Gold, TextAnchor.MiddleLeft, FontStyle.Bold).rectTransform.At(22, 16, 200, 40);
            UiKit.TextButtonAt("X", p, "✕", 18, UiKit.WoodDark, UiKit.Parch, () => Show(false), 358, 18, 40, 40);
            UiKit.Label("Sub", p, "열려 있는 동안 게임이 멈춰요 · Esc로 열고 닫아요", 13, UiKit.Muted).rectTransform.At(22, 56, 380, 22);

            float y = 88;
            Item(p, "계속하기", UiKit.Gold, UiKit.Ink, () => Show(false), ref y);
            Item(p, "저장", UiKit.WoodDark, UiKit.Parch, OpenSave, ref y);
            Item(p, "불러오기", UiKit.WoodDark, UiKit.Parch, OpenSave, ref y);
            Item(p, "설정", UiKit.WoodDark, UiKit.Parch, () => ShowHelp("설정은 아직 준비 중이에요 (소리·화면·키 설정 예정)."), ref y);
            Item(p, "조작법", UiKit.WoodDark, UiKit.Parch, () => ShowHelp(
                "WASD 카메라 이동 · Q/E 회전 · 휠 확대/축소\n클릭 직원·건물·벽 선택 · 빈 곳 클릭 닫기\n건설: R 회전 · 우클릭/Esc 취소 · 벽은 끌어서 연속\nSpace 일시정지 · Esc 창 닫기/메뉴"), ref y);
            restartButton = Item(p, "처음부터", UiKit.WoodDark, UiKit.Parch, () => Arm("restart"), ref y);
            quitButton = Item(p, "게임 종료", new Color32(0x5a, 0x1f, 0x1a, 0xff), UiKit.Parch, () => Arm("quit"), ref y);
            p.sizeDelta = new Vector2(420, y + 12);

            helpText = UiKit.Label("Help", menu.transform, "", 15, UiKit.Parch, TextAnchor.UpperLeft);
            helpText.supportRichText = true;
            var hb = UiKit.Panel("HelpBox", menu.transform, UiKit.WoodDark, UiKit.Edge, 1f).rectTransform;
            hb.Place(new Vector2(0.5f, 0.5f), new Vector2(0, 0.5f), new Vector2(228, 20), new Vector2(380, 180));
            helpText.rectTransform.SetParent(hb, false);
            helpText.rectTransform.Fill(14, 12, 14, 12);
            hb.gameObject.SetActive(false);
            menu.SetActive(false);
        }

        private static Button Item(RectTransform p, string label, Color fill, Color text, System.Action onClick, ref float y)
        {
            var b = UiKit.TextButtonAt(label, p, label, 18, fill, text, onClick, 22, y, 376, 48);
            y += 56;
            return b;
        }

        private void ShowHelp(string text)
        {
            helpText.text = text;
            helpText.transform.parent.gameObject.SetActive(true);
        }

        private void OpenSave()
        {
            Show(false);
            HudWindows.Toggle<SavePanelView>();
        }

        // 처음부터·게임 종료는 한 번 더 눌러야 실행된다.
        private void Arm(string what)
        {
            if (armed == what && Time.unscaledTime < armedUntil)
            {
                armed = null;
                if (what == "restart")
                {
                    Show(false);
                    Bankruptcy.Restart();
                }
                else
                {
#if UNITY_EDITOR
                    UnityEditor.EditorApplication.isPlaying = false;
#else
                    Application.Quit();
#endif
                }
                return;
            }
            armed = what;
            armedUntil = Time.unscaledTime + 3f;
            RefreshArm();
        }

        private void RefreshArm()
        {
            bool r = armed == "restart" && Time.unscaledTime < armedUntil;
            bool q = armed == "quit" && Time.unscaledTime < armedUntil;
            restartButton.GetComponentInChildren<Text>().text = r ? "한 번 더 누르면 처음부터 시작해요" : "처음부터";
            quitButton.GetComponentInChildren<Text>().text = q ? "한 번 더 누르면 게임을 끝내요" : "게임 종료";
        }

        public void Show(bool on)
        {
            if (menu == null || menu.activeSelf == on) return;
            var tm = TimeManager.Instance;
            if (on)
            {
                menu.transform.SetAsLastSibling();
                helpText.transform.parent.gameObject.SetActive(false);
                armed = null;
                RefreshArm();
                pausedByMenu = tm != null && tm.Speed != 0;
                if (pausedByMenu) tm.Pause();
            }
            else if (pausedByMenu && tm != null)
            {
                tm.Resume();
                pausedByMenu = false;
            }
            menu.SetActive(on);
        }

        private void Update()
        {
            if (armed != null && Time.unscaledTime >= armedUntil)
            {
                armed = null;
                RefreshArm();
            }

            // Esc: 건설 중이면 건설이 먼저 처리한다. 그 밖에는 열린 창 → 선택 → 메뉴 순서로.
            if (build == null) build = FindFirstObjectByType<BuildController>();
            bool buildActive = build != null && build.IsActive;
            var kb = Keyboard.current;
            if (kb != null && kb.escapeKey.wasPressedThisFrame)
            {
                if (!buildActive && !buildWasActive)
                {
                    var info = FindFirstObjectByType<InfoPanelView>();
                    if (HudWindows.CloseTop()) { }
                    else if (info != null && info.HasSelection) info.Clear();
                    else Show(true);
                }
            }
            buildWasActive = buildActive;

            timer -= Time.unscaledDeltaTime;
            if (timer > 0f) return;
            timer = 0.5f;
            RefreshGoal();
        }
    }
}
