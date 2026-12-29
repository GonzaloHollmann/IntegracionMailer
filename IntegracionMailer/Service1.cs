using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.Odbc;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.ServiceProcess;
using System.Timers;

namespace IntegracionMailer
{
    public class MailRecord
    {
        public int ID { get; set; }
        public int DocEntry { get; set; }
        public int DocNum { get; set; }
        public string ObjType { get; set; }
        public string MailTo { get; set; }
        public string Subject { get; set; }
        public string Body { get; set; }
        public string FileName { get; set; }
        public int EnvioNro { get; set; }
        public string CardCode { get; set; }
        public string CardName { get; set; }
    }

    public partial class ServiceMailerIntegration : ServiceBase
    {
        private OdbcConnection oconn;

        // Configuración desde App.config
        private string connector = ConfigurationManager.AppSettings.Get("connector");
        private string userbase = ConfigurationManager.AppSettings.Get("userbase");
        private string passbase = ConfigurationManager.AppSettings.Get("passbase");
        private string server10 = ConfigurationManager.AppSettings.Get("server10");
        private string database = ConfigurationManager.AppSettings.Get("database");
        private string usersap = ConfigurationManager.AppSettings.Get("usersap");
        private string passsap = ConfigurationManager.AppSettings.Get("passsap");

        private string rptpath = ConfigurationManager.AppSettings.Get("rptpath");
        private string rptname = ConfigurationManager.AppSettings.Get("rptname");
        private string logpath = ConfigurationManager.AppSettings.Get("logpath");
        private string xlspath = ConfigurationManager.AppSettings.Get("xlspath");

        private string mailfrom = ConfigurationManager.AppSettings.Get("mailfrom");
        private string mailpass = ConfigurationManager.AppSettings.Get("mailpass");
        private string mailtest = ConfigurationManager.AppSettings.Get("mailtest");
        private string mailsupport = ConfigurationManager.AppSettings.Get("mailsupport");
        private string mailsupportcliente = ConfigurationManager.AppSettings.Get("mailsupportcliente");
        private string enviarmail = ConfigurationManager.AppSettings.Get("enviarmail");
        private string frec = ConfigurationManager.AppSettings.Get("frec");

        // Días de la semana
        private string monday = ConfigurationManager.AppSettings.Get("Monday");
        private string tuesday = ConfigurationManager.AppSettings.Get("Tuesday");
        private string wednesday = ConfigurationManager.AppSettings.Get("Wednesday");
        private string thursday = ConfigurationManager.AppSettings.Get("Thursday");
        private string friday = ConfigurationManager.AppSettings.Get("Friday");
        private string saturday = ConfigurationManager.AppSettings.Get("Saturday");
        private string sunday = ConfigurationManager.AppSettings.Get("Sunday");

        private static TimeSpan desde = DateTime.Parse(ConfigurationManager.AppSettings.Get("desde")).TimeOfDay;
        private static TimeSpan hasta = DateTime.Parse(ConfigurationManager.AppSettings.Get("hasta")).TimeOfDay;

        private bool process = false;
        public bool IsTestMode { get; set; } = false;

        private bool IsTestEnvironment()
        {
            if (IsTestMode) return true;

            string baseDir = AppDomain.CurrentDomain.BaseDirectory ?? "";
            if (baseDir.IndexOf("\\TEST\\", StringComparison.OrdinalIgnoreCase) >= 0 ||
                baseDir.IndexOf("/TEST/", StringComparison.OrdinalIgnoreCase) >= 0 ||
                baseDir.EndsWith("\\TEST", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            if (!string.IsNullOrWhiteSpace(database))
            {
                string dbClean = database.Trim();
                if (string.Equals(dbClean, "SGC_QA3", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(dbClean, "SGCQA3", StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        public ServiceMailerIntegration()
        {
            InitializeComponent();

            try
            {
                if (!Environment.UserInteractive)
                {
                    if (!EventLog.SourceExists("ServiceMailerIntegration"))
                    {
                        EventLog.CreateEventSource("ServiceMailerIntegration", "Application");
                    }
                    eventLog1.Source = "ServiceMailerIntegration";
                }
            }
            catch { }
        }

        protected override void OnStart(string[] args)
        {
            timer1.Interval = Convert.ToDouble(frec);
            timer1.Enabled = true;
            timer1.Start();
        }

        protected override void OnStop()
        {
            timer1.Stop();
        }

        private void timer1_Elapsed(object sender, ElapsedEventArgs e)
        {
            try
            {
                timer1.Stop();

                DateTime DTT = DateTime.Now;

                switch (DTT.DayOfWeek.ToString())
                {
                    case "Monday": if (monday == "N") return; break;
                    case "Tuesday": if (tuesday == "N") return; break;
                    case "Wednesday": if (wednesday == "N") return; break;
                    case "Thursday": if (thursday == "N") return; break;
                    case "Friday": if (friday == "N") return; break;
                    case "Saturday": if (saturday == "N") return; break;
                    case "Sunday": if (sunday == "N") return; break;
                }

                if (DTT.TimeOfDay >= desde && DTT.TimeOfDay <= hasta)
                {
                    RunProcess();
                }
            }
            finally
            {
                timer1.Start();
            }
        }

        public void RunProcess()
        {
            if (process) return;
            process = true;

            Logger Log = new Logger();
            Log.SetLogPath(logpath);

            Log.Write("Inicializa Servicio Integración Mailer.");
            string modo = System.Diagnostics.Debugger.IsAttached ? "Debug" : "Release";
            Log.Write($"Servicio Modo: {modo}.");

            int sentOkCount = 0;
            int sentErrorCount = 0;
            List<string> processSummary = new List<string>();
            processSummary.Clear();

            try
            {
                OpenConnection(Log);

                ExecuteStoredProcedure(Log);

                List<MailRecord> records = GetPendingRecords(Log);

                if (records.Count > 0)
                {
                    ProcessPendingRecords(records, Log, ref sentOkCount, ref sentErrorCount, processSummary);
                }
                else
                {
                    Log.Write("No hay registros pendientes en la bandeja.");
                }
            }
            catch (Exception ex)
            {
                Log.Write($"Error crítico: {ex.Message}");
                SendStatusEmail("ALERTA CRÍTICA: Fallo de Conexión/Licencia - Integración Mailer",
                                $"Se ha producido un error crítico que detuvo el proceso.\n\nFecha y hora: {DateTime.Now}\nError: {ex.Message}",
                                Log, false);
            }
            finally
            {
                bool isTestEnv = IsTestEnvironment();
                bool isMailDisabled = string.Equals(enviarmail, "N", StringComparison.OrdinalIgnoreCase);

                string tagTest = isTestEnv ? "[TEST] " : "";
                string tagModo = isMailDisabled ? " [SIMULACIÓN - enviarmail=N]" : "";

                string summarySubject = $"{tagTest}RESUMEN: Integración Mailer ({sentOkCount} OK / {sentErrorCount} Errores){tagModo}";

                string layoutInfo = SapLayoutService.LastResolvedLayoutInfo;
                string layoutPath = !string.IsNullOrWhiteSpace(SapLayoutService.LastResolvedLayoutPath)
                    ? SapLayoutService.LastResolvedLayoutPath
                    : "(No resuelto)";

                string summaryBody = $"El proceso de Integración Mailer ha finalizado.\n\n" +
                                     $"Fecha y hora de finalización: {DateTime.Now}\n" +
                                     $"Base de Datos: {database} {(isTestEnv ? "(Ambiente TEST - Protección activa)" : "(PRODUCCIÓN)")}\n" +
                                     $"Mails enviados: {sentOkCount}{(isMailDisabled ? " (Simulados - sin envío a clientes)" : "")}\n" +
                                     $"Mails con error: {sentErrorCount}\n" +
                                     $"Total procesado: {sentOkCount + sentErrorCount}\n\n" +
                                     $"INFORMACIÓN DEL LAYOUT UTILIZADO:\n" +
                                     $"--------------------------------------------------\n" +
                                     $"Layout SAP: {layoutInfo}\n" +
                                     $"Archivo de plantilla: {layoutPath}\n" +
                                     $"--------------------------------------------------";

                if (isTestEnv)
                {
                    string targetTestMail = !string.IsNullOrWhiteSpace(mailtest) ? mailtest.Trim() : "";
                    if (!string.IsNullOrWhiteSpace(targetTestMail))
                    {
                        summaryBody += $"\n\n* ATENCIÓN: Ejecutado en ambiente TEST (Base: SGC_QA3). Todos los correos reales de clientes fueron interceptados y redirigidos a mailtest: {targetTestMail}.";
                    }
                    else
                    {
                        summaryBody += "\n\n* ATENCIÓN: Ejecutado en ambiente TEST (Base: SGC_QA3). No se realizaron envíos individuales (mailtest no configurado). Se generaron los PDFs y se actualizaron los estados.";
                    }
                }

                if (isMailDisabled)
                {
                    summaryBody += "\n\n* NOTA: enviarmail configurado en 'N'. No se realizaron envíos reales a los clientes de la tabla ni a mailsupportcliente.";
                }

                if (processSummary.Count > 0)
                {
                    summaryBody += "\n\nDETALLE DE ERRORES:\n--------------------------------------------------\n";
                    summaryBody += string.Join("\n--------------------------------------------------\n", processSummary);
                }

                if ((sentOkCount + sentErrorCount) > 0)
                {
                    SendStatusEmail(summarySubject, summaryBody, Log, true);
                }

                CloseConnection(Log);
                process = false;

                Log.Write("Finaliza Servicio.");
                Log.DrawSeparator();
            }
        }

        private void OpenConnection(Logger Log)
        {
            try
            {
                string odbcstr = "DRIVER=" + connector +
                                 ";SERVERNODE=" + server10 +
                                 ";DATABASE=" + database +
                                 ";databaseName=HDB" +
                                 ";UID=" + userbase +
                                 ";PWD=" + passbase;

                oconn = new OdbcConnection(odbcstr);
                oconn.Open();
                Log.Write($"Conectado a ODBC Database: {database}.");
            }
            catch (Exception ex)
            {
                Log.Write($"Error al conectar a la base de datos: {ex.Message}");
                throw;
            }
        }

        private void CloseConnection(Logger Log)
        {
            try
            {
                if (oconn != null && oconn.State == ConnectionState.Open)
                {
                    oconn.Close();
                    Log.Write("Conexión ODBC cerrada correctamente.");
                }
            }
            catch (Exception ex)
            {
                Log.Write($"Error al cerrar la conexión: {ex.Message}");
            }
        }

        public bool CheckLayoutOnly()
        {
            Logger Log = new Logger();
            Log.SetLogPath(logpath);

            bool isTestEnv = IsTestEnvironment();
            string envDesc = isTestEnv ? "TEST (QA)" : "PRODUCCIÓN";

            Console.WriteLine("==============================================================");
            Console.WriteLine("          VERIFICACIÓN DE LAYOUT - INTEGRACIÓN MAILER         ");
            Console.WriteLine("==============================================================");
            Console.WriteLine($"Fecha y hora:        {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
            Console.WriteLine($"Base de Datos:       {database} [{envDesc}]");
            Console.WriteLine($"Servidor SAP HANA:   {server10}");
            Console.WriteLine($"Tipo de Documento:   Factura de Clientes (OINV / INV2)");
            Console.WriteLine("--------------------------------------------------------------");

            Log.Write($"[CHECK LAYOUT] Iniciando verificación de layout para {database} ({envDesc})");

            try
            {
                OpenConnection(Log);

                string rptFullPath = null;
                try
                {
                    rptFullPath = SapLayoutService.GetDefaultInvoiceLayout(
                        oconn, server10, database, userbase, passbase, usersap, passsap, xlspath, Log);
                }
                catch (Exception exLayout)
                {
                    Log.Write($"[CHECK LAYOUT] Error al obtener el layout desde SAP: {exLayout.Message}");

                    string fallbackRpt = Path.Combine(rptpath ?? "", rptname ?? "");
                    if (!string.IsNullOrWhiteSpace(rptname) && File.Exists(fallbackRpt))
                    {
                        Log.Write($"[CHECK LAYOUT] Usando plantilla de respaldo local configurada: {fallbackRpt}");
                        rptFullPath = fallbackRpt;
                    }
                    else
                    {
                        throw;
                    }
                }

                long fileSizeBytes = 0;
                if (!string.IsNullOrWhiteSpace(rptFullPath) && File.Exists(rptFullPath))
                {
                    fileSizeBytes = new FileInfo(rptFullPath).Length;
                }

                string docCode = SapLayoutService.LastResolvedDocCode;
                string docName = SapLayoutService.LastResolvedDocName;

                Console.WriteLine("\n--------------------------------------------------------------");
                Console.WriteLine("              RESULTADO DE RESOLUCIÓN DE LAYOUT               ");
                Console.WriteLine("--------------------------------------------------------------");
                if (!string.IsNullOrWhiteSpace(docCode))
                {
                    Console.WriteLine($"Código Layout SAP:    {docCode}");
                    Console.WriteLine($"Nombre Layout SAP:    {docName}");
                    Console.WriteLine($"Archivo de Plantilla: {rptFullPath}");
                    Console.WriteLine($"Tamaño Plantilla:     {fileSizeBytes:N0} bytes");
                    Console.WriteLine($"Origen:               SAP Business One (RTYP / RDOC -> Template BLOB)");
                }
                else
                {
                    Console.WriteLine($"Código Layout SAP:    (No resuelto desde SAP - usando respaldo local)");
                    Console.WriteLine($"Archivo de Plantilla: {rptFullPath}");
                    Console.WriteLine($"Tamaño Plantilla:     {fileSizeBytes:N0} bytes");
                    Console.WriteLine($"Origen:               Plantilla local de contingencia (rptpath / rptname)");
                }

                Console.WriteLine("==============================================================");
                Console.WriteLine("ESTADO: VERIFICACIÓN EXITOSA");
                Console.WriteLine("La integración utilizará este layout exacto al procesar el lote.");
                Console.WriteLine("NOTA: No se ejecutó ningún procedimiento ni se envió ningún correo.");
                Console.WriteLine("==============================================================");

                Log.Write($"[CHECK LAYOUT] Verificación exitosa. Layout: '{docCode}' ({docName}) -> {rptFullPath}");
                return true;
            }
            catch (Exception ex)
            {
                Console.WriteLine("\n==============================================================");
                Console.WriteLine("ESTADO: ERROR AL VERIFICAR EL LAYOUT");
                Console.WriteLine($"Detalle: {ex.Message}");
                Console.WriteLine("==============================================================");
                Log.Write($"[CHECK LAYOUT] Error durante la verificación: {ex.Message}");
                return false;
            }
            finally
            {
                CloseConnection(Log);
            }
        }

        private void ExecuteStoredProcedure(Logger Log)
        {
            try
            {
                string sqlSp = "CALL \"" + database + "\".\"ST_SP_MAILER\"()";
                using (OdbcCommand ocmdSp = new OdbcCommand(sqlSp, oconn))
                {
                    ocmdSp.ExecuteNonQuery();
                }
                Log.Write("Procedimiento ST_SP_MAILER ejecutado correctamente.");
            }
            catch (Exception ex)
            {
                Log.Write($"Error al ejecutar el Procedure ST_SP_MAILER: {ex.Message}");
                throw;
            }
        }

        private List<MailRecord> GetPendingRecords(Logger Log)
        {
            List<MailRecord> records = new List<MailRecord>();
            string tabla = "\"" + database + "\".\"ST_TBL_MAILER\"";

            try
            {
                string sqlscalar = "SELECT COUNT(*) FROM " + tabla + " WHERE \"Enviado\" = 'N'";
                using (OdbcCommand ocmdCount = new OdbcCommand(sqlscalar, oconn))
                {
                    long count = Convert.ToInt64(ocmdCount.ExecuteScalar());
                    if (count > 0)
                    {
                        Log.Write($"Se encontraron {count} registros para procesar.");
                        string sqlreader = "SELECT \"ID\", \"DocEntry\", \"DocNum\", \"ObjType\", \"MailTo\", \"Asunto\", \"Cuerpo\", \"FileName\", \"EnvioNro\", \"CardCode\", \"CardName\" FROM " + tabla + " WHERE \"Enviado\" = 'N'";

                        using (OdbcCommand ocmdRead = new OdbcCommand(sqlreader, oconn))
                        {
                            using (OdbcDataReader oread = ocmdRead.ExecuteReader())
                            {
                                while (oread.Read())
                                {
                                    records.Add(new MailRecord
                                    {
                                        ID = Convert.ToInt32(oread["ID"]),
                                        DocEntry = Convert.ToInt32(oread["DocEntry"]),
                                        DocNum = Convert.ToInt32(oread["DocNum"]),
                                        ObjType = oread["ObjType"].ToString(),
                                        MailTo = oread["MailTo"].ToString(),
                                        Subject = oread["Asunto"].ToString(),
                                        Body = oread["Cuerpo"] != DBNull.Value ? oread["Cuerpo"].ToString() : "",
                                        FileName = oread["FileName"].ToString(),
                                        EnvioNro = oread["EnvioNro"] != DBNull.Value ? Convert.ToInt32(oread["EnvioNro"]) : 1,
                                        CardCode = oread["CardCode"].ToString(),
                                        CardName = oread["CardName"].ToString()
                                    });
                                }
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Log.Write($"Error al obtener los registros pendientes: {ex.Message}");
                throw;
            }

            return records;
        }

        private void ProcessPendingRecords(List<MailRecord> records, Logger Log, ref int sentOkCount, ref int sentErrorCount, List<string> processSummary)
        {
            Exporter Expo = new Exporter();
            try { Expo.Log = Log; } catch { }

            // 1. Obtener dinámicamente desde SAP el layout predeterminado vigente para OINV (INV2)
            string rptFullPath = null;
            try
            {
                rptFullPath = SapLayoutService.GetDefaultInvoiceLayout(
                    oconn, server10, database, userbase, passbase, usersap, passsap, xlspath, Log);
            }
            catch (Exception exLayout)
            {
                Log.Write($"Error al obtener el layout predeterminado desde SAP B1: {exLayout.Message}");

                // Respaldo de contingencia: si existe una plantilla física local en rptpath / rptname, se utiliza como fallback
                string fallbackRpt = System.IO.Path.Combine(rptpath ?? "", rptname ?? "");
                if (!string.IsNullOrWhiteSpace(rptname) && System.IO.File.Exists(fallbackRpt))
                {
                    Log.Write($"Se utilizará la plantilla de respaldo local configurada: {fallbackRpt}");
                    rptFullPath = fallbackRpt;
                }
                else
                {
                    throw;
                }
            }

            Expo.SetLayoutFullPath(rptFullPath);
            Expo.SetExportPdfPath(@xlspath);

            Mailer Mail = new Mailer();
            Mail.SetMailerPath(@xlspath);

            bool isTest = IsTestEnvironment();
            string targetTestMail = !string.IsNullOrWhiteSpace(mailtest) ? mailtest.Trim() : "";

            if (isTest)
            {
                Log.Write(">>> ATENCIÓN: AMBIENTE TEST DETECTADO (Base: SGC_QA3 o ejecución TEST).");
                if (!string.IsNullOrWhiteSpace(targetTestMail))
                {
                    Log.Write($">>> PROTECCIÓN ANTI-ENVÍO ACTIVA: Todos los correos reales de clientes serán interceptados y redirigidos a mailtest: '{targetTestMail}'.");
                }
                else
                {
                    Log.Write(">>> PROTECCIÓN ANTI-ENVÍO ACTIVA: mailtest no configurado. Se generarán los PDFs y se simulará el envío sin emitir correos individuales a nadie.");
                }
            }

            foreach (var record in records)
            {
                try
                {
                    // Sanitizar el nombre de archivo para evitar caracteres inválidos (barras, dos puntos, etc.)
                    record.FileName = Exporter.SanitizeFileName(record.FileName);
                    if (!record.FileName.ToLower().EndsWith(".pdf")) record.FileName += ".pdf";

                    Expo.SetExportFileName(record.FileName);
                    Expo.GeneraExport(@server10, database, userbase, passbase, record.ObjType, record.DocEntry.ToString());

                    if (Expo.RetVal != 0) throw new Exception("Error Crystal: " + Expo.RetStr);

                    // Blindaje de seguridad en ambiente TEST:
                    // Si estamos en base test o modo test, el mail real del cliente NUNCA debe ser tenido en cuenta para el envío.
                    string mailOriginal = record.MailTo;
                    if (isTest)
                    {
                        if (!string.IsNullOrWhiteSpace(targetTestMail))
                        {
                            record.MailTo = targetTestMail;
                            if (!string.IsNullOrWhiteSpace(mailOriginal))
                            {
                                Log.Write($"[PROTECCIÓN TEST] ID {record.ID} ({record.CardName}): Correo real de cliente '{mailOriginal}' omitido. Redirigido a mailtest: '{targetTestMail}'.");
                            }

                            if (!record.Subject.StartsWith("[TEST", StringComparison.OrdinalIgnoreCase))
                            {
                                record.Subject = $"[TEST / SIMULACIÓN] {record.Subject}";
                            }

                            record.Body = $"*** MENSAJE DE SIMULACIÓN / TEST (Base: {database}) ***\n" +
                                          $"Destinatario original en SAP: {mailOriginal} | Cliente: [{record.CardCode}] {record.CardName}\n" +
                                          $"Este mensaje fue generado en pruebas internas y redirigido a mailtest: {targetTestMail}.\n" +
                                          $"----------------------------------------------------------------------\n\n" +
                                          record.Body;
                        }
                        else
                        {
                            if (!string.IsNullOrWhiteSpace(mailOriginal))
                            {
                                Log.Write($"[PROTECCIÓN TEST] ID {record.ID} ({record.CardName}): Correo real de cliente '{mailOriginal}' omitido. mailtest no configurado (envío individual omitido).");
                            }
                        }
                    }

                    bool isMailDisabled = string.Equals(enviarmail, "N", StringComparison.OrdinalIgnoreCase);
                    bool shouldSkipIndividualSend = isMailDisabled || (isTest && string.IsNullOrWhiteSpace(targetTestMail));

                    if (shouldSkipIndividualSend)
                    {
                        UpdateRecordStatus(record, true, "Enviado OK", Log);
                        string motivoSimulacion = isMailDisabled ? "enviarmail=N" : "TEST sin mailtest configurado";
                        Log.Write($"Enviando ID {record.ID} (DocEntry {record.DocEntry}), Envío Nro {record.EnvioNro}: OK (Simulado, {motivoSimulacion}).");
                        sentOkCount++;
                    }
                    else
                    {
                        Mail.GeneraMailer(mailfrom, mailpass, record.MailTo, record.Subject, record.Body, record.FileName);

                        if (Mail.RetVal == 0)
                        {
                            UpdateRecordStatus(record, true, "Enviado OK", Log);
                            string tagDestLog = isTest ? $" [TEST -> {targetTestMail}]" : "";
                            Log.Write($"Enviando ID {record.ID} (DocEntry {record.DocEntry}), Envío Nro {record.EnvioNro}: OK{tagDestLog}.");
                            sentOkCount++;
                        }
                        else
                        {
                            throw new Exception("Error SMTP: " + Mail.RetStr);
                        }
                    }
                }
                catch (Exception ex)
                {
                    sentErrorCount++;
                    string err = ex.Message.Replace("'", "''");
                    if (err.Length > 250) err = err.Substring(0, 250);

                    UpdateRecordStatus(record, false, err, Log);
                    Log.Write($"Enviando ID {record.ID}: ERROR - {ex.Message}");

                    string errorDetail = $@"ID de tabla: {record.ID}
DocNum de SAP: {record.DocNum}
DocEntry: {record.DocEntry}
Nombre del Cliente: {record.CardName}
Mail que falló: {record.MailTo}
Nro de Envío: {record.EnvioNro}

Mensaje de Error técnico:
{ex.Message}";

                    processSummary.Add(errorDetail);
                }
            }
        }

        private void UpdateRecordStatus(MailRecord record, bool isSuccess, string message, Logger Log)
        {
            try
            {
                string tabla = "\"" + database + "\".\"ST_TBL_MAILER\"";
                string estado = isSuccess ? "Y" : "E";

                string sqlexecut = $"UPDATE {tabla} SET \"Enviado\" = '{estado}', \"Observaciones\" = '{message}' WHERE \"ID\" = {record.ID}";
                using (OdbcCommand ocmd = new OdbcCommand(sqlexecut, oconn))
                {
                    ocmd.ExecuteNonQuery();
                }

                if (isSuccess)
                {
                    string pdfPath = System.IO.Path.Combine(xlspath, record.FileName).Replace("'", "''");
                    string sqlOinv = $"UPDATE \"{database}\".\"OINV\" SET \"U_Enviado\" = 'Y', \"U_PDFPath\" = '{pdfPath}' WHERE \"DocEntry\" = {record.DocEntry}";
                    using (OdbcCommand ocmdOinv = new OdbcCommand(sqlOinv, oconn))
                    {
                        ocmdOinv.ExecuteNonQuery();
                    }
                }
            }
            catch (Exception ex)
            {
                Log.Write($"Error al actualizar estado en BD (ID {record.ID}): {ex.Message}");
            }
        }

        private void SendStatusEmail(string subject, string body, Logger Log, bool includeClient = false)
        {
            try
            {
                bool isMailDisabled = string.Equals(enviarmail, "N", StringComparison.OrdinalIgnoreCase);
                bool effectiveIncludeClient = includeClient && !isMailDisabled;

                if (string.IsNullOrEmpty(mailsupport) && (!effectiveIncludeClient || string.IsNullOrEmpty(mailsupportcliente))) return;

                using (System.Net.Mail.MailMessage omail = new System.Net.Mail.MailMessage())
                {
                    omail.From = new System.Net.Mail.MailAddress(mailfrom);

                    // mailsupport SIEMPRE recibe el correo de estado/resumen (tanto con 'Y' como con 'N')
                    if (!string.IsNullOrEmpty(mailsupport))
                    {
                        foreach (var addr in mailsupport.Split(','))
                        {
                            if (!string.IsNullOrWhiteSpace(addr))
                            {
                                omail.To.Add(addr.Trim());
                            }
                        }
                    }

                    // mailsupportcliente SOLO recibe si includeClient == true Y enviarmail != "N"
                    if (effectiveIncludeClient && !string.IsNullOrEmpty(mailsupportcliente))
                    {
                        foreach (var addr in mailsupportcliente.Split(','))
                        {
                            if (!string.IsNullOrWhiteSpace(addr))
                            {
                                if (!omail.To.Any(a => a.Address.Equals(addr.Trim(), StringComparison.OrdinalIgnoreCase)))
                                {
                                    omail.To.Add(addr.Trim());
                                }
                            }
                        }
                    }

                    if (omail.To.Count == 0) return;

                    omail.Subject = subject;
                    omail.Body = body;

                    using (System.Net.Mail.SmtpClient smtpclie = new System.Net.Mail.SmtpClient("smtp.gmail.com"))
                    {
                        smtpclie.EnableSsl = true;
                        smtpclie.UseDefaultCredentials = false;
                        smtpclie.Port = 587;
                        smtpclie.Credentials = new System.Net.NetworkCredential(mailfrom, mailpass);
                        smtpclie.Timeout = 360000;

                        smtpclie.Send(omail);
                    }
                }
            }
            catch (Exception ex)
            {
                Log.Write($"  [Status Mail Fallido] No se pudo enviar el mail de estado: {ex.Message}");
            }
        }
    }
}
