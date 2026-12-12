using System.ComponentModel;
using System.Drawing.Drawing2D;

namespace ProyectoReservashotel.UI;

internal enum TipoBoton { Primario, Secundario, Peligro, Enlace }

/// <summary>Botón plano con hover, presionado y deshabilitado bien diferenciados.</summary>
internal class Boton : Button
{
    private readonly TipoBoton _tipo;

    public Boton(string texto, TipoBoton tipo = TipoBoton.Primario)
    {
        _tipo = tipo;
        Text = texto;
        FlatStyle = FlatStyle.Flat;
        Cursor = Cursors.Hand;
        Height = 38;
        Font = tipo == TipoBoton.Enlace ? Tema.Texto : Tema.TextoFuerte;
        UseVisualStyleBackColor = false;
        AplicarColores();
    }

    private void AplicarColores()
    {
        var f = FlatAppearance;
        switch (_tipo)
        {
            case TipoBoton.Primario:
                BackColor = Tema.Terracota; ForeColor = Color.White;
                f.BorderSize = 0;
                f.MouseOverBackColor = Tema.TerracotaOscura;
                f.MouseDownBackColor = Color.FromArgb(125, 56, 28);
                break;
            case TipoBoton.Secundario:
                BackColor = Tema.Papel; ForeColor = Tema.Bosque;
                f.BorderSize = 1; f.BorderColor = Tema.Bosque;
                f.MouseOverBackColor = Tema.VerdeFondo;
                f.MouseDownBackColor = Color.FromArgb(206, 222, 211);
                break;
            case TipoBoton.Peligro:
                BackColor = Tema.Papel; ForeColor = Tema.Rojo;
                f.BorderSize = 1; f.BorderColor = Tema.Rojo;
                f.MouseOverBackColor = Tema.RojoFondo;
                f.MouseDownBackColor = Color.FromArgb(236, 205, 196);
                break;
            case TipoBoton.Enlace:
                BackColor = Color.Transparent; ForeColor = Tema.Terracota;
                f.BorderSize = 0;
                f.MouseOverBackColor = Color.Transparent;
                f.MouseDownBackColor = Color.Transparent;
                TextAlign = ContentAlignment.MiddleLeft;
                Padding = Padding.Empty;
                AutoSize = true;
                break;
        }
    }

    protected override void OnMouseEnter(EventArgs e)
    {
        base.OnMouseEnter(e);
        if (_tipo == TipoBoton.Enlace) Font = new Font(Tema.Texto, FontStyle.Underline);
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        if (_tipo == TipoBoton.Enlace) Font = Tema.Texto;
    }

    protected override void OnEnabledChanged(EventArgs e)
    {
        base.OnEnabledChanged(e);
        if (Enabled) { AplicarColores(); return; }
        BackColor = _tipo == TipoBoton.Primario ? Color.FromArgb(222, 205, 190) : Tema.Arena;
        FlatAppearance.BorderColor = Tema.Linea;
    }

    // El texto de un botón deshabilitado se pinta gris claro por defecto, ilegible sobre arena.
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        if (Enabled || _tipo == TipoBoton.Enlace) return;
        using var b = new SolidBrush(BackColor);
        e.Graphics.FillRectangle(b, 1, 1, Width - 2, Height - 2);
        TextRenderer.DrawText(e.Graphics, Text, Font, ClientRectangle, Tema.TintaSuave,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
    }
}

/// <summary>
/// Campo de formulario: etiqueta pequeña arriba, el control sin borde y una línea
/// debajo que cambia de color con el foco o cuando hay un error.
/// </summary>
internal class Campo : Panel
{
    private readonly Label _etiqueta;
    private readonly Label _error;
    private bool _foco;
    private bool _conError;

    public Control Editor { get; }

    public Campo(string etiqueta, Control editor, int ancho = 260)
    {
        Editor = editor;
        Width = ancho;
        Height = 66;
        BackColor = Color.Transparent;

        _etiqueta = new Label
        {
            Text = etiqueta,
            Font = Tema.Etiqueta,
            ForeColor = Tema.TintaSuave,
            AutoSize = false,
            Location = new Point(0, 0),
            Size = new Size(ancho, 18)
        };

        editor.Location = new Point(0, 20);
        editor.Width = ancho;
        editor.Font = Tema.Texto;
        editor.ForeColor = Tema.Tinta;
        editor.Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Top;
        switch (editor)
        {
            case TextBox t:
                t.BorderStyle = BorderStyle.None;
                t.BackColor = Tema.Papel;
                if (!t.Multiline) t.Location = new Point(0, 25);
                break;
            case ComboBox c:
                c.FlatStyle = FlatStyle.Flat;
                c.BackColor = Tema.Papel;
                break;
            case NumericUpDown n:
                n.BorderStyle = BorderStyle.None;
                n.BackColor = Tema.Papel;
                n.Location = new Point(0, 24);
                break;
        }

        _error = new Label
        {
            Font = Tema.Pequena,
            ForeColor = Tema.Rojo,
            AutoSize = false,
            Size = new Size(ancho, 16),
            Visible = false
        };

        Controls.AddRange(new Control[] { _etiqueta, editor, _error });

        // La altura de combos, fechas y textos de una línea ya viene dada por la letra
        // (que crece con la escala de Windows) y el escalado no la toca. Se convierte
        // a medida "a 100 %" para que el alto del campo no se escale dos veces.
        bool altoFijo = editor is TextBox { Multiline: true };
        int altoEditor = altoFijo ? editor.Height : (int)Math.Ceiling(editor.Height / Tema.Factor);
        int baseLinea = editor.Top + altoEditor + 3;
        _error.Location = new Point(0, baseLinea + 2);
        Height = baseLinea + 16;

        editor.Enter += (_, _) => { _foco = true; Invalidate(); };
        editor.Leave += (_, _) => { _foco = false; Invalidate(); };
        editor.TextChanged += (_, _) => { if (_conError) LimpiarError(); };
    }

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string Texto
    {
        get => Editor.Text;
        set => Editor.Text = value;
    }

    private int BaseLinea => Editor.Bottom + Tema.E(3);

    public void MarcarError(string mensaje)
    {
        _conError = true;
        _error.Text = mensaje;
        _error.Visible = true;
        Invalidate();
    }

    public void LimpiarError()
    {
        _conError = false;
        _error.Visible = false;
        Invalidate();
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        if (_etiqueta == null) return;
        _etiqueta.Width = Width;
        _error.Width = Width;
        Editor.Width = Width;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        Color c = _conError ? Tema.Rojo : _foco ? Tema.Terracota : Tema.Linea;
        int grosor = _foco || _conError ? 2 : 1;
        using var b = new SolidBrush(c);
        e.Graphics.FillRectangle(b, 0, BaseLinea - grosor + 1, Width, grosor);
    }
}

/// <summary>Panel blanco con borde fino, para agrupar un formulario o una grilla.</summary>
internal class Tarjeta : Panel
{
    public Tarjeta()
    {
        BackColor = Tema.Papel;
        Padding = new Padding(22, 18, 22, 18);
        DoubleBuffered = true;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        using var p = new Pen(Tema.Linea);
        e.Graphics.DrawRectangle(p, 0, 0, Width - 1, Height - 1);
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        Invalidate();
    }
}

/// <summary>Franja de aviso dentro de la pantalla (éxito o problema). Se oculta sola.</summary>
internal class Nota : Label
{
    private readonly System.Windows.Forms.Timer _timer = new() { Interval = 7000 };

    public Nota()
    {
        AutoSize = false;
        Height = 0;
        Dock = DockStyle.Top;
        Font = Tema.Texto;
        Padding = new Padding(14, 0, 14, 0);
        TextAlign = ContentAlignment.MiddleLeft;
        Visible = false;
        Cursor = Cursors.Hand;
        _timer.Tick += (_, _) => Ocultar();
        Click += (_, _) => Ocultar();
    }

    public void Exito(string texto) => Mostrar(texto, Tema.VerdeFondo, Tema.Verde);
    public void Problema(string texto) => Mostrar(texto, Tema.RojoFondo, Tema.Rojo);

    private void Mostrar(string texto, Color fondo, Color letra)
    {
        Text = texto;
        BackColor = fondo;
        ForeColor = letra;
        Height = Tema.E(texto.Contains('\n') ? 54 : 38);
        Visible = true;
        _timer.Stop();
        _timer.Start();
    }

    public void Ocultar()
    {
        _timer.Stop();
        Visible = false;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        using var b = new SolidBrush(ForeColor);
        e.Graphics.FillRectangle(b, 0, 0, Tema.E(4), Height);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) _timer.Dispose();
        base.Dispose(disposing);
    }
}

/// <summary>
/// Gráfico de barras horizontales hecho a mano con GDI+: por cada servicio,
/// la parte verde son reservas activas o completadas y la terracota las canceladas.
/// </summary>
internal class GraficoServicios : Control
{
    private List<(string Nombre, int Activas, int Canceladas)> _datos = new();

    public GraficoServicios()
    {
        DoubleBuffered = true;
        BackColor = Tema.Papel;
        Font = Tema.Pequena;
        ResizeRedraw = true;
    }

    public void Cargar(IEnumerable<(string, int, int)> datos)
    {
        _datos = datos.Select(d => (d.Item1, d.Item2, d.Item3)).ToList();
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(BackColor);

        if (_datos.Count == 0)
        {
            TextRenderer.DrawText(g, "Sin reservas en este rango.", Tema.Texto, ClientRectangle, Tema.TintaSuave,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            return;
        }

        int max = Math.Max(1, _datos.Max(d => d.Activas + d.Canceladas));
        int alto = Font.Height;
        int fila = alto * 2 + Tema.E(16);
        int y = 4;
        int anchoUtil = Width - Tema.E(40);

        using var verde = new SolidBrush(Tema.Verde);
        using var terra = new SolidBrush(Tema.Terracota);
        using var riel = new SolidBrush(Tema.FilaAlterna);

        foreach (var d in _datos)
        {
            if (y + fila > Height - alto * 2) break;

            TextRenderer.DrawText(g, d.Nombre, Tema.Pequena, new Rectangle(0, y, anchoUtil, alto + 2), Tema.Tinta,
                TextFormatFlags.Left | TextFormatFlags.EndEllipsis);

            int yb = y + alto + 4;
            int hb = alto - 2;
            g.FillRectangle(riel, 0, yb, anchoUtil, hb);

            int wA = (int)Math.Round(anchoUtil * d.Activas / (double)max);
            int wC = (int)Math.Round(anchoUtil * d.Canceladas / (double)max);
            if (wA > 0) g.FillRectangle(verde, 0, yb, wA, hb);
            if (wC > 0) g.FillRectangle(terra, wA, yb, wC, hb);

            TextRenderer.DrawText(g, (d.Activas + d.Canceladas).ToString(), Tema.Etiqueta,
                new Point(wA + wC + Tema.E(6), yb - 2), Tema.TintaSuave);

            y += fila;
        }

        // Leyenda abajo
        int yl = Height - alto - 4;
        int c = Tema.E(10), m = Tema.E(14);
        g.FillRectangle(verde, 0, yl + Tema.E(3), c, c);
        TextRenderer.DrawText(g, "Confirmadas y completadas", Tema.Pequena, new Point(m, yl), Tema.TintaSuave);
        int x2 = m + TextRenderer.MeasureText("Confirmadas y completadas", Tema.Pequena).Width + m;
        g.FillRectangle(terra, x2, yl + Tema.E(3), c, c);
        TextRenderer.DrawText(g, "Canceladas", Tema.Pequena, new Point(x2 + m, yl), Tema.TintaSuave);
    }
}
