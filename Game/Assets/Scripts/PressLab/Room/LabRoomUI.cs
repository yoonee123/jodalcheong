using System;
using System.Collections;
using Jodal.PressLab.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Jodal.PressLab.Room
{
    // 실험실 셋(R02 압착 · R03 낙하 · R04 내열)이 함께 쓰는 창: P02 클립보드, 시험 제어반(T01·T02·T03 — LabRoomUI.Console.cs), 시험 도장.
    // 공통 글자(일차·표시·말풍선)와 판정 창(P03)은 RoomUI 가 맡고, 이 창들은 RoomUI 의 겹침 순서(Slot)에 끼워 넣는다.
    // 제어반·도장은 아티팩트 "조달 압축시험실 2D" 를 옮긴 UiKit 과 2D 시험실 UI(LabUI)를 따른다.
    // P02 클립보드(업체 선정서)는 LabRoomUI.Clipboard.cs — 디자이너의 세로 클립보드에 업체마다 종이 한 장 + 색인 탭 (T-051 B 안).
    // 장비 사용 방법(손동작)은 스포일러라 뺐다 (10/30 사용자, 브레인 (다)안 — 지시서 6장).
    // 클립보드는 실험실마다 같은 서류다 (업체는 요청서마다 한 번 고르고, 다른 실험실 클립보드에도 같은 업체가 고정된다 — Screens R02~R04)
    [RequireComponent(typeof(RoomUI))]
    public sealed partial class LabRoomUI : MonoBehaviour
    {
        const float Margin = 40, ConsoleW = 620;
        static readonly Vector2 StampAt = new Vector2(396, 90);    // 프레스 가운데 (화면 가운데 기준, 방 도트 (226, 75))

        public event Action<int> PickVendor;
        public event Action ApprovePressed, ClosePressed, AiPressed, TestPressed;

        RoomUI hud;

        RectTransform stamp;
        CanvasGroup stampGroup;
        Image stampRing;
        Text stampWord, stampCap;

        Coroutine stampRoutine, consoleRoutine;

        void Awake()
        {
            hud = GetComponent<RoomUI>();
            hud.Build();
            BuildStamp();
            BuildConsoles();
            BuildClipboard();
        }

        string Key(string k) => hud.Key(k);

        // ---------- 시험 도장 (LabUI 와 같은 모양·움직임) ----------

        void BuildStamp()
        {
            stamp = UiKit.Node("Stamp", hud.Slot(RoomUI.Layer.Room));
            UiKit.Anchor(stamp, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), StampAt, new Vector2(460, 210));
            stampGroup = stamp.gameObject.AddComponent<CanvasGroup>();
            stampGroup.blocksRaycasts = false;
            stampGroup.interactable = false;

            var fill = UiKit.Box("Fill", stamp, new Color(UiKit.Paper.r, UiKit.Paper.g, UiKit.Paper.b, 0.78f));
            UiKit.Stretch(fill.rectTransform);
            stampRing = UiKit.Ring("Ring", stamp, UiKit.Pass, 14);
            UiKit.Stretch(stampRing.rectTransform);
            stampWord = UiKit.Text(stamp, "합격", TextRole.Hero, UiKit.Pass, TextAnchor.MiddleCenter);      // 시안 T01 .stamp-word (제목 글꼴 132)
            UiKit.Stretch(stampWord.rectTransform);
            stampWord.horizontalOverflow = HorizontalWrapMode.Overflow;

            var cap = UiKit.Plate("Caption", stamp, UiKit.Paper, 4, 0);
            UiKit.Anchor(cap.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 1), new Vector2(0, -16), Vector2.zero);
            UiKit.HStack(cap, 0, new RectOffset(18, 18, 7, 7));
            UiKit.FitBoth(cap);
            stampCap = UiKit.Text(cap, "", TextRole.Body, UiKit.PaperInk);       // "기준 … 도달" — 한글 문구라 본문 역할 (Screens 7.1, 시안 .stamp-cap 은 숫자 글꼴)
            stampCap.horizontalOverflow = HorizontalWrapMode.Overflow;          // 늘 한 줄 (줄 바꿈을 두면 도장이 찍히는 동안 한 줄·두 줄을 오가며 깜빡였다)
            stamp.gameObject.SetActive(false);
        }

        public void ShowStamp(bool pass, string caption)
        {
            var c = pass ? UiKit.Pass : UiKit.Fail;
            stampWord.text = pass ? "합격" : "불합격";
            stampWord.color = c;
            stampRing.color = c;
            stampCap.text = caption;
            stamp.sizeDelta = new Vector2(pass ? 440 : 600, 210);
            stamp.gameObject.SetActive(true);
            Restart(ref stampRoutine, StampRoutine());
        }

        IEnumerator StampRoutine()
        {
            // 크게 기울어져 나타나 줄어들며 찍힌다 (계단식, ArtDirection 3.4)
            yield return UiKit.Tween(0.24f, t =>
            {
                var s = UiKit.Steps(t, 5);
                stamp.localScale = Vector3.one * Mathf.Lerp(2.3f, 1, s);
                stamp.localRotation = Quaternion.Euler(0, 0, Mathf.Lerp(16, 8, s));
                stampGroup.alpha = s;
            });
            Sfx.Play("judge.stamp");      // 도장이 찍힘
            Haptics.Stamp();
            yield return UiKit.Wait(1.7f - 0.24f);
            yield return HideStampRoutine();
        }

        IEnumerator HideStampRoutine()
        {
            var a0 = stampGroup.alpha;
            yield return UiKit.Tween(0.3f, t =>
            {
                var s = UiKit.Steps(t, 3);
                stamp.localScale = Vector3.one * Mathf.Lerp(1, 0.92f, s);
                stampGroup.alpha = Mathf.Lerp(a0, 0, s);
            });
            stamp.gameObject.SetActive(false);
        }

        public void HideStamp()
        {
            if (stamp.gameObject.activeSelf) Restart(ref stampRoutine, HideStampRoutine());
        }

        // ---------- 공통 ----------

        // 창이 위(dir 1) 또는 아래(dir −1)에서 계단식으로 미끄러져 들어온다 (LabUI.ShowDock 과 같다)
        static IEnumerator SlideIn(RectTransform rt, CanvasGroup group, Vector2 home, int dir) => UiKit.Tween(0.24f, t =>
        {
            var s = UiKit.Steps(t, 4);
            rt.anchoredPosition = home + new Vector2(0, dir * 16 * (1 - s));
            group.alpha = Mathf.Lerp(0.4f, 1, s);
        });

        void Restart(ref Coroutine slot, IEnumerator routine)
        {
            if (slot != null) StopCoroutine(slot);
            slot = StartCoroutine(routine);
        }
    }
}
