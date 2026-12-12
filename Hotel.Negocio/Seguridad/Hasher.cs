using System.Security.Cryptography;
using System.Text;

namespace Hotel.Negocio.Seguridad;

/// <summary>
/// Guarda las claves como  SAL:SHA256(SAL + clave)  en hexadecimal.
/// Se usa UTF-16 para que el resultado coincida con HASHBYTES('SHA2_256', N'...')
/// del script SQL, que es el que crea los usuarios iniciales.
/// </summary>
public static class Hasher
{
    public static string Generar(string clave)
    {
        string sal = Convert.ToHexString(RandomNumberGenerator.GetBytes(16));
        return sal + ":" + Calcular(sal, clave);
    }

    public static bool Verificar(string clave, string guardado)
    {
        var partes = guardado.Split(':');
        if (partes.Length != 2) return false;

        byte[] esperado = Encoding.ASCII.GetBytes(partes[1]);
        byte[] obtenido = Encoding.ASCII.GetBytes(Calcular(partes[0], clave));
        return CryptographicOperations.FixedTimeEquals(esperado, obtenido);
    }

    private static string Calcular(string sal, string clave) =>
        Convert.ToHexString(SHA256.HashData(Encoding.Unicode.GetBytes(sal + clave)));
}
