using Hotel.Entidades;

namespace Hotel.Negocio;

internal static class Permisos
{
    public static Usuario UsuarioActual() =>
        Sesion.Actual.Usuario ?? throw new ReglaNegocioException("La sesión expiró. Vuelve a iniciar sesión.");

    public static Usuario SoloAdministrador()
    {
        var u = UsuarioActual();
        if (!u.EsAdministrador)
            throw new ReglaNegocioException("Esta acción es solo para administradores.");
        return u;
    }
}
