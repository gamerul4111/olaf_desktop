using System.Collections.Generic;
using System.Drawing;

namespace PisicaDesktop
{
    public static class CatSprites
    {
        public const int GridW = 44;
        public const int GridH = 34;

        public static Bitmap RenderFrame(string[] rows, int scale, bool flipX, int topPadPixels)
        {
            int w = GridW * scale;
            int h = GridH * scale + topPadPixels;
            byte[] pixels = new byte[w * h * 4];
            SpritePalette.DrawGridIntoBuffer(pixels, w, h, rows, GridW, GridH, 0, topPadPixels, scale, flipX);
            return SpritePalette.BytesToBitmap(pixels, w, h);
        }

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

        public static Dictionary<string, string[]> BuildAllFrames()
        {
            Dictionary<string, string[]> frames = new Dictionary<string, string[]>();

            // Walking
            frames["walk_0"] = Compose(CatBodies.Walk0, CatHeads.Right, 23, 7);
            frames["walk_1"] = Compose(CatBodies.Walk1, CatHeads.Right, 23, 6);
            frames["walk_2"] = Compose(CatBodies.Walk2, CatHeads.Right, 23, 7);
            frames["walk_3"] = Compose(CatBodies.Walk3, CatHeads.Right, 23, 7);

            // Walking while looking at user
            frames["walk_look_0"] = Compose(CatBodies.Walk0, CatHeads.Front, 23, 7);
            frames["walk_look_1"] = Compose(CatBodies.Walk1, CatHeads.Front, 23, 6);

            // Standing + head turns
            frames["stand_right"]       = Compose(CatBodies.Stand, CatHeads.Right, 23, 7);
            frames["stand_right_blink"] = Compose(CatBodies.Stand, CatHeads.RightBlink, 23, 7);
            frames["stand_turn_half"]   = Compose(CatBodies.Stand, CatHeads.TurnHalf, 23, 7);
            frames["stand_look_front"]  = Compose(CatBodies.Stand, CatHeads.Front, 23, 7);
            frames["stand_look_blink"]  = Compose(CatBodies.Stand, CatHeads.FrontBlink, 23, 7);
            frames["stand_look_up"]     = Compose(CatBodies.Stand, CatHeads.FrontUp, 23, 6);
            frames["stand_surprised"]   = Compose(CatBodies.Stand, CatHeads.FrontSurprised, 23, 6);

            // Sitting + tail sway + head turns
            frames["sit_0"]          = Compose(CatBodies.Sit0, CatHeads.Right, 14, 5);
            frames["sit_1"]          = Compose(CatBodies.Sit1, CatHeads.Right, 14, 5);
            frames["sit_look_front"] = Compose(CatBodies.Sit0, CatHeads.Front, 13, 5);
            frames["sit_blink"]      = Compose(CatBodies.Sit0, CatHeads.FrontBlink, 13, 5);
            frames["sit_squint"]     = Compose(CatBodies.Sit1, CatHeads.FrontSquint, 13, 5);
            frames["sit_look_up"]    = Compose(CatBodies.Sit0, CatHeads.FrontUp, 13, 4);
            frames["sit_look_back"]  = Compose(CatBodies.Sit0, CatHeads.LookBack, 12, 5);

            // Playful paw-bat
            frames["bat_0"] = Compose(CatBodies.Bat0, CatHeads.Right, 14, 5);
            frames["bat_1"] = Compose(CatBodies.Bat1, CatHeads.TurnHalf, 14, 5);

            // Loaf & Lounge
            frames["loaf_0"]   = Compose(CatBodies.Loaf0, CatHeads.Front, 21, 11);
            frames["loaf_1"]   = Compose(CatBodies.Loaf0, CatHeads.FrontSquint, 21, 11);
            frames["loaf_2"]   = Compose(CatBodies.Loaf1, CatHeads.FrontBlink, 21, 12);
            frames["lounge_0"] = Compose(CatBodies.Lounge0, CatHeads.FrontSquint, 23, 14);
            frames["lounge_1"] = Compose(CatBodies.Lounge1, CatHeads.FrontBlink, 23, 14);

            // Sleep, Groom, Happy, Drag & Bipedal Hop
            frames["sleep_0"] = CatBodies.Sleep0;
            frames["sleep_1"] = CatBodies.Sleep1;
            frames["groom_0"] = Compose(CatBodies.Groom0, CatHeads.Right, 14, 5);
            frames["groom_1"] = Compose(CatBodies.Groom1, CatHeads.RightBlink, 15, 7);
            frames["happy_0"] = Compose(CatBodies.Sit0, CatHeads.FrontHappy, 13, 5);
            frames["happy_1"] = Compose(CatBodies.Sit1, CatHeads.FrontHappy, 13, 4);
            frames["drag_0"]  = Compose(CatBodies.Drag0, CatHeads.FrontSurprised, 12, 2);
            frames["drag_1"]  = Compose(CatBodies.Drag1, CatHeads.FrontSurprised, 12, 2);
            frames["rear_0"]  = CatBodies.Rear0;
            frames["rear_1"]  = CatBodies.Rear1;

            return frames;
        }
    }
}
