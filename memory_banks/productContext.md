# Contexto del Producto

**Nombre del Proyecto:** IntegracionMailer (Servicio: ServiceMailerIntegration)

**Objetivo del proyecto:** 
Es un sistema automático encargado de generar, renombrar y enviar dinámicamente Facturas de Deudores en formato PDF mediante correo electrónico, a los destinatarios correctos de la empresa.

**¿Qué problemas resuelve?**
- Elimina la necesidad de descargar manualmente el reporte desde SAP, renombrarlo a mano y enviarlo por correo.
- Automatiza la identificación de a qué socio de negocios se debe enviar (a través de la propiedad 'Enviar por mail').
- Identifica correctamente a los contactos con grupo o nota 'Factura' para dirigir la comunicación.
- Renombra de manera inteligente el archivo PDF agregando nombre del cliente, número de factura y fecha.
- Opera de manera programada (ej. de Lunes a Viernes a las 08:00 AM) permitiendo inactivación rápida por parte de IT si no se desea realizar el envío masivo en un día en particular.
- Presenta una arquitectura "Dual" que permite ejecutarse tanto como Servicio de Windows (Background) o como Aplicación de Consola, conservando un log centralizado unificado y robusto de la operación completa.
