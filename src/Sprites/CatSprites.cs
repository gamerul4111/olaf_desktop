using System;
using System.Collections.Generic;
using System.Drawing;

namespace PisicaDesktop
{
    internal static class CatSprites
    {
        public const int GridW = 44;
        public const int GridH = 34;

        // Holiday window: Dec 1 (inclusive) through Jan 1 (exclusive) => Month == 12
        public static bool IsSantaHatSeason()
        {
            return DateTime.Now.Month == 12;
        }

        // Festive Santa hat overlays baked once into the cached sprite grids (0 extra RAM / 0% extra CPU)
        private static readonly string[] SantaHatRight = new string[]
        {
            "...kkkkkk....",
            "..kRRRRRRkkk.",
            ".kRRRRRrRkffk",
            ".kRRRRrRRkFFk",
            "kkfffffffkkk.",
            ".kFFFFFFFk..."
        };

        private static readonly string[] SantaHatLeft = new string[]
        {
            "....kkkkkk...",
            ".kkkRRRRRRk..",
            "kffkRrRRRRRk.",
            "kFFkRRrRRRRk.",
            ".kkkfffffffkk",
            "...kFFFFFFFk."
        };

        // Compact 4-row Santa hat for Rear1 (where head touches y = 0) and 16x16 tray icon
        private static readonly string[] SantaHatCompact = new string[]
        {
            "..kkkkkk...",
            ".kRRRRRRkk.",
            "kRRRRrRkffk",
            "kffffffkFFk"
        };

        // Cozy compact Santa hat for curled sleeping poses (Sleep0 / Sleep1)
        private static readonly string[] SantaHatSleep = new string[]
        {
            "..kkkkk....",
            ".kRRRRRkkk.",
            "kRRRRrRkffk",
            "kffffffkFFk",
            ".kFFFFFk..."
        };

        public static string[] OverlayIconSantaHat(string[] icon16)
        {
            return OverlayFixed(icon16, SantaHatCompact, 3, 0, 16, 16);
        }

        private static string[] OverlayFixed(string[] baseLayer, string[] overlay, int ox, int oy, int w, int h)
        {
            char[][] buf = new char[h][];
            for (int y = 0; y < h; y++)
            {
                buf[y] = new char[w];
                string src = (baseLayer != null && y < baseLayer.Length) ? baseLayer[y] : "";
                for (int x = 0; x < w; x++)
                    buf[y][x] = (x < src.Length) ? src[x] : '.';
            }

            if (overlay != null)
            {
                for (int y = 0; y < overlay.Length; y++)
                {
                    int ty = y + oy;
                    if (ty < 0 || ty >= h) continue;
                    string src = overlay[y];
                    for (int x = 0; x < src.Length; x++)
                    {
                        int tx = x + ox;
                        if (tx < 0 || tx >= w) continue;
                        char ch = src[x];
                        if (ch != '.') buf[ty][tx] = ch;
                    }
                }
            }

            string[] res = new string[h];
            for (int y = 0; y < h; y++) res[y] = new string(buf[y]);
            return res;
        }

        private static string[] ComposeFrame(
            string[] body, string[] head, int ox, int oy,
            bool wearSantaHat, int hatOffsetX, bool leanLeft)
        {
            string[] frame = Compose(body, head, ox, oy);
            if (!wearSantaHat) return frame;
            string[] hat = leanLeft ? SantaHatLeft : SantaHatRight;
            return Compose(frame, hat, ox + hatOffsetX, oy - 2);
        }

        public static Bitmap RenderFrame(string[] rows, int scale, bool flipX, int topPadPixels, CatCoat coat)
        {
            int w = GridW * scale;
            int h = GridH * scale + topPadPixels;
            byte[] pixels = new byte[w * h * 4];
            SpritePalette.DrawGridIntoBuffer(pixels, w, h, rows, GridW, GridH, 0, topPadPixels, scale, flipX, coat);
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

        internal static Dictionary<string, string[]> BuildAllFrames(CatCoat coat, bool wearSantaHat)
        {
            string[] headFront          = CatCoatModels.TransformHead(CatHeads.Front, coat);
            string[] headFrontBlink     = CatCoatModels.TransformHead(CatHeads.FrontBlink, coat);
            string[] headFrontSquint    = CatCoatModels.TransformHead(CatHeads.FrontSquint, coat);
            string[] headFrontHappy     = CatCoatModels.TransformHead(CatHeads.FrontHappy, coat);
            string[] headFrontUp        = CatCoatModels.TransformHead(CatHeads.FrontUp, coat);
            string[] headFrontSurprised = CatCoatModels.TransformHead(CatHeads.FrontSurprised, coat);
            string[] headRight          = CatCoatModels.TransformHead(CatHeads.Right, coat);
            string[] headRightBlink     = CatCoatModels.TransformHead(CatHeads.RightBlink, coat);
            string[] headTurnHalf       = CatCoatModels.TransformHead(CatHeads.TurnHalf, coat);
            string[] headLookBack       = CatCoatModels.TransformHead(CatHeads.LookBack, coat);

            string[] bodyStand   = CatCoatModels.TransformBody(CatBodies.Stand,   CatCoatModels.BodyKind.Quadruped, coat);
            string[] bodyWalk0   = CatCoatModels.TransformBody(CatBodies.Walk0,   CatCoatModels.BodyKind.Quadruped, coat);
            string[] bodyWalk1   = CatCoatModels.TransformBody(CatBodies.Walk1,   CatCoatModels.BodyKind.Quadruped, coat);
            string[] bodyWalk2   = CatCoatModels.TransformBody(CatBodies.Walk2,   CatCoatModels.BodyKind.Quadruped, coat);
            string[] bodyWalk3   = bodyStand;
            string[] bodySit0    = CatCoatModels.TransformBody(CatBodies.Sit0,    CatCoatModels.BodyKind.Sitting, coat);
            string[] bodySit1    = CatCoatModels.TransformBody(CatBodies.Sit1,    CatCoatModels.BodyKind.Sitting, coat);
            string[] bodyBat0    = CatCoatModels.TransformBody(CatBodies.Bat0,    CatCoatModels.BodyKind.Sitting, coat);
            string[] bodyBat1    = CatCoatModels.TransformBody(CatBodies.Bat1,    CatCoatModels.BodyKind.Sitting, coat);
            string[] bodyLoaf0   = CatCoatModels.TransformBody(CatBodies.Loaf0,   CatCoatModels.BodyKind.Loaf, coat);
            string[] bodyLoaf1   = CatCoatModels.TransformBody(CatBodies.Loaf1,   CatCoatModels.BodyKind.Loaf, coat);
            string[] bodyLounge0 = CatCoatModels.TransformBody(CatBodies.Lounge0, CatCoatModels.BodyKind.Lounge, coat);
            string[] bodyLounge1 = CatCoatModels.TransformBody(CatBodies.Lounge1, CatCoatModels.BodyKind.Lounge, coat);
            string[] bodySleep0  = CatCoatModels.TransformBody(CatBodies.Sleep0,  CatCoatModels.BodyKind.Sleep, coat);
            string[] bodySleep1  = CatCoatModels.TransformBody(CatBodies.Sleep1,  CatCoatModels.BodyKind.Sleep, coat);
            string[] bodyGroom0  = CatCoatModels.TransformBody(CatBodies.Groom0,  CatCoatModels.BodyKind.Sitting, coat);
            string[] bodyGroom1  = CatCoatModels.TransformBody(CatBodies.Groom1,  CatCoatModels.BodyKind.Sitting, coat);
            string[] bodyDrag0   = CatCoatModels.TransformBody(CatBodies.Drag0,   CatCoatModels.BodyKind.Drag, coat);
            string[] bodyDrag1   = CatCoatModels.TransformBody(CatBodies.Drag1,   CatCoatModels.BodyKind.Drag, coat);
            string[] bodyRear0   = CatCoatModels.TransformBody(CatBodies.Rear0,   CatCoatModels.BodyKind.Rear0, coat);
            string[] bodyRear1   = CatCoatModels.TransformBody(CatBodies.Rear1,   CatCoatModels.BodyKind.Rear1, coat);

            Dictionary<string, string[]> frames = new Dictionary<string, string[]>();

            // Walking
            frames["walk_0"] = ComposeFrame(bodyWalk0, headRight, 23, 7, wearSantaHat, 4, false);
            frames["walk_1"] = ComposeFrame(bodyWalk1, headRight, 23, 6, wearSantaHat, 4, false);
            frames["walk_2"] = ComposeFrame(bodyWalk2, headRight, 23, 7, wearSantaHat, 4, false);
            frames["walk_3"] = ComposeFrame(bodyWalk3, headRight, 23, 7, wearSantaHat, 4, false);

            // Walking while looking at user
            frames["walk_look_0"] = ComposeFrame(bodyWalk0, headFront, 23, 7, wearSantaHat, 4, false);
            frames["walk_look_1"] = ComposeFrame(bodyWalk1, headFront, 23, 6, wearSantaHat, 4, false);

            // Standing + head turns
            frames["stand_right"]       = ComposeFrame(bodyStand, headRight, 23, 7, wearSantaHat, 4, false);
            frames["stand_right_blink"] = ComposeFrame(bodyStand, headRightBlink, 23, 7, wearSantaHat, 4, false);
            frames["stand_turn_half"]   = ComposeFrame(bodyStand, headTurnHalf, 23, 7, wearSantaHat, 4, false);
            frames["stand_look_front"]  = ComposeFrame(bodyStand, headFront, 23, 7, wearSantaHat, 4, false);
            frames["stand_look_blink"]  = ComposeFrame(bodyStand, headFrontBlink, 23, 7, wearSantaHat, 4, false);
            frames["stand_look_up"]     = ComposeFrame(bodyStand, headFrontUp, 23, 6, wearSantaHat, 4, false);
            frames["stand_surprised"]   = ComposeFrame(bodyStand, headFrontSurprised, 23, 6, wearSantaHat, 4, false);

            // Sitting + tail sway + head turns
            frames["sit_0"]          = ComposeFrame(bodySit0, headRight, 14, 5, wearSantaHat, 4, false);
            frames["sit_1"]          = ComposeFrame(bodySit1, headRight, 14, 5, wearSantaHat, 4, false);
            frames["sit_look_front"] = ComposeFrame(bodySit0, headFront, 13, 5, wearSantaHat, 4, false);
            frames["sit_blink"]      = ComposeFrame(bodySit0, headFrontBlink, 13, 5, wearSantaHat, 4, false);
            frames["sit_squint"]     = ComposeFrame(bodySit1, headFrontSquint, 13, 5, wearSantaHat, 4, false);
            frames["sit_look_up"]    = ComposeFrame(bodySit0, headFrontUp, 13, 4, wearSantaHat, 4, false);
            frames["sit_look_back"]  = ComposeFrame(bodySit0, headLookBack, 12, 5, wearSantaHat, 3, true);

            // Playful paw-bat
            frames["bat_0"] = ComposeFrame(bodyBat0, headRight, 14, 5, wearSantaHat, 4, false);
            frames["bat_1"] = ComposeFrame(bodyBat1, headTurnHalf, 14, 5, wearSantaHat, 4, false);

            // Loaf & Lounge
            frames["loaf_0"]   = ComposeFrame(bodyLoaf0, headFront, 21, 11, wearSantaHat, 4, false);
            frames["loaf_1"]   = ComposeFrame(bodyLoaf0, headFrontSquint, 21, 11, wearSantaHat, 4, false);
            frames["loaf_2"]   = ComposeFrame(bodyLoaf1, headFrontBlink, 21, 12, wearSantaHat, 4, false);
            frames["lounge_0"] = ComposeFrame(bodyLounge0, headFrontSquint, 23, 14, wearSantaHat, 4, false);
            frames["lounge_1"] = ComposeFrame(bodyLounge1, headFrontBlink, 23, 14, wearSantaHat, 4, false);

            // Sleep, Groom, Happy, Drag & Bipedal Hop
            frames["sleep_0"] = wearSantaHat ? Compose(bodySleep0, SantaHatSleep, 32, 18) : bodySleep0;
            frames["sleep_1"] = wearSantaHat ? Compose(bodySleep1, SantaHatSleep, 32, 19) : bodySleep1;
            frames["groom_0"] = ComposeFrame(bodyGroom0, headRight, 14, 5, wearSantaHat, 4, false);
            frames["groom_1"] = ComposeFrame(bodyGroom1, headRightBlink, 15, 7, wearSantaHat, 4, false);
            frames["happy_0"] = ComposeFrame(bodySit0, headFrontHappy, 13, 5, wearSantaHat, 4, false);
            frames["happy_1"] = ComposeFrame(bodySit1, headFrontHappy, 13, 4, wearSantaHat, 4, false);
            frames["drag_0"]  = ComposeFrame(bodyDrag0, headFrontSurprised, 12, 2, wearSantaHat, 4, false);
            frames["drag_1"]  = ComposeFrame(bodyDrag1, headFrontSurprised, 12, 2, wearSantaHat, 4, false);
            frames["rear_0"]  = wearSantaHat ? Compose(bodyRear0, SantaHatRight, 16, 3) : bodyRear0;
            frames["rear_1"]  = wearSantaHat ? Compose(bodyRear1, SantaHatCompact, 17, 0) : bodyRear1;

            return frames;
        }
    }
}
