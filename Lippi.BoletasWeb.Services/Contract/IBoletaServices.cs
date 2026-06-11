using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Lippi.BoletasWeb.Services.Contract
{
    public interface IBoletaServices
    {
        Task<bool> InvoiceProcess();
        Task<bool> PendingFelectCab();
        Task<bool> ConfirmStatusSorting();
    }
}
