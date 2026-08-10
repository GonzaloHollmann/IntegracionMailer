# Contexto Activo

**Objetivo actual:** Adaptar el proyecto `IntegracionMailer` para su ejecución en un entorno de servidor x64 con Crystal Reports Runtime 64 bits y depurar errores críticos de inicialización (`TypeInitializationException`).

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
