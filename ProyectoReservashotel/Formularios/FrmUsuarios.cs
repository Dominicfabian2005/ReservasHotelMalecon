using Hotel.Entidades;
using Hotel.Negocio;
using ProyectoReservashotel.UI;

namespace ProyectoReservashotel.Formularios;

internal class FrmUsuarios : PantallaBase
{
    private readonly UsuarioService _svc = new();
    private List<Usuario> _todos = new();
    private Usuario? _editando;

    private readonly DataGridView _grid = new();
    private readonly Campo _buscar = new("Buscar", new TextBox { PlaceholderText = "Nombre o correo" }, 250);
    private readonly Campo _filtroRol = new("Rol", new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList }, 150);

    private readonly Label _tituloForm = new() { Font = Tema.Subtitulo, ForeColor = Tema.Tinta, AutoSize = true, Location = new Point(22, 18) };
    private readonly Campo _nombre = new("Nombre completo", new TextBox { MaxLength = 100 }, 300);
    private readonly Campo _correo = new("Correo", new TextBox { MaxLength = 120 }, 300);
    private readonly Campo _rol = new("Rol", new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList }, 300);
    private readonly Campo _clave = new("Contraseña", new TextBox { UseSystemPasswordChar = true }, 300);
    private readonly Label _pistaClave = new() { Font = Tema.Pequena, ForeColor = Tema.TintaSuave, AutoSize = false, Size = new Size(300, 34) };
    private readonly Boton _btnGuardar = new("Guardar usuario") { Width = 300 };
    private readonly Boton _btnNuevo = new("Nuevo", TipoBoton.Secundario) { Width = 145 };
    private readonly Boton _btnEstado = new("Desactivar", TipoBoton.Peligro) { Width = 145 };

    public override string Titulo => "Usuarios";
    public override string Bajada => "Clientes y personal con acceso. Desactivar una cuenta le impide entrar, pero conserva su historial.";

    public FrmUsuarios()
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
        _filtroRol.Location = new Point(270, 6);
        var cbo = (ComboBox)_filtroRol.Editor;
        cbo.Items.AddRange(new object[] { "Todos", Roles.Cliente, Roles.Administrador });
        cbo.SelectedIndex = 0;
        filtros.Controls.AddRange(new Control[] { _buscar, _filtroRol });
        _buscar.Editor.TextChanged += (_, _) => Filtrar();
        cbo.SelectedIndexChanged += (_, _) => Filtrar();

        var marco = new Tarjeta { Dock = DockStyle.Fill, Padding = new Padding(1) };
        Tema.EstilizarGrid(_grid);
        _grid.Dock = DockStyle.Fill;
        _grid.Columns.Add(Tema.Columna("Nombre", nameof(Usuario.Nombre), 130));
        _grid.Columns.Add(Tema.Columna("Correo", nameof(Usuario.Correo), 150));
        _grid.Columns.Add(Tema.Columna("Rol", nameof(Usuario.Rol), 80));
        _grid.Columns.Add(Tema.Columna("Estado", nameof(Usuario.Estado), 60));
        _grid.CellFormatting += (_, e) =>
        {
            if (e.RowIndex < 0) return;
            string prop = _grid.Columns[e.ColumnIndex].DataPropertyName;
            if (prop == nameof(Usuario.Estado))
            {
                bool activo = e.Value is true;
                e.Value = activo ? "Activa" : "Desactivada";
                e.CellStyle!.ForeColor = e.CellStyle.SelectionForeColor = activo ? Tema.Verde : Tema.Gris;
                e.CellStyle.Font = Tema.TextoFuerte;
                e.FormattingApplied = true;
            }
            else if (prop == nameof(Usuario.Rol) && e.Value as string == Roles.Administrador)
            {
                e.CellStyle!.ForeColor = e.CellStyle.SelectionForeColor = Tema.Terracota;
            }
        };
        _grid.CellClick += (_, e) => { if (e.RowIndex >= 0) Editar(_grid.CurrentRow?.DataBoundItem as Usuario); };
        _grid.SelectionChanged += (_, _) => { if (_grid.Focused) Editar(_grid.CurrentRow?.DataBoundItem as Usuario); };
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
        int y = Apilar(t, x, 62, 6, _nombre, _correo, _rol, _clave, _pistaClave);
        _btnGuardar.Location = new Point(x, y + 6);
        _btnNuevo.Location = new Point(x, y + 54);
        _btnEstado.Location = new Point(x + 155, y + 54);

        ((ComboBox)_rol.Editor).Items.AddRange(new object[] { Roles.Cliente, Roles.Administrador });

        _btnGuardar.Click += (_, _) => Guardar();
        _btnNuevo.Click += (_, _) => Editar(null);
        _btnEstado.Click += (_, _) => CambiarEstado();

        t.Controls.AddRange(new Control[] { _tituloForm, _nombre, _correo, _rol, _clave, _pistaClave, _btnGuardar, _btnNuevo, _btnEstado });
        Controls.Add(t);
    }

    private void Recargar()
    {
        int? id = _editando?.IdUsuario;
        _todos = _svc.Listar();
        Filtrar();
        Editar(id == null ? null : _todos.FirstOrDefault(u => u.IdUsuario == id));
    }

    private void Filtrar()
    {
        string texto = _buscar.Texto.Trim();
        string rol = ((ComboBox)_filtroRol.Editor).Text;
        var q = _todos.AsEnumerable();
        if (rol != "Todos" && rol != "") q = q.Where(u => u.Rol == rol);
        if (texto.Length > 0)
            q = q.Where(u => u.Nombre.Contains(texto, StringComparison.CurrentCultureIgnoreCase)
                          || u.Correo.Contains(texto, StringComparison.CurrentCultureIgnoreCase));
        _grid.DataSource = q.ToList();
        _grid.ClearSelection();
    }

    private void Editar(Usuario? u)
    {
        _editando = u;
        foreach (var c in new[] { _nombre, _correo, _rol, _clave }) c.LimpiarError();
        _clave.Texto = "";
        var rol = (ComboBox)_rol.Editor;

        if (u == null)
        {
            _tituloForm.Text = "Nuevo usuario";
            _nombre.Texto = "";
            _correo.Texto = "";
            rol.SelectedIndex = 0;
            _pistaClave.Text = "Mínimo 8 caracteres, con letras y números.";
            _btnEstado.Visible = false;
            _grid.ClearSelection();
            return;
        }

        _tituloForm.Text = "Editar usuario";
        _nombre.Texto = u.Nombre;
        _correo.Texto = u.Correo;
        rol.SelectedItem = u.Rol;
        _pistaClave.Text = "Déjala vacía para no cambiarla. Las contraseñas se guardan cifradas y nadie puede verlas.";
        _btnEstado.Visible = true;
        _btnEstado.Text = u.Estado ? "Desactivar" : "Activar";
    }

    private void Guardar()
    {
        bool ok = true;
        if (string.IsNullOrWhiteSpace(_nombre.Texto)) { _nombre.MarcarError("Falta el nombre."); ok = false; }
        if (string.IsNullOrWhiteSpace(_correo.Texto)) { _correo.MarcarError("Falta el correo."); ok = false; }
        if (_editando == null && _clave.Texto.Length == 0) { _clave.MarcarError("Un usuario nuevo necesita contraseña."); ok = false; }
        if (!ok) return;

        var u = new Usuario
        {
            IdUsuario = _editando?.IdUsuario ?? 0,
            Nombre = _nombre.Texto,
            Correo = _correo.Texto,
            Rol = ((ComboBox)_rol.Editor).Text,
            Estado = _editando?.Estado ?? true
        };

        if (!Intentar(() => _svc.Guardar(u, _clave.Texto), Nota)) return;
        Nota.Exito(_editando == null ? $"Cuenta de {u.Nombre} creada." : $"Datos de {u.Nombre} actualizados.");
        _editando = u;
        Intentar(Recargar, Nota);
    }

    private void CambiarEstado()
    {
        var u = _editando;
        if (u == null) return;
        if (!Confirmar(u.Estado ? $"¿Desactivar la cuenta de {u.Nombre}? No podrá iniciar sesión." : $"¿Reactivar la cuenta de {u.Nombre}?")) return;

        if (!Intentar(() => _svc.CambiarEstado(u.IdUsuario, !u.Estado), Nota)) return;
        Nota.Exito(u.Estado ? $"La cuenta de {u.Nombre} quedó desactivada." : $"La cuenta de {u.Nombre} está activa otra vez.");
        Intentar(Recargar, Nota);
    }
}
