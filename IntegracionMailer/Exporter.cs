using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using CrystalDecisions.CrystalReports.Engine;
using CrystalDecisions.Shared;
using System.IO;

namespace IntegracionMailer
{
    public class Exporter
    {
        // *** Atributos
        public int RetVal;
        public string RetStr;

        // *** Propiedades
        public Logger Log { get; set; }
        public string RptFullPath { get; set; }
        private string ExportPath { get; set; }
        private string CrystalPath { get; set; }
        private string CrystalName { get; set; }
        private string ExportName { get; set; }

        // *** Configuración de Rutas
        public static string SanitizeFileName(string fileName)
        {
            if (string.IsNullOrWhiteSpace(fileName)) return fileName;

            char[] invalidChars = Path.GetInvalidFileNameChars();
            foreach (char c in invalidChars)
            {
                fileName = fileName.Replace(c, '_');
            }
            return fileName.Trim();
        }

        public void SetLayoutFullPath(string fullPath) { RptFullPath = fullPath; }
        public void SetExportPdfPath(string pdfPath) { ExportPath = pdfPath; }
        public void SetExportFileName(string fileName) { ExportName = SanitizeFileName(fileName); }
        public void SetExportPath(string RPTPath, string PDFPath) { CrystalPath = RPTPath; ExportPath = PDFPath; }
        public void SetExportName(string RPTName, string FileName) { ExportName = SanitizeFileName(FileName); CrystalName = RPTName; }

        public void GeneraExport(string server, string basedatos, string userbase, string passbase, string objtype, string docentry)
        {
            RetVal = -1;
            RetStr = "";

            ReportDocument cryRpt = new ReportDocument();

            try
            {
                // Preparar rutas sanitizadas
                string safeExportName = SanitizeFileName(ExportName);
                if (!safeExportName.ToLower().EndsWith(".pdf")) safeExportName += ".pdf";

                string rpt = !string.IsNullOrWhiteSpace(RptFullPath)
                    ? RptFullPath
                    : Path.Combine(CrystalPath ?? "", CrystalName ?? "");

                if (!File.Exists(rpt))
                {
                    throw new FileNotFoundException($"No se encontro la plantilla Crystal Reports en: {rpt}");
                }

                string pdfname = Path.Combine(ExportPath, safeExportName);

                // Asegurar carpeta de salida
                string folder = Path.GetDirectoryName(pdfname);
                if (!Directory.Exists(folder)) Directory.CreateDirectory(folder);

                // 1. Cargar Reporte
                cryRpt.Load(rpt);

                // 2. Parámetros (Clave para HANA: Antes de la conexión)
                cryRpt.SetParameterValue("DocKey@", Convert.ToInt32(docentry));
                cryRpt.SetParameterValue("ObjectId@", objtype);

                // 3. Conexión (Estrategia Automaton/HDB@)
                string serverHana = server.Contains("@") ? server : "HDB@" + server;
                ConnectionInfo crConnectioninfo = new ConnectionInfo();
                crConnectioninfo.ServerName = serverHana;
                crConnectioninfo.UserID = userbase;
                crConnectioninfo.Password = passbase;
                crConnectioninfo.DatabaseName = basedatos;

                // 4. Aplicar a Reporte Principal
                foreach (Table table in cryRpt.Database.Tables)
                {
                    TableLogOnInfo tli = table.LogOnInfo;
                    tli.ConnectionInfo = crConnectioninfo;
                    table.ApplyLogOnInfo(tli);
                }

                // 5. Aplicar a Subreportes
                foreach (ReportDocument sub in cryRpt.Subreports)
                {
                    foreach (Table subTable in sub.Database.Tables)
                    {
                        TableLogOnInfo tliSub = subTable.LogOnInfo;
                        tliSub.ConnectionInfo = crConnectioninfo;
                        subTable.ApplyLogOnInfo(tliSub);
                    }
                }

                // 6. Refuerzo de sesión
                cryRpt.SetDatabaseLogon(userbase, passbase, serverHana, basedatos);

                // 7. Exportar
                cryRpt.ExportToDisk(ExportFormatType.PortableDocFormat, pdfname);

                RetVal = 0;
                RetStr = "OK";
            }
            catch (Exception exc)
            {
                RetVal = 1;
                RetStr = exc.Message;

                // Solo logueamos si hay un error real
                if (Log != null)
                {
                    Log.Write($"Error exportando DocEntry {docentry}: {exc.Message}");
                    if (exc.InnerException != null) Log.Write($"Inner Exception: {exc.InnerException.Message}");
                }
            }
            finally
            {
                if (cryRpt != null)
                {
                    cryRpt.Close();
                    cryRpt.Dispose();
                }
            }
        }
    }
}