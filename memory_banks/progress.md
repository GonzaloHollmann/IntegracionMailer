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
- [x] Elaboración de la Documentación Técnica Integral (`DOCUMENTACION_TECNICA.md` y `DOCUMENTACION_TECNICA.doc` compatible directamente con Microsoft Word), abarcando requerimientos, reglas de negocio, prerrequisitos de plataforma x64, arquitectura del sistema, tablas y stored procedures de SAP HANA, diccionario de configuración y matriz de troubleshooting.
- [x] Implementación de resolución dinámica del layout predeterminado de SAP Business One (`SapLayoutService.cs`): descarga atómica vía DI API (`RDOC.Template` / `RTYP.DEFLT_REP`), eliminando el reporte estático en la raíz y optimizando con caché para máxima velocidad mensual.
- [x] Adaptación de `Exporter.cs` y `Service1.cs` para consumir la ruta de layout dinámica manteniendo intacto el nombramiento y el envío de correos.
- [x] Extracción directa por ODBC de la plantilla Crystal Reports (`RDOC.Template`), eliminando dependencia obligatoria de DI API y errores de autenticación `-132`.
- [x] Doble validación de seguridad para ambiente TEST (`SGC_QA3` / `--test`): intercepción automática de correos reales hacia `gonzalo.hollmann@startechnology.com.ar`, marcado en asunto `[TEST / SIMULACIÓN]` e inclusión de detalle del layout en el mail de resumen final.
- [x] Implementación del modo de verificación previa de Layout (`ValidarLayout.bat` / `ValidarLayoutTEST.bat` / flag `--check-layout`): consulta aislada y en vivo a SAP HANA del layout predeterminado de facturas, validando el `.rpt` descargado a caché y presentando diagnóstico sin procesar ni enviar correos.


## Próximos Pasos y Consideraciones
- Despliegue en servidor productivo o pruebas en ambiente de staging.
- Verificación del comportamiento del Timer y Mutex en el Programador de Tareas / Servicio de Windows según el esquema de automatización elegido.
