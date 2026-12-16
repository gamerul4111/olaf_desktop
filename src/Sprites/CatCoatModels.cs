using System;

namespace PisicaDesktop
{
    // Applies coat-specific markings (Tabby stripes / M-forehead / ringed tail,
    // Tuxedo black jacket / white muzzle-bib-belly-socks, British Grey uniform plush coat)
    // onto the base pixel-art grids while keeping Olaf (base) 100% untouched.
    internal static class CatCoatModels
    {
        internal enum BodyKind
        {
            Quadruped, // Stand, Walk0..2
            Sitting,   // Sit0..1, Bat0..1, Groom0..1
            Loaf,      // Loaf0..1
            Lounge,    // Lounge0..1 (belly up)
            Sleep,     // Sleep0..1 (combined curled body + head)
            Drag,      // Drag0..1 (front dangling)
            Rear0,     // Rear0 (combined bipedal body + head, y=5..17)
            Rear1      // Rear1 (combined bipedal hop + head, y=0..12)
        }

        private static bool IsFur(char ch)
        {
            return ch == 'w' || ch == 'c' || ch == 's' || ch == 'a'
                || ch == 'g' || ch == 'm' || ch == 'd' || ch == 'e'
                || ch == 'T' || ch == 't' || ch == 'v' || ch == 'u';
        }

        private static bool IsBodyFur(char ch)
        {
            return ch == 'w' || ch == 'c' || ch == 's' || ch == 'a' || ch == 'g' || ch == 'm';
        }

        private static char[][] CloneGrid(string[] rows)
        {
            char[][] g = new char[rows.Length][];
            for (int y = 0; y < rows.Length; y++)
                g[y] = rows[y].ToCharArray();
            return g;
        }

        private static string[] ToRows(char[][] g)
        {
            string[] rows = new string[g.Length];
            for (int y = 0; y < g.Length; y++)
                rows[y] = new string(g[y]);
            return rows;
        }

        public static string[] TransformHead(string[] rows, CatCoat coat)
        {
            if (coat == CatCoat.Olaf)
                return rows;

            char[][] g = CloneGrid(rows);
            int h = g.Length;
            int w = (h > 0) ? g[0].Length : 0;

            if (coat == CatCoat.Tabby)
                PaintTabbyHeadRegion(g, 0, 0, w, h);
            else if (coat == CatCoat.Tuxedo)
                PaintTuxedoHeadRegion(g, 0, 0, w, h);
            else if (coat == CatCoat.BritishGrey)
                ApplyScottishFoldEars(g, 0, 0, w, h);

            return ToRows(g);
        }

        public static string[] TransformIcon(string[] rows, CatCoat coat)
        {
            if (coat == CatCoat.Olaf)
                return rows;

            char[][] g = CloneGrid(rows);
            int h = g.Length;
            int w = (h > 0) ? g[0].Length : 0;

            if (coat == CatCoat.Tabby)
                PaintTabbyHeadRegion(g, 0, 0, w, h);
            else if (coat == CatCoat.Tuxedo)
                PaintTuxedoHeadRegion(g, 0, 0, w, h);
            else if (coat == CatCoat.BritishGrey)
                ApplyScottishFoldEars(g, 0, 0, w, h);

            return ToRows(g);
        }

        public static string[] TransformBody(string[] rows, BodyKind kind, CatCoat coat)
        {
            if (coat == CatCoat.Olaf)
                return rows;

            if (coat == CatCoat.BritishGrey)
            {
                if (kind != BodyKind.Sleep && kind != BodyKind.Rear0 && kind != BodyKind.Rear1)
                    return rows;

                char[][] bg = CloneGrid(rows);
                if (kind == BodyKind.Sleep)
                {
                    // Sleep0 has compact sleeping head ears starting at row 20, Sleep1 at row 21
                    int earY = (bg[20][31] == 'k') ? 20 : 21;
                    ApplyScottishFoldSleepEars(bg, earY);
                }
                else if (kind == BodyKind.Rear0)
                {
                    ApplyScottishFoldEars(bg, 13, 5, 31, 11);
                }
                else if (kind == BodyKind.Rear1)
                {
                    ApplyScottishFoldEars(bg, 13, 0, 31, 6);
                }
                return ToRows(bg);
            }

            char[][] g = CloneGrid(rows);

            if (coat == CatCoat.Tabby)
                PaintTabbyBody(g, kind);
            else if (coat == CatCoat.Tuxedo)
                PaintTuxedoBody(g, kind);

            return ToRows(g);
        }

        // ============================================================
        // HEAD REGION PAINTERS (works for 19x15 heads, 16x16 icon, Sleep & Rear heads)
        // ============================================================
        private static void FindNose(char[][] g, int x0, int y0, int x1, int y1, out int noseX, out int noseY)
        {
            int sumX = 0, sumY = 0, cnt = 0;
            for (int y = y0; y < y1; y++)
            {
                for (int x = x0; x < x1; x++)
                {
                    if (g[y][x] == 'n')
                    {
                        sumX += x;
                        sumY += y;
                        cnt++;
                    }
                }
            }
            if (cnt > 0)
            {
                noseX = (int)Math.Round((double)sumX / cnt);
                noseY = (int)Math.Round((double)sumY / cnt);
            }
            else
            {
                noseX = (x0 + x1) / 2;
                noseY = y0 + ((y1 - y0) * 2) / 3;
            }
        }

        private static void PaintTabbyHeadRegion(char[][] g, int x0, int y0, int x1, int y1)
        {
            int noseX, noseY;
            FindNose(g, x0, y0, x1, y1, out noseX, out noseY);

            int regH = y1 - y0;
            int regW = x1 - x0;
            int cx = x0 + regW / 2;

            // 1. Warm tabby base: soften dark Siamese mask (m -> c/g) and creamy lower chin/muzzle
            for (int y = y0; y < y1; y++)
            {
                for (int x = x0; x < x1; x++)
                {
                    char ch = g[y][x];
                    if (ch == 'w') g[y][x] = 'c';
                    else if (ch == 'm') g[y][x] = 'g';
                    else if (ch == 'a') g[y][x] = 'c';
                }
            }

            // 2. Forehead iconic "M" tabby stripes (between ears, above eyes)
            int browY1 = Math.Max(y0 + 3, noseY - 5);
            int browY2 = browY1 + 1;
            int mCenter = (regW <= 16) ? cx : ((noseX + cx) / 2);

            for (int dy = 0; dy <= 1; dy++)
            {
                int y = browY1 + dy;
                if (y < y0 || y >= y1) continue;
                int[] cols = (dy == 0)
                    ? new int[] { mCenter - 2, mCenter, mCenter + 2 }
                    : new int[] { mCenter - 3, mCenter - 1, mCenter + 1, mCenter + 3 };

                for (int i = 0; i < cols.Length; i++)
                {
                    int x = cols[i];
                    if (x >= x0 && x < x1 && IsBodyFur(g[y][x]))
                        g[y][x] = (dy == 0 || i == 1 || i == 2) ? 'T' : 't';
                }
            }
            // Bridge center tick of M one row down if above eyes
            int browY3 = browY2 + 1;
            if (browY3 >= y0 && browY3 < noseY - 2 && browY3 < y1)
            {
                if (mCenter >= x0 && mCenter < x1 && IsBodyFur(g[browY3][mCenter]))
                    g[browY3][mCenter] = 'T';
            }

            // 3. Cheek tabby eyeliner / side stripes (2 short ticks on left & right outer cheeks)
            int[] cheekRows = new int[] { noseY - 1, noseY + 1 };
            for (int r = 0; r < cheekRows.Length; r++)
            {
                int y = cheekRows[r];
                if (y < y0 || y >= y1) continue;
                // Find leftmost and rightmost fur pixel on this row
                int leftX = -1, rightX = -1;
                for (int x = x0; x < x1; x++)
                {
                    if (g[y][x] != '.' && g[y][x] != 'k')
                    {
                        if (leftX < 0) leftX = x;
                        rightX = x;
                    }
                }
                if (leftX >= 0 && rightX - leftX >= 8)
                {
                    if (IsBodyFur(g[y][leftX])) g[y][leftX] = 'T';
                    if (leftX + 1 < rightX && IsBodyFur(g[y][leftX + 1])) g[y][leftX + 1] = 't';
                    if (IsBodyFur(g[y][rightX])) g[y][rightX] = 'T';
                    if (rightX - 1 > leftX && IsBodyFur(g[y][rightX - 1])) g[y][rightX - 1] = 't';
                }
            }

            // 4. Crisp snowy-white whisker pads & chin below/beside the terracotta-brown nose
            //    while keeping the nose bridge warm earthy brown like Misu
            for (int y = noseY; y < y1; y++)
            {
                int dy = y - noseY;
                int halfW = (dy == 0) ? 2 : (dy == 1 ? 4 : 4);
                for (int x = x0; x < x1; x++)
                {
                    char ch = g[y][x];
                    if (!IsFur(ch) || ch == 'T' || ch == 't') continue;
                    int dx = Math.Abs(x - noseX);
                    if (dy == 0 && dx <= 1)
                    {
                        // Keep immediate top bridge beside nose earthy brown; white starts at whisker pads
                        continue;
                    }
                    if (dy >= 2 && y >= y1 - 2)
                    {
                        g[y][x] = (ch == 's') ? 'a' : 'v';
                    }
                    else if (dx <= halfW)
                    {
                        g[y][x] = (dy == 0 && dx == 2) ? 'a' : 'v';
                    }
                    else if (dx == halfW + 1 && dy >= 1)
                    {
                        g[y][x] = 'a';
                    }
                }
            }

            // Subtle pale agouti ticking dots above eyes & ears like Misu
            if (regH >= 12 && noseY - 3 >= y0)
            {
                int y = noseY - 3;
                for (int x = x0; x < x1; x++)
                {
                    if (g[y][x] == 'c' && Math.Abs(x - mCenter) == 2)
                        g[y][x] = 'w';
                }
            }
        }

        private static void PaintTuxedoHeadRegion(char[][] g, int x0, int y0, int x1, int y1)
        {
            int noseX, noseY;
            FindNose(g, x0, y0, x1, y1, out noseX, out noseY);
            int cx = x0 + (x1 - x0) / 2;

            // 1. Oreo's face is sleek jet black (including cheeks, forehead & chin!)
            for (int y = y0; y < y1; y++)
            {
                for (int x = x0; x < x1; x++)
                {
                    char ch = g[y][x];
                    if (ch == 'w') g[y][x] = 'g';
                    else if (ch == 'a' || ch == 'g' || ch == 's') g[y][x] = 'c';
                    else if (ch == 'm') g[y][x] = 'd';
                }
            }

            // 2. Oreo's signature asymmetric white spot: tiny white streak on the right edge of the
            //    nose bridge + cute round white cheek-pad spot ONLY on one side of the black nose!
            //    (When looking left/back, keep the spot on the visible side toward face center.)
            int side = (noseX < cx - 2) ? -1 : 1;

            // Tiny white teardrop just above-right of the black nose (1 pixel)
            int tipY = noseY - 1;
            int tipX = noseX + side;
            if (tipY >= y0 && tipY < y1 && tipX >= x0 && tipX < x1 && IsFur(g[tipY][tipX]))
                g[tipY][tipX] = 'v';

            // Main cute round white muzzle-pad spot beside/below the nose on that one side only
            for (int dy = 0; dy <= 2; dy++)
            {
                int y = noseY + dy;
                if (y < y0 || y >= y1) continue;
                int minOff = (dy == 0) ? 1 : (dy == 1 ? 1 : 1);
                int maxOff = (dy == 0) ? 2 : (dy == 1 ? 3 : 2);
                for (int off = minOff; off <= maxOff; off++)
                {
                    int x = noseX + side * off;
                    if (x < x0 || x >= x1) continue;
                    char ch = g[y][x];
                    // Never overwrite eyes (K, W, b), nose (n), or outline (k)
                    if (!IsFur(ch)) continue;
                    g[y][x] = (dy == 2 || off == maxOff && dy == 0) ? 'u' : 'v';
                }
            }
        }

        // ============================================================
        // PUPPY (SCOTTISH FOLD) FOLDED EARS SCULPTOR
        // ============================================================
        // Replaces the tall pointed ears (top 5 rows of any head region) with
        // rounded, folded-down Scottish Fold ear flaps hugging an owl-round head dome.
        private static void ApplyScottishFoldEars(char[][] g, int x0, int y0, int x1, int y1)
        {
            int h = g.Length;
            int w = (h > 0) ? g[0].Length : 0;
            int r0 = y0;
            int r1 = y0 + 1;
            int r2 = y0 + 2;
            int r3 = y0 + 3;
            int r4 = y0 + 4;
            if (r4 >= h || r4 >= y1) return;

            // Detect the horizontal span of the existing ear base on row r3 (e.g. "kedekkkkkkkkedek")
            int left = -1;
            int right = -1;
            for (int x = Math.Max(0, x0); x < Math.Min(w, x1); x++)
            {
                if (g[r3][x] == 'k' || g[r3][x] == 'e' || g[r3][x] == 'd')
                {
                    if (left < 0) left = x;
                    right = x;
                }
            }
            if (left < 0 || right - left < 10) return;

            // Clear tall pointed ear tips on rows r0 and r1
            for (int y = r0; y <= r1; y++)
            {
                for (int x = Math.Max(0, x0); x < Math.Min(w, x1); x++)
                {
                    char ch = g[y][x];
                    if (ch == 'k' || ch == 'e' || ch == 'd' || ch == 'p')
                        g[y][x] = '.';
                }
            }

            // Clear row r2 ear walls inside head region (preserving any adjacent body pixels in Sleep)
            for (int x = left; x <= right; x++)
            {
                char ch = g[r2][x];
                if (ch == 'k' || ch == 'e' || ch == 'd')
                    g[r2][x] = '.';
            }

            // Sculpt round Scottish Fold dome on row r2 (between the folded ears)
            int domeL = left + 3;
            int domeR = right - 3;
            for (int x = domeL; x <= domeR; x++)
                g[r2][x] = 'k';

            // Sculpt top crease of the folded-over ear flaps + plush forehead on row r3
            g[r3][left] = '.';
            g[r3][left + 1] = 'k';
            g[r3][left + 2] = 'k';
            g[r3][left + 3] = 'k';
            for (int x = left + 4; x <= right - 4; x++)
                g[r3][x] = (x == left + 4 || x == right - 4) ? 'w' : 'c';
            g[r3][right - 3] = 'k';
            g[r3][right - 2] = 'k';
            g[r3][right - 1] = 'k';
            g[r3][right] = '.';

            // Sculpt downward-folded triangular ear flaps hugging the upper temples on row r4
            // Left folded flap: k d e k (curving downward & tucked into the round cheek)
            // Right folded flap: k e d k
            g[r4][left] = 'k';
            g[r4][left + 1] = 'd';
            g[r4][left + 2] = 'e';
            g[r4][left + 3] = 'k';
            for (int x = left + 4; x <= right - 4; x++)
            {
                if (g[r4][x] == 'p' || g[r4][x] == 'd' || g[r4][x] == 'k' || g[r4][x] == '.')
                    g[r4][x] = 'c';
            }
            g[r4][right - 3] = 'k';
            g[r4][right - 2] = 'e';
            g[r4][right - 1] = 'd';
            g[r4][right] = 'k';

            // Soft folded ear tip crease on row r5 outer corners (only touches outer 2px, never eyes!)
            int r5 = y0 + 5;
            if (r5 < h && r5 < y1)
            {
                if (left + 1 < right - 1)
                {
                    if (g[r5][left] == '.') g[r5][left] = 'k';
                    if (g[r5][left + 1] == 'k' || g[r5][left + 1] == 'a') g[r5][left + 1] = 'k';
                    if (g[r5][right] == '.') g[r5][right] = 'k';
                    if (g[r5][right - 1] == 'k' || g[r5][right - 1] == 'a') g[r5][right - 1] = 'k';
                }
            }
        }

        // Dedicated folded-ear sculptor for the compact 3-row sleeping head (Sleep0 & Sleep1)
        private static void ApplyScottishFoldSleepEars(char[][] g, int y0)
        {
            int r0 = y0;
            int r1 = y0 + 1;
            int r2 = y0 + 2;
            int r3 = y0 + 3;
            if (r3 >= g.Length) return;

            // Detect ear span on row r2 ("kedkkkkkkdek", cols 30..41)
            int left = -1;
            int right = -1;
            for (int x = 29; x < g[r2].Length; x++)
            {
                if (g[r2][x] == 'k' || g[r2][x] == 'e' || g[r2][x] == 'd')
                {
                    if (left < 0) left = x;
                    right = x;
                }
            }
            if (left < 0 || right - left < 8) return;

            // Clear pointed tips on row r0
            for (int x = left; x <= right; x++)
                if (g[r0][x] == 'k' || g[r0][x] == 'e' || g[r0][x] == 'd') g[r0][x] = '.';

            // Row r1: clear tall ears, draw round head dome between folded ears
            for (int x = left; x <= right; x++)
                if (g[r1][x] == 'k' || g[r1][x] == 'e' || g[r1][x] == 'd') g[r1][x] = '.';
            for (int x = left + 2; x <= right - 2; x++)
                g[r1][x] = 'k';

            // Row r2: folded ear crease edges + plush dome forehead
            g[r2][left] = 'k';
            g[r2][left + 1] = 'k';
            g[r2][left + 2] = 'k';
            for (int x = left + 3; x <= right - 3; x++)
                g[r2][x] = (x == left + 3 || x == right - 3) ? 'w' : 'c';
            g[r2][right - 2] = 'k';
            g[r2][right - 1] = 'k';
            g[r2][right] = 'k';

            // Row r3: tucked downward ear flaps hugging the sleeping cheeks
            int r3Left = (g[r3][left] == 'w') ? left + 1 : left;
            int r3Right = r3Left + (right - left);
            if (r3Right < g[r3].Length)
            {
                g[r3][r3Left] = 'k';
                g[r3][r3Left + 1] = 'd';
                g[r3][r3Left + 2] = 'e';
                g[r3][r3Left + 3] = 'k';
                for (int x = r3Left + 4; x <= r3Right - 4; x++)
                    if (g[r3][x] == 'p' || g[r3][x] == 'd' || g[r3][x] == 'k') g[r3][x] = 'c';
                g[r3][r3Right - 3] = 'k';
                g[r3][r3Right - 2] = 'e';
                g[r3][r3Right - 1] = 'd';
                g[r3][r3Right] = 'k';
            }
        }

        // ============================================================
        // TABBY BODY PAINTER (stripes, ringed tail, leg bands, creamy belly/toes)
        // ============================================================
        private static void PaintTabbyBody(char[][] g, BodyKind kind)
        {
            int h = g.Length;
            int w = g[0].Length;

            if (kind == BodyKind.Sleep)
            {
                // Curled body left/mid (cols 4..30) + sleeping head right (cols 30..43, rows 19..31)
                PaintTabbyBackStripes(g, 7, 29, 20, 27, 4, true);
                // Creamy underside & tucked paws
                for (int y = 26; y <= 31; y++)
                    for (int x = 22; x <= 30; x++)
                        if (g[y][x] == 'd' || g[y][x] == 'm') g[y][x] = (y >= 29) ? 'a' : 'g';
                PaintTabbyHeadRegion(g, 30, 19, 44, 31);
                return;
            }

            if (kind == BodyKind.Rear0 || kind == BodyKind.Rear1)
            {
                int headY0 = (kind == BodyKind.Rear0) ? 5 : 0;
                int headY1 = (kind == BodyKind.Rear0) ? 18 : 13;
                int bodyY0 = headY1;

                PaintTabbyHeadRegion(g, 13, headY0, 31, headY1);

                // Creamy chest/belly (`w` -> `v`), striped flanks & arms & hind legs
                for (int y = bodyY0; y < h; y++)
                {
                    for (int x = 0; x < w; x++)
                    {
                        char ch = g[y][x];
                        if (ch == 'w') g[y][x] = 'v';
                        else if (ch == 's') g[y][x] = 'a';
                        else if (ch == 'm') g[y][x] = 'g';
                        else if (ch == 'd' || ch == 'e')
                        {
                            // Keep paw tips creamy-tan on bottom rows or arm ends, stripes on limbs
                            if ((y == 31 || y == 32) || (kind == BodyKind.Rear0 && (x <= 8 || x >= 35)))
                                g[y][x] = 'a';
                            else
                                g[y][x] = 'c';
                        }
                    }
                }
                // Vertical tabby rings on outstretched horizontal arms (Rear0), horizontal bands on raised arms (Rear1)
                if (kind == BodyKind.Rear0)
                {
                    for (int x = 8; x <= 16; x += 2)
                        for (int y = 19; y <= 21; y++)
                            if (g[y][x] == 'c' || g[y][x] == 'g') g[y][x] = 'T';
                    for (int x = 28; x <= 36; x += 2)
                        for (int y = 19; y <= 21; y++)
                            if (g[y][x] == 'c' || g[y][x] == 'g') g[y][x] = 'T';
                }
                else
                {
                    PaintHorizontalBands(g, 7, 13, 9, 13, 2);
                    PaintHorizontalBands(g, 31, 37, 9, 13, 2);
                }
                // Flank & leg stripes
                PaintHorizontalBands(g, 12, 18, bodyY0 + 3, 30, 3);
                PaintHorizontalBands(g, 26, 32, bodyY0 + 3, 30, 3);
                return;
            }

            if (kind == BodyKind.Lounge)
            {
                // Belly-up: keep exposed belly (`w`) creamy-warm `v`/`a`!
                for (int y = 0; y < h; y++)
                {
                    for (int x = 0; x < w; x++)
                    {
                        char ch = g[y][x];
                        if (ch == 'w') g[y][x] = 'v';
                        else if (ch == 'm') g[y][x] = 'c';
                        else if (ch == 'd') g[y][x] = 'a'; // cute cream paw pads/toes up in the air!
                    }
                }
                // Ringed tail on far left (cols 2..9, rows 21..28)
                PaintRingedTail(g, 2, 9, 21, 28);
                // Flank tabby stripes below belly (rows 27..31, cols 8..34)
                PaintTabbyBackStripes(g, 8, 33, 27, 31, 4, false);
                return;
            }

            if (kind == BodyKind.Drag)
            {
                // Dangling front view: creamy belly center, horizontal tabby flank & arm stripes, ringed tail
                for (int y = 14; y < h; y++)
                {
                    for (int x = 0; x < w; x++)
                    {
                        char ch = g[y][x];
                        if (ch == 'w') g[y][x] = 'v';
                        else if (ch == 'm') g[y][x] = 'c';
                        else if (ch == 'e') g[y][x] = 'a';
                        else if (ch == 'd') g[y][x] = (y == 21 || y == 29 || y == 30) ? 'a' : 'g';
                    }
                }
                // Creamy center chest/belly column (cols 18..25, rows 16..24)
                for (int y = 16; y <= 24; y++)
                    for (int x = 18; x <= 25; x++)
                        if (g[y][x] == 'c' || g[y][x] == 's') g[y][x] = (x == 18 || x == 25 || y == 24) ? 'a' : 'v';

                // Striped arms & legs (gentler 3-row spacing so paws stay creamy)
                PaintHorizontalBands(g, 10, 17, 17, 29, 3);
                PaintHorizontalBands(g, 26, 34, 17, 29, 3);
                // Ringed hanging tail center (cols 20..26, rows 26..31)
                PaintRingedTail(g, 20, 26, 26, 31);
                return;
            }

            // Quadruped, Sitting, Loaf:
            // Normalize paws from dark colorpoint to warm tabby legs + creamy toes
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    char ch = g[y][x];
                    if (ch == 'm') g[y][x] = 'c';
                    else if (ch == 'd') g[y][x] = (y >= 30) ? 'a' : 'g';
                    else if (ch == 'e') g[y][x] = 'a';
                }
            }

            if (kind == BodyKind.Quadruped)
            {
                // Ringed upright tail on left (cols 0..8, rows 10..18)
                PaintRingedTail(g, 0, 8, 10, 18);
                // Mackerel stripes across the back & flanks
                PaintTabbyBackStripes(g, 8, 32, 16, 24, 4, true);
                // Creamy chest peek & belly edge
                for (int y = 20; y <= 25; y++)
                    for (int x = 29; x <= 35; x++)
                        if (g[y][x] == 'c' || g[y][x] == 'w') g[y][x] = 'a';
                // Leg bands (rows 26..29)
                PaintHorizontalBands(g, 4, 34, 26, 29, 2);
            }
            else if (kind == BodyKind.Sitting)
            {
                // Ringed tail on left (cols 3..10, rows 19..29)
                PaintRingedTail(g, 3, 10, 19, 29);
                // Curved tabby stripes down the sitting back & haunch (cols 10..24, rows 17..29)
                PaintSittingTabbyStripes(g);
                // Creamy chest bib on front (cols 25..32, rows 19..25)
                for (int y = 19; y <= 25; y++)
                    for (int x = 26; x <= 32; x++)
                        if (g[y][x] == 'c' || g[y][x] == 'w') g[y][x] = (x == 26) ? 'a' : 'v';
                // Front leg & raised paw stripes
                PaintHorizontalBands(g, 22, 41, 20, 29, 2);
            }
            else if (kind == BodyKind.Loaf)
            {
                // Classic tabby stripes arched across the loaf back (cols 5..29, rows 19..29)
                PaintTabbyBackStripes(g, 6, 28, 19, 28, 4, true);
                // Creamy chest above tucked paws
                for (int y = 24; y <= 28; y++)
                    for (int x = 27; x <= 33; x++)
                        if (g[y][x] == 'c' || g[y][x] == 'g') g[y][x] = 'a';
            }
        }

        private static void PaintTabbyBackStripes(char[][] g, int xStart, int xEnd, int yStart, int yEnd, int spacing, bool topDown)
        {
            int h = g.Length;
            int w = g[0].Length;
            for (int stripeX = xStart + 2; stripeX <= xEnd - 1; stripeX += spacing)
            {
                for (int y = Math.Max(0, yStart); y <= Math.Min(h - 1, yEnd); y++)
                {
                    // Gentle organic curve so stripes follow cat's ribcage
                    int curve = topDown ? ((y - yStart) / 3) : 0;
                    int x = stripeX - curve;
                    if (x < 0 || x >= w) continue;
                    char ch = g[y][x];
                    if (ch == 'c' || ch == 'w' || ch == 'g')
                    {
                        g[y][x] = 'T';
                        if (x + 1 < w && (g[y][x + 1] == 'c' || g[y][x + 1] == 'w') && ((y + stripeX) % 2 == 0))
                            g[y][x + 1] = 't';
                    }
                }
            }
        }

        private static void PaintSittingTabbyStripes(char[][] g)
        {
            // Diagonal-curved mackerel stripes across the sitting back & hip
            int[] stripeStartsY = new int[] { 17, 21, 25 };
            for (int s = 0; s < stripeStartsY.Length; s++)
            {
                int sy = stripeStartsY[s];
                for (int step = 0; step < 9; step++)
                {
                    int x = 11 + step;
                    int y = sy + (step / 3);
                    if (y < 0 || y >= g.Length || x < 0 || x >= g[0].Length) continue;
                    char ch = g[y][x];
                    if (ch == 'c' || ch == 'w' || ch == 's')
                    {
                        g[y][x] = 'T';
                        if (y + 1 < g.Length && (g[y + 1][x] == 'c' || g[y + 1][x] == 'w') && step < 6)
                            g[y + 1][x] = 't';
                    }
                }
            }
        }

        private static void PaintRingedTail(char[][] g, int x0, int x1, int y0, int y1)
        {
            int h = g.Length;
            int w = g[0].Length;
            for (int y = Math.Max(0, y0); y <= Math.Min(h - 1, y1); y++)
            {
                if (y % 2 != 0) continue;
                for (int x = Math.Max(0, x0); x <= Math.Min(w - 1, x1); x++)
                {
                    char ch = g[y][x];
                    if (ch == 'c' || ch == 'g' || ch == 'm' || ch == 'a')
                        g[y][x] = 'T';
                }
            }
        }

        private static void PaintHorizontalBands(char[][] g, int x0, int x1, int y0, int y1, int step)
        {
            int h = g.Length;
            int w = g[0].Length;
            for (int y = Math.Max(0, y0); y <= Math.Min(h - 1, y1); y += step)
            {
                for (int x = Math.Max(0, x0); x <= Math.Min(w - 1, x1); x++)
                {
                    char ch = g[y][x];
                    if (ch == 'c' || ch == 'g')
                        g[y][x] = 'T';
                }
            }
        }

        // ============================================================
        // TUXEDO BODY PAINTER (glossy black jacket, white bib/belly & 4 white socks)
        // ============================================================
        private static void PaintTuxedoBody(char[][] g, BodyKind kind)
        {
            int h = g.Length;
            int w = g[0].Length;

            if (kind == BodyKind.Sleep)
            {
                // Body left/mid: glossy black jacket (w -> g), white tucked paws (d -> v)
                for (int y = 19; y < h; y++)
                {
                    for (int x = 0; x < 31; x++)
                    {
                        char ch = g[y][x];
                        if (ch == 'w') g[y][x] = 'g';
                        else if (ch == 'd') g[y][x] = 'v'; // crisp white tucked paws!
                        else if (ch == 'm' && x >= 22 && y >= 27) g[y][x] = 'u';
                        else if (ch == 'a' || ch == 'g') g[y][x] = 'c';
                    }
                }
                PaintTuxedoHeadRegion(g, 30, 19, 44, 31);
                return;
            }

            if (kind == BodyKind.Rear0 || kind == BodyKind.Rear1)
            {
                int headY0 = (kind == BodyKind.Rear0) ? 5 : 0;
                int headY1 = (kind == BodyKind.Rear0) ? 18 : 13;
                PaintTuxedoHeadRegion(g, 13, headY0, 31, headY1);

                // Body: white shirt-front belly (`w` -> `v`), crisp white mittens & ankle socks, glossy black coat!
                for (int y = headY1; y < h; y++)
                {
                    for (int x = 0; x < w; x++)
                    {
                        char ch = g[y][x];
                        if (ch == 'w') g[y][x] = 'v';
                        else if (ch == 's') g[y][x] = 'u';
                        else if (ch == 'e') g[y][x] = 'u';
                        else if (ch == 'd')
                        {
                            // White gloves on outstretched arms (y <= 22) and white ankle socks (y >= 30)
                            bool isMittenOrSock = (y <= 22) || (y >= 30);
                            g[y][x] = isMittenOrSock ? 'v' : 'c';
                        }
                        else if (ch == 'a' || ch == 'g') g[y][x] = 'c';
                        else if (ch == 'm') g[y][x] = 'd';
                    }
                }
                // Rear1 has raised paws in rows 8..12 outside the head (cols 7..12 and 31..37)
                if (kind == BodyKind.Rear1)
                {
                    for (int y = 8; y <= 13; y++)
                    {
                        for (int x = 6; x < w; x++)
                        {
                            if (x >= 13 && x <= 30) continue;
                            char ch = g[y][x];
                            if (ch == 'd') g[y][x] = 'v';
                            else if (ch == 'm') g[y][x] = 'u';
                            else if (ch == 'g') g[y][x] = 'c';
                        }
                    }
                }
                return;
            }

            if (kind == BodyKind.Lounge)
            {
                // Belly-up Tuxedo: exposed fluffy white belly (`w` -> `v`), white socks (`d` -> `v`), black sides & tail!
                for (int y = 0; y < h; y++)
                {
                    for (int x = 0; x < w; x++)
                    {
                        char ch = g[y][x];
                        if (ch == 'w') g[y][x] = 'v';
                        else if (ch == 'd') g[y][x] = 'v';
                        else if (ch == 'a' || ch == 'g') g[y][x] = 'c';
                        else if (ch == 'm') g[y][x] = 'd';
                    }
                }
                // Subtle glossy sheen on tail tip (left)
                PaintTuxedoWhiteTailTip(g, 3, 7, 22, 23);
                return;
            }

            // All other standalone bodies (Quadruped, Sitting, Loaf, Drag):
            // 1. Sleek black jacket (`w` -> glossy `g`, `c`/`a`/`g` -> black `c`), AND
            //    crisp white ankle socks/mittens on the paws only (upper legs stay sleek black!).
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    char ch = g[y][x];
                    if (ch == 'w') g[y][x] = 'g';
                    else if (ch == 'e') g[y][x] = 'u';
                    else if (ch == 'd')
                    {
                        bool isSock;
                        if (kind == BodyKind.Quadruped)
                            isSock = (y >= 29);
                        else if (kind == BodyKind.Sitting)
                            isSock = (y >= 29) || (x >= 32); // bottom front paws + raised bat/groom paw!
                        else if (kind == BodyKind.Drag)
                            isSock = (y == 21 || y == 22 || y >= 29); // front mittens + hind socks
                        else
                            isSock = true; // Loaf tucked paws
                        g[y][x] = isSock ? 'v' : 'c';
                    }
                    else if (ch == 'a' || ch == 'g') g[y][x] = 'c';
                    else if (ch == 'm') g[y][x] = 'd';
                }
            }

            // 2. Crisp white tuxedo chest bib ("plastron") & belly strip
            if (kind == BodyKind.Quadruped)
            {
                // White front chest bib (cols 28..35, rows 19..24)
                for (int y = 19; y <= 24; y++)
                    for (int x = 28; x <= 35; x++)
                        if (g[y][x] == 'c' || g[y][x] == 'g' || g[y][x] == 's')
                            g[y][x] = (x == 28) ? 'u' : 'v';

                // Subtle white belly strip along underside (`s` rows 24..26)
                for (int y = 24; y <= 26; y++)
                    for (int x = 14; x <= 26; x++)
                        if (g[y][x] == 's') g[y][x] = (y == 24) ? 'u' : 'v';

                // Cute tiny white tail-tip dip (top 2 rows of tail)
                PaintTuxedoWhiteTailTip(g, 0, 7, 10, 12);
            }
            else if (kind == BodyKind.Sitting)
            {
                // Elegant white chest bib down the front of the sitting cat
                for (int y = 18; y <= 26; y++)
                {
                    int xMin = (y <= 20) ? 26 : 25;
                    for (int x = xMin; x <= 32; x++)
                    {
                        if (g[y][x] == 'c' || g[y][x] == 'g')
                            g[y][x] = (x == xMin) ? 'u' : 'v';
                    }
                }
                // Cute white tail tip on left
                PaintTuxedoWhiteTailTip(g, 3, 8, 19, 21);
                PaintTuxedoWhiteTailTip(g, 4, 7, 26, 27);
            }
            else if (kind == BodyKind.Loaf)
            {
                // White shirt bib tucked neatly above the white loaf paws
                for (int y = 23; y <= 28; y++)
                    for (int x = 25; x <= 33; x++)
                        if (g[y][x] == 'c' || g[y][x] == 'g')
                            g[y][x] = (x == 25 || y == 23) ? 'u' : 'v';
            }
            else if (kind == BodyKind.Drag)
            {
                // White tuxedo shirt front & belly down center of dangling torso
                for (int y = 15; y <= 25; y++)
                    for (int x = 18; x <= 25; x++)
                        if (g[y][x] == 'c' || g[y][x] == 'g' || g[y][x] == 's')
                            g[y][x] = (x == 18 || x == 25 || y == 25) ? 'u' : 'v';
                // Tiny white tip on bottom of hanging tail
                PaintTuxedoWhiteTailTip(g, 20, 26, 29, 30);
            }
        }

        private static void PaintTuxedoWhiteTailTip(char[][] g, int x0, int x1, int y0, int y1)
        {
            int h = g.Length;
            int w = g[0].Length;
            for (int y = Math.Max(0, y0); y <= Math.Min(h - 1, y1); y++)
            {
                for (int x = Math.Max(0, x0); x <= Math.Min(w - 1, x1); x++)
                {
                    if (g[y][x] == 'd') g[y][x] = 'v';
                }
            }
        }
    }
}
