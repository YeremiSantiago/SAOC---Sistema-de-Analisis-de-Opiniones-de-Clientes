using CsvHelper.Configuration.Attributes;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SAOC_Read_CSV.Models
{
    public class SurveyDto
    {
        public int IdOpinion { get; set; }
        public int IdCliente { get; set; } // Ya es INT
        public int IdProducto { get; set; } // Ya es INT
        public string Fecha { get; set; }
        public string Comentario { get; set; }
        [Name("Clasificación")]
        public string Clasificación { get; set; }
        [Name("PuntajeSatisfacción")]
        public int PuntajeSatisfacción { get; set; }
        public string Fuente { get; set; }
    }
}
