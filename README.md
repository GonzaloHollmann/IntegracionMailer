# IntegracionMailer

> 📖 **Documentación Técnica Completa:**  
> Para una descripción técnica integral (requerimientos, reglas de negocio en SAP B1/HANA, arquitectura x64, tablas, stored procedures, parámetros de configuración y matriz de troubleshooting), consulta el documento maestro [`DOCUMENTACION_TECNICA.md`](./DOCUMENTACION_TECNICA.md) o abre directamente en Microsoft Word el archivo [`DOCUMENTACION_TECNICA.doc`](./DOCUMENTACION_TECNICA.doc).

IntegracionMailer es un servicio híbrido (Servicio de Windows / Consola) desarrollado en C# (.NET Framework 4.8) encargado de automatizar la ejecución, exportación y distribución de reportes de negocio generados a partir de plantillas de SAP Crystal Reports (por ejemplo, Facturas de Deudores).

El servicio consulta de manera periódica una base de datos SAP HANA para identificar documentos pendientes, los exporta mediante SAP Crystal Reports a formato PDF, los renombra dinámicamente y los envía automáticamente por correo electrónico a los destinatarios configurados.

## Características Principales
- **Arquitectura Dual Híbrida (x64):** Puede instalarse y ejecutarse silenciosamente como un servicio en segundo plano (Windows Service) o ejecutarse bajo demanda como aplicación de consola interactiva (usando el flag `--console`).
- **Ventana de Ejecución:** Permite configurar los días de la semana y la franja horaria en la que el servicio debe procesar los envíos.
- **Integración con SAP HANA:** Conexión vía ODBC (64 bits, driver `{HDBODBC}`) para recuperar los registros pendientes de la tabla `"ST_TBL_MAILER"`.
- **Layout Dinámico desde SAP B1:** Conecta vía SAP DI API (64 bits) y descarga automáticamente el layout predeterminado vigente configurado en SAP B1 (tabla `RDOC`/`RTYP` para Facturas `OINV`), eliminando la necesidad de alojar manualmente el archivo `.rpt` en el servidor.
- **Exportación con Crystal Reports:** Generación de archivos PDF a partir del layout predeterminado de SAP (o plantilla de respaldo).
- **Distribución Inteligente:** Normaliza los correos electrónicos extraídos de la base de datos y envía el PDF adjunto mediante SMTP (ej. a través de Gmail).

---

## ⚙️ Prerrequisitos y Dependencias

Para que el proyecto compile y se ejecute correctamente (ya sea en el entorno de desarrollo local o en el servidor), debes cumplir con los siguientes requisitos:

1. **.NET Framework 4.8** instalado.
2. **Controlador ODBC `{HDBODBC}`** (SAP HANA 64 bits) instalado.
3. **SAP Business One DI API (x64)** instalada en el servidor / cliente.
4. **Librerías de SAP Crystal Reports (x64)**. 
   **IMPORTANTE**: Debido a que el Runtime de Crystal Reports es pesado y específico, las DLLs no están versionadas en este repositorio Git. Debes crear una carpeta llamada `Librerias_CR` en la raíz del proyecto y colocar allí las DLLs fundamentales del motor (`CrystalDecisions.CrystalReports.Engine.dll`, `CrystalDecisions.Shared.dll`) junto con **todos los componentes de la familia ReportAppServer** (`CommLayer`, `ClientDoc`, `Controllers`, `DataDefModel`, etc.) para evitar el error `TypeInitializationException`.
5. **Librería de SAP DI API (x64)** (`Interop.SAPbobsCOM.dll`) alojada en la carpeta `Librerias_SAP\`.

### Configuración del Entorno Local

1. Clona el repositorio.
2. Crea la carpeta `Librerias_CR` en el nivel superior y pega en ella las DLLs extraídas de tu instalación de SAP Crystal Reports (usualmente ubicadas en el GAC o en `C:\Program Files (x86)\SAP BusinessObjects\Crystal Reports for .NET Framework 4.0\Common\SAP BusinessObjects Enterprise XI 4.0\win64_x64\dotnet`).
3. Renombra el archivo `IntegracionMailer/App.config.example` a `App.config` (o cópialo) y completa las credenciales de tu base de datos HANA y servidor de correo SMTP. (El archivo `App.config` con credenciales reales es ignorado por Git).

## 🚀 Guía de Puesta en Producción (Paso a Paso)

Sigue estos pasos en el servidor de producción para desplegar el servicio correctamente:

### Paso 1: Preparación de la Base de Datos (SAP HANA)
1. Ejecuta el script `ST_TBL_MAILER.sql` (ubicado en la carpeta `Recursos`) en tu instancia de SAP HANA para crear la tabla de control.
2. Ejecuta el script `ST_SP_MAILER.sql` para crear/actualizar el Stored Procedure necesario para extraer la información.

### Paso 2: Preparación del Servidor
Asegúrate de tener instalado en el servidor destino:
- **.NET Framework 4.8** o superior.
- **Controlador ODBC 64-bit para SAP HANA** (`{HDBODBC}`).
- **SAP Crystal Reports Runtime (x64)** (o asegúrate de que la carpeta `Librerias_CR` contenga todas las DLLs necesarias como se explicó en los prerrequisitos).

### Paso 3: Compilación y Publicación
1. En tu máquina de desarrollo o servidor (donde tengas MSBuild/Visual Studio), haz doble clic en el archivo **`Publicar.bat`**.
2. Este script compilará el proyecto en modo `Release` y generará todos los binarios necesarios en la carpeta **`PUB`** (ubicada en la raíz del proyecto). *Nota: Si ya hay una carpeta `PUB`, el script la limpiará, preservando únicamente tu archivo de configuración.*

### Paso 4: Configuración del Entorno
1. Dirígete a la carpeta **`PUB`**.
2. Renombra o copia el archivo `IntegracionMailer.exe.config.example` (si existe, o toma tu `App.config`) a **`IntegracionMailer.exe.config`**.
3. Edita **`IntegracionMailer.exe.config`** con un editor de texto (como el Bloc de Notas) e introduce tus credenciales reales (Servidor HANA, usuario, contraseña, servidor SMTP).
4. Asegúrate de que las rutas definidas en `rptpath`, `xlspath` (directorio para generar PDF temporales) y `logpath` existan en el servidor y tengan **permisos de escritura**.

### Paso 5: Prueba de Fuego (Modo Consola)
Antes de instalar el servicio en segundo plano, es vital probar que todo funcione:
1. Ejecuta el archivo **`Ejecutar.bat`** (o **`EjecutarTEST.bat`** si estás en ambiente de prueba apuntando a `C:\STAR\IntegracionMailer\TEST\PUB`).
2. Esto abrirá el programa en Modo Consola utilizando los archivos de la carpeta `PUB`.
3. Verifica en la pantalla y en la carpeta de Logs (`logpath`) que el programa se conecte a HANA, extraiga un registro, genere el PDF usando Crystal Reports y envíe el correo exitosamente.
4. **Validación de Instancia Única:** Si intentas ejecutar `Ejecutar.bat` o `EjecutarTEST.bat` una segunda vez mientras la primera consola está corriendo, el sistema detectará el Mutex global y finalizará de inmediato la nueva instancia advirtiendo `"Ya existe una instancia de IntegracionMailer en ejecucion. Finalizando proceso nuevo."`.
5. Si todo es correcto, cierra la consola.

### Entorno de Pruebas (TEST)
Para compilar y probar de forma aislada sin afectar la carpeta `PUB` productiva:
- **`PublicarTEST.bat`**: Compila la solución en modo `Release` hacia `C:\STAR\IntegracionMailer\TEST\PUB` preservando el archivo `IntegracionMailer.exe.config` de test.
- **`EjecutarTEST.bat`**: Ejecuta la versión de prueba en modo interactivo en `C:\STAR\IntegracionMailer\TEST\PUB`.

### Paso 6: Instalación del Servicio de Windows
1. Haz clic derecho sobre el archivo **`Instalar_Servicio.bat`** y selecciona **"Ejecutar como administrador"**.
2. Este script creará el servicio de Windows apuntando dinámicamente al ejecutable dentro de tu carpeta `PUB`.
3. Abre el panel de Servicios de Windows (presiona `Win + R`, escribe `services.msc` y presiona Enter).
4. Busca el servicio **"Integracion Mailer St George"**.
5. Haz clic derecho > **Propiedades**. Asegúrate de que el "Tipo de inicio" esté en **Automático**, y luego presiona **"Iniciar"**.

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