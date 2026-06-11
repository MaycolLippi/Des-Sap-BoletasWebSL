using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Lippi.BoletasWeb.Models
{
    public class Invoices
    {
        public string? CardCode { get; set; }
        public string? DocDate { get; set; }
        public string? DocDueDate { get; set; }
        public string? TaxDate { get; set; }
        public string? NumAtCard { get; set; }
        public string? DocumentSubType { get; set; }
        public string? U_Doc_Origen { get; set; }
        public string? Series { get; set; }
        public string? U_Bes_TipoDoc { get; set; }
        public double? DocTotal { get; set; }
        public string? FederalTaxID { get; set; }
        public string? FolioNumber { get; set; }
        public int? FolioPrefixString { get; set; }
        public string? U_imprime { get; set; }
        public List<InvoicesLines>? DocumentLines { get; set; }
        public List<Invoicesadditionalexpenses>? DocumentAdditionalExpenses { get; set; }

    }

    public class InvoicesLines
    {
        public int? BaseDocType { get; set; }
        public int? BaseDocEntry { get; set; }
        public int? BaseDocLine { get; set; }
        [JsonProperty("DocumentLinesBinAllocations")]
        public List<InvoicesbinsAllocations>? BinAllocations { get; set; }
    }

    public class Invoicesadditionalexpenses
    {
        public int? ExpenseCode { get; set; }
        public double? LineGross { get; set; }
        public string? Remarks { get; set; }
        public string? TaxLiable { get; set; }
        public string? TaxCode { get; set; }
        public string? DistributionRule { get; set; }
        public string? DistributionRule2 { get; set; }
        public string? DistributionRule3 { get; set; }
        public int? BaseDocType { get; set; }
        public int? BaseDocEntry { get; set; }

    }
    public class InvoicesbinsAllocations
    {
        public int? BinAbsEntry { get; set; }
        public double? Quantity { get; set; }
        public int? BaseLineNumber { get; set; }
    }

    public class InvoicesResponse
    {
        public string? Numatcard { get; set; }
        public string? DocEntry { get; set; }
        public string? ErrorMessage { get; set; }
    }
}
