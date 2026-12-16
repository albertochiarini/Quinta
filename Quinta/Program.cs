using Quinta.Core;

namespace Quinta;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();

        Application.SetUnhandledExceptionMode(
            UnhandledExceptionMode.CatchException);

        Application.ThreadException += (_, e) =>
        {
            MessageBox.Show(
                e.Exception.ToString(),
                "Quinta - Errore",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        };

        AppDomain.CurrentDomain.UnhandledException += (_, e) =>
        {
            MessageBox.Show(
                e.ExceptionObject.ToString(),
                "Quinta - Errore critico",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        };

        // Data saved before the rename (StageTimer) is copied to the new folder.
        // A failure here must never stop the app from starting.
        try
        {
            EventStorage.MigrateFrom(EventStorage.LegacyDirectory, EventStorage.DefaultDirectory);
        }
        catch (Exception)
        {
        }

        try
        {
            Application.Run(new MainForm());
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                ex.ToString(),
                "Quinta - Errore di avvio",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
    }
}
