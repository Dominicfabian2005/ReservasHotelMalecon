using System.Data;
using Hotel.Entidades;
using Microsoft.Data.SqlClient;

namespace Hotel.Datos.Repositorios;

public class ReservaRepository : RepositorioBase, IReservaRepository
{
    public int Registrar(int idUsuario, int idServicio, DateTime fechaHora)
    {
        var id = Salida("@IdReserva", SqlDbType.Int);
        EjecutarSinResultado("sp_RegistrarReserva",
            P("@IdUsuario", SqlDbType.Int, idUsuario),
            P("@IdServicio", SqlDbType.Int, idServicio),
            P("@FechaHora", SqlDbType.DateTime, fechaHora),
            id);
        return (int)id.Value;
    }

    public void Modificar(int idReserva, DateTime? nuevaFechaHora, string nuevoEstado) =>
        EjecutarSinResultado("sp_ModificarReserva",
            P("@IdReserva", SqlDbType.Int, idReserva),
            P("@NuevaFechaHora", SqlDbType.DateTime, nuevaFechaHora),
            P("@NuevoEstado", SqlDbType.NVarChar, nuevoEstado, 20));

    public Reserva? Obtener(int idReserva) =>
        Consultar("sp_ObtenerReserva", Mapear, P("@IdReserva", SqlDbType.Int, idReserva)).FirstOrDefault();

    public List<Reserva> Listar(int? idUsuario) =>
        Consultar("sp_ListarReservas", Mapear, P("@IdUsuario", SqlDbType.Int, idUsuario));

    public List<Reserva> Reporte(int? idUsuario, DateTime desde, DateTime hasta, string? estado) =>
        Consultar("sp_ReporteReservas", Mapear,
            P("@IdUsuario", SqlDbType.Int, idUsuario),
            P("@FechaInicio", SqlDbType.DateTime, desde.Date),
            P("@FechaFin", SqlDbType.DateTime, hasta.Date),
            P("@Estado", SqlDbType.NVarChar, estado, 20));

    public List<(DateTime Inicio, DateTime Fin)> Choques(int idServicio, DateTime fechaHora, int? excluirReserva) =>
        Consultar("sp_ConsultarChoques",
            dr => ((DateTime)dr["FechaHora"], (DateTime)dr["FechaFin"]),
            P("@IdServicio", SqlDbType.Int, idServicio),
            P("@FechaHora", SqlDbType.DateTime, fechaHora),
            P("@IdReservaExcluir", SqlDbType.Int, excluirReserva));

    private static Reserva Mapear(SqlDataReader dr) => new()
    {
        IdReserva = (int)dr["IdReserva"],
        IdUsuario = (int)dr["IdUsuario"],
        IdServicio = (int)dr["IdServicio"],
        FechaHora = (DateTime)dr["FechaHora"],
        Estado = Str(dr, "Estado"),
        Cliente = Str(dr, "Cliente"),
        Correo = Str(dr, "Correo"),
        Servicio = Str(dr, "Servicio"),
        Precio = (decimal)dr["Precio"],
        Duracion = (int)dr["Duracion"]
    };
}
