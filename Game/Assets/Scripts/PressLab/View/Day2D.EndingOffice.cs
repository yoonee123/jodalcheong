using UnityEngine;

namespace Jodal.PressLab
{
    // S06 직급별 사무실. 시안의 privateOffice와 endingDesk를 320×180 도트로 그린다.
    public sealed partial class Day2D
    {
        static readonly Color32[] Walls = { C(0xd9d9d1), C(0xe4e4d9), C(0xe8e0ca), C(0xdfccad), C(0xc9d0cf) };
        static readonly Color32[] Ceilings = { C(0xb9bec0), C(0xc7caca), C(0xd1cbbb), C(0xb3a28b), C(0x748891) };
        static readonly Color32[] Skirtings = { C(0xa0a8ae), C(0xabb3b3), C(0xb6afa1), C(0x8a674f), C(0x71828a) };
        static readonly (int Offset, int Width, int Height)[] Skyline =
        {
            (0, 12, 1), (12, 9, 8), (21, 16, 4), (37, 8, 13), (45, 13, 7),
            (58, 7, 17), (65, 12, 7), (77, 16, 10), (93, 10, 3)
        };
        static readonly (int X, int Width)[] DirectorWindows = { (5, 89), (101, 118), (226, 89) };

        readonly struct OfficeView
        {
            public readonly Color32 Sky, Haze, Distant, Building, Lights, Frame, Edge, Sill;
            public readonly bool Blinds;

            public OfficeView(int sky, int haze, int distant, int building, int lights, int frame, int edge, int sill, bool blinds = false)
            {
                Sky = C(sky);
                Haze = C(haze);
                Distant = C(distant);
                Building = C(building);
                Lights = C(lights);
                Frame = C(frame);
                Edge = C(edge);
                Sill = C(sill);
                Blinds = blinds;
            }
        }

        static readonly OfficeView SmallOfficeView = new OfficeView(0xa9bfcb, 0xa3b8c0, 0x9bafb6, 0x8799a2, 0xb3bfbc, 0xaeb3b8, 0x656e78, 0xf0eee4, true);
        static readonly OfficeView BrightOfficeView = new OfficeView(0x91bcd0, 0xa7c6ce, 0x9bb8be, 0x829ba6, 0xb6c8c5, 0xa9afb2, 0x63707a, 0xeeeee3);
        static readonly OfficeView LoungeView = new OfficeView(0xc3b5a3, 0xd1bda3, 0xb9ada1, 0x9f9998, 0xd5c7ad, 0xb7a68e, 0x716659, 0xe8d6b6);
        static readonly OfficeView DirectorView = new OfficeView(0x88b3cf, 0xa6c3d0, 0x91adb8, 0x748e9d, 0xc0ceca, 0x83949a, 0x495c64, 0xcdd5cf);

        PixelLayer endingOffice;
        int drawnRank = -1;

        void ShowEndingOffice(int rank)
        {
            if (endingOffice == null)
                endingOffice = PixelLayer.Create("Ending Office", transform, -EndingMargin, 0, EndingWidth, H, 0, material);

            if (rank != drawnRank)
            {
                PaintPrivateOffice(endingOffice, rank);
                PaintEndingDesk(endingOffice, rank);
                endingOffice.Apply();
                drawnRank = rank;
            }
            endingOffice.Renderer.enabled = true;
        }

        static void PaintOfficeWindow(PixelLayer g, int x, int y, int w, int h, int panes, OfficeView view)
        {
            Frame(g, x, y, w, h, view.Frame, view.Edge);
            var left = x + 3;
            var top = y + 3;
            var width = w - 6;
            var height = h - 6;
            var horizon = top + Mathf.FloorToInt(height * 0.62f);
            g.R(left, top, width, height, view.Sky);
            g.R(left, top + Mathf.FloorToInt(height * 0.36f), width, Mathf.FloorToInt(height * 0.26f), view.Haze);
            g.R(left, horizon, width, top + height - horizon, view.Distant);

            // 높은 창에서는 도시 윤곽이 아래쪽에 모인다.
            foreach (var (offset, span, rise) in Skyline)
            {
                var start = width * offset / 103;
                var size = Mathf.Max(1, width * (offset + span) / 103 - start);
                var roof = horizon - (rise * height / 100) + Mathf.FloorToInt(height * 0.07f);
                g.R(left + start, roof, size, top + height - roof, view.Building);
                if (size >= 6)
                {
                    g.R(left + start + 2, roof + 4, size - 4, 1, view.Lights);
                    if (height > 65) g.R(left + start + 2, roof + 9, 2, 1, view.Lights);
                }
            }

            if (view.Blinds)
            {
                var length = Mathf.FloorToInt(height * 0.52f);
                g.R(left, top, width, length, view.Frame);
                for (var row = top + 2; row < top + length; row += 3)
                {
                    g.R(left, row, width, 1, C(0xcfd1cf));
                    g.R(left, row + 1, width, 1, C(0x868d96));
                }
                g.R(left + width - 5, top, 1, length + 7, C(0xe6e4dc));
                g.R(left + width - 6, top + length + 6, 3, 2, C(0xe6e4dc));
            }

            for (var pane = 1; pane < panes; pane++)
            {
                var mullion = left + width * pane / panes;
                g.R(mullion, top, 2, height, view.Edge);
                g.R(mullion + 2, top, 1, height, view.Frame);
            }
            if (height >= 75)
            {
                g.R(left, top + height - 17, width, 2, view.Edge);
                g.R(left, top + height - 15, width, 1, view.Frame);
            }
            g.R(x - 1, y + h, w + 2, 2, view.Sill);
            g.R(x, y + h + 2, w, 1, view.Edge);
        }

        static void PaintOfficePlant(PixelLayer g, int x, int y, bool large)
        {
            var height = large ? 26 : 13;
            var width = large ? 15 : 10;
            g.R(x + width / 2, y - height, 2, height, C(0x3f6644));
            g.R(x + width / 2 - 5, y - height + 4, 7, 4, C(0x54764b));
            g.R(x + width / 2 + 1, y - height + 9, 7, 4, C(0x3f6644));
            g.R(x + width / 2 - 2, y - height, 6, 4, C(0x7b9b64));
            if (large)
            {
                g.R(x + 1, y - 11, 7, 4, C(0x54764b));
                g.R(x + 7, y - 18, 8, 4, C(0x6d8d5f));
            }
            Frame(g, x, y, width, large ? 13 : 9, C(0xd6c6aa), C(0x746e61));
            g.R(x + 1, y + 2, width - 2, 1, C(0xeadbc1));
            g.R(x + width - 3, y + 3, 2, large ? 9 : 5, C(0xad9f89));
        }

        static void PaintOfficeFiles(PixelLayer g)
        {
            var wood = C(0x765541);
            var trim = C(0xab805a);
            var back = C(0x5b4c40);
            Frame(g, 9, 26, 76, 108, back, C(0x5b3a2c));
            g.R(10, 27, 73, 3, trim);
            foreach (var x in new[] { 10, 45, 81 })
            {
                g.R(x, 29, 3, 102, wood);
                g.R(x, 29, 1, 102, trim);
            }
            var folders = new[] { C(0xc4ad87), C(0x8b9d9e), C(0xd1c2a6), C(0x86928a), C(0xa28575), C(0xb7b5a0) };
            for (var row = 0; row < 3; row++)
            {
                var shelfY = 50 + 18 * row;
                for (var side = 0; side < 2; side++)
                {
                    var left = 15 + 35 * side;
                    for (var column = 0; column < 6; column++)
                    {
                        if ((row + side + column) % 7 == 3) continue;
                        var x = left + column * 5;
                        var h = 10 + (row + side + column) % 4;
                        g.R(x, shelfY - h, 4, h, folders[(column + 2 * row + side) % folders.Length]);
                        g.R(x + 1, shelfY - h + 3, 2, 2, C(0xe6e4dc));
                    }
                }
                g.R(11, shelfY, 71, 3, wood);
                g.R(12, shelfY, 69, 1, trim);
            }
            foreach (var x in new[] { 13, 49 })
            {
                Frame(g, x, 90, 31, 40, C(0x96704f), wood);
                g.R(x + 1, 91, 29, 1, trim);
                g.R(x + 23, 105, 4, 2, C(0xd5b77f));
            }
            g.R(9, 132, 76, 2, C(0x5b3a2c));
        }

        static void PaintOfficeLounge(PixelLayer g)
        {
            // 벽 램프와 낮은 소파는 직원 뒤로 보이는 응접 공간을 만든다.
            g.R(12, 46, 2, 62, C(0x725746));
            g.R(13, 47, 1, 61, C(0xad865e));
            g.R(4, 107, 18, 2, C(0x725746));
            Frame(g, 7, 34, 13, 13, C(0xd8bd8d), C(0x9c7d60));
            g.R(5, 44, 17, 3, C(0xa68162));
            g.R(7, 44, 13, 1, C(0xf4dcab));
            g.R(8, 48, 11, 2, C(0xead2a8));
            Frame(g, 25, 82, 62, 38, C(0x81644f), C(0x4f403b));
            g.R(27, 84, 58, 3, C(0xba9471));
            foreach (var x in new[] { 27, 55 })
            {
                Frame(g, x, 87, 28, 23, C(0x9a775d), C(0x745a4b));
                g.R(x + 1, 88, 26, 1, C(0xb68e6b));
            }
            Frame(g, 18, 106, 76, 21, C(0x805e4d), C(0x4f403b));
            g.R(20, 107, 72, 4, C(0xac8568));
            foreach (var x in new[] { 19, 85 })
            {
                Frame(g, x, 100, 8, 22, C(0x9e775d), C(0x4f403b));
                g.R(x + 2, 101, 5, 2, C(0xc09975));
            }
            g.R(27, 114, 58, 2, C(0xaa8064));
            g.R(27, 119, 58, 1, C(0x684d41));
            g.R(23, 127, 4, 7, C(0x4f403b));
            g.R(85, 127, 4, 7, C(0x4f403b));

            g.R(3, 123, 22, 3, C(0x5b3a2c));
            g.R(6, 126, 2, 8, C(0x5b3a2c));
            g.R(20, 126, 2, 8, C(0x5b3a2c));
            Frame(g, 9, 117, 8, 6, C(0xe6e4dc), C(0x796856));
            g.R(17, 118, 2, 3, C(0x796856));
        }

        static void PaintOfficeCarpet(PixelLayer g, int x, int y, int w, int h, Color32 border, Color32 field, Color32 trim)
        {
            Frame(g, x, y, w, h, field, border);
            g.R(x + 3, y + 3, w - 6, 1, trim);
            g.R(x + 3, y + h - 4, w - 6, 1, trim);
            g.R(x + 3, y + 3, 1, h - 6, trim);
            g.R(x + w - 4, y + 3, 1, h - 6, trim);
        }

        static void PaintPrivateOffice(PixelLayer g, int rank)
        {
            var wall = Walls[rank];
            var ceiling = Ceilings[rank];
            var skirting = Skirtings[rank];
            g.R(-EndingMargin, 0, EndingWidth, FloorY, wall);
            g.R(-EndingMargin, 0, EndingWidth, 13, ceiling);
            g.R(-EndingMargin, 13, EndingWidth, 3, C(0x929994));
            g.R(-EndingMargin, 101, EndingWidth, 31, skirting);
            g.R(-EndingMargin, 100, EndingWidth, 1, C(0xcfd1cf));
            g.R(-EndingMargin, 132, EndingWidth, 2, C(0x5e6570));
            PaintEndingFloor(g, C(0x868d96), C(0x777f89));

            if (rank == 0)
            {
                PaintOfficeWindow(g, 253, 33, 41, 46, 1, SmallOfficeView);
                Frame(g, 12, 48, 27, 20, C(0xc4c8c7), C(0x98a2aa));
                g.R(16, 52, 19, 2, C(0x607e9b));
                g.R(16, 58, 14, 1, C(0x868d96));
                g.R(16, 62, 17, 1, C(0x868d96));

                Frame(g, 8, 101, 24, 33, C(0xa0a8ae), C(0x616d77));
                g.R(9, 102, 22, 1, C(0xc0c6c7));
                foreach (var y in new[] { 105, 114, 123 })
                {
                    Frame(g, 10, y, 20, 8, C(0xa6afb2), C(0x78858d));
                    g.R(17, y + 3, 6, 1, C(0x5e6570));
                }
            }

            if (rank == 1)
            {
                PaintOfficeWindow(g, 226, 26, 81, 54, 2, BrightOfficeView);
                Frame(g, 13, 38, 43, 27, C(0xcfd1cf), C(0x8d775e));
                g.R(16, 41, 37, 21, C(0xa9bdc2));
                g.R(16, 54, 37, 8, C(0x889987));
                g.R(22, 50, 13, 5, C(0x8a9f90));
                g.R(38, 53, 13, 4, C(0x95a68a));
                g.R(16, 59, 37, 3, C(0x708778));

                Frame(g, 7, 106, 33, 28, C(0x987354), C(0x655447));
                g.R(8, 107, 31, 2, C(0xb9946c));
                foreach (var y in new[] { 111, 121 })
                {
                    Frame(g, 10, y, 27, 9, C(0xa4805c), C(0x785e4c));
                    g.R(20, y + 3, 7, 1, C(0x634838));
                }
                PaintOfficePlant(g, 17, 97, true);
            }

            if (rank == 2)
            {
                PaintOfficeWindow(g, 223, 22, 87, 64, 3, BrightOfficeView);
                PaintOfficeFiles(g);
            }

            if (rank == 3)
            {
                g.R(-EndingMargin, 96, EndingWidth, 4, C(0xa88660));
                g.R(-EndingMargin, 97, EndingWidth, 1, C(0xcdaa7c));
                foreach (var x in new[] { 3, 40, 77, 223, 260, 297 })
                {
                    Frame(g, x, 102, 33, 27, C(0x987458), C(0x765443));
                    g.R(x + 2, 103, 29, 1, C(0xb08a63));
                }
                PaintOfficeWindow(g, 224, 23, 89, 58, 2, LoungeView);
                PaintOfficeLounge(g);
                PaintOfficeCarpet(g, 4, 137, 93, 14, C(0x71615a), C(0x9b8270), C(0xb79b7c));
            }

            if (rank == 4)
            {
                foreach (var (x, w) in DirectorWindows)
                {
                    PaintOfficeWindow(g, x, 18, w, 101, w == 118 ? 3 : 2, DirectorView);
                }
                g.R(-EndingMargin, 121, EndingWidth, 11, C(0x667a81));
                g.R(-EndingMargin, 121, EndingWidth, 1, C(0xa6b2b1));
                g.R(-EndingMargin, 128, EndingWidth, 1, C(0x879b9f));
                g.R(-EndingMargin, 132, EndingWidth, 2, C(0x495c64));
                g.R(-EndingMargin, 13, EndingWidth, 2, C(0x4f636b));
                g.R(-EndingMargin, 15, EndingWidth, 1, C(0xa7b5b5));
                foreach (var x in new[] { 6, 68, 226, 289 })
                {
                    g.R(x, 8, 24, 2, C(0xe7e6d9));
                }
                PaintOfficePlant(g, 12, 121, true);
                PaintOfficeCarpet(g, 3, 137, 314, 22, C(0x4e6976), C(0x627f8c), C(0xa3b7b5));
            }
            else
            {
                foreach (var x in new[] { 37, 143, 248 })
                {
                    g.R(x, 13, 26, 3, C(0x868d96));
                    g.R(x + 2, 15, 22, 2, rank == 3 ? C(0xf3e1bc) : C(0xf7f6f1));
                }
            }
        }

        static void PaintDeskDisplay(PixelLayer g, int x, int y, int w, int h, bool upgraded)
        {
            var trim = upgraded ? C(0x868d96) : C(0xaeb3b8);
            Frame(g, x, y, w, h, C(0x3a3f4a));
            g.R(x + 1, y + 1, w - 2, h - 2, trim);
            g.R(x + 2, y + 2, w - 4, h - 4, C(0x263d59));
            g.R(x + 3, y + 3, w - 6, 2, upgraded ? C(0x5185ab) : C(0x476a8b));
            g.R(x + 4, y + 7, Mathf.Max(3, w - 12), 1, C(0x8cc4e8));
            g.R(x + 4, y + 10, Mathf.Max(3, w / 2 - 3), 1, C(0x6894b4));
            if (w >= 35)
            {
                g.R(x + w - 12, y + 8, 8, 7, C(0x324d69));
                g.R(x + w - 10, y + 11, 1, 2, C(0x8cc4e8));
                g.R(x + w - 8, y + 10, 1, 3, C(0x8cc4e8));
                g.R(x + w - 6, y + 9, 1, 4, C(0x8cc4e8));
            }
            g.R(x + w / 2 - 1, y + h, 3, 104 - y - h, C(0x5e6570));
            g.R(x + w / 2 - 4, 103, 9, 1, EndingInk);
        }

        static void PaintCoatRack(PixelLayer g)
        {
            g.R(305, 133, 13, 1, C(0x5e6570));
            g.R(309, 85, 2, 48, C(0x5b3a2c));
            g.R(310, 86, 1, 45, C(0x94603c));
            g.R(308, 82, 4, 3, C(0x5b3a2c));
            g.R(303, 88, 13, 1, C(0x5b3a2c));
            g.R(303, 89, 1, 2, C(0x5b3a2c));
            g.R(315, 89, 1, 2, C(0x5b3a2c));
            g.R(309, 89, 2, 5, EndingInk);
            g.R(304, 94, 12, 15, EndingInk);
            g.R(302, 96, 4, 14, EndingInk);
            g.R(315, 96, 3, 14, EndingInk);
            g.R(306, 95, 8, 15, C(0x3a3f4a));
            g.R(303, 97, 3, 11, C(0x5e6570));
            g.R(314, 97, 3, 11, C(0x5e6570));
            g.R(309, 95, 2, 13, C(0x868d96));
            g.R(305, 109, 10, 4, C(0x3a3f4a));
            g.R(306, 112, 8, 1, EndingInk);
        }

        static void PaintBriefcase(PixelLayer g)
        {
            Frame(g, 293, 121, 13, 12, C(0x94603c), C(0x5b3a2c));
            g.R(294, 123, 11, 1, C(0xcf9563));
            g.R(296, 118, 7, 1, C(0x5b3a2c));
            g.R(296, 119, 1, 2, C(0x5b3a2c));
            g.R(302, 119, 1, 2, C(0x5b3a2c));
            g.R(299, 126, 2, 2, C(0xf5cf63));
            g.R(293, 133, 13, 1, EndingInk);
        }

        static void PaintEndingDesk(PixelLayer g, int rank)
        {
            if (rank >= 2) PaintCoatRack(g);
            var hardwood = rank >= 3;
            var side = hardwood ? C(0x7c543d) : C(0x94603c);
            var face = hardwood ? C(0xa97550) : C(0xad7c55);
            g.R(230, 133, 69, 2, C(0x5e6570));
            Frame(g, 233, 105, 5, 28, side, C(0x5b3a2c));
            Frame(g, 276, 105, 19, 28, side, C(0x5b3a2c));
            for (var y = 111; y < 128; y += 7)
            {
                g.R(278, y, 15, 5, face);
                g.R(283, y + 1, 5, 1, hardwood ? C(0xe1b37b) : C(0x5b3a2c));
            }
            Frame(g, 230, 104, 68, 6, face, C(0x5b3a2c));
            g.R(231, 105, 66, 1, hardwood ? C(0xdfae7c) : C(0xcf9563));
            g.R(233, 110, 63, 1, C(0x5b3a2c));

            if (rank == 0) PaintDeskDisplay(g, 247, 81, 26, 20, false);
            if (rank == 1) PaintDeskDisplay(g, 244, 77, 37, 24, true);
            if (rank == 2 || rank == 3)
            {
                PaintDeskDisplay(g, 243, 76, 37, 24, true);
                PaintDeskDisplay(g, 282, 83, 13, 17, true);
            }
            if (rank == 4)
            {
                PaintDeskDisplay(g, 241, 74, 43, 26, true);
                PaintDeskDisplay(g, 286, 81, 11, 19, true);
            }
            Frame(g, 251, 101, 18, 3, C(0xcfd1cf), C(0x5e6570));
            g.R(253, 102, 14, 1, C(0xaeb3b8));
            if (rank >= 1)
            {
                g.R(231, 103, 9, 1, C(0x5e6570));
                g.R(234, 88, 2, 15, C(0x868d96));
                g.R(235, 89, 1, 12, C(0xcfd1cf));
                Frame(g, 230, 85, 10, 5, C(0xaeb3b8), C(0x5e6570));
                g.R(232, 89, 6, 1, C(0xfbe58a));
            }
            if (rank >= 3) PaintBriefcase(g);
            if (rank == 4)
            {
                Frame(g, 230, 71, 8, 10, C(0xf7f6f1), C(0x94603c));
                g.R(232, 73, 4, 1, C(0x5e6570));
                g.R(232, 76, 4, 1, C(0xaeb3b8));
                Frame(g, 271, 101, 14, 3, C(0xf5cf63), C(0x5b3a2c));
            }
            var chair = rank >= 3 ? C(0x3a3f4a) : C(0x5e6570);
            var chairX = rank >= 3 ? 250 : 252;
            var chairWidth = rank >= 3 ? 21 : 16;
            var chairY = rank >= 3 ? 110 : 113;
            var backHeight = rank >= 3 ? 15 : 12;
            g.R(chairX + 2, chairY, chairWidth - 4, 2, EndingInk);
            g.R(chairX, chairY + 2, chairWidth, backHeight - 2, EndingInk);
            g.R(chairX + 1, chairY + 3, chairWidth - 2, backHeight - 4, chair);
            g.R(chairX + 2, chairY + 4, chairWidth - 4, 1, C(0x868d96));
            if (rank >= 3)
            {
                g.R(chairX - 2, 121, 3, 6, EndingInk);
                g.R(chairX + chairWidth - 1, 121, 3, 6, EndingInk);
            }
            g.R(chairX - 1, 125, chairWidth + 2, 3, EndingInk);
            g.R(chairX, 126, chairWidth, 1, chair);
            g.R(chairX + chairWidth / 2 - 1, 128, 3, 4, C(0x5e6570));
            g.R(chairX + 3, 132, chairWidth - 6, 1, C(0x3a3f4a));
            g.R(chairX + 3, 133, 2, 1, EndingInk);
            g.R(chairX + chairWidth - 5, 133, 2, 1, EndingInk);
        }
    }
}
