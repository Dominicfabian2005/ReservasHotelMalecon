using System.Data;
using Hotel.Entidades;
using Microsoft.Data.SqlClient;

namespace Hotel.Datos.Repositorios;

/// <summary>
/// Todo el acceso a datos pasa por aquí: solo procedimientos almacenados
/// y siempre con SqlParameter tipados.
/// </summary>
public abstract class RepositorioBase
{
    protected static SqlParameter P(string nombre, SqlDbType tipo, object? valor, int tamano = 0)
    {
        var p = tamano > 0 ? new SqlParameter(nombre, tipo, tamano) : new SqlParameter(nombre, tipo);
        p.Value = valor ?? DBNull.Value;
        return p;
    }

    protected static SqlParameter Salida(string nombre, SqlDbType tipo) =>
        new(nombre, tipo) { Direction = ParameterDirection.Output };

    protected static List<T> Consultar<T>(string sp, Func<SqlDataReader, T> mapear, params SqlParameter[] parametros)
    {
        return Ejecutar(sp, parametros, cmd =>
        {
            var lista = new List<T>();
            using var dr = cmd.ExecuteReader();
            while (dr.Read()) lista.Add(mapear(dr));
            return lista;
        });
    }

    protected static void EjecutarSinResultado(string sp, params SqlParameter[] parametros) =>
        Ejecutar(sp, parametros, cmd => cmd.ExecuteNonQuery());

    private static TResult Ejecutar<TResult>(string sp, SqlParameter[] parametros, Func<SqlCommand, TResult> accion)
    {
        try
        {
            using var cn = ConexionFactory.Crear();
            using var cmd = new SqlCommand(sp, cn) { CommandType = CommandType.StoredProcedure };
            cmd.Parameters.AddRange(parametros);
            cn.Open();
            return accion(cmd);
        }
        catch (SqlException ex) when (ex.Number >= 50000)
        {
            // Errores lanzados a propósito con THROW dentro de los procedimientos.
            throw new ReglaNegocioException(ex.Message);
        }
        catch (SqlException ex) when (ex.Number == 2627 || ex.Number == 2601)
        {
            throw new ReglaNegocioException("Ese registro ya existe.");
        }
        catch (SqlException ex) when (ex.Number == 547)
        {
            throw new ReglaNegocioException("Algún dato no cumple las reglas de la base de datos (precio, duración o rol).");
        }
    }

    protected static string Str(SqlDataReader dr, string col) => dr[col] as string ?? "";
}
