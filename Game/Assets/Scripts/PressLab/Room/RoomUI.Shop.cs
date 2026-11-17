using System;
using Jodal.PressLab.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Jodal.PressLab.Room
{
    // S04 상점 (Screens S04, 시안 S04). 장비 칸 넷(아이콘·이름·가격, 보유·준비 중 도장) → 칸을 고르면 아래 "고른 장비" 설명이 바뀌고,
    // 아래 고정 줄의 구입 버튼("구입 · ○원")을 눌러 산다 — 두 번 누르기 (사용자 피드백 1회차). 돈이 모자라면 알림 띠.
    // 낙하 시험대·내열 토치는 처음 열리는 상점부터 산다 — 사면 다음 묶음부터 그 실험실 장을 맡을 수 있다 (T-016·T-017·T-047). 가격·상태는 Career (GameDesign 3.7).
    // "준비 중" 칸 모양(GearState.Soon)은 앞으로 더할 장비를 위해 남겨 둔다.
    public sealed partial class RoomUI
    {
        static readonly string[] GearNames = { "시험 횟수 +1", "AI 분석기", "낙하 시험대", "내열 토치" };
        static readonly string[] GearEffects =
        {
            "하루 시험 횟수가 1회 늘어요. 여러 번 살 수 있어요.",
            "업체 서류에서 수상한 칸 하나를 노랗게 표시하고 이유를 붙여요.",
            "낙하실에서 낙하·충격 시험을 할 수 있어요. 안전모 같은 품목을 시험해요.",
            "내열실에서 내열·화재 시험을 할 수 있어요. 방화복 같은 품목을 시험해요.",
        };
        static readonly Color SoonFill = UiKit.Mix(UiKit.Rule, 0.45f, UiKit.Ledger.Paper);
        // 디자이너 11/14 확정 S04 (T-057): 고른 칸은 이름 · 가격 칸을 노랑으로 칠하고 6 위로, 다른 칸은 흐리게.
        // 그림의 흐림은 sRGB 55% — 선형 색 공간이라 같은 모습이 알파 약 0.77 (⚠ 즉석 조정 대상). 고른 칸 가격 글자 = AccentInk 75% · Accent
        const float SlotH = 255, SlotLift = 6, SlotDim = 0.6f;     // 흐림 0.77 → 0.6 (겹쳐 보기 1회차 — 그림보다 덜 흐렸다)
        static readonly Color ChosenPrice = UiKit.Mix(UiKit.AccentInk, 0.75f, UiKit.Accent);

        public event Action<Gear> GearPicked;   // 장비 칸을 골랐다
        public event Action GearBuy;            // 구입 버튼

        sealed class GearSlot
        {
            public Image Plate, Icon, Info;
            public Text Name, Price;
            public CanvasGroup Group;
            public GameObject Selected, Own, Soon;
        }

        Doc shop;
        Text shopKicker, shopRank, shopFee, shopName, shopLabName, shopEff, shopAlert, shopBuy, shopNext;
        Image shopLabTag, shopAlertFill, shopAlertRing;
        GameObject shopLock;
        Button shopBuyButton;
        readonly Text[] shopSpecs = new Text[2];
        readonly GearSlot[] gearSlots = new GearSlot[4];
        Sprite[] iconNormal, iconPoor, iconSoon;

        public Gear ShopSelected { get; private set; }

        // 장비 아이콘 (Gear 순서): 보통 · 돈 모자람 · 준비 중 (Day2D 가 그린다)
        public void SetGearIcons(Sprite[] normal, Sprite[] poor, Sprite[] soon)
        {
            iconNormal = normal;
            iconPoor = poor;
            iconSoon = soon;
        }

        void BuildShop()
        {
            var d = shop = NewDay("S04 Shop", "장비 상점");

            // 머리: 일차 · 직급과 점수 | 보유 수수료 (시안 .shop-who · .wallet). 왼쪽 윗줄은 판의 "보유 수수료" 줄에, 아랫줄은 판의 값 줄 아래 끝에 맞춘다
            // (디자이너 11/14 S04, T-057) — 왼쪽 칸을 판 높이로 늘이고 위 · 아래 여백을 판과 같게, 글자 모양 끝 차이(InkInset)만큼 더 띄운다
            var row = UiKit.Node("Row", d.Head);
            UiKit.HStack(row, 16, null, TextAnchor.LowerLeft).childForceExpandHeight = true;
            UiKit.Size(row).flexibleHeight = 0;     // 늘이기를 켠 묶음은 스스로 늘어남 1 을 내므로 0 으로 묶는다 — 머리 줄이 종이의 남는 높이를 가져가지 않게
            var who = UiKit.Node("Who", row);
            UiKit.Size(who).flexibleHeight = 0;     // 안의 늘어나는 빈칸이 머리 줄을 늘리지 않게 (종이의 남는 높이는 넘김 칸이 갖는다)
            var whoBottom = Mathf.Max(0, Mathf.RoundToInt(15 + UiKit.InkInset(TextRole.NumberLarge) - UiKit.InkInset(TextRole.Heading)));
            UiKit.VStack(who, 0, new RectOffset(0, 0, 15, whoBottom));
            shopKicker = UiKit.Text(who, "", TextRole.CaptionStrong, UiKit.PaperMuted);
            UiKit.Size(UiKit.Node("Gap", who)).flexibleHeight = 1;
            shopRank = UiKit.Text(who, "", TextRole.Heading, UiKit.PaperInk);
            UiKit.Spacer(row);
            var wallet = UiKit.Plate("Wallet", row, UiKit.Panel, 4, 3);     // 그림자 5 → 3 (디자이너 11/14 S04, T-057)
            UiKit.VStack(wallet, 4, new RectOffset(22, 22, 15, 15), TextAnchor.UpperRight).childForceExpandWidth = false;
            UiKit.Text(wallet, "보유 수수료", TextRole.CaptionStrong, UiKit.PanelMuted, TextAnchor.UpperRight);
            shopFee = UiKit.Text(wallet, "", TextRole.NumberLarge, UiKit.Accent, TextAnchor.UpperRight);

            Secbar(d.Content, "장비", out var tip);
            tip.text = "칸을 누르면 아래에 설명이 나와요";
            var sb = Block(d.Content, 28, 28, 14, 10);      // 고른 칸의 노란 고리(6px)와 6 올림 · 그림자가 칸 밖으로 나온다
            var grid = UiKit.Node("Slots", sb);
            UiKit.HStack(grid, 12, null, TextAnchor.UpperLeft).childForceExpandHeight = true;
            for (var i = 0; i < gearSlots.Length; i++) gearSlots[i] = BuildSlot(grid, (Gear)i);

            Secbar(d.Content, "고른 장비", out _);
            var det = Block(d.Content, bottom: 6, spacing: 8);
            var head = UiKit.Node("Head", det);
            UiKit.HStack(head, 14, null, TextAnchor.MiddleLeft);
            // 고른 장비 이름: 옅은 회색 테두리 상자 안의 Label (디자이너 11/14 S04 — 전에는 Heading 맨 글자, T-057)
            var nameBox = UiKit.Plate("Name", head, PolicyFill, 4, 0);
            UiKit.HStack(nameBox, 0, new RectOffset(20, 20, 9, 9), TextAnchor.MiddleCenter);
            shopName = UiKit.Text(nameBox, "", TextRole.Label, UiKit.PaperInk);
            shopName.horizontalOverflow = HorizontalWrapMode.Overflow;
            // 실험실 꼬리표 (시안 .lab-tag: 실험실 색 칸 + 작은 문 그림)
            shopLabTag = UiKit.Plate("Lab", head, Labs.Color[Labs.Drop], 4, 0);
            UiKit.HStack(shopLabTag, 8, new RectOffset(12, 16, 8, 8), TextAnchor.MiddleLeft);
            var door = Bordered("Door", shopLabTag, UiKit.Rule, UiKit.Ink, 3);
            UiKit.Size(door, prefW: 12, prefH: 19, minW: 12, minH: 19);
            shopLabName = UiKit.Text(shopLabTag, "", TextRole.Label, UiKit.Ink, TextAnchor.MiddleLeft);
            shopEff = UiKit.Text(det, "", TextRole.Body, UiKit.PaperInk);
            var specs = UiKit.Node("Specs", det);
            UiKit.VStack(specs, 2);
            for (var i = 0; i < shopSpecs.Length; i++) shopSpecs[i] = UiKit.Text(specs, "", TextRole.BodyStrong, UiKit.Pass);
            // 알림 띠 (시안 .alert: 모자람 빨강 · 보유 파랑 · 준비 중 주황, 4px 테두리와 글자가 같은 색)
            shopAlertFill = UiKit.Box("Alert", det, UiKit.Ledger.Paper);
            UiKit.HStack(shopAlertFill, 0, new RectOffset(20, 20, 12, 12));
            shopAlertRing = UiKit.Ring("Edge", shopAlertFill, UiKit.Fail, 4);
            shopAlertRing.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            UiKit.Stretch(shopAlertRing.rectTransform);
            shopAlert = UiKit.Text(shopAlertFill, "", TextRole.BodyStrong, UiKit.Fail);

            // 아래 고정 줄: 구입 · 다음 날
            // 안내 글은 아래 선 위에 (디자이너 11/14 S04, T-057 — 선은 NewDoc 이 Foot 맨 앞에 둔다)
            UiKit.Text(d.Foot, "사지 않고 넘어가도 돼요", TextRole.Caption, UiKit.PaperMuted).transform.SetAsFirstSibling();
            var buttons = UiKit.Node("Buttons", d.Foot);
            UiKit.HStack(buttons, 14);
            shopBuy = FootButton(buttons, () => GearBuy?.Invoke(), out shopBuyButton);
            UiKit.Size(shopBuyButton, prefW: 0, prefH: 84, flexW: 1, minH: 84);
            var colors = shopBuyButton.colors;
            colors.disabledColor = Color.white;     // 꺼진 모양은 ShowShop 이 직접 칠한다
            shopBuyButton.colors = colors;
            shopNext = FootButton(buttons, () => DayNext?.Invoke(), out var next);
            UiKit.Size(next, prefW: 0, prefH: 84, flexW: 1, minH: 84);
            shopLock = Lock(shopBuyButton);
            d.Root.SetActive(false);
        }

        // 장비 칸 (시안 .slot): 아이콘 칸(어두운 바탕 112) · 이름 · 가격. 고르면 테두리 바깥에 노란 고리
        GearSlot BuildSlot(Component parent, Gear g)
        {
            // 칸 자리(레이아웃) 안에 판을 꽉 채워 두고, 고르면 판만 6 위로 옮긴다 (레이아웃이 판 자리를 덮어쓰지 않게 한 겹)
            var slot = UiKit.Node("Slot", parent);
            UiKit.Size(slot, prefW: 0, flexW: 1, prefH: SlotH, minH: SlotH);
            var s = new GearSlot { Plate = UiKit.Plate("Plate", slot, UiKit.Ledger.Paper, 4, 0, raycast: true) };
            UiKit.Stretch(s.Plate.rectTransform);
            UiKit.HardShadow(s.Plate, 0, 3);
            UiKit.VStack(s.Plate, 0, new RectOffset(4, 4, 4, 4));
            s.Group = s.Plate.gameObject.AddComponent<CanvasGroup>();
            var b = s.Plate.gameObject.AddComponent<Button>();
            b.transition = Selectable.Transition.None;
            var nav = b.navigation;
            nav.mode = Navigation.Mode.None;
            b.navigation = nav;
            b.onClick.AddListener(() => Sfx.Play("ui.click"));
            b.onClick.AddListener(() => GearPicked?.Invoke(g));

            var tile = UiKit.Box("Tile", s.Plate, UiKit.Panel2);
            UiKit.Size(tile, prefH: 112, minH: 112);
            EdgeLine(tile, UiKit.Edge, 4, false, 0);
            s.Icon = UiKit.Box("Icon", tile, Color.white);
            UiKit.Anchor(s.Icon.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 2), new Vector2(112, 96));   // 도트 1 = 4px
            // 이름 · 가격은 아이콘 칸 아래 남는 칸의 상하 가운데 — 이름이 두 줄인 칸이 있으면 네 칸이 같이 높아진다
            var info = s.Info = UiKit.Box("Info", s.Plate, new Color(0, 0, 0, 0));
            UiKit.VStack(info, 6, new RectOffset(0, 0, 6, 8), TextAnchor.MiddleCenter);
            UiKit.Size(info).flexibleHeight = 1;
            s.Name = UiKit.Text(info, GearNames[(int)g], TextRole.Label, UiKit.PaperInk, TextAnchor.UpperCenter);      // 시안 .slot .nm (제목 글꼴)
            s.Price = UiKit.Text(info, "", TextRole.Number, UiKit.PaperMuted, TextAnchor.UpperCenter);     // 시안 .slot .pr

            // 고른 칸: 테두리 바로 바깥에 노란 고리 6 (틈 없음 — 디자이너 11/14 S04)
            var sel = UiKit.Ring("Selected", s.Plate, UiKit.Accent, 6);
            sel.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            var rt = UiKit.Stretch(sel.rectTransform);
            rt.offsetMin = new Vector2(-6, -6);
            rt.offsetMax = new Vector2(6, 6);
            s.Selected = sel.gameObject;
            s.Own = SlotStamp(s.Plate, "보유", UiKit.Mix(UiKit.Pass, 0.14f, UiKit.Ledger.Paper), UiKit.Pass, false);
            s.Soon = SlotStamp(s.Plate, "준비 중", UiKit.Warn, UiKit.AccentInk, true);
            return s;
        }

        // 칸 위의 도장 (시안 .stamp: 아이콘 칸 가운데, −10° 기울임). plate 면 검은 테두리 판(준비 중), 아니면 글자색 테두리(보유)
        static GameObject SlotStamp(Component parent, string text, Color fill, Color ink, bool plate)
        {
            var img = plate ? UiKit.Plate("Stamp", parent, fill, 4, 0) : UiKit.Box("Stamp", parent, fill);
            img.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            UiKit.Anchor(img.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 0.5f), new Vector2(0, -58), Vector2.zero);
            img.rectTransform.localRotation = Quaternion.Euler(0, 0, 10);
            UiKit.HStack(img, 0, new RectOffset(14, 14, 9, 9), TextAnchor.MiddleCenter);
            UiKit.FitBoth(img);
            if (!plate)
            {
                var ring = UiKit.Ring("Edge", img, ink, 4);
                ring.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
                UiKit.Stretch(ring.rectTransform);
            }
            UiKit.Text(img, text, TextRole.Label, ink, TextAnchor.MiddleCenter);
            img.gameObject.SetActive(false);
            return img.gameObject;
        }

        // 구입 버튼 글자 왼쪽의 자물쇠 (시안 .lock: 몸통 20×15 + 고리)
        static GameObject Lock(Button b)
        {
            var root = UiKit.Node("Lock", b);
            UiKit.Anchor(root, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-62, -6), new Vector2(20, 28));
            var body = UiKit.Box("Body", root, UiKit.PaperMuted);
            UiKit.Anchor(body.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), Vector2.zero, new Vector2(20, 15));
            var shackle = UiKit.Ring("Shackle", root, UiKit.PaperMuted, 4);
            UiKit.Anchor(shackle.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), Vector2.zero, new Vector2(14, 17));
            root.gameObject.SetActive(false);
            return root.gameObject;
        }

        // fresh: 처음 띄울 때 (창이 내려오고 맨 위로). 칸을 고르거나 살 때는 그대로 다시 채운다
        public void ShowShop(Career c, Gear pick, bool fresh)
        {
            ShopSelected = pick;
            shopKicker.text = $"{c.Day}일차 정산 뒤";
            shopRank.text = $"{c.Rank} {c.Score}점";
            shopFee.text = Rules.Won(c.Fee);
            shopNext.text = $"다음 날 · {c.Day + 1}일차 시작";     // 버튼 둘이 나란해 키 표시(Enter · Space)는 붙이지 않는다

            for (var i = 0; i < gearSlots.Length; i++)
            {
                var g = (Gear)i;
                var st = c.StateOf(g);
                var s = gearSlots[i];
                s.Icon.sprite = st == GearState.Soon ? iconSoon?[i] : st == GearState.Poor ? iconPoor?[i] : iconNormal?[i];
                s.Plate.color = st == GearState.Soon ? SoonFill : UiKit.Ledger.Paper;
                // 가격은 숫자, "준비 중"·"보유" 같은 한글 문구는 작은 글 역할 (Screens 7.1 — 숫자 역할에는 숫자·기호·단위만)
                var priced = st != GearState.Soon && st != GearState.Owned;
                UiKit.Apply(s.Price, priced ? TextRole.Number : TextRole.Caption);
                s.Price.text = !priced ? (st == GearState.Soon ? "준비 중" : "보유") : Rules.Won(c.PriceOf(g));
                var chosen = g == pick;
                s.Price.color = st == GearState.Poor ? UiKit.Fail : chosen ? ChosenPrice : UiKit.PaperMuted;
                s.Info.color = chosen ? UiKit.Accent : new Color(0, 0, 0, 0);
                s.Name.color = chosen ? UiKit.AccentInk : UiKit.PaperInk;
                s.Plate.rectTransform.anchoredPosition = new Vector2(0, chosen ? SlotLift : 0);
                s.Group.alpha = chosen ? 1 : SlotDim;
                s.Selected.SetActive(chosen);
                s.Own.SetActive(st == GearState.Owned);
                s.Soon.SetActive(st == GearState.Soon);
            }

            var state = c.StateOf(pick);
            var price = c.PriceOf(pick);
            shopName.text = GearNames[(int)pick];
            var lab = pick == Gear.Drop ? Labs.Drop : pick == Gear.Heat ? Labs.Heat : -1;
            shopLabTag.gameObject.SetActive(lab >= 0);
            if (lab >= 0)
            {
                shopLabTag.color = (Color)Labs.Color[lab];
                shopLabName.text = Labs.Names[lab];
            }
            shopEff.text = GearEffects[(int)pick];
            shopSpecs[0].text = "· " + (pick == Gear.Tests ? $"하루 시험 {c.TestsPerDay}회 → {c.TestsPerDay + 1}회"
                : pick == Gear.Ai ? $"하루 {Campaign.AiUsesPerDay}회 쓸 수 있어요" : $"{Labs.Names[lab]} 장비가 열려요");
            shopSpecs[1].text = "· " + (pick == Gear.Tests ? $"살 때마다 +{Rules.Won(Career.TestPriceStep)}"
                : pick == Gear.Ai ? "한 번 사면 매일 써요" : "한 번 사면 계속 써요");

            shopAlertFill.gameObject.SetActive(state != GearState.Buy);
            var tone = state == GearState.Poor ? UiKit.Fail : state == GearState.Owned ? UiKit.Pass : UiKit.Mix(UiKit.Warn, 0.7f, UiKit.PaperInk);
            shopAlertFill.color = state == GearState.Poor ? UiKit.Mix(UiKit.Fail, 0.1f, UiKit.Ledger.Paper)
                : state == GearState.Owned ? UiKit.Mix(UiKit.Pass, 0.09f, UiKit.Ledger.Paper) : UiKit.Mix(UiKit.Warn, 0.16f, UiKit.Ledger.Paper);
            shopAlertRing.color = tone;
            shopAlert.color = tone;
            shopAlert.text = state == GearState.Poor ? $"가격 {Rules.Won(price)} · 보유 수수료가 {Rules.Won(price - c.Fee)} 모자라요"
                : state == GearState.Owned ? "이미 들인 장비예요" : "준비 중 · 이 시험은 아직 만드는 중이에요";

            // 살 수 없으면 버튼이 눌린 채 회색 (시안 .sheet-btn:disabled)
            var can = state == GearState.Buy;
            shopBuyButton.interactable = can;
            var img = (Image)shopBuyButton.targetGraphic;
            img.color = can ? UiKit.Panel : UiKit.Rule;
            img.GetComponent<Shadow>().enabled = can;
            shopBuy.color = can ? UiKit.PanelInk : UiKit.PaperMuted;
            shopBuy.rectTransform.anchoredPosition = new Vector2(state == GearState.Poor ? 16 : 0, 0);
            shopLock.SetActive(state == GearState.Poor);
            shopBuy.text = state == GearState.Poor ? "구입" : state == GearState.Owned ? "보유 중" : state == GearState.Soon ? "준비 중"
                : $"구입 · {Rules.Won(price)}";
            OpenDay(shop, fresh, fresh);
        }
    }
}
