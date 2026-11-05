using UnityEngine;
using UnityEngine.InputSystem;

namespace Jodal.PressLab.Room
{
    // 처음 볼 때 나르미 안내 (11/04 사용자 3층 "고민이 생기게 되는 이유도 가이드가 있어야" · "긴급도 시작할때 가이드가" → 브레인 결정, GameDesign 3.12):
    // 1일차 첫 묶음이 열릴 때(고르기) · 긴급 장이 처음 섞인 묶음이 열릴 때(긴급) 한 판에 한 번씩.
    // 0일차 연수 대화창(RoomUI.Tutorial)과 나르미를 그대로 쓰되 넘기는 줄만이다 — 입력 배우기 · 입력 표시 · 가리킴 없음.
    // 누르기(대화창) · Enter · Space 로 다음 줄(글자가 다 안 나왔으면 먼저 다 보인다), 마지막 줄을 넘기거나 건너뛰기를 누르면 끝난다.
    // 안내 동안 P01 은 위로 올라가고(RoomUI.Guiding), 장 바꾸기 · 맡기 · 닫기는 막혀 대화창이 흔들린다 (RoomGame.Lets)
    public sealed class FirstGuide
    {
        public enum Topic { Pick, Urgent }

        // 문구 (브레인 초안 ⚠ — 다듬어도 된다, 한 번에 한두 줄). 고르기 ③ 은 "남은 시험 횟수를 보고"를 P01 에 보이는 것이 없어 하루 횟수로 바꿨다
        static readonly string[] PickLines =
        {
            "요청서가 세 장 왔어요. 오른쪽 탭으로 넘겨 보고 하나만 맡아요.",
            "입찰 현황을 봐요. 최저가가 너무 낮거나 실적 적은 업체가 많으면, 수수료가 높아도 함정이나 불량이 섞였을 수 있어요.",
            "그런 건 시험으로 확인해야 안전해요. 시험은 하루 횟수가 정해져 있으니, 어느 요청서에 쓸지 생각하며 골라요.",
        };

        static readonly string[] UrgentLines =
        {
            "긴급 요청서예요. 수수료가 1.5배예요.",
            "대신 시험하면 납기가 늦어 3점을 잃고, 시험 없이 넘겼다가 불량이면 다음 날 사고 벌점이 두 배예요.",
        };

        const float TypeRate = 40;      // 글자 흘림 (0일차와 같다)
        const float ShakeTime = 0.3f;

        readonly RoomGame game;
        string[] lines;
        int index;
        float typed, shake;

        public FirstGuide(RoomGame game) => this.game = game;

        public bool Active => lines != null;
        public string Text => Active ? lines[index] : null;     // 지금 줄 (자동 플레이 기록 · 확인용)
        bool Typing => typed < lines[index].Length;
        RoomUI Hud => game.Hud;

        public void Begin(Topic t)
        {
            lines = t == Topic.Pick ? PickLines : UrgentLines;
            index = 0;
            typed = 0;
            shake = 0;
            Hud.Guiding = true;
        }

        // 안내를 끝낸다 (마지막 줄 · 건너뛰기 · P01 이 닫혔을 때). P01 은 제자리로 돌아온다
        public void End()
        {
            if (!Active) return;
            lines = null;
            Hud.ShowDialog(false);
            Hud.Guiding = false;
            Hud.RefitRequest();
        }

        public void Nudge() => shake = ShakeTime;

        // 다음 줄 (글자가 다 안 나왔으면 먼저 다 보인다). 안내 중이 아니면 false
        public bool PressNext()
        {
            if (!Active) return false;
            if (Typing) { typed = lines[index].Length; return true; }
            if (index + 1 >= lines.Length) End();
            else { index++; typed = 0; }
            return true;
        }

        // 방의 키보드 (사무실이 자기 키보드보다 먼저 부른다): Enter · Space 를 넘기기에 썼으면 true
        public bool Keys()
        {
            if (!Active) return false;
            var kb = Keyboard.current;
            if (kb == null) return false;
            var next = kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame;
            return next && PressNext();
        }

        // 매 프레임 (RoomGame — 일시정지 중에는 부르지 않는다): 글자 흘림, 대화창 그리기
        public void Tick(float dt)
        {
            if (!Active) return;
            if (!Hud.RequestOpen) { End(); return; }
            shake = Mathf.Max(0, shake - dt);
            if (Typing) typed = Mathf.Min(lines[index].Length, typed + dt * TypeRate);
            Hud.ShowDialog(true);
            Hud.SetDialog(new RoomUI.DialogView
            {
                Text = lines[index],
                Typed = Mathf.FloorToInt(typed),
                More = !Typing,
                NarumiX = RoomUI.NarumiLab,     // 묶음 문서(왼쪽으로 130 옮긴 자리)와 겹치지 않게 왼쪽 끝 자리
                Pose = index == 0 ? Narumi2D.Pose.Wave : Narumi2D.Pose.Idle,
                Talking = Typing,
                Shake = shake,
            }, dt);
        }
    }
}
