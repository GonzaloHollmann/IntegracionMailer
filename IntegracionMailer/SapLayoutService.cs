using System;
using System.Configuration;
using System.Data;
using System.Data.Odbc;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using SAPbobsCOM;

namespace IntegracionMailer
{
    public class SapLayoutService
    {
        public static string LastResolvedDocCode { get; private set; }
        public static string LastResolvedDocName { get; private set; }
        public static string LastResolvedLayoutPath { get; private set; }
        public static string LastResolvedLayoutInfo =>
            !string.IsNullOrWhiteSpace(LastResolvedDocCode)
                ? $"'{LastResolvedDocCode}' - {LastResolvedDocName}"
                : "(No resuelto)";

        public static string GetDefaultInvoiceLayout(
            OdbcConnection oconn,
            string server,
            string database,
            string userbase,
            string passbase,
            string usersap,
            string passsap,
            string outputBasePath,
            Logger log)
        {
            if (oconn != null && oconn.State == ConnectionState.Open)
            {
                try
                {
                    string rptFromOdbc = TryGetLayoutFromOdbc(oconn, database, outputBasePath, log);
                    if (!string.IsNullOrWhiteSpace(rptFromOdbc)) return rptFromOdbc;
                }
                catch (Exception exOdbc)
                {
                    log?.Write($"Aviso: No se pudo extraer plantilla via ODBC ({exOdbc.Message}). Probando DI API...");
                }
            }

            return GetLayoutFromDiApi(server, database, userbase, passbase, usersap, passsap, outputBasePath, log);
        }

        private static string TryGetLayoutFromOdbc(OdbcConnection oconn, string database, string outputBasePath, Logger log)
        {
            log?.Write("Consultando layout predeterminado de OINV en SAP HANA via ODBC...");

            string sql = $"SELECT typ.\"DEFLT_REP\" AS \"DF_Code\", doc.\"DocName\" AS \"DF_Name\", doc.\"Template\" " +
                         $"FROM \"{database}\".\"RTYP\" typ " +
                         $"INNER JOIN \"{database}\".\"RDOC\" doc ON typ.\"DEFLT_REP\" = doc.\"DocCode\" " +
                         $"WHERE typ.\"CODE\" IN ('INV2', 'OINV') " +
                         $"ORDER BY CASE WHEN typ.\"CODE\" = 'INV2' THEN 1 ELSE 2 END";

            string docCode = null;
            string docName = null;
            byte[] rptBytes = null;

            using (OdbcCommand cmd = new OdbcCommand(sql, oconn))
            {
                using (OdbcDataReader reader = cmd.ExecuteReader())
                {
                    if (reader.Read())
                    {
                        docCode = reader["DF_Code"]?.ToString()?.Trim();
                        docName = reader["DF_Name"]?.ToString()?.Trim();
                        rptBytes = ExtractBytesFromReader(reader, "Template");
                    }
                }
            }

            if (string.IsNullOrWhiteSpace(docCode) || rptBytes == null || rptBytes.Length == 0)
            {
                string sqlFallback = $"SELECT \"DocCode\" AS \"DF_Code\", \"DocName\" AS \"DF_Name\", \"Template\" " +
                                     $"FROM \"{database}\".\"RDOC\" " +
                                     $"WHERE \"TypeCode\" = 'INV2' " +
                                     $"ORDER BY \"DocCode\"";

                using (OdbcCommand cmdFb = new OdbcCommand(sqlFallback, oconn))
                {
                    using (OdbcDataReader readerFb = cmdFb.ExecuteReader())
                    {
                        if (readerFb.Read())
                        {
                            docCode = readerFb["DF_Code"]?.ToString()?.Trim();
                            docName = readerFb["DF_Name"]?.ToString()?.Trim();
                            rptBytes = ExtractBytesFromReader(readerFb, "Template");
                        }
                    }
                }
            }

            if (string.IsNullOrWhiteSpace(docCode) || rptBytes == null || rptBytes.Length == 0) return null;

            if (rptBytes.Length > 4 && rptBytes[0] != 0xD0)
            {
                try
                {
                    string strContent = Encoding.ASCII.GetString(rptBytes);
                    byte[] decoded = Convert.FromBase64String(strContent);
                    if (decoded != null && decoded.Length > 0) rptBytes = decoded;
                }
                catch { }
            }

            string cacheDir = Path.Combine(outputBasePath ?? AppDomain.CurrentDomain.BaseDirectory, "LayoutCache");
            if (!Directory.Exists(cacheDir)) Directory.CreateDirectory(cacheDir);

            string safeDocCode = Exporter.SanitizeFileName(docCode);
            string fullRptPath = Path.GetFullPath(Path.Combine(cacheDir, $"INV2_{safeDocCode}.rpt"));
            File.WriteAllBytes(fullRptPath, rptBytes);

            LastResolvedDocCode = docCode;
            LastResolvedDocName = docName;
            LastResolvedLayoutPath = fullRptPath;

            log?.Write($"Layout predeterminado extraido exitosamente de SAP via ODBC: '{docCode}' ({docName}), {rptBytes.Length:N0} bytes -> {fullRptPath}");
            return fullRptPath;
        }

        private static byte[] ExtractBytesFromReader(OdbcDataReader reader, string columnName)
        {
            int ordinal = reader.GetOrdinal(columnName);
            if (reader.IsDBNull(ordinal)) return null;

            object val = reader.GetValue(ordinal);
            if (val is byte[] raw) return raw;

            if (val is string str)
            {
                try { return Convert.FromBase64String(str); }
                catch { return Encoding.UTF8.GetBytes(str); }
            }

            long len = reader.GetBytes(ordinal, 0, null, 0, 0);
            if (len <= 0) return null;

            byte[] buffer = new byte[len];
            reader.GetBytes(ordinal, 0, buffer, 0, (int)len);
            return buffer;
        }

        private static string GetLayoutFromDiApi(
            string server,
            string database,
            string userbase,
            string passbase,
            string usersap,
            string passsap,
            string outputBasePath,
            Logger log)
        {
            Company oCompany = null;
            Recordset oRecordset = null;

            try
            {
                log?.Write("Iniciando resolucion de layout predeterminado para OINV desde SAP B1...");

                string diServer = server ?? "";
                if (diServer.StartsWith("HDB@", StringComparison.OrdinalIgnoreCase))
                {
                    diServer = diServer.Substring(4);
                }

                string sldServer = ConfigurationManager.AppSettings.Get("sldserver");
                if (string.IsNullOrWhiteSpace(sldServer))
                {
                    string hostOnly = diServer.Contains(":") ? diServer.Split(':')[0] : diServer;
                    sldServer = $"{hostOnly}:40000";
                }

                oCompany = new Company
                {
                    DbServerType = BoDataServerTypes.dst_HANADB,
                    Server = diServer,
                    CompanyDB = database,
                    DbUserName = userbase,
                    DbPassword = passbase,
                    UserName = usersap,
                    Password = passsap,
                    SLDServer = sldServer,
                    LicenseServer = sldServer
                };

                int connRet = oCompany.Connect();
                if (connRet != 0)
                {
                    oCompany.GetLastError(out int errCode, out string errMsg);
                    throw new Exception($"Error conexion DI API SAP ({database} @ {diServer}): [{errCode}] {errMsg}");
                }

                log?.Write($"Conexion DI API establecida con base {database}.");

                oRecordset = (Recordset)oCompany.GetBusinessObject(BoObjectTypes.BoRecordset);
                string sqlQuery = "SELECT typ.\"DEFLT_REP\" AS \"DF_Code\", doc.\"DocName\" AS \"DF_Name\" " +
                                  "FROM \"RTYP\" typ " +
                                  "INNER JOIN \"RDOC\" doc ON typ.\"DEFLT_REP\" = doc.\"DocCode\" " +
                                  "WHERE typ.\"CODE\" IN ('INV2', 'OINV') " +
                                  "ORDER BY CASE WHEN typ.\"CODE\" = 'INV2' THEN 1 ELSE 2 END";
                oRecordset.DoQuery(sqlQuery);

                string docCode = null;
                string docName = null;
                if (!oRecordset.EoF)
                {
                    docCode = oRecordset.Fields.Item("DF_Code").Value?.ToString()?.Trim();
                    docName = oRecordset.Fields.Item("DF_Name").Value?.ToString()?.Trim();
                }

                if (string.IsNullOrWhiteSpace(docCode))
                {
                    log?.Write("Aviso: No se encontro layout en RTYP. Buscando en RDOC...");
                    string sqlFallback = "SELECT \"DocCode\", \"DocName\" FROM \"RDOC\" WHERE \"TypeCode\" = 'INV2' ORDER BY \"DocCode\"";
                    oRecordset.DoQuery(sqlFallback);
                    if (!oRecordset.EoF)
                    {
                        docCode = oRecordset.Fields.Item("DocCode").Value?.ToString()?.Trim();
                        docName = oRecordset.Fields.Item("DocName").Value?.ToString()?.Trim();
                    }
                }

                if (string.IsNullOrWhiteSpace(docCode))
                {
                    throw new Exception("No se encontro layout configurado para Facturas (INV2) en RDOC.");
                }

                log?.Write($"Layout predeterminado SAP: Codigo='{docCode}', Nombre='{docName}'.");

                BlobParams oBlobParams = (BlobParams)oCompany.GetCompanyService().GetDataInterface(CompanyServiceDataInterfaces.csdiBlobParams);
                oBlobParams.Table = "RDOC";
                oBlobParams.Field = "Template";
                BlobTableKeySegment oKeySegment = oBlobParams.BlobTableKeySegments.Add();
                oKeySegment.Name = "DocCode";
                oKeySegment.Value = docCode;

                Blob oBlob = oCompany.GetCompanyService().GetBlob(oBlobParams);
                string sContent = oBlob.Content;
                if (string.IsNullOrWhiteSpace(sContent))
                {
                    throw new Exception($"El layout '{docCode}' ({docName}) no tiene plantilla en SAP (RDOC.Template vacio).");
                }

                byte[] rptBytes = Convert.FromBase64String(sContent);

                string cacheDir = Path.Combine(outputBasePath ?? AppDomain.CurrentDomain.BaseDirectory, "LayoutCache");
                if (!Directory.Exists(cacheDir)) Directory.CreateDirectory(cacheDir);

                string safeDocCode = Exporter.SanitizeFileName(docCode);
                string fullRptPath = Path.GetFullPath(Path.Combine(cacheDir, $"INV2_{safeDocCode}.rpt"));
                File.WriteAllBytes(fullRptPath, rptBytes);

                LastResolvedDocCode = docCode;
                LastResolvedDocName = docName;
                LastResolvedLayoutPath = fullRptPath;

                log?.Write($"Plantilla .rpt descargada de SAP ({rptBytes.Length:N0} bytes): {fullRptPath}");

                return fullRptPath;
            }
            finally
            {
                if (oRecordset != null)
                {
                    try { Marshal.ReleaseComObject(oRecordset); } catch { }
                    oRecordset = null;
                }
                if (oCompany != null)
                {
                    try
                    {
                        if (oCompany.Connected) oCompany.Disconnect();
                        Marshal.ReleaseComObject(oCompany);
                    }
                    catch { }
                    oCompany = null;
                }
                GC.Collect();
                GC.WaitForPendingFinalizers();
            }
        }
    }
}
