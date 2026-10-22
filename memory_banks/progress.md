# Progreso del Proyecto: IntegracionMailer

## Estado General
- **Estado:** Estable y Funcional
- **Arquitectura:** x64 / Windows Service & Console Dual / SAP HANA ODBC

## Funcionalidades Implementadas
- [x] Ejecución en Modo Dual (Consola interactiva con `--console` o Servicio de Windows).
- [x] Conexión ODBC a SAP HANA de 64 bits (`{HDBODBC}`) con soporte case-sensitive.
- [x] Ejecución de Stored Procedure `ST_SP_MAILER` para extracción de facturas pendientes (`"Enviado" = 'N'`).
- [x] Generación y exportación de reportes PDF mediante SAP Crystal Reports (`ReportDocument`), con resolución de librerías `ReportAppServer`.
- [x] Envío automatizado de correos con PDF adjunto mediante SMTP (`smtp.gmail.com`).
- [x] Normalización de direcciones de correo (`NormalizarCorreo`).
- [x] Actualización de estado en tabla intermedia `ST_TBL_MAILER` (`"Enviado" = 'Y'` o `'E'`).
- [x] Trazabilidad bidireccional hacia SAP B1: actualización de `"OINV"."U_Enviado" = 'Y'` y `"OINV"."U_PDFPath"` tras envío exitoso.
- [x] Soporte de re-envíos con conteo mediante campo `EnvioNro`.
- [x] Sistema unificado de logging industrial diario (`Log_YYYY_MM_DD.txt`) y reporte por correo ante errores críticos o fin de proceso.
- [x] Control de instancia única mediante `Mutex` global del sistema (`Global\IntegracionMailer_SingleInstance_Mutex`) evitando procesos duplicados.
- [x] Control de concurrencia en temporizador: detención de `timer1` al disparar el ciclo y reinicio en `finally` para evitar solapamientos.
- [x] Sanitización de nombres de archivo (`Path.GetInvalidFileNameChars()`) en `Exporter`, `Service1` y `Mailer`.
- [x] Creación de `PublicarTEST.bat` y `EjecutarTEST.bat` para despliegue y pruebas en `C:\STAR\IntegracionMailer\TEST\PUB`.
- [x] Protección de `IntegracionMailer.exe.config` en `Publicar.bat` y `PublicarTEST.bat` mediante respaldo y restauración automática.
- [x] Implementación del flag `enviarmail` ('Y' / 'N'): simulación completa sin envío real a clientes y envío de resumen exclusivo a `mailsupport` cuando `enviarmail == "N"`.

## Próximos Pasos y Consideraciones
- Despliegue en servidor productivo o pruebas en ambiente de staging.
- Verificación del comportamiento del Timer y Mutex en el Programador de Tareas / Servicio de Windows según el esquema de automatización elegido.
