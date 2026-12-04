# Plan: versión de escritorio + app del cobrador

## Arquitectura
```
PC PRINCIPAL (tienda)
  SQL Server 2022 Express (base de datos)
  Programa de escritorio
  Servicio de sincronización (ASP.NET Core, .NET 10, servicio de Windows) ◄── wifi ── App Android del cobrador
       ▲ red local (solo si hay más de una PC)
  PCs adicionales (0, 1, 2… las que sean): programa de escritorio conectado a la base de la PC principal
```
- **Cantidad de PCs libre.** Hoy: 1 PC (todo en la misma máquina). Después: 2 PCs. Agregar una PC = instalar el programa y elegir "PC adicional" + nombre/IP de la PC principal. Nada en el código asume una cantidad fija.
- Escritorio: C# .NET 10 + **WPF**, EF Core 10 + SQL Server. Publicado *self-contained* (las PCs no instalan .NET).
- App cobrador: **.NET MAUI** (Android, APK instalado a mano). SQLite local: funciona sin internet.
- Sincronización solo por wifi de la tienda (mañana descarga ruta, tarde sube pagos). Sin nube.
- Proyectos en una solución: `Cobranza.Core` (modelos + reglas compartidas), `Cobranza.Datos` (EF Core), `Cobranza.Escritorio` (WPF), `Cobranza.Sync` (API de sincronización), `Cobranza.Movil` (MAUI).

## Portafolio (GitHub)
- Proyecto extra `Cobranza.Pruebas` (xUnit): pruebas de las reglas de `Cobranza.Core` (plan de cuotas, redondeo, meses cortos, recibos repetidos, anulaciones, promesas).
- README con descripción, capturas de pantalla, arquitectura y cómo ejecutarlo en modo demo.
- Datos de demostración inventados (semilla); nunca datos reales de la tienda.
- Cadena de conexión y contraseñas fuera del repositorio (archivo de configuración local ignorado por git).
- GitHub Actions: compilar y correr las pruebas en cada subida.
- Commits pequeños y con mensajes claros (muestra cómo trabaja el autor).

## Diseño visual
Sobrio, "de sistema": blanco y grises, Segoe UI, tablas con líneas finas, un acento azul grisáceo. Color solo para estados (rojo apagado = atraso, ámbar = vence hoy). Sin degradados ni tarjetas coloridas.

## Reglas de sincronización
- Pago desde el celular sobre una cuota ya pagada → se aplica a la siguiente cuota de la misma factura; si no hay → queda "A revisar" para el supervisor.
- App con PIN. Desde escritorio se puede bloquear un dispositivo.
- Visita sin cobro: "no estaba" / "prometió pagar el día X" (crea promesa) + nota.

## Etapas
1. Solución .NET + repositorio git/GitHub, base SQL Server, login, Cobros del día, pruebas del Core.
2. Clientes (alta/edición/importar Excel), facturas con plan de cuotas, pagos, anulaciones, promesas.
3. Cierre de caja, reportes PDF/Excel, usuarios, auditoría, copias de seguridad automáticas, pantalla de configuración (empresa, logo, "esta PC es principal / adicional").
4. Clientes asignados a cobrador + servicio de sincronización.
5. App Android del cobrador.
6. Carpeta de instalación (la licencia por instalación queda para cuando se venda):
```
SistemaCobranza_Instalacion\
  LEEME - Pasos de instalacion.pdf
  1_SQL_Server\        (solo PC principal)
  2_Base_de_datos\
  3_Programa\          (se copia a cada PC que lo use: 1, 2 o las que sean)
  4_Herramientas\      (abrir puerto en firewall, instalar servicio de sync)
  5_Copias_de_seguridad\
```

## Pendiente de definir
- Importar facturas/cuotas desde el Excel actual de la tienda (falta ver sus columnas).
