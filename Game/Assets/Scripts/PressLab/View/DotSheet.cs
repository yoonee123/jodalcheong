using System.Collections.Generic;
using UnityEngine;

namespace Jodal.PressLab
{
    // 디자이너 도트 그림 한 장의 픽셀 (T-030). 같은 크기의 칸을 가로로 이어 붙인 시트(문 세 칸 · 팩스 네 칸 · 밸브 핸들 열두 칸 등)도 이것으로 읽는다.
    // 그림은 PixelLayer 에 그대로 찍는다 (PixelLayer.Blit) — 코드 도트(효과·바늘·직원 팔)와 같은 층에 섞어 그리기 위해서다.
    // 좌표는 PixelLayer 와 같게 왼쪽 위가 원점이고 아래로 +y 다. 그림 파일은 Read/Write 를 켜고 임포트한다 (Editor/ArtImport — 웹 빌드에서도 같다).
    public sealed class DotSheet
    {
        static readonly Dictionary<Texture2D, DotSheet> Cache = new Dictionary<Texture2D, DotSheet>();

        public readonly int W, H, Frames, FrameW;
        public readonly string Name;    // 그림 파일 이름 (직원 복장 구분 — WorkerSprite.TurnBase)
        readonly Color32[] px;      // 위 줄부터

        DotSheet(Texture2D tex, int frames)
        {
            Name = tex.name;
            W = tex.width;
            H = tex.height;
            Frames = Mathf.Max(1, frames);
            FrameW = W / Frames;
            var src = tex.GetPixels32();    // 아래 줄부터
            px = new Color32[src.Length];
            for (var y = 0; y < H; y++) System.Array.Copy(src, (H - 1 - y) * W, px, y * W, W);
        }

        DotSheet(string name, int w, int h, Color32[] topDown)
        {
            Name = name;
            W = FrameW = w;
            H = h;
            Frames = 1;
            px = topDown;
        }

        // 코드로 만든 한 칸 (위 줄부터 w×h). 디자이너 그림의 픽셀을 옮겨 만든 그림(직원 반쯤 돌기 바탕 — WorkerSprite.TurnBase)을 같은 방법으로 찍으려고 쓴다
        public static DotSheet FromPixels(string name, int w, int h, Color32[] topDown) => new DotSheet(name, w, h, topDown);

        // 그림이 없거나 Read/Write 가 꺼져 있으면 null (그 물건은 그리지 않고 콘솔에 한 번 알린다)
        public static DotSheet Of(Texture2D tex, int frames = 1)
        {
            if (tex == null) return null;
            if (Cache.TryGetValue(tex, out var s) && s.Frames == Mathf.Max(1, frames)) return s;
            if (!tex.isReadable)
            {
                Debug.LogError($"도트 그림을 읽을 수 없습니다 (Read/Write 꺼짐): {tex.name}. Tools > 조달 검수 > 아트: 임포트 설정 다시 맞추기");
                return null;
            }
            s = new DotSheet(tex, frames);
            Cache[tex] = s;
            return s;
        }

        // 칸 frame 의 (x, y). 밖이면 투명
        public Color32 At(int frame, int x, int y) =>
            x < 0 || y < 0 || x >= FrameW || y >= H ? default : px[y * W + frame * FrameW + x];
    }
}
