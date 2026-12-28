# Contexto Técnico

**Stack Tecnológico:**
- **Lenguaje:** C# (.NET Framework 4.8)
- **Framework/Runtime:** Windows Services (Arquitectura x64 estricta).
- **SAP DI API:** `Interop.SAPbobsCOM.dll` (64 bits, versión 10.0), ubicada en `Librerias_SAP\`. Se utiliza para la extracción atómica de plantillas Crystal Reports desde el BLOB `RDOC.Template`.

**Dependencias e Integraciones:**
- **Base de Datos / Backend:** SAP HANA. Conexión principal usando ODBC (64 bits) por connection string usando driver `{HDBODBC}`.
- **Motor de Reportes:** SAP Crystal Reports. Para su funcionamiento (exportación a PDF de plantillas atadas a SAP HANA), se ha creado un directorio `Librerias_CR/` en la raíz del proyecto. Este directorio concentra tanto las DLL principales (`Engine`, `Shared`) como la totalidad de ensamblados de la familia `ReportAppServer` (ej: `CommLayer`, `ClientDoc`, etc.) para evadir el error `TypeInitializationException`.
  - *Tácticas de conexión a HANA en código:* La clase `Exporter.cs` se adaptó para inyectar explícitamente `ConnectionInfo` a cada tabla de reporte y subreporte (`AllowCustomConnection = true`, `IntegratedSecurity = false`), limpiando dinámicamente el nombre del schema (`Location`). Adicionalmente, los parámetros consumidos son `DocKey@` y `ObjectId@`.
- **Protocolos de Salida:** 
  - Manejo del sistema de archivos local / red (Rutas configuradas).
  - Protocolo SMTP (Envío de correos electrónicos desde una cuenta proveída).

**Modelo de Datos (Nueva Estructura):**
La tabla `ST_TBL_MAILER` es poblada por un Stored Procedure (`ST_SP_MAILER`) y consumida por la aplicación. Contiene los campos: 
`ID`, `InsertDate`, `InsertTime`, `DocEntry`, `ObjType`, `DocNum`, `CardCode`, `CardName`, `MailTo`, `Asunto`, `Cuerpo` (NCLOB), `FileName`, `Enviado` (Valores: 'N' pendiente, 'Y' exitoso, 'E' error), `EnvioNro` (INTEGER para trazabilidad de re-envíos) y `Observaciones`.
Las consultas desde C# utilizan las comillas dobles precisas (ej. `"Enviado"`) para cumplir con el Case-Sensitivity de HANA.

**Logging y Trazabilidad:**
- La clase `Logger.cs` genera logs industriales con el formato `| YYYY-MM-DD | HH:mm:ss | : Mensaje`.
- Los archivos se guardan diariamente bajo el formato `Log_YYYY_MM_DD.txt`, consolidando todos los registros de la jornada en un único archivo de texto.
- Está implementado para detectar la ejecución interactiva y emitir salidas a consola en simultáneo al guardado del archivo.
- Los módulos secundarios (como la clase `Exporter`) requieren la inyección de este `Logger` principal para derivar todos los registros (incluyendo excepciones encapsuladas) sin generar archivos separados.

**Variables de Configuración Principales (`App.config`):**
- **Credenciales y DB:** `connector`, `userbase`, `passbase`, `server09`, `server10`, `database`, `usersap`, `passsap`.
- **Rutas (Paths):** `rptpath`, `rptname` (Rutas de reportes); `logpath` (Directorio de logs); `xlspath` (Directorio de salida para PDF).
- **Planificación temporal:** `frec` (Milisegundos), Días de la semana (`Monday`...`Sunday`), `desde` / `hasta` (Franjas horarias).
- **Correo Electrónico:** `mailfrom`, `mailpass`, `mailtest` (Casilla receptora exclusiva de pruebas al correr en base TEST o EjecutarTEST), `enviarmail`, `mailsupport`, `mailsupportcliente`.
