using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Jodal.PressLab.UI
{
    // 화면 가운데 덮개 한 장. 아침 브리핑·하루 정산·상점·엔딩·인사위원회가 같은 틀에 내용만 바꿔 쓴다.
    public sealed partial class LabUI
    {
        GameObject sheetRoot;
        RectTransform sheetCard, sheetBody, sheetFoot;
        CanvasGroup sheetGroup;
        Coroutine sheetRoutine;
        Action primaryAction;

        public bool SheetOpen => sheetRoot.activeSelf;

        void BuildSheet()
        {
            var dim = UiKit.Box("Sheet", frame, UiKit.Dim, raycast: true);
            UiKit.Stretch(dim.rectTransform);
            sheetRoot = dim.gameObject;
            sheetGroup = sheetRoot.AddComponent<CanvasGroup>();

            var card = UiKit.Plate("Card", dim, UiKit.Paper, UiKit.Border, 12);
            sheetCard = card.rectTransform;
            UiKit.Anchor(sheetCard, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(980, 0));
            UiKit.VStack(card, 22, new RectOffset(48, 48, 38, 42));
            UiKit.FitHeight(card);
            sheetBody = UiKit.Node("Body", card);
            UiKit.VStack(sheetBody, 14);
            sheetFoot = UiKit.Node("Foot", card);
            var h = UiKit.HStack(sheetFoot, 16, new RectOffset(0, 0, 6, 0));
            h.childForceExpandWidth = true;
            sheetRoot.SetActive(false);
        }

        public Sheet OpenSheet(float width = 980)
        {
            foreach (var parent in new[] { sheetBody, sheetFoot })
                for (var i = parent.childCount - 1; i >= 0; i--)
                {
                    var child = parent.GetChild(i).gameObject;
                    child.SetActive(false);
                    Destroy(child);
                }
            sheetCard.sizeDelta = new Vector2(width, 0);
            primaryAction = null;
            ReleaseHold();
            sheetRoot.SetActive(true);
            sheetRoot.transform.SetAsLastSibling();
            Restart(ref sheetRoutine, Tween(0.28f, t =>
            {
                var s = Steps(t, 4);
                sheetCard.anchoredPosition = new Vector2(0, 18 * (1 - s));
                sheetGroup.alpha = Mathf.Lerp(0.3f, 1, s);
            }));
            return new Sheet(this, sheetBody, sheetFoot);
        }

        // 내용을 다 채운 뒤 부른다 (높이 계산)
        public void LayoutSheet() => LayoutRebuilder.ForceRebuildLayoutImmediate(sheetCard);

        public void CloseSheet() => sheetRoot.SetActive(false);

        // 키보드 Enter: 덮개의 주 버튼
        public void PressPrimary() => primaryAction?.Invoke();

        internal void SetPrimary(Action a) => primaryAction = a;

        internal string KeyHint(string k) => Key(k);
    }

    public sealed class Sheet
    {
        static readonly Color Box = UiKit.Hex(0xdde3e8);
        readonly LabUI ui;
        readonly RectTransform body, foot;

        internal Sheet(LabUI ui, RectTransform body, RectTransform foot)
        {
            this.ui = ui;
            this.body = body;
            this.foot = foot;
        }

        public RectTransform Body => body;

        public Text Kicker(string text) => UiKit.Label(body, text, 22, UiKit.PaperMuted, mono: true);

        public Text Title(string text, Color color) => UiKit.Label(body, text, 54, color, bold: true);

        public Text Para(string text, int size = 26, Color? color = null, bool bold = false) =>
            UiKit.Label(body, text, size, color ?? UiKit.PaperInk, bold: bold);

        public void Rule(float thickness = 4) => UiKit.Line(body, UiKit.PaperInk, thickness);

        public void Bullets(params string[] lines)
        {
            foreach (var l in lines) UiKit.Label(body, "• " + l, 26, UiKit.PaperInk);
        }

        // 표 한 줄: 왼쪽 항목, 오른쪽 값
        public Text Row(string key, string value, bool strong = false, Color? color = null)
        {
            var row = UiKit.Node("Row", body);
            UiKit.HStack(row, 12, new RectOffset(0, 0, 2, 2), TextAnchor.UpperLeft);
            UiKit.Size(UiKit.Label(row, key, 26, UiKit.PaperMuted), prefW: 320, minW: 320);
            var v = UiKit.Label(row, value, strong ? 30 : 27, color ?? UiKit.PaperInk, TextAnchor.UpperRight, bold: strong, mono: true);
            UiKit.Size(v, flexW: 1, prefW: 0);
            return v;
        }

        // "조달청에서는" 정책 카드
        public void Policy(string label, string text)
        {
            var p = UiKit.Plate("Policy", body, Box, 4, 0);
            UiKit.VStack(p, 4, new RectOffset(22, 22, 14, 18));
            UiKit.Label(p, label, 20, UiKit.PaperMuted, bold: true);
            UiKit.Label(p, text, 24, UiKit.PaperInk);
        }

        // 가상 신문 헤드라인 한 줄 (사고 소식)
        public void News(string tag, string headline, string detail)
        {
            var p = UiKit.Plate("News", body, UiKit.Hex(0xf7f4ea), 4, 6);
            UiKit.VStack(p, 6, new RectOffset(24, 24, 14, 18));
            UiKit.Label(p, tag, 19, UiKit.PaperMuted, mono: true);
            UiKit.Label(p, headline, 30, UiKit.PaperInk, bold: true);
            if (!string.IsNullOrEmpty(detail)) UiKit.Label(p, detail, 23, UiKit.FailInk);
        }

        // 상점 한 줄: 이름·효과, 가격, 버튼
        public Button Item(string name, string desc, string price, string label, bool enabled, Action onClick)
        {
            var p = UiKit.Plate("Item", body, enabled ? UiKit.Paper : Box, 4, 0);
            UiKit.HStack(p, 18, new RectOffset(22, 18, 14, 14), TextAnchor.MiddleLeft);
            var text = UiKit.Node("Text", p);
            UiKit.VStack(text, 4);
            UiKit.Size(text, flexW: 1, prefW: 0);
            UiKit.Label(text, name, 30, UiKit.PaperInk, bold: true);
            UiKit.Label(text, desc, 22, UiKit.PaperMuted);
            var pr = UiKit.Label(p, price, 28, UiKit.PaperInk, TextAnchor.MiddleRight, mono: true);
            UiKit.Size(pr, prefW: 190, minW: 190);
            var b = UiKit.Button(p, label, 26, enabled ? UiKit.Accent : UiKit.Panel2, enabled ? UiKit.AccentInk : UiKit.PanelMuted, 80, out _);
            UiKit.Size(b, prefW: 200, minW: 200, prefH: 80, minH: 80);
            b.interactable = enabled;
            if (onClick != null) b.onClick.AddListener(() => onClick());
            return b;
        }

        // 아래쪽 버튼. primary 는 Enter 로도 누를 수 있다
        public Button AddButton(string label, Action onClick, bool primary = false)
        {
            var b = UiKit.Button(foot, label + (primary ? ui.KeyHint("Enter") : ""), 30,
                primary ? UiKit.Panel : UiKit.Paper, primary ? UiKit.PanelInk : UiKit.PaperInk, 96, out _);
            UiKit.Size(b, flexW: 1, prefH: 96, minH: 96);
            b.onClick.AddListener(() => onClick());
            if (primary) ui.SetPrimary(onClick);
            return b;
        }

        public void Done() => ui.LayoutSheet();
    }
}
