namespace Hotel.Entidades;

/// <summary>
/// Singleton con el usuario que inició sesión. Hay una sola sesión por
/// ejecución de la aplicación, así que todas las capas leen la misma instancia.
/// </summary>
public sealed class Sesion
{
    private static readonly Lazy<Sesion> _instancia = new(() => new Sesion());
    public static Sesion Actual => _instancia.Value;

    private Sesion() { }

    public Usuario? Usuario { get; private set; }
    public DateTime? Inicio { get; private set; }

    public bool Activa => Usuario != null;
    public bool EsAdministrador => Usuario?.EsAdministrador == true;

    public void Iniciar(Usuario usuario)
    {
        Usuario = usuario;
        Inicio = DateTime.Now;
    }

    public void Cerrar()
    {
        Usuario = null;
        Inicio = null;
    }
}
