using System.Globalization;

namespace Hotel.Entidades;

public static class Formato
{
    public static readonly CultureInfo Cultura = CultureInfo.GetCultureInfo("es-DO");

    public static string Duracion(int minutos)
    {
        if (minutos >= 1440 && minutos % 1440 == 0)
        {
            int noches = minutos / 1440;
            return noches == 1 ? "1 noche" : $"{noches} noches";
        }
        if (minutos < 60) return $"{minutos} min";

        int h = minutos / 60, m = minutos % 60;
        return m == 0 ? $"{h} h" : $"{h} h {m} min";
    }

    public static string Dinero(decimal monto) => "RD$ " + monto.ToString("N2", Cultura);

    public static string Fecha(DateTime f) => f.ToString("ddd d MMM yyyy, h:mm tt", Cultura);
}
