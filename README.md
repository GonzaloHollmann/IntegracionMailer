# IntegracionMailer

IntegracionMailer es un servicio híbrido (Servicio de Windows / Consola) desarrollado en C# (.NET Framework 4.8) encargado de automatizar la ejecución, exportación y distribución de reportes de negocio generados a partir de plantillas de SAP Crystal Reports (por ejemplo, Facturas de Deudores).

El servicio consulta de manera periódica una base de datos SAP HANA para identificar documentos pendientes, los exporta mediante SAP Crystal Reports a formato PDF, los renombra dinámicamente y los envía automáticamente por correo electrónico a los destinatarios configurados.

## Características Principales
- **Arquitectura Dual Híbrida (x64):** Puede instalarse y ejecutarse silenciosamente como un servicio en segundo plano (Windows Service) o ejecutarse bajo demanda como aplicación de consola interactiva (usando el flag `--console`).
- **Ventana de Ejecución:** Permite configurar los días de la semana y la franja horaria en la que el servicio debe procesar los envíos.
- **Integración con SAP HANA:** Conexión vía ODBC (64 bits, driver `{HDBODBC}`) para recuperar los registros pendientes de la tabla `"ST_TBL_MAILER"`.
- **Exportación con Crystal Reports:** Generación de archivos PDF a partir de plantillas `.rpt` predefinidas.
- **Distribución Inteligente:** Normaliza los correos electrónicos extraídos de la base de datos y envía el PDF adjunto mediante SMTP (ej. a través de Gmail).

---

## ⚙️ Prerrequisitos y Dependencias

Para que el proyecto compile y se ejecute correctamente (ya sea en el entorno de desarrollo local o en el servidor), debes cumplir con los siguientes requisitos:

1. **.NET Framework 4.8** instalado.
2. **Controlador ODBC `{HDBODBC}`** (SAP HANA 64 bits) instalado.
3. **Librerías de SAP Crystal Reports (x64)**. 
   **IMPORTANTE**: Debido a que el Runtime de Crystal Reports es pesado y específico, las DLLs no están versionadas en este repositorio Git. Debes crear una carpeta llamada `Librerias_CR` en la raíz del proyecto y colocar allí las DLLs fundamentales del motor (`CrystalDecisions.CrystalReports.Engine.dll`, `CrystalDecisions.Shared.dll`) junto con **todos los componentes de la familia ReportAppServer** (`CommLayer`, `ClientDoc`, `Controllers`, `DataDefModel`, etc.) para evitar el error `TypeInitializationException`.

### Configuración del Entorno Local

1. Clona el repositorio.
2. Crea la carpeta `Librerias_CR` en el nivel superior y pega en ella las DLLs extraídas de tu instalación de SAP Crystal Reports (usualmente ubicadas en el GAC o en `C:\Program Files (x86)\SAP BusinessObjects\Crystal Reports for .NET Framework 4.0\Common\SAP BusinessObjects Enterprise XI 4.0\win64_x64\dotnet`).
3. Renombra el archivo `IntegracionMailer/App.config.example` a `App.config` (o cópialo) y completa las credenciales de tu base de datos HANA y servidor de correo SMTP. (El archivo `App.config` con credenciales reales es ignorado por Git).

### Instalación del Servicio de Windows

Puedes utilizar el archivo `Instalar_Servicio.bat` provisto, o instalarlo manualmente mediante la consola del desarrollador de Windows:
```cmd
InstallUtil.exe "C:\Ruta\Al\Ejecutable\IntegracionMailer.exe"
```
Asegúrate de configurar el servicio en `services.msc` para que inicie automáticamente.

---

## 🛠️ Configuración (App.config)

Toda la configuración operativa está definida en el archivo `App.config`. Ajusta las siguientes claves dentro de `<appSettings>`:

### 1. Base de Datos (SAP HANA)
- `connector`: Nombre del controlador ODBC, por defecto `{HDBODBC}`.
- `server10`: Cadena/IP y puerto del servidor HANA (ej. `SGC-SV010:30013`).
- `database`: Nombre de la base de datos (schema en HANA).
- `userbase`, `passbase`: Credenciales de acceso a la DB.
- `usersap`, `passsap`: Credenciales para SAP/Soporte usadas por Crystal Reports.

### 2. Rutas del Sistema
- `rptpath`: Directorio físico de las plantillas `.rpt`.
- `rptname`: Nombre del archivo Crystal Report.
- `xlspath`: Directorio de salida temporal donde se generarán los PDF.
- `logpath`: Directorio de registros (logs).

### 3. Frecuencia y Ventana de Ejecución
- `frec`: Intervalo de consulta en milisegundos (`300000` = 5 min).
- `Monday` a `Sunday`: Específica `Y` o `N` para habilitar por día.
- `desde`, `hasta`: Rango horario permitido (ej. `08:00:00.0000000` a `08:59:59.0000000`).

---

## 📊 Trazabilidad y Manejo de Errores

1. **Modo Consola:** Al ejecutar `Ejecutar.bat` (o añadir el flag `--console`), verás el flujo en tiempo real y, en caso de fallo crítico, un bucle recursivo imprimirá el árbol completo de excepciones internas (`InnerException`), ideal para depurar dependencias rotas de Crystal Reports.
2. **Archivos de Log:** Todos los eventos (éxitos y errores de negocio) se escriben en la carpeta especificada en `logpath`.
3. **Tabla `ST_TBL_MAILER`:** Los registros se procesan buscando `"Enviado" = 'N'`. 
   - Éxito: `"Enviado" = 'Y'`, `"Observaciones" = 'OK'`.
   - Fallo: `"Enviado" = 'E'`, `"Observaciones" = [Mensaje del Error]`.