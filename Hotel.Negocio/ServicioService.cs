using Hotel.Datos;
using Hotel.Datos.Repositorios;
using Hotel.Entidades;

namespace Hotel.Negocio;

public class ServicioService
{
    private readonly IServicioRepository _repo = RepositorioFactory.Servicios();

    /// <summary>Lo que se puede reservar: los inactivos nunca salen aquí.</summary>
    public List<Servicio> ListarDisponibles() => _repo.Listar(soloActivos: true);

    public List<Servicio> ListarTodos()
    {
        Permisos.SoloAdministrador();
        return _repo.Listar(soloActivos: false);
    }

    public void Guardar(Servicio s)
    {
        Permisos.SoloAdministrador();

        s.Nombre = Validar.Requerido(s.Nombre, "el nombre del servicio", 100);
        s.Descripcion = s.Descripcion?.Trim();
        if (s.Descripcion?.Length > 250)
            throw new ReglaNegocioException("La descripción no puede pasar de 250 caracteres.");
        if (s.Precio < 0)
            throw new ReglaNegocioException("El precio no puede ser negativo.");
        if (s.Duracion <= 0)
            throw new ReglaNegocioException("La duración tiene que ser mayor que cero.");

        if (s.IdServicio == 0) s.IdServicio = _repo.Insertar(s);
        else _repo.Actualizar(s);
    }

    public void CambiarEstado(int idServicio, bool activo)
    {
        Permisos.SoloAdministrador();
        _repo.CambiarEstado(idServicio, activo);
    }
}
