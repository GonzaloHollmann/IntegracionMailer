using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace IntegracionMailer
{
    public class Logger
    {
        // *** Propiedades
        private string FilePath { get; set; }
        private string FileName { get; set; }
        private string DayShort { get; set; }
        private string DayWeek { get; set; }

        private readonly string FormatD = DateTime.Now.ToString("yyyy-MM-dd");
        private readonly string FormatH = DateTime.Now.ToString("HH-mm-ss");
        private readonly string FormatJ = DateTime.Now.ToString("HH:mm:ss");

        // *** Constructor
        public Logger()
        {
            this.SetLogName();
        }

        // *** Métodos
        public void SetLogPath(string LogPath)
        {
            FilePath = LogPath;
        }

        private void SetLogName()
        {
            FileName = "Log" + "_" + FormatD + "_" + FormatH + ".log";
        }

        public string GetDayShort()
        {
            string aa = FormatD.Substring(0, 4);
            string mm = FormatD.Substring(5, 2);
            string dd = FormatD.Substring(8, 2);
            DayShort = dd + "-" + mm + "-" + aa;

            return DayShort;
        }

        public string GetDayWeek()
        {
            DayOfWeek ListDayWeek = DateTime.Now.DayOfWeek;
            DayWeek = String.Format(CultureInfo.GetCultureInfo("es-ES").DateTimeFormat
                                               .GetDayName(ListDayWeek)
                                               .ToUpper());
            return DayWeek;
        }

        public void Write(string Text)
        {
            string FormatE = DateTime.Now.ToString("yyyy-MM-dd");
            string FormatJ = DateTime.Now.ToString("HH:mm:ss");

            if (!string.IsNullOrEmpty(FilePath) && !Directory.Exists(FilePath))
            {
                Directory.CreateDirectory(FilePath);
            }

            string logText = $"| {FormatE} | {FormatJ} | : {Text}";

            using (StreamWriter outputFile = new StreamWriter(Path.Combine(FilePath, FileName), true))
            {
                outputFile.WriteLine(logText);
            }

            if (Environment.UserInteractive)
            {
                Console.WriteLine(logText);
            }
        }

        public void DrawSeparator()
        {
            if (!string.IsNullOrEmpty(FilePath) && !Directory.Exists(FilePath))
            {
                Directory.CreateDirectory(FilePath);
            }

            string sep = "-------------------------------------------------------------------------------------";

            using (StreamWriter outputFile = new StreamWriter(Path.Combine(FilePath, FileName), true))
            {
                outputFile.WriteLine(sep);
            }

            if (Environment.UserInteractive)
            {
                Console.WriteLine(sep);
            }
        }
    }


}
