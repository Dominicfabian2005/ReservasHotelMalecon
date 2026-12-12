using System.Net;
using Hotel.Entidades;

namespace Hotel.Negocio.Notificaciones;

internal static class PlantillaCorreo
{
    public static string Html(Reserva r, string titulo)
    {
        string E(string s) => WebUtility.HtmlEncode(s);

        string colorEstado = r.Estado switch
        {
            EstadosReserva.Cancelada => "#9B3B2E",
            EstadosReserva.Completada => "#5B6770",
            _ => "#2F5D50"
        };

        string nota = r.Estado == EstadosReserva.Cancelada
            ? "Tu reserva quedó cancelada y el espacio ya está libre para otros huéspedes. Si fue un error, puedes volver a reservar desde la aplicación."
            : "Si necesitas cambiar algo, puedes reprogramar o cancelar desde la aplicación del hotel. Te esperamos.";

        string Fila(string k, string v) =>
            $"<tr><td style=\"padding:6px 0;color:#7A6F62;width:120px\">{k}</td><td style=\"padding:6px 0;color:#2B2621\">{v}</td></tr>";

        return $"""
<!DOCTYPE html>
<html><body style="margin:0;background:#F4EFE6;font-family:Georgia,'Times New Roman',serif">
  <div style="max-width:520px;margin:24px auto;background:#FFFDF8;border:1px solid #E4DACB">
    <div style="background:#1F3A33;padding:22px 28px">
      <div style="color:#F4EFE6;font-size:22px">Casa Malecón</div>
      <div style="color:#C9B99A;font-size:12px;letter-spacing:2px;font-family:Segoe UI,Arial,sans-serif">ZONA COLONIAL · SANTO DOMINGO</div>
    </div>
    <div style="padding:26px 28px;font-family:Segoe UI,Arial,sans-serif;font-size:14px">
      <p style="margin:0 0 4px;color:#7A6F62">Hola, {E(r.Cliente)}:</p>
      <h2 style="margin:0 0 18px;font-family:Georgia,serif;font-weight:normal;color:#2B2621">{E(titulo)}</h2>
      <table style="border-collapse:collapse;width:100%;font-size:14px">
        {Fila("Reserva", "#" + r.IdReserva)}
        {Fila("Servicio", E(r.Servicio))}
        {Fila("Fecha", E(r.FechaHora.ToString("dddd d 'de' MMMM 'de' yyyy", Formato.Cultura)))}
        {Fila("Hora", E(r.FechaHora.ToString("h:mm tt", Formato.Cultura)))}
        {Fila("Duración", E(r.DuracionLegible))}
        {Fila("Precio", E(Formato.Dinero(r.Precio)))}
        {Fila("Estado", $"<span style=\"color:{colorEstado};font-weight:600\">{E(r.Estado)}</span>")}
      </table>
      <p style="margin:22px 0 0;color:#5A5047;line-height:1.5">{nota}</p>
    </div>
    <div style="border-top:1px solid #E4DACB;padding:14px 28px;font-family:Segoe UI,Arial,sans-serif;font-size:11px;color:#9A8F80">
      Calle Arzobispo Meriño, Zona Colonial · Este correo se generó automáticamente.
    </div>
  </div>
</body></html>
""";
    }
}
