# Sistema de Cobranzas (versión de escritorio): contexto del proyecto

Claude Code lo lee al abrir el proyecto. Mantenerlo actualizado. **Este repositorio es público (portafolio): no escribir acá precios, datos de la tienda ni contraseñas.**

## Quién y para qué
- El dueño del proyecto está aprendiendo C#/.NET (hace el curso "Aprende C# y .NET 10 creando proyectos reales"). Explicar paso a paso, en español (Paraguay), con comandos exactos. Prefiere avanzar con todo junto.
- Objetivo: sistema real para la tienda donde trabaja el autor (hoy cobran con Excel) **y** proyecto de portafolio en GitHub para conseguir trabajo como desarrollador .NET.
- Nada de la tienda escrito en el código: nombre, logo y datos de la empresa son configurables (tabla `Empresa`).
- Calidad de portafolio: código por capas, MVVM, pruebas de las reglas, commits chicos y claros, README con capturas.

## Reglas del negocio (confirmadas)
- Sin límite de crédito. Crédito = factura: solo N° de comprobante, sin productos; el monto ya es el precio a crédito (sin interés).
- Entrega inicial opcional. Frecuencia: semanal, quincenal (15 días) o mensual. El cliente elige la fecha de la 1ª cuota.
- Cuotas redondeadas a miles de Gs.; la diferencia va a la última. Meses cortos: 31/01 → 28/02 → 31/03 (se calcula siempre desde la 1ª fecha).
- Si el cliente compra más → otra factura con sus propias cuotas.
- Recibos a mano (talonario): se guarda el N°, no se repite entre pagos vigentes, el cierre de caja avisa huecos.
- Pagos y facturas no se borran: se **anulan** con motivo. Factura solo anulable sin pagos vigentes.
- Promesa de pago vigente: en Cobros del día manda la fecha prometida; si pasa sin pago → "promesa incumplida".
- Roles: administrador, supervisor, cobrador, caja, solo lectura (`src/Cobranza.Core/Seguridad/Permisos.cs`).

## Entorno de la tienda
- Windows 11. **Hoy 1 PC, probablemente 2 después; el sistema admite cualquier cantidad.** La base está en la PC principal; las demás se conectan por la red local (`conexion.json` en `C:\ProgramData\SistemaCobranza`).
- 1 cobrador con celular Android (el sistema admite varios). Sin depender de internet.

## Técnico
- .NET 10, WPF, EF Core **10.0.x** (no usar 11: es para .NET 11), SQL Server 2022 Express instancia `.\SQLEXPRESS`.
- Montos en `long` (guaraníes, sin decimales). Fechas de vencimiento en `DateOnly`.
- Migraciones: `dotnet ef migrations add Nombre -p src/Cobranza.Datos -o Migraciones` (herramienta local en `dotnet-tools.json`; correr `dotnet tool restore` la primera vez). El programa aplica las migraciones solo al iniciar.
- Modo demo: `dotnet run --project src/Cobranza.Escritorio -- --demo` → base `CobranzaDemo`, usuario admin / admin123. Para regenerarla: borrar la base `CobranzaDemo`.
- Plan completo y etapas: `docs/PLAN.md`.

## Estado (diciembre 2026)
- Etapa 1 terminada: solución, base, login, primer uso, conexión configurable (PC principal / adicional), Cobros del día.
- Etapas 2 y 3 casi completas: Clientes + ficha, Facturas, Pagos (un pago se reparte en cuotas: tablas `Pagos` + `PagoCuotas`), Promesas, Cierre de caja, Reportes Excel/PDF (ClosedXML, QuestPDF Community), Usuarios, Configuración, Auditoría y copias automáticas. 112 pruebas.
- Búsqueda: `Reglas/Busqueda.cs` (C.I. con o sin puntos, teléfono con o sin espacios, nombre en cualquier orden, sin importar acentos). Usarla en toda lista nueva.
- Pantallas: `Navegador` + DataTemplates en `MainWindow.xaml`; formularios con `FormularioBase` y `Dialogos`. Ojo: `WindowStartupLocation` no va en estilos de WPF (no es dependency property).
- Auditoría: tabla `Auditoria`, solo se agregan registros. Cada servicio anota con `Auditor.Registrar(db, …)` antes de guardar (mismo SaveChanges). Toda acción nueva que cambie datos debe auditarse.
- Copias: `CopiasServicio` (BACKUP a `C:\ProgramData\SistemaCobranza\Copias`, da permiso a `NT SERVICE\MSSQL$…`; si falla usa la carpeta de SQL Server), `CopiasAutomaticas` (cada 4 h y al cerrar, solo PC principal y nunca en demo). Restaurar: `docs/COPIAS.md`.
- Instalación (etapa 6): `instalacion/armar-carpeta.ps1` → `salida/` (ignorada por git). Scripts en `instalacion/plantilla/Herramientas` (UTF-8 con BOM, PowerShell 5.1). La descarga de SQL Server pide permiso de administrador: la ejecuta el usuario. Pasos 2, 3 y 4 todavía no probados en una PC limpia.
- Falta: importar Excel (necesita las columnas del Excel de la tienda). Después: etapa 4 (sincronización) y 5 (app Android).
- La versión web anterior (React + PHP) queda en otra carpeta como referencia de pantallas y lógica; no se sube a este repositorio.
