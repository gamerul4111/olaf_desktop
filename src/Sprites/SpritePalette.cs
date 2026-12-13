using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace PisicaDesktop
{
    internal static class SpritePalette
    {
        public static Color GetColor(char ch)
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
                    Color col = GetColor(ch);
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
                    NativeMethods.DestroyIcon(hIcon);
                }
            }
        }
    }
}
