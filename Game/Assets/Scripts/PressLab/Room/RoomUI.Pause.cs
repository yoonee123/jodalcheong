using System;
using Jodal.PressLab.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Jodal.PressLab.Room
{
    // 일시정지 P05 (Screens P05, T-032 남은 것). 모양은 시안 Prototypes/screens/S01-P05-D0_title-tutorial.html 4판의 CSS: 펼침 창과 같은 문서 상자(폭 760, 높이는 내용에 맞춤,
    // 가운데)에 제목 패 "일시정지", 뒤는 어둡게. 메뉴 — 계속하기(노랑, 96, [Esc]) / 처음부터 · 소리 · 조작 안내(84 셋, 한 줄) / 끝내기(84, 한 줄 — 11/03 사용자, 웹 빌드에서는 숨김).
    // 처음부터를 누르면 같은 창 안이 확인으로 바뀐다("처음부터 할까요?" · 타이틀로(빨강) · 취소). 끝내기도 같다("게임을 끝낼까요?" · 끝내기(빨강) · 취소). 조작 안내를 누르면 메뉴 아래에 표가 펼쳐진다
    // (걷기 · 물건 · 닫기 / 칸 띠 "시험" / 압착 · 낙하 · 내열 — 압착 키보드 칸은 "없음", 10/30 사용자). 멈추는 것은 RoomGame 이 한다 (PauseState)
    public sealed partial class RoomUI
    {
        public enum PauseView { Closed, Menu, Confirm, QuitConfirm, Controls }

        static readonly string[] DownDots = { "#.......#", "##.....##", ".##...##.", "..##.##..", "...###...", "....#...." };

        public event Action PauseResumed, PauseRestarted;

        Doc pause;
        GameObject pauseMenu, pauseConfirm, pauseQuit, pauseHelp;
        Image pauseHelpButton, pauseHelpIcon;
        Sprite helpDown, helpUp;

        public PauseView Paused { get; private set; }

        void BuildPause()
        {
            var d = pause = NewDoc("P05 Pause", Layer.Pause, "일시정지", BoxW, BoxH, true, true);
            d.Head.gameObject.SetActive(false);     // 머리·아래 버튼 줄이 없다 (모두 가운데 칸)
            d.Foot.gameObject.SetActive(false);
            helpDown = UiKit.DotSprite(DownDots, UiKit.PanelInk, UiKit.Paper, "Help Down");
            var up = (string[])DownDots.Clone();
            Array.Reverse(up);
            helpUp = UiKit.DotSprite(up, UiKit.PanelInk, UiKit.Paper, "Help Up");

            // 메뉴: 계속하기 / 처음부터 · 소리 · 조작 안내
            var menu = Block(d.Content, spacing: 16);
            pauseMenu = menu.gameObject;
            // 계속하기: 노랑 96, 글자 옆 작은 키 모양 [Esc] (터치 기기에서는 숨긴다)
            var resume = UiKit.Plate("Resume", menu, UiKit.Accent, 5, 0, raycast: true);
            UiKit.HardShadow(resume, 0, 7);
            UiKit.Size(resume, prefH: 96, minH: 96);
            UiKit.HStack(resume, 14, null, TextAnchor.MiddleCenter);
            UiKit.Text(resume, "계속하기", TextRole.BodyStrong, UiKit.AccentInk, TextAnchor.MiddleCenter).horizontalOverflow = HorizontalWrapMode.Overflow;
            KeyCap(resume, TextRole.Code, 46, 10, 3, out var esc).gameObject.SetActive(showKeys);
            esc.text = "Esc";
            Clickable(resume, () => PauseResumed?.Invoke());
            // 셋은 같은 폭 (최소 폭을 0 으로 묶는다 — 아이콘 버튼의 글자 폭이 나눔에 끼지 않게)
            var row = UiKit.Node("Row", menu);
            UiKit.HStack(row, 14).childForceExpandWidth = true;
            FootButton(row, () => ShowPause(PauseView.Confirm), out var restart).text = "처음부터";
            UiKit.Size(restart, prefW: 0, prefH: 84, flexW: 1, minW: 0, minH: 84);
            Clickable(IconButton(row, 84, false, out pauseSound, out pauseSoundIcon), () => SoundToggled?.Invoke());
            pauseHelpButton = IconButton(row, 84, true, out var help, out pauseHelpIcon);
            help.text = "조작 안내";
            pauseHelpIcon.sprite = helpDown;
            Clickable(pauseHelpButton, () => ShowPause(Paused == PauseView.Controls ? PauseView.Menu : PauseView.Controls));
            // 끝내기: 처음부터처럼 확인을 한 번 받는다 (웹 빌드에서는 숨긴다)
            FootButton(menu, () => ShowPause(PauseView.QuitConfirm), out var quit).text = "끝내기";
            UiKit.Size(quit, prefH: 84, minH: 84);
            quit.gameObject.SetActive(Quittable);

            // 처음부터 · 끝내기 확인 (같은 창 안)
            pauseConfirm = PauseAsk(d, "Confirm", "처음부터 할까요?", "타이틀로 돌아가요. 지금까지 한 일은 남지 않아요.", "타이틀로", () => PauseRestarted?.Invoke());
            pauseQuit = PauseAsk(d, "Quit", "게임을 끝낼까요?", "진행은 남지 않아요.", "끝내기", () => QuitPressed?.Invoke());

            // 조작 안내 (0일차 연수에서 배운 조작을 다시 본다)
            var helpBox = UiKit.Node("Controls", d.Content);
            UiKit.VStack(helpBox, 16);
            pauseHelp = helpBox.gameObject;
            Secbar(helpBox, "조작 안내", out var small);
            small.text = "손가락 하나로 · 키보드는 보조";
            BuildControls(Block(helpBox, bottom: 4));

            SetSound(true);
            d.Root.SetActive(false);
        }

        // 같은 창 안의 확인 (시안 처음부터 확인): 칸 띠 질문 · 한 줄 설명 · 빨간 예 · 취소(메뉴로)
        GameObject PauseAsk(Doc d, string name, string question, string body, string yes, Action onYes)
        {
            var box = UiKit.Node(name, d.Content);
            UiKit.VStack(box, 16);
            Secbar(box, question, out _);
            var cb = Block(box, spacing: 16, bottom: 4);
            UiKit.Text(cb, body, TextRole.Body, UiKit.PaperInk);
            var yesNo = UiKit.Node("Row", cb);
            UiKit.HStack(yesNo, 14).childForceExpandWidth = true;
            var y = FootButton(yesNo, onYes, out var yesButton);
            y.text = yes;
            y.color = UiKit.Ink;
            ((Image)yesButton.targetGraphic).color = UiKit.Fail;
            UiKit.Size(yesButton, prefW: 0, prefH: 84, flexW: 1, minH: 84);
            FootButton(yesNo, () => ShowPause(PauseView.Menu), out var no).text = "취소";
            UiKit.Size(no, prefW: 0, prefH: 84, flexW: 1, minH: 84);
            return box.gameObject;
        }

        // 조작 안내 표 (시안 .ctl-table: 4px 테두리, 열 104 · 나머지 · 168, 칸 사이 점선, 머리는 이름 띠, 키는 작은 키 모양 46)
        static void BuildControls(Component parent)
        {
            var table = UiKit.Plate("Table", parent, UiKit.Paper, 4, 0);
            UiKit.VStack(table, 0, new RectOffset(4, 4, 4, 4));
            CtlRow(table, null, "", "손가락 · 마우스", null, true);
            CtlRow(table, false, "걷기", "바닥을 누르면 걸어가요", new[] { "A", "D" });
            CtlRow(table, false, "물건", "물건을 누르면 열어요", new[] { "E" });
            CtlRow(table, false, "닫기", "닫기 버튼", new[] { "Esc" });
            // 칸 띠 "시험" (시안 .tsec: 갈색 바탕 · 위 4px 선)
            UiKit.Line(table, UiKit.PaperInk, 4);
            var sec = UiKit.Box("Section", table, BoxEdge);
            UiKit.HStack(sec, 0, new RectOffset(14, 14, 6, 6), TextAnchor.MiddleLeft);
            UiKit.Text(sec, "시험", TextRole.Label, UiKit.Paper, TextAnchor.MiddleLeft);
            CtlRow(table, true, "압착", "핸들을 원 그리며 돌리기", null);
            CtlRow(table, false, "낙하", "누르고 있다가 띠에서 떼기", new[] { "Space" });
            CtlRow(table, false, "내열", "▲▼로 불꽃을 구역에 붙이기", new[] { "↑", "↓" });
        }

        // 표 한 줄: 이름 · 설명 · 키. first: 칸 띠 바로 아래 줄이라 위 점선이 없다 (null 은 머리 줄). keys 가 null 이면 키보드 칸 "없음"
        static void CtlRow(Component table, bool? first, string head, string desc, string[] keys, bool header = false)
        {
            if (first == false) UiKit.DottedLine(table, UiKit.Rule, 3);
            var row = UiKit.Node("Row", table);
            UiKit.HStack(row, 0, null, TextAnchor.MiddleLeft).childForceExpandHeight = true;
            var pad = header ? new RectOffset(14, 14, 3, 2) : new RectOffset(14, 14, 8, 9);
            var c1 = CtlCell(row, 104, pad);
            var c2 = CtlCell(row, -1, pad);
            var c3 = CtlCell(row, 168, pad);
            if (header)
            {
                UiKit.Text(c2, desc, TextRole.Tag, UiKit.PaperMuted);
                UiKit.Text(c3, "키보드", TextRole.Tag, UiKit.PaperMuted);
                return;
            }
            UiKit.Text(c1, head, TextRole.BodyStrong, UiKit.PaperInk);
            UiKit.Text(c2, desc, TextRole.Body, UiKit.PaperInk);
            if (keys == null)
            {
                UiKit.Text(c3, "없음", TextRole.Caption, UiKit.PaperMuted);
                return;
            }
            var ks = UiKit.Node("Keys", c3);
            UiKit.HStack(ks, 8, null, TextAnchor.MiddleLeft);
            foreach (var k in keys)
            {
                KeyCap(ks, TextRole.Code, 46, 10, 3, out var t);
                t.text = k;
            }
        }

        // 표 한 칸. width < 0 이면 남는 폭. 왼쪽 열이 아니면 왼쪽에 4px 세로 점선
        static RectTransform CtlCell(Component row, float width, RectOffset pad)
        {
            if (row.transform.childCount > 0) UiKit.DottedLineV(row, UiKit.Rule, 4);
            var cell = UiKit.Node("Cell", row);
            UiKit.HStack(cell, 0, pad, TextAnchor.MiddleLeft);
            if (width > 0) UiKit.Size(cell, prefW: width, minW: width);
            else UiKit.Size(cell, prefW: 0, flexW: 1);
            return cell;
        }

        // 일시정지 창을 그 상태로 (Closed 면 닫는다). 움직임 없이 바로 뜬다 — 멈춘 동안은 UiKit 움직임도 멈추기 때문이다 (PauseState)
        public void ShowPause(PauseView v)
        {
            Paused = v;
            if (v == PauseView.Closed)
            {
                pause.Root.SetActive(false);
                SetPausePressed(false);
                return;
            }
            pauseMenu.SetActive(v != PauseView.Confirm && v != PauseView.QuitConfirm);
            pauseConfirm.SetActive(v == PauseView.Confirm);
            pauseQuit.SetActive(v == PauseView.QuitConfirm);
            pauseHelp.SetActive(v == PauseView.Controls);
            pauseHelpButton.color = v == PauseView.Controls ? UiKit.Panel2 : UiKit.Panel;
            pauseHelpIcon.sprite = v == PauseView.Controls ? helpUp : helpDown;
            SetPausePressed(true);
            OpenDoc(pause, false, true);
        }
    }
}
