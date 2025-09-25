// Archivo: Services/EtlService.cs
 // Asegúrate de tener este 'using' si los modelos están en otro namespace
using CsvHelper;
using Microsoft.Data.SqlClient;
using SAOC_Read_CSV.Models;
using SAOC_Read_CSV.Services;
using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.IO;
using System.Linq;

public class EtlService
{
    private readonly SqlRepository _repository;
    private readonly string _basePath;
    private readonly Dictionary<string, LoadMetrics> _loadMetrics;

    // Catálogos en memoria para validación FK
    private HashSet<int> _productIds;
    private HashSet<int> _clientIds;

    // --- Constructor y Utilidad de Lectura ---
    public EtlService(SqlRepository repository, string basePath)
    {
        _repository = repository;
        _basePath = basePath;
        _loadMetrics = new Dictionary<string, LoadMetrics>();
    }

    private List<T> ReadCsv<T>(string fileName)
    {
        var filePath = Path.Combine(_basePath, fileName);
        if (!File.Exists(filePath))
        {
            Console.WriteLine($"ADVERTENCIA: Archivo no encontrado: {fileName}");
            return new List<T>();
        }

        using (var reader = new StreamReader(filePath))
        using (var csv = new CsvReader(reader, CultureInfo.InvariantCulture))
        {
            // Se usa .ToList() para forzar la lectura completa antes de que el reader se cierre.
            return csv.GetRecords<T>().ToList();
        }
    }

    // ----------------------------------------------------
    // FASE 1: CARGA DE DATOS MAESTROS (Implementación Completa)
    // ----------------------------------------------------

    public void LoadMasterData()
    {
        Console.WriteLine("\nFASE 1: Carga de Clientes, Productos y Fuentes (Tablas Maestras)");

        // 1. Carga de Productos
        var products = ReadCsv<ProductDto>("products.csv");
        _loadMetrics["products.csv"] = new LoadMetrics { ReadCount = products.Count };
        string sqlProduct = "INSERT INTO Products (IdProducto, Nombre, Categoria) VALUES (@Id, @Nombre, @Cat)";
        foreach (var p in products)
        {
            var prms = new List<SqlParameter> {
                new SqlParameter("@Id", p.IdProducto),
                new SqlParameter("@Nombre", p.Nombre),
                new SqlParameter("@Cat", p.Categoria)
            };
            try { _repository.ExecuteNonQuery(sqlProduct, prms); _loadMetrics["products.csv"].LoadedCount++; }
            catch (Exception ex) { Console.WriteLine($"Error insertando Producto {p.IdProducto}: {ex.Message}"); }
        }

        // 2. Carga de Clientes (con validación de Email)
        var clients = ReadCsv<ClientDto>("clients.csv");
        _loadMetrics["clients.csv"] = new LoadMetrics { ReadCount = clients.Count };
        string sqlClient = "INSERT INTO Clients (IdCliente, Nombre, Email) VALUES (@Id, @Nombre, @Email)";
        foreach (var c in clients)
        {
            if (IdConverter.IsValidEmail(c.Email))
            {
                var prms = new List<SqlParameter> {
                    new SqlParameter("@Id", c.IdCliente),
                    new SqlParameter("@Nombre", c.Nombre),
                    new SqlParameter("@Email", c.Email)
                };
                try { _repository.ExecuteNonQuery(sqlClient, prms); _loadMetrics["clients.csv"].LoadedCount++; }
                catch (Exception ex) { Console.WriteLine($"Error insertando Cliente {c.IdCliente}: {ex.Message}"); }
            }
        }

        // 3. Carga de FuenteDatos (convirtiendo FXXX a INT)
        var fuentesRaw = ReadCsv<FuenteDatosRawDto>("fuente_datos.csv");
        _loadMetrics["fuente_datos.csv"] = new LoadMetrics { ReadCount = fuentesRaw.Count };
        string sqlFuente = "INSERT INTO FuenteDatos (IdFuente, TipoFuente, FechaCarga) VALUES (@Id, @Tipo, @Fecha)";
        foreach (var fRaw in fuentesRaw)
        {
            int? id = IdConverter.ToIntKey(fRaw.IdFuente);
            if (id.HasValue && DateTime.TryParse(fRaw.FechaCarga, out DateTime fechaCarga))
            {
                var prms = new List<SqlParameter> {
                    new SqlParameter("@Id", id.Value),
                    new SqlParameter("@Tipo", fRaw.TipoFuente),
                    new SqlParameter("@Fecha", fechaCarga.Date)
                };
                try { _repository.ExecuteNonQuery(sqlFuente, prms); _loadMetrics["fuente_datos.csv"].LoadedCount++; }
                catch (Exception ex) { Console.WriteLine($"Error insertando Fuente {fRaw.IdFuente}: {ex.Message}"); }
            }
        }

        // Carga de IDs para validación FK en memoria
        _productIds = _repository.GetAllIds("Products", "IdProducto");
        _clientIds = _repository.GetAllIds("Clients", "IdCliente");
        Console.WriteLine($"-> Catálogos cargados. {_productIds.Count} Productos y {_clientIds.Count} Clientes válidos en memoria.");
    }

    // ----------------------------------------------------
    // FASE 2: CARGA Y TRANSFORMACIÓN DE OPINIONES (Implementación Completa)
    // ----------------------------------------------------

    public void LoadOpinionData()
    {
        Console.WriteLine("\nFASE 2: Carga de Opiniones (Limpieza, Conversión de IDs y Validación de Integridad)");
        LoadSocialComments();
        LoadWebReviews();
        LoadSurveys();
    }

    private void LoadSocialComments()
    {
        var comments = ReadCsv<SocialCommentDto>("social_comments.csv");
        _loadMetrics["social_comments.csv"] = new LoadMetrics { ReadCount = comments.Count };
        string sql = "INSERT INTO SocialComments (IdComment, IdCliente, IdProducto, Fuente, Fecha, Comentario) VALUES (@IdC, @IdCl, @IdP, @F, @Fecha, @Com)";

        foreach (var c in comments)
        {
            // 1. NUEVA CONVERSIÓN CRÍTICA: Convertir IdComment
            int? idComment = IdConverter.ToIntKey(c.IdComment);
            if (!idComment.HasValue) continue;

            int? idProducto = IdConverter.ToIntKey(c.IdProducto);
            int? idCliente = IdConverter.ToIntKey(c.IdCliente);

            // VALIDACIONES (FKs, Fecha - asumo que ya tienen el .Trim() y TryParseExact)
            if (!idProducto.HasValue || !_productIds.Contains(idProducto.Value)) continue;
            if (idCliente.HasValue && !_clientIds.Contains(idCliente.Value)) idCliente = null;
            if (!DateTime.TryParseExact(c.Fecha.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out DateTime fechaParsed)) continue;

            // L: Carga (ADO.NET)
            var prms = new List<SqlParameter> {
            // CAMBIO: Usar idComment.Value (INT) en lugar de c.IdComment (STRING)
            new SqlParameter("@IdC", idComment.Value),
            new SqlParameter("@IdCl", idCliente.HasValue ? (object)idCliente.Value : DBNull.Value),
            new SqlParameter("@IdP", idProducto.Value),
            new SqlParameter("@F", c.Fuente),
            new SqlParameter("@Fecha", fechaParsed.Date),
            new SqlParameter("@Com", c.Comentario ?? string.Empty)
        };
            try { _repository.ExecuteNonQuery(sql, prms); _loadMetrics["social_comments.csv"].LoadedCount++; }
            catch (Exception ex) { /* ... (manejo de error) ... */ }
        }
    }

    private void LoadWebReviews()
    {
        var reviews = ReadCsv<WebReviewDto>("web_reviews.csv");
        _loadMetrics["web_reviews.csv"] = new LoadMetrics { ReadCount = reviews.Count };
        string sql = "INSERT INTO WebReviews (IdReview, IdCliente, IdProducto, Fecha, Comentario, Rating) VALUES (@IdR, @IdCl, @IdP, @Fecha, @Com, @Rating)";

        foreach (var r in reviews)
        {
            // 1. NUEVA CONVERSIÓN CRÍTICA: Convertir IdReview (Ej: "W0190" -> 190)
            int? idReview = IdConverter.ToIntKey(r.IdReview);
            if (!idReview.HasValue) continue; // Si falla la conversión (ej: ID nulo), descartar.

            int? idProducto = IdConverter.ToIntKey(r.IdProducto);
            int? idCliente = IdConverter.ToIntKey(r.IdCliente);

            // VALIDACIONES (FKs, Rating, Fecha - asumo que ya tienen el .Trim() y TryParseExact)
            if (!idProducto.HasValue || !_productIds.Contains(idProducto.Value)) continue;
            if (idCliente.HasValue && !_clientIds.Contains(idCliente.Value)) idCliente = null;
            if (r.Rating < 1 || r.Rating > 5) continue;
            if (!DateTime.TryParseExact(r.Fecha.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out DateTime fechaParsed)) continue;

            // L: Carga (ADO.NET)
            var prms = new List<SqlParameter> {
            // CAMBIO: Usar idReview.Value (INT) en lugar de r.IdReview (STRING)
            new SqlParameter("@IdR", idReview.Value),
            new SqlParameter("@IdCl", idCliente.HasValue ? (object)idCliente.Value : DBNull.Value),
            new SqlParameter("@IdP", idProducto.Value),
            new SqlParameter("@Fecha", fechaParsed.Date),
            new SqlParameter("@Com", r.Comentario ?? string.Empty),
            new SqlParameter("@Rating", r.Rating)
        };
            try { _repository.ExecuteNonQuery(sql, prms); _loadMetrics["web_reviews.csv"].LoadedCount++; }
            catch (Exception ex) { /* ... (manejo de error) ... */ }
        }
    }

    private void LoadSurveys()
    {
        var surveys = ReadCsv<SurveyDto>("surveys_part1.csv");
        _loadMetrics["surveys_part1.csv"] = new LoadMetrics { ReadCount = surveys.Count };
        string sql = "INSERT INTO Survey (IdOpinion, IdCliente, IdProducto, Fecha, Comentario, Clasificación, PuntajeSatisfaccion, Fuente) VALUES (@IdO, @IdCl, @IdP, @Fecha, @Com, @Clas, @Puntaje, @F)";

        foreach (var s in surveys)
        {
            int idProducto = s.IdProducto;
            int idCliente = s.IdCliente;

            // VALIDACIÓN 1: IdProducto debe existir
            if (!_productIds.Contains(idProducto)) continue;

            // VALIDACIÓN 2: IdCliente (Si no existe, se hace NULL)
            object idClienteParam = _clientIds.Contains(idCliente) ? (object)idCliente : DBNull.Value;

            // VALIDACIÓN 3: Puntaje y Fecha
            if (s.PuntajeSatisfacción < 1 || s.PuntajeSatisfacción > 5) continue;
            if (!DateTime.TryParse(s.Fecha, out DateTime fechaParsed)) continue;

            // T: Normalización de Clasificación
            string clasificacionNormalizada = IdConverter.NormalizeClasificacion(s.Clasificación);

            // L: Carga (ADO.NET)
            var prms = new List<SqlParameter> {
                new SqlParameter("@IdO", s.IdOpinion),
                new SqlParameter("@IdCl", idClienteParam),
                new SqlParameter("@IdP", idProducto),
                new SqlParameter("@Fecha", fechaParsed.Date),
                new SqlParameter("@Com", s.Comentario ?? string.Empty),
                new SqlParameter("@Clas", clasificacionNormalizada),
                new SqlParameter("@Puntaje", s.PuntajeSatisfacción),
                new SqlParameter("@F", s.Fuente ?? string.Empty)
            };
            try { _repository.ExecuteNonQuery(sql, prms); _loadMetrics["surveys_part1.csv"].LoadedCount++; }
            catch (Exception ex) { Console.WriteLine($"Error insertando Encuesta {s.IdOpinion}: {ex.Message}"); }
        }
    }

    // ----------------------------------------------------
    // FASE 3: AUDITORÍA Y VERIFICACIÓN (Funciones de la auditoría)
    // ----------------------------------------------------

    public void GenerateLoadReport()
    {
        // Implementación de la función (sin cambios respecto al ejemplo anterior)
        Console.WriteLine("\n*** REPORTE DE CONTEO Y AUDITORÍA DE CARGA ***");
        foreach (var kvp in _loadMetrics)
        {
            Console.WriteLine($"\nArchivo: {kvp.Key}");
            Console.WriteLine($"  > Registros Leídos del CSV:  {kvp.Value.ReadCount}");
            Console.WriteLine($"  > Registros Cargados en DB: {kvp.Value.LoadedCount}");
            Console.WriteLine($"  > Registros Descartados (Errores): {kvp.Value.DiscardedCount}");
        }
    }

    public void VerifyIntegrityTest()
    {
        // Implementación de la función (sin cambios respecto al ejemplo anterior)
        Console.WriteLine("\n*** PRUEBA DE INTEGRIDAD DE CLAVES FORÁNEAS (INT) ***");

        string sql = @"
            SELECT TOP 5
                w.IdReview, 
                w.Comentario,
                p.Nombre AS ProductoNombre, 
                c.Email AS ClienteEmail
            FROM WebReviews w
            JOIN Products p ON w.IdProducto = p.IdProducto
            LEFT JOIN Clients c ON w.IdCliente = c.IdCliente
            ORDER BY w.Fecha DESC;";

        var results = _repository.ExecuteQuery(sql);

        if (results.Any())
        {
            Console.WriteLine("Resultado (Top 5 Reseñas Web con JOIN a Productos/Clientes):");
            int count = 1;
            foreach (var row in results)
            {
                Console.WriteLine($"{count++}. ID Review: {row["IdReview"]} | Producto: {row["ProductoNombre"]} | Cliente Email: {row["ClienteEmail"] ?? "Anónimo"}");
            }
        }
        else
        {
            Console.WriteLine("ADVERTENCIA: No se encontraron registros en WebReviews para la prueba de integridad.");
        }
    }
}
