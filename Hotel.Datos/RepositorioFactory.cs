using Hotel.Datos.Repositorios;

namespace Hotel.Datos;

/// <summary>
/// Factory: la capa de negocio pide repositorios por su interfaz y no sabe
/// que detrás hay SQL Server. Cambiar de motor solo tocaría esta clase.
/// </summary>
public static class RepositorioFactory
{
    public static IUsuarioRepository Usuarios() => new UsuarioRepository();
    public static IServicioRepository Servicios() => new ServicioRepository();
    public static IReservaRepository Reservas() => new ReservaRepository();
}
