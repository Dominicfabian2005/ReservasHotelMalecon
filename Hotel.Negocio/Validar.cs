using System.Net.Mail;
using Hotel.Entidades;

namespace Hotel.Negocio;

internal static class Validar
{
    public static string Requerido(string? valor, string campo, int max)
    {
        valor = valor?.Trim() ?? "";
        if (valor.Length == 0) throw new ReglaNegocioException($"Falta {campo}.");
        if (valor.Length > max) throw new ReglaNegocioException($"{Mayuscula(campo)} no puede pasar de {max} caracteres.");
        return valor;
    }

    public static string Correo(string? correo)
    {
        correo = Requerido(correo, "el correo", 120).ToLowerInvariant();
        if (!MailAddress.TryCreate(correo, out var m) || m.Address != correo || !correo.Contains('.'))
            throw new ReglaNegocioException("El correo no tiene un formato válido.");
        return correo;
    }

    public static void Clave(string? clave)
    {
        if (string.IsNullOrEmpty(clave) || clave.Length < 8)
            throw new ReglaNegocioException("La contraseña debe tener al menos 8 caracteres.");
        if (!clave.Any(char.IsDigit) || !clave.Any(char.IsLetter))
            throw new ReglaNegocioException("La contraseña debe combinar letras y números.");
    }

    private static string Mayuscula(string s) => char.ToUpper(s[0]) + s[1..];
}
