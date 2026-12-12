using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace PisicaDesktop
{
    public static class CatSprites
    {
        public const int GridW = 44;
        public const int GridH = 34;

        // Palette sampled closely from the user's Blue/Lilac Point British Shorthair photos:
        // Warm ivory-cream plush coat, soft warm-taupe/beige cheek blend, smoky grey-taupe
        // muzzle/ears/paws, huge expressive dark boba-pearl eyes with subtle dusty blue-grey rim!
        public static Color GetPaletteColor(char ch)
        {
            switch (ch)
            {
                case '.': return Color.FromArgb(0, 0, 0, 0);
                case 'S': return Color.FromArgb(62, 20, 18, 22);      // subtle grounding shadow
                case 'k': return Color.FromArgb(255, 62, 55, 50);     // soft warm dark brown-grey outline
                case 'K': return Color.FromArgb(255, 22, 19, 20);     // deep dark pupil / boba eye
                case 'n': return Color.FromArgb(255, 54, 48, 46);     // dark charcoal-brown nose
                case 'e': return Color.FromArgb(255, 84, 76, 70);     // dark ear tips & paw toes
                case 'd': return Color.FromArgb(255, 118, 110, 102);  // smoky dark muzzle / ears / lower paws
                case 'm': return Color.FromArgb(255, 154, 146, 136);  // smoky mid grey-taupe mask & legs
                case 'g': return Color.FromArgb(255, 192, 184, 172);  // soft warm taupe-beige cheek/leg blend
                case 'a': return Color.FromArgb(255, 212, 204, 190);  // warm pale beige transition
                case 's': return Color.FromArgb(255, 222, 214, 198);  // warm cream belly/under shadow
                case 'c': return Color.FromArgb(255, 238, 232, 218);  // main plush cream-ivory coat
                case 'w': return Color.FromArgb(255, 249, 246, 238);  // bright ivory chest/forehead/belly
                case 'p': return Color.FromArgb(255, 162, 138, 130);  // muted warm taupe-pink inner ear
                case 'b': return Color.FromArgb(255, 118, 138, 152);  // subtle dusty blue-grey eye rim
                case 'W': return Color.FromArgb(255, 255, 255, 255);  // crisp white eye glint
                case 'h': return Color.FromArgb(255, 244, 118, 144);  // heart pink
                case 'H': return Color.FromArgb(255, 255, 202, 216);  // heart highlight
                case 'z': return Color.FromArgb(255, 132, 178, 226);  // sleep Z blue
                case 'Z': return Color.FromArgb(255, 222, 238, 255);  // sleep Z highlight
                case 'y': return Color.FromArgb(255, 248, 206, 92);   // curious ! yellow
                default:  return Color.FromArgb(0, 0, 0, 0);
            }
        }

        // Renders a 44x34 sprite grid into a premultiplied BGRA byte array (zero GDI/alpha bugs!).
        public static byte[] RenderToPArgbBytes(string[] rows, int scale, bool flipX, int topPadPixels)
        {
            int w = GridW * scale;
            int h = GridH * scale + topPadPixels;
            int stride = w * 4;
            byte[] pixels = new byte[stride * h];
            DrawGridIntoBuffer(pixels, w, h, rows, GridW, GridH, 0, topPadPixels, scale, flipX);
            return pixels;
        }

        public static void DrawGridIntoBuffer(
            byte[] dest, int destW, int destH,
            string[] rows, int gridW, int gridH,
            int offsetX, int offsetY, int scale, bool flipX)
        {
            int stride = destW * 4;
            int rowCount = Math.Min(rows.Length, gridH);

            for (int y = 0; y < rowCount; y++)
            {
                string row = rows[y];
                if (string.IsNullOrEmpty(row)) continue;
                int colCount = Math.Min(row.Length, gridW);
                for (int x = 0; x < colCount; x++)
                {
                    char ch = row[x];
                    if (ch == '.' || ch == ' ') continue;
                    Color col = GetPaletteColor(ch);
                    if (col.A == 0) continue;

                    byte sa = col.A;
                    byte sr = (byte)((col.R * sa) / 255);
                    byte sg = (byte)((col.G * sa) / 255);
                    byte sb = (byte)((col.B * sa) / 255);

                    int drawX = flipX ? (gridW - 1 - x) : x;
                    int pxStart = offsetX + drawX * scale;
                    int pyStart = offsetY + y * scale;

                    for (int sy = 0; sy < scale; sy++)
                    {
                        int py = pyStart + sy;
                        if (py < 0 || py >= destH) continue;
                        int rowOffset = py * stride;
                        for (int sx = 0; sx < scale; sx++)
                        {
                            int px = pxStart + sx;
                            if (px < 0 || px >= destW) continue;
                            int idx = rowOffset + px * 4;

                            if (sa == 255)
                            {
                                dest[idx + 0] = sb;
                                dest[idx + 1] = sg;
                                dest[idx + 2] = sr;
                                dest[idx + 3] = 255;
                            }
                            else
                            {
                                // Proper Porter-Duff SrcOver on premultiplied BGRA
                                int invA = 255 - sa;
                                dest[idx + 0] = (byte)(sb + (dest[idx + 0] * invA) / 255);
                                dest[idx + 1] = (byte)(sg + (dest[idx + 1] * invA) / 255);
                                dest[idx + 2] = (byte)(sr + (dest[idx + 2] * invA) / 255);
                                dest[idx + 3] = (byte)(sa + (dest[idx + 3] * invA) / 255);
                            }
                        }
                    }
                }
            }
        }

        public static Bitmap BytesToBitmap(byte[] pixels, int w, int h)
        {
            Bitmap bmp = new Bitmap(w, h, PixelFormat.Format32bppPArgb);
            CopyBytesToBitmap(pixels, bmp);
            return bmp;
        }

        public static void CopyBytesToBitmap(byte[] pixels, Bitmap bmp)
        {
            BitmapData data = bmp.LockBits(
                new Rectangle(0, 0, bmp.Width, bmp.Height),
                ImageLockMode.WriteOnly,
                PixelFormat.Format32bppPArgb);
            try
            {
                Marshal.Copy(pixels, 0, data.Scan0, pixels.Length);
            }
            finally
            {
                bmp.UnlockBits(data);
            }
        }

        public static Bitmap RenderFrame(string[] rows, int scale, bool flipX, int topPadPixels)
        {
            int w = GridW * scale;
            int h = GridH * scale + topPadPixels;
            byte[] pixels = RenderToPArgbBytes(rows, scale, flipX, topPadPixels);
            return BytesToBitmap(pixels, w, h);
        }

        // Small crisp particle grids (7x7)
        public static readonly string[] HeartSmall = new string[]
        {
            ".......",
            ".hk.kh.",
            "hHhhhkh",
            "hhhhhhk",
            ".hhhhk.",
            "..hhk..",
            "...k..."
        };

        public static readonly string[] ZzzSprite = new string[]
        {
            ".......",
            ".ZZZZZ.",
            ".zkkZz.",
            "...Zz..",
            "..Zz...",
            ".ZZZZZ.",
            ".zzzzz."
        };

        public static readonly string[] ExclaimSprite = new string[]
        {
            "..kkk..",
            "..kyk..",
            "..kyk..",
            "..kyk..",
            "..kkk..",
            "..kyk..",
            "..kkk.."
        };

        public static Icon CreateTrayIcon()
        {
            string[] iconGrid = new string[]
            {
                ".k............k.",
                "kek..........kek",
                "kedk........kdek",
                "kedekkkkkkkkedek",
                "kdpwwccccccwwpdk",
                "kaccccggggccccak",
                "kagmmdmmmmmmmgak",
                "kagmWKbmmWKbmgak",
                "kagmKKbmmKKbmgak",
                "kagmmddnnmdmmgak",
                "kaagmmmnnmmmgaak",
                ".kaaagmddmgaaak.",
                "..kaaaaccaaaak..",
                "...kksssssskk...",
                ".....kkkkkk.....",
                "................"
            };
            int s = 2;
            byte[] px = new byte[(16 * s) * (16 * s) * 4];
            DrawGridIntoBuffer(px, 16 * s, 16 * s, iconGrid, 16, 16, 0, 0, s, false);
            using (Bitmap bmp = BytesToBitmap(px, 16 * s, 16 * s))
            {
                IntPtr hIcon = bmp.GetHicon();
                try
                {
                    using (Icon tmp = Icon.FromHandle(hIcon))
                        return (Icon)tmp.Clone();
                }
                finally
                {
                    DestroyIcon(hIcon);
                }
            }
        }

        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        private static extern bool DestroyIcon(IntPtr handle);

        private static string[] Compose(string[] baseLayer, string[] overlay, int ox, int oy)
        {
            char[][] buf = new char[GridH][];
            for (int y = 0; y < GridH; y++)
            {
                buf[y] = new char[GridW];
                string src = (baseLayer != null && y < baseLayer.Length) ? baseLayer[y] : "";
                for (int x = 0; x < GridW; x++)
                    buf[y][x] = (x < src.Length) ? src[x] : '.';
            }
            if (overlay != null)
            {
                for (int y = 0; y < overlay.Length; y++)
                {
                    int ty = y + oy;
                    if (ty < 0 || ty >= GridH) continue;
                    string src = overlay[y];
                    for (int x = 0; x < src.Length; x++)
                    {
                        int tx = x + ox;
                        if (tx < 0 || tx >= GridW) continue;
                        char ch = src[x];
                        if (ch != '.') buf[ty][tx] = ch;
                    }
                }
            }
            string[] res = new string[GridH];
            for (int y = 0; y < GridH; y++) res[y] = new string(buf[y]);
            return res;
        }

        // ============================================================
        // HEAD MODULES (19w x 15h)
        // Crisp pointed triangular ears, wide chubby British Shorthair cheeks,
        // soft cream->beige->smoky-taupe gradient, big expressive dark eyes!
        // ============================================================

        // Head FRONT looking straight at camera (Photos 1 & 3!) - 19w x 15h
        private static readonly string[] HeadFront = new string[]
        {
            ".k...............k.",
            "kek.............kek",
            "kedk...........kdek",
            "kedekkkkkkkkkkkedek",
            ".kdpwwcccccccwwpdk.",
            ".kacccgggggggcccak.",
            "kacggmmmmmmmmmggcak",
            "kagmWKKbmmmWKKbmgak",
            "kagmKKKbmmmKKKbmgak",
            "kagmbKKbmdnbKKbmgak",
            "kagmmgmmnnnmmgmmgak",
            ".kaggggggnggggggak.",
            "..kaaagggggggaaak..",
            "...kkacccccccakk...",
            ".....kkssssskk....."
        };

        // Head FRONT - blinking peacefully
        private static readonly string[] HeadFrontBlink = new string[]
        {
            ".k...............k.",
            "kek.............kek",
            "kedk...........kdek",
            "kedekkkkkkkkkkkedek",
            ".kdpwwcccccccwwpdk.",
            ".kacccgggggggcccak.",
            "kacggmmmmmmmmmggcak",
            "kagmmmmmmmmmmmmmgak",
            "kagmkkkkmmmkkkKmgak".Replace('K', 'k'),
            "kagmmmmmmdnmmmmmgak",
            "kagmmgmmnnnmmgmmgak",
            ".kaggggggnggggggak.",
            "..kaaagggggggaaak..",
            "...kkacccccccakk...",
            ".....kkssssskk....."
        };

        // Head FRONT - iconic grumpy/sleepy British Shorthair hooded squint (Photos 1, 2, 4!)
        private static readonly string[] HeadFrontSquint = new string[]
        {
            ".k...............k.",
            "kek.............kek",
            "kedk...........kdek",
            "kedekkkkkkkkkkkedek",
            ".kdpwwcccccccwwpdk.",
            ".kacccgggggggcccak.",
            "kacggmmmmmmmmmggcak",
            "kagmddddmmmddddmgak",
            "kagmWKKbmmmWKKbmgak",
            "kagmKKKbmdnKKKbmgak",
            "kagmmgmmnnnmmgmmgak",
            ".kaggggggnggggggak.",
            "..kaaagggggggaaak..",
            "...kkacccccccakk...",
            ".....kkssssskk....."
        };

        // Head FRONT - happy petted ^ ^ eyes!
        private static readonly string[] HeadFrontHappy = new string[]
        {
            ".k...............k.",
            "kek.............kek",
            "kedk...........kdek",
            "kedekkkkkkkkkkkedek",
            ".kdpwwcccccccwwpdk.",
            ".kacccgggggggcccak.",
            "kacggmmmmmmmmmggcak",
            "kagmmkmmmmmmkmmmgak",
            "kagmkmkmmdmkmkmMgak".Replace('M', 'm'),
            "kagmmmmmmnnmmmmmgak",
            "kagmmgmmnnnmmgmmgak",
            ".kaggggggnggggggak.",
            "..kaaagggggggaaak..",
            "...kkacccccccakk...",
            ".....kkssssskk....."
        };

        // Head FRONT - looking UP eagerly toward cursor!
        private static readonly string[] HeadFrontUp = new string[]
        {
            ".k...............k.",
            "kek.............kek",
            "kedk...........kdek",
            "kedekkkkkkkkkkkedek",
            ".kdpwwcccccccwwpdk.",
            ".kacggmmmmmmmggcak.",
            "kagmWKKbmmmWKKbmgak",
            "kagmKKKbmmmKKKbmgak",
            "kagmbKKbmmbKKbbmgak",
            "kagmmmmmmdnmmmmmgak",
            "kagmmgmmnnnmmgmmgak",
            ".kaggggggnggggggak.",
            "..kaaagggggggaaak..",
            "...kkacccccccakk...",
            ".....kkssssskk....."
        };

        // Head FRONT - tilted UP high for stretched-neck bipedal hop! (19w x 14h, nose & eyes shifted up!)
        private static readonly string[] HeadFrontLookUpHigh = new string[]
        {
            ".k...............k.",
            "kek.............kek",
            "kedk...........kdek",
            "kedekkkkkkkkkkkedek",
            ".kdpwwcccccccwwpdk.",
            "kacgmWKKbmmWKKbmgck",
            "kagmmKKKbmmKKKbmmgk",
            "kagmmbKKbmdnbKKbmgk",
            "kagmmmggmnnnmggmmgk",
            ".kagggggggnggggggk.",
            "..kaaagggggggaaak..",
            "...kacccccccccak...",
            "....kwwwwwwwwwk....",
            ".....kwwwwwwwk....."
        };

        // Head FRONT - surprised wide eyes (when picked up / startled)
        private static readonly string[] HeadFrontSurprised = new string[]
        {
            ".k...............k.",
            "kek.............kek",
            "kedk...........kdek",
            "kedekkkkkkkkkkkedek",
            ".kdpwwcccccccwwpdk.",
            ".kacgmWKKmmWKKmgcak",
            "kacgmWKKbmmWKKbmgck",
            "kagmmKKKbmmKKKbmmgk",
            "kagmmbKKbmmbKKbmmgk",
            "kagmmmmmmdnmmmmmgak",
            "kagmmgmmnnnmmgmmgak",
            ".kaggggggnggggggak.",
            "..kaaagggggggaaak..",
            "...kkacccccccakk...",
            ".....kkkkkkkkk....."
        };

        // Head looking RIGHT (3/4 profile with triangular pointed ears) - 19w x 15h
        private static readonly string[] HeadRight = new string[]
        {
            "..k............k...",
            ".kek..........kek..",
            ".kedk........kdek..",
            ".kedekkkkkkkkedek..",
            "..kdpwwcccccwwpdk..",
            ".kaccccggggggccck..",
            "kaccgggmmmmmmmmggk.",
            "kacggmmWKKbmmWKKbk.",
            "kacggmmKKKbmmKKKbk.",
            "kacggmmbKKbmdnKKbk.",
            "kacggmmmggmmnnndmk.",
            ".kaagggggggggggngk.",
            "..kaaaagggggggaaak.",
            "...kkacccccccakk...",
            ".....kkssssskk....."
        };

        // Head looking RIGHT + blinking
        private static readonly string[] HeadRightBlink = new string[]
        {
            "..k............k...",
            ".kek..........kek..",
            ".kedk........kdek..",
            ".kedekkkkkkkkedek..",
            "..kdpwwcccccwwpdk..",
            ".kaccccggggggccck..",
            "kaccgggmmmmmmmmggk.",
            "kacggmmmmmmmmmmmmk.",
            "kacggmmkkkmmkkkmmk.",
            "kacggmmmmmmmdnmmmk.",
            "kacggmmmggmmnnndmk.",
            ".kaagggggggggggngk.",
            "..kaaaagggggggaaak.",
            "...kkacccccccakk...",
            ".....kkssssskk....."
        };

        // Head turning HALFWAY between right and camera - 19w x 15h
        private static readonly string[] HeadTurnHalf = new string[]
        {
            ".k.............k...",
            "kek...........kek..",
            "kedk.........kdek..",
            "kedekkkkkkkkkedek..",
            ".kdpwwccccccwwpdk..",
            ".kacccgggggggcccak.",
            "kacggmmmmmmmmmmgck.",
            "kagmmWKKbmmmWKKbmk.",
            "kagmmKKKbmmmKKKbmk.",
            "kagmmbKKbmdnbKKbmk.",
            "kagmmmggmmnnnmgmmk.",
            ".kaggggggggnggggk..",
            "..kaaagggggggaaak..",
            "...kkacccccccakk...",
            ".....kkssssskk....."
        };

        // Head looking BACK over shoulder to the LEFT - 19w x 15h
        private static readonly string[] HeadLookBack = new string[]
        {
            "...k............k..",
            "..kek..........kek.",
            "..kdek........kedk.",
            "..kedekkkkkkkkedek.",
            "..kdpwwcccccwwpdk..",
            "..kcccggggggccccak.",
            ".kggmmmmmmmmgggccak",
            ".kbWKKmmbWKKmmggcak",
            ".kbKKKmmbKKKmmggcak",
            ".kbKKndmbKKbmmggcak",
            ".kmdnnnmmggmmmggcak",
            ".kgngggggggggggaak.",
            ".kaaagggggggaaaak..",
            "...kkacccccccakk...",
            ".....kkssssskk....."
        };

        // ============================================================
        // STANDING / WALKING BODIES (44x34)
        // Stocky, chubby British Shorthair teddy-bear body, shorter sturdy
        // smoky-taupe legs, ultra-plush thick cream tail! Paws on row 32, shadow row 33!
        // ============================================================

        private static readonly string[] BodyStand = new string[]
        {
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "...kk.......................................",
            "..kmmk......................................",
            "..kmgk......................................",
            "..kcgk......................................",
            "...kcck.....................................",
            "...kcck.....................................",
            "....kcck...kkkkkkkkkkkkkkkk.................",
            "....kccckkkwwwwwwwwwwcccccckk...............",
            ".....kcccwwwwccccccccccccccccwk.............",
            ".....kccccccccccccccccccccccccwk............",
            ".....kccccccccccccccccccccccccwk............",
            "......kcccccccccccccccccccccccwk............",
            "......kccsccccccccccccccccccscwk............",
            ".......kccssccccccccccccccsscck.............",
            ".......kcccsssccccccccccsssccck.............",
            "........kcaagkksssssssskkgagck..............",
            "........kammgk.kkkkkkkk.kammgk..............",
            "........kamdgk..........kamdgk..............",
            "........kmddgk..........kmddgk..............",
            "........kdddek..........kdddek..............",
            ".......kdedddk.........kdedddk..............",
            ".......kdddddk.........kdddddk..............",
            ".......kkkkkkk.........kkkkkkk..............",
            "......SSSSSSSSS.......SSSSSSSSS............."
        };

        // Walk frame 0: open stride (uniform plush tail!)
        private static readonly string[] WalkBody0 = new string[]
        {
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "..kk........................................",
            ".kmmk.......................................",
            ".kmgk.......................................",
            "..kcgk......................................",
            "..kcck......................................",
            "...kcck.....................................",
            "...kccckkkkkkkkkkkkkkkkkkkk.................",
            "....kccccwwwwwwwwwwwwcccccckk...............",
            ".....kcccwwwwccccccccccccccccwk.............",
            ".....kccccccccccccccccccccccccwk............",
            "......kcccccccccccccccccccccccwk............",
            "......kccsccccccccccccccccccscwk............",
            ".......kccssccccccccccccccsscck.............",
            ".......kcccsssccccccccccsssccck.............",
            ".......kcaagkksssssssskkgagcck..............",
            "......kammgkkgksssssskgkkammgk..............",
            "......kamdgk.kdkkkkkkkdk.kamdgk.............",
            ".....kmddgk..kdk.....kdk..kmddgk............",
            ".....kdddek..kdk.....kdk...kdddek...........",
            "....kdeddk...kek.....kek....kdeddk..........",
            "....kddddk...kkk.....kkk....kddddk..........",
            "....kddddk..................kddddk..........",
            "....kkkkkk..................kkkkkk..........",
            "...SSSSSSSS...SSS...SSS....SSSSSSSS........."
        };

        // Walk frame 1: mid-stride passing (uniform tail swaying slightly)
        private static readonly string[] WalkBody1 = new string[]
        {
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "....kk......................................",
            "...kmmk.....................................",
            "...kmgk.....................................",
            "...kcgk.....................................",
            "....kcck...kkkkkkkkkkkkkkkk.................",
            "....kccckkkwwwwwwwwwwcccccckk...............",
            ".....kcccwwwwccccccccccccccccwk.............",
            ".....kccccccccccccccccccccccccwk............",
            ".....kccccccccccccccccccccccccwk............",
            "......kcccccccccccccccccccccccwk............",
            "......kccsccccccccccccccccccscwk............",
            ".......kccssccccccccccccccsscck.............",
            ".......kcccsssccccccccccsssccck.............",
            "........kcaagksssssssssskgagck..............",
            ".........kammgksssssssskammgk...............",
            ".........kamdgkksssssskkamdgk...............",
            ".........kmddgk.kkkkkk.kmddgk...............",
            ".........kdddek........kdddek...............",
            "........kdedddk.......kdedddk...............",
            "........kdddddk.......kdddddk...............",
            "........kdddddk.......kdddddk...............",
            "........kkkkkkk.......kkkkkkk...............",
            ".......SSSSSSSSS.....SSSSSSSSS.............."
        };

        // Walk frame 2: opposite stride (uniform tail curved back)
        private static readonly string[] WalkBody2 = new string[]
        {
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            ".kk.........................................",
            "kmmk........................................",
            ".kmgk.......................................",
            "..kcgk......................................",
            "...kcck.....................................",
            "...kccckkkkkkkkkkkkkkkkkkkk.................",
            "....kccccwwwwwwwwwwwwcccccckk...............",
            ".....kcccwwwwccccccccccccccccwk.............",
            ".....kccccccccccccccccccccccccwk............",
            "......kcccccccccccccccccccccccwk............",
            "......kccsccccccccccccccccccscwk............",
            ".......kccssccccccccccccccsscck.............",
            ".......kcccsssccccccccccsssccck.............",
            ".......kddkkgagksssssskgagkkddk.............",
            "......kddk.kammgkkkkkkkammgk.kddk...........",
            ".....kddk..kamdgk.....kamdgk..kddk..........",
            ".....kddk..kmddgk.....kmddgk..kddk..........",
            "....kddk...kdddek.....kdddek...kddk.........",
            "....kedk...kdeddk.....kdeddk...kedk.........",
            "....kkkk...kddddk.....kddddk...kkkk.........",
            "...........kddddk.....kddddk................",
            "...........kkkkkk.....kkkkkk................",
            "...SSSSS..SSSSSSSS...SSSSSSSS..SSSSS........"
        };

        // Walk frame 3: planted passing step
        private static readonly string[] WalkBody3 = BodyStand;

        // ============================================================
        // SITTING BODIES (plush round cream chest, sturdy grey paws, thick fluffy tail!)
        // ============================================================

        private static readonly string[] SitBody0 = new string[]
        {
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "................kkkkkkkkkk..................",
            "..............kkwwwwwwcccckk................",
            ".............kwwwwwcccccccccck..............",
            "............kwwwwccccccccccccwk.............",
            "...........kwwwcccccccccccccccwk............",
            "..........kwwccccccccccccccccccwk...........",
            "..........kccccccccccccccccccccwk...........",
            ".........kcccccccscccccccccccccwk...........",
            ".........kccccccsscccccccccccccwk...........",
            ".....kkkkkcccccsssccccccagcccagk............",
            "....kmmggkcccssssscccckamgkkamgk............",
            "....kmgcckkcsssssscccckamdkkamdk............",
            ".....kccckkssssssssccckmddkkmddk............",
            "......kkkk.ksssssssscckdddkkdddk............",
            "............ksssssssskkeddkkeddk............",
            "..............kkkkkkk.kdddkkdddk............",
            "......................kkkkkkkkkk............",
            ".....SSSSSSSSSSSSSSSSSSSSSSSSSSS............"
        };

        // Sit body 1: uniform sleek tail curled up!
        private static readonly string[] SitBody1 = new string[]
        {
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "................kkkkkkkkkk..................",
            "..............kkwwwwwwcccckk................",
            ".............kwwwwwcccccccccck..............",
            ".....kk.....kwwwwccccccccccccwk.............",
            "....kmmk...kwwwcccccccccccccccwk............",
            "....kmgk..kwwccccccccccccccccccwk...........",
            "....kcgk..kccccccccccccccccccccwk...........",
            ".....kcckkcccccccscccccccccccccwk...........",
            ".....kccckccccccsscccccccccccccwk...........",
            "......kcckcccccsssccccccagcccagk............",
            ".......kkcccsssssscccckamgkkamgk............",
            ".........kcssssssscccckamdkkamdk............",
            "..........kssssssssccckmddkkmddk............",
            "...........ksssssssscckdddkkdddk............",
            "............ksssssssskkeddkkeddk............",
            "..............kkkkkkk.kdddkkdddk............",
            "......................kkkkkkkkkk............",
            "........SSSSSSSSSSSSSSSSSSSSSSSS............"
        };

        // ============================================================
        // PLAYFUL PAW-BAT BODY (swiping smoky paw at the user's mouse cursor!)
        // ============================================================

        private static readonly string[] BatBody0 = new string[]
        {
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "................kkkkkkkkkk..................",
            "..............kkwwwwwwcccckk................",
            ".............kwwwwwcccccccccck.....kkkk.....",
            "............kwwwwccccccccccccwk...kddddk....",
            "...........kwwwcccccccccccccccwk.kddmmdk....",
            "..........kwwccccccccccccccccccwkdmggagk....",
            "..........kccccccccccccccccccccwkggccck.....",
            ".........kcccccccscccccccccccccwkccckk......",
            ".........kccccccssccccccccccccckkkkk........",
            ".....kkkkkcccccsssccccccagcccck.............",
            "....kmmggkcccssssscccckamgkccck.............",
            "....kmgcckkcsssssscccckamdkcck..............",
            ".....kccckkssssssssccckmddkcck..............",
            "......kkkk.ksssssssscckdddkck...............",
            "............ksssssssskkeddkk................",
            "..............kkkkkkk.kdddk.................",
            "......................kkkkk.................",
            ".....SSSSSSSSSSSSSSSSSSSSSS................."
        };

        private static readonly string[] BatBody1 = new string[]
        {
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "................kkkkkkkkkk..................",
            "..............kkwwwwwwcccckk................",
            ".............kwwwwwcccccccccck..............",
            "............kwwwwccccccccccccwk.............",
            "...........kwwwcccccccccccccccwk............",
            "..........kwwccccccccccccccccccwk..kkkk.....",
            "..........kccccccccccccccccccccwkkddmddk....",
            ".........kcccccccscccccccccccccwkmggmmdk....",
            ".........kccccccssccccccccccccckkccgggk.....",
            ".....kkkkkcccccsssccccccagcccck..kkkkk......",
            "....kmmggkcccssssscccckamgkccck.............",
            "....kmgcckkcsssssscccckamdkcck..............",
            ".....kccckkssssssssccckmddkcck..............",
            "......kkkk.ksssssssscckdddkck...............",
            "............ksssssssskkeddkk................",
            "..............kkkkkkk.kdddk.................",
            "......................kkkkk.................",
            ".....SSSSSSSSSSSSSSSSSSSSSS................."
        };

        // ============================================================
        // LOAF POSE (Signature Photo 1!! Big round plush cream loaf + tucked paw!)
        // ============================================================

        private static readonly string[] LoafBody0 = new string[]
        {
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            ".........kkkkkkkkkkkkkkkkkkk................",
            ".......kkwwwwwwwwwwcccccccccwk..............",
            "......kwwwwwccccccccccccccccccwk............",
            ".....kwwwwcccccccccccccccccccccwk...........",
            "....kwwwccccccccccccccccccccccccwk..........",
            "...kwwcccccccccccccccccccccccccccwk.........",
            "...kcccccccccccccccccccccccccccccck.........",
            "...kcscccccccccccccccccccccccccccck.........",
            "...kcsscccccccccccccccccccggggccck..........",
            "....kcssscccccccccccccckkammggggck..........",
            ".....kcsssscccccccccsskdmmdmmggkk...........",
            "......ksssssssssssssskkddedddedk............",
            ".......kssssssssssssskkddddddddk............",
            "........kkkkkkkkkkkkkkkkkkkkkkk.............",
            "........kkkkkkkkkkkkkkkkkkkkkkk.............",
            "......SSSSSSSSSSSSSSSSSSSSSSSSSSS..........."
        };

        private static readonly string[] LoafBody1 = new string[]
        {
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "........kkkkkkkkkkkkkkkkkkkk................",
            "......kkwwwwwwwwwwccccccccccwk..............",
            ".....kwwwwwcccccccccccccccccccwk............",
            "....kwwwwccccccccccccccccccccccwk...........",
            "...kwwwcccccccccccccccccccccccccwk..........",
            "...kcccccccccccccccccccccccccccccck.........",
            "...kcscccccccccccccccccccccccccccck.........",
            "...kcsscccccccccccccccccccggggccck..........",
            "....kcssscccccccccccccckkammggggck..........",
            ".....kcsssscccccccccsskdmmdmmggkk...........",
            "......ksssssssssssssskkddedddedk............",
            ".......kssssssssssssskkddddddddk............",
            "........kkkkkkkkkkkkkkkkkkkkkkk.............",
            "........kkkkkkkkkkkkkkkkkkkkkkk.............",
            "......SSSSSSSSSSSSSSSSSSSSSSSSSSS..........."
        };

        // ============================================================
        // PHOTO 2 & 4 SIGNATURE GOOFY BELLY-UP LOUNGE!
        // Plush cream belly out, cute smoky paws curled on tummy & kicked out,
        // super fluffy cream tail, chubby grumpy-squinty British Shorthair head!
        // ============================================================

        private static readonly string[] LoungeBody0 = new string[]
        {
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............kkkk............................",
            "...........kddddk...........................",
            "...........kdmmdk...........................",
            "....kk.....kgmggk....kkkkkkkkkk.............",
            "...kmmk.....kacck..kkwwwwwwwwwwkk...........",
            "...kmgk....kaccckkkwwwwwwwwwwwwwwk..........",
            "...kcgk...kwwwwwwwwwwwwwwwwwwwwwwwk.........",
            "....kcckkkwwwwwwwwwwkddddkwwwwwwwwk.........",
            "....kccccwwwwwwwwwwwkdmmdkwwwwcccck.........",
            ".....kccsccccccccckkkgmggkcccscsak..........",
            ".....kccssscccccckddkaccckcssssck...........",
            "......kssssssssskdmmdkccksssssck............",
            ".......kssssssssskdddkkkkkkkkkk.............",
            "........kkkkkkkkkkkkkkkkkkkkk...............",
            "......SSSSSSSSSSSSSSSSSSSSSSSSSS............"
        };

        private static readonly string[] LoungeBody1 = new string[]
        {
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            ".............kkkk...........................",
            "............kddddk..........................",
            "............kdmmdk..........................",
            ".....kk.....kgmggk...kkkkkkkkkk.............",
            "....kmmk....kacck..kkwwwwwwwwwwkk...........",
            "....kmgk...kaccckkwwwwwwwwwwwwwwwk..........",
            "....kcgk..kwwwwwwwwwwwwwwwwwwwwwwwk.........",
            ".....kcckkwwwwwwwwwwkddddkwwwwwwwwk.........",
            ".....kcccwwwwwwwwwwwkdmmdkwwwwcccck.........",
            ".....kccsccccccccckkkgmggkcccscsak..........",
            "......kcssscccccckddkaccckcssssck...........",
            ".......ksssssssskdmmdkccksssssck............",
            "........ksssssssskdddkkkkkkkkkk.............",
            ".........kkkkkkkkkkkkkkkkkkkk...............",
            "......SSSSSSSSSSSSSSSSSSSSSSSSSS............"
        };

        // ============================================================
        // SLEEPING CURLED BALL (plush cream body + round tucked British Shorthair head!)
        // ============================================================

        private static readonly string[] SleepFrame0 = new string[]
        {
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "...........kkkkkkkkkkkkkkk.....k........k...",
            ".........kkwwwwwwcccccccccwk..kek......kek..",
            ".......kkwwwwwccccccccccccccw.kedkkkkkkdek..",
            "......kwwwwccccccccccccccccccwkdpwwccwwpdk..",
            ".....kwwwcccccccccccccccccccccwacggggggcak..",
            ".....kccccccccccccccccccccccccccagmmmmmgak..",
            ".....kccscccccccccccccccsccggmggagkkmmkkgak.",
            ".....kccssccccccccccccssckgmmmdgagmmnnmmgak.",
            "......kcsssccccccccccssckmmdddmgagmddddmgak.",
            ".......kcsssssssssssssckmmddddmgkagggggggk..",
            "........kssssssssssssskkkddddddkkkaaaaaak...",
            ".........kkkkkkkkkkkkkkkkkkkkkkkkkkkkkkk....",
            ".........kkkkkkkkkkkkkkkkkkkkkkkkkkkkkkk....",
            ".......SSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSS..."
        };

        private static readonly string[] SleepFrame1 = new string[]
        {
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "...........kkkkkkkkkkkkkkk..................",
            ".........kkwwwwwwcccccccccwk...k........k...",
            ".......kkwwwwwccccccccccccccw.kek......kek..",
            "......kwwwwccccccccccccccccccwkedkkkkkkdek..",
            ".....kwwwcccccccccccccccccccccwkdpwwccwwpdk.",
            ".....kccccccccccccccccccccccccccacggggggcak.",
            ".....kccscccccccccccccccccccccccagmmmmmgak..",
            ".....kccssccccccccccccccsccggmggagkkmmkkgak.",
            ".....kccssccccccccccccssckgmmmdgagmmnnmmgak.",
            "......kcsssccccccccccssckmmdddmgagmddddmgak.",
            ".......kcsssssssssssssckmmddddmgkagggggggk..",
            "........kssssssssssssskkkddddddkkkaaaaaak...",
            ".........kkkkkkkkkkkkkkkkkkkkkkkkkkkkkkk....",
            ".........kkkkkkkkkkkkkkkkkkkkkkkkkkkkkkk....",
            ".......SSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSSS..."
        };

        // ============================================================
        // GROOMING / LICKING PAW
        // ============================================================

        private static readonly string[] GroomBody0 = new string[]
        {
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "................kkkkkkkkkk..................",
            "..............kkwwwwwwcccckk................",
            ".............kwwwwwcccccccccck..............",
            "............kwwwwccccccccccccwk.............",
            "...........kwwwcccccccccccccccwk..kkk.......",
            "..........kwwccccccccccccccccccwkkdddk......",
            "..........kccccccccccccccccccccwkdmmdk......",
            ".........kcccccccscccccccccccccwkgmggk......",
            ".........kccccccsscccccccccccccwkacck.......",
            ".....kkkkkcccccsssccccccagccccckkkkk........",
            "....kmmggkcccssssscccckamgkccck.............",
            "....kmgcckkcsssssscccckamdkcck..............",
            ".....kccckkssssssssccckmddkcck..............",
            "......kkkk.ksssssssscckdddkck...............",
            "............ksssssssskkeddkk................",
            "..............kkkkkkk.kdddk.................",
            "......................kkkkk.................",
            ".....SSSSSSSSSSSSSSSSSSSSSS................."
        };

        private static readonly string[] GroomBody1 = new string[]
        {
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "................kkkkkkkkkk..................",
            "..............kkwwwwwwcccckk................",
            ".............kwwwwwcccccccccck..............",
            "............kwwwwccccccccccccwk..kkk........",
            "...........kwwwcccccccccccccccwkkdddk.......",
            "..........kwwccccccccccccccccccwkdmdk.......",
            "..........kccccccccccccccccccccwkgmgk.......",
            ".........kcccccccscccccccccccccwkacck.......",
            ".........kccccccsscccccccccccccwkkkk........",
            ".....kkkkkcccccsssccccccagcccck.............",
            "....kmmggkcccssssscccckamgkccck.............",
            "....kmgcckkcsssssscccckamdkcck..............",
            ".....kccckkssssssssccckmddkcck..............",
            "......kkkk.ksssssssscckdddkck...............",
            "............ksssssssskkeddkk................",
            "..............kkkkkkk.kdddk.................",
            "......................kkkkk.................",
            ".....SSSSSSSSSSSSSSSSSSSSSS................."
        };

        // ============================================================
        // PICKED UP / DRAGGED (plump teddy-bear tummy, dangling smoky paws & fluffy tail!)
        // ============================================================

        private static readonly string[] DragBody0 = new string[]
        {
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "...............kkkkkkkkkkkkkk...............",
            ".............kkwwwwwwwwcccccckk.............",
            "............kwwwwcccccccccccccck............",
            "...........kaggccccccccccccccggkk...........",
            "...........kamgkcccccccccccckgmak...........",
            "...........kamdkcccccccccccckdmak...........",
            "...........kmddkcccccccccccckddmk...........",
            "...........kdddkcccccccccccckdddk...........",
            "............kkdkcccccccccccckdkk............",
            ".............kkkcccsccccscccckk.............",
            "..............kcccssssssssscck..............",
            ".............kcaagkksssssskkgaak............",
            ".............kammgk.kkcckk.kammgk...........",
            "............kamdgk...kcck...kamdgk..........",
            "............kmddgk...kccgk..kmddgk..........",
            "............kdddk....kmgmk...kdddk..........",
            "............kdedk....kmmmk...kdedk..........",
            "............kkkkk.....kkk....kkkkk..........",
            "............................................",
            "............................................"
        };

        private static readonly string[] DragBody1 = new string[]
        {
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "...............kkkkkkkkkkkkkk...............",
            ".............kkwwwwwwwwcccccckk.............",
            "............kwwwwcccccccccccccck............",
            "..........kaggccccccccccccccccggk...........",
            "..........kamgkcccccccccccccckgmak..........",
            "..........kamdkcccccccccccccckdmak..........",
            "..........kmddk.kcccccccccck.kddmk..........",
            "..........kdddk.kcccccccccck.kdddk..........",
            "...........kkkk.kcccccccccck.kkkk...........",
            "................kccsccccscck................",
            "...............kccsssssssscck...............",
            "..............kcaagkksssskkgaak.............",
            "..............kammgk.kcck.kammgk............",
            "..............kamdgk..kccgk.kamdgk..........",
            "..............kmddgk..kmgmk.kmddgk..........",
            "..............kdddk....kmmmk.kdddk..........",
            "..............kdedk.....kkk..kdedk..........",
            "..............kkkkk..........kkkkk..........",
            "............................................",
            "............................................"
        };

        // ============================================================
        // FRONT-FACING HAPPY BIPEDAL HOP ("CU MÂINILE ÎN SUS"!)
        // Modeled cleanly after the classic happy-cat bounce:
        // - rear_0: BOTH thick plush paws out to sides, hind legs slightly apart
        // - rear_1: BOTH thick plush paws raised symmetrically UP (\o/), hopping!
        // With the user's exact Blue/Lilac Point British Shorthair colors!
        // ============================================================

        private static readonly string[] RearFrame0 = new string[]
        {
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "............................................",
            "..............k.............k...............",
            ".............kek...........kek..............",
            ".............kedk.........kdek..............",
            ".............kedekkkkkkkkkedek..............",
            "..............kdpwwcccccwwpdk...............",
            "..............kacccgggggcccak...............",
            ".............kacgmmmmmmmmmggak..............",
            ".............kagmWKKbmmWKKbmgk..............",
            ".............kagmKKKbmmKKKbmgk..............",
            ".............kagmbKKbmdnKKbmgk..............",
            ".............kagmmgmmnnnmmgmgk..............",
            "..............kaggggggngggggk...............",
            "..............kaaaaaccccaaaak...............",
            "........kkkkkkkkccccwwwwcccckkkkkkkk........",
            ".......kddmmmgggccwwwwwwwwccgggmmmddk.......",
            "......kddmmmmgggccwwwwwwwwccgggmmmmddk......",
            ".......kddmmmgggccwwwwwwwwccgggmmmddk.......",
            "........kkkkkkkkccwwwwwwwwcckkkkkkkk........",
            "...............kccwwwwwwwwcck...............",
            "..............kcccwwwwwwwwccck..............",
            "..............kccswwwwwwwwscck..............",
            "..............kcaagwwwwwwgaack..............",
            ".............kcamgkksssskkamgck.............",
            ".............kamdgk.kkkk.kamdgk.............",
            "............kmddgk........kmddgk............",
            "............kdddk..........kdddk............",
            "............kdedk..........kdedk............",
            "............kkkk............kkkk............",
            "...........SSSSSS..........SSSSSS..........."
        };

        // Stretched long torso in mid-air ("long cat" leap with both paws UP \o/!)
        private static readonly string[] RearFrame1 = new string[]
        {
            "..............k.............k...............",
            ".............kek...........kek..............",
            ".............kedk.........kdek..............",
            ".............kedekkkkkkkkkedek..............",
            "..............kdpwwcccccwwpdk...............",
            "..............kacccgggggcccak...............",
            ".............kacgmmmmmmmmmggak..............",
            ".............kagmWKKbmmWKKbmgk..............",
            ".........kkk.kagmKKKbmmKKKbmgk.kkk..........",
            "........kdddkkagmbKKbmdnKKbmgkkdddk.........",
            ".......kdmmdkkagmmgmmnnnmmgmgkkdmmdk........",
            "........kdmggkkaggggggngggggkkggmdk.........",
            ".........kgggcckaaaaccccaaaakccggk..........",
            "..........kgggccccccwwwwccccccggk...........",
            "...........kkcccccwwwwwwwwccccckk...........",
            ".............kkcccwwwwwwwwccckk.............",
            "...............kccwwwwwwwwcck...............",
            "...............kccwwwwwwwwcck...............",
            "...............kccwwwwwwwwcck...............",
            "...............kccwwwwwwwwcck...............",
            "...............kccwwwwwwwwcck...............",
            "...............kccwwwwwwwwcck...............",
            "...............kccwwwwwwwwcck...............",
            "..............kcccwwwwwwwwccck..............",
            "..............kccswwwwwwwwscck..............",
            "..............kcaagwwwwwwgaack..............",
            "..............kammgksssskamgck..............",
            "..............kamdgkkkkkkamdgk..............",
            "..............kmddgk....kmddgk..............",
            "..............kdddk......kdddk..............",
            "..............kdddk......kdddk..............",
            "..............kdedk......kdedk..............",
            "..............kdedk......kdedk..............",
            "...............kkkk......kkkk..............."
        };

        // ============================================================
        // BUILD COMPLETE DICTIONARY OF NAMED FRAMES
        // ============================================================
        public static Dictionary<string, string[]> BuildAllFrames()
        {
            Dictionary<string, string[]> frames = new Dictionary<string, string[]>();

            // Walking right (subtle plush head bob!) — heads are now 15h (1px taller crisp triangular ear tip!)
            frames["walk_0"] = Compose(WalkBody0, HeadRight, 23, 7);
            frames["walk_1"] = Compose(WalkBody1, HeadRight, 23, 6);
            frames["walk_2"] = Compose(WalkBody2, HeadRight, 23, 7);
            frames["walk_3"] = Compose(WalkBody3, HeadRight, 23, 7);

            // Walking while turning head to look straight at you (Photo 3!)
            frames["walk_look_0"] = Compose(WalkBody0, HeadFront, 23, 7);
            frames["walk_look_1"] = Compose(WalkBody1, HeadFront, 23, 6);

            // Standing + smooth head turns
            frames["stand_right"]       = Compose(BodyStand, HeadRight, 23, 7);
            frames["stand_right_blink"] = Compose(BodyStand, HeadRightBlink, 23, 7);
            frames["stand_turn_half"]   = Compose(BodyStand, HeadTurnHalf, 23, 7);
            frames["stand_look_front"]  = Compose(BodyStand, HeadFront, 23, 7);
            frames["stand_look_blink"]  = Compose(BodyStand, HeadFrontBlink, 23, 7);
            frames["stand_look_up"]     = Compose(BodyStand, HeadFrontUp, 23, 6);
            frames["stand_surprised"]   = Compose(BodyStand, HeadFrontSurprised, 23, 6);

            // Sitting + tail sway + head turns
            frames["sit_0"]          = Compose(SitBody0, HeadRight, 14, 5);
            frames["sit_1"]          = Compose(SitBody1, HeadRight, 14, 5);
            frames["sit_look_front"] = Compose(SitBody0, HeadFront, 13, 5);
            frames["sit_blink"]      = Compose(SitBody0, HeadFrontBlink, 13, 5);
            frames["sit_squint"]     = Compose(SitBody1, HeadFrontSquint, 13, 5);
            frames["sit_look_up"]    = Compose(SitBody0, HeadFrontUp, 13, 4);
            frames["sit_look_back"]  = Compose(SitBody0, HeadLookBack, 12, 5);

            // Playful paw-bat at mouse cursor!
            frames["bat_0"] = Compose(BatBody0, HeadRight, 14, 5);
            frames["bat_1"] = Compose(BatBody1, HeadTurnHalf, 14, 5);

            // Loaf pose (Signature Photo 1!)
            frames["loaf_0"] = Compose(LoafBody0, HeadFront, 21, 11);
            frames["loaf_1"] = Compose(LoafBody0, HeadFrontSquint, 21, 11);
            frames["loaf_2"] = Compose(LoafBody1, HeadFrontBlink, 21, 12);

            // Goofy belly-up lounge (Signature Photos 2 & 4!)
            frames["lounge_0"] = Compose(LoungeBody0, HeadFrontSquint, 23, 14);
            frames["lounge_1"] = Compose(LoungeBody1, HeadFrontBlink, 23, 14);

            // Sleeping curled up
            frames["sleep_0"] = SleepFrame0;
            frames["sleep_1"] = SleepFrame1;

            // Grooming paw
            frames["groom_0"] = Compose(GroomBody0, HeadRight, 14, 5);
            frames["groom_1"] = Compose(GroomBody1, HeadRightBlink, 15, 7);

            // Happy / Petted
            frames["happy_0"] = Compose(SitBody0, HeadFrontHappy, 13, 5);
            frames["happy_1"] = Compose(SitBody1, HeadFrontHappy, 13, 4);

            // Dragged / Picked up
            frames["drag_0"] = Compose(DragBody0, HeadFrontSurprised, 12, 2);
            frames["drag_1"] = Compose(DragBody1, HeadFrontSurprised, 12, 2);

            // Front-facing happy bipedal hop ("cu mâinile în sus"!)
            frames["rear_0"] = RearFrame0;
            frames["rear_1"] = RearFrame1;

            return frames;
        }
    }
}
