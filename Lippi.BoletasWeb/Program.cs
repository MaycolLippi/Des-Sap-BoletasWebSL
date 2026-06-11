using Lippi.BoletasWeb;
using Lippi.BoletasWeb.CrossCutting.Contract;
using Lippi.BoletasWeb.CrossCutting.Implement;
using Lippi.BoletasWeb.Infraestructure.Contract;
using Lippi.BoletasWeb.Infraestructure.Implement;
using Lippi.BoletasWeb.Services.Contract;
using Lippi.BoletasWeb.Services.Implement;
using Polly;
using Polly.Extensions.Http;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddSingleton<IFileLogger, FileLogger>();
builder.Services.AddSingleton<IDapperContext, DapperContext>();
builder.Services.AddSingleton<IBoletaRequests, BoletaRequests>();
builder.Services.AddSingleton<IBoletaServices, BoletaServices>();
builder.Services.AddSingleton<ISapRequest, SapRequests>();
builder.Services.AddHttpClient("SapIntegrator")
    .AddPolicyHandler(HttpPolicyExtensions
        .HandleTransientHttpError()
        .WaitAndRetryAsync(3, retryAttempt =>
            TimeSpan.FromSeconds(Math.Pow(2, retryAttempt))));

builder.Services.AddSingleton<ISapRequest, SapRequests>();

builder.Services.AddHostedService<Worker>();

var host = builder.Build();
host.Run();
