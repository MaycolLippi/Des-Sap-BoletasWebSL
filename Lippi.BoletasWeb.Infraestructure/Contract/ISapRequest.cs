using Lippi.BoletasWeb.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Lippi.BoletasWeb.Infraestructure.Contract
{
    public interface ISapRequest
    {
        Task<List<InvoicesResponse>> SendInvoicesSap(string Json);
    }
}
