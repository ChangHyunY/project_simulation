namespace Yawha.UI
{
    using UnityEngine;
    using UnityEngine.EventSystems;
    using UnityEngine.UI;
    using Yawha.Staff;

    // 직원 카드 공용 조각: 직업·특성 줄(마우스를 올리면 효과), 숙련도 12칸 표, 얼굴.
    // 시작 직원 화면과 지원자 창이 같이 쓴다 (UI 화면 모음 jtCell / jtSkGrid).
    public static class StaffCardUi
    {
        public static readonly Color GoodText = new Color32(0x1f, 0x7a, 0x62, 0xff);
        public static readonly Color BadText = new Color32(0xa8, 0x32, 0x2a, 0xff);
        public static readonly Color JobBar = new Color32(0x2a, 0x9d, 0x84, 0xff);
        public static readonly Color SkillBar = new Color32(0xc9, 0x9a, 0x3a, 0xff);
        public static readonly Color EmptyBar = new Color32(0xd8, 0xc8, 0xa0, 0xff);

        // 몸통 + 머리
        public static void Face(RectTransform parent, Color body, float x, float y, float size)
        {
            var b = UiKit.Panel("Body", parent, body, UiKit.Ink, 2f).rectTransform;
            b.At(x + size * 0.27f, y + size * 0.48f, size * 0.46f, size * 0.5f);
            var h = UiKit.Round("Head", parent, new Color32(0xf0, 0xc9, 0xa0, 0xff), UiKit.Ink, 2f);
            h.rectTransform.At(x + size * 0.3f, y + size * 0.08f, size * 0.4f, size * 0.4f);
        }

        // 직업 / 특성 두 줄. 이름마다 마우스를 올리면 효과가 뜬다. 높이 약 46.
        public static void JobAndTraits(RectTransform parent, StaffMember m, float x, float y, float w, Color labelColor, Color textColor)
        {
            UiKit.Label("JobL", parent, "직업", 14, labelColor, TextAnchor.MiddleLeft, FontStyle.Bold).rectTransform.At(x, y, 40, 22);
            var job = m.JobTrait;
            var jobRow = Row(parent, "JobRow", x + 44, y, w - 44);
            if (job != null)
                Tag(jobRow, job.Name, textColor, $"<b>{job.Name}</b> · 직업\n{job.Effect}\n<size=12>{Jobs.Name(job.Job.Value)} 작업을 잘해요</size>");
            else
                Tag(jobRow, "없음", UiKit.InkSoft, null);

            UiKit.Label("TrL", parent, "특성", 14, labelColor, TextAnchor.MiddleLeft, FontStyle.Bold).rectTransform.At(x, y + 24, 40, 22);
            var trRow = Row(parent, "TraitRow", x + 44, y + 24, w - 44);
            int n = 0;
            foreach (var t in m.Traits)
            {
                if (t.IsJob) continue;
                if (n++ > 0) Tag(trRow, ",", textColor, null);
                Tag(trRow, t.Name, t.Good ? GoodText : BadText, $"<b>{t.Name}</b> · {(t.Good ? "좋은" : "나쁜")} 특성\n{t.Effect}");
            }
            if (n == 0) Tag(trRow, "없음", UiKit.InkSoft, null);
        }

        private static RectTransform Row(RectTransform parent, string name, float x, float y, float w)
        {
            var row = UiKit.Rect(name, parent).At(x, y, w, 22);
            var h = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.spacing = 4;
            h.childAlignment = TextAnchor.MiddleLeft;
            h.childControlWidth = h.childControlHeight = true;
            h.childForceExpandWidth = h.childForceExpandHeight = false;
            return row;
        }

        private static void Tag(RectTransform row, string text, Color color, string tip)
        {
            var t = UiKit.Label(text, row, text, 15, color, TextAnchor.MiddleLeft, FontStyle.Bold);
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            if (tip == null) return;
            t.raycastTarget = true;
            t.gameObject.AddComponent<HoverTip>().Text = tip;
        }

        // 숙련도: 합계 + 작업 12종 두 줄 표. 직업 작업은 초록. 높이 약 22 + 6줄 × 18.
        public static float SkillGrid(RectTransform parent, StaffMember m, float x, float y, float w, Color labelColor, Color textColor)
        {
            UiKit.Label("SkL", parent, "숙련도", 13, labelColor, TextAnchor.MiddleLeft, FontStyle.Bold).rectTransform.At(x, y, 80, 18);
            UiKit.Label("SkT", parent, $"{m.TotalSkill}점", 13, labelColor, TextAnchor.MiddleRight, FontStyle.Bold).rectTransform.At(x + w - 80, y, 80, 18);
            var main = m.JobTrait?.Job;
            float colW = (w - 12) / 2f;
            for (int i = 0; i < Jobs.Count; i++)
            {
                var t = (JobType)i;
                int v = m.GetSkill(t);
                float cx = x + (i % 2) * (colW + 12), cy = y + 22 + (i / 2) * 18;
                var name = UiKit.Label("N" + i, parent, Jobs.Name(t), 12, textColor, TextAnchor.MiddleLeft);
                name.rectTransform.At(cx, cy, 34, 16);
                if (v == 0) name.color = new Color(textColor.r, textColor.g, textColor.b, 0.45f);
                float cellW = (colW - 38) / 10f;
                for (int k = 0; k < Jobs.MaxSkill; k++)
                {
                    var c = k < v ? (main == t ? JobBar : SkillBar) : EmptyBar;
                    UiKit.Panel("C", parent, c).rectTransform.At(cx + 36 + k * cellW, cy + 4, cellW - 2, 8);
                }
            }
            return 22 + (Jobs.Count / 2) * 18;
        }
    }

    // 마우스를 올리면 HUD 맨 위에 작은 설명 상자를 띄운다.
    public sealed class HoverTip : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        public string Text;

        private static GameObject box;
        private static Text label;

        public void OnPointerEnter(PointerEventData e)
        {
            Ensure();
            label.text = Text;
            box.SetActive(true);
            box.transform.SetAsLastSibling();
            var canvas = GetComponentInParent<Canvas>().rootCanvas;
            var rt = (RectTransform)box.transform;
            var self = (RectTransform)transform;
            var corners = new Vector3[4];
            self.GetWorldCorners(corners);       // 0 왼쪽 아래
            RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)canvas.transform,
                RectTransformUtility.WorldToScreenPoint(null, corners[0]), null, out var local);
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = local + new Vector2(0f, -6f);
        }

        public void OnPointerExit(PointerEventData e)
        {
            if (box != null) box.SetActive(false);
        }

        private void OnDisable()
        {
            if (box != null) box.SetActive(false);
        }

        private static void Ensure()
        {
            if (box != null) return;
            var root = HudCanvas.Find().Root;
            var img = UiKit.Panel("HoverTip", root, UiKit.WoodDark, UiKit.Gold, 1f);
            img.raycastTarget = false;
            box = img.gameObject;
            ((RectTransform)box.transform).sizeDelta = new Vector2(260, 70);
            label = UiKit.Label("Text", box.transform, "", 14, UiKit.Light, TextAnchor.UpperLeft);
            label.supportRichText = true;
            label.rectTransform.Fill(10, 8, 10, 8);
            var fit = box.AddComponent<ContentSizeFitter>();
            fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var v = box.AddComponent<VerticalLayoutGroup>();
            v.padding = new RectOffset(10, 10, 8, 8);
            v.childControlWidth = v.childControlHeight = true;
            v.childForceExpandHeight = false;
        }
    }
}
