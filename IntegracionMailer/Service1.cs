using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.Odbc;
using System.Diagnostics;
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
        private OdbcDataReader oread;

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
        private string mailsupport = ConfigurationManager.AppSettings.Get("mailsupport");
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

        public ServiceMailerIntegration()
        {
            InitializeComponent();

            // Seguridad para EventLog en modo debug/consola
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
            DateTime DTT = DateTime.Now;

            // Validar Días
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

            // Validar Horario
            if (DTT.TimeOfDay >= desde && DTT.TimeOfDay <= hasta)
            {
                RunProcess();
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

            string odbcstr = "DRIVER=" + connector +
                              ";SERVERNODE=" + server10 +
                              ";DATABASE=" + database +
                              ";databaseName=HDB" +
                              ";UID=" + userbase +
                              ";PWD=" + passbase;

            oconn = new OdbcConnection(odbcstr);

            try
            {
                oconn.Open();
                Log.Write($"Conectado a ODBC Database: {database}.");

                // === Nombre de tabla calificado con schema ===
                string tabla = "\"" + database + "\".\"ST_TBL_MAILER\"";

                string sqlscalar = "SELECT COUNT(*) FROM " + tabla + " WHERE \"Enviado\" = 'N'";
                OdbcCommand ocmdCount = new OdbcCommand(sqlscalar, oconn);
                string countg = ocmdCount.ExecuteScalar().ToString();
                long count = Convert.ToInt64(countg);

                if (count > 0)
                {
                    Log.Write($"Se encontraron {count} registros para procesar.");

                    Exporter Expo = new Exporter();
                    Expo.SetExportPath(@rptpath, @xlspath);
                    Expo.Log = Log;

                    Mailer Mail = new Mailer();
                    Mail.SetMailerPath(@xlspath);

                    string sqlreader = "SELECT \"ID\", \"DocEntry\", \"DocNum\", \"ObjType\", \"MailTo\", \"Asunto\", \"Cuerpo\", \"FileName\", \"EnvioNro\", \"CardCode\", \"CardName\" FROM " + tabla + " WHERE \"Enviado\" = 'N'";
                    OdbcCommand ocmdRead = new OdbcCommand(sqlreader, oconn);
                    oread = ocmdRead.ExecuteReader();

                    while (oread.Read())
                    {
                        MailRecord record = new MailRecord
                        {
                            ID = Convert.ToInt32(oread["ID"]),
                            DocEntry = Convert.ToInt32(oread["DocEntry"]),
                            DocNum = Convert.ToInt32(oread["DocNum"]),
                            ObjType = oread["ObjType"].ToString(),
                            MailTo = oread["MailTo"].ToString(),
                            Subject = oread["Asunto"].ToString(),
                            Body = oread["Cuerpo"].ToString(),
                            FileName = oread["FileName"].ToString(),
                            EnvioNro = oread["EnvioNro"] != DBNull.Value ? Convert.ToInt32(oread["EnvioNro"]) : 1,
                            CardCode = oread["CardCode"].ToString(),
                            CardName = oread["CardName"].ToString()
                        };

                        try
                        {
                            Expo.SetExportName(@rptname, record.FileName);
                            Expo.GeneraExport(@server10, database, userbase, passbase, record.ObjType, record.DocEntry.ToString());

                            if (Expo.RetVal != 0) throw new Exception(Expo.RetStr);

                            Mail.GeneraMailer(mailfrom, mailpass, record.MailTo, record.Subject, record.Body, record.FileName);

                            if (Mail.RetVal == 0)
                            {
                                string sqlexecut = "UPDATE " + tabla + " SET \"Enviado\" = 'Y', \"Observaciones\" = 'Enviado OK' WHERE \"ID\" = " + record.ID;
                                new OdbcCommand(sqlexecut, oconn).ExecuteNonQuery();

                                string sqlOinv = "UPDATE \"" + database + "\".\"OINV\" SET \"U_Enviado\" = 'Y' WHERE \"DocEntry\" = " + record.DocEntry;
                                new OdbcCommand(sqlOinv, oconn).ExecuteNonQuery();

                                Log.Write($"Enviando ID {record.ID} (DocEntry {record.DocEntry}), Envío Nro {record.EnvioNro}: OK.");
                            }
                            else
                            {
                                throw new Exception(Mail.RetStr);
                            }
                        }
                        catch (Exception ex)
                        {
                            string err = ex.Message.Replace("'", "''");
                            if (err.Length > 250) err = err.Substring(0, 250);
                            string sqlerr = "UPDATE " + tabla + " SET \"Enviado\" = 'E', \"Observaciones\" = '" + err + "' WHERE \"ID\" = " + record.ID;
                            new OdbcCommand(sqlerr, oconn).ExecuteNonQuery();
                            
                            Log.Write($"Enviando ID {record.ID}: ERROR - {ex.Message}");
                            
                            Exception currentEx = ex.InnerException;
                            int level = 1;
                            while (currentEx != null)
                            {
                                Log.Write($"  [Sub-Error Nivel {level}] {currentEx.Message}");
                                currentEx = currentEx.InnerException;
                                level++;
                            }

                            SendErrorAlert(record, ex.Message, Log);
                        }
                    }
                    oread.Close();
                }
                else
                {
                    Log.Write("No hay registros.");
                }
            }
            catch (Exception ex)
            {
                Log.Write($"Error crítico: {ex.Message}");
                // Relanzar la excepción para que sea capturada e iterada exhaustivamente por Program.cs
                throw;
            }
            finally
            {
                if (oconn != null && oconn.State == ConnectionState.Open) oconn.Close();
                process = false;
                
                Log.Write("Finaliza Servicio.");
                Log.DrawSeparator();
            }
        }

        private void SendErrorAlert(MailRecord record, string errorMessage, Logger Log)
        {
            try
            {
                if (string.IsNullOrEmpty(mailsupport)) return;

                using (System.Net.Mail.MailMessage omail = new System.Net.Mail.MailMessage())
                {
                    omail.From = new System.Net.Mail.MailAddress(mailfrom);
                    
                    foreach (var addr in mailsupport.Split(','))
                    {
                        if (!string.IsNullOrWhiteSpace(addr))
                        {
                            omail.To.Add(addr.Trim());
                        }
                    }

                    omail.Subject = $"ALERTA Integración Mailer: Error de Envío - ID {record.ID} - {record.CardName}";
                    
                    omail.Body = $@"Error en el procesamiento del registro:

ID de tabla: {record.ID}
DocNum de SAP: {record.DocNum}
DocEntry: {record.DocEntry}
Nombre del Cliente: {record.CardName}
Mail que falló: {record.MailTo}
Nro de Envío: {record.EnvioNro}

Mensaje de Error técnico:
{errorMessage}";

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
                Log.Write($"  [Alerta Fallida] No se pudo enviar el mail de soporte: {ex.Message}");
            }
        }
    }
}
