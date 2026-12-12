namespace Hotel.Entidades;

public class Usuario
{
    public int IdUsuario { get; set; }
    public string Nombre { get; set; } = "";
    public string Correo { get; set; } = "";
    public string Contrasena { get; set; } = "";   // sal:hash, nunca la clave real
    public string Rol { get; set; } = Roles.Cliente;
    public bool Estado { get; set; } = true;

    public bool EsAdministrador => Rol == Roles.Administrador;

    public override string ToString() => $"{Nombre} ({Correo})";
}

public static class Roles
{
    public const string Administrador = "Administrador";
    public const string Cliente = "Cliente";
}
