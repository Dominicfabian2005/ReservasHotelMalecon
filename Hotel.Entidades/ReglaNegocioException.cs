namespace Hotel.Entidades;

/// <summary>
/// Error esperado (horario ocupado, correo repetido, permiso denegado...).
/// La interfaz lo muestra tal cual al usuario; cualquier otra excepción se trata como fallo técnico.
/// </summary>
public class ReglaNegocioException : Exception
{
    public ReglaNegocioException(string mensaje) : base(mensaje) { }
}
