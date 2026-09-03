# Contexto Activo

**Objetivo actual:** Finalizar el circuito de comunicación bidireccional con SAP HANA para controlar el ciclo de vida del documento, integrando trazabilidad de re-envíos vía `EnvioNro` y actualizando el estado de la factura directamente en SAP mediante `UPDATE`.

**Progreso:**
1. Se renombró el proyecto y ensamblado a `IntegracionMailer`, y el servicio a `ServiceMailerIntegration`.
2. Se migró la arquitectura a x64 y se actualizó el conector ODBC a `{HDBODBC}`. Se usan columnas en español en la tabla `ST_TBL_MAILER`.
3. Tras detectar un `TypeInitializationException` en Crystal Reports, se implementó un bucle recursivo de depuración para identificar la carencia de `ReportAppServer.CommLayer.dll`.
4. El usuario consolidó todas las DLLs necesarias (familia `ReportAppServer` completa) en la carpeta local `Librerias_CR`, restableciendo la exitosa inicialización de `ReportDocument`.
5. Se modificó `Exporter.cs` para manejar credenciales directas a SAP HANA (`ConnectionInfo`), limpiando esquemas de ubicación (`crTable.Location`) y cambiando nombres de parámetros de Crystal a `DocKey@` y `ObjectId@`.
6. Se creó `.gitignore` para obviar binarios pesados (`Librerias_CR/`) y configuraciones sensibles (`App.config`).
7. Se elaboró `App.config.example` como plantilla para futuras clonaciones, y el `README.md` se robusteció documentando estrictamente estas dependencias.
8. Se rediseñó el sistema de logueo (`Logger.cs`) para adoptar un formato estricto industrial (`| YYYY-MM-DD | HH:mm:ss | : Mensaje`), garantizando salida "Dual" simultánea en archivo y en consola (vía `Environment.UserInteractive`).
9. Se consolidó el logueo de `Exporter.cs`, inyectándole la instancia principal de `Logger` para centralizar todos los posibles errores de la exportación de Crystal Reports en un único log por ejecución, eliminando logs aislados.
10. Se instrumentó y refinó el flujo de vida del servicio en `Service1.cs` (`RunProcess`), documentando desde el inicio hasta el fin, incluyendo la detección del modo "Debug/Release" mediante `Debugger.IsAttached`.
11. Se actualizó el Stored Procedure `ST_SP_MAILER` y la tabla `ST_TBL_MAILER` para incluir la columna `EnvioNro`, permitiendo rastrear el número de re-envíos para un mismo documento.
12. Se modificó el código C# (`Service1.cs`) para procesar el campo `EnvioNro`, reportarlo en el `Logger` (Ej: `Enviando ID X (DocEntry Y), Envío Nro Z: OK.`) y se integró un cierre bidireccional que realiza un `UPDATE` a la tabla `"OINV"` en SAP seteando el UDF `"U_Enviado" = 'Y'` solamente tras una ejecución exitosa.
13. Se optimizó el sistema de notificaciones por correo (`Service1.cs`): se eliminó el aviso de inicio de proceso para evitar spam, se condicionó el envío del resumen final solo a los casos con registros procesados, y se agregó una alerta de error crítico para caídas globales (ej. pérdida de conexión a BD).
14. Se modificó el formato del nombre de archivo del log (`Logger.cs`), centralizando la salida a un único archivo de texto diario (`Log_YYYY_MM_DD.txt`) en lugar de generar múltiples archivos `.log`.
15. Se ajustaron los filtros de la consulta origen en el Stored Procedure `ST_SP_MAILER`, actualizando la fecha de migración inicial a `> '2026-08-17'` y limitando la extracción a las series contables `(4, 105)`.
16. Se actualizó la lógica de éxito en `Service1.cs` (`UpdateRecordStatus`) para actualizar en `"OINV"` tanto `"U_Enviado" = 'Y'` como `"U_PDFPath"` con la ruta absoluta del PDF generado (`Path.Combine(xlspath, record.FileName)`), permitiendo a los usuarios abrir el PDF enviado directamente desde SAP.
