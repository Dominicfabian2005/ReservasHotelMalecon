using Hotel.Entidades;
using Hotel.Negocio;
using ProyectoReservashotel.UI;

namespace ProyectoReservashotel.Formularios;

internal class FrmReportes : PantallaBase
{
    private const int PorPagina = 12;

    private readonly ReporteService _svc = new();
    private Reporte _reporte = new();
    private int _pagina;

    private readonly Campo _desde = new("Desde", new DateTimePicker { Format = DateTimePickerFormat.Custom, CustomFormat = "dd/MM/yyyy" }, 140);
    private readonly Campo _hasta = new("Hasta", new DateTimePicker { Format = DateTimePickerFormat.Custom, CustomFormat = "dd/MM/yyyy" }, 140);
    private readonly Campo _cliente = new("Cliente", new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList }, 220);
    private readonly Campo _estado = new("Estado", new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList }, 150);
    private readonly Boton _btnConsultar = new("Consultar") { Width = 120 };

    private readonly Label _nTotal = Cifra(), _nCanceladas = Cifra(), _nIngresos = Cifra(), _nCompletadas = Cifra();

    private readonly DataGridView _grid = new();
    private readonly Label _paginaTxt = new() { AutoSize = true, Font = Tema.Pequena, ForeColor = Tema.TintaSuave };
    private readonly Boton _anterior = new("‹ Anterior", TipoBoton.Secundario) { Width = 100, Height = 32 };
    private readonly Boton _siguiente = new("Siguiente ›", TipoBoton.Secundario) { Width = 100, Height = 32 };
    private readonly GraficoServicios _grafico = new() { Dock = DockStyle.Fill };

    public override string Titulo => "Reportes";
    public override string Bajada => "Uso del hotel y cancelaciones en el rango que elijas.";

    public FrmReportes()
    {
        ArmarGraficoYGrilla();
        ArmarIndicadores();
        ArmarFiltros();
        Controls.Add(Nota);
        Nota.SendToBack();
        Load += (_, _) => Intentar(() => { CargarCombos(); Consultar(); }, Nota);
    }

    private static Label Cifra() => new() { Font = Tema.Numero, ForeColor = Tema.Bosque, AutoSize = true, Text = "0" };

    private void ArmarFiltros()
    {
        var p = new Panel { Dock = DockStyle.Top, Height = 80 };
        _desde.Location = new Point(0, 6);
        _hasta.Location = new Point(158, 6);
        _cliente.Location = new Point(316, 6);
        _estado.Location = new Point(554, 6);
        _btnConsultar.Location = new Point(724, 22);

        ((DateTimePicker)_desde.Editor).Value = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1).AddMonths(-2);
        ((DateTimePicker)_hasta.Editor).Value = DateTime.Today.AddDays(30);

        var est = (ComboBox)_estado.Editor;
        est.Items.Add("Todos");
        est.Items.AddRange(EstadosReserva.Todos);
        est.SelectedIndex = 0;

        _btnConsultar.Click += (_, _) => Intentar(Consultar, Nota);
        p.Controls.AddRange(new Control[] { _desde, _hasta, _cliente, _estado, _btnConsultar });
        Controls.Add(p);
    }

    private void ArmarIndicadores()
    {
        // Cifras sueltas separadas por líneas finas, sin cajas.
        var p = new Panel { Dock = DockStyle.Top, Height = 100 };
        (Label n, string t)[] items =
        {
            (_nTotal, "reservas en el rango"),
            (_nCanceladas, "canceladas"),
            (_nCompletadas, "completadas"),
            (_nIngresos, "ingresos estimados (sin canceladas)")
        };
        int x = 0;
        var separadores = new List<Label>();
        foreach (var (n, t) in items)
        {
            n.Location = new Point(x, 10);
            p.Controls.Add(n);
            p.Controls.Add(new Label { Text = t, Font = Tema.Texto, ForeColor = Tema.TintaSuave, AutoSize = true, Location = new Point(x + 3, 56) });
            if (x > 0) separadores.Add(n);
            x += n == _nCompletadas ? 200 : 220;
        }
        p.Paint += (_, e) =>
        {
            using var pen = new Pen(Tema.Linea);
            foreach (var n in separadores)
                e.Graphics.DrawLine(pen, n.Left - Tema.E(20), Tema.E(16), n.Left - Tema.E(20), Tema.E(76));
        };
        Controls.Add(p);
    }

    private void ArmarGraficoYGrilla()
    {
        var lado = new Tarjeta { Dock = DockStyle.Right, Width = 360 };
        var titulo = new Label { Text = "Reservas por servicio", Font = Tema.Subtitulo, ForeColor = Tema.Tinta, Dock = DockStyle.Top, Height = 40 };
        lado.Controls.Add(_grafico);
        lado.Controls.Add(titulo);

        var cuerpo = new Panel { Dock = DockStyle.Fill, Padding = new Padding(0, 0, 18, 0) };
        var marco = new Tarjeta { Dock = DockStyle.Fill, Padding = new Padding(1) };
        Tema.EstilizarGrid(_grid);
        _grid.Dock = DockStyle.Fill;
        _grid.Columns.Add(Tema.Columna("N.º", nameof(Reserva.IdReserva), 30));
        _grid.Columns.Add(Tema.Columna("Fecha", nameof(Reserva.FechaHora), 120, "dd/MM/yy h:mm tt"));
        _grid.Columns.Add(Tema.Columna("Cliente", nameof(Reserva.Cliente), 110));
        _grid.Columns.Add(Tema.Columna("Servicio", nameof(Reserva.Servicio), 140));
        _grid.Columns.Add(Tema.Columna("RD$", nameof(Reserva.Precio), 62, "#,##0"));
        _grid.Columns.Add(Tema.Columna("Estado", nameof(Reserva.Estado), 92));
        _grid.CellFormatting += (_, e) =>
        {
            if (e.RowIndex < 0 || _grid.Columns[e.ColumnIndex].DataPropertyName != nameof(Reserva.Estado)) return;
            var c = Tema.ColorEstado(e.Value as string ?? "");
            e.CellStyle!.ForeColor = e.CellStyle.SelectionForeColor = c;
            e.CellStyle.Font = Tema.TextoFuerte;
        };
        marco.Controls.Add(_grid);

        var paginas = new Panel { Dock = DockStyle.Bottom, Height = 50 };
        _anterior.Location = new Point(0, 12);
        _siguiente.Location = new Point(108, 12);
        _anterior.Click += (_, _) => { _pagina--; MostrarPagina(); };
        _siguiente.Click += (_, _) => { _pagina++; MostrarPagina(); };
        paginas.Controls.AddRange(new Control[] { _anterior, _siguiente, _paginaTxt });
        paginas.Layout += (_, _) => _paginaTxt.Location = new Point(paginas.Width - _paginaTxt.Width - 2, Tema.E(22));

        cuerpo.Controls.Add(marco);
        cuerpo.Controls.Add(paginas);

        Controls.Add(cuerpo);
        Controls.Add(lado);
    }

    private void CargarCombos()
    {
        var lista = new List<Usuario> { new() { IdUsuario = 0, Nombre = "Todos los clientes" } };
        lista.AddRange(new UsuarioService().Listar().Where(u => u.Rol == Roles.Cliente));
        var cbo = (ComboBox)_cliente.Editor;
        cbo.DisplayMember = nameof(Usuario.Nombre);
        cbo.DataSource = lista;
    }

    private void Consultar()
    {
        var desde = ((DateTimePicker)_desde.Editor).Value;
        var hasta = ((DateTimePicker)_hasta.Editor).Value;
        int id = (((ComboBox)_cliente.Editor).SelectedItem as Usuario)?.IdUsuario ?? 0;
        string est = ((ComboBox)_estado.Editor).Text;

        _reporte = _svc.Generar(desde, hasta, id == 0 ? null : id, est == "Todos" ? null : est);

        _nTotal.Text = _reporte.Total.ToString();
        _nCanceladas.Text = $"{_reporte.Canceladas}  ·  {_reporte.PorcentajeCancelacion:0}%";
        _nCompletadas.Text = _reporte.Completadas.ToString();
        _nIngresos.Text = Formato.Dinero(_reporte.Ingresos);
        _nCanceladas.ForeColor = _reporte.PorcentajeCancelacion >= 30 ? Tema.Rojo : Tema.Bosque;

        _grafico.Cargar(_reporte.PorServicio);
        _pagina = 0;
        MostrarPagina();
    }

    private void MostrarPagina()
    {
        int paginas = Math.Max(1, (int)Math.Ceiling(_reporte.Total / (double)PorPagina));
        _pagina = Math.Clamp(_pagina, 0, paginas - 1);
        _grid.DataSource = _reporte.Reservas.Skip(_pagina * PorPagina).Take(PorPagina).ToList();
        _paginaTxt.Text = $"Página {_pagina + 1} de {paginas}";
        _anterior.Enabled = _pagina > 0;
        _siguiente.Enabled = _pagina < paginas - 1;
    }
}
