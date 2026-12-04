namespace Cobranza.Core.Modelos;

public class Usuario
{
    public Guid Id { get; set; }

    /// <summary>Nombre con el que inicia sesión (único, sin distinguir mayúsculas).</summary>
    public string NombreUsuario { get; set; } = "";

    public string NombreCompleto { get; set; } = "";

    /// <summary>Clave guardada con <see cref="Seguridad.ClaveHasher"/>. Nunca la clave en texto plano.</summary>
    public string ClaveHash { get; set; } = "";

    public Rol Rol { get; set; }
    public bool Activo { get; set; } = true;
    public DateTime CreadoEn { get; set; }
}
