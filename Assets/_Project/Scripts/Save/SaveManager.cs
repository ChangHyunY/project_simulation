namespace Yawha.Save
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.IO;
    using Newtonsoft.Json;
    using UnityEngine;
    using UnityEngine.SceneManagement;
    using Yawha.Building;
    using Yawha.Core;
    using Yawha.Customers;
    using Yawha.Production;
    using Yawha.Research;
    using Yawha.Staff;

    // 저장/불러오기 (기술 구성서 세이브): Newtonsoft JSON, 하루 시작 자동 저장 + 수동 저장 3칸.
    // 불러오기는 씬을 다시 연 뒤, 다른 시스템의 Start가 끝나고 이 컴포넌트의 Start에서 상태를 덮어쓴다.
    [DefaultExecutionOrder(1000)]
    public sealed class SaveManager : MonoBehaviour
    {
        public const string AutoSlot = "auto";
        public static readonly string[] Slots = { AutoSlot, "1", "2", "3" };

        [Tooltip("세이브의 시설 id를 찾을 목록 (벽·문 포함)")]
        [SerializeField] private List<FacilityDef> facilityDefs = new();
        [Tooltip("세이브의 아이템 id를 찾을 목록")]
        [SerializeField] private List<ItemDef> itemDefs = new();
        [SerializeField] private bool autoSave = true;

        private static SaveFile pending;
        private static string pendingSlot;

        public static SaveManager Instance { get; private set; }
        // 불러오는 중: 시작 보관함 같은 "새 게임 초기 상태"를 만들지 않는다.
        public static bool Loading => pending != null;

        public static string Folder => Path.Combine(Application.persistentDataPath, "saves");
        public static string PathOf(string slot) => Path.Combine(Folder, $"slot_{slot}.json");

        public event Action Changed;        // 칸 내용이 바뀌면 (저장·지우기)

        private static readonly JsonSerializerSettings Json = new()
        {
            Formatting = Formatting.Indented,
            NullValueHandling = NullValueHandling.Ignore,
        };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            pending = null;
            pendingSlot = null;
            Instance = null;
        }

        private void Awake() => Instance = this;

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void OnEnable()
        {
            if (TimeManager.Instance != null) TimeManager.Instance.OnDayStart += OnDayStart;
        }

        private void OnDisable()
        {
            if (TimeManager.Instance != null) TimeManager.Instance.OnDayStart -= OnDayStart;
        }

        private void Start()
        {
            if (pending == null) return;
            var data = pending;
            string slot = pendingSlot;
            try
            {
                Apply(data);
                ToastView($"{SlotName(slot)}을(를) 불러왔어요 · {data.meta.day + 1}일차 {data.meta.hour:00}:{data.meta.minute:00}");
            }
            catch (Exception e)
            {
                Debug.LogException(e, this);
                ToastView("불러오기 중 문제가 생겼어요. 콘솔을 확인해 주세요.");
            }
            finally
            {
                pending = null;
                pendingSlot = null;
            }
        }

        private void OnDayStart()
        {
            var tm = TimeManager.Instance;
            if (!autoSave || Loading || tm == null || tm.TotalMinutes == 0) return;
            var pay = FindFirstObjectByType<Bankruptcy>();
            if (pay != null && pay.Bankrupt) return;
            Save(AutoSlot, quiet: true);
        }

        public static string SlotName(string slot) => slot == AutoSlot ? "자동 저장" : $"칸 {slot}";

        // ── 칸 정보 ──
        public static bool Exists(string slot) => File.Exists(PathOf(slot));

        public static SaveMeta ReadMeta(string slot)
        {
            var f = ReadFile(slot, out _);
            return f?.meta;
        }

        private static SaveFile ReadFile(string slot, out string error)
        {
            error = null;
            string path = PathOf(slot);
            if (!File.Exists(path)) { error = "비어 있는 칸이에요."; return null; }
            try
            {
                var f = JsonConvert.DeserializeObject<SaveFile>(File.ReadAllText(path), Json);
                if (f == null) { error = "파일을 읽지 못했어요."; return null; }
                if (f.version > SaveFile.CurrentVersion) { error = "더 새 버전에서 만든 세이브예요."; return null; }
                Migrate(f);
                return f;
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[Save] {path} 읽기 실패: {e.Message}");
                error = "파일이 깨져서 읽지 못했어요.";
                return null;
            }
        }

        // 버전이 바뀌면 여기에 순서대로 고친다 (지금은 1뿐).
        private static void Migrate(SaveFile f)
        {
            f.version = SaveFile.CurrentVersion;
        }

        public bool Delete(string slot)
        {
            string path = PathOf(slot);
            if (!File.Exists(path)) return false;
            File.Delete(path);
            Changed?.Invoke();
            return true;
        }

        // ── 저장 ──
        public bool Save(string slot, bool quiet = false)
        {
            try
            {
                var data = Capture();
                Directory.CreateDirectory(Folder);
                string path = PathOf(slot), tmp = path + ".tmp";
                File.WriteAllText(tmp, JsonConvert.SerializeObject(data, Json));
                // 임시 파일에 다 쓴 뒤 바꿔 끼운다: 저장 중 꺼져도 예전 파일은 남는다.
                if (File.Exists(path)) File.Delete(path);
                File.Move(tmp, path);
                Changed?.Invoke();
                ToastView(quiet ? $"자동 저장했어요 · {data.meta.day + 1}일차" : $"{SlotName(slot)}에 저장했어요");
                return true;
            }
            catch (Exception e)
            {
                Debug.LogException(e, this);
                ToastView("저장하지 못했어요. 콘솔을 확인해 주세요.");
                return false;
            }
        }

        // ── 불러오기: 씬을 다시 열고 Start에서 적용 ──
        public static bool Load(string slot, out string error)
        {
            var f = ReadFile(slot, out error);
            if (f == null) return false;
            pending = f;
            pendingSlot = slot;
            if (Wallet.Instance != null) Wallet.Instance.ResetGold();
            if (TimeManager.Instance != null) TimeManager.Instance.ResetClock();
            JobBoard.BuildClaims.Clear();
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
            return true;
        }

        private static void ToastView(string text) => Yawha.UI.ToastView.Show(text);

        // ── 지금 상태 → 데이터 ──
        private SaveFile Capture()
        {
            var tm = TimeManager.Instance;
            var fm = FindFirstObjectByType<FacilityManager>();
            var pm = ProductionManager.Instance;
            var sm = StaffManager.Instance;
            var cm = CustomerManager.Instance;
            var rm = ResearchManager.Instance;
            var pay = FindFirstObjectByType<Bankruptcy>();
            var wallet = Wallet.Instance;
            var floor = FindFirstObjectByType<ShopFloor>();

            var d = new SaveFile
            {
                minutes = tm != null ? tm.TotalMinutes : 0,
                speed = tm != null ? tm.Speed : 1,
                gold = wallet != null ? wallet.Gold : 0,
                herbField = pm != null && pm.HerbFieldOpen,
                subsidyUsed = pay != null && pay.SubsidyUsed,
                negativeDays = pay != null ? pay.NegativeDays : 0,
            };

            if (fm != null)
            {
                foreach (var f in fm.All)
                {
                    if (f.Fixed || string.IsNullOrEmpty(f.Def.Id)) continue;    // 외벽은 ShopShell이 다시 만든다
                    var s = new FacilitySave
                    {
                        def = f.Def.Id,
                        edge = f.IsEdge,
                        built = f.IsBuilt,
                        free = f.Free,
                        progress = fm.ProgressMinutes(f),
                    };
                    if (f.IsEdge) { s.x = f.Edge.X; s.z = f.Edge.Z; s.axis = (int)f.Edge.Axis; }
                    else { s.x = f.Anchor.x; s.z = f.Anchor.y; s.rot = f.Rot; }
                    var st = pm != null ? pm.Get(f.Id) : null;
                    if (st != null)
                    {
                        Items(st.Stock, s.stock);
                        Items(st.Input, s.input);
                        Items(st.Output, s.output);
                        foreach (var o in st.Orders)
                            if (o.Recipe != null && !o.IsDone) s.orders.Add(new OrderSave { recipe = o.Recipe.Id, remaining = o.Remaining });
                    }
                    d.facilities.Add(s);
                }
            }

            if (sm != null)
            {
                foreach (var w in sm.Workers)
                {
                    var p = w.Hidden && floor != null ? floor.EntranceWorld + Vector3.back : w.transform.position;
                    var s = ToSave(w.Member);
                    s.x = p.x;
                    s.z = p.z;
                    d.staff.Add(s);
                }
                foreach (var m in sm.Applicants) d.applicants.Add(ToSave(m));
            }

            if (cm != null)
            {
                d.customers.sales = cm.SalesCount;
                d.customers.revenue = cm.Revenue;
                d.customers.nightOpen = cm.NightOpen;
                foreach (var r in cm.Roster)
                    d.customers.residents.Add(new ResidentSave { name = r.Name, satisfied = r.Satisfied, found = r.Found, visits = r.Visits });
            }

            if (rm != null)
            {
                d.research.done.AddRange(rm.DoneIds);
                d.research.paid.AddRange(rm.PaidIds);
                foreach (var kv in rm.ProgressMap) d.research.progress[kv.Key] = kv.Value;
                d.research.current = rm.Current != null ? rm.Current.Id : null;
            }

            d.meta = new SaveMeta
            {
                day = tm != null ? tm.Day : 0,
                hour = tm != null ? tm.Hour : 6,
                minute = tm != null ? tm.Minute : 0,
                gold = d.gold,
                staff = d.staff.Count,
                satisfied = cm != null ? cm.SatisfiedCount : 0,
                residents = cm != null ? cm.Roster.Count : 0,
                savedAt = DateTime.Now.ToString("s", CultureInfo.InvariantCulture),
            };
            return d;
        }

        private static void Items(Inventory inv, List<ItemSave> into)
        {
            foreach (var kv in inv.Items)
                if (kv.Key != null && kv.Value > 0 && !string.IsNullOrEmpty(kv.Key.Id))
                    into.Add(new ItemSave { item = kv.Key.Id, count = kv.Value });
        }

        // ── 데이터 → 지금 씬 ──
        private void Apply(SaveFile d)
        {
            var fm = FindFirstObjectByType<FacilityManager>();
            var pm = ProductionManager.Instance;
            var sm = StaffManager.Instance;
            var cm = CustomerManager.Instance;
            var rm = ResearchManager.Instance;
            var pay = FindFirstObjectByType<Bankruptcy>();

            var facilityById = new Dictionary<string, FacilityDef>();
            foreach (var f in facilityDefs) if (f != null && !string.IsNullOrEmpty(f.Id)) facilityById[f.Id] = f;
            var itemById = new Dictionary<string, ItemDef>();
            foreach (var i in itemDefs) if (i != null && !string.IsNullOrEmpty(i.Id)) itemById[i.Id] = i;
            if (pm != null) foreach (var i in pm.Items) if (i != null && !string.IsNullOrEmpty(i.Id)) itemById[i.Id] = i;
            var recipeById = new Dictionary<string, RecipeDef>();
            foreach (var f in facilityById.Values)
                foreach (var r in f.Recipes) if (r != null && !string.IsNullOrEmpty(r.Id)) recipeById[r.Id] = r;

            // 연구 먼저: 거치대 칸 수 같은 효과가 시설을 만들 때 쓰인다.
            if (rm != null) rm.Restore(d.research.done, d.research.paid, d.research.progress, d.research.current);

            int missing = 0;
            if (fm != null)
            {
                foreach (var s in d.facilities)
                {
                    if (!facilityById.TryGetValue(s.def ?? "", out var def)) { missing++; continue; }
                    var f = s.edge
                        ? fm.RestoreEdge(def, new EdgeId((EdgeAxis)s.axis, s.x, s.z), s.built, s.progress)
                        : fm.Restore(def, new Vector2Int(s.x, s.z), s.rot, s.built, s.progress, s.free);
                    if (f == null) { missing++; continue; }
                    var st = pm != null ? pm.Get(f.Id) : null;
                    if (st == null) continue;
                    Fill(st.Stock, s.stock, itemById);
                    Fill(st.Input, s.input, itemById);
                    Fill(st.Output, s.output, itemById);
                    foreach (var o in s.orders)
                        if (recipeById.TryGetValue(o.recipe ?? "", out var r)) st.SetOrder(r, o.remaining);
                }
            }
            if (missing > 0) Debug.LogWarning($"[Save] 가구 {missing}개를 되살리지 못했어요 (id가 목록에 없거나 자리가 막힘).", this);

            if (pm != null) pm.RestoreHerbField(d.herbField);
            if (pay != null) pay.Restore(d.subsidyUsed, d.negativeDays);

            if (cm != null)
            {
                var roster = cm.Roster;
                for (int i = 0; i < roster.Count && i < d.customers.residents.Count; i++)
                {
                    var src = d.customers.residents[i];
                    var r = roster[i];
                    if (src.name != r.Name) continue;     // 명단이 바뀌었으면 그 사람은 건너뛴다
                    r.Satisfied = src.satisfied;
                    r.Found = src.found;
                    r.Visits = src.visits;
                    r.InShop = false;
                }
                cm.Restore(d.customers.sales, d.customers.revenue, d.customers.nightOpen);
            }

            if (sm != null)
            {
                foreach (var s in d.staff) sm.Restore(FromSave(s, itemById), new Vector3(s.x, 0f, s.z));
                var apps = new List<StaffMember>();
                foreach (var s in d.applicants) apps.Add(FromSave(s, itemById));
                sm.RestoreApplicants(apps);
            }

            if (TimeManager.Instance != null) TimeManager.Instance.Restore(d.minutes, d.speed);
            if (Wallet.Instance != null) Wallet.Instance.SetGold(d.gold);
        }

        private static StaffSave ToSave(StaffMember m)
        {
            var s = new StaffSave
            {
                name = m.Name,
                color = ColorUtility.ToHtmlStringRGB(m.Color),
                jobs = new int[Jobs.Count],
                zones = new int[2],
                schedule = new int[24],
                hunger = m.Hunger,
                fatigue = m.Fatigue,
                stress = m.Stress,
                hungerOver = m.HungerOver,
                fatigueOver = m.FatigueOver,
                skills = new int[Jobs.Count],
                skillXp = new float[Jobs.Count],
                tool = m.Tool != null && !string.IsNullOrEmpty(m.Tool.Id) ? m.Tool.Id : null,
            };
            foreach (var t in m.Traits) s.traits.Add(t.Name);
            for (int i = 0; i < Jobs.Count; i++)
            {
                s.jobs[i] = m.GetPriority((JobType)i);
                s.skills[i] = m.GetSkill((JobType)i);
                s.skillXp[i] = m.GetSkillXp((JobType)i);
            }
            for (int i = 0; i < 2; i++) s.zones[i] = m.GetZonePriority((WorkZone)i);
            for (int h = 0; h < 24; h++) s.schedule[h] = (int)m.BlockAt(h);
            return s;
        }

        private static StaffMember FromSave(StaffSave s, Dictionary<string, ItemDef> itemById)
        {
            var traits = new List<Trait>();
            foreach (var n in s.traits) { var t = Trait.Get(n); if (t != null) traits.Add(t); }
            var color = ColorUtility.TryParseHtmlString("#" + s.color, out var c) ? c : Color.gray;
            var m = new StaffMember(s.name, traits, color);
            if (s.jobs != null) for (int i = 0; i < Jobs.Count && i < s.jobs.Length; i++) m.SetPriority((JobType)i, s.jobs[i]);
            if (s.zones != null) for (int i = 0; i < 2 && i < s.zones.Length; i++) m.SetZonePriority((WorkZone)i, s.zones[i]);
            if (s.schedule != null) for (int h = 0; h < 24 && h < s.schedule.Length; h++) m.SetBlock(h, (Block)s.schedule[h]);
            m.RestoreNeeds(s.hunger, s.fatigue, s.stress, s.hungerOver, s.fatigueOver);
            m.RestoreSkills(s.skills, s.skillXp);
            if (s.tool != null && itemById.TryGetValue(s.tool, out var tool)) m.Tool = tool;
            return m;
        }

        private static void Fill(Inventory inv, List<ItemSave> list, Dictionary<string, ItemDef> items)
        {
            foreach (var a in list)
                if (items.TryGetValue(a.item ?? "", out var item)) inv.Add(item, a.count);
        }
    }
}
