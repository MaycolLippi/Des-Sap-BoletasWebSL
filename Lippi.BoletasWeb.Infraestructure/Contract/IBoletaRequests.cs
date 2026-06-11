using Lippi.BoletasWeb.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Lippi.BoletasWeb.Infraestructure.Contract
{
    public interface IBoletaRequests
    {
        Task<int> batchsizesettings();
        Task<List<InitialValues>> GetPendingInvoices(int batchsize);
        Task<bool> ValidatePicking(int picking);
        Task<bool> ValidationCiclo(int docnum);
        Task<List<InvoicesDTO>> GetInfoInvoices(int docnum, string numatcard);
        Task<List<InvoiceDTODetails>> GetDetailsInvoices(int docnum, string numatcard);
        Task<List<int>> GetPendingFelectCab();
        Task<bool> Webdocuments(int configuration,int docentry);
        Task<List<SortingPendienteDto>> ObtenerSortingOptimizadoAsync();
        Task<bool> ActualizarEstadoSorting(int webDocEntry);
    }
}
