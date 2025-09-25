using SAOC_Read_CSV.Services;
using System;
using System.IO;

// Agrega los using necesarios si los modelos y servicios están en diferentes carpetas
// Agrega los using necesarios si los modelos y servicios están en diferentes carpetas

namespace SAOC_Read_CSV
{
    public class Program
    {
        // **Configuración de la Conexión a la Base de Datos**
        private const string ConnectionString = "Server=localhost;Database=SAOC;Trusted_Connection=True;TrustServerCertificate=True;";

        // **Ruta base de los archivos CSV** (Asumiendo que están en una subcarpeta 'Data')
        private const string BasePath = @"C:\\Users\\Jeremy Santiago\\Documents\\ITLA\\5to Cuatrimestre\\Electiva I\\Proceso de ETL Lectura y procesamiento de archivo CSV\\CSVs";

        public static void Main(string[] args)
        {
            Console.Title = "Pipeline ETL - SAOC";
            Console.WriteLine("--- Iniciando Proceso ETL (C# + ADO.NET) ---");

            if (!Directory.Exists(BasePath))
            {
                Console.WriteLine($"ERROR: No se encontró el directorio de datos: {BasePath}");
                return;
            }

            try
            {
                var sqlRepository = new SqlRepository(ConnectionString);
                var etlService = new EtlService(sqlRepository, BasePath);

                // FASE 1: CARGA DE CATÁLOGOS Y TABLAS MAESTRAS (Limpieza e inserción directa)
                etlService.LoadMasterData();

                // FASE 2: CARGA Y TRANSFORMACIÓN DE OPINIONES (Limpieza, conversión de IDs y validación FK)
                etlService.LoadOpinionData();

                // FASE 3: REVISIÓN Y AUDITORÍA FINAL
                Console.WriteLine("\n==============================================");
                Console.WriteLine("FASE 3: REVISIÓN Y AUDITORÍA DE CARGA");
                Console.WriteLine("==============================================");

                // Muestra el resumen de conteos (Leídos, Cargados, Descartados)
                etlService.GenerateLoadReport();

                // Prueba la integridad de las Claves Foráneas INT
                etlService.VerifyIntegrityTest();

                Console.WriteLine("\n--- Proceso ETL Finalizado Exitosamente. ---");
            }
            catch (Exception ex)
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine($"\nERROR CRÍTICO DEL SISTEMA: {ex.Message}");
                Console.ResetColor();
            }
        }
    }
}
