using Hotel.Datos;
using Hotel.Datos.Repositorios;
using Hotel.Entidades;
using Hotel.Negocio.Notificaciones;

namespace Hotel.Negocio;

/// <summary>Resultado de crear, mover o cancelar: el mensaje principal y qué pasó con el correo.</summary>
public record ResultadoReserva(Reserva Reserva, string Mensaje, string AvisoCorreo, bool CorreoEnviado);

public class ReservaService
{
    private readonly IReservaRepository _repo = RepositorioFactory.Reservas();
    private readonly INotificador _notificador = NotificadorFactory.Crear();

    public List<Reserva> Listar()
    {
        var u = Permisos.UsuarioActual();
        return _repo.Listar(u.EsAdministrador ? null : u.IdUsuario);
    }

    public static DateTime CalcularFin(DateTime inicio, Servicio servicio) => inicio.AddMinutes(servicio.Duracion);

    /// <summary>Vista previa para la pantalla: lista de reservas que chocarían. Vacía = libre.</summary>
    public List<(DateTime Inicio, DateTime Fin)> ConsultarDisponibilidad(int idServicio, DateTime fechaHora, int? excluirReserva = null)
    {
        Permisos.UsuarioActual();
        return _repo.Choques(idServicio, Redondear(fechaHora), excluirReserva);
    }

    public ResultadoReserva Crear(Servicio? servicio, DateTime fechaHora, int? idClienteElegido)
    {
        var u = Permisos.UsuarioActual();
        if (servicio == null) throw new ReglaNegocioException("Elige un servicio.");
        if (!servicio.Estado) throw new ReglaNegocioException("Ese servicio no está activo.");

        fechaHora = Redondear(fechaHora);
        NoEnElPasado(fechaHora);

        // El cliente siempre reserva para sí mismo; el administrador puede elegir a quién.
        int idCliente = u.EsAdministrador
            ? idClienteElegido ?? throw new ReglaNegocioException("Elige el cliente de la reserva.")
            : u.IdUsuario;

        int id = _repo.Registrar(idCliente, servicio.IdServicio, fechaHora);
        var reserva = _repo.Obtener(id)!;

        return Notificar(reserva, "Reserva confirmada",
            $"Reserva #{id} confirmada: {Formato.Fecha(fechaHora)}");
    }

    public ResultadoReserva Reprogramar(int idReserva, DateTime nuevaFecha)
    {
        var reserva = ObtenerPropia(idReserva);
        if (!reserva.EstaConfirmada) throw new ReglaNegocioException("Solo se pueden mover reservas confirmadas.");

        nuevaFecha = Redondear(nuevaFecha);
        NoEnElPasado(nuevaFecha);
        if (nuevaFecha == reserva.FechaHora) throw new ReglaNegocioException("Esa ya es la fecha de la reserva.");

        _repo.Modificar(idReserva, nuevaFecha, EstadosReserva.Confirmada);
        var actual = _repo.Obtener(idReserva)!;

        return Notificar(actual, "Reserva reprogramada",
            $"Reserva #{idReserva} movida a {Formato.Fecha(nuevaFecha)}");
    }

    public ResultadoReserva Cancelar(int idReserva)
    {
        var reserva = ObtenerPropia(idReserva);
        if (!reserva.EstaConfirmada) throw new ReglaNegocioException("Esta reserva ya no está confirmada.");

        _repo.Modificar(idReserva, null, EstadosReserva.Cancelada);
        var actual = _repo.Obtener(idReserva)!;

        return Notificar(actual, "Reserva cancelada",
            $"Reserva #{idReserva} cancelada. El horario quedó libre.");
    }

    /// <summary>Marca como completada (huésped ya hizo check-out o el servicio se dio). Solo administración.</summary>
    public void Completar(int idReserva)
    {
        Permisos.SoloAdministrador();
        var r = _repo.Obtener(idReserva) ?? throw new ReglaNegocioException("La reserva no existe.");
        if (!r.EstaConfirmada) throw new ReglaNegocioException("Solo se completan reservas confirmadas.");
        _repo.Modificar(idReserva, null, EstadosReserva.Completada);
    }

    private Reserva ObtenerPropia(int idReserva)
    {
        var u = Permisos.UsuarioActual();
        var r = _repo.Obtener(idReserva) ?? throw new ReglaNegocioException("La reserva no existe.");
        if (!u.EsAdministrador && r.IdUsuario != u.IdUsuario)
            throw new ReglaNegocioException("Solo puedes modificar tus propias reservas.");
        return r;
    }

    private ResultadoReserva Notificar(Reserva r, string asunto, string mensaje)
    {
        try
        {
            bool enviado = _notificador.Enviar(r, asunto);
            return new ResultadoReserva(r, mensaje,
                enviado ? $"Se envió el detalle a {r.Correo}." : "El envío de correos está apagado en appsettings.json.",
                enviado);
        }
        catch (Exception ex)
        {
            // La reserva ya quedó guardada; un fallo de correo no la deshace.
            return new ResultadoReserva(r, mensaje, "No se pudo enviar el correo: " + ex.Message, false);
        }
    }

    private static void NoEnElPasado(DateTime f)
    {
        if (f < DateTime.Now) throw new ReglaNegocioException("No se puede reservar en una fecha u hora que ya pasó.");
    }

    // Sin segundos: evita choques "fantasma" de pocos segundos entre reservas.
    private static DateTime Redondear(DateTime f) => new(f.Year, f.Month, f.Day, f.Hour, f.Minute, 0);
}
