using System;
using System.Windows.Forms;
using BiblioApp.Data;
using BiblioApp.Forms;
using BiblioApp.Services;

namespace BiblioApp;

internal static class Program
{
    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();
        try
        {
            DatabaseInitializer.Initialiser();
            var service = new BiblioService();
            Application.Run(new LoginForm(service));
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"BiblioApp n'a pas pu démarrer. Vérifiez que SQL Server LocalDB est installé et que la base est accessible.\n\nDétail : {ex.Message}",
                "Erreur de démarrage",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
    }
}
