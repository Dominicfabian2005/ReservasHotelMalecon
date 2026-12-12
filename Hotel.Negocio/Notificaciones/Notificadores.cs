using System.Net;
using System.Net.Mail;
using Hotel.Datos;
using Hotel.Entidades;

namespace Hotel.Negocio.Notificaciones;

public interface INotificador
{
    /// <returns>false si no se envió porque el correo está deshabilitado.</returns>
    bool Enviar(Reserva reserva, string asunto);
}

/// <summary>Factory: decide qué notificador usar según appsettings.json.</summary>
public static class NotificadorFactory
{
    public static INotificador Crear()
    {
        var c = Configuracion.Instancia.Correo;
        return c.Habilitado && !string.IsNullOrWhiteSpace(c.Servidor)
            ? new NotificadorCorreo(c)
            : new NotificadorApagado();
    }
}

internal class NotificadorApagado : INotificador
{
    public bool Enviar(Reserva reserva, string asunto) => false;
}

internal class NotificadorCorreo : INotificador
{
    private readonly ConfigCorreo _c;
    public NotificadorCorreo(ConfigCorreo c) => _c = c;

    public bool Enviar(Reserva r, string asunto)
    {
        using var msg = new MailMessage
        {
            From = new MailAddress(string.IsNullOrWhiteSpace(_c.Remitente) ? _c.Usuario : _c.Remitente, _c.NombreRemitente),
            Subject = $"{asunto} · #{r.IdReserva} · Hotel Casa Malecón",
            Body = PlantillaCorreo.Html(r, asunto),
            IsBodyHtml = true
        };
        msg.To.Add(new MailAddress(r.Correo, r.Cliente));

        using var smtp = new SmtpClient(_c.Servidor, _c.Puerto)
        {
            EnableSsl = _c.UsarSsl,
            Timeout = 15000,
            DeliveryMethod = SmtpDeliveryMethod.Network
        };
        if (!string.IsNullOrWhiteSpace(_c.Usuario))
            smtp.Credentials = new NetworkCredential(_c.Usuario, _c.Clave);

        smtp.Send(msg);
        return true;
    }
}
