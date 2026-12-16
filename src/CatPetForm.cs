using System;
using System.Drawing;
using System.Windows.Forms;
using Microsoft.Win32;

namespace PisicaDesktop
{
    // Borderless transparent always-on-top window that wires together Renderer, Behavior, Hook, and TrayMenu.
    internal sealed class CatPetForm : Form
    {
        private readonly AppSettings _settings;
        private readonly CatRenderer _renderer;
        private readonly CatBehavior _behavior;
        private readonly GlobalMouseHook _mouseHook;
        private readonly TrayMenuController _tray;
        private readonly Timer _timer;

        private bool _isDragging;
        private bool _movedDuringDrag;
        private Point _dragStartMouse;
        private Point _dragStartPos;
        private int _lastClickTick;
        private int _topMostRefreshCounter;

        public bool IsPaused { get { return _behavior.Paused; } }
        public bool IsPoseLocked { get { return _behavior.LockCurrentPose; } }

        public CatPetForm()
        {
            _settings = AppSettings.Load();
            bool holidayHat = CatSprites.IsSantaHatSeason();
            _renderer = new CatRenderer(_settings.Scale, _settings.Coat, holidayHat);
            _behavior = new CatBehavior(_settings);
            _behavior.SyncDimensions(_renderer.Scale, _renderer.WindowWidth, _renderer.WindowHeight, _renderer.ParticleHeadroom);

            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = true;
            StartPosition = FormStartPosition.Manual;
            DoubleBuffered = false;
            Size = new Size(_renderer.WindowWidth, _renderer.WindowHeight);

            _behavior.PlaceInitialPosition();

            _tray = new TrayMenuController(this, _settings, holidayHat);
            Icon = _tray.AppIcon;

            _mouseHook = new GlobalMouseHook();
            _mouseHook.DoubleClicked += OnGlobalDoubleClick;
            _mouseHook.Install();

            SystemEvents.DisplaySettingsChanged += OnDisplaySettingsChanged;

            _timer = new Timer();
            _timer.Interval = _behavior.GetDesiredTimerIntervalMs();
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

        protected override bool ShowWithoutActivation { get { return true; } }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            ApplyClickThroughStyle();
            Render(true);
        }

        // ============================================================
        // COMMANDS INVOKED BY TRAY MENU
        // ============================================================
        public void PetFromMenu()
        {
            _behavior.PetCat();
            SyncTimerAndRender(true);
        }

        public void ComeToMouseFromMenu()
        {
            _behavior.Paused = false;
            _behavior.PosY = _behavior.GetGroundY();
            _behavior.EnterState(CatState.ChaseMouse, false);
            _behavior.SpawnParticle(ParticleKind.Exclaim);
            SyncTimerAndRender(true);
        }

        public void StartChasingCursor()
        {
            _behavior.EnterState(CatState.ChaseMouse, false);
            SyncTimerAndRender(true);
        }

        public void ForceActionFromMenu(CatState targetState)
        {
            _behavior.Paused = false;
            _behavior.PosY = _behavior.GetGroundY();
            _behavior.EnterState(targetState, true);
            SyncTimerAndRender(true);
        }

        public void ChangeScale(int newScale)
        {
            if (_renderer.Scale == newScale) return;
            _settings.Scale = newScale;
            _settings.Save();
            _renderer.RebuildCache(newScale, _settings.Coat, CatSprites.IsSantaHatSeason());
            _behavior.SyncDimensions(_renderer.Scale, _renderer.WindowWidth, _renderer.WindowHeight, _renderer.ParticleHeadroom);
            Size = new Size(_renderer.WindowWidth, _renderer.WindowHeight);
            _behavior.PosY = _behavior.GetGroundY();
            _behavior.ClampPosX();
            Render(true);
        }

        public void ChangeCoat(CatCoat newCoat)
        {
            if (_renderer.Coat == newCoat) return;
            _settings.Coat = newCoat;
            _settings.Save();
            bool holidayHat = CatSprites.IsSantaHatSeason();
            _renderer.RebuildCache(_settings.Scale, newCoat, holidayHat);
            _tray.UpdateIcon(holidayHat);
            Icon = _tray.AppIcon;
            Render(true);
        }

        public void ChangeOverTaskbar(bool over)
        {
            _settings.OverTaskbar = over;
            _settings.Save();
            _behavior.SnapToGroundIfIdle();
            Render(true);
        }

        public void ToggleClickThrough()
        {
            _settings.ClickThrough = !_settings.ClickThrough;
            _settings.Save();
            ApplyClickThroughStyle();
        }

        public void TogglePause()
        {
            _behavior.Paused = !_behavior.Paused;
        }

        public void ToggleLockPose()
        {
            _behavior.LockCurrentPose = !_behavior.LockCurrentPose;
        }

        // ============================================================
        // WINDOW EVENTS & MOUSE DRAG / CLICK
        // ============================================================
        private void ApplyClickThroughStyle()
        {
            if (!IsHandleCreated) return;
            int ex = NativeMethods.GetWindowLong(Handle, NativeMethods.GWL_EXSTYLE);
            if (_settings.ClickThrough) ex |= NativeMethods.WS_EX_TRANSPARENT;
            else ex &= ~NativeMethods.WS_EX_TRANSPARENT;
            NativeMethods.SetWindowLong(Handle, NativeMethods.GWL_EXSTYLE, ex);
        }

        private void OnGlobalDoubleClick(Point pt)
        {
            if (!_settings.JumpOnDoubleClick || _behavior.Paused || _isDragging) return;
            if (!IsHandleCreated || IsDisposed) return;
            try
            {
                BeginInvoke(new Action(delegate
                {
                    _behavior.TriggerJumpToPoint(pt);
                    SyncTimerAndRender(true);
                }));
            }
            catch { }
        }

        private void OnDisplaySettingsChanged(object sender, EventArgs e)
        {
            if (IsDisposed) return;
            BeginInvoke(new Action(delegate
            {
                _behavior.RefreshScreenBounds();
                _behavior.SnapToGroundIfIdle();
                _behavior.ClampPosX();
                Render(true);
            }));
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Right)
            {
                _tray.ShowAtCursor();
                return;
            }
            if (e.Button == MouseButtons.Left)
            {
                _isDragging = true;
                _movedDuringDrag = false;
                _dragStartMouse = Cursor.Position;
                _dragStartPos = new Point((int)_behavior.PosX, (int)_behavior.PosY);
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
                _behavior.StartDragging();
            }
            if (_movedDuringDrag)
            {
                _behavior.PosX = _dragStartPos.X + dx;
                _behavior.PosY = _dragStartPos.Y + dy;
                _behavior.ClampPosX();
                float ground = _behavior.GetGroundY();
                if (_behavior.PosY > ground) _behavior.PosY = ground;
                Render(false);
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
                _behavior.DropFromDrag();
                SyncTimerAndRender(false);
                return;
            }

            int now = Environment.TickCount;
            if (now - _lastClickTick < SystemInformation.DoubleClickTime)
            {
                _lastClickTick = 0;
                if (_settings.JumpOnDoubleClick)
                    _behavior.TriggerJumpToPoint(Cursor.Position);
                else
                {
                    _behavior.PosY = _behavior.GetGroundY();
                    _behavior.EnterState(_behavior.State == CatState.Lounge ? CatState.Loaf : CatState.Lounge, true);
                    _behavior.SpawnParticle(ParticleKind.Heart);
                }
            }
            else
            {
                _lastClickTick = now;
                _behavior.PetCat();
            }
            SyncTimerAndRender(true);
        }

        // ============================================================
        // MAIN TICK & RENDER
        // ============================================================
        private void OnTick(object sender, EventArgs e)
        {
            if (_behavior.Paused) return;

            _topMostRefreshCounter++;
            if (_topMostRefreshCounter >= 45)
            {
                _topMostRefreshCounter = 0;
                _behavior.RefreshScreenBounds();
                _behavior.SnapToGroundIfIdle();
                if (IsHandleCreated)
                {
                    NativeMethods.SetWindowPos(Handle, NativeMethods.HWND_TOPMOST, 0, 0, 0, 0,
                        NativeMethods.SWP_NOMOVE | NativeMethods.SWP_NOSIZE | NativeMethods.SWP_NOACTIVATE);
                }

                // Lightweight date check (~once every 5-15s) to toggle Santa hat automatically across Dec 1 / Jan 1
                bool shouldWearHat = CatSprites.IsSantaHatSeason();
                if (shouldWearHat != _renderer.WearSantaHat)
                {
                    _renderer.RebuildCache(_settings.Scale, _settings.Coat, shouldWearHat);
                    _tray.UpdateIcon(shouldWearHat);
                    Icon = _tray.AppIcon;
                }
            }

            _behavior.Tick();
            SyncTimerAndRender(false);
        }

        private void SyncTimerAndRender(bool forceRender)
        {
            int targetInterval = _behavior.GetDesiredTimerIntervalMs();
            if (_timer != null && _timer.Interval != targetInterval)
                _timer.Interval = targetInterval;
            Render(forceRender);
        }

        private void Render(bool force)
        {
            if (!IsHandleCreated) return;
            _renderer.RenderIfNeeded(
                Handle,
                _behavior.CurrentFrame,
                _behavior.FacingLeft,
                _behavior.PosX,
                _behavior.PosY,
                _behavior.Particles,
                _behavior.HasActiveParticles(),
                force);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                SystemEvents.DisplaySettingsChanged -= OnDisplaySettingsChanged;
                if (_mouseHook != null) _mouseHook.Dispose();
                if (_timer != null) { _timer.Stop(); _timer.Dispose(); }
                if (_tray != null) _tray.Dispose();
                if (_renderer != null) _renderer.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
