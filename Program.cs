using SPIDERS_UMBRELLA_CORPORATION.UI;
using System;
using System.Threading;
using System.Windows.Forms;

namespace SPIDERS_UMBRELLA_CORPORATION
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += OnApplicationThreadException;
            AppDomain.CurrentDomain.UnhandledException += OnDomainUnhandledException;

#if !DEBUG
            if (Debugger.IsAttached || SecurityUtils.IsDebuggerPresent())
            {
                Environment.Exit(0);
            }
#endif

            using (var mainForm = new Form1())
            {
                Application.Run(mainForm);
            }
        }

        private static void OnApplicationThreadException(object sender, ThreadExceptionEventArgs e)
        {
            ShowFatalError(e.Exception);
        }

        private static void OnDomainUnhandledException(object sender, UnhandledExceptionEventArgs e)
        {
            ShowFatalError(e.ExceptionObject as Exception);
        }

        private static void ShowFatalError(Exception ex)
        {
            string message = ex != null
                ? $"A containment fault occurred:\n{ex.Message}"
                : "An unexpected fatal containment fault occurred.";

            MessageBox.Show(
                message,
                "UMBRELLA CORP // KERNEL FAULT",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
    }
}