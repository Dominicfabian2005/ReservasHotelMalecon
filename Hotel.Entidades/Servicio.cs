namespace Hotel.Entidades;

public class Servicio
{
    public int IdServicio { get; set; }
    public string Nombre { get; set; } = "";
    public string? Descripcion { get; set; }
    public decimal Precio { get; set; }
    public int Duracion { get; set; }          // minutos
    public bool Estado { get; set; } = true;

    /// <summary>"1 noche", "3 noches", "1 h 30 min"... para mostrar en pantalla y en el correo.</summary>
    public string DuracionLegible => Formato.Duracion(Duracion);

    public override string ToString() => Nombre;
}
