using System;
using System.Threading;
using System.Windows.Forms;

namespace PisicaDesktop
{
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
