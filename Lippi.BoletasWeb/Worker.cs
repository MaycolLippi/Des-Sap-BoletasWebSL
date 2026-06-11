using Lippi.BoletasWeb.CrossCutting.Contract;
using Lippi.BoletasWeb.Services.Contract;

namespace Lippi.BoletasWeb
{
    public class Worker : BackgroundService
    {
        private readonly ILogger<Worker> _logger;
        private readonly IBoletaServices _boletaServices;
        private readonly IFileLogger _fileLogger;

        public Worker(ILogger<Worker> logger, IBoletaServices boletaServices, IFileLogger fileLogger)
        {
            _logger = logger;
            _boletaServices = boletaServices;
            _fileLogger = fileLogger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                _logger.LogInformation("Worker running at: {time}", DateTimeOffset.Now);
                _fileLogger.LogInfo($"Worker running at: {DateTimeOffset.Now}");

                try
                {
                    await _boletaServices.InvoiceProcess();
                    await _boletaServices.PendingFelectCab();
                    await _boletaServices.ConfirmStatusSorting();
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error in Worker loop");
                    _fileLogger.LogError("Error en Worker loop", ex);
                }

                await Task.Delay(1000, stoppingToken);
            }
        }
    }
}
