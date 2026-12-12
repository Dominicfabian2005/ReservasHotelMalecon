using System.Drawing.Drawing2D;
using Hotel.Negocio;
using ProyectoReservashotel.UI;

namespace ProyectoReservashotel.Formularios;

internal class FrmLogin : FormBase
{
    private readonly UsuarioService _usuarios = new();

    private readonly Panel _lado = new();
    private readonly Panel _pLogin = new();
    private readonly Panel _pRegistro = new();
    private readonly Nota _nota = new();

    private readonly Campo _correo = new("Usuario o correo", new TextBox(), 300);
    private readonly Campo _clave = new("Contraseña", new TextBox { UseSystemPasswordChar = true }, 300);
    private readonly Boton _entrar = new("Entrar") { Width = 300 };

    private readonly Campo _rNombre = new("Nombre completo", new TextBox(), 300);
    private readonly Campo _rCorreo = new("Correo electrónico", new TextBox(), 300);
    private readonly Campo _rClave = new("Contraseña", new TextBox { UseSystemPasswordChar = true }, 300);
    private readonly Campo _rConfirma = new("Repite la contraseña", new TextBox { UseSystemPasswordChar = true }, 300);
    private readonly Boton _crear = new("Crear mi cuenta") { Width = 300 };

    private Point _arrastre, _origen;

    private static readonly Font FMarca = new("Segoe UI Semibold", 8.25f);
    private static readonly Font FCasa = new("Georgia", 34f);
    private static readonly Font FMalecon = new("Georgia", 34f, FontStyle.Italic);

    public FrmLogin()
    {
        Text = "Casa Malecón · Iniciar sesión";
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(880, 560);
        BackColor = Tema.Papel;

        ArmarLado();
        ArmarLogin();
        ArmarRegistro();

        var cerrar = new Label
        {
            Text = "",
            Font = new Font(Tema.Iconos.FontFamily, 9f),
            ForeColor = Tema.TintaSuave,
            AutoSize = false,
            Size = new Size(46, 34),
            TextAlign = ContentAlignment.MiddleCenter,
            Location = new Point(ClientSize.Width - 46, 0),
            Anchor = AnchorStyles.Top | AnchorStyles.Right,
            Cursor = Cursors.Hand
        };
        cerrar.MouseEnter += (_, _) => { cerrar.BackColor = Tema.Rojo; cerrar.ForeColor = Color.White; };
        cerrar.MouseLeave += (_, _) => { cerrar.BackColor = Color.Transparent; cerrar.ForeColor = Tema.TintaSuave; };
        cerrar.Click += (_, _) => Close();

        var derecha = new Panel { Dock = DockStyle.Fill, BackColor = Tema.Papel };
        _nota.Dock = DockStyle.Bottom;
        derecha.Controls.AddRange(new Control[] { _pLogin, _pRegistro, _nota });

        Controls.Add(cerrar);
        Controls.Add(derecha);
        Controls.Add(_lado);
        cerrar.BringToFront();

        // Se puede mover la ventana arrastrando el panel verde o el fondo.
        foreach (Control c in new Control[] { _lado, derecha, _pLogin, _pRegistro })
        {
            c.MouseDown += (_, e) => { if (e.Button == MouseButtons.Left) { _arrastre = Cursor.Position; _origen = Location; } };
            c.MouseMove += (_, e) =>
            {
                if (e.Button != MouseButtons.Left) return;
                Location = new Point(_origen.X + Cursor.Position.X - _arrastre.X, _origen.Y + Cursor.Position.Y - _arrastre.Y);
            };
        }

        MostrarLogin();
    }

    private void ArmarLado()
    {
        _lado.Dock = DockStyle.Left;
        _lado.Width = 360;
        _lado.BackColor = Tema.Bosque;
        _lado.Paint += PintarLado;
    }

    private void PintarLado(object? sender, PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        int w = _lado.Width, h = _lado.Height;
        Func<int, int> E = Tema.E;

        TextRenderer.DrawText(g, "HOTEL", FMarca, new Point(E(44), E(70)), Tema.Ocre);
        TextRenderer.DrawText(g, "Casa", FCasa, new Point(E(38), E(88)), Tema.Arena);
        TextRenderer.DrawText(g, "Malecón", FMalecon, new Point(E(38), E(140)), Tema.Arena);

        using (var ocre = new Pen(Tema.Ocre, E(2)))
            g.DrawLine(ocre, E(46), E(214), E(96), E(214));

        TextRenderer.DrawText(g, "Zona Colonial, Santo Domingo. Dieciocho habitaciones frente al mar y una recepción que no cierra.",
            Tema.Texto, new Rectangle(E(44), E(232), w - E(80), E(120)), Tema.BosqueTexto, TextFormatFlags.WordBreak);

        // Las olas del malecón, tres trazos sueltos al pie del panel.
        for (int i = 0; i < 3; i++)
        {
            using var pen = new Pen(Color.FromArgb(70 - i * 18, Tema.Arena), 1.4f * Tema.Factor);
            int baseY = h - E(120) + i * E(20);
            var pts = new List<PointF>();
            for (int x = -10; x <= w + 10; x += 6)
                pts.Add(new PointF(x, baseY + (float)(Math.Sin((x / Tema.Factor + i * 40) / 34.0) * (5 - i) * Tema.Factor)));
            g.DrawCurve(pen, pts.ToArray());
        }

        TextRenderer.DrawText(g, "Recepción  ·  (809) 555-0147", Tema.Pequena, new Point(E(44), h - E(40)), Tema.BosqueTexto);
    }

    private void ArmarLogin()
    {
        _pLogin.Dock = DockStyle.Fill;
        _pLogin.BackColor = Tema.Papel;

        int x = 80;
        var titulo = Rotulo("Iniciar sesión", Tema.Titulo, Tema.Tinta, x - 2, 100);
        var bajada = Rotulo("Entra con tu correo, o con tu usuario si eres del personal.", Tema.Texto, Tema.TintaSuave, x, 146);

        _correo.Location = new Point(x, 196);
        _clave.Location = new Point(x, 270);

        var ver = new CheckBox
        {
            Text = "Mostrar contraseña",
            Font = Tema.Pequena,
            ForeColor = Tema.TintaSuave,
            AutoSize = true,
            Location = new Point(x, 340)
        };
        ver.CheckedChanged += (_, _) => ((TextBox)_clave.Editor).UseSystemPasswordChar = !ver.Checked;

        _entrar.Location = new Point(x, 378);
        _entrar.Click += (_, _) => Entrar();

        var registrarme = Enlace("¿Primera vez en Casa Malecón? Crea tu cuenta", "Crea tu cuenta", x, 446);
        registrarme.LinkClicked += (_, _) => MostrarRegistro();

        var pista = Rotulo("Administración: casamalecon  /  Marcelo123", Tema.Pequena, Color.FromArgb(170, 160, 146), x, 500);

        _pLogin.Controls.AddRange(new Control[] { titulo, bajada, _correo, _clave, ver, _entrar, registrarme, pista });
    }

    private void ArmarRegistro()
    {
        _pRegistro.Dock = DockStyle.Fill;
        _pRegistro.BackColor = Tema.Papel;

        int x = 80;
        var titulo = Rotulo("Crea tu cuenta", Tema.Titulo, Tema.Tinta, x - 2, 50);
        var bajada = Rotulo("Con ella podrás reservar y ver tu historial.", Tema.Texto, Tema.TintaSuave, x, 96);

        _rNombre.Location = new Point(x, 134);
        _rCorreo.Location = new Point(x, 204);
        _rClave.Location = new Point(x, 274);
        _rConfirma.Location = new Point(x, 344);
        var regla = Rotulo("Mínimo 8 caracteres, con letras y números.", Tema.Pequena, Tema.TintaSuave, x, 410);

        _crear.Location = new Point(x, 438);
        _crear.Click += (_, _) => Registrar();

        var volver = Enlace("¿Ya tienes cuenta? Inicia sesión", "Inicia sesión", x, 494);
        volver.LinkClicked += (_, _) => MostrarLogin();

        _pRegistro.Controls.AddRange(new Control[] { titulo, bajada, _rNombre, _rCorreo, _rClave, _rConfirma, regla, _crear, volver });
    }

    private static LinkLabel Enlace(string texto, string parteEnlace, int x, int y) => new()
    {
        Text = texto,
        LinkArea = new LinkArea(texto.IndexOf(parteEnlace), parteEnlace.Length),
        Font = Tema.Texto,
        ForeColor = Tema.TintaSuave,
        LinkColor = Tema.Terracota,
        ActiveLinkColor = Tema.TerracotaOscura,
        LinkBehavior = LinkBehavior.HoverUnderline,
        AutoSize = true,
        Location = new Point(x, y)
    };

    private void MostrarLogin()
    {
        _pRegistro.Visible = false;
        _pLogin.Visible = true;
        AcceptButton = _entrar;
        _correo.Editor.Focus();
    }

    private void MostrarRegistro()
    {
        _nota.Ocultar();
        _pLogin.Visible = false;
        _pRegistro.Visible = true;
        AcceptButton = _crear;
        _rNombre.Editor.Focus();
    }

    private void Entrar()
    {
        bool ok = true;
        if (string.IsNullOrWhiteSpace(_correo.Texto)) { _correo.MarcarError("Escribe tu usuario o correo."); ok = false; }
        if (string.IsNullOrEmpty(_clave.Texto)) { _clave.MarcarError("Escribe tu contraseña."); ok = false; }
        if (!ok) return;

        _entrar.Enabled = false;
        bool entro = Intentar(() => _usuarios.IniciarSesion(_correo.Texto, _clave.Texto), _nota);
        _entrar.Enabled = true;

        if (!entro)
        {
            _clave.Texto = "";
            _clave.Editor.Focus();
            return;
        }

        DialogResult = DialogResult.OK;
        Close();
    }

    private void Registrar()
    {
        bool ok = true;
        if (string.IsNullOrWhiteSpace(_rNombre.Texto)) { _rNombre.MarcarError("¿Cómo te llamas?"); ok = false; }
        if (string.IsNullOrWhiteSpace(_rCorreo.Texto)) { _rCorreo.MarcarError("Necesitamos un correo para enviarte las reservas."); ok = false; }
        if (_rClave.Texto.Length < 8) { _rClave.MarcarError("Muy corta: mínimo 8 caracteres."); ok = false; }
        if (_rConfirma.Texto != _rClave.Texto) { _rConfirma.MarcarError("No coincide con la contraseña."); ok = false; }
        if (!ok) return;

        bool creado = Intentar(() => _usuarios.RegistrarCliente(_rNombre.Texto, _rCorreo.Texto, _rClave.Texto, _rConfirma.Texto), _nota);
        if (!creado) return;

        _correo.Texto = _rCorreo.Texto.Trim();
        _clave.Texto = "";
        foreach (var c in new[] { _rNombre, _rCorreo, _rClave, _rConfirma }) c.Texto = "";
        MostrarLogin();
        _clave.Editor.Focus();
        _nota.Exito("Cuenta creada. Escribe tu contraseña para entrar.");
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        using var p = new Pen(Tema.Linea);
        e.Graphics.DrawRectangle(p, 0, 0, ClientSize.Width - 1, ClientSize.Height - 1);
    }
}
