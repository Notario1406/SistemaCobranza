using Cobranza.Core.Modelos;
using Cobranza.Core.Seguridad;
using Cobranza.Datos.Conexion;
using Cobranza.Datos.Servicios;

namespace Cobranza.Escritorio;

/// <summary>Estado de la sesión abierta en esta PC: quién está usando el sistema y contra qué base.</summary>
public sealed class Sesion(ConfiguracionConexion conexion, bool modoDemo) : IUsuarioActual
{
    public ConfiguracionConexion Conexion { get; } = conexion;
    public bool ModoDemo { get; } = modoDemo;
    public Usuario? Usuario { get; set; }

    public Usuario UsuarioActual => Usuario ?? throw new InvalidOperationException("No hay sesión iniciada.");

    // Para la auditoría: quién hizo cada cosa.
    Guid? IUsuarioActual.Id => Usuario?.Id;
    string IUsuarioActual.Nombre => Usuario?.NombreCompleto ?? "Sistema";

    public bool Puede(Permiso permiso) => Usuario is not null && Permisos.Tiene(Usuario.Rol, permiso);
}
