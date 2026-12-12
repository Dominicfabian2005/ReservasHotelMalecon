using System.Text.Json;

namespace Hotel.Datos;

/// <summary>
/// Lee appsettings.json una sola vez (Singleton). No guarda conexiones abiertas,
/// solo la cadena de conexión y los datos del servidor de correo.
/// </summary>
public sealed class Configuracion
{
    private static readonly Lazy<Configuracion> _instancia = new(Cargar);
    public static Configuracion Instancia => _instancia.Value;

    public string CadenaConexion { get; init; } = "";
    public ConfigCorreo Correo { get; init; } = new();

    private Configuracion() { }

    private static Configuracion Cargar()
    {
        string ruta = Path.Combine(AppContext.BaseDirectory, "appsettings.json");
        if (!File.Exists(ruta))
            throw new FileNotFoundException("No se encontró appsettings.json junto al ejecutable.", ruta);

        using var doc = JsonDocument.Parse(File.ReadAllText(ruta),
            new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
        var raiz = doc.RootElement;

        var correo = new ConfigCorreo();
        if (raiz.TryGetProperty("Correo", out var c))
        {
            correo = new ConfigCorreo
            {
                Habilitado = c.TryGetProperty("Habilitado", out var h) && h.GetBoolean(),
                Servidor = Texto(c, "Servidor"),
                Puerto = c.TryGetProperty("Puerto", out var p) ? p.GetInt32() : 587,
                UsarSsl = !c.TryGetProperty("UsarSsl", out var s) || s.GetBoolean(),
                Usuario = Texto(c, "Usuario"),
                Clave = Texto(c, "Clave"),
                Remitente = Texto(c, "Remitente"),
                NombreRemitente = Texto(c, "NombreRemitente")
            };
        }

        return new Configuracion
        {
            CadenaConexion = raiz.GetProperty("ConnectionStrings").GetProperty("HotelDb").GetString() ?? "",
            Correo = correo
        };
    }

    private static string Texto(JsonElement e, string nombre) =>
        e.TryGetProperty(nombre, out var v) ? v.GetString() ?? "" : "";
}

public class ConfigCorreo
{
    public bool Habilitado { get; init; }
    public string Servidor { get; init; } = "";
    public int Puerto { get; init; } = 587;
    public bool UsarSsl { get; init; } = true;
    public string Usuario { get; init; } = "";
    public string Clave { get; init; } = "";
    public string Remitente { get; init; } = "";
    public string NombreRemitente { get; init; } = "";
}
