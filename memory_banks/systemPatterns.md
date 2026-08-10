# Patrones y Arquitectura del Sistema

**Arquitectura:**
- **Tipo de Aplicación:** Modo Dual Híbrido (Servicio de Windows / Aplicación de Consola) compilado estrictamente en arquitectura **x64**.
- **Punto de Entrada:** `Program.cs` orquesta la ejecución. Soporta "Modo Dual": si se le envía el argumento `--console` o se corre interactivamente, se ejecuta como aplicación de consola y finaliza, implementando un bucle recursivo de `InnerException` para depuración exhaustiva. En caso contrario, se ejecuta a través de `ServiceBase.Run()` como Servicio de Windows. El proceso central reside en `ServiceMailerIntegration` (en `Service1.cs`).

**Flujo de Datos y Ejecución:**
1. Al arrancar el servicio (`OnStart`), se inicializa un temporizador (`Timer`).
2. Según el intervalo definido en `App.config`, se ejecuta el ciclo (`timer1_Elapsed`), validando primero las reglas de negocio: días de la semana y rango horario habilitados.
3. El programa consulta la tabla `"ST_TBL_MAILER"` en SAP HANA buscando registros pendientes (`"Enviado" = 'N'`).
4. **Procesamiento y Exportación:** Por cada registro pendiente, se instancia la clase `Exporter`. Se carga el archivo de Crystal Reports (`Factura ND NC de Venta con Resumen.rpt`), se envían los parámetros (`DocEntry`, `ObjType`), y lo exporta con el nombre exacto asignado dinámicamente en el campo `"FileName"`.
5. **Distribución:** Se instancia la clase `Mailer` que construye el correo tomando Destinatario (`MailTo`) limpiándolo con `NormalizarCorreo`, Asunto (`Asunto`) y Cuerpo (`Cuerpo`) de la BD. Adjunta el PDF generado y envía mediante `smtp.gmail.com` usando autenticación dinámica (admin@stgeorges.edu.ar).
6. **Actualización:** Si el flujo es exitoso, actualiza el registro marcando `"Enviado" = 'Y'` y `"Observaciones" = 'OK'`. Si falla, el bloque catch registra `"Enviado" = 'E'` y guarda el motivo en `"Observaciones"`.
7. **Trazabilidad:** Durante todo el ciclo (desde la inicialización, detección de modo Debug/Release, procesamientos parciales, hasta su fin), la clase `Logger` registra cada hito bajo un formato industrial unificado (`| YYYY-MM-DD | HH:mm:ss | : Mensaje`). Este logueo es centralizado y opera con soporte "Dual" (`Environment.UserInteractive`), imprimiendo tanto en archivos de registro dentro del directorio configurado como en la consola interactiva de forma simultánea. Todos los módulos (como `Exporter`) inyectan sus reportes hacia este Logger central para impedir registros aislados.
