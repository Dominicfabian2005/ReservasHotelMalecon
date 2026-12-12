using Hotel.Entidades;
using Hotel.Negocio;
using ProyectoReservashotel.UI;

namespace ProyectoReservashotel.Formularios;

internal class FrmServicios : PantallaBase
{
    private readonly ServicioService _svc = new();
    private List<Servicio> _todos = new();
    private Servicio? _editando;

    private readonly DataGridView _grid = new();
    private readonly Campo _buscar = new("Buscar", new TextBox { PlaceholderText = "Nombre del servicio" }, 250);
    private readonly CheckBox _verInactivos = new() { Text = "Mostrar inactivos", AutoSize = true, Checked = true, ForeColor = Tema.Tinta };

    private readonly Label _tituloForm = new() { Font = Tema.Subtitulo, ForeColor = Tema.Tinta, AutoSize = true, Location = new Point(22, 18) };
    private readonly Campo _nombre = new("Nombre", new TextBox { MaxLength = 100 }, 300);
    private readonly Campo _descripcion = new("Descripción", new TextBox { Multiline = true, Height = 54, MaxLength = 250 }, 300);
    private readonly Campo _precio = new("Precio (RD$)", new NumericUpDown { Maximum = 9999999, DecimalPlaces = 2, ThousandsSeparator = true, Increment = 100 }, 300);
    private readonly Campo _duracion = new("Duración", new NumericUpDown { Minimum = 1, Maximum = 100000 }, 140);
    private readonly Campo _unidad = new("En", new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList }, 140);
    private readonly CheckBox _activo = new() { Text = "Disponible para reservas", AutoSize = true, Checked = true, ForeColor = Tema.Tinta };
    private readonly Boton _btnGuardar = new("Guardar servicio") { Width = 300 };
    private readonly Boton _btnEstado = new("Desactivar", TipoBoton.Peligro) { Width = 145 };
    private readonly Boton _btnNuevo = new("Nuevo", TipoBoton.Secundario) { Width = 145 };

    public override string Titulo => "Servicios";
    public override string Bajada => "Habitaciones, spa, salón y traslados. Un servicio inactivo deja de aparecer para reservar.";

    public FrmServicios()
    {
        ArmarFormulario();
        ArmarLista();
        Controls.Add(Nota);
        Nota.SendToBack();
        Load += (_, _) => Intentar(Recargar, Nota);
    }

    private void ArmarLista()
    {
        var cuerpo = new Panel { Dock = DockStyle.Fill, Padding = new Padding(0, 0, 18, 0) };
        var filtros = new Panel { Dock = DockStyle.Top, Height = 78 };
        _buscar.Location = new Point(0, 6);
        _verInactivos.Location = new Point(272, 30);
        filtros.Controls.AddRange(new Control[] { _buscar, _verInactivos });
        _buscar.Editor.TextChanged += (_, _) => Filtrar();
        _verInactivos.CheckedChanged += (_, _) => Filtrar();

        var marco = new Tarjeta { Dock = DockStyle.Fill, Padding = new Padding(1) };
        Tema.EstilizarGrid(_grid);
        _grid.Dock = DockStyle.Fill;
        _grid.Columns.Add(Tema.Columna("Servicio", nameof(Servicio.Nombre), 170));
        _grid.Columns.Add(Tema.Columna("Duración", nameof(Servicio.DuracionLegible), 70));
        _grid.Columns.Add(Tema.Columna("Precio", nameof(Servicio.Precio), 80, "'RD$ '#,##0.00"));
        _grid.Columns.Add(Tema.Columna("Estado", nameof(Servicio.Estado), 60));
        _grid.CellFormatting += (_, e) =>
        {
            if (e.RowIndex < 0 || _grid.Columns[e.ColumnIndex].DataPropertyName != nameof(Servicio.Estado)) return;
            bool activo = e.Value is true;
            e.Value = activo ? "Activo" : "Inactivo";
            e.CellStyle!.ForeColor = e.CellStyle.SelectionForeColor = activo ? Tema.Verde : Tema.Gris;
            e.CellStyle.Font = Tema.TextoFuerte;
            e.FormattingApplied = true;
        };
        _grid.SelectionChanged += (_, _) => { if (_grid.Focused) Editar(_grid.CurrentRow?.DataBoundItem as Servicio); };
        _grid.CellClick += (_, e) => { if (e.RowIndex >= 0) Editar(_grid.CurrentRow?.DataBoundItem as Servicio); };
        marco.Controls.Add(_grid);

        cuerpo.Controls.Add(marco);
        cuerpo.Controls.Add(filtros);
        Controls.Add(cuerpo);
        cuerpo.BringToFront();
    }

    private void ArmarFormulario()
    {
        var t = new Tarjeta { Dock = DockStyle.Right, Width = 346, AutoScroll = true };
        int x = 22;
        int y = Apilar(t, x, 62, 6, _nombre, _descripcion, _precio);
        _duracion.Location = new Point(x, y);
        _unidad.Location = new Point(x + 160, y);
        y += _duracion.Height + 8;
        _activo.Location = new Point(x, y);
        _btnGuardar.Location = new Point(x, y + 38);
        _btnNuevo.Location = new Point(x, y + 86);
        _btnEstado.Location = new Point(x + 155, y + 86);

        var unidad = (ComboBox)_unidad.Editor;
        unidad.Items.AddRange(new object[] { "minutos", "horas", "noches" });
        unidad.SelectedIndex = 0;

        _btnGuardar.Click += (_, _) => Guardar();
        _btnNuevo.Click += (_, _) => Editar(null);
        _btnEstado.Click += (_, _) => CambiarEstado();

        t.Controls.AddRange(new Control[] { _tituloForm, _nombre, _descripcion, _precio, _duracion, _unidad, _activo, _btnGuardar, _btnNuevo, _btnEstado });
        Controls.Add(t);
    }

    private void Recargar()
    {
        int? id = _editando?.IdServicio;
        _todos = _svc.ListarTodos();
        Filtrar();
        Editar(id == null ? null : _todos.FirstOrDefault(s => s.IdServicio == id));
    }

    private void Filtrar()
    {
        string texto = _buscar.Texto.Trim();
        var q = _todos.AsEnumerable();
        if (!_verInactivos.Checked) q = q.Where(s => s.Estado);
        if (texto.Length > 0) q = q.Where(s => s.Nombre.Contains(texto, StringComparison.CurrentCultureIgnoreCase));
        _grid.DataSource = q.ToList();
        _grid.ClearSelection();
    }

    private void Editar(Servicio? s)
    {
        _editando = s;
        foreach (var c in new[] { _nombre, _descripcion, _precio, _duracion }) c.LimpiarError();

        var unidad = (ComboBox)_unidad.Editor;
        var dur = (NumericUpDown)_duracion.Editor;

        if (s == null)
        {
            _tituloForm.Text = "Nuevo servicio";
            _nombre.Texto = "";
            _descripcion.Texto = "";
            ((NumericUpDown)_precio.Editor).Value = 0;
            dur.Value = 60;
            unidad.SelectedIndex = 0;
            _activo.Checked = true;
            _btnEstado.Visible = false;
            _grid.ClearSelection();
            return;
        }

        _tituloForm.Text = "Editar servicio";
        _nombre.Texto = s.Nombre;
        _descripcion.Texto = s.Descripcion ?? "";
        ((NumericUpDown)_precio.Editor).Value = s.Precio;

        // Se muestra en la unidad más cómoda: 1440 min = 1 noche, 90 min = 90 minutos.
        if (s.Duracion % 1440 == 0) { unidad.SelectedIndex = 2; dur.Value = s.Duracion / 1440; }
        else if (s.Duracion % 60 == 0) { unidad.SelectedIndex = 1; dur.Value = s.Duracion / 60; }
        else { unidad.SelectedIndex = 0; dur.Value = s.Duracion; }

        _activo.Checked = s.Estado;
        _btnEstado.Visible = true;
        _btnEstado.Text = s.Estado ? "Desactivar" : "Activar";
    }

    private int DuracionEnMinutos()
    {
        int n = (int)((NumericUpDown)_duracion.Editor).Value;
        return ((ComboBox)_unidad.Editor).SelectedIndex switch { 1 => n * 60, 2 => n * 1440, _ => n };
    }

    private void Guardar()
    {
        if (string.IsNullOrWhiteSpace(_nombre.Texto)) { _nombre.MarcarError("El servicio necesita un nombre."); return; }

        var s = new Servicio
        {
            IdServicio = _editando?.IdServicio ?? 0,
            Nombre = _nombre.Texto,
            Descripcion = _descripcion.Texto,
            Precio = ((NumericUpDown)_precio.Editor).Value,
            Duracion = DuracionEnMinutos(),
            Estado = _activo.Checked
        };

        if (!Intentar(() => _svc.Guardar(s), Nota)) return;
        Nota.Exito(_editando == null ? $"\"{s.Nombre}\" quedó creado." : $"Cambios guardados en \"{s.Nombre}\".");
        _editando = s;
        Intentar(Recargar, Nota);
    }

    private void CambiarEstado()
    {
        var s = _editando;
        if (s == null) return;
        string accion = s.Estado ? "desactivar" : "activar";
        string extra = s.Estado ? "\n\nNo se podrá reservar, pero sus reservas actuales no se tocan." : "";
        if (!Confirmar($"¿Seguro que quieres {accion} \"{s.Nombre}\"?{extra}")) return;

        if (!Intentar(() => _svc.CambiarEstado(s.IdServicio, !s.Estado), Nota)) return;
        Nota.Exito($"\"{s.Nombre}\" ahora está {(s.Estado ? "inactivo" : "activo")}.");
        Intentar(Recargar, Nota);
    }
}
