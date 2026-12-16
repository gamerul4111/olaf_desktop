using System.Collections.Generic;
using System.Drawing;

namespace PisicaDesktop
{
    internal static class CatSprites
    {
        public const int GridW = 44;
        public const int GridH = 34;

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

        internal static Dictionary<string, string[]> BuildAllFrames(CatCoat coat)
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
            frames["walk_0"] = Compose(bodyWalk0, headRight, 23, 7);
            frames["walk_1"] = Compose(bodyWalk1, headRight, 23, 6);
            frames["walk_2"] = Compose(bodyWalk2, headRight, 23, 7);
            frames["walk_3"] = Compose(bodyWalk3, headRight, 23, 7);

            // Walking while looking at user
            frames["walk_look_0"] = Compose(bodyWalk0, headFront, 23, 7);
            frames["walk_look_1"] = Compose(bodyWalk1, headFront, 23, 6);

            // Standing + head turns
            frames["stand_right"]       = Compose(bodyStand, headRight, 23, 7);
            frames["stand_right_blink"] = Compose(bodyStand, headRightBlink, 23, 7);
            frames["stand_turn_half"]   = Compose(bodyStand, headTurnHalf, 23, 7);
            frames["stand_look_front"]  = Compose(bodyStand, headFront, 23, 7);
            frames["stand_look_blink"]  = Compose(bodyStand, headFrontBlink, 23, 7);
            frames["stand_look_up"]     = Compose(bodyStand, headFrontUp, 23, 6);
            frames["stand_surprised"]   = Compose(bodyStand, headFrontSurprised, 23, 6);

            // Sitting + tail sway + head turns
            frames["sit_0"]          = Compose(bodySit0, headRight, 14, 5);
            frames["sit_1"]          = Compose(bodySit1, headRight, 14, 5);
            frames["sit_look_front"] = Compose(bodySit0, headFront, 13, 5);
            frames["sit_blink"]      = Compose(bodySit0, headFrontBlink, 13, 5);
            frames["sit_squint"]     = Compose(bodySit1, headFrontSquint, 13, 5);
            frames["sit_look_up"]    = Compose(bodySit0, headFrontUp, 13, 4);
            frames["sit_look_back"]  = Compose(bodySit0, headLookBack, 12, 5);

            // Playful paw-bat
            frames["bat_0"] = Compose(bodyBat0, headRight, 14, 5);
            frames["bat_1"] = Compose(bodyBat1, headTurnHalf, 14, 5);

            // Loaf & Lounge
            frames["loaf_0"]   = Compose(bodyLoaf0, headFront, 21, 11);
            frames["loaf_1"]   = Compose(bodyLoaf0, headFrontSquint, 21, 11);
            frames["loaf_2"]   = Compose(bodyLoaf1, headFrontBlink, 21, 12);
            frames["lounge_0"] = Compose(bodyLounge0, headFrontSquint, 23, 14);
            frames["lounge_1"] = Compose(bodyLounge1, headFrontBlink, 23, 14);

            // Sleep, Groom, Happy, Drag & Bipedal Hop
            frames["sleep_0"] = bodySleep0;
            frames["sleep_1"] = bodySleep1;
            frames["groom_0"] = Compose(bodyGroom0, headRight, 14, 5);
            frames["groom_1"] = Compose(bodyGroom1, headRightBlink, 15, 7);
            frames["happy_0"] = Compose(bodySit0, headFrontHappy, 13, 5);
            frames["happy_1"] = Compose(bodySit1, headFrontHappy, 13, 4);
            frames["drag_0"]  = Compose(bodyDrag0, headFrontSurprised, 12, 2);
            frames["drag_1"]  = Compose(bodyDrag1, headFrontSurprised, 12, 2);
            frames["rear_0"]  = bodyRear0;
            frames["rear_1"]  = bodyRear1;

            return frames;
        }
    }
}
