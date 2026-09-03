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
6. **Actualización:** Si el flujo es exitoso, el sistema actualiza de manera bidireccional: primero en la tabla intermedia marcando `"Enviado" = 'Y'` y `"Observaciones" = 'Enviado OK'`, y acto seguido se ejecuta una actualización directa a la tabla `"OINV"` de SAP HANA mediante la cláusula `UPDATE` seteando los campos de usuario `"U_Enviado" = 'Y'` y `"U_PDFPath"` con la ruta física completa del PDF generado. Si el envío o exportación falla, el bloque catch registra el error seteando `"Enviado" = 'E'` y guardando el motivo de la excepción en `"Observaciones"`, pero se abstiene de tocar la tabla `OINV` dejando la factura en `'N'` para el re-intento.
7. **Trazabilidad y Notificaciones:**
   - Además del campo `EnvioNro` que rastrea re-envíos controlados por el usuario desde SAP, la clase `Logger` registra cada hito bajo un formato unificado en un archivo diario de texto (`Log_YYYY_MM_DD.txt`). Este logueo opera con soporte "Dual", imprimiendo en el archivo configurado y en consola a la vez.
   - El ciclo de vida del servicio envía notificaciones de estado por correo electrónico administrativo: genera alertas inmediatas ante fallos críticos (como problemas de conexión o ejecución de SP) y envía un resumen de envíos solo si la cuota de éxito/error fue mayor a cero, mitigando el spam de notificaciones por inicios de ciclo vacíos.
