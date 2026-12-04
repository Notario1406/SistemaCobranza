using Cobranza.Core.Modelos;
using Cobranza.Core.Seguridad;
using Cobranza.Datos.Conexion;

namespace Cobranza.Escritorio;

/// <summary>Estado de la sesión abierta en esta PC: quién está usando el sistema y contra qué base.</summary>
public sealed class Sesion(ConfiguracionConexion conexion, bool modoDemo)
{
    public ConfiguracionConexion Conexion { get; } = conexion;
    public bool ModoDemo { get; } = modoDemo;
    public Usuario? Usuario { get; set; }

    public Usuario UsuarioActual => Usuario ?? throw new InvalidOperationException("No hay sesión iniciada.");

    public bool Puede(Permiso permiso) => Usuario is not null && Permisos.Tiene(Usuario.Rol, permiso);
}
