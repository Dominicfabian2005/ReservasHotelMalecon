using System.Data;
using Hotel.Entidades;
using Microsoft.Data.SqlClient;

namespace Hotel.Datos.Repositorios;

public class UsuarioRepository : RepositorioBase, IUsuarioRepository
{
    public Usuario? ObtenerPorCorreo(string correo) =>
        Consultar("sp_ObtenerUsuarioPorCorreo", Mapear,
            P("@Correo", SqlDbType.NVarChar, correo, 120)).FirstOrDefault();

    public List<Usuario> Listar() => Consultar("sp_ListarUsuarios", Mapear);

    public int Insertar(Usuario u)
    {
        var id = Salida("@IdUsuario", SqlDbType.Int);
        EjecutarSinResultado("sp_InsertarUsuario",
            P("@Nombre", SqlDbType.NVarChar, u.Nombre, 100),
            P("@Correo", SqlDbType.NVarChar, u.Correo, 120),
            P("@Contrasena", SqlDbType.NVarChar, u.Contrasena, 256),
            P("@Rol", SqlDbType.NVarChar, u.Rol, 20),
            id);
        return (int)id.Value;
    }

    public void Actualizar(Usuario u, string? nuevaContrasenaHash) =>
        EjecutarSinResultado("sp_ActualizarUsuario",
            P("@IdUsuario", SqlDbType.Int, u.IdUsuario),
            P("@Nombre", SqlDbType.NVarChar, u.Nombre, 100),
            P("@Correo", SqlDbType.NVarChar, u.Correo, 120),
            P("@Contrasena", SqlDbType.NVarChar, nuevaContrasenaHash, 256),
            P("@Rol", SqlDbType.NVarChar, u.Rol, 20));

    public void CambiarEstado(int idUsuario, bool activo) =>
        EjecutarSinResultado("sp_CambiarEstadoUsuario",
            P("@IdUsuario", SqlDbType.Int, idUsuario),
            P("@Estado", SqlDbType.Bit, activo));

    private static Usuario Mapear(SqlDataReader dr) => new()
    {
        IdUsuario = (int)dr["IdUsuario"],
        Nombre = Str(dr, "Nombre"),
        Correo = Str(dr, "Correo"),
        Contrasena = Str(dr, "Contrasena"),
        Rol = Str(dr, "Rol"),
        Estado = (bool)dr["Estado"]
    };
}
