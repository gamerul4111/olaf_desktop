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
            return GetColor(ch, CatCoat.Olaf);
        }

        public static Color GetColor(char ch, CatCoat coat)
        {
            // Shared transparent, shadow, eye glint, pupil, and particle tokens
            switch (ch)
            {
                case '.': return Color.FromArgb(0, 0, 0, 0);
                case 'S': return Color.FromArgb(62, 20, 18, 22);      // subtle grounding shadow
                case 'K': return Color.FromArgb(22, 19, 20);          // deep dark pupil / boba eye
                case 'W': return Color.FromArgb(255, 255, 255, 255);  // crisp white eye glint
                case 'h': return Color.FromArgb(255, 244, 118, 144);  // heart pink
                case 'H': return Color.FromArgb(255, 255, 202, 216);  // heart highlight
                case 'z': return Color.FromArgb(255, 132, 178, 226);  // sleep Z blue
                case 'Z': return Color.FromArgb(255, 222, 238, 255);  // sleep Z highlight
                case 'y': return Color.FromArgb(255, 248, 206, 92);   // curious ! yellow
                case 'R': return Color.FromArgb(255, 224, 36, 44);    // festive Santa hat bright red
                case 'r': return Color.FromArgb(255, 174, 22, 32);    // festive Santa hat shaded crimson
                case 'f': return Color.FromArgb(255, 252, 252, 255);  // festive Santa hat fluffy white trim/pom-pom
                case 'F': return Color.FromArgb(255, 214, 220, 232);  // festive Santa hat shaded white trim
            }

            switch (coat)
            {
                case CatCoat.Tabby:
                    return GetTabbyColor(ch);
                case CatCoat.Tuxedo:
                    return GetTuxedoColor(ch);
                case CatCoat.BritishGrey:
                    return GetBritishGreyColor(ch);
                default:
                    return GetOlafColor(ch);
            }
        }

        private static Color GetOlafColor(char ch)
        {
            switch (ch)
            {
                case 'k': return Color.FromArgb(255, 62, 55, 50);     // soft warm dark brown-grey outline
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
                default:  return Color.FromArgb(0, 0, 0, 0);
            }
        }

        private static Color GetTabbyColor(char ch)
        {
            // Misu: earthy cool brown-grey agouti tabby with dark charcoal stripes,
            // crisp white whisker pads, terracotta-brown nose & bright golden-yellow eyes
            switch (ch)
            {
                case 'k': return Color.FromArgb(255, 38, 34, 30);     // deep charcoal-brown outline
                case 'T': return Color.FromArgb(255, 48, 42, 36);     // bold dark charcoal-espresso tabby stripe
                case 't': return Color.FromArgb(255, 86, 75, 62);     // soft dark taupe-brown stripe edge
                case 'n': return Color.FromArgb(255, 162, 92, 76);    // brick-terracotta brown nose
                case 'e': return Color.FromArgb(255, 62, 54, 46);     // dark earthy ear tips
                case 'd': return Color.FromArgb(255, 96, 84, 69);     // muted dark brown ear/eyelid shade
                case 'm': return Color.FromArgb(255, 128, 114, 94);   // earthy grey-brown midtone
                case 'g': return Color.FromArgb(255, 138, 124, 102);  // taupe-olive agouti blend
                case 'c': return Color.FromArgb(255, 152, 136, 112);  // main earthy brown-grey tabby coat
                case 'w': return Color.FromArgb(255, 184, 170, 146);  // pale oatmeal-grey ticking highlight
                case 's': return Color.FromArgb(255, 112, 100, 82);   // deeper earthy taupe shadow
                case 'a': return Color.FromArgb(255, 214, 206, 192);  // soft creamy-grey paws/chest blend
                case 'v': return Color.FromArgb(255, 246, 244, 238);  // crisp snowy-white whisker pads & belly
                case 'p': return Color.FromArgb(255, 186, 174, 162);  // pale silvery-taupe inner ear
                case 'b': return Color.FromArgb(255, 212, 198, 86);   // bright golden-yellow tabby eyes
                default:  return Color.FromArgb(0, 0, 0, 0);
            }
        }

        private static Color GetTuxedoColor(char ch)
        {
            // Oreo: sleek jet-black tuxedo with white chest bib, white paws,
            // asymmetric white cheek/nose spot, black nose & luminous pale yellow-green eyes
            switch (ch)
            {
                case 'k': return Color.FromArgb(255, 16, 18, 24);     // crisp deep obsidian outline
                case 'e': return Color.FromArgb(255, 28, 31, 39);     // deep black ear tip shadow
                case 's': return Color.FromArgb(255, 30, 34, 44);     // deep black underside shadow
                case 'd': return Color.FromArgb(255, 40, 44, 54);     // rich velvety black midtone
                case 'c': return Color.FromArgb(255, 46, 51, 63);     // main sleek tuxedo black coat
                case 'a': return Color.FromArgb(255, 56, 62, 76);     // soft charcoal blend
                case 'g': return Color.FromArgb(255, 72, 79, 96);     // glossy sheen highlight on black fur
                case 'm': return Color.FromArgb(255, 42, 46, 56);     // deep black mask
                case 'v': return Color.FromArgb(255, 248, 249, 253);  // crisp tuxedo white bib/spot/socks
                case 'u': return Color.FromArgb(255, 212, 217, 228);  // soft cool-grey shading on white fur
                case 'w': return Color.FromArgb(255, 248, 249, 253);  // bright white fallback
                case 'n': return Color.FromArgb(255, 28, 30, 36);     // dark black nose (like Oreo)
                case 'p': return Color.FromArgb(255, 68, 66, 74);     // subtle dark charcoal inner ear
                case 'b': return Color.FromArgb(255, 196, 214, 118);  // luminous pale yellow-green eyes
                default:  return Color.FromArgb(0, 0, 0, 0);
            }
        }

        private static Color GetBritishGreyColor(char ch)
        {
            switch (ch)
            {
                case 'k': return Color.FromArgb(255, 44, 50, 60);     // deep cool slate-blue outline
                case 'n': return Color.FromArgb(255, 62, 68, 78);     // dark slate-grey nose
                case 'e': return Color.FromArgb(255, 84, 93, 106);    // deeper ear tips & paw toes
                case 'd': return Color.FromArgb(255, 98, 108, 122);   // soft shaded blue-grey ears/paws/eyelids
                case 's': return Color.FromArgb(255, 110, 120, 135);  // plush blue-grey lower shadow
                case 'm': return Color.FromArgb(255, 122, 132, 147);  // smooth plush blue-grey face (no dark mask)
                case 'g': return Color.FromArgb(255, 130, 140, 155);  // soft plush blue-grey cheek/leg blend
                case 'c': return Color.FromArgb(255, 138, 148, 164);  // classic British Shorthair Blue-Grey coat
                case 'a': return Color.FromArgb(255, 146, 156, 172);  // soft plush silver-blue transition
                case 'w': return Color.FromArgb(255, 168, 178, 192);  // velvety silver-blue top/belly sheen
                case 'p': return Color.FromArgb(255, 156, 138, 146);  // muted mauve-grey inner ear
                case 'b': return Color.FromArgb(255, 232, 148, 44);   // iconic British Shorthair copper-amber eye rim
                default:  return Color.FromArgb(0, 0, 0, 0);
            }
        }

        public static void DrawGridIntoBuffer(
            byte[] dest, int destW, int destH,
            string[] rows, int gridW, int gridH,
            int offsetX, int offsetY, int scale, bool flipX,
            CatCoat coat)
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
                    Color col = GetColor(ch, coat);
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

        public static readonly string[] IconGrid = new string[]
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

        public static Icon CreateTrayIcon(CatCoat coat, bool wearSantaHat)
        {
            string[] iconGrid = CatCoatModels.TransformIcon(IconGrid, coat);
            if (wearSantaHat)
                iconGrid = CatSprites.OverlayIconSantaHat(iconGrid);
            int s = 2;
            byte[] px = new byte[(16 * s) * (16 * s) * 4];
            DrawGridIntoBuffer(px, 16 * s, 16 * s, iconGrid, 16, 16, 0, 0, s, false, coat);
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
