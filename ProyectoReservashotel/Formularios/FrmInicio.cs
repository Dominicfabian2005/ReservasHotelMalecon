using Hotel.Entidades;
using Hotel.Negocio;
using ProyectoReservashotel.UI;

namespace ProyectoReservashotel.Formularios;

/// <summary>
/// Portada después del login. El administrador ve cómo viene el día;
/// el cliente ve su próxima reserva y lo que puede reservar.
/// </summary>
internal class FrmInicio : PantallaBase
{
    private readonly Action<int?> _irAReservar;
    private readonly Usuario _u = Sesion.Actual.Usuario!;

    public override string Titulo => "Hola, " + _u.Nombre.Split(' ')[0];
    public override string Bajada => _u.EsAdministrador
        ? "Así va la casa hoy."
        : "Desde aquí puedes ver lo que ofrece el hotel y apartar tu fecha.";

    public FrmInicio(Action<int?> irAReservar)
    {
        _irAReservar = irAReservar;
        Controls.Add(Nota);
        // Se arma aquí y no en Load: el escalado por DPI se aplica justo antes de Load.
        Intentar(_u.EsAdministrador ? ArmarAdministrador : ArmarCliente);
    }

    // ---------------- Administrador ----------------

    private void ArmarAdministrador()
    {
        var reservas = new ReservaService().Listar();
        var servicios = new ServicioService().ListarTodos();
        var confirmadas = reservas.Where(r => r.EstaConfirmada).ToList();

        int llegadasHoy = confirmadas.Count(r => r.FechaHora.Date == DateTime.Today);
        int semana = confirmadas.Count(r => r.FechaHora >= DateTime.Now && r.FechaHora < DateTime.Today.AddDays(8));
        int activos = servicios.Count(s => s.Estado);

        var cifras = new Panel { Dock = DockStyle.Top, Height = 104, BackColor = Tema.Arena };
        Cifra(cifras, 0, llegadasHoy.ToString(), llegadasHoy == 1 ? "reserva empieza hoy" : "reservas empiezan hoy");
        Cifra(cifras, 230, semana.ToString(), "confirmadas en los próximos 7 días");
        Cifra(cifras, 520, $"{activos} de {servicios.Count}", "servicios abiertos a reservas");

        var tarjeta = new Tarjeta { Dock = DockStyle.Fill };
        tarjeta.Controls.Add(Rotulo("Lo que viene", Tema.Subtitulo, Tema.Tinta, 22, 18));

        var proximas = confirmadas.Where(r => r.FechaHora >= DateTime.Now).OrderBy(r => r.FechaHora).Take(8).ToList();
        int y = 60;
        if (proximas.Count == 0)
            tarjeta.Controls.Add(Rotulo("No hay reservas confirmadas por delante.", Tema.Texto, Tema.TintaSuave, 22, y));

        foreach (var r in proximas)
        {
            tarjeta.Controls.Add(Rotulo(r.FechaHora.ToString("ddd d MMM", Formato.Cultura), Tema.TextoFuerte, Tema.Terracota, 22, y));
            tarjeta.Controls.Add(Rotulo(r.FechaHora.ToString("h:mm tt", Formato.Cultura), Tema.Texto, Tema.TintaSuave, 120, y));
            tarjeta.Controls.Add(Rotulo(r.Servicio, Tema.Texto, Tema.Tinta, 210, y));
            tarjeta.Controls.Add(Rotulo(r.Cliente + "  ·  " + r.DuracionLegible, Tema.Texto, Tema.TintaSuave, 480, y));
            y += 34;
        }

        var ir = new Boton("Ir a reservas", TipoBoton.Secundario) { Width = 150, Location = new Point(22, y + 12) };
        ir.Click += (_, _) => _irAReservar(null);
        tarjeta.Controls.Add(ir);

        Controls.Add(tarjeta);
        Controls.Add(cifras);
        Nota.SendToBack();
    }

    private static void Cifra(Panel p, int x, string numero, string texto)
    {
        p.Controls.Add(new Label { Text = numero, Font = Tema.Numero, ForeColor = Tema.Bosque, AutoSize = true, Location = new Point(x, 4) });
        p.Controls.Add(new Label { Text = texto, Font = Tema.Texto, ForeColor = Tema.TintaSuave, AutoSize = true, Location = new Point(x + 3, 50) });
    }

    // ---------------- Cliente ----------------

    private void ArmarCliente()
    {
        var mias = new ReservaService().Listar();
        var proxima = mias.Where(r => r.EstaConfirmada && r.FechaHora >= DateTime.Now).MinBy(r => r.FechaHora);

        var franja = new Tarjeta { Dock = DockStyle.Top, Height = 104 };
        if (proxima != null)
        {
            franja.Controls.Add(Rotulo("TU PRÓXIMA RESERVA", Tema.Etiqueta, Tema.Ocre, 22, 18));
            franja.Controls.Add(Rotulo(proxima.Servicio, Tema.Subtitulo, Tema.Tinta, 21, 38));
            franja.Controls.Add(Rotulo($"{Formato.Fecha(proxima.FechaHora)}  ·  {proxima.DuracionLegible}  ·  {Formato.Dinero(proxima.Precio)}",
                Tema.Texto, Tema.TintaSuave, 22, 66));
        }
        else
        {
            franja.Controls.Add(Rotulo("Todavía no tienes reservas por delante.", Tema.Subtitulo, Tema.Tinta, 21, 26));
            franja.Controls.Add(Rotulo("Elige algo de la lista y aparta tu fecha.", Tema.Texto, Tema.TintaSuave, 22, 58));
        }

        var separador = new Panel { Dock = DockStyle.Top, Height = 58, BackColor = Tema.Arena };
        separador.Controls.Add(Rotulo("Lo que puedes reservar", Tema.Subtitulo, Tema.Tinta, -1, 24));

        var catalogo = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoScroll = true,
            BackColor = Tema.Arena,
            Padding = new Padding(0, 6, 0, 0)
        };
        foreach (var s in new ServicioService().ListarDisponibles())
            catalogo.Controls.Add(TarjetaServicio(s));

        Controls.Add(catalogo);
        Controls.Add(separador);
        Controls.Add(franja);
        Nota.SendToBack();
    }

    private Control TarjetaServicio(Servicio s)
    {
        var t = new Tarjeta { Size = new Size(296, 176), Margin = new Padding(0, 0, 16, 16) };
        t.Controls.Add(new Label
        {
            Text = s.Nombre, Font = new Font("Georgia", 11.5f), ForeColor = Tema.Tinta,
            AutoSize = false, AutoEllipsis = true, Location = new Point(20, 18), Size = new Size(256, 24)
        });
        t.Controls.Add(new Label
        {
            Text = s.Descripcion ?? "", Font = Tema.Pequena, ForeColor = Tema.TintaSuave,
            AutoSize = false, Location = new Point(20, 46), Size = new Size(256, 52)
        });
        t.Controls.Add(Rotulo(Formato.Dinero(s.Precio), Tema.TextoFuerte, Tema.Bosque, 20, 106));
        t.Controls.Add(Rotulo(s.DuracionLegible, Tema.Pequena, Tema.TintaSuave, 22, 128));

        var reservar = new Boton("Reservar", TipoBoton.Enlace) { Location = new Point(196, 118) };
        reservar.Click += (_, _) => _irAReservar(s.IdServicio);
        t.Controls.Add(reservar);
        return t;
    }
}
