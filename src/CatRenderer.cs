using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;

namespace PisicaDesktop
{
    // Pre-caches scaled HBITMAPs for zero-allocation steady-state rendering and
    // uses a pure managed premultiplied BGRA scratch buffer when particles are active.
    internal sealed class CatRenderer : IDisposable
    {
        private Dictionary<string, string[]> _rawFrames;
        private readonly Dictionary<string, IntPtr> _hbitmapsRight = new Dictionary<string, IntPtr>();
        private readonly Dictionary<string, IntPtr> _hbitmapsLeft = new Dictionary<string, IntPtr>();

        private byte[] _compositeBytes;
        private Bitmap _compositeBitmap;
        private IntPtr _memDC = IntPtr.Zero;

        private string _renderedFrame;
        private bool _renderedFlip;
        private int _renderedX = int.MinValue;
        private int _renderedY = int.MinValue;
        private bool _renderedHadParticles;

        public int Scale { get; private set; }
        public CatCoat Coat { get; private set; }
        public bool WearSantaHat { get; private set; }
        public int WindowWidth { get; private set; }
        public int WindowHeight { get; private set; }
        public int ParticleHeadroom { get; private set; }

        public CatRenderer(int initialScale, CatCoat initialCoat, bool initialSantaHat)
        {
            IntPtr screenDc = NativeMethods.GetDC(IntPtr.Zero);
            _memDC = NativeMethods.CreateCompatibleDC(screenDc);
            NativeMethods.ReleaseDC(IntPtr.Zero, screenDc);

            RebuildCache(initialScale, initialCoat, initialSantaHat);
        }

        public void RebuildCache(int scale, CatCoat coat, bool wearSantaHat)
        {
            ClearCache();
            Scale = scale;
            Coat = coat;
            WearSantaHat = wearSantaHat;
            _rawFrames = CatSprites.BuildAllFrames(coat, wearSantaHat);
            ParticleHeadroom = 10 * scale;
            WindowWidth = CatSprites.GridW * scale;
            WindowHeight = CatSprites.GridH * scale + ParticleHeadroom;

            foreach (KeyValuePair<string, string[]> kv in _rawFrames)
            {
                using (Bitmap fullR = CatSprites.RenderFrame(kv.Value, scale, false, ParticleHeadroom, coat))
                    _hbitmapsRight[kv.Key] = fullR.GetHbitmap(Color.FromArgb(0));
                using (Bitmap fullL = CatSprites.RenderFrame(kv.Value, scale, true, ParticleHeadroom, coat))
                    _hbitmapsLeft[kv.Key] = fullL.GetHbitmap(Color.FromArgb(0));
            }

            _compositeBytes = new byte[WindowWidth * WindowHeight * 4];
            _compositeBitmap = new Bitmap(WindowWidth, WindowHeight, PixelFormat.Format32bppPArgb);
            Invalidate();

            GC.Collect();
            GC.WaitForPendingFinalizers();
            try
            {
                NativeMethods.SetProcessWorkingSetSize(
                    NativeMethods.GetCurrentProcess(), new IntPtr(-1), new IntPtr(-1));
            }
            catch { }
        }

        public void Invalidate()
        {
            _renderedFrame = null;
        }

        public void RenderIfNeeded(
            IntPtr hwnd, string frameName, bool facingLeft,
            float posX, float posY, Particle[] particles, bool hasParticles, bool force)
        {
            if (hwnd == IntPtr.Zero) return;
            int ix = (int)Math.Round(posX);
            int iy = (int)Math.Round(posY);

            if (!force
                && !hasParticles
                && !_renderedHadParticles
                && _renderedFrame == frameName
                && _renderedFlip == facingLeft
                && _renderedX == ix
                && _renderedY == iy)
            {
                return;
            }

            IntPtr hBmpToDraw = IntPtr.Zero;
            IntPtr tempHBmp = IntPtr.Zero;

            try
            {
                if (!hasParticles)
                {
                    Dictionary<string, IntPtr> cache = facingLeft ? _hbitmapsLeft : _hbitmapsRight;
                    if (!cache.TryGetValue(frameName, out hBmpToDraw))
                        cache.TryGetValue("stand_look_front", out hBmpToDraw);
                }
                else
                {
                    Array.Clear(_compositeBytes, 0, _compositeBytes.Length);

                    string[] frameRows;
                    if (!_rawFrames.TryGetValue(frameName, out frameRows))
                        frameRows = _rawFrames["stand_look_front"];

                    SpritePalette.DrawGridIntoBuffer(
                        _compositeBytes, WindowWidth, WindowHeight,
                        frameRows, CatSprites.GridW, CatSprites.GridH,
                        0, ParticleHeadroom, Scale, facingLeft, Coat);

                    int pScale = Math.Max(1, Scale - 1);
                    for (int i = 0; i < particles.Length; i++)
                    {
                        if (!particles[i].Active) continue;
                        string[] pGrid = (particles[i].Kind == ParticleKind.Heart)
                            ? SpritePalette.HeartSmall
                            : (particles[i].Kind == ParticleKind.Zzz
                                ? SpritePalette.ZzzSprite
                                : SpritePalette.ExclaimSprite);

                        SpritePalette.DrawGridIntoBuffer(
                            _compositeBytes, WindowWidth, WindowHeight,
                            pGrid, 7, 7,
                            (int)particles[i].X, (int)particles[i].Y, pScale, false, Coat);
                    }

                    SpritePalette.CopyBytesToBitmap(_compositeBytes, _compositeBitmap);
                    tempHBmp = _compositeBitmap.GetHbitmap(Color.FromArgb(0));
                    hBmpToDraw = tempHBmp;
                }

                if (hBmpToDraw == IntPtr.Zero) return;

                IntPtr screenDc = NativeMethods.GetDC(IntPtr.Zero);
                IntPtr oldBmp = NativeMethods.SelectObject(_memDC, hBmpToDraw);
                try
                {
                    NativeMethods.SIZE size = new NativeMethods.SIZE(WindowWidth, WindowHeight);
                    NativeMethods.POINT srcPt = new NativeMethods.POINT(0, 0);
                    NativeMethods.POINT dstPt = new NativeMethods.POINT(ix, iy);
                    NativeMethods.BLENDFUNCTION blend = new NativeMethods.BLENDFUNCTION();
                    blend.BlendOp = NativeMethods.AC_SRC_OVER;
                    blend.BlendFlags = 0;
                    blend.SourceConstantAlpha = 255;
                    blend.AlphaFormat = NativeMethods.AC_SRC_ALPHA;

                    NativeMethods.UpdateLayeredWindow(
                        hwnd, screenDc, ref dstPt, ref size,
                        _memDC, ref srcPt, 0, ref blend, NativeMethods.ULW_ALPHA);
                }
                finally
                {
                    NativeMethods.SelectObject(_memDC, oldBmp);
                    NativeMethods.ReleaseDC(IntPtr.Zero, screenDc);
                }

                _renderedFrame = frameName;
                _renderedFlip = facingLeft;
                _renderedX = ix;
                _renderedY = iy;
                _renderedHadParticles = hasParticles;
            }
            finally
            {
                if (tempHBmp != IntPtr.Zero)
                    NativeMethods.DeleteObject(tempHBmp);
            }
        }

        private void ClearCache()
        {
            foreach (IntPtr h in _hbitmapsRight.Values) NativeMethods.DeleteObject(h);
            foreach (IntPtr h in _hbitmapsLeft.Values) NativeMethods.DeleteObject(h);
            _hbitmapsRight.Clear();
            _hbitmapsLeft.Clear();

            if (_compositeBitmap != null) { _compositeBitmap.Dispose(); _compositeBitmap = null; }
            _compositeBytes = null;
        }

        public void Dispose()
        {
            ClearCache();
            if (_memDC != IntPtr.Zero)
            {
                NativeMethods.DeleteDC(_memDC);
                _memDC = IntPtr.Zero;
            }
        }
    }
}
