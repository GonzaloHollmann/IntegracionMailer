using System;
using System.Collections.Generic;
using System.Linq;
using System.ServiceProcess;
using System.Text;
using System.Threading.Tasks;

namespace IntegracionMailer
{
    static class Program
    {
        static void Main(string[] args)
        {
            // Detectamos si es modo consola (manual) o servicio
            if (Environment.UserInteractive || args.Contains("--console"))
            {
                Console.WriteLine("===============================================");
                Console.WriteLine("Iniciando aplicación de consola IntegracionMailer");
                Console.WriteLine("===============================================");

                try
                {
                    ServiceMailerIntegration app = new ServiceMailerIntegration();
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
                Environment.Exit(0);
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
    }
}