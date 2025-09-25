using Microsoft.Data.SqlClient;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SAOC_Read_CSV.Services
{
    public class SqlRepository
    {
        private readonly string _connectionString;

        public SqlRepository(string connectionString)
        {
            _connectionString = connectionString;
        }

        // Ejecuta INSERT/UPDATE/DELETE con parámetros para seguridad y rendimiento.
        public int ExecuteNonQuery(string sql, List<SqlParameter> parameters = null)
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                connection.Open();
                // Inicia una transacción para asegurar atomicidad y mejorar la performance en lote.
                using (var transaction = connection.BeginTransaction())
                using (var command = new SqlCommand(sql, connection, transaction))
                {
                    if (parameters != null)
                    {
                        command.Parameters.AddRange(parameters.ToArray());
                    }
                    try
                    {
                        int rowsAffected = command.ExecuteNonQuery();
                        transaction.Commit();
                        return rowsAffected;
                    }
                    catch (SqlException ex)
                    {
                        transaction.Rollback();
                        // Captura el error para el reporte (Ej: Violación de PK o CHECK constraint)
                        throw new Exception($"Error de DB en sentencia: {sql}. Mensaje: {ex.Message}");
                    }
                }
            }
        }

        // Recupera todos los IDs existentes de una tabla (usado para validación FK en memoria)
        public HashSet<int> GetAllIds(string tableName, string idColumnName)
        {
            var ids = new HashSet<int>();
            string sql = $"SELECT {idColumnName} FROM {tableName};";

            using (var connection = new SqlConnection(_connectionString))
            using (var command = new SqlCommand(sql, connection))
            {
                connection.Open();
                using (var reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        ids.Add(reader.GetInt32(0));
                    }
                }
            }
            return ids;
        }

        // Ejecuta una consulta SELECT y retorna una lista de diccionarios (para la auditoría final)
        public List<Dictionary<string, object>> ExecuteQuery(string sql)
        {
            var results = new List<Dictionary<string, object>>();
            using (var connection = new SqlConnection(_connectionString))
            using (var command = new SqlCommand(sql, connection))
            {
                connection.Open();
                using (var reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        var row = new Dictionary<string, object>();
                        for (int i = 0; i < reader.FieldCount; i++)
                        {
                            row.Add(reader.GetName(i), reader.GetValue(i));
                        }
                        results.Add(row);
                    }
                }
            }
            return results;
        }
    }
}

