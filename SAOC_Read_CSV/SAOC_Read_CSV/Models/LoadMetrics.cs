using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SAOC_Read_CSV.Models
{
    public class LoadMetrics
    {
        public int ReadCount { get; set; }
        public int LoadedCount { get; set; }
        public int DiscardedCount => ReadCount - LoadedCount;
    }
}
