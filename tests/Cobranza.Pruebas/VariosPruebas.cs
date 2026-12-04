using Cobranza.Core.Formato;
using Cobranza.Core.Modelos;
using Cobranza.Core.Reglas;
using Cobranza.Core.Seguridad;

namespace Cobranza.Pruebas;

public class PromesasPruebas
{
    private static readonly DateOnly Hoy = new(2026, 12, 4);

    [Fact]
    public void Cuota_pagada_cumple_la_promesa_aunque_la_fecha_haya_pasado() =>
        Assert.Equal(EstadoPromesa.Cumplida, Promesas.Estado(Hoy.AddDays(-5), cuotaPagada: true, Hoy));

    [Fact]
    public void Fecha_pasada_sin_pago_es_incumplida() =>
        Assert.Equal(EstadoPromesa.Incumplida, Promesas.Estado(Hoy.AddDays(-1), cuotaPagada: false, Hoy));

    [Fact]
    public void Hoy_o_despues_sigue_pendiente()
    {
        Assert.Equal(EstadoPromesa.Pendiente, Promesas.Estado(Hoy, cuotaPagada: false, Hoy));
        Assert.Equal(EstadoPromesa.Pendiente, Promesas.Estado(Hoy.AddDays(3), cuotaPagada: false, Hoy));
    }
}

public class ClaveHasherPruebas
{
    [Fact]
    public void Verifica_la_clave_correcta()
    {
        var hash = ClaveHasher.Hashear("clave-segura");

        Assert.True(ClaveHasher.Verificar("clave-segura", hash));
        Assert.False(ClaveHasher.Verificar("otra-clave", hash));
    }

    [Fact]
    public void La_misma_clave_da_hashes_distintos_por_la_sal()
    {
        Assert.NotEqual(ClaveHasher.Hashear("abc123"), ClaveHasher.Hashear("abc123"));
    }

    [Fact]
    public void No_guarda_la_clave_en_texto_plano()
    {
        Assert.DoesNotContain("abc123", ClaveHasher.Hashear("abc123"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("cualquier-cosa")]
    [InlineData("v1.no-numero.sal.hash")]
    [InlineData("v1.1000.%%%.%%%")]
    public void Hash_invalido_no_valida_y_no_explota(string guardado)
    {
        Assert.False(ClaveHasher.Verificar("abc123", guardado));
    }
}

public class PermisosPruebas
{
    [Fact]
    public void Administrador_tiene_todos_los_permisos() =>
        Assert.All(Enum.GetValues<Permiso>(), p => Assert.True(Permisos.Tiene(Rol.Administrador, p)));

    [Fact]
    public void Solo_lectura_no_tiene_ninguno() =>
        Assert.All(Enum.GetValues<Permiso>(), p => Assert.False(Permisos.Tiene(Rol.SoloLectura, p)));

    [Fact]
    public void Supervisor_no_gestiona_usuarios()
    {
        Assert.False(Permisos.Tiene(Rol.Supervisor, Permiso.GestionarUsuarios));
        Assert.True(Permisos.Tiene(Rol.Supervisor, Permiso.Anular));
    }

    [Fact]
    public void Cobrador_cobra_pero_no_anula()
    {
        Assert.True(Permisos.Tiene(Rol.Cobrador, Permiso.RegistrarPago));
        Assert.False(Permisos.Tiene(Rol.Cobrador, Permiso.Anular));
        Assert.False(Permisos.Tiene(Rol.Cobrador, Permiso.CargarFactura));
    }
}

public class MonedaPruebas
{
    [Theory]
    [InlineData(0, "Gs. 0")]
    [InlineData(1_250_000, "Gs. 1.250.000")]
    [InlineData(-5_000, "-Gs. 5.000")]
    public void Formato_guaranies(long monto, string esperado) => Assert.Equal(esperado, Moneda.Gs(monto));
}
