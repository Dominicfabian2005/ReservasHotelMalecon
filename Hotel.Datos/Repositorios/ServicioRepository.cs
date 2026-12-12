using System.Data;
using Hotel.Entidades;
using Microsoft.Data.SqlClient;

namespace Hotel.Datos.Repositorios;

public class ServicioRepository : RepositorioBase, IServicioRepository
{
    public List<Servicio> Listar(bool soloActivos) =>
        Consultar("sp_ListarServicios", Mapear, P("@SoloActivos", SqlDbType.Bit, soloActivos));

    public int Insertar(Servicio s)
    {
        var id = Salida("@IdServicio", SqlDbType.Int);
        EjecutarSinResultado("sp_InsertarServicio", Parametros(s).Append(id).ToArray());
        return (int)id.Value;
    }

    public void Actualizar(Servicio s) =>
        EjecutarSinResultado("sp_ActualizarServicio",
            Parametros(s).Prepend(P("@IdServicio", SqlDbType.Int, s.IdServicio)).ToArray());

    public void CambiarEstado(int idServicio, bool activo) =>
        EjecutarSinResultado("sp_CambiarEstadoServicio",
            P("@IdServicio", SqlDbType.Int, idServicio),
            P("@Estado", SqlDbType.Bit, activo));

    private static IEnumerable<SqlParameter> Parametros(Servicio s)
    {
        yield return P("@Nombre", SqlDbType.NVarChar, s.Nombre, 100);
        yield return P("@Descripcion", SqlDbType.NVarChar, string.IsNullOrWhiteSpace(s.Descripcion) ? null : s.Descripcion, 250);
        var precio = P("@Precio", SqlDbType.Decimal, s.Precio);
        precio.Precision = 10; precio.Scale = 2;
        yield return precio;
        yield return P("@Duracion", SqlDbType.Int, s.Duracion);
        yield return P("@Estado", SqlDbType.Bit, s.Estado);
    }

    private static Servicio Mapear(SqlDataReader dr) => new()
    {
        IdServicio = (int)dr["IdServicio"],
        Nombre = Str(dr, "Nombre"),
        Descripcion = dr["Descripcion"] as string,
        Precio = (decimal)dr["Precio"],
        Duracion = (int)dr["Duracion"],
        Estado = (bool)dr["Estado"]
    };
}
