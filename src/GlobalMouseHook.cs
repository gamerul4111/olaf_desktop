using System;
using System.Diagnostics;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace PisicaDesktop
{
    // Ultra-lightweight global WH_MOUSE_LL listener for double-click detection anywhere on screen.
    // Never blocks clicks and does zero work on non-button-down events.
    internal sealed class GlobalMouseHook : IDisposable
    {
        private IntPtr _hookId = IntPtr.Zero;
        private NativeMethods.LowLevelMouseProc _hookProc;
        private int _lastClickTick;
        private int _lastClickX;
        private int _lastClickY;

        public event Action<Point> DoubleClicked;

        public void Install()
        {
            if (_hookId != IntPtr.Zero) return;
            try
            {
                _hookProc = HookCallback;
                using (Process curProc = Process.GetCurrentProcess())
                using (ProcessModule curMod = curProc.MainModule)
                {
                    _hookId = NativeMethods.SetWindowsHookEx(
                        NativeMethods.WH_MOUSE_LL,
                        _hookProc,
                        NativeMethods.GetModuleHandle(curMod.ModuleName),
                        0);
                }
            }
            catch { }
        }

        private IntPtr HookCallback(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode >= 0 && wParam == (IntPtr)NativeMethods.WM_LBUTTONDOWN)
            {
                NativeMethods.MSLLHOOKSTRUCT info = (NativeMethods.MSLLHOOKSTRUCT)Marshal.PtrToStructure(
                    lParam, typeof(NativeMethods.MSLLHOOKSTRUCT));

                int now = Environment.TickCount;
                int dt = now - _lastClickTick;
                int dx = Math.Abs(info.pt.x - _lastClickX);
                int dy = Math.Abs(info.pt.y - _lastClickY);

                if (dt > 0 && dt <= SystemInformation.DoubleClickTime && dx <= 8 && dy <= 8)
                {
                    _lastClickTick = 0;
                    Action<Point> handler = DoubleClicked;
                    if (handler != null)
                        handler(new Point(info.pt.x, info.pt.y));
                }
                else
                {
                    _lastClickTick = now;
                    _lastClickX = info.pt.x;
                    _lastClickY = info.pt.y;
                }
            }
            return NativeMethods.CallNextHookEx(_hookId, nCode, wParam, lParam);
        }

        public void Dispose()
        {
            if (_hookId != IntPtr.Zero)
            {
                NativeMethods.UnhookWindowsHookEx(_hookId);
                _hookId = IntPtr.Zero;
            }
        }
    }
}
