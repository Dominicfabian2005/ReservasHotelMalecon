using Hotel.Entidades;

namespace Hotel.Datos.Repositorios;

public interface IUsuarioRepository
{
    Usuario? ObtenerPorCorreo(string correo);
    List<Usuario> Listar();
    int Insertar(Usuario usuario);
    void Actualizar(Usuario usuario, string? nuevaContrasenaHash);
    void CambiarEstado(int idUsuario, bool activo);
}

public interface IServicioRepository
{
    List<Servicio> Listar(bool soloActivos);
    int Insertar(Servicio servicio);
    void Actualizar(Servicio servicio);
    void CambiarEstado(int idServicio, bool activo);
}

public interface IReservaRepository
{
    int Registrar(int idUsuario, int idServicio, DateTime fechaHora);
    void Modificar(int idReserva, DateTime? nuevaFechaHora, string nuevoEstado);
    Reserva? Obtener(int idReserva);
    List<Reserva> Listar(int? idUsuario);
    List<Reserva> Reporte(int? idUsuario, DateTime desde, DateTime hasta, string? estado);
    List<(DateTime Inicio, DateTime Fin)> Choques(int idServicio, DateTime fechaHora, int? excluirReserva);
}
