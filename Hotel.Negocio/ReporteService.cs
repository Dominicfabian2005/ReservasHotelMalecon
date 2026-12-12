using Hotel.Datos;
using Hotel.Datos.Repositorios;
using Hotel.Entidades;

namespace Hotel.Negocio;

public class Reporte
{
    public List<Reserva> Reservas { get; init; } = new();
    public int Total => Reservas.Count;
    public int Confirmadas => Reservas.Count(r => r.Estado == EstadosReserva.Confirmada);
    public int Completadas => Reservas.Count(r => r.Estado == EstadosReserva.Completada);
    public int Canceladas => Reservas.Count(r => r.Estado == EstadosReserva.Cancelada);
    public double PorcentajeCancelacion => Total == 0 ? 0 : Canceladas * 100.0 / Total;

    /// <summary>Lo que se cobra o se cobró: todo menos lo cancelado.</summary>
    public decimal Ingresos => Reservas.Where(r => r.Estado != EstadosReserva.Cancelada).Sum(r => r.Precio);

    public List<(string Servicio, int Activas, int Canceladas)> PorServicio =>
        Reservas.GroupBy(r => r.Servicio)
                .Select(g => (g.Key,
                              g.Count(r => r.Estado != EstadosReserva.Cancelada),
                              g.Count(r => r.Estado == EstadosReserva.Cancelada)))
                .OrderByDescending(x => x.Item2 + x.Item3)
                .ToList();
}

public class ReporteService
{
    private readonly IReservaRepository _repo = RepositorioFactory.Reservas();

    public Reporte Generar(DateTime desde, DateTime hasta, int? idUsuario, string? estado)
    {
        var u = Permisos.UsuarioActual();
        if (hasta.Date < desde.Date)
            throw new ReglaNegocioException("La fecha final es anterior a la inicial.");

        // Un cliente solo ve sus números, aunque intente pedir los de otro.
        if (!u.EsAdministrador) idUsuario = u.IdUsuario;

        return new Reporte { Reservas = _repo.Reporte(idUsuario, desde, hasta, estado) };
    }
}
