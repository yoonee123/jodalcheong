using UnityEngine;

namespace Jodal.PressLab
{
    // S05 엘리베이터. 배경과 직원은 월드에서 그리고 공문은 RoomUI의 캔버스에서 그린다.
    public sealed partial class Day2D
    {
        const int EndingMargin = 160, EndingWidth = W + 2 * EndingMargin;
        const int LiftX = 35, LiftCenter = LiftX + 23, LobbyStand = 270;
        const float DoorOpenAt = 2.68f, DoorOpenFor = 0.48f;
        const float WalkAt = 3.42f, WalkEnd = 6.46f, WalkStep = 0.112f;
        const float DoorCloseAt = 6.63f, DoorCloseEnd = 7.17f;
        const float DarkAt = 7.28f, DarkFullAt = 7.68f, CabinAt = 7.81f, CabinClearAt = 8.25f;
        const int WorkerSize = WorkerSprite.Size, HeadHeight = 32, BoxTop = 29;
        const int StandCels = 5, WalkCels = 4, PassengerCel = StandCels + WalkCels;
        const float PassengerScale = 0.8f;
        static readonly Color32 EndingInk = C(0x1c1f27);
        static readonly Color32 LiftGold = C(0xf2c12e);
        static readonly RectInt LowerBody = new RectInt(0, HeadHeight, WorkerSize, WorkerSize - HeadHeight);
        static readonly RectInt Luggage = new RectInt(0, BoxTop, WorkerSize, WorkerSize - BoxTop);

        [SerializeField] Texture2D departureIdleArt, departureWalkArt, departureEmoteArt, boxArt;

        GameObject liftStage;
        PixelLayer liftLobby, liftDoors, liftCall, liftCabin, liftWorker, liftShadow, liftFade;
        DotSheet departureIdle, departureWalk, departureEmote, luggage;
        double departureStart;
        int doorGap = -1, workerCel = -1;
        bool departureReady;

        public event System.Action DepartureFinished;

        void ShowDeparture()
        {
            if (liftStage == null) BuildDeparture();
            departureStart = Time.unscaledTimeAsDouble;
            departureReady = false;
            liftStage.SetActive(true);
            DrawDeparture(0);
        }

        void BuildDeparture()
        {
            liftStage = new GameObject("Departure");
            var stage = liftStage.transform;
            stage.SetParent(transform, false);
            liftLobby = PixelLayer.Create("Elevator Lobby", stage, -EndingMargin, 0, EndingWidth, H, 0, material);
            PaintLiftLobby(liftLobby);
            liftLobby.Apply();
            liftDoors = PixelLayer.Create("Lobby Doors", stage, LiftX + 2, 64, 42, 68, 1, material);
            liftCall = PixelLayer.Create("Call Button Light", stage, 88, 91, 3, 4, 1, material);
            liftCall.R(88, 91, 3, 4, C(0xfbe58a));
            liftCall.Apply();

            // 위아래 한 줄을 더 그려 객실이 흔들려도 카메라에 빈 줄이 보이지 않게 한다.
            liftCabin = PixelLayer.Create("Elevator Cabin", stage, -EndingMargin, -1, EndingWidth, H + 2, 0, material);
            PaintLiftCabin(liftCabin);
            liftCabin.Apply();

            departureIdle = WorkerSprite.Sheet(departureIdleArt, 1);
            departureWalk = WorkerSprite.Sheet(departureWalkArt, WorkerSprite.WalkCels);
            departureEmote = WorkerSprite.Sheet(departureEmoteArt, WorkerEmote.Count);
            luggage = WorkerSprite.Sheet(boxArt, 1);
            liftWorker = PixelLayer.Create("Worker with Box", stage, 0, 0, WorkerSize, WorkerSize, 3, material);
            liftShadow = PixelLayer.Create("Departure Shadow", stage, 0, 0, 16, 2, 2, material);
            liftShadow.R(0, 0, 16, 2, C(0x1c1f27, 0.4f));
            liftShadow.Apply();

            liftFade = PixelLayer.Create("Departure Fade", stage, 0, 0, 1, 1, 4, material);
            liftFade.R(0, 0, 1, 1, C(0x11141a));
            liftFade.Apply();
            liftFade.transform.localPosition = new Vector3(-EndingMargin, H, 0);
            liftFade.transform.localScale = new Vector3(EndingWidth, H, 1);
        }

        void DrawDeparture(float t)
        {
            var inCabin = t >= CabinAt;
            liftLobby.Renderer.enabled = liftDoors.Renderer.enabled = !inCabin;
            liftCall.Renderer.enabled = t < 2.44f;
            liftCabin.Renderer.enabled = inCabin;
            float opacity;
            if (inCabin)
            {
                var ride = t - CabinAt;
                var dy = 0.4f * Mathf.Sin(ride / 0.065f) + 0.13f * Mathf.Sin(ride / 0.031f);
                liftCabin.transform.localPosition = new Vector3(-EndingMargin, H + 1 + Mathf.Round(dy), 0);
                PlaceDepartureWorker(PassengerCel, 32, FloorY - Mathf.Round(WorkerSize * PassengerScale), 1, PassengerScale);
                opacity = 1 - Ease((t - CabinAt) / (CabinClearAt - CabinAt));
            }
            else
            {
                var open = Ease((t - DoorOpenAt) / DoorOpenFor);
                var close = Ease((t - DoorCloseAt) / (DoorCloseEnd - DoorCloseAt));
                DrawLiftDoors(Mathf.FloorToInt(19 * open * (1 - close) + 0.5f));
                var walk = Mathf.Max(0, t - WalkAt);
                var center = Mathf.Lerp(LobbyStand, LiftCenter, walk / (WalkEnd - WalkAt));
                var threshold = Mathf.InverseLerp(LiftCenter + 20, LiftCenter, center);
                var bow = 3 * Ease((t - 0.46f) / 0.56f) + Ease((t - 1.78f) / 0.62f);
                var cel = walk > 0 ? StandCels + Mathf.FloorToInt(walk / WalkStep) % WalkCels : Mathf.FloorToInt(bow + 0.5f);
                var visible = 1 - Ease((threshold - 0.25f) / 0.75f);
                PlaceDepartureWorker(cel, center - WorkerSprite.FootX, FloorY - 46 - Mathf.Round(threshold * 4), visible, 1);
                opacity = Mathf.InverseLerp(DarkAt, DarkFullAt, t);
            }
            liftFade.Renderer.enabled = opacity > 0;
            liftFade.Renderer.color = new Color(1, 1, 1, opacity);
            if (t >= CabinClearAt && !departureReady)
            {
                departureReady = true;
                DepartureFinished?.Invoke();
            }
        }

        static float Ease(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t * (3 - 2 * t);
        }

        void PlaceDepartureWorker(int cel, float x, float y, float opacity, float scale)
        {
            liftWorker.Renderer.enabled = liftShadow.Renderer.enabled = opacity > 0;
            if (opacity <= 0) return;

            if (cel != workerCel)
            {
                workerCel = cel;
                PaintDepartureWorker(cel);
            }
            x = Mathf.Floor(x + 0.5f);
            liftWorker.transform.localPosition = new Vector3(x, H - y, 0);
            liftWorker.transform.localScale = new Vector3(scale, scale, 1);
            liftWorker.Renderer.color = liftShadow.Renderer.color = new Color(1, 1, 1, opacity);
            liftShadow.transform.localPosition = new Vector3(x + 16, H - FloorY, 0);
        }

        void PaintDepartureWorker(int cel)
        {
            liftWorker.Clear();
            if (cel == PassengerCel) liftWorker.Blit(departureIdle, 0, 0, 0);
            else if (cel >= StandCels) WorkerSprite.PaintCel(liftWorker, departureWalk ?? departureIdle, cel - StandCels + 2, 0, 0, true);
            else if (departureEmote != null)
            {
                liftWorker.Blit(departureIdle, 0, LowerBody, 0, HeadHeight);
                for (var y = 0; y < HeadHeight; y++)
                    for (var x = 0; x < WorkerSize; x++)
                    {
                        // 짐 상자 표정 칸의 땀 세 픽셀. 얼굴과 머리 윤곽은 보존한다.
                        if (x == 32 && y >= 19 && y <= 21) continue;
                        liftWorker.Put(x, y + cel, departureEmote.At(WorkerEmote.Box, x, y));
                    }
            }
            else liftWorker.Blit(departureIdle, 0, 0, 0);
            liftWorker.Blit(luggage, 0, Luggage, 0, BoxTop);
            liftWorker.Apply();
        }

        static void Frame(PixelLayer g, int x, int y, int w, int h, Color32 fill, Color32? edge = null)
        {
            g.R(x, y, w, h, edge ?? EndingInk);
            g.R(x + 1, y + 1, w - 2, h - 2, fill);
        }

        static void PaintEndingFloor(PixelLayer g, Color32 upper, Color32 lower)
        {
            g.R(-EndingMargin, FloorY, EndingWidth, H - FloorY, upper);
            g.R(-EndingMargin, 135, EndingWidth, 1, C(0xb7bac0));
            g.R(-EndingMargin, 153, EndingWidth, H + 1 - 153, lower);
            g.R(-EndingMargin, 152, EndingWidth, 1, C(0x5e6570));
            foreach (var x in new[] { -149, -108, -67, -25, 17, 59, 100, 141, 183, 225, 267, 308, 350, 391, 432, 474 })
            {
                g.R(x, 138, 1, 14, C(0x727a83));
                g.R(x - 5, 153, 1, H + 1 - 153, C(0x616976));
            }
        }

        static void PaintLiftLobby(PixelLayer g)
        {
            g.R(-EndingMargin, 0, EndingWidth, H, C(0xcfd1cf));
            g.R(-EndingMargin, 0, EndingWidth, 16, C(0x868d96));
            g.R(-EndingMargin, 15, EndingWidth, 3, C(0x5e6570));
            g.R(-EndingMargin, 101, EndingWidth, 33, C(0xaeb3b8));
            g.R(-EndingMargin, 100, EndingWidth, 1, C(0x868d96));
            g.R(-EndingMargin, 132, EndingWidth, 2, C(0x5e6570));
            PaintEndingFloor(g, C(0x868d96), C(0x7c838e));
            foreach (var x in new[] { 8, 102, 225, 314 })
            {
                g.R(x, 19, 1, 112, C(0xaeb3b8));
                g.R(x + 1, 19, 1, 112, C(0xe6e4dc));
            }
            foreach (var x in new[] { 27, 242 })
            {
                g.R(x, 18, 46, 4, C(0x868d96));
                g.R(x + 4, 21, 38, 2, C(0xf7f6f1));
            }
            Frame(g, LiftX - 4, 56, 54, 78, C(0x868d96), C(0x3a3f4a));
            g.R(LiftX - 2, 58, 50, 2, C(0xaeb3b8));
            Frame(g, LiftX, 62, 46, 70, C(0x5e6570));
            g.R(LiftX - 5, 131, 56, 3, C(0x5e6570));
            g.R(LiftX - 4, 132, 54, 1, C(0xcfd1cf));
            Frame(g, 86, 87, 7, 15, C(0x868d96), C(0x5e6570));

            // 철망 유리와 대기 의자
            Frame(g, 235, 43, 68, 41, C(0x889fa6), C(0x5e6570));
            g.R(237, 45, 64, 2, C(0xc0c8c7));
            g.R(237, 67, 64, 15, C(0xa1acaa));
            g.R(267, 44, 2, 38, C(0x5e6570));
            g.R(236, 69, 66, 1, C(0xcfd1cf));
            g.R(279, 51, 13, 1, C(0xb3c3c6));
            Frame(g, 240, 108, 66, 11, C(0xaeb3b8), C(0x5e6570));
            g.R(242, 110, 62, 1, C(0xcfd1cf));
            Frame(g, 237, 117, 72, 5, C(0x868d96), C(0x5e6570));
            g.R(242, 122, 3, 12, C(0x5e6570));
            g.R(301, 122, 3, 12, C(0x5e6570));
            g.R(238, FloorY, 70, 1, C(0x3a3f4a, 0.4f));
            g.R(-EndingMargin, 0, EndingWidth, H, C(0x1c1f27, 36f / 255f));
            g.R(88, 91, 3, 4, C(0x3a3f4a));

            Frame(g, LiftX + 11, 43, 24, 12, C(0x28343a));
            g.R(LiftX + 22, 47, 3, 1, LiftGold);
            g.R(LiftX + 22, 48, 1, 1, LiftGold);
            g.R(LiftX + 22, 49, 3, 1, LiftGold);
            g.R(LiftX + 24, 50, 1, 1, LiftGold);
            g.R(LiftX + 22, 51, 3, 1, LiftGold);
        }

        void DrawLiftDoors(int gap)
        {
            if (gap == doorGap) return;
            doorGap = gap;
            var g = liftDoors;
            g.R(LiftX + 2, 64, 42, 68, C(0x3a3f4a));
            g.R(LiftX + 4, 67, 38, 59, C(0x656f74));
            g.R(LiftX + 4, 67, 38, 2, C(0xb0b4a5));
            g.R(LiftX + 4, 123, 38, 8, C(0x8a908b));
            g.R(LiftX + 4, 130, 38, 1, C(0xcfd1cf));
            g.R(LiftX + 2, 64, 21 - gap, 67, C(0xaeb3b8));
            g.R(LiftCenter + gap, 64, 21 - gap, 67, C(0x9ba5ad));
            g.R(LiftCenter - gap - 1, 64, 1, 67, C(0xcfd1cf));
            g.R(LiftCenter + gap, 64, 1, 67, C(0x5e6570));
            g.R(LiftX + 3, 66, 1, 63, C(0xc7cbca));
            g.R(LiftX + 42, 66, 1, 63, C(0x8a959b));
            g.Apply();
        }

        static void PaintLiftCabin(PixelLayer g)
        {
            g.R(-EndingMargin, -1, EndingWidth, H + 2, C(0xaeb3b8));
            g.R(-EndingMargin, -1, EndingWidth, 33, C(0x5e6570));
            g.R(-EndingMargin, 31, EndingWidth, 3, C(0x3a3f4a));
            g.R(16, 34, 288, 98, C(0xaeb3b8));
            g.R(16, 44, 288, 15, C(0xc1c5c3));
            g.R(16, 82, 288, 50, C(0x929da4));
            g.R(16, 82, 288, 2, C(0xaeb3b8));
            g.R(-EndingMargin, 23, EndingMargin + 17, 111, C(0x77848d));
            g.R(16, 23, 2, 111, C(0x5e6570));
            g.R(19, 34, 2, 97, C(0xcfd1cf));
            g.R(304, 23, EndingMargin + 16, 111, C(0x77848d));
            g.R(302, 34, 2, 97, C(0xcfd1cf));
            foreach (var x in new[] { 26, 93, 178, 225 })
            {
                g.R(x, 34, 1, 97, C(0x868d96));
                g.R(x + 1, 34, 1, 97, C(0xcfd1cf));
            }
            foreach (var x in new[] { 26, 231 })
            {
                Frame(g, x, 12, 59, 9, C(0xe6e4dc), C(0x3a3f4a));
                g.R(x + 4, 15, 51, 2, C(0xf7f6f1));
                g.R(x + 3, 22, 53, 1, C(0xadb4b1));
            }
            g.R(-EndingMargin, 128, EndingWidth, 6, C(0x5e6570));
            g.R(-EndingMargin, 129, EndingWidth, 1, C(0xcfd1cf));
            PaintEndingFloor(g, C(0x7d8791), C(0x727b85));
            g.R(-EndingMargin, 135, EndingWidth, 1, C(0xcfd1cf));
            PaintCabinFixtures(g);
            g.R(-EndingMargin, -1, EndingWidth, H + 2, C(0x1c1f27, 32f / 255f));
        }

        static void PaintCabinFixtures(PixelLayer g)
        {
            Frame(g, 9, 113, 83, 6, C(0x868d96), C(0x5e6570));
            g.R(11, 114, 79, 1, C(0xe6e4dc));
            g.R(18, 118, 2, 5, C(0x3a3f4a));
            g.R(83, 118, 2, 5, C(0x3a3f4a));
            Frame(g, 301, 125, 19, 6, C(0x868d96), C(0x5e6570));
            g.R(302, 126, 18, 1, C(0xe6e4dc));
            g.R(313, 130, 2, 4, C(0x3a3f4a));

            Frame(g, 246, 62, 46, 71, C(0x5e6570), C(0x3a3f4a));
            g.R(249, 65, 40, 64, C(0x9ba5ad));
            g.R(250, 67, 17, 61, C(0xaeb3b8));
            g.R(271, 67, 17, 61, C(0xa6b0b5));
            g.R(252, 68, 1, 59, C(0xcfd1cf));
            g.R(273, 68, 1, 59, C(0xcfd1cf));
            g.R(267, 65, 2, 64, C(0x5e6570));
            g.R(269, 65, 1, 64, C(0xe6e4dc));
            g.R(246, 129, 46, 2, C(0x3a3f4a));
            g.R(247, 131, 44, 2, C(0xcfd1cf));
            g.R(248, 133, 42, 2, C(0x5e6570));

            Frame(g, 301, 72, 16, 51, C(0xaeb3b8), C(0x5e6570));
            g.R(303, 74, 12, 1, C(0xcfd1cf));
            for (var y = 79; y < 115; y += 6)
            {
                Frame(g, 303, y, 4, 4, C(0x868d96), C(0x5e6570));
                Frame(g, 310, y, 4, 4, C(0x868d96), C(0x5e6570));
            }
            g.R(311, 104, 2, 2, LiftGold);
            g.R(307, 116, 3, 2, C(0x9c2f35));

            // 0.8배 아래 화살표의 줄을 이어서 칠한다 (전체 8×10도트).
            Frame(g, 255, 43, 29, 15, C(0x262d29));
            g.R(269, 45, 2, 4, LiftGold);
            g.R(266, 49, 8, 2, LiftGold);
            g.R(267, 51, 6, 1, LiftGold);
            g.R(268, 52, 4, 1, LiftGold);
            g.R(269, 53, 2, 2, LiftGold);
        }
    }
}
