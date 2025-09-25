using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SAOC_Read_CSV.Models
{
    public class WebReviewDto
    {
        public string IdReview { get; set; }
        public string IdCliente { get; set; } // Ejemplo: C007 (Raw)
        public string IdProducto { get; set; } // Ejemplo: P016 (Raw)
        public string Fecha { get; set; }
        public string Comentario { get; set; }
        public int Rating { get; set; }
    }
}
