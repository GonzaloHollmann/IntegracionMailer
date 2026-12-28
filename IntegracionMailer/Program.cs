using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Security.AccessControl;
using System.Security.Principal;
using System.ServiceProcess;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace IntegracionMailer
{
    static class Program
    {
        private const string MutexId = @"Global\IntegracionMailer_SingleInstance_Mutex";

        static void Main(string[] args)
        {
            bool hasHandle = false;
            Mutex mutex = null;

            try
            {
                try
                {
                    // Configuramos MutexSecurity para permitir que el mutex sea compartido
                    // entre diferentes sesiones y cuentas de usuario (Servicio vs Consola)
                    MutexSecurity mutexSecurity = new MutexSecurity();
                    SecurityIdentifier sid = new SecurityIdentifier(WellKnownSidType.WorldSid, null);
                    mutexSecurity.AddAccessRule(new MutexAccessRule(sid, MutexRights.FullControl, AccessControlType.Allow));

                    mutex = new Mutex(false, MutexId, out _, mutexSecurity);
                }
                catch (UnauthorizedAccessException)
                {
                    // Si el mutex ya existe con permisos restringidos, otra instancia lo tiene tomado
                    hasHandle = false;
                }

                if (mutex != null)
                {
                    try
                    {
                        hasHandle = mutex.WaitOne(0, false);
                    }
                    catch (AbandonedMutexException)
                    {
                        // Si la instancia previa finalizó de forma anómala, tomamos posesión
                        hasHandle = true;
                    }
                }

                if (!hasHandle)
                {
                    string mensajeBloqueo = "Ya existe una instancia de IntegracionMailer en ejecucion. Finalizando proceso nuevo.";
                    if (Environment.UserInteractive || args.Contains("--console"))
                    {
                        Console.WriteLine(mensajeBloqueo);
                    }
                    else
                    {
                        try
                        {
                            EventLog.WriteEntry("ServiceMailerIntegration", mensajeBloqueo, EventLogEntryType.Warning);
                        }
                        catch { }
                    }
                    return;
                }

                // Detectamos si es modo consola (manual) o servicio
                if (Environment.UserInteractive || args.Contains("--console"))
                {
                    Console.WriteLine("===============================================");
                    Console.WriteLine("Iniciando aplicación de consola IntegracionMailer");
                    Console.WriteLine("===============================================");

                    try
                    {
                        bool isTest = args != null && args.Any(a => a.Equals("--test", StringComparison.OrdinalIgnoreCase) || a.Equals("-test", StringComparison.OrdinalIgnoreCase));
                        ServiceMailerIntegration app = new ServiceMailerIntegration();
                        if (isTest) app.IsTestMode = true;
                        app.RunProcess(); // Aquí es donde se ejecuta tu lógica

                        Console.WriteLine("\n-----------------------------------------------");
                        Console.WriteLine("Proceso finalizado correctamente.");
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine("\n--- ERROR CRÍTICO DETECTADO ---");
                        
                        Exception currentEx = ex;
                        int level = 1;
                        while (currentEx != null)
                        {
                            Console.WriteLine($"\n[Nivel {level}] Mensaje: " + currentEx.Message);
                            Console.WriteLine($"[Nivel {level}] StackTrace:\n" + currentEx.StackTrace);
                            currentEx = currentEx.InnerException;
                            level++;
                        }
                    }

                    Console.WriteLine("\nPresione cualquier tecla para salir...");
                    Console.ReadLine();
                }
                else
                {
                    ServiceBase[] ServicesToRun;
                    ServicesToRun = new ServiceBase[]
                    {
                        new ServiceMailerIntegration()
                    };
                    ServiceBase.Run(ServicesToRun);
                }
            }
            finally
            {
                if (hasHandle && mutex != null)
                {
                    try
                    {
                        mutex.ReleaseMutex();
                    }
                    catch { }
                }

                if (mutex != null)
                {
                    mutex.Dispose();
                }
            }
        }
    }
}