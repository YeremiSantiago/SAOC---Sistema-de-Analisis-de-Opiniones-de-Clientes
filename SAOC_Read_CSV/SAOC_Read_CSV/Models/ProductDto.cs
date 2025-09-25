using CsvHelper.Configuration.Attributes;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SAOC_Read_CSV.Models
{
    public class ProductDto
    {
        public int IdProducto { get; set; }
        public string Nombre { get; set; }
        [Name("Categoría")]
        public string Categoria { get; set; }
    }
}
