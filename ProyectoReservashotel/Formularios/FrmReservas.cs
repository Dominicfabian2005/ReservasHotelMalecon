using Hotel.Entidades;
using Hotel.Negocio;
using ProyectoReservashotel.UI;

namespace ProyectoReservashotel.Formularios;

internal class FrmReservas : PantallaBase
{
    private readonly ReservaService _reservas = new();
    private readonly ServicioService _servicios = new();
    private readonly bool _admin = Sesion.Actual.EsAdministrador;
    private readonly int? _servicioInicial;

    private List<Reserva> _todas = new();
    private Reserva? _moviendo;   // null = modo "nueva reserva"

    // Lista
    private readonly DataGridView _grid = new();
    private readonly Campo _buscar = new("Buscar", new TextBox { PlaceholderText = "Servicio, cliente o número" }, 250);
    private readonly Campo _filtroEstado = new("Estado", new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList }, 150);
    private readonly CheckBox _soloProximas = new() { Text = "Solo próximas", AutoSize = true, Checked = true };
    private readonly Label _conteo = new() { AutoSize = true, Font = Tema.Pequena, ForeColor = Tema.TintaSuave };
    private readonly Boton _btnMover = new("Reprogramar", TipoBoton.Secundario) { Width = 130 };
    private readonly Boton _btnCancelar = new("Cancelar reserva", TipoBoton.Peligro) { Width = 150 };
    private readonly Boton _btnCompletar = new("Marcar completada", TipoBoton.Secundario) { Width = 160 };

    // Formulario lateral
    private readonly Label _tituloForm = new() { Font = Tema.Subtitulo, ForeColor = Tema.Tinta, AutoSize = true, Location = new Point(22, 18) };
    private readonly Campo _cliente = new("Cliente", new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList }, 300);
    private readonly Campo _servicio = new("Servicio", new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList }, 300);
    private readonly Label _infoServicio = new() { Font = Tema.Pequena, ForeColor = Tema.TintaSuave, AutoSize = false, Size = new Size(300, 38) };
    private readonly Campo _fecha = new("Fecha", new DateTimePicker { Format = DateTimePickerFormat.Custom, CustomFormat = "dd/MM/yyyy" }, 165);
    private readonly Campo _hora = new("Hora", new DateTimePicker { Format = DateTimePickerFormat.Custom, CustomFormat = "h:mm tt", ShowUpDown = true }, 120);
    private readonly Label _resumen = new() { Font = Tema.Texto, ForeColor = Tema.Tinta, AutoSize = false, Size = new Size(300, 26) };
    private readonly Label _disponibilidad = new() { Font = Tema.TextoFuerte, AutoSize = false, Size = new Size(300, 42) };
    private readonly Boton _btnVerificar = new("Verificar disponibilidad", TipoBoton.Secundario) { Width = 300 };
    private readonly Boton _btnGuardar = new("Confirmar reserva") { Width = 300 };
    private readonly Boton _btnVolver = new("Volver a nueva reserva", TipoBoton.Enlace);

    public override string Titulo => _admin ? "Reservas" : "Mis reservas";
    public override string Bajada => _admin
        ? "Todas las reservas del hotel. Selecciona una para moverla, cancelarla o cerrarla."
        : "Tu historial completo. Las confirmadas se pueden mover de fecha o cancelar.";

    public FrmReservas(int? idServicio = null)
    {
        _servicioInicial = idServicio;
        ArmarFormulario();
        ArmarLista();
        Controls.Add(Nota);
        Nota.SendToBack();
        Load += (_, _) => Intentar(Cargar, Nota);
    }

    // ------------------------------------------------------------ armado

    private void ArmarLista()
    {
        var cuerpo = new Panel { Dock = DockStyle.Fill, Padding = new Padding(0, 0, 18, 0) };

        var filtros = new Panel { Dock = DockStyle.Top, Height = 78 };
        _buscar.Location = new Point(0, 6);
        _filtroEstado.Location = new Point(270, 6);
        _soloProximas.Location = new Point(440, 30);
        _soloProximas.ForeColor = Tema.Tinta;
        var cbo = (ComboBox)_filtroEstado.Editor;
        cbo.Items.Add("Todos");
        cbo.Items.AddRange(EstadosReserva.Todos);
        cbo.SelectedIndex = 0;
        filtros.Controls.AddRange(new Control[] { _buscar, _filtroEstado, _soloProximas });

        _buscar.Editor.TextChanged += (_, _) => Filtrar();
        cbo.SelectedIndexChanged += (_, _) => Filtrar();
        _soloProximas.CheckedChanged += (_, _) => Filtrar();

        var marco = new Tarjeta { Dock = DockStyle.Fill, Padding = new Padding(1) };
        Tema.EstilizarGrid(_grid);
        _grid.Dock = DockStyle.Fill;
        _grid.Columns.Add(Tema.Columna("N.º", nameof(Reserva.IdReserva), 30));
        _grid.Columns.Add(Tema.Columna("Servicio", nameof(Reserva.Servicio), 150));
        if (_admin) _grid.Columns.Add(Tema.Columna("Cliente", nameof(Reserva.Cliente), 110));
        _grid.Columns.Add(Tema.Columna("Inicio", nameof(Reserva.FechaHora), 120, "dd/MM/yy h:mm tt"));
        _grid.Columns.Add(Tema.Columna("Duración", nameof(Reserva.DuracionLegible), 70));
        _grid.Columns.Add(Tema.Columna("RD$", nameof(Reserva.Precio), 62, "#,##0"));
        _grid.Columns.Add(Tema.Columna("Estado", nameof(Reserva.Estado), 92));
        _grid.CellFormatting += PintarEstado;
        _grid.SelectionChanged += (_, _) => ActualizarBotones();
        _grid.CellDoubleClick += (_, e) => { if (e.RowIndex >= 0 && _btnMover.Enabled) EmpezarMover(); };
        marco.Controls.Add(_grid);

        var acciones = new Panel { Dock = DockStyle.Bottom, Height = 58 };
        _btnMover.Location = new Point(0, 14);
        _btnCancelar.Location = new Point(140, 14);
        _btnCompletar.Location = new Point(300, 14);
        _btnCompletar.Visible = _admin;
        _conteo.Anchor = AnchorStyles.Right | AnchorStyles.Top;
        acciones.Controls.AddRange(new Control[] { _btnMover, _btnCancelar, _btnCompletar, _conteo });
        acciones.Layout += (_, _) => _conteo.Location = new Point(acciones.Width - _conteo.Width - 2, Tema.E(26));

        _btnMover.Click += (_, _) => EmpezarMover();
        _btnCancelar.Click += async (_, _) => await CancelarSeleccionada();
        _btnCompletar.Click += (_, _) => CompletarSeleccionada();

        cuerpo.Controls.Add(marco);
        cuerpo.Controls.Add(acciones);
        cuerpo.Controls.Add(filtros);
        Controls.Add(cuerpo);
        cuerpo.BringToFront();
    }

    private void ArmarFormulario()
    {
        var t = new Tarjeta { Dock = DockStyle.Right, Width = 346 };
        t.Controls.Add(_tituloForm);
        int y = 62;
        if (_admin) y = Apilar(t, 22, y, 6, _cliente);
        y = Apilar(t, 22, y, 2, _servicio, _infoServicio);
        _fecha.Location = new Point(22, y + 4);
        _hora.Location = new Point(202, y + 4);
        t.Controls.Add(_fecha);
        t.Controls.Add(_hora);
        y += _fecha.Height + 8;
        y = Apilar(t, 22, y, 0, _resumen, _disponibilidad);
        y = Apilar(t, 22, y, 10, _btnVerificar, _btnGuardar);
        _btnVolver.Location = new Point(18, y);
        _btnVolver.Visible = false;

        var dtpFecha = (DateTimePicker)_fecha.Editor;
        dtpFecha.CalendarMonthBackground = Tema.Papel;
        dtpFecha.MinDate = DateTime.Today;
        ((ComboBox)_servicio.Editor).SelectedIndexChanged += (_, _) => ServicioCambio();
        dtpFecha.ValueChanged += (_, _) => Recalcular();
        ((DateTimePicker)_hora.Editor).ValueChanged += (_, _) => Recalcular();

        _btnVerificar.Click += (_, _) => Verificar();
        _btnGuardar.Click += async (_, _) => await Guardar();
        _btnVolver.Click += (_, _) => ModoNueva();

        t.Controls.Add(_btnVolver);
        t.AutoScroll = true;
        Controls.Add(t);
    }

    // ------------------------------------------------------------ datos

    private void Cargar()
    {
        if (_admin)
        {
            var cbo = (ComboBox)_cliente.Editor;
            cbo.DisplayMember = nameof(Usuario.Nombre);
            cbo.DataSource = new UsuarioService().ListarClientesActivos();
        }

        var svc = (ComboBox)_servicio.Editor;
        var lista = _servicios.ListarDisponibles();
        svc.DataSource = lista;
        if (_servicioInicial is int id && lista.FindIndex(s => s.IdServicio == id) is int i and >= 0)
            svc.SelectedIndex = i;

        RecargarReservas();
        ModoNueva();
    }

    private void RecargarReservas()
    {
        _todas = _reservas.Listar();
        Filtrar();
    }

    private void Filtrar()
    {
        string texto = _buscar.Texto.Trim();
        string estado = ((ComboBox)_filtroEstado.Editor).Text;

        var q = _todas.AsEnumerable();
        if (_soloProximas.Checked) q = q.Where(r => r.FechaFin >= DateTime.Now);
        if (estado != "Todos" && estado != "") q = q.Where(r => r.Estado == estado);
        if (texto.Length > 0)
            q = q.Where(r => r.Servicio.Contains(texto, StringComparison.CurrentCultureIgnoreCase)
                          || r.Cliente.Contains(texto, StringComparison.CurrentCultureIgnoreCase)
                          || r.IdReserva.ToString() == texto.TrimStart('#'));

        // Próximas: la más cercana arriba. Historial completo: lo más reciente arriba.
        var lista = _soloProximas.Checked ? q.OrderBy(r => r.FechaHora).ToList() : q.ToList();
        _grid.DataSource = lista;
        _conteo.Text = lista.Count == 1 ? "1 reserva" : $"{lista.Count} reservas";
        ActualizarBotones();
    }

    private Reserva? Seleccionada => _grid.CurrentRow?.DataBoundItem as Reserva;

    private void ActualizarBotones()
    {
        var r = Seleccionada;
        bool confirmada = r?.EstaConfirmada == true;
        _btnMover.Enabled = confirmada;
        _btnCancelar.Enabled = confirmada;
        _btnCompletar.Enabled = confirmada;
    }

    private void PintarEstado(object? sender, DataGridViewCellFormattingEventArgs e)
    {
        if (e.RowIndex < 0 || _grid.Columns[e.ColumnIndex].DataPropertyName != nameof(Reserva.Estado)) return;
        var estado = e.Value as string ?? "";
        e.CellStyle!.ForeColor = Tema.ColorEstado(estado);
        e.CellStyle.SelectionForeColor = Tema.ColorEstado(estado);
        e.CellStyle.Font = Tema.TextoFuerte;
    }

    // ------------------------------------------------------------ formulario

    private Servicio? ServicioElegido => ((ComboBox)_servicio.Editor).SelectedItem as Servicio;

    private DateTime FechaElegida
    {
        get
        {
            var d = ((DateTimePicker)_fecha.Editor).Value.Date;
            var h = ((DateTimePicker)_hora.Editor).Value;
            return d.AddHours(h.Hour).AddMinutes(h.Minute);
        }
    }

    private void PonerFecha(DateTime f)
    {
        var dtp = (DateTimePicker)_fecha.Editor;
        dtp.MinDate = f.Date < DateTime.Today ? f.Date : DateTime.Today;
        dtp.Value = f.Date;
        ((DateTimePicker)_hora.Editor).Value = f;
    }

    private void ServicioCambio()
    {
        var s = ServicioElegido;
        _infoServicio.Text = s == null ? "" : $"{Formato.Dinero(s.Precio)}  ·  {s.DuracionLegible}\n{s.Descripcion}";

        if (s != null && _moviendo == null)
        {
            // Habitaciones: entrada a las 3:00 p. m. del día siguiente. Lo demás: la próxima hora en punto.
            var sugerida = s.Duracion % 1440 == 0
                ? DateTime.Today.AddDays(1).AddHours(15)
                : DateTime.Today.AddHours(DateTime.Now.Hour + 1);
            PonerFecha(sugerida);
        }
        Recalcular();
    }

    private void Recalcular()
    {
        _disponibilidad.Text = "";
        var s = ServicioElegido ?? (_moviendo == null ? null : new Servicio { Duracion = _moviendo.Duracion });
        if (s == null) { _resumen.Text = ""; return; }

        var inicio = FechaElegida;
        var fin = ReservaService.CalcularFin(inicio, s);
        _resumen.Text = $"Termina el {Formato.Fecha(fin)}";
        _resumen.ForeColor = Tema.Tinta;

        if (inicio < DateTime.Now)
        {
            _disponibilidad.ForeColor = Tema.Rojo;
            _disponibilidad.Text = "Esa hora ya pasó.";
        }
    }

    private void Verificar()
    {
        int idServicio = _moviendo?.IdServicio ?? ServicioElegido?.IdServicio ?? 0;
        if (idServicio == 0) { _servicio.MarcarError("Elige un servicio."); return; }

        if (FechaElegida < DateTime.Now)
        {
            _disponibilidad.ForeColor = Tema.Rojo;
            _disponibilidad.Text = "Esa hora ya pasó.";
            return;
        }

        Intentar(() =>
        {
            var choques = _reservas.ConsultarDisponibilidad(idServicio, FechaElegida, _moviendo?.IdReserva);
            if (choques.Count == 0)
            {
                _disponibilidad.ForeColor = Tema.Verde;
                _disponibilidad.Text = "Libre. Puedes confirmar.";
                return;
            }
            var (ini, fin) = choques[0];
            _disponibilidad.ForeColor = Tema.Rojo;
            _disponibilidad.Text = $"Ocupado del {ini.ToString("d MMM h:mm tt", Formato.Cultura)} al {fin.ToString("d MMM h:mm tt", Formato.Cultura)}.";
        }, Nota);
    }

    private async Task Guardar()
    {
        if (_moviendo == null)
        {
            if (_admin && ((ComboBox)_cliente.Editor).SelectedItem == null) { _cliente.MarcarError("Elige el cliente."); return; }
            if (ServicioElegido == null) { _servicio.MarcarError("Elige un servicio."); return; }
        }

        var servicio = ServicioElegido;
        var fecha = FechaElegida;
        int? idCliente = _admin ? (((ComboBox)_cliente.Editor).SelectedItem as Usuario)?.IdUsuario : null;
        var moviendo = _moviendo;

        _btnGuardar.Enabled = false;
        ResultadoReserva? res = null;
        await IntentarAsync(async () =>
        {
            res = moviendo == null
                ? await Task.Run(() => _reservas.Crear(servicio, fecha, idCliente))
                : await Task.Run(() => _reservas.Reprogramar(moviendo.IdReserva, fecha));
        }, Nota);
        _btnGuardar.Enabled = true;

        if (res == null) return;
        Informar(res);
        RecargarReservas();
        ModoNueva();
    }

    private void Informar(ResultadoReserva r)
    {
        string texto = r.Mensaje + "\n" + r.AvisoCorreo;
        if (r.CorreoEnviado || r.AvisoCorreo.Contains("apagado")) Nota.Exito(texto);
        else Nota.Problema(texto);
    }

    private void ModoNueva()
    {
        _moviendo = null;
        _tituloForm.Text = "Nueva reserva";
        _btnGuardar.Text = "Confirmar reserva";
        _servicio.Editor.Enabled = true;
        _cliente.Editor.Enabled = true;
        _btnVolver.Visible = false;
        ServicioCambio();
    }

    private void EmpezarMover()
    {
        var r = Seleccionada;
        if (r == null || !r.EstaConfirmada) return;

        _moviendo = r;
        _tituloForm.Text = $"Mover reserva #{r.IdReserva}";
        _btnGuardar.Text = "Guardar nueva fecha";
        _btnVolver.Visible = true;

        // Servicio y cliente no cambian al reprogramar: solo la fecha.
        var svc = (ComboBox)_servicio.Editor;
        int i = svc.Items.Cast<Servicio>().ToList().FindIndex(s => s.IdServicio == r.IdServicio);
        if (i >= 0) svc.SelectedIndex = i;
        svc.Enabled = false;
        _infoServicio.Text = $"{r.Servicio}\n{Formato.Dinero(r.Precio)}  ·  {r.DuracionLegible}";

        if (_admin)
        {
            var cli = (ComboBox)_cliente.Editor;
            int j = cli.Items.Cast<Usuario>().ToList().FindIndex(u => u.IdUsuario == r.IdUsuario);
            if (j >= 0) cli.SelectedIndex = j;
            cli.Enabled = false;
        }

        PonerFecha(r.FechaHora);
        Recalcular();
        _disponibilidad.ForeColor = Tema.TintaSuave;
        _disponibilidad.Text = "Elige la nueva fecha y verifica.";
    }

    private async Task CancelarSeleccionada()
    {
        var r = Seleccionada;
        if (r == null) return;
        if (!Confirmar($"¿Cancelar la reserva #{r.IdReserva}?\n\n{r.Servicio}\n{Formato.Fecha(r.FechaHora)}\n\nEl horario quedará libre para otros huéspedes.", "Cancelar reserva"))
            return;

        ResultadoReserva? res = null;
        await IntentarAsync(async () => res = await Task.Run(() => _reservas.Cancelar(r.IdReserva)), Nota);
        if (res == null) return;

        Informar(res);
        RecargarReservas();
        if (_moviendo?.IdReserva == r.IdReserva) ModoNueva();
    }

    private void CompletarSeleccionada()
    {
        var r = Seleccionada;
        if (r == null) return;
        if (!Confirmar($"¿Marcar la reserva #{r.IdReserva} como completada?")) return;

        if (Intentar(() => _reservas.Completar(r.IdReserva), Nota))
        {
            Nota.Exito($"Reserva #{r.IdReserva} marcada como completada.");
            RecargarReservas();
        }
    }
}
