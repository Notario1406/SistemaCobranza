# Sistema de Cobranzas

Programa de escritorio para comercios que venden **a crédito en cuotas**: muestra a quién hay que cobrar cada día, lleva las facturas y cuotas de cada cliente, registra pagos y promesas de pago, y funciona **en la red local, sin depender de internet**.

Se está desarrollando para una tienda real de Paraguay que hoy lleva la cobranza en Excel.

![Pantalla de Cobros del día](docs/capturas/cobros-del-dia.png)
*Pantalla de Cobros del día (modo demostración, datos inventados).*

## Tecnologías

| Capa | Tecnología |
|---|---|
| Escritorio | C# · .NET 10 · **WPF** · MVVM con CommunityToolkit.Mvvm · inyección de dependencias |
| Datos | **Entity Framework Core 10** · **SQL Server 2022 Express** · migraciones |
| Reglas de negocio | Biblioteca `Cobranza.Core` sin dependencias, cubierta por pruebas |
| Pruebas | **xUnit** |
| CI | GitHub Actions: compila y corre las pruebas en cada push |
| Próximamente | API de sincronización (ASP.NET Core) y app del cobrador (.NET MAUI, Android) |

## Arquitectura

```
SistemaCobranza.slnx
├── src/
│   ├── Cobranza.Core         Modelos y reglas del negocio (plan de cuotas, cobros del día, promesas,
│   │                         permisos por rol, claves con PBKDF2). Sin dependencias externas.
│   ├── Cobranza.Datos        EF Core + SQL Server: DbContext, migraciones, servicios, datos de demostración.
│   └── Cobranza.Escritorio   WPF (MVVM): login, primer uso, conexión a la base, Cobros del día.
└── tests/
    └── Cobranza.Pruebas      Pruebas xUnit de las reglas del negocio.
```

**Una PC o varias.** La base de datos vive en la *PC principal*. En la primera ejecución el programa pregunta si esa PC es la principal o si se conecta a otra por la red. Con eso funciona en una sola PC o en las que hagan falta, sin cambiar nada del código. La configuración se guarda en `C:\ProgramData\SistemaCobranza\conexion.json`, y si hay clave de SQL Server se guarda cifrada con DPAPI.

## Reglas del negocio implementadas

- **Plan de cuotas**: semanal, quincenal (15 días) o mensual. Las cuotas se redondean a miles de guaraníes y la diferencia va a la última. Los meses cortos no corren el día de cobro: 31/01 → 28/02 → 31/03.
- **Cobros del día**: cuotas atrasadas, de hoy, de mañana y de los próximos *N* días, agrupadas por cliente. Si la cuota tiene una promesa de pago vigente, manda la fecha prometida. Si la fecha pasó sin pago, la promesa figura como *incumplida*.
- **Auditoría**: los pagos y las facturas no se borran: se *anulan* con un motivo. El N° de recibo no se puede repetir entre pagos vigentes, y eso lo controla un índice único filtrado en SQL Server.
- **Roles**: administrador, supervisor, cobrador, caja y solo lectura.

## Cómo ejecutarlo

Requisitos: [.NET 10 SDK](https://dotnet.microsoft.com/download) y SQL Server Express con la instancia `SQLEXPRESS`.

```bash
dotnet test                                                # corre las pruebas
dotnet run --project src/Cobranza.Escritorio -- --demo     # abre el programa con datos inventados
```

Con `--demo` el programa crea la base `CobranzaDemo` con 90 clientes ficticios. Para entrar: usuario **admin**, clave **admin123**.

Sin `--demo` usa la base real `Cobranza`. La primera vez pregunta dónde está la base y pide crear el usuario administrador.

## Estado

- [x] **Etapa 1**: solución, base de datos, login, primer uso, conexión configurable, Cobros del día, pruebas.
- [x] **Etapa 2**: clientes con ficha, facturas con plan de cuotas, pagos repartidos en cuotas, anulaciones con motivo, promesas, búsqueda por C.I., teléfono o nombre. *Falta: importar desde Excel.*
- [x] **Etapa 3**: cierre de caja con aviso de recibos faltantes, reportes en PDF y Excel, usuarios y roles, configuración, auditoría (quién hizo qué y desde qué PC) y copias de seguridad automáticas ([docs/COPIAS.md](docs/COPIAS.md)).
- [ ] Etapa 4: clientes por cobrador y servicio de sincronización (ASP.NET Core).
- [ ] Etapa 5: app Android del cobrador (.NET MAUI, funciona sin internet).
- [x] **Etapa 6**: carpeta de instalación sin internet (SQL Server Express + programa con .NET incluido), con pasos de doble clic y guía. Ver [Instalación](#instalación).

## Instalación

`instalacion/armar-carpeta.ps1` arma `salida/SistemaCobranza_Instalacion`, una carpeta para llevar en un pendrive:

- **Programa:** publicado *self-contained* (`win-x64`). Las PCs no necesitan instalar .NET.
- **SQL Server 2022 Express:** el instalador completo, para instalar sin internet y sin preguntas. Deja la autenticación mixta, TCP activado y los usuarios de Windows de la PC como administradores de la instancia.
- **Pasos con doble clic:**
  1. Revisar la PC.
  2. Instalar SQL Server (solo en la PC principal).
  3. Instalar o actualizar el programa, con accesos directos.
  4. Habilitar PCs adicionales: abre el firewall solo para la red local y crea el usuario de SQL `cobranza_red`.
- **Guía:** `LEEME - Pasos de instalacion.html`.

## Licencia

© 2026. Todos los derechos reservados. El código se publica para mostrarlo como portafolio; no se permite usarlo, copiarlo ni distribuirlo sin autorización del autor. Ver [LICENSE](LICENSE).
