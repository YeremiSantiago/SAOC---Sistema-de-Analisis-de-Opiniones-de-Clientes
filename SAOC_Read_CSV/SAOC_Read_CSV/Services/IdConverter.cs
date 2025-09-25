using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace SAOC_Read_CSV.Services
{
    public static class IdConverter
    {
        // Regex estática para validación de formato de Email
        private static readonly Regex EmailRegex = new Regex(@"^[^@\s]+@[^@\s]+\.[^@\s]+$", RegexOptions.Compiled);

        /// <summary>
        /// Convierte un ID alfanumérico (ej: P016, C007) a su valor INT.
        /// Retorna null si es nulo, vacío o si la parte numérica no es válida.
        /// </summary>
        public static int? ToIntKey(string rawId)
        {
            if (string.IsNullOrEmpty(rawId)) return null;

            // 1. Eliminar el prefijo alfabético ('P', 'C', 'T', 'F', etc.)
            string numericPart = Regex.Replace(rawId, @"^[A-Za-z]", "");

            // 2. Intentar parsear el resto como entero
            if (int.TryParse(numericPart, out int result))
            {
                return result;
            }
            return null;
        }

        /// <summary>
        /// Valida el formato de una dirección de correo electrónico usando Regex.
        /// </summary>
        public static bool IsValidEmail(string email)
        {
            if (string.IsNullOrWhiteSpace(email)) return false;
            return EmailRegex.IsMatch(email);
        }

        /// <summary>
        /// Normaliza la clasificación de las opiniones (ej: 'positiva' -> 'Positiva').
        /// </summary>
        public static string NormalizeClasificacion(string clasificacion)
        {
            if (string.IsNullOrWhiteSpace(clasificacion)) return "Desconocida";
            string normalized = clasificacion.Trim().ToLower();

            if (normalized.Contains("positiva")) return "Positiva";
            if (normalized.Contains("negativa")) return "Negativa";
            if (normalized.Contains("neutra") || normalized.Contains("regular")) return "Neutra";

            return clasificacion.Trim();
        }
    }
}
