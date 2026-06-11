using Dapper;
using Lippi.BoletasWeb.CrossCutting.Contract;
using Lippi.BoletasWeb.Infraestructure.Contract;
using Lippi.BoletasWeb.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Lippi.BoletasWeb.Infraestructure.Implement
{
    public class BoletaRequests : IBoletaRequests
    {
        private IDapperContext _dp;
        private IFileLogger _logger;
        public BoletaRequests(IDapperContext dapperContext, IFileLogger logger)
        {
            _dp = dapperContext;
            _logger = logger;
        }

        public async Task<int> batchsizesettings()
        {
            try
            {
                using var connection = _dp.GetDbConnection();
                string sql = @"SELECT BatchSize FROM BoletasSettings";
                var result = await connection.QueryFirstOrDefaultAsync<int>(sql);
                return result > 0 ? result : 0;
            }
            catch (Exception ex)
            {
                _logger.LogError("Error obteniendo batch size settings", ex);
                return 0;
            }
        }

        public async Task<List<InitialValues>> GetPendingInvoices(int batchsize)
        {
            try
            {
                using var connection = _dp.GetSBOConnection();
                string sql = @"SELECT DISTINCT TOP (@Batch) 
                            R1.PickIdNo   AS Picking,
                            O1.DocEntry,
                            W1.Folio,
                            O1.NumAtCard  AS Numatcard,
                            W1.Fecha_Boleta AS Fecha,
                            ISNULL(O1.U_ADN, '') AS FallaNewCenter
                        FROM
                            SIG..WEB_FELECT_CAB AS W1 WITH(NOLOCK)
                        INNER JOIN
                            SBO_LIPPI..ORDR AS O1 WITH(NOLOCK)
                            ON (W1.DocEntry - 2000000) = O1.DocEntry
                        INNER JOIN
                            SBO_LIPPI..RDR1 AS R1 WITH(NOLOCK)
                            ON O1.DocEntry = R1.DocEntry
                        INNER JOIN
                            SIG..PKGPTLWEB AS P1 WITH(NOLOCK)
                            ON O1.DocNum = P1.docnum
                        WHERE
                            W1.Estado_Sorting = 1
                            AND W1.Integrado = 0
                            AND W1.Folio IS NOT NULL
                            AND W1.Fecha_Boleta IS NOT NULL
                            AND LEN(W1.Folio) > 5
                            AND O1.DocStatus = 'O'
                            AND O1.U_NPOLIZA = 'WEB'
                            AND O1.DocDate >= (select Convert(date,GETDATE() - 90))
                            AND O1.NumAtCard = P1.ubicacion COLLATE SQL_Latin1_General_CP850_CI_AS
                            AND P1.ciclo = 1
                            AND P1.estado = 0
                            AND R1.PickIdNo IS NOT NULL AND R1.PickIdNo <> ''
                            AND (
                                (O1.CardCode <> 'T104-C')
                                OR
                                (O1.CardCode = 'T104-C' AND O1.U_ADN = 'SELLERFALANEW')
                                OR
                                (O1.CardCode = '77316189-C')
                            )
                        ORDER BY
                            W1.Fecha_Boleta ASC;";
                var result = await connection.QueryAsync<InitialValues>(sql, new { Batch = batchsize });
                return result.Any() ? result.ToList() : new List<InitialValues>();


            }
            catch (Exception ex)
            {
                Console.WriteLine(ex);
                return new List<InitialValues>();
            }
        }

        public async Task<bool> ValidatePicking(int picking)
        {
            try
            {
                using var connection = _dp.GetSBOConnection();
                string sql = @"select Status From OPKL WITH(NOLOCK) Where AbsEntry = @Picking";
                var result = await connection.QueryFirstOrDefaultAsync<string>(sql, new { Picking = picking });
                return result == "C" ? false : true;
            }
            catch (Exception ex)
            {
                _logger.LogError($"Error validando picking: {picking}", ex);
                return false;
            }
        }
        public async Task<bool> ValidationCiclo(int docnum)
        {
            try
            {
                using var connection = _dp.GetSigConnection();
                var queryCiclo = "select COUNT(*) from PKGPTLWEB WITH(NOLOCK) where docnum=@Docnum and Tipo_Pedido='N' and ciclo=0";
                var queryLog = "select COUNT(*) From LogBoletasWeb where Docnum=@Docnum";
                var ciclo = await connection.QueryFirstOrDefaultAsync<int>(queryCiclo, new { Docnum = docnum });
                var log = await connection.QueryFirstOrDefaultAsync<int>(queryLog, new { Docnum = docnum });
                return ciclo == 0 && log == 0 ? true : false;
            }
            catch (Exception ex)
            {
                _logger.LogError($"Error validando ciclo para docnum: {docnum}", ex);
                return false;
            }
        }

        public async Task<List<InvoicesDTO>> GetInfoInvoices(int docnum, string numatcard)
        {
            try
            {
                using var connection = _dp.GetSBOConnection();
                var sql = """
        WITH PickPorLinea AS (
            SELECT 
                O1.DocEntry,
                O1.CardCode,
                O1.CardName,
                O2.ItemCode AS Codigo,
                O2.LineNum,
                O1.DocTotal,
                R3.EXPNSCODE,
                R3.grsamount,
                SUM(CASE 
                        WHEN ISNULL(P2.RelQtty, 0) <> 0 THEN P2.RelQtty 
                        ELSE ISNULL(P2.PickQtty, 0)
                    END) AS Cantidad 
            FROM SBO_LIPPI..ORDR O1 WITH (NOLOCK) 
            INNER JOIN SBO_LIPPI..RDR1 O2 WITH (NOLOCK) ON O1.DocEntry = O2.DocEntry 
            LEFT JOIN SBO_LIPPI..RDR3 R3 WITH (NOLOCK) ON O1.DocEntry = R3.DocEntry 
            LEFT JOIN SBO_LIPPI..PKL1 P1 WITH (NOLOCK) ON O2.DocEntry = P1.OrderEntry 
                                                       AND O2.LineNum = P1.OrderLine 
                                                       AND O2.PickIdNo = P1.AbsEntry 
            LEFT JOIN SBO_LIPPI..PKL2 P2 WITH (NOLOCK) ON P1.AbsEntry = P2.AbsEntry 
                                                       AND P1.PickEntry = P2.PickEntry 
            WHERE O1.DocNum = @DocNum 
              AND O1.NumAtCard = @NumAtCard 
              AND O1.DocStatus <> 'C'
              AND O2.LineStatus = 'O' 
              AND P1.PickStatus IN ('R', 'Y')
            GROUP BY 
                O1.DocEntry,
                O1.CardCode,
                O1.CardName,
                O2.ItemCode,
                O2.LineNum,
                O1.DocTotal, -- Corregido: Tenías 'DocTotalt' con una 't' extra al final
                R3.EXPNSCODE,
                R3.grsamount
        )
        SELECT 
            L.DocEntry,
            L.CardCode,
            L.CardName,
            L.Codigo,
            CASE 
                WHEN L.Codigo = 'CDCHE001' THEN 1 
                ELSE L.Cantidad 
            END AS Cantidad,
            L.LineNum,
            L.DocTotal,
            L.EXPNSCODE,
            L.grsamount 
        FROM PickPorLinea L 
        WHERE L.Codigo = 'CDCHE001' 
           OR (
                L.Codigo <> 'CDCHE001' 
                AND L.Cantidad > 0 
                AND EXISTS (
                    SELECT 1 
                    FROM SIG..PKGPTLWEB PK WITH (NOLOCK) 
                    WHERE PK.docnum = L.DocEntry 
                      AND PK.codigo = L.Codigo COLLATE Latin1_General_CI_AS 
                      AND PK.ciclo = '1' 
                      AND PK.estado = 0
                )
             )
        ORDER BY L.LineNum ASC;
        """;
                var result = await connection.QueryAsync<InvoicesDTO>(sql, new { DocNum = docnum, Numatcard = numatcard });
                return result.Any() ? result.ToList() : new List<InvoicesDTO>();
            }
            catch (Exception ex)
            {
                _logger.LogError($"Error obteniendo info de facturas para DocEntry: {docnum}, NumAtCard: {numatcard}", ex);
                return new List<InvoicesDTO>();
            }
        }

        public async Task<List<InvoiceDTODetails>> GetDetailsInvoices(int docnum, string numatcard)
        {
            try
            {
                using var connection = _dp.GetSBOConnection();
                string sql = @"	select O1.DocEntry,CardCode,CardName,P2.BinAbs,O2.ItemCode Codigo,Case when P2.RelQtty <> 0 THEN P2.RelQtty ELSE P2.Pickqtty END as Quantity,
					O2.LineNum ,O3.RtrictType,O3.RtrictResn,R3.EXPNSCODE, R3.grsamount
                    From ORDR O1 (NOLOCK)
                    LEFT Join RDR1 O2 (NOLOCK) On O1.DocEntry=O2.DocEntry 
                    LEFT Join RDR3 R3 (NOLOCK) On O1.DocEntry=R3.DocEntry 
                    LEFT Join PKL1 P1 (NOLOCK) On O2.DocEntry=P1.OrderEntry And O2.LineNum=P1.OrderLine And O2.PickIdNo=P1.AbsEntry
                    LEFT Join PKL2 P2 (NOLOCK) On P1.AbsEntry=P2.AbsEntry And P1.PickEntry=P2.PickEntry
                    LEFT JOIN OBIN O3 WITH(NOLOCK) On P2.BinAbs = O3.AbsEntry
                    Where O1.DocNum=@Docnum And O2.LineStatus='O'
                    and O1.NumAtCard = @Numatcard
                    ANd O1.DocStatus<>'C' And P1.PickStatus in ('R','Y')
                    Group By O1.DocEntry,CardCode,CardName,P2.BinAbs,O2.ItemCode,P2.RelQtty,O2.LineNum,P2.Pickqtty,O3.RtrictType,O3.RtrictResn,R3.EXPNSCODE, R3.grsamount
                    Order By O2.LineNum asc";
                var result = await connection.QueryAsync<InvoiceDTODetails>(sql, new { Docnum = docnum, Numatcard = numatcard });
                return result.Any() ? result.ToList() : new List<InvoiceDTODetails>();
            }
            catch (Exception ex)
            {
                _logger.LogError($"Error obteniendo detalles de facturas para DocEntry: {docnum}, NumAtCard: {numatcard}", ex);
                return new List<InvoiceDTODetails>();
            }
        }

        public async Task<List<int>> GetPendingFelectCab()
        {
            try
            {
                using var connection = _dp.GetSBOConnection();
                string sql = @"SELECT 
        O1.DocEntry
    FROM ORDR O1 WITH (NOLOCK)
    WHERE O1.DocDate >= DATEADD(day, -15, CAST(GETDATE() AS DATE))
      AND O1.U_NPOLIZA = 'WEB' 
      AND O1.CANCELED = 'N'
      AND NOT EXISTS (
          SELECT 1 
          FROM SIG..WEB_FELECT_CAB W1 WITH (NOLOCK)
          WHERE W1.DocEntry = (O1.DocEntry + 2000000)
      );";
                var result = await connection.QueryAsync<int>(sql);
                return result.Any() ? result.ToList() : new List<int>();
            }
            catch (Exception ex)
            {
                _logger.LogError("Error obteniendo documentos pendientes para GetPendingFelectCab", ex);
                return new List<int>();
            }
        }

        public async Task<bool> Webdocuments(int configuration, int docentry)
        {
            try
            {
                using var connection = _dp.GetSBOConnection();
                string sql = @"UPDATE ORDR SET U_NPOLIZA = 'WEB' WHERE DocEntry = @DocEntry";
                var result = await connection.ExecuteAsync(sql, new { DocEntry = docentry });
                return result > 0 ? true : false;
            }
            catch (Exception ex)
            {
                _logger.LogError($"Error actualizando documento Webdocuments para DocEntry: {docentry}, Configuration: {configuration}", ex);
                return false;
            }
        }

        public async Task<List<SortingPendienteDto>> ObtenerSortingOptimizadoAsync()
        {
            try
            {
                using var connection = _dp.GetSBOConnection();
                const string sqlPrincipal = """
                    select W1.DocEntry, O1.DocEntry, W1.Estado_Sorting, P1.ciclo, P1.Tipo_Pedido 
                    From ORDR O1 WITH(NOLOCK) 
                    LEFT JOIN SIG..PKGPTLWEB P1 WITH(NOLOCK) ON O1.DocNum = P1.docnum
                    LEFT JOIN SIG..WEB_FELECT_CAB W1 WITH(NOLOCK) ON (O1.DocEntry+2000000) = W1.DocEntry
                    Where O1.DocDate >= (select GETDATE() - 50) 
                      And P1.ciclo = 1 
                      And estado = 0
                      And P1.producto_confirmado = 1 
                      And P1.ubicacion_confirmada_sap = 1
                      AND O1.U_NPOLIZA = 'WEB' 
                      And O1.CANCELED = 'N'
                      AND W1.Estado_Sorting = 0
                    """;

                var listadoRaw = (await connection.QueryAsync<SortingPendienteDto>(sqlPrincipal)).ToList();

                var resultadoFinal = new List<SortingPendienteDto>();

                foreach (var item in listadoRaw)
                {
                    try
                    {
                        using var sigConnection = _dp.GetSigConnection();
                        var sqlValidacion = "select COUNT(*) from SIG..PKGPTLWEB WITH(NOLOCK) where docnum=@Docnum and Tipo_Pedido='N' and ciclo=0";
                        var count = await sigConnection.QueryFirstOrDefaultAsync<int>(sqlValidacion, new { Docnum = item.SapDocEntry });

                        if (count == 0)
                        {
                            resultadoFinal.Add(item);
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError($"Error validando lista negra para DocEntry: {item.SapDocEntry}", ex);
                    }
                }

                return resultadoFinal;
            }
            catch (Exception ex)
            {
                _logger.LogError("Error obteniendo sorting optimizado", ex);
                return new List<SortingPendienteDto>();
            }
        }

        public async Task<bool> ActualizarEstadoSorting(int webDocEntry)
        {
            try
            {
                using var connection = _dp.GetSigConnection();
                string sql = @"UPDATE SIG..WEB_FELECT_CAB SET Estado_Sorting = 1 WHERE DocEntry = @WebDocEntry";
                var result = await connection.ExecuteAsync(sql, new { WebDocEntry = webDocEntry });
                return result > 0;
            }
            catch (Exception ex)
            {
                _logger.LogError($"Error actualizando Estado_Sorting para WebDocEntry: {webDocEntry}", ex);
                return false;
            }
        }
    }
}
