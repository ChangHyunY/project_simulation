namespace Yawha.World
{
    using System.Collections.Generic;
    using UnityEngine;
    using UnityEngine.SceneManagement;
    using Yawha.Building;
    using Yawha.Core;
    using Yawha.Customers;
    using Yawha.Production;
    using Yawha.UI;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
    using UnityEngine.InputSystem;
#endif

    // 월드 상황의 최소 트리거 (8단계 위기 이벤트 전 임시). 표시는 WorldMarkers.
    // - 상인: 7일마다(4일차, 11일차 …) 아침에 가게 입구 옆(지원자 근처)에 수레를 세우고 2일 뒤 떠난다. 거래 창은 이후 단계.
    // - 위기 지원 마차: 정복한 마을이 생겨야 오므로 지금은 시험 단축키로만 부른다.
    // - 밤 영업 중(밤에 손님을 받는 중)에는 한 시간마다 확률로 도둑(창고 물건 1개를 훔쳐 감)·취객(가게 안을 비틀거림)이 오고,
    //   밤마다 드물게 불(방화)이 난다. 도둑·취객·불은 표시를 누르면 쫓아내거나 끈다. 피해(불에 탄 가구 등)는 8단계에서.
    // 시험: 에디터/개발 빌드에서 Shift+F1 마차 · F2 상인 · F3 도둑 · F4 불 · F5 취객 (켜져 있으면 끄기).
    public sealed class WorldEvents : MonoBehaviour
    {
        [Header("한 시간마다 확률 (밤 영업 중)")]
        [SerializeField] private float thiefChance = 0.1f;
        [SerializeField] private float drunkChance = 0.08f;
        [SerializeField] private float fireChance = 0.02f;
        [Header("상인")]
        [SerializeField] private int merchantEvery = 7;
        [SerializeField] private int merchantFirstDay = 3;    // 0부터 센 날 (3 = 4일차)
        [SerializeField] private int merchantStayDays = 2;
        [Header("입구 기준 위치 (가게 바깥 = -Z, 오른쪽 = +X)")]
        [SerializeField] private Vector3 wagonOffset = new(3f, 0f, -2.6f);
        [SerializeField] private Vector3 merchantOffset = new(5.6f, 0f, -1.8f);

        private const float FireMinutes = 180f, DrunkMinutes = 120f, WagonMinutes = 2 * 24 * 60f;

        private ShopFloor floor;
        private Transform root;
        private Visitor thief, drunk;
        private Prop wagon, merchant;
        private Fire fire;
        private int merchantLeaveDay = -1;

        public static WorldEvents Instance { get; private set; }

        // 씬마다 하나 (가게 씬에만). 불러오기는 씬을 다시 읽으므로 그때마다 새로 만든다.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Hook()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            Ensure();
        }

        private static void OnSceneLoaded(Scene s, LoadSceneMode m) => Ensure();

        private static void Ensure()
        {
            if (FindFirstObjectByType<WorldEvents>() != null) return;
            if (FindFirstObjectByType<ShopFloor>() == null) return;
            new GameObject("WorldEvents").AddComponent<WorldEvents>();
        }

        private void Awake()
        {
            Instance = this;
            floor = FindFirstObjectByType<ShopFloor>();
            root = new GameObject("WorldVisitors").transform;
            root.SetParent(transform, false);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void OnEnable()
        {
            var tm = TimeManager.Instance;
            if (tm == null) return;
            tm.OnHour += OnHour;
            tm.OnDayStart += OnDayStart;
        }

        private void OnDisable()
        {
            var tm = TimeManager.Instance;
            if (tm == null) return;
            tm.OnHour -= OnHour;
            tm.OnDayStart -= OnDayStart;
        }

        private void OnDayStart()
        {
            var tm = TimeManager.Instance;
            int day = tm != null ? tm.Day : 0;
            if (merchant != null && day >= merchantLeaveDay) SetMerchant(false);
            if (merchant == null && merchantEvery > 0 && day >= merchantFirstDay && (day - merchantFirstDay) % merchantEvery == 0) SetMerchant(true);
        }

        private void OnHour(int hour)
        {
            var tm = TimeManager.Instance;
            var cm = CustomerManager.Instance;
            if (tm == null || !tm.IsNight || cm == null || !cm.AcceptingNow) return;
            if (thief == null && Random.value < thiefChance) SetThief(true);
            if (drunk == null && Random.value < drunkChance) SetDrunk(true);
            if (fire == null && Random.value < fireChance) SetFire(true);
        }

        private void Update()
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            var kb = Keyboard.current;
            if (kb != null && kb.shiftKey.isPressed)
            {
                if (kb.f1Key.wasPressedThisFrame) SetWagon(wagon == null);
                if (kb.f2Key.wasPressedThisFrame) SetMerchant(merchant == null);
                if (kb.f3Key.wasPressedThisFrame) SetThief(thief == null);
                if (kb.f4Key.wasPressedThisFrame) SetFire(fire == null);
                if (kb.f5Key.wasPressedThisFrame) SetDrunk(drunk == null);
            }
#endif
            var tm = TimeManager.Instance;
            if (tm == null || tm.Speed == 0) return;
            float dm = tm.DeltaMinutes;
            if (thief != null) TickThief();
            if (drunk != null) TickDrunk(dm);
            if (fire != null)
            {
                fire.minutes += dm;
                if (fire.facility.View == null || fire.minutes >= FireMinutes)
                {
                    if (fire.facility.View != null) ToastView.Show($"{fire.name}의 불이 저절로 꺼졌어요 · 피해는 위기 이벤트 단계에서 붙여요");
                    SetFire(false);
                }
            }
            if (wagon != null)
            {
                wagon.minutes += dm;
                if (wagon.minutes >= WagonMinutes)
                {
                    ToastView.Show("위기 지원 마차가 기한이 지나 떠났어요");
                    SetWagon(false);
                }
            }
        }

        // ── 공개: 시험·이후 위기 이벤트에서 부른다 ──

        public bool HasWagon => wagon != null;
        public bool HasMerchant => merchant != null;
        public bool HasThief => thief != null;
        public bool HasDrunk => drunk != null;
        public bool HasFire => fire != null;

        [ContextMenu("위기 지원 마차 부르기·보내기")]
        private void ToggleWagon() => SetWagon(wagon == null);
        [ContextMenu("상인 부르기·보내기")]
        private void ToggleMerchant() => SetMerchant(merchant == null);
        [ContextMenu("도둑 부르기·보내기")]
        private void ToggleThief() => SetThief(thief == null);
        [ContextMenu("불 내기·끄기")]
        private void ToggleFire() => SetFire(fire == null);
        [ContextMenu("취객 부르기·보내기")]
        private void ToggleDrunk() => SetDrunk(drunk == null);

        public void SetWagon(bool on)
        {
            if (on == (wagon != null)) return;
            if (!on) { wagon.Dispose(); wagon = null; return; }
            var go = WagonModel();
            go.transform.position = Outside(wagonOffset);
            wagon = new Prop(go, WorldMarkers.Instance.Add(MarkerKind.Wagon, go.transform, new Vector3(0, 1.9f, 0), new Vector3(0, -0.1f, -0.9f), "위기 지원 마차",
                () => ToastView.Show("위기 지원 마차 · 물약 싣기 창은 위기 이벤트 단계에서 열려요")));
            ToastView.Show("정복한 마을에서 위기 지원 마차가 왔어요 · 가게 입구 옆");
        }

        public void SetMerchant(bool on)
        {
            if (on == (merchant != null)) return;
            if (!on)
            {
                merchant.Dispose();
                merchant = null;
                ToastView.Show("떠돌이 상인이 떠났어요");
                return;
            }
            var go = MerchantModel();
            go.transform.position = Outside(merchantOffset);
            var tm = TimeManager.Instance;
            merchantLeaveDay = (tm != null ? tm.Day : 0) + merchantStayDays;
            merchant = new Prop(go, WorldMarkers.Instance.Add(MarkerKind.Merchant, go.transform, new Vector3(0, 1.8f, 0), new Vector3(0, -0.1f, -0.8f), "상인",
                () => ToastView.Show($"떠돌이 상인 · {merchantStayDays}일 머물러요 · 사고팔기 창은 다음 단계에서 열려요")));
            ToastView.Show("떠돌이 상인이 가게 입구 옆에 수레를 세웠어요");
        }

        public void SetThief(bool on)
        {
            if (on == (thief != null)) return;
            if (!on) { thief.Dispose(); thief = null; return; }
            thief = SpawnVisitor("Thief", new Color32(0x2a, 0x2a, 0x34, 0xff), MarkerKind.Thief, "도둑", () =>
            {
                if (thief == null || thief.leaving) return;
                ToastView.Show("도둑을 쫓아냈어요!");
                Leave(thief);
            });
            if (thief == null) return;
            var store = Storage();
            if (store == null || !thief.mover.SetDestination(store.StaffPoint)) Leave(thief);
            else thief.goal = store;
            ToastView.Show("수상한 사람이 가게에 들어왔어요 · 머리 위 표시를 눌러 쫓아내세요");
        }

        public void SetDrunk(bool on)
        {
            if (on == (drunk != null)) return;
            if (!on) { drunk.Dispose(); drunk = null; return; }
            drunk = SpawnVisitor("Drunk", new Color32(0x9a, 0x4a, 0x6a, 0xff), MarkerKind.Drunk, "취객", () =>
            {
                if (drunk == null || drunk.leaving) return;
                ToastView.Show("취객을 집으로 돌려보냈어요");
                Leave(drunk);
            });
            if (drunk == null) return;
            drunk.mover.speed = 1.3f;
            Wander(drunk);
            ToastView.Show("취객이 가게에 들어왔어요 · 손님이 불편해해요");
        }

        public void SetFire(bool on)
        {
            if (on == (fire != null)) return;
            if (!on)
            {
                WorldMarkers.Instance.Remove(fire.marker);
                if (fire.anchor != null) Destroy(fire.anchor.gameObject);
                fire = null;
                return;
            }
            var f = PickFacility();
            if (f == null) return;
            var anchor = new GameObject("FireAnchor").transform;
            anchor.SetParent(root, false);
            anchor.position = f.View.transform.position;
            fire = new Fire { facility = f, anchor = anchor, name = f.Def.DisplayName };
            fire.marker = WorldMarkers.Instance.Add(MarkerKind.Fire, anchor, new Vector3(0, 0.6f, 0), new Vector3(0, 0f, -0.9f), "불이 났어요", () =>
            {
                ToastView.Show($"{fire?.name}의 불을 껐어요");
                SetFire(false);
            });
            ToastView.Show($"{f.Def.DisplayName}에 불이 났어요! 불꽃을 눌러 끄세요");
        }

        // ── 방문자 (도둑·취객) ──

        private sealed class Visitor
        {
            public GameObject go;
            public Transform body;
            public GridMover mover;
            public WorldMarkers.Marker marker;
            public Station goal;
            public bool leaving;
            public float minutes, wait;

            public void Dispose()
            {
                if (WorldMarkers.Instance != null) WorldMarkers.Instance.Remove(marker);
                if (go != null) Object.Destroy(go);
            }
        }

        private sealed class Prop
        {
            public readonly GameObject go;
            public readonly WorldMarkers.Marker marker;
            public float minutes;

            public Prop(GameObject g, WorldMarkers.Marker m) { go = g; marker = m; }

            public void Dispose()
            {
                if (WorldMarkers.Instance != null) WorldMarkers.Instance.Remove(marker);
                if (go != null) Object.Destroy(go);
            }
        }

        private sealed class Fire
        {
            public PlacedFacility facility;
            public Transform anchor;
            public WorldMarkers.Marker marker;
            public string name;
            public float minutes;
        }

        private Visitor SpawnVisitor(string name, Color color, MarkerKind kind, string label, System.Action onClick)
        {
            var cm = CustomerManager.Instance;
            if (floor == null || cm == null) return null;
            var go = new GameObject(name);
            go.transform.SetParent(root, false);
            var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.name = "Body";
            Destroy(body.GetComponent<Collider>());     // 선택은 머리 위 표시로만
            body.transform.SetParent(go.transform, false);
            body.transform.localPosition = new Vector3(0, 0.8f, 0);
            body.transform.localScale = new Vector3(0.5f, 0.8f, 0.5f);
            body.GetComponent<Renderer>().material.color = color;
            var mover = go.AddComponent<GridMover>();
            mover.height = 0f;
            mover.speed = 2.4f;
            mover.Warp(Random.value < 0.5f ? cm.StreetWest : cm.StreetEast);
            var v = new Visitor { go = go, body = body.transform, mover = mover };
            v.marker = WorldMarkers.Instance.Add(kind, go.transform, new Vector3(0, 1.9f, 0), new Vector3(0, -0.05f, 0), label, onClick);
            return v;
        }

        private void Leave(Visitor v)
        {
            var cm = CustomerManager.Instance;
            v.leaving = true;
            v.goal = null;
            var to = cm != null ? (Random.value < 0.5f ? cm.StreetWest : cm.StreetEast) : v.go.transform.position;
            if (!v.mover.SetDestination(to)) v.mover.Warp(to);
        }

        private void TickThief()
        {
            var v = thief;
            if (v.go == null) { thief = null; return; }
            if (v.leaving)
            {
                if (!v.mover.Moving) SetThief(false);
                return;
            }
            if (v.mover.Moving) return;
            // 창고 앞에 닿으면 물건 하나를 훔쳐 나간다
            if (v.goal != null) Steal(v.goal);
            Leave(v);
        }

        private static void Steal(Station store)
        {
            var list = new List<ItemDef>();
            foreach (var kv in store.Stock.Items)
                if (kv.Key != null && store.Stock.Available(kv.Key) > 0) list.Add(kv.Key);
            if (list.Count == 0)
            {
                ToastView.Show("도둑이 빈 창고를 뒤지고 그냥 나갔어요");
                return;
            }
            var it = list[Random.Range(0, list.Count)];
            store.Stock.Remove(it, 1);
            ToastView.Show($"도둑이 {it.DisplayName} 1개를 훔쳐 갔어요!");
        }

        private void TickDrunk(float dm)
        {
            var v = drunk;
            if (v.go == null) { drunk = null; return; }
            // 비틀비틀 (몸만 좌우로 기운다)
            v.body.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(Time.time * Mathf.PI * 2f / 1.4f) * 9f);
            if (v.leaving)
            {
                if (!v.mover.Moving) SetDrunk(false);
                return;
            }
            v.minutes += dm;
            if (v.minutes >= DrunkMinutes)
            {
                ToastView.Show("취객이 비틀거리며 돌아갔어요");
                Leave(v);
                return;
            }
            if (v.mover.Moving) return;
            v.wait -= dm;
            if (v.wait <= 0f) Wander(v);
        }

        private void Wander(Visitor v)
        {
            v.wait = Random.Range(8f, 20f);
            var g = floor.Grid;
            for (int i = 0; i < 12; i++)
            {
                var c = new Vector2Int(Random.Range(0, g.Width), Random.Range(0, g.Depth));
                var p = g.CellToWorldCenter(c);
                if (GridNav.IsWalkable(p) && v.mover.SetDestination(p)) return;
            }
        }

        private static Station Storage()
        {
            var pm = ProductionManager.Instance;
            if (pm == null) return null;
            Station best = null;
            foreach (var s in pm.OfRole(FacilityRole.Storage))
                if (best == null || s.Stock.Total > best.Stock.Total) best = s;
            return best;
        }

        private static PlacedFacility PickFacility()
        {
            var fm = FindFirstObjectByType<FacilityManager>();
            if (fm == null) return null;
            var list = new List<PlacedFacility>();
            foreach (var f in fm.All)
                if (f.IsBuilt && !f.IsEdge && !f.Fixed && f.View != null) list.Add(f);
            return list.Count > 0 ? list[Random.Range(0, list.Count)] : null;
        }

        // 가게 입구 바깥 기준 위치
        private Vector3 Outside(Vector3 offset)
        {
            var p = floor != null ? floor.EntranceWorld : Vector3.zero;
            p.y = 0f;
            return p + offset;
        }

        // ── 기본 도형으로 만든 임시 모델 ──

        private GameObject Part(Transform parent, PrimitiveType type, Vector3 pos, Vector3 scale, Color color, Vector3? euler = null)
        {
            var g = GameObject.CreatePrimitive(type);
            Destroy(g.GetComponent<Collider>());
            g.transform.SetParent(parent, false);
            g.transform.localPosition = pos;
            g.transform.localScale = scale;
            if (euler.HasValue) g.transform.localRotation = Quaternion.Euler(euler.Value);
            g.GetComponent<Renderer>().material.color = color;
            return g;
        }

        private GameObject WagonModel()
        {
            var go = new GameObject("CrisisWagon");
            go.transform.SetParent(root, false);
            var t = go.transform;
            Color wood = new Color32(0x8a, 0x5a, 0x2b, 0xff), wheel = new Color32(0x5a, 0x3a, 0x22, 0xff);
            Part(t, PrimitiveType.Cube, new Vector3(0, 0.55f, 0), new Vector3(2.0f, 0.45f, 1.1f), wood);
            Part(t, PrimitiveType.Cylinder, new Vector3(0, 0.95f, 0), new Vector3(1.0f, 0.9f, 1.0f), new Color32(0xe9, 0xd9, 0xb4, 0xff), new Vector3(90, 0, 90));
            foreach (var x in new[] { -0.7f, 0.7f })
                foreach (var z in new[] { -0.6f, 0.6f })
                    Part(t, PrimitiveType.Cylinder, new Vector3(x, 0.32f, z), new Vector3(0.6f, 0.05f, 0.6f), wheel, new Vector3(90, 0, 0));
            Part(t, PrimitiveType.Cube, new Vector3(1.35f, 0.5f, 0), new Vector3(0.9f, 0.08f, 0.08f), wheel);
            return go;
        }

        private GameObject MerchantModel()
        {
            var go = new GameObject("MerchantCart");
            go.transform.SetParent(root, false);
            var t = go.transform;
            Color wood = new Color32(0xa0, 0x64, 0x3a, 0xff), wheel = new Color32(0x5a, 0x3a, 0x22, 0xff);
            Part(t, PrimitiveType.Cube, new Vector3(0, 0.6f, 0), new Vector3(1.6f, 0.6f, 0.9f), wood);
            Part(t, PrimitiveType.Cube, new Vector3(0, 1.45f, 0), new Vector3(1.8f, 0.08f, 1.1f), new Color32(0x2a, 0x9d, 0x84, 0xff), new Vector3(-8, 0, 0));
            foreach (var x in new[] { -0.75f, 0.75f })
                Part(t, PrimitiveType.Cube, new Vector3(x, 1.05f, 0.4f), new Vector3(0.06f, 0.8f, 0.06f), wood);
            foreach (var x in new[] { -0.55f, 0.55f })
                Part(t, PrimitiveType.Cylinder, new Vector3(x, 0.3f, -0.48f), new Vector3(0.5f, 0.05f, 0.5f), wheel, new Vector3(90, 0, 0));
            // 상인
            Part(t, PrimitiveType.Capsule, new Vector3(1.25f, 0.8f, -0.2f), new Vector3(0.45f, 0.8f, 0.45f), new Color32(0x4a, 0x6a, 0x2a, 0xff));
            Part(t, PrimitiveType.Sphere, new Vector3(1.25f, 1.75f, -0.2f), new Vector3(0.36f, 0.36f, 0.36f), new Color32(0xf0, 0xc9, 0xa0, 0xff));
            return go;
        }
    }
}
