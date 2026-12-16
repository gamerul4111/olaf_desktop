using System;
using System.Drawing;
using System.Windows.Forms;

namespace PisicaDesktop
{
    // Builds and manages the System Tray icon and right-click Romanian options menu.
    internal sealed class TrayMenuController : IDisposable
    {
        private readonly AppSettings _settings;
        private readonly CatPetForm _host;
        private Icon _icon;
        private readonly ContextMenuStrip _menu;
        private readonly NotifyIcon _trayIcon;

        private ToolStripMenuItem _miCoatOlaf, _miCoatTabby, _miCoatTuxedo, _miCoatBritish;
        private ToolStripMenuItem _miScale2, _miScale3, _miScale4;
        private ToolStripMenuItem _miSpeed0, _miSpeed1, _miSpeed2;
        private ToolStripMenuItem _miPosAbove, _miPosOver;
        private ToolStripMenuItem _miMouseInter, _miChaseCursor, _miJumpDblClick, _miLockPose;
        private ToolStripMenuItem _miClickThrough, _miPause, _miStartup;

        public Icon AppIcon { get { return _icon; } }

        public TrayMenuController(CatPetForm host, AppSettings settings, bool wearSantaHat)
        {
            _host = host;
            _settings = settings;
            _icon = SpritePalette.CreateTrayIcon(_settings.Coat, wearSantaHat);
            _menu = BuildMenu();

            _trayIcon = new NotifyIcon();
            _trayIcon.Icon = _icon;
            _trayIcon.Text = "Olaf Desktop (click dreapta pt opțiuni)";
            _trayIcon.ContextMenuStrip = _menu;
            _trayIcon.Visible = true;
            _trayIcon.MouseClick += delegate(object s, MouseEventArgs me)
            {
                if (me.Button == MouseButtons.Left) _host.PetFromMenu();
            };

            UpdateChecks();
        }

        public void UpdateIcon(bool wearSantaHat)
        {
            Icon oldIcon = _icon;
            _icon = SpritePalette.CreateTrayIcon(_settings.Coat, wearSantaHat);
            _trayIcon.Icon = _icon;
            if (oldIcon != null) oldIcon.Dispose();
        }

        public void ShowAtCursor()
        {
            UpdateChecks();
            _menu.Show(Cursor.Position);
        }

        private ContextMenuStrip BuildMenu()
        {
            ContextMenuStrip menu = new ContextMenuStrip();

            ToolStripMenuItem miPet = new ToolStripMenuItem("Mângâie pisica");
            miPet.Click += delegate { _host.PetFromMenu(); };
            menu.Items.Add(miPet);

            ToolStripMenuItem miCome = new ToolStripMenuItem("Vino la mouse!");
            miCome.Click += delegate { _host.ComeToMouseFromMenu(); };
            menu.Items.Add(miCome);

            ToolStripMenuItem miAction = new ToolStripMenuItem("Acțiune acum");
            AddActionItem(miAction, "Plimbare", CatState.Walk);
            AddActionItem(miAction, "Stă jos & privește", CatState.Sit);
            AddActionItem(miAction, "Sare în două labe", CatState.JumpToCursor);
            AddActionItem(miAction, "Joacă-te cu lăbuța", CatState.PawBat);
            AddActionItem(miAction, "Poziția „pâinică” (Loaf)", CatState.Loaf);
            AddActionItem(miAction, "Pe spate (Relaxare)", CatState.Lounge);
            AddActionItem(miAction, "Se spală pe lăbuță", CatState.Groom);
            AddActionItem(miAction, "Somn ușor", CatState.Sleep);
            menu.Items.Add(miAction);

            menu.Items.Add(new ToolStripSeparator());

            _miMouseInter = new ToolStripMenuItem("Interacțiune cu mouse-ul");
            _miMouseInter.Click += delegate
            {
                _settings.MouseInteractive = !_settings.MouseInteractive;
                _settings.Save();
                UpdateChecks();
            };
            menu.Items.Add(_miMouseInter);

            _miChaseCursor = new ToolStripMenuItem("Urmărește mereu cursorul");
            _miChaseCursor.Click += delegate
            {
                _settings.ChaseCursor = !_settings.ChaseCursor;
                _settings.Save();
                if (_settings.ChaseCursor) _host.StartChasingCursor();
                UpdateChecks();
            };
            menu.Items.Add(_miChaseCursor);

            _miJumpDblClick = new ToolStripMenuItem("Sare în două labe la dublu-click");
            _miJumpDblClick.Click += delegate
            {
                _settings.JumpOnDoubleClick = !_settings.JumpOnDoubleClick;
                _settings.Save();
                UpdateChecks();
            };
            menu.Items.Add(_miJumpDblClick);

            _miLockPose = new ToolStripMenuItem("Rămâne în poziția curentă (nu pleacă)");
            _miLockPose.Click += delegate
            {
                _host.ToggleLockPose();
                UpdateChecks();
            };
            menu.Items.Add(_miLockPose);

            menu.Items.Add(new ToolStripSeparator());

            ToolStripMenuItem miCoat = new ToolStripMenuItem("Blană");
            _miCoatOlaf    = new ToolStripMenuItem("Olaf (de bază)");
            _miCoatTabby   = new ToolStripMenuItem("Misu (Tabby)");
            _miCoatTuxedo  = new ToolStripMenuItem("Oreo (Tuxedo)");
            _miCoatBritish = new ToolStripMenuItem("Puppy (Scottish Fold)");
            _miCoatOlaf.Click    += delegate { _host.ChangeCoat(CatCoat.Olaf); UpdateChecks(); };
            _miCoatTabby.Click   += delegate { _host.ChangeCoat(CatCoat.Tabby); UpdateChecks(); };
            _miCoatTuxedo.Click  += delegate { _host.ChangeCoat(CatCoat.Tuxedo); UpdateChecks(); };
            _miCoatBritish.Click += delegate { _host.ChangeCoat(CatCoat.BritishGrey); UpdateChecks(); };
            miCoat.DropDownItems.AddRange(new ToolStripItem[] { _miCoatOlaf, _miCoatTabby, _miCoatTuxedo, _miCoatBritish });
            menu.Items.Add(miCoat);

            ToolStripMenuItem miSize = new ToolStripMenuItem("Mărime");
            _miScale2 = new ToolStripMenuItem("Mică (2x)");
            _miScale3 = new ToolStripMenuItem("Normală (3x)");
            _miScale4 = new ToolStripMenuItem("Mare (4x)");
            _miScale2.Click += delegate { _host.ChangeScale(2); UpdateChecks(); };
            _miScale3.Click += delegate { _host.ChangeScale(3); UpdateChecks(); };
            _miScale4.Click += delegate { _host.ChangeScale(4); UpdateChecks(); };
            miSize.DropDownItems.AddRange(new ToolStripItem[] { _miScale2, _miScale3, _miScale4 });
            menu.Items.Add(miSize);

            ToolStripMenuItem miSpeed = new ToolStripMenuItem("Viteză");
            _miSpeed0 = new ToolStripMenuItem("Liniștită");
            _miSpeed1 = new ToolStripMenuItem("Normală");
            _miSpeed2 = new ToolStripMenuItem("Energică");
            _miSpeed0.Click += delegate { SetSpeed(0); };
            _miSpeed1.Click += delegate { SetSpeed(1); };
            _miSpeed2.Click += delegate { SetSpeed(2); };
            miSpeed.DropDownItems.AddRange(new ToolStripItem[] { _miSpeed0, _miSpeed1, _miSpeed2 });
            menu.Items.Add(miSpeed);

            ToolStripMenuItem miPos = new ToolStripMenuItem("Poziție pe bară");
            _miPosAbove = new ToolStripMenuItem("Deasupra barei de jos");
            _miPosOver = new ToolStripMenuItem("Peste bara de jos");
            _miPosAbove.Click += delegate { _host.ChangeOverTaskbar(false); UpdateChecks(); };
            _miPosOver.Click += delegate { _host.ChangeOverTaskbar(true); UpdateChecks(); };
            miPos.DropDownItems.AddRange(new ToolStripItem[] { _miPosAbove, _miPosOver });
            menu.Items.Add(miPos);

            _miClickThrough = new ToolStripMenuItem("Click-through (nu bloca click-urile)");
            _miClickThrough.Click += delegate
            {
                _host.ToggleClickThrough();
                UpdateChecks();
            };
            menu.Items.Add(_miClickThrough);

            _miPause = new ToolStripMenuItem("Pauză");
            _miPause.Click += delegate
            {
                _host.TogglePause();
                UpdateChecks();
            };
            menu.Items.Add(_miPause);

            menu.Items.Add(new ToolStripSeparator());

            _miStartup = new ToolStripMenuItem("Pornește odată cu Windows");
            _miStartup.Click += delegate
            {
                AppSettings.ToggleStartup();
                UpdateChecks();
            };
            menu.Items.Add(_miStartup);

            ToolStripMenuItem miExit = new ToolStripMenuItem("Ieșire");
            miExit.Click += delegate { _host.Close(); };
            menu.Items.Add(miExit);

            return menu;
        }

        private void AddActionItem(ToolStripMenuItem parent, string label, CatState targetState)
        {
            ToolStripMenuItem item = new ToolStripMenuItem(label);
            item.Click += delegate
            {
                _host.ForceActionFromMenu(targetState);
                UpdateChecks();
            };
            parent.DropDownItems.Add(item);
        }

        private void SetSpeed(int mode)
        {
            _settings.SpeedMode = mode;
            _settings.Save();
            UpdateChecks();
        }

        public void UpdateChecks()
        {
            _miCoatOlaf.Checked = (_settings.Coat == CatCoat.Olaf);
            _miCoatTabby.Checked = (_settings.Coat == CatCoat.Tabby);
            _miCoatTuxedo.Checked = (_settings.Coat == CatCoat.Tuxedo);
            _miCoatBritish.Checked = (_settings.Coat == CatCoat.BritishGrey);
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
            _miLockPose.Checked = _host.IsPoseLocked;
            _miClickThrough.Checked = _settings.ClickThrough;
            _miPause.Checked = _host.IsPaused;
            _miStartup.Checked = AppSettings.IsStartupEnabled();
        }

        public void Dispose()
        {
            if (_trayIcon != null) { _trayIcon.Visible = false; _trayIcon.Dispose(); }
            if (_menu != null) _menu.Dispose();
            if (_icon != null) _icon.Dispose();
        }
    }
}
