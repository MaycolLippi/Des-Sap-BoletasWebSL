using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Lippi.BoletasWeb.Models
{
    public class InvoicesDTO
    {
        public int Docentry { get; set; }
        public string? Cardcode { get; set; }
        public string? Cardname { get; set; }
        public string? Codigo { get; set; }
        public int Cantidad { get; set; }
        public int LineNum { get; set; }
        public double DocTotal { get; set; }
        public int? EXPNSCODE { get; set; }
        public double? Grsamount { get; set; }
    }

    public class InvoiceDTODetails
    {
        public int Docentry { get; set; }
        public string Cardcode { get; set; }
        public string Cardname { get; set; }
        public int? BinAbs { get; set; }
        public string Codigo { get; set; }
        public int Quantity { get; set; }
        public int Linenum { get; set; }

    }
}
