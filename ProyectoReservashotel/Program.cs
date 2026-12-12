using Hotel.Entidades;
using ProyectoReservashotel.Formularios;

namespace ProyectoReservashotel;

internal static class Program
{
    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();
        Thread.CurrentThread.CurrentCulture = Formato.Cultura;
        Thread.CurrentThread.CurrentUICulture = Formato.Cultura;

        Application.ThreadException += (_, e) =>
            MessageBox.Show("Ocurrió un error inesperado:\n\n" + e.Exception.Message, "Hotel Casa Malecón",
                MessageBoxButtons.OK, MessageBoxIcon.Error);

        // Login -> principal. Si cierran sesión se vuelve al login; si cierran la ventana, se sale.
        while (true)
        {
            using (var login = new FrmLogin())
            {
                if (login.ShowDialog() != DialogResult.OK) return;
            }

            using var principal = new FrmPrincipal();
            Application.Run(principal);
            if (!principal.CerroSesion) return;
        }
    }
}
