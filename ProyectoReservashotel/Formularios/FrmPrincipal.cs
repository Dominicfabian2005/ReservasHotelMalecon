using Hotel.Entidades;
using ProyectoReservashotel.UI;

namespace ProyectoReservashotel.Formularios;

internal class FrmPrincipal : FormBase
{
    private readonly Panel _menu = new();
    private readonly Panel _cabecera = new();
    private readonly Panel _contenido = new();
    private readonly Label _titulo;
    private readonly Label _bajada;
    private readonly List<ItemMenu> _items = new();
    private PantallaBase? _actual;
    private static readonly Font FMarca = new("Georgia", 15f);

    /// <summary>true si el usuario pulsó "Cerrar sesión" (Program vuelve al login).</summary>
    public bool CerroSesion { get; private set; }

    public FrmPrincipal()
    {
        var u = Sesion.Actual.Usuario!;
        Text = "Casa Malecón · Reservas";
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(1280, 760);
        MinimumSize = new Size(1080, 640);
        WindowState = FormWindowState.Maximized;

        // ---- Menú lateral ----
        _menu.Dock = DockStyle.Left;
        _menu.Width = 232;
        _menu.BackColor = Tema.Bosque;
        _menu.Paint += (_, e) =>
        {
            TextRenderer.DrawText(e.Graphics, "Casa Malecón", FMarca, new Point(Tema.E(22), Tema.E(26)), Tema.Arena);
            TextRenderer.DrawText(e.Graphics, "SISTEMA DE RESERVAS", Tema.Etiqueta, new Point(Tema.E(25), Tema.E(58)), Tema.Ocre);
            using var linea = new Pen(Color.FromArgb(55, 255, 255, 255));
            int yl = _menu.Height - Tema.E(118);
            e.Graphics.DrawLine(linea, Tema.E(24), yl, _menu.Width - Tema.E(24), yl);
        };

        int y = 112;
        void Agregar(string icono, string texto, Func<PantallaBase> crear)
        {
            var item = new ItemMenu(icono, texto) { Location = new Point(0, y), Width = _menu.Width };
            item.Click += (_, _) => { Marcar(item); Abrir(crear()); };
            _items.Add(item);
            _menu.Controls.Add(item);
            y += item.Height + 2;
        }

        // Las opciones de administración ni siquiera se crean para un cliente.
        Agregar(Tema.IcoInicio, "Inicio", () => new FrmInicio(IrAReservar));
        Agregar(Tema.IcoReservas, u.EsAdministrador ? "Reservas" : "Mis reservas", () => new FrmReservas());
        if (u.EsAdministrador)
        {
            Agregar(Tema.IcoServicios, "Servicios", () => new FrmServicios());
            Agregar(Tema.IcoUsuarios, "Usuarios", () => new FrmUsuarios());
            Agregar(Tema.IcoReportes, "Reportes", () => new FrmReportes());
        }

        var nombre = new Label
        {
            Text = u.Nombre,
            Font = Tema.TextoFuerte,
            ForeColor = Tema.Arena,
            AutoSize = false,
            AutoEllipsis = true,
            Size = new Size(_menu.Width - 48, 22),
            Location = new Point(24, 0),
            Anchor = AnchorStyles.Left | AnchorStyles.Bottom
        };
        var rol = new Label
        {
            Text = u.Rol + "  ·  " + u.Correo,
            Font = Tema.Pequena,
            ForeColor = Tema.BosqueTexto,
            AutoSize = false,
            AutoEllipsis = true,
            Size = new Size(_menu.Width - 48, 18),
            Location = new Point(24, 0),
            Anchor = AnchorStyles.Left | AnchorStyles.Bottom
        };
        var salir = new ItemMenu(Tema.IcoSalir, "Cerrar sesión") { Width = _menu.Width, Anchor = AnchorStyles.Left | AnchorStyles.Bottom };
        salir.Click += (_, _) =>
        {
            if (!Confirmar("¿Cerrar la sesión de " + u.Nombre + "?", "Cerrar sesión")) return;
            Sesion.Actual.Cerrar();
            CerroSesion = true;
            Close();
        };
        _menu.Controls.AddRange(new Control[] { nombre, rol, salir });
        _menu.Layout += (_, _) =>
        {
            nombre.Top = _menu.Height - Tema.E(104);
            rol.Top = _menu.Height - Tema.E(82);
            salir.Top = _menu.Height - Tema.E(54);
        };

        // ---- Cabecera ----
        _cabecera.Dock = DockStyle.Top;
        _cabecera.Height = 96;
        _cabecera.BackColor = Tema.Arena;
        _titulo = Rotulo("", Tema.Titulo, Tema.Tinta, 26, 22);
        _bajada = Rotulo("", Tema.Texto, Tema.TintaSuave, 29, 60);
        var hoy = new Label
        {
            Text = Hoy(),
            Font = Tema.Texto,
            ForeColor = Tema.TintaSuave,
            AutoSize = true,
            Anchor = AnchorStyles.Top | AnchorStyles.Right
        };
        _cabecera.Controls.AddRange(new Control[] { _titulo, _bajada, hoy });
        _cabecera.Layout += (_, _) => hoy.Location = new Point(_cabecera.Width - hoy.Width - Tema.E(30), Tema.E(32));

        _contenido.Dock = DockStyle.Fill;
        _contenido.BackColor = Tema.Arena;

        Controls.Add(_contenido);
        Controls.Add(_cabecera);
        Controls.Add(_menu);

        Shown += (_, _) => _items[0].PerformClick();
    }

    private static string Hoy()
    {
        string s = DateTime.Today.ToString("dddd d 'de' MMMM", Formato.Cultura);
        return char.ToUpper(s[0]) + s[1..];
    }

    private void Marcar(ItemMenu activo)
    {
        foreach (var i in _items) i.Activo = i == activo;
    }

    private void Abrir(PantallaBase pantalla)
    {
        _contenido.SuspendLayout();
        if (_actual != null)
        {
            _contenido.Controls.Remove(_actual);
            _actual.Dispose();
        }
        _actual = pantalla;
        _titulo.Text = pantalla.Titulo;
        _bajada.Text = pantalla.Bajada;
        _contenido.Controls.Add(pantalla);
        pantalla.Show();
        _contenido.ResumeLayout();
    }

    private void IrAReservar(int? idServicio)
    {
        Marcar(_items[1]);
        Abrir(new FrmReservas(idServicio));
    }
}

/// <summary>Opción del menú lateral: ícono, texto y una marca ocre cuando está activa.</summary>
internal class ItemMenu : Control
{
    private readonly string _icono;
    private bool _activo, _encima;

    public ItemMenu(string icono, string texto)
    {
        _icono = icono;
        Text = texto;
        Height = 44;
        Cursor = Cursors.Hand;
        DoubleBuffered = true;
        BackColor = Tema.Bosque;
    }

    [System.ComponentModel.Browsable(false)]
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public bool Activo
    {
        get => _activo;
        set { _activo = value; Invalidate(); }
    }

    public void PerformClick() => OnClick(EventArgs.Empty);

    protected override void OnMouseEnter(EventArgs e) { _encima = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { _encima = false; Invalidate(); base.OnMouseLeave(e); }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(_activo || _encima ? Tema.BosqueHover : Tema.Bosque);
        if (_activo)
        {
            using var b = new SolidBrush(Tema.Ocre);
            g.FillRectangle(b, 0, Tema.E(8), Tema.E(3), Height - Tema.E(16));
        }
        var color = _activo ? Color.White : Tema.BosqueTexto;
        TextRenderer.DrawText(g, _icono, Tema.Iconos, new Rectangle(Tema.E(22), 0, Tema.E(26), Height), color,
            TextFormatFlags.VerticalCenter | TextFormatFlags.HorizontalCenter);
        TextRenderer.DrawText(g, Text, _activo ? Tema.TextoFuerte : Tema.Texto, new Rectangle(Tema.E(58), 0, Width - Tema.E(60), Height), color,
            TextFormatFlags.VerticalCenter | TextFormatFlags.Left);
    }
}
