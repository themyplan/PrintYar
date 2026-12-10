using System;
using System.Threading;
using System.Windows.Forms;

namespace PrintYar.App
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.ThreadException += OnThreadException;
            AppDomain.CurrentDomain.UnhandledException += OnUnhandledException;
            Application.Run(new MainForm());
        }

        private static void OnThreadException(object sender, ThreadExceptionEventArgs e)
        {
            MessageBox.Show("یک خطای پیش‌بینی‌نشده رخ داد. برنامه تلاش می‌کند باز بماند.\n\n" +
                (e.Exception == null ? string.Empty : e.Exception.Message),
                "خطای برنامه", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }

        private static void OnUnhandledException(object sender, UnhandledExceptionEventArgs e)
        {
            var exception = e.ExceptionObject as Exception;
            MessageBox.Show("خطای مهمی رخ داد و ممکن است برنامه بسته شود.\n\n" +
                (exception == null ? string.Empty : exception.Message),
                "خطای برنامه", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
