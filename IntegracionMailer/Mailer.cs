using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Net.Mail;

namespace IntegracionMailer
{  
    class Mailer
    {
        // *** Atributos
        public int RetVal;
        public string RetStr;

        // *** Propiedades
        private string Origen { get; set; }
        private string Destino { get; set; }
        private string Pass { get; set; }
        private string Subject { get; set; }
        private string Body { get; set; }
        private string PDFPath { get; set; }

        // *** Constructor
        public Mailer()
        {
            RetVal = -1;
            RetStr = "";
        }

        // *** Métodos
        public void SetMailerPath(string path)
        {
            PDFPath = path;
        }
        
        public string NormalizarCorreo(string email)
        {
            if (string.IsNullOrEmpty(email)) return email;
            string normalized = email.ToLower().Trim();
            normalized = normalized.Replace("á", "a")
                                   .Replace("é", "e")
                                   .Replace("í", "i")
                                   .Replace("ó", "o")
                                   .Replace("ú", "u")
                                   .Replace("ñ", "n");
            // Remove any space
            normalized = normalized.Replace(" ", "");
            return normalized;
        }

        public void GeneraMailer(string mailfrom, string mailpass, string mailto, string subject, string body, string pdfFile)
        {
            RetVal = -1;
            RetStr = "";

            Origen = mailfrom;
            Pass = mailpass;
            Destino = NormalizarCorreo(mailto);
            Subject = subject;
            Body = body;

            MailMessage omail = new MailMessage();

            omail.From = new MailAddress(Origen);
            
            if (Destino.Contains(";"))
            {
                foreach(var addr in Destino.Split(';'))
                {
                    if(!string.IsNullOrWhiteSpace(addr)) omail.To.Add(addr.Trim());
                }
            }
            else if (Destino.Contains(","))
            {
                foreach(var addr in Destino.Split(','))
                {
                    if(!string.IsNullOrWhiteSpace(addr)) omail.To.Add(addr.Trim());
                }
            }
            else
            {
                if(!string.IsNullOrWhiteSpace(Destino)) omail.To.Add(Destino);
            }

            omail.Subject = Subject;

            if (!string.IsNullOrEmpty(Body))
            {
                string treatedBody = Body;
                if (omail.IsBodyHtml)
                {
                    treatedBody = treatedBody.Replace(Environment.NewLine, "<br />").Replace("\n", "<br />");
                }
                else
                {
                    // Aseguramos que los saltos de línea sean respetados en clientes de correo (Texto Plano)
                    treatedBody = treatedBody.Replace("\r\n", "\n").Replace("\r", "\n").Replace("\n", Environment.NewLine);
                }
                omail.Body = treatedBody;
            }
            else
            {
                omail.Body = "";
            }
            
            // *** Adjunta PDF
            string safePdfFile = Exporter.SanitizeFileName(pdfFile);
            if (!safePdfFile.ToLower().EndsWith(".pdf")) safePdfFile += ".pdf";
            string fullPdfPath = Path.Combine(PDFPath, safePdfFile);

            omail.Attachments.Add(new Attachment(fullPdfPath));

            // *** Correo Gmail
            SmtpClient smtpclie = new SmtpClient("smtp.gmail.com");
            smtpclie.EnableSsl = true;
            smtpclie.UseDefaultCredentials = false; 
            smtpclie.Host = "smtp.gmail.com";
            smtpclie.Port = 587;
            smtpclie.Credentials = new System.Net.NetworkCredential(Origen, Pass);
            smtpclie.Timeout = 360000;

            try
            {
                smtpclie.Send(omail);
                RetVal = 0;
                RetStr = "Envió de Mail Exitoso!";

            }
            catch (Exception exc)
            {
                RetVal = 1;
                RetStr = "Error en Envió de Mail: " + exc.Message;
            }

            omail.Dispose();
            smtpclie.Dispose();

        }
    }
}
