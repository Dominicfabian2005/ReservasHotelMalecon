namespace Hotel.Entidades;

public class Reserva
{
    public int IdReserva { get; set; }
    public int IdUsuario { get; set; }
    public int IdServicio { get; set; }
    public DateTime FechaHora { get; set; }
    public string Estado { get; set; } = EstadosReserva.Confirmada;

    // Vienen del JOIN; no son columnas de la tabla Reservas.
    public string Cliente { get; set; } = "";
    public string Correo { get; set; } = "";
    public string Servicio { get; set; } = "";
    public decimal Precio { get; set; }
    public int Duracion { get; set; }

    public DateTime FechaFin => FechaHora.AddMinutes(Duracion);
    public string DuracionLegible => Formato.Duracion(Duracion);
    public bool EstaConfirmada => Estado == EstadosReserva.Confirmada;
}

public static class EstadosReserva
{
    public const string Confirmada = "Confirmada";
    public const string Cancelada = "Cancelada";
    public const string Completada = "Completada";

    public static readonly string[] Todos = { Confirmada, Cancelada, Completada };
}
