using Lippi.BoletasWeb.CrossCutting;
using Lippi.BoletasWeb.CrossCutting.Contract;
using Lippi.BoletasWeb.Infraestructure.Contract;
using Lippi.BoletasWeb.Models;
using Lippi.BoletasWeb.Services.Contract;
using Newtonsoft.Json;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace Lippi.BoletasWeb.Services.Implement
{
    public class BoletaServices : IBoletaServices
    {
        private IBoletaRequests _boletaRequests;
        private ISapRequest _sapRequest;
        private IFileLogger _logger;
        public BoletaServices(IBoletaRequests boletaRequests, ISapRequest sapRequest, IFileLogger logger)
        {
            _boletaRequests = boletaRequests;
            _sapRequest = sapRequest;
            _logger = logger;
        }

        public async Task<bool> InvoiceProcess()
        {
            try
            {
                var batchSize = 50;
                if (batchSize <= 0)
                {
                    _logger.LogWarning("BatchSize es 0 o menor, no se procesarán facturas");
                    return false;
                }

                var PendingInvoices = await _boletaRequests.GetPendingInvoices(batchSize);
                _logger.LogInfo($"Facturas pendientes obtenidas: {PendingInvoices.Count}");
                
                ConcurrentBag<Invoices> Invoices = new();
                var parallelOptions = new ParallelOptions { MaxDegreeOfParallelism = 3 };
                await Parallel.ForEachAsync(PendingInvoices, parallelOptions, async (item, cancellationToken) =>
                {
                    try
                    {
                        var validationciclo = await _boletaRequests.ValidationCiclo(item.DocEntry.Value);
                        var validationPicking = await _boletaRequests.ValidatePicking(item.Picking.Value);
                        if (!validationciclo || !validationPicking)
                        {
                            _logger.LogWarning($"Validación fallida para DocEntry: {item.DocEntry}, Ciclo: {validationciclo}, Picking: {validationPicking}");
                            return;
                        }
                        var formattedInvoice = await FormatInvoice(item.Picking.Value, item.DocEntry.Value, item.Folio.Value, item.Numatcard, item.Fecha.Value);
                        Invoices.Add(formattedInvoice);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError($"Error procesando item con DocEntry: {item.DocEntry}", ex);
                    }
                });
                
                if (!Invoices.Any())
                {
                    _logger.LogInfo("No hay facturas formateadas para procesar");
                    return false;
                }
                
                _logger.LogInfo($"Facturas formateadas: {Invoices.Count}");
                //var invoicesResponses = await _sapRequest.SendInvoicesSap(JsonConvert.SerializeObject(Invoices));

                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError("Error en InvoiceProcess", ex);
                return false;
            }
        }

        public async Task<Invoices> FormatInvoice(int picking, int docnum, int folio, string numatcard, DateTime fecha)
        {
            try
            {
                var invoicesheaders = await _boletaRequests.GetInfoInvoices(docnum, numatcard);
                if (!invoicesheaders.Any())
                {
                    _logger.LogWarning($"No se encontraron cabeceras para DocEntry: {docnum}, NumAtCard: {numatcard}");
                    return new Invoices();
                }
                var invoiceslines = await _boletaRequests.GetDetailsInvoices(docnum, numatcard);
                if (!invoiceslines.Any())
                {
                    _logger.LogWarning($"No se encontraron líneas para DocEntry: {docnum}, NumAtCard: {numatcard}");
                    return new Invoices();
                }
                var innvoiceObject = new Invoices();
                var cardcode = invoicesheaders.Select(x => x.Cardcode).FirstOrDefault();
                innvoiceObject.Series = Parameters.SERIES;
                innvoiceObject.DocumentSubType = "3";
                innvoiceObject.DocDate = fecha.ToString("yyyy-MM-dd");
                innvoiceObject.U_Bes_TipoDoc = "1";
                innvoiceObject.CardCode = cardcode;
                innvoiceObject.U_Doc_Origen = "BOLWEBSII";
                innvoiceObject.DocTotal = invoicesheaders.Select(x => x.DocTotal).FirstOrDefault();
                innvoiceObject.NumAtCard = numatcard;

                switch (cardcode)
                {
                    case "T006-C":
                        innvoiceObject.U_imprime = "Logistica";
                        break;
                    case "T015-C":
                        innvoiceObject.U_imprime = "boletaweb";
                        break;
                    case "77316189-C":
                        innvoiceObject.FederalTaxID = "77316189-5";
                        break;
                }
                innvoiceObject.FolioNumber = folio.ToString();
                innvoiceObject.FolioPrefixString = 39;
                var InvoicesLines = new List<InvoicesLines>();
                var groupedLines = invoiceslines
                    .Where(x => x.Codigo != "CDCHE001")
                    .GroupBy(x => x.Linenum);

                foreach (var group in groupedLines)
                {
                    var binAllocations = group
                        .Where(x => x.BinAbs.HasValue)
                        .Select(x => new InvoicesbinsAllocations
                        {
                            BinAbsEntry = x.BinAbs,
                            Quantity = x.Quantity,
                            BaseLineNumber = group.Key
                        })
                        .ToList();

                    var lines = new InvoicesLines
                    {
                        BaseDocType = 17,
                        BaseDocEntry = docnum,
                        BaseDocLine = group.Key,
                        BinAllocations = binAllocations.Any() ? binAllocations : null
                    };
                    InvoicesLines.Add(lines);
                }
                innvoiceObject.DocumentLines = InvoicesLines;
                var ExpenseCode = invoicesheaders.Select(x => x.EXPNSCODE).FirstOrDefault();

                if (ExpenseCode > 0)
                {
                    List<Invoicesadditionalexpenses> Expenses = new();
                    var additionalExpenses = new Invoicesadditionalexpenses
                    {
                        ExpenseCode = ExpenseCode,
                        LineGross = invoicesheaders.Select(x => x.Grsamount).FirstOrDefault(),
                        Remarks = "Gastos de envio",
                        TaxLiable = "tYES",
                        TaxCode = "IVA",
                        BaseDocEntry = docnum,
                        BaseDocType = 17,
                        DistributionRule = "1100",
                        DistributionRule2 = "4050",
                        DistributionRule3 = "7250"
                    };
                    Expenses.Add(additionalExpenses);
                    innvoiceObject.DocumentAdditionalExpenses = Expenses;
                }

                _logger.LogInfo($"Factura formateada exitosamente para DocEntry: {docnum}, CardCode: {cardcode}");
                return innvoiceObject;
            }
            catch (Exception ex)
            {
                _logger.LogError($"Error formateando factura para DocEntry: {docnum}", ex);
                return new Invoices();
            }
        }

    public async Task<bool> PendingFelectCab()
        {
            try
            {
                var docentries = await _boletaRequests.GetPendingFelectCab();
                if (!docentries.Any())
                {
                    _logger.LogInfo("No hay documentos pendientes para PendingFelectCab");
                    return false;
                }
                foreach (var item in docentries)
                {
                    try
                    {
                        var firstexecution = await _boletaRequests.Webdocuments(0, item);
                        if (!firstexecution)
                        {
                            _logger.LogWarning($"Primera ejecución fallida para DocEntry: {item}");
                            continue;
                        }
                        var secondexecution = await _boletaRequests.Webdocuments(1, item);
                        if (!secondexecution)
                        {
                            _logger.LogWarning($"Segunda ejecución fallida para DocEntry: {item}");
                            continue;
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError($"Error procesando DocEntry: {item} en PendingFelectCab", ex);
                        return false;
                    }
                }
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError("Error en PendingFelectCab", ex);
                return false;
            }
        }

    public async Task<bool> ConfirmStatusSorting()
        {
            try
            {
                var pendientes = await _boletaRequests.ObtenerSortingOptimizadoAsync();
                if (!pendientes.Any())
                {
                    _logger.LogInfo("No hay sorting pendiente para confirmar");
                    return false;
                }

                _logger.LogInfo($"Sorting pendiente a confirmar: {pendientes.Count}");

                var exitosos = 0;
                var fallidos = 0;

                foreach (var item in pendientes)
                {
                    try
                    {
                        var resultado = await _boletaRequests.ActualizarEstadoSorting(item.WebDocEntry);
                        if (resultado)
                        {
                            exitosos++;
                        }
                        else
                        {
                            fallidos++;
                            _logger.LogWarning($"No se pudo actualizar Estado_Sorting para WebDocEntry: {item.WebDocEntry}, SapDocEntry: {item.SapDocEntry}");
                        }
                    }
                    catch (Exception ex)
                    {
                        fallidos++;
                        _logger.LogError($"Error actualizando Estado_Sorting para WebDocEntry: {item.WebDocEntry}", ex);
                    }
                }

                _logger.LogInfo($"ConfirmStatusSorting completado. Exitosos: {exitosos}, Fallidos: {fallidos}");
                return exitosos > 0;
            }
            catch (Exception ex)
            {
                _logger.LogError("Error en ConfirmStatusSorting", ex);
                return false;
            }
        }
    }
}
