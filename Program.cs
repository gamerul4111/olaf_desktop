using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

namespace PisicaDesktop
{
    internal enum CatState
    {
        Walk,
        ChaseMouse,
        JumpToCursor,
        PawBat,
        Stand,
        Sit,
        Loaf,
        Lounge,
        Sleep,
        Groom,
        Happy,
        Startled,
        Dragged,
        Falling
    }

    internal enum ParticleKind
    {
        Heart,
        Zzz,
        Exclaim
    }

    internal struct Particle
    {
        public bool Active;
        public ParticleKind Kind;
        public float X;
        public float Y;
        public float Vy;
        public float Phase;
        public int Life;
        public int MaxLife;
    }

    internal static class NativeMethods
    {
        public const int WS_EX_LAYERED     = 0x00080000;
        public const int WS_EX_TOOLWINDOW  = 0x00000080;
        public const int WS_EX_TOPMOST     = 0x00000008;
        public const int WS_EX_TRANSPARENT = 0x00000020;
        public const int WS_EX_NOACTIVATE  = 0x08000000;

        public const int GWL_EXSTYLE = -20;
        public const int ULW_ALPHA = 0x02;
        public const byte AC_SRC_OVER = 0x00;
        public const byte AC_SRC_ALPHA = 0x01;

        public static readonly IntPtr HWND_TOPMOST = new IntPtr(-1);
        public const uint SWP_NOSIZE = 0x0001;
        public const uint SWP_NOMOVE = 0x0002;
        public const uint SWP_NOACTIVATE = 0x0010;

        [StructLayout(LayoutKind.Sequential)]
        public struct POINT
        {
            public int x;
            public int y;
            public POINT(int x, int y) { this.x = x; this.y = y; }
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct SIZE
        {
            public int cx;
            public int cy;
            public SIZE(int cx, int cy) { this.cx = cx; this.cy = cy; }
        }

        [StructLayout(LayoutKind.Sequential, Pack = 1)]
        public struct BLENDFUNCTION
        {
            public byte BlendOp;
            public byte BlendFlags;
            public byte SourceConstantAlpha;
            public byte AlphaFormat;
        }

        [DllImport("user32.dll", ExactSpelling = true, SetLastError = true)]
        public static extern bool UpdateLayeredWindow(
            IntPtr hwnd, IntPtr hdcDst, ref POINT pptDst, ref SIZE psize,
            IntPtr hdcSrc, ref POINT pptSrc, int crKey, ref BLENDFUNCTION pblend, int dwFlags);

        [DllImport("user32.dll", ExactSpelling = true, SetLastError = true)]
        public static extern IntPtr GetDC(IntPtr hWnd);

        [DllImport("user32.dll", ExactSpelling = true, SetLastError = true)]
        public static extern int ReleaseDC(IntPtr hWnd, IntPtr hDC);

        [DllImport("gdi32.dll", ExactSpelling = true, SetLastError = true)]
        public static extern IntPtr CreateCompatibleDC(IntPtr hDC);

        [DllImport("gdi32.dll", ExactSpelling = true, SetLastError = true)]
        public static extern bool DeleteDC(IntPtr hdc);

        [DllImport("gdi32.dll", ExactSpelling = true, SetLastError = true)]
        public static extern IntPtr SelectObject(IntPtr hDC, IntPtr hObject);

        [DllImport("gdi32.dll", ExactSpelling = true, SetLastError = true)]
        public static extern bool DeleteObject(IntPtr hObject);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern int GetWindowLong(IntPtr hWnd, int nIndex);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern int SetWindowLong(IntPtr hWnd, int nIndex, int dwNewLong);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);

        [DllImport("user32.dll")]
        public static extern bool SetProcessDPIAware();

        [DllImport("kernel32.dll", SetLastError = true)]
        public static extern bool SetProcessWorkingSetSize(IntPtr proc, IntPtr min, IntPtr max);

        [DllImport("kernel32.dll")]
        public static extern IntPtr GetCurrentProcess();

        public const int WH_MOUSE_LL = 14;
        public const int WM_LBUTTONDOWN = 0x0201;

        public delegate IntPtr LowLevelMouseProc(int nCode, IntPtr wParam, IntPtr lParam);

        [StructLayout(LayoutKind.Sequential)]
        public struct MSLLHOOKSTRUCT
        {
            public POINT pt;
            public uint mouseData;
            public uint flags;
            public uint time;
            public IntPtr dwExtraInfo;
        }

        [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        public static extern IntPtr SetWindowsHookEx(int idHook, LowLevelMouseProc lpfn, IntPtr hMod, uint dwThreadId);

        [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool UnhookWindowsHookEx(IntPtr hhk);

        [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        public static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);

        [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        public static extern IntPtr GetModuleHandle(string lpModuleName);
    }

    internal class AppSettings
    {
        public int Scale = 3;                // 2 = Mic, 3 = Normal, 4 = Mare
        public int SpeedMode = 1;            // 0 = Liniștită, 1 = Normală, 2 = Energică
        public bool OverTaskbar = false;     // false = deasupra barei, true = peste bară
        public bool ClickThrough = false;
        public bool MouseInteractive = true;  // gaze tracking, cursor petting, playful bat & startled hop
        public bool ChaseCursor = false;      // active follow-cursor mode
        public bool JumpOnDoubleClick = true; // leap toward cursor on double-click anywhere!

        private static string SettingsPath
        {
            get
            {
                string dir = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "PisicaDesktop");
                return Path.Combine(dir, "settings.ini");
            }
        }

        public static AppSettings Load()
        {
            AppSettings s = new AppSettings();
            try
            {
                string path = SettingsPath;
                if (!File.Exists(path)) return s;
                foreach (string line in File.ReadAllLines(path))
                {
                    int eq = line.IndexOf('=');
                    if (eq <= 0) continue;
                    string k = line.Substring(0, eq).Trim();
                    string v = line.Substring(eq + 1).Trim();
                    int iv;
                    if (k == "Scale" && int.TryParse(v, out iv) && (iv == 2 || iv == 3 || iv == 4)) s.Scale = iv;
                    else if (k == "SpeedMode" && int.TryParse(v, out iv) && (iv >= 0 && iv <= 2)) s.SpeedMode = iv;
                    else if (k == "OverTaskbar") s.OverTaskbar = (v == "1");
                    else if (k == "ClickThrough") s.ClickThrough = (v == "1");
                    else if (k == "MouseInteractive") s.MouseInteractive = (v == "1");
                    else if (k == "ChaseCursor") s.ChaseCursor = (v == "1");
                    else if (k == "JumpOnDoubleClick") s.JumpOnDoubleClick = (v == "1");
                }
            }
            catch { }
            return s;
        }

        public void Save()
        {
            try
            {
                string path = SettingsPath;
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.WriteAllLines(path, new string[]
                {
                    "Scale=" + Scale,
                    "SpeedMode=" + SpeedMode,
                    "OverTaskbar=" + (OverTaskbar ? "1" : "0"),
                    "ClickThrough=" + (ClickThrough ? "1" : "0"),
                    "MouseInteractive=" + (MouseInteractive ? "1" : "0"),
                    "ChaseCursor=" + (ChaseCursor ? "1" : "0"),
                    "JumpOnDoubleClick=" + (JumpOnDoubleClick ? "1" : "0")
                });
            }
            catch { }
        }
    }

    internal sealed class CatPetForm : Form
    {
        private const string StartupRegKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string StartupAppName = "PisicaDesktop";

        private readonly AppSettings _settings;
        private readonly Random _rng = new Random();
        private readonly Dictionary<string, string[]> _rawFrames;

        // Cached HBITMAPs for zero-allocation normal rendering
        private readonly Dictionary<string, IntPtr> _hbitmapsRight = new Dictionary<string, IntPtr>();
        private readonly Dictionary<string, IntPtr> _hbitmapsLeft = new Dictionary<string, IntPtr>();

        // Pure managed premultiplied BGRA scratch buffer for particles (ZERO GDI/alpha black box bugs!)
        private byte[] _compositeBytes;
        private Bitmap _compositeBitmap;
        private IntPtr _memDC = IntPtr.Zero;

        private int _scale;
        private int _winW;
        private int _winH;
        private int _particleHeadroom;

        // Position & physics
        private float _posX;
        private float _posY;
        private float _velX;
        private float _velY;
        private int _rearLandWaveTicks;
        private bool _rearRewardHeart;
        private bool _facingLeft;
        private Rectangle _workArea;
        private Rectangle _screenBounds;

        // Global low-level mouse hook for double-click detection anywhere on screen
        private IntPtr _mouseHookId = IntPtr.Zero;
        private NativeMethods.LowLevelMouseProc _mouseHookProc;
        private int _hookLastClickTick;
        private int _hookLastClickX;
        private int _hookLastClickY;
        private int _lastJumpLaunchTick;

        // State machine
        private CatState _state = CatState.Walk;
        private string _currentFrame = "walk_0";
        private int _stateTicksRemaining;
        private int _animTick;
        private int _walkSubStep;
        private int _standPhase;
        private bool _paused;
        private bool _isDragging;
        private Point _dragStartMouse;
        private Point _dragStartPos;
        private bool _movedDuringDrag;
        private int _lastClickTick;

        // Mouse interaction trackers (lightweight, zero allocations)
        private Point _lastCursorPos;
        private int _petRubScore;
        private int _petCooldownTicks;
        private int _chaseCooldownTicks;
        private int _startleCooldownTicks;
        private int _cursorLureTicks;

        // Dirty tracking so UpdateLayeredWindow is skipped whenever nothing changed
        private string _renderedFrame;
        private bool _renderedFlip;
        private int _renderedX = int.MinValue;
        private int _renderedY = int.MinValue;
        private bool _renderedHadParticles;
        private int _topMostRefreshCounter;

        // Fixed tiny particle pool
        private readonly Particle[] _particles = new Particle[5];
        private int _sleepZCooldown;

        // UI controls
        private readonly System.Windows.Forms.Timer _timer;
        private NotifyIcon _trayIcon;
        private Icon _appIcon;
        private ContextMenuStrip _menu;
        private ToolStripMenuItem _miScale2, _miScale3, _miScale4;
        private ToolStripMenuItem _miSpeed0, _miSpeed1, _miSpeed2;
        private ToolStripMenuItem _miPosAbove, _miPosOver;
        private ToolStripMenuItem _miMouseInter, _miChaseCursor, _miJumpDblClick;
        private ToolStripMenuItem _miClickThrough, _miPause, _miStartup;

        public CatPetForm()
        {
            _settings = AppSettings.Load();
            _rawFrames = CatSprites.BuildAllFrames();
            _lastCursorPos = Cursor.Position;

            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = true;
            StartPosition = FormStartPosition.Manual;
            DoubleBuffered = false;

            IntPtr screenDc = NativeMethods.GetDC(IntPtr.Zero);
            _memDC = NativeMethods.CreateCompatibleDC(screenDc);
            NativeMethods.ReleaseDC(IntPtr.Zero, screenDc);

            RebuildSpriteCache(_settings.Scale);
            RefreshScreenBounds();

            _posX = _workArea.Left + Math.Max(40, (_workArea.Width - _winW) * 0.72f);
            _posY = GetGroundY();
            _facingLeft = true;

            SetupMenuAndTray();
            InstallMouseHook();
            SystemEvents.DisplaySettingsChanged += OnDisplaySettingsChanged;

            EnterState(CatState.Walk);

            _timer = new System.Windows.Forms.Timer();
            _timer.Interval = 50;
            _timer.Tick += OnTick;
            _timer.Start();
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= NativeMethods.WS_EX_LAYERED
                           |  NativeMethods.WS_EX_TOOLWINDOW
                           |  NativeMethods.WS_EX_TOPMOST
                           |  NativeMethods.WS_EX_NOACTIVATE;
                if (_settings != null && _settings.ClickThrough)
                    cp.ExStyle |= NativeMethods.WS_EX_TRANSPARENT;
                return cp;
            }
        }

        protected override bool ShowWithoutActivation
        {
            get { return true; }
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            ApplyClickThroughStyle();
            RenderIfNeeded(true);
        }

        private void ApplyClickThroughStyle()
        {
            if (!IsHandleCreated) return;
            int ex = NativeMethods.GetWindowLong(Handle, NativeMethods.GWL_EXSTYLE);
            if (_settings.ClickThrough)
                ex |= NativeMethods.WS_EX_TRANSPARENT;
            else
                ex &= ~NativeMethods.WS_EX_TRANSPARENT;
            NativeMethods.SetWindowLong(Handle, NativeMethods.GWL_EXSTYLE, ex);
        }

        private void ClearSpriteCache()
        {
            foreach (IntPtr h in _hbitmapsRight.Values) NativeMethods.DeleteObject(h);
            foreach (IntPtr h in _hbitmapsLeft.Values) NativeMethods.DeleteObject(h);
            _hbitmapsRight.Clear();
            _hbitmapsLeft.Clear();

            if (_compositeBitmap != null) { _compositeBitmap.Dispose(); _compositeBitmap = null; }
            _compositeBytes = null;
        }

        private void RebuildSpriteCache(int scale)
        {
            ClearSpriteCache();
            _scale = scale;
            _particleHeadroom = 10 * scale;
            _winW = CatSprites.GridW * scale;
            _winH = CatSprites.GridH * scale + _particleHeadroom;

            foreach (KeyValuePair<string, string[]> kv in _rawFrames)
            {
                using (Bitmap fullR = CatSprites.RenderFrame(kv.Value, scale, false, _particleHeadroom))
                    _hbitmapsRight[kv.Key] = fullR.GetHbitmap(Color.FromArgb(0));
                using (Bitmap fullL = CatSprites.RenderFrame(kv.Value, scale, true, _particleHeadroom))
                    _hbitmapsLeft[kv.Key] = fullL.GetHbitmap(Color.FromArgb(0));
            }

            _compositeBytes = new byte[_winW * _winH * 4];
            _compositeBitmap = new Bitmap(_winW, _winH, PixelFormat.Format32bppPArgb);

            Size = new Size(_winW, _winH);
            _renderedFrame = null;

            GC.Collect();
            GC.WaitForPendingFinalizers();
            try { NativeMethods.SetProcessWorkingSetSize(NativeMethods.GetCurrentProcess(), new IntPtr(-1), new IntPtr(-1)); } catch { }
        }

        private void RefreshScreenBounds()
        {
            Screen scr = Screen.PrimaryScreen;
            _workArea = scr.WorkingArea;
            _screenBounds = scr.Bounds;
        }

        private float GetGroundY()
        {
            int bottomTarget = _settings.OverTaskbar ? (_screenBounds.Bottom - 2) : _workArea.Bottom;
            return bottomTarget - _winH + _scale;
        }

        private void OnDisplaySettingsChanged(object sender, EventArgs e)
        {
            if (IsDisposed) return;
            BeginInvoke(new Action(delegate
            {
                RefreshScreenBounds();
                if (_state != CatState.Dragged && _state != CatState.Falling && _state != CatState.Startled && _state != CatState.JumpToCursor)
                    _posY = GetGroundY();
                ClampPosX();
                RenderIfNeeded(true);
            }));
        }

        private void ClampPosX()
        {
            float minX = _workArea.Left + 2;
            float maxX = _workArea.Right - _winW - 2;
            if (_posX < minX) _posX = minX;
            if (_posX > maxX) _posX = maxX;
        }

        // ============================================================
        // SYSTEM TRAY & CONTEXT MENU (ROMANIAN)
        // ============================================================
        private void SetupMenuAndTray()
        {
            _appIcon = CatSprites.CreateTrayIcon();
            Icon = _appIcon;

            _menu = new ContextMenuStrip();

            ToolStripMenuItem miPet = new ToolStripMenuItem("Mângâie pisica");
            miPet.Click += delegate { PetCat(); };
            _menu.Items.Add(miPet);

            ToolStripMenuItem miCome = new ToolStripMenuItem("Vino la mouse!");
            miCome.Click += delegate
            {
                _paused = false;
                _posY = GetGroundY();
                EnterState(CatState.ChaseMouse);
                SpawnParticle(ParticleKind.Exclaim);
                RenderIfNeeded(true);
            };
            _menu.Items.Add(miCome);

            ToolStripMenuItem miAction = new ToolStripMenuItem("Acțiune acum");
            AddActionItem(miAction, "Plimbare", CatState.Walk);
            AddActionItem(miAction, "Stă jos & privește", CatState.Sit);
            AddActionItem(miAction, "Sare în două labe", CatState.JumpToCursor);
            AddActionItem(miAction, "Joacă-te cu lăbuța", CatState.PawBat);
            AddActionItem(miAction, "Poziția „pâinică” (Loaf)", CatState.Loaf);
            AddActionItem(miAction, "Pe spate (Relaxare)", CatState.Lounge);
            AddActionItem(miAction, "Se spală pe lăbuță", CatState.Groom);
            AddActionItem(miAction, "Somn ușor", CatState.Sleep);
            _menu.Items.Add(miAction);

            _menu.Items.Add(new ToolStripSeparator());

            _miMouseInter = new ToolStripMenuItem("Interacțiune cu mouse-ul");
            _miMouseInter.Click += delegate
            {
                _settings.MouseInteractive = !_settings.MouseInteractive;
                _settings.Save();
                UpdateMenuChecks();
            };
            _menu.Items.Add(_miMouseInter);

            _miChaseCursor = new ToolStripMenuItem("Urmărește mereu cursorul");
            _miChaseCursor.Click += delegate
            {
                _settings.ChaseCursor = !_settings.ChaseCursor;
                _settings.Save();
                if (_settings.ChaseCursor) EnterState(CatState.ChaseMouse);
                UpdateMenuChecks();
            };
            _menu.Items.Add(_miChaseCursor);

            _miJumpDblClick = new ToolStripMenuItem("Sare în două labe la dublu-click");
            _miJumpDblClick.Click += delegate
            {
                _settings.JumpOnDoubleClick = !_settings.JumpOnDoubleClick;
                _settings.Save();
                UpdateMenuChecks();
            };
            _menu.Items.Add(_miJumpDblClick);

            _menu.Items.Add(new ToolStripSeparator());

            ToolStripMenuItem miSize = new ToolStripMenuItem("Mărime");
            _miScale2 = new ToolStripMenuItem("Mică (2x)");
            _miScale3 = new ToolStripMenuItem("Normală (3x)");
            _miScale4 = new ToolStripMenuItem("Mare (4x)");
            _miScale2.Click += delegate { SetScale(2); };
            _miScale3.Click += delegate { SetScale(3); };
            _miScale4.Click += delegate { SetScale(4); };
            miSize.DropDownItems.AddRange(new ToolStripItem[] { _miScale2, _miScale3, _miScale4 });
            _menu.Items.Add(miSize);

            ToolStripMenuItem miSpeed = new ToolStripMenuItem("Viteză");
            _miSpeed0 = new ToolStripMenuItem("Liniștită");
            _miSpeed1 = new ToolStripMenuItem("Normală");
            _miSpeed2 = new ToolStripMenuItem("Energică");
            _miSpeed0.Click += delegate { SetSpeed(0); };
            _miSpeed1.Click += delegate { SetSpeed(1); };
            _miSpeed2.Click += delegate { SetSpeed(2); };
            miSpeed.DropDownItems.AddRange(new ToolStripItem[] { _miSpeed0, _miSpeed1, _miSpeed2 });
            _menu.Items.Add(miSpeed);

            ToolStripMenuItem miPos = new ToolStripMenuItem("Poziție pe bară");
            _miPosAbove = new ToolStripMenuItem("Deasupra barei de jos");
            _miPosOver = new ToolStripMenuItem("Peste bara de jos");
            _miPosAbove.Click += delegate { SetOverTaskbar(false); };
            _miPosOver.Click += delegate { SetOverTaskbar(true); };
            miPos.DropDownItems.AddRange(new ToolStripItem[] { _miPosAbove, _miPosOver });
            _menu.Items.Add(miPos);

            _miClickThrough = new ToolStripMenuItem("Click-through (nu bloca click-urile)");
            _miClickThrough.Click += delegate
            {
                _settings.ClickThrough = !_settings.ClickThrough;
                _settings.Save();
                ApplyClickThroughStyle();
                UpdateMenuChecks();
            };
            _menu.Items.Add(_miClickThrough);

            _miPause = new ToolStripMenuItem("Pauză");
            _miPause.Click += delegate
            {
                _paused = !_paused;
                UpdateMenuChecks();
            };
            _menu.Items.Add(_miPause);

            _menu.Items.Add(new ToolStripSeparator());

            _miStartup = new ToolStripMenuItem("Pornește odată cu Windows");
            _miStartup.Click += delegate
            {
                ToggleStartup();
                UpdateMenuChecks();
            };
            _menu.Items.Add(_miStartup);

            ToolStripMenuItem miExit = new ToolStripMenuItem("Ieșire");
            miExit.Click += delegate { Close(); };
            _menu.Items.Add(miExit);

            UpdateMenuChecks();

            _trayIcon = new NotifyIcon();
            _trayIcon.Icon = _appIcon;
            _trayIcon.Text = "Pisica de pe bară (click dreapta pt opțiuni)";
            _trayIcon.ContextMenuStrip = _menu;
            _trayIcon.Visible = true;
            _trayIcon.MouseClick += delegate(object s, MouseEventArgs me)
            {
                if (me.Button == MouseButtons.Left) PetCat();
            };
        }

        private void AddActionItem(ToolStripMenuItem parent, string label, CatState targetState)
        {
            ToolStripMenuItem item = new ToolStripMenuItem(label);
            item.Click += delegate
            {
                _paused = false;
                _posY = GetGroundY();
                EnterState(targetState);
                UpdateMenuChecks();
                RenderIfNeeded(true);
            };
            parent.DropDownItems.Add(item);
        }

        private void SetScale(int newScale)
        {
            if (_scale == newScale) return;
            _settings.Scale = newScale;
            _settings.Save();
            RebuildSpriteCache(newScale);
            _posY = GetGroundY();
            ClampPosX();
            UpdateMenuChecks();
            RenderIfNeeded(true);
        }

        private void SetSpeed(int mode)
        {
            _settings.SpeedMode = mode;
            _settings.Save();
            UpdateMenuChecks();
        }

        private void SetOverTaskbar(bool over)
        {
            _settings.OverTaskbar = over;
            _settings.Save();
            if (_state != CatState.Dragged && _state != CatState.Falling)
                _posY = GetGroundY();
            UpdateMenuChecks();
            RenderIfNeeded(true);
        }

        private void UpdateMenuChecks()
        {
            _miScale2.Checked = (_settings.Scale == 2);
            _miScale3.Checked = (_settings.Scale == 3);
            _miScale4.Checked = (_settings.Scale == 4);
            _miSpeed0.Checked = (_settings.SpeedMode == 0);
            _miSpeed1.Checked = (_settings.SpeedMode == 1);
            _miSpeed2.Checked = (_settings.SpeedMode == 2);
            _miPosAbove.Checked = !_settings.OverTaskbar;
            _miPosOver.Checked = _settings.OverTaskbar;
            _miMouseInter.Checked = _settings.MouseInteractive;
            _miChaseCursor.Checked = _settings.ChaseCursor;
            _miJumpDblClick.Checked = _settings.JumpOnDoubleClick;
            _miClickThrough.Checked = _settings.ClickThrough;
            _miPause.Checked = _paused;
            _miStartup.Checked = IsStartupEnabled();
        }

        private bool IsStartupEnabled()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(StartupRegKey, false))
                {
                    if (key == null) return false;
                    object val = key.GetValue(StartupAppName);
                    return val != null && !string.IsNullOrEmpty(val.ToString());
                }
            }
            catch { return false; }
        }

        private void ToggleStartup()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(StartupRegKey, true))
                {
                    if (key == null) return;
                    if (IsStartupEnabled())
                        key.DeleteValue(StartupAppName, false);
                    else
                        key.SetValue(StartupAppName, "\"" + Application.ExecutablePath + "\"");
                }
            }
            catch { }
        }

        // ============================================================
        // MOUSE INTERACTION (PET, HOVER-RUB PET, CHASE, PAW-BAT, DRAG)
        // ============================================================
        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Right)
            {
                _menu.Show(Cursor.Position);
                return;
            }
            if (e.Button == MouseButtons.Left)
            {
                _isDragging = true;
                _movedDuringDrag = false;
                _dragStartMouse = Cursor.Position;
                _dragStartPos = new Point((int)_posX, (int)_posY);
                Capture = true;
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (!_isDragging) return;
            Point cur = Cursor.Position;
            int dx = cur.X - _dragStartMouse.X;
            int dy = cur.Y - _dragStartMouse.Y;
            if (!_movedDuringDrag && (Math.Abs(dx) > 5 || Math.Abs(dy) > 5))
            {
                _movedDuringDrag = true;
                EnterState(CatState.Dragged);
            }
            if (_movedDuringDrag)
            {
                _posX = _dragStartPos.X + dx;
                _posY = _dragStartPos.Y + dy;
                ClampPosX();
                if (_posY > GetGroundY()) _posY = GetGroundY();
                RenderIfNeeded(false);
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button != MouseButtons.Left || !_isDragging) return;
            _isDragging = false;
            Capture = false;

            if (_movedDuringDrag)
            {
                if (_posY < GetGroundY() - 2)
                {
                    _velY = 0f;
                    EnterState(CatState.Falling);
                }
                else
                {
                    _posY = GetGroundY();
                    EnterState(CatState.Sit);
                }
            }
            else
            {
                int now = Environment.TickCount;
                if (now - _lastClickTick < SystemInformation.DoubleClickTime)
                {
                    _lastClickTick = 0;
                    if (_settings.JumpOnDoubleClick)
                        TriggerJumpToPoint(Cursor.Position);
                    else
                    {
                        _posY = GetGroundY();
                        EnterState(_state == CatState.Lounge ? CatState.Loaf : CatState.Lounge);
                        SpawnParticle(ParticleKind.Heart);
                    }
                }
                else
                {
                    _lastClickTick = now;
                    PetCat();
                }
            }
        }

        // ============================================================
        // GLOBAL DOUBLE-CLICK HOOK (ULTRA-LIGHTWEIGHT, NON-BLOCKING)
        // ============================================================
        private void InstallMouseHook()
        {
            try
            {
                _mouseHookProc = MouseHookCallback;
                using (System.Diagnostics.Process curProc = System.Diagnostics.Process.GetCurrentProcess())
                using (System.Diagnostics.ProcessModule curMod = curProc.MainModule)
                {
                    _mouseHookId = NativeMethods.SetWindowsHookEx(
                        NativeMethods.WH_MOUSE_LL,
                        _mouseHookProc,
                        NativeMethods.GetModuleHandle(curMod.ModuleName),
                        0);
                }
            }
            catch { }
        }

        private IntPtr MouseHookCallback(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode >= 0 && wParam == (IntPtr)NativeMethods.WM_LBUTTONDOWN)
            {
                if (_settings.JumpOnDoubleClick && !_paused && !_isDragging)
                {
                    NativeMethods.MSLLHOOKSTRUCT info = (NativeMethods.MSLLHOOKSTRUCT)Marshal.PtrToStructure(
                        lParam, typeof(NativeMethods.MSLLHOOKSTRUCT));
                    int now = Environment.TickCount;
                    int dt = now - _hookLastClickTick;
                    int dx = Math.Abs(info.pt.x - _hookLastClickX);
                    int dy = Math.Abs(info.pt.y - _hookLastClickY);

                    if (dt > 0 && dt <= SystemInformation.DoubleClickTime && dx <= 8 && dy <= 8)
                    {
                        _hookLastClickTick = 0;
                        Point target = new Point(info.pt.x, info.pt.y);
                        if (IsHandleCreated && !IsDisposed)
                        {
                            try { BeginInvoke(new Action(delegate { TriggerJumpToPoint(target); })); }
                            catch { }
                        }
                    }
                    else
                    {
                        _hookLastClickTick = now;
                        _hookLastClickX = info.pt.x;
                        _hookLastClickY = info.pt.y;
                    }
                }
            }
            return NativeMethods.CallNextHookEx(_mouseHookId, nCode, wParam, lParam);
        }

        private void TriggerJumpToPoint(Point targetCursor)
        {
            if (_paused || _isDragging || _state == CatState.Dragged) return;
            int now = Environment.TickCount;
            if (now - _lastJumpLaunchTick < 220) return;
            _lastJumpLaunchTick = now;

            RefreshScreenBounds();
            float groundY = GetGroundY();
            float catCenterX = _posX + _winW * 0.5f;
            float dx = targetCursor.X - catCenterX;
            float dyAbove = groundY - targetCursor.Y;

            // Cute compact upright bipedal hop ("în două labe") facing straight at the user!
            // Doesn't fly across the monitor — just hops playfully upward (~40..80px)
            // with a small horizontal nudge toward the cursor's direction, grabbing the air!
            float scaleF = _scale / 3.0f;
            float desiredHop = Math.Max(42f * scaleF, Math.Min(82f * scaleF, 45f * scaleF + Math.Max(0f, dyAbove) * 0.08f));
            float gravity = 0.72f * scaleF;
            _velY = -(float)Math.Sqrt(2.0 * gravity * desiredHop);

            // Gentle horizontal scoot toward cursor side (capped at ~±50px total hop drift)
            float nudgeDist = Math.Max(-55f * scaleF, Math.Min(55f * scaleF, dx * 0.25f));
            float airTicks = Math.Max(14f, (-2.0f * _velY) / gravity);
            _velX = nudgeDist / airTicks;

            _rearLandWaveTicks = 16; // wave paws a bit upright after landing!
            _rearRewardHeart = (Math.Abs(dx) < _winW * 1.4f && dyAbove > -40f && dyAbove < 280f);
            _facingLeft = false; // face straight at user cleanly!

            EnterState(CatState.JumpToCursor);
            SpawnParticle(_rearRewardHeart ? ParticleKind.Heart : ParticleKind.Exclaim);
            RenderIfNeeded(true);
        }

        private void PetCat()
        {
            if (_state == CatState.Dragged || _state == CatState.Falling) return;
            _paused = false;
            _posY = GetGroundY();
            _petCooldownTicks = 25;
            EnterState(CatState.Happy);
            SpawnParticle(ParticleKind.Heart);
            SpawnParticle(ParticleKind.Heart);
            RenderIfNeeded(true);
        }

        private void ProcessCursorInteraction()
        {
            Point mp = Cursor.Position;
            int moveDx = mp.X - _lastCursorPos.X;
            int moveDy = mp.Y - _lastCursorPos.Y;
            int moveDist = Math.Abs(moveDx) + Math.Abs(moveDy);
            _lastCursorPos = mp;

            if (!_settings.MouseInteractive && !_settings.ChaseCursor) return;
            if (_state == CatState.Dragged || _state == CatState.Falling || _state == CatState.JumpToCursor) return;

            if (_petCooldownTicks > 0) _petCooldownTicks--;
            if (_chaseCooldownTicks > 0) _chaseCooldownTicks--;
            if (_startleCooldownTicks > 0) _startleCooldownTicks--;

            int catLeft = (int)_posX + _scale * 4;
            int catRight = (int)_posX + _winW - _scale * 4;
            int catTop = (int)_posY + _particleHeadroom + _scale * 4;
            int catBottom = (int)_posY + _winH;
            int catCenterX = (int)_posX + _winW / 2;
            int catCenterY = (int)_posY + _particleHeadroom + (_winH - _particleHeadroom) / 2;

            bool cursorOverCat = (mp.X >= catLeft && mp.X <= catRight && mp.Y >= catTop && mp.Y <= catBottom);
            int dxToCat = mp.X - catCenterX;
            int dyToCat = catCenterY - mp.Y; // positive if cursor is above cat

            // 1. Gentle hover/rubbing petting right over the cat! (No click needed!)
            if (cursorOverCat && _settings.MouseInteractive)
            {
                if (moveDist > 45 && _startleCooldownTicks == 0 && _state != CatState.Happy && _state != CatState.Sleep)
                {
                    // Very fast cursor zip across cat -> cute tiny startled hop!
                    _startleCooldownTicks = 45;
                    _velY = -4.2f * (_scale / 3.0f);
                    EnterState(CatState.Startled);
                    SpawnParticle(ParticleKind.Exclaim);
                    return;
                }
                else if (moveDist >= 3 && moveDist <= 42 && _petCooldownTicks == 0)
                {
                    _petRubScore += Math.Min(moveDist, 14);
                    if (_petRubScore >= 26)
                    {
                        _petRubScore = 0;
                        PetCat();
                        return;
                    }
                }
            }
            else if (_petRubScore > 0)
            {
                _petRubScore = Math.Max(0, _petRubScore - 4);
            }

            // 2. Always-chase cursor mode OR playful lure when cursor wiggles near bottom taskbar!
            bool cursorNearBottom = (mp.Y >= _workArea.Bottom - 200 && mp.Y <= _screenBounds.Bottom);
            if (_settings.ChaseCursor)
            {
                if (Math.Abs(dxToCat) > _winW * 0.55f && _state != CatState.ChaseMouse && _state != CatState.Happy)
                {
                    EnterState(CatState.ChaseMouse);
                    return;
                }
            }
            else if (_settings.MouseInteractive && cursorNearBottom && !cursorOverCat)
            {
                if (Math.Abs(dxToCat) > _winW * 0.5f && Math.Abs(dxToCat) < 380 && moveDist >= 6 && _chaseCooldownTicks == 0)
                {
                    _cursorLureTicks++;
                    if (_cursorLureTicks >= 3 && _state != CatState.ChaseMouse && _state != CatState.Happy && _state != CatState.Sleep)
                    {
                        _cursorLureTicks = 0;
                        _chaseCooldownTicks = 60;
                        _facingLeft = (dxToCat < 0);
                        EnterState(CatState.ChaseMouse);
                        SpawnParticle(ParticleKind.Exclaim);
                        return;
                    }
                }
                else if (Math.Abs(dxToCat) <= _winW * 0.65f && dyToCat > -10 && dyToCat < 90 && moveDist >= 5
                         && _state != CatState.PawBat && _state != CatState.Happy && _state != CatState.Sleep && _chaseCooldownTicks == 0)
                {
                    // Cursor hovering right in front of cat's nose -> playful paw swipe!
                    _chaseCooldownTicks = 35;
                    _facingLeft = (dxToCat < 0);
                    EnterState(CatState.PawBat);
                    return;
                }
            }
            else
            {
                _cursorLureTicks = 0;
            }

            // 3. Natural head-turn & gaze tracking when cursor is nearby (within ~280px)
            if (_settings.MouseInteractive && moveDist > 2 && Math.Abs(dxToCat) < 280 && dyToCat > -30 && dyToCat < 260)
            {
                if (_state == CatState.Sit || _state == CatState.Stand)
                {
                    if (Math.Abs(dxToCat) > _winW * 0.45f)
                        _facingLeft = (dxToCat < 0);

                    if (dyToCat > 35 && Math.Abs(dxToCat) < _winW * 1.1f)
                        _currentFrame = (_state == CatState.Sit) ? "sit_look_up" : "stand_look_up";
                    else if (Math.Abs(dxToCat) < _winW * 0.7f)
                        _currentFrame = (_state == CatState.Sit) ? "sit_look_front" : "stand_look_front";
                    else
                        _currentFrame = (_state == CatState.Sit) ? "sit_0" : "stand_turn_half";
                }
                else if (_state == CatState.Loaf && Math.Abs(dxToCat) < 200)
                {
                    // Wakes eyes slightly to stare curiously at your cursor while loafing!
                    _currentFrame = "loaf_0";
                }
            }
        }

        // ============================================================
        // PARTICLES (TINY FIXED POOL - PURE ALPHA COMPOSITING)
        // ============================================================
        private void SpawnParticle(ParticleKind kind)
        {
            for (int i = 0; i < _particles.Length; i++)
            {
                if (!_particles[i].Active)
                {
                    _particles[i].Active = true;
                    _particles[i].Kind = kind;
                    float headOffsetX = _facingLeft ? (_winW * 0.28f) : (_winW * 0.56f);
                    if (kind == ParticleKind.Heart)
                    {
                        _particles[i].X = (_winW * 0.44f) + _rng.Next(-9 * _scale, 9 * _scale);
                        _particles[i].Y = _particleHeadroom + 2 * _scale;
                        _particles[i].Vy = -0.85f * _scale;
                        _particles[i].MaxLife = 15;
                    }
                    else if (kind == ParticleKind.Zzz)
                    {
                        _particles[i].X = headOffsetX + _rng.Next(-3 * _scale, 4 * _scale);
                        _particles[i].Y = _particleHeadroom + 10 * _scale;
                        _particles[i].Vy = -0.45f * _scale;
                        _particles[i].MaxLife = 20;
                    }
                    else // Exclaim !
                    {
                        _particles[i].X = headOffsetX;
                        _particles[i].Y = _particleHeadroom - 1 * _scale;
                        _particles[i].Vy = -0.25f * _scale;
                        _particles[i].MaxLife = 11;
                    }
                    _particles[i].Phase = (float)(_rng.NextDouble() * Math.PI * 2);
                    _particles[i].Life = 0;
                    return;
                }
            }
        }

        private bool HasActiveParticles()
        {
            for (int i = 0; i < _particles.Length; i++)
                if (_particles[i].Active) return true;
            return false;
        }

        private void UpdateParticles()
        {
            for (int i = 0; i < _particles.Length; i++)
            {
                if (!_particles[i].Active) continue;
                _particles[i].Life++;
                _particles[i].Y += _particles[i].Vy;
                if (_particles[i].Kind != ParticleKind.Exclaim)
                    _particles[i].X += (float)Math.Sin(_particles[i].Phase + _particles[i].Life * 0.45f) * (0.4f * _scale);
                if (_particles[i].Life >= _particles[i].MaxLife || _particles[i].Y < -8 * _scale)
                    _particles[i].Active = false;
            }
        }

        // ============================================================
        // STATE MACHINE & BEHAVIOR
        // ============================================================
        private void EnterState(CatState next)
        {
            _state = next;
            _animTick = 0;
            _walkSubStep = 0;
            _standPhase = 0;

            switch (next)
            {
                case CatState.Walk:
                    _stateTicksRemaining = _rng.Next(75, 220);
                    _currentFrame = "walk_0";
                    break;

                case CatState.ChaseMouse:
                    _stateTicksRemaining = 140;
                    _currentFrame = "walk_0";
                    break;

                case CatState.JumpToCursor:
                    _stateTicksRemaining = 120;
                    _currentFrame = "rear_1";
                    // If triggered directly from the menu (no velocity yet), give it a cute hop!
                    if (_velY >= -0.1f && Math.Abs(_posY - GetGroundY()) < 4f)
                    {
                        float sf = _scale / 3.0f;
                        _velY = -(float)Math.Sqrt(2.0 * (0.72f * sf) * (54f * sf));
                        _velX = 0f;
                        _rearLandWaveTicks = 16;
                        _facingLeft = false;
                    }
                    break;

                case CatState.PawBat:
                    _stateTicksRemaining = 8;
                    _currentFrame = "bat_0";
                    break;

                case CatState.Stand:
                    _stateTicksRemaining = _rng.Next(7, 15);
                    _currentFrame = "stand_right";
                    break;

                case CatState.Sit:
                    _stateTicksRemaining = _rng.Next(12, 30);
                    _currentFrame = (_rng.Next(2) == 0) ? "sit_0" : "sit_look_front";
                    break;

                case CatState.Loaf:
                    _stateTicksRemaining = _rng.Next(18, 42);
                    _currentFrame = "loaf_0";
                    break;

                case CatState.Lounge:
                    _stateTicksRemaining = _rng.Next(14, 30);
                    _currentFrame = "lounge_0";
                    break;

                case CatState.Sleep:
                    _stateTicksRemaining = _rng.Next(28, 62);
                    _currentFrame = "sleep_0";
                    _sleepZCooldown = 2;
                    break;

                case CatState.Groom:
                    _stateTicksRemaining = _rng.Next(10, 18);
                    _currentFrame = "groom_0";
                    break;

                case CatState.Happy:
                    _stateTicksRemaining = 14;
                    _currentFrame = "happy_0";
                    break;

                case CatState.Startled:
                    _stateTicksRemaining = 14;
                    _currentFrame = "stand_surprised";
                    break;

                case CatState.Dragged:
                    _stateTicksRemaining = 9999;
                    _currentFrame = "drag_0";
                    break;

                case CatState.Falling:
                    _stateTicksRemaining = 9999;
                    _currentFrame = "drag_1";
                    break;
            }

            UpdateTimerInterval();
        }

        private void UpdateTimerInterval()
        {
            if (_timer == null) return;
            bool particles = HasActiveParticles();
            int target;

            switch (_state)
            {
                case CatState.JumpToCursor:
                    target = 28; // crisp ~35 FPS upright hop & paw wave!
                    break;
                case CatState.ChaseMouse:
                    target = 36; // playful brisk trot!
                    break;
                case CatState.Walk:
                    target = (_settings.SpeedMode == 0) ? 65 : (_settings.SpeedMode == 2 ? 38 : 50);
                    break;
                case CatState.Falling:
                case CatState.Startled:
                    target = 33;
                    break;
                case CatState.Dragged:
                    target = 140;
                    break;
                case CatState.PawBat:
                case CatState.Happy:
                    target = 150;
                    break;
                case CatState.Groom:
                    target = 260;
                    break;
                case CatState.Sleep:
                    target = particles ? 170 : 550;
                    break;
                default:
                    // Keep cursor tracking snappy (~120ms = 8Hz, still ~0.0% CPU because UpdateLayeredWindow is skipped if unchanged!)
                    if (particles) target = 140;
                    else if (_settings.MouseInteractive || _settings.ChaseCursor) target = 130;
                    else target = 420;
                    break;
            }

            if (_timer.Interval != target)
                _timer.Interval = target;
        }

        private void PickNextBehavior()
        {
            int roll = _rng.Next(100);
            if (_state == CatState.Walk || _state == CatState.ChaseMouse)
            {
                if (roll < 30) EnterState(CatState.Stand);
                else if (roll < 62) EnterState(CatState.Sit);
                else if (roll < 78) EnterState(CatState.Loaf);
                else if (roll < 88) EnterState(CatState.Groom);
                else if (roll < 95) EnterState(CatState.Lounge);
                else EnterState(CatState.Sleep);
            }
            else if (_state == CatState.Stand)
            {
                if (roll < 55)
                {
                    if (_rng.Next(100) < 40) _facingLeft = !_facingLeft;
                    EnterState(CatState.Walk);
                }
                else if (roll < 80) EnterState(CatState.Sit);
                else EnterState(CatState.Loaf);
            }
            else
            {
                if (roll < 56)
                {
                    if (_rng.Next(100) < 45) _facingLeft = !_facingLeft;
                    EnterState(CatState.Walk);
                }
                else if (roll < 70) EnterState(CatState.Stand);
                else if (roll < 82) EnterState(CatState.Sit);
                else if (roll < 91) EnterState(CatState.Loaf);
                else if (roll < 96) EnterState(CatState.Groom);
                else EnterState(CatState.Lounge);
            }
        }

        private bool IsCursorNearAbove()
        {
            Point mp = Cursor.Position;
            int cx = (int)_posX + _winW / 2;
            int cy = (int)_posY + _winH / 2;
            int dx = Math.Abs(mp.X - cx);
            int dy = cy - mp.Y;
            return dx < _winW * 1.8 && dy > 10 && dy < 240;
        }

        private void OnTick(object sender, EventArgs e)
        {
            if (_paused) return;

            _animTick++;
            UpdateParticles();
            ProcessCursorInteraction();

            // Periodically keep TopMost alive & check taskbar changes
            _topMostRefreshCounter++;
            if (_topMostRefreshCounter >= 45)
            {
                _topMostRefreshCounter = 0;
                RefreshScreenBounds();
                if (_state != CatState.Dragged && _state != CatState.Falling && _state != CatState.Startled && _state != CatState.JumpToCursor)
                    _posY = GetGroundY();
                if (IsHandleCreated)
                    NativeMethods.SetWindowPos(Handle, NativeMethods.HWND_TOPMOST, 0, 0, 0, 0,
                        NativeMethods.SWP_NOMOVE | NativeMethods.SWP_NOSIZE | NativeMethods.SWP_NOACTIVATE);
            }

            switch (_state)
            {
                case CatState.Walk:         StepWalk(); break;
                case CatState.ChaseMouse:   StepChaseMouse(); break;
                case CatState.JumpToCursor: StepJumpToCursor(); break;
                case CatState.PawBat:       StepPawBat(); break;
                case CatState.Stand:      StepStand(); break;
                case CatState.Sit:        StepSit(); break;
                case CatState.Loaf:       StepLoaf(); break;
                case CatState.Lounge:     StepLounge(); break;
                case CatState.Sleep:      StepSleep(); break;
                case CatState.Groom:      StepGroom(); break;
                case CatState.Happy:      StepHappy(); break;
                case CatState.Startled:   StepStartled(); break;
                case CatState.Dragged:    _currentFrame = (_animTick % 2 == 0) ? "drag_0" : "drag_1"; break;
                case CatState.Falling:    StepFalling(); break;
            }

            UpdateTimerInterval();
            RenderIfNeeded(false);
        }

        private void StepWalk()
        {
            float pxPerTick = (_settings.SpeedMode == 0 ? 1.15f : (_settings.SpeedMode == 2 ? 2.15f : 1.6f)) * (_scale / 3.0f);
            _posX += _facingLeft ? -pxPerTick : pxPerTick;

            float minX = _workArea.Left + 4;
            float maxX = _workArea.Right - _winW - 4;
            if (_posX <= minX)
            {
                _posX = minX;
                _facingLeft = false;
                if (_rng.Next(100) < 45) { EnterState(CatState.Stand); return; }
            }
            else if (_posX >= maxX)
            {
                _posX = maxX;
                _facingLeft = true;
                if (_rng.Next(100) < 45) { EnterState(CatState.Stand); return; }
            }

            if (_animTick % 4 == 0)
            {
                _walkSubStep = (_walkSubStep + 1) % 4;
                bool glanceAtUser = (_stateTicksRemaining > 15 && _stateTicksRemaining < 38) || IsCursorNearAbove();
                if (glanceAtUser && (_walkSubStep == 0 || _walkSubStep == 1))
                    _currentFrame = (_walkSubStep == 0) ? "walk_look_0" : "walk_look_1";
                else
                    _currentFrame = "walk_" + _walkSubStep;
            }

            _stateTicksRemaining--;
            if (_stateTicksRemaining <= 0)
                PickNextBehavior();
        }

        private void StepChaseMouse()
        {
            Point mp = Cursor.Position;
            int catCenterX = (int)_posX + _winW / 2;
            int dx = mp.X - catCenterX;

            if (Math.Abs(dx) <= _winW * 0.42f)
            {
                _facingLeft = (dx < 0);
                if (mp.Y >= _workArea.Bottom - 220)
                    EnterState(CatState.PawBat);
                else
                {
                    EnterState(CatState.Sit);
                    _currentFrame = "sit_look_up";
                }
                return;
            }

            _facingLeft = (dx < 0);
            float trotSpeed = 2.6f * (_scale / 3.0f);
            _posX += _facingLeft ? -trotSpeed : trotSpeed;
            ClampPosX();

            if (_animTick % 3 == 0)
            {
                _walkSubStep = (_walkSubStep + 1) % 4;
                _currentFrame = "walk_" + _walkSubStep;
            }

            _stateTicksRemaining--;
            if (_stateTicksRemaining <= 0 && !_settings.ChaseCursor)
                EnterState(CatState.Sit);
        }

        private void StepJumpToCursor()
        {
            float ground = GetGroundY();
            float gravity = 0.72f * (_scale / 3.0f);

            // Airborne happy bounce: arms UP (\o/) as it rises & hovers at peak, arms wide (-o-) right before landing!
            if (_posY < ground || _velY < 0f)
            {
                _posX += _velX;
                _posY += _velY;
                _velY += gravity;
                _velX *= 0.96f;
                ClampPosX();

                if (_posY >= ground && _velY > 0f)
                {
                    _posY = ground;
                    _velX = 0f;
                    _velY = 0f;
                }

                _currentFrame = (_velY < 3.0f) ? "rear_1" : "rear_0";
            }
            else
            {
                // Joyful Happy-Cat bounce alternation on the taskbar right after landing!
                _posY = ground;
                _currentFrame = ((_animTick / 4) % 2 == 0) ? "rear_0" : "rear_1";
                _rearLandWaveTicks--;
                if (_rearLandWaveTicks <= 0)
                {
                    EnterState(CatState.Sit);
                    _currentFrame = "sit_look_up";
                }
            }
        }

        private void StepPawBat()
        {
            _currentFrame = (_animTick % 2 == 0) ? "bat_0" : "bat_1";
            _stateTicksRemaining--;
            if (_stateTicksRemaining <= 0)
            {
                EnterState(CatState.Sit);
                _currentFrame = "sit_look_up";
            }
        }

        private void StepStartled()
        {
            _currentFrame = "stand_surprised";
            _velY += 0.65f * (_scale / 3.0f);
            _posY += _velY;
            float ground = GetGroundY();
            if (_posY >= ground)
            {
                _posY = ground;
                _velY = 0f;
            }

            _stateTicksRemaining--;
            if (_stateTicksRemaining <= 0)
            {
                _posY = ground;
                EnterState(CatState.Stand);
                _currentFrame = "stand_look_front";
            }
        }

        private void StepStand()
        {
            // Throttle idle sub-animations since timer may run at 130ms for responsive cursor tracking
            if (_animTick % 3 != 0) return;

            _standPhase++;
            if (_standPhase == 1) _currentFrame = "stand_turn_half";
            else if (_standPhase == 2) _currentFrame = "stand_look_front";
            else if (_standPhase % 4 == 0) _currentFrame = "stand_look_blink";
            else if (_standPhase > 2) _currentFrame = IsCursorNearAbove() ? "stand_look_up" : "stand_look_front";

            _stateTicksRemaining--;
            if (_stateTicksRemaining <= 0)
                PickNextBehavior();
        }

        private void StepSit()
        {
            if (_animTick % 3 != 0) return;

            if (IsCursorNearAbove() && _rng.Next(100) < 40)
            {
                _currentFrame = "sit_look_up";
            }
            else if (_animTick % 9 == 0)
            {
                int r = _rng.Next(100);
                if (r < 20) _currentFrame = "sit_0";
                else if (r < 36) _currentFrame = "sit_1";
                else if (r < 62) _currentFrame = "sit_look_front";
                else if (r < 74) _currentFrame = "sit_blink";
                else if (r < 87) _currentFrame = "sit_squint";
                else _currentFrame = "sit_look_back";
            }

            _stateTicksRemaining--;
            if (_stateTicksRemaining <= 0)
                PickNextBehavior();
        }

        private void StepLoaf()
        {
            if (_animTick % 3 != 0) return;
            int cycle = (_animTick / 3) % 8;
            if (cycle < 3) _currentFrame = "loaf_0";
            else if (cycle < 5) _currentFrame = "loaf_1";
            else _currentFrame = "loaf_2";

            _stateTicksRemaining--;
            if (_stateTicksRemaining <= 0)
                PickNextBehavior();
        }

        private void StepLounge()
        {
            if (_animTick % 3 != 0) return;
            _currentFrame = ((_animTick / 6) % 2 == 0) ? "lounge_0" : "lounge_1";
            _stateTicksRemaining--;
            if (_stateTicksRemaining <= 0)
                PickNextBehavior();
        }

        private void StepSleep()
        {
            bool hasParticles = HasActiveParticles();
            int breathPeriod = hasParticles ? 6 : 2;
            _currentFrame = ((_animTick / breathPeriod) % 2 == 0) ? "sleep_0" : "sleep_1";

            _sleepZCooldown--;
            if (_sleepZCooldown <= 0)
            {
                SpawnParticle(ParticleKind.Zzz);
                _sleepZCooldown = hasParticles ? 14 : 4;
            }

            _stateTicksRemaining--;
            if (_stateTicksRemaining <= 0)
                PickNextBehavior();
        }

        private void StepGroom()
        {
            _currentFrame = (_animTick % 2 == 0) ? "groom_0" : "groom_1";
            _stateTicksRemaining--;
            if (_stateTicksRemaining <= 0)
                PickNextBehavior();
        }

        private void StepHappy()
        {
            _currentFrame = (_animTick % 2 == 0) ? "happy_0" : "happy_1";
            if (_animTick == 5) SpawnParticle(ParticleKind.Heart);
            _stateTicksRemaining--;
            if (_stateTicksRemaining <= 0)
                EnterState(CatState.Sit);
        }

        private void StepFalling()
        {
            _velY += 1.6f * (_scale / 3.0f);
            if (_velY > 18f) _velY = 18f;
            _posY += _velY;
            float ground = GetGroundY();
            if (_posY >= ground)
            {
                _posY = ground;
                _velY = 0f;
                EnterState(CatState.Sit);
                _currentFrame = "sit_look_front";
            }
        }

        // ============================================================
        // PURE PREMULTIPLIED-ALPHA RENDERER (ZERO BLACK BOX ARTIFACTS!)
        // ============================================================
        private void RenderIfNeeded(bool force)
        {
            if (!IsHandleCreated) return;
            int ix = (int)Math.Round(_posX);
            int iy = (int)Math.Round(_posY);
            bool hasParticles = HasActiveParticles();

            if (!force
                && !hasParticles
                && !_renderedHadParticles
                && _renderedFrame == _currentFrame
                && _renderedFlip == _facingLeft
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
                    Dictionary<string, IntPtr> cache = _facingLeft ? _hbitmapsLeft : _hbitmapsRight;
                    if (!cache.TryGetValue(_currentFrame, out hBmpToDraw))
                        cache.TryGetValue("stand_look_front", out hBmpToDraw);
                }
                else
                {
                    // Pure managed premultiplied BGRA compositing into reusable buffer:
                    // Guaranteed exact alpha = 0 everywhere empty -> NEVER creates a black box!
                    Array.Clear(_compositeBytes, 0, _compositeBytes.Length);

                    string[] frameRows;
                    if (!_rawFrames.TryGetValue(_currentFrame, out frameRows))
                        frameRows = _rawFrames["stand_look_front"];

                    CatSprites.DrawGridIntoBuffer(
                        _compositeBytes, _winW, _winH,
                        frameRows, CatSprites.GridW, CatSprites.GridH,
                        0, _particleHeadroom, _scale, _facingLeft);

                    int pScale = Math.Max(1, _scale - 1);
                    for (int i = 0; i < _particles.Length; i++)
                    {
                        if (!_particles[i].Active) continue;
                        string[] pGrid = (_particles[i].Kind == ParticleKind.Heart)
                            ? CatSprites.HeartSmall
                            : (_particles[i].Kind == ParticleKind.Zzz ? CatSprites.ZzzSprite : CatSprites.ExclaimSprite);

                        CatSprites.DrawGridIntoBuffer(
                            _compositeBytes, _winW, _winH,
                            pGrid, 7, 7,
                            (int)_particles[i].X, (int)_particles[i].Y, pScale, false);
                    }

                    CatSprites.CopyBytesToBitmap(_compositeBytes, _compositeBitmap);
                    tempHBmp = _compositeBitmap.GetHbitmap(Color.FromArgb(0));
                    hBmpToDraw = tempHBmp;
                }

                if (hBmpToDraw == IntPtr.Zero) return;

                IntPtr screenDc = NativeMethods.GetDC(IntPtr.Zero);
                IntPtr oldBmp = NativeMethods.SelectObject(_memDC, hBmpToDraw);
                try
                {
                    NativeMethods.SIZE size = new NativeMethods.SIZE(_winW, _winH);
                    NativeMethods.POINT srcPt = new NativeMethods.POINT(0, 0);
                    NativeMethods.POINT dstPt = new NativeMethods.POINT(ix, iy);
                    NativeMethods.BLENDFUNCTION blend = new NativeMethods.BLENDFUNCTION();
                    blend.BlendOp = NativeMethods.AC_SRC_OVER;
                    blend.BlendFlags = 0;
                    blend.SourceConstantAlpha = 255;
                    blend.AlphaFormat = NativeMethods.AC_SRC_ALPHA;

                    NativeMethods.UpdateLayeredWindow(
                        Handle, screenDc, ref dstPt, ref size,
                        _memDC, ref srcPt, 0, ref blend, NativeMethods.ULW_ALPHA);
                }
                finally
                {
                    NativeMethods.SelectObject(_memDC, oldBmp);
                    NativeMethods.ReleaseDC(IntPtr.Zero, screenDc);
                }

                _renderedFrame = _currentFrame;
                _renderedFlip = _facingLeft;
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

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (_mouseHookId != IntPtr.Zero)
                {
                    NativeMethods.UnhookWindowsHookEx(_mouseHookId);
                    _mouseHookId = IntPtr.Zero;
                }
                SystemEvents.DisplaySettingsChanged -= OnDisplaySettingsChanged;
                if (_timer != null) { _timer.Stop(); _timer.Dispose(); }
                if (_trayIcon != null) { _trayIcon.Visible = false; _trayIcon.Dispose(); }
                if (_menu != null) _menu.Dispose();
                if (_appIcon != null) _appIcon.Dispose();
                ClearSpriteCache();
            }
            if (_memDC != IntPtr.Zero)
            {
                NativeMethods.DeleteDC(_memDC);
                _memDC = IntPtr.Zero;
            }
            base.Dispose(disposing);
        }
    }

    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            bool createdNew;
            using (Mutex mutex = new Mutex(true, "PisicaDesktop_SingleInstance_Mutex", out createdNew))
            {
                if (!createdNew) return;
                try { NativeMethods.SetProcessDPIAware(); } catch { }
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.Run(new CatPetForm());
            }
        }
    }
}
