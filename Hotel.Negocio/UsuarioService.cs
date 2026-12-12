using Hotel.Datos;
using Hotel.Datos.Repositorios;
using Hotel.Entidades;
using Hotel.Negocio.Seguridad;

namespace Hotel.Negocio;

public class UsuarioService
{
    private const string DominioHotel = "casamalecon.com";
    private readonly IUsuarioRepository _repo = RepositorioFactory.Usuarios();

    public Usuario IniciarSesion(string correo, string clave)
    {
        if (string.IsNullOrWhiteSpace(correo) || string.IsNullOrEmpty(clave))
            throw new ReglaNegocioException("Escribe tu usuario o correo y tu contraseña.");

        // Se puede entrar con el correo completo o solo con el usuario del personal
        // ("casamalecon" equivale a casamalecon@casamalecon.com).
        correo = correo.Trim().ToLowerInvariant();
        if (!correo.Contains('@')) correo += "@" + DominioHotel;

        var u = _repo.ObtenerPorCorreo(correo);

        // Mismo mensaje para correo inexistente y clave incorrecta: no damos pistas.
        if (u == null || !Hasher.Verificar(clave, u.Contrasena))
            throw new ReglaNegocioException("Usuario o contraseña incorrectos.");
        if (!u.Estado)
            throw new ReglaNegocioException("Tu cuenta está desactivada. Habla con recepción.");

        Sesion.Actual.Iniciar(u);
        return u;
    }

    /// <summary>Registro público desde el login: siempre crea un Cliente.</summary>
    public void RegistrarCliente(string nombre, string correo, string clave, string confirmacion)
    {
        if (clave != confirmacion) throw new ReglaNegocioException("Las contraseñas no coinciden.");
        Validar.Clave(clave);

        var u = new Usuario
        {
            Nombre = Validar.Requerido(nombre, "el nombre", 100),
            Correo = Validar.Correo(correo),
            Contrasena = Hasher.Generar(clave),
            Rol = Roles.Cliente
        };
        u.IdUsuario = _repo.Insertar(u);
    }

    public List<Usuario> Listar()
    {
        Permisos.SoloAdministrador();
        return _repo.Listar();
    }

    public List<Usuario> ListarClientesActivos()
    {
        Permisos.SoloAdministrador();
        return _repo.Listar().Where(u => u.Estado && u.Rol == Roles.Cliente).ToList();
    }

    /// <summary>Crea o edita. En edición, clave vacía deja la contraseña como estaba.</summary>
    public void Guardar(Usuario datos, string? clave)
    {
        var yo = Permisos.SoloAdministrador();

        datos.Nombre = Validar.Requerido(datos.Nombre, "el nombre", 100);
        datos.Correo = Validar.Correo(datos.Correo);
        if (datos.Rol != Roles.Administrador && datos.Rol != Roles.Cliente)
            throw new ReglaNegocioException("Elige un rol.");

        if (datos.IdUsuario == 0)
        {
            Validar.Clave(clave);
            datos.Contrasena = Hasher.Generar(clave!);
            datos.IdUsuario = _repo.Insertar(datos);
            return;
        }

        if (datos.IdUsuario == yo.IdUsuario && datos.Rol != Roles.Administrador)
            throw new ReglaNegocioException("No puedes quitarte a ti mismo el rol de administrador.");

        string? nuevoHash = null;
        if (!string.IsNullOrEmpty(clave))
        {
            Validar.Clave(clave);
            nuevoHash = Hasher.Generar(clave);
        }
        _repo.Actualizar(datos, nuevoHash);
    }

    public void CambiarEstado(int idUsuario, bool activo)
    {
        var yo = Permisos.SoloAdministrador();
        if (idUsuario == yo.IdUsuario && !activo)
            throw new ReglaNegocioException("No puedes desactivar la cuenta con la que estás conectado.");
        _repo.CambiarEstado(idUsuario, activo);
    }
}
