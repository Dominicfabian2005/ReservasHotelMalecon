using Microsoft.Data.SqlClient;

namespace Hotel.Datos;

/// <summary>
/// Cada operación pide una conexión nueva y la cierra con using.
/// El pool de ADO.NET se encarga de reutilizarlas; no hay una conexión global abierta.
/// </summary>
public static class ConexionFactory
{
    public static SqlConnection Crear() => new(Configuracion.Instancia.CadenaConexion);
}
