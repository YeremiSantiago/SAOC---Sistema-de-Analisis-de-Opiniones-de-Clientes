using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SAOC_Read_CSV.Models
{
    public class SocialCommentDto
    {
        public string IdComment { get; set; }
        public string IdCliente { get; set; } // Ejemplo: C019 (Raw)
        public string IdProducto { get; set; } // Ejemplo: P003 (Raw)
        public string Fuente { get; set; }
        public string Fecha { get; set; }
        public string Comentario { get; set; }
    }
}
