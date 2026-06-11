using Lippi.BoletasWeb.Infraestructure.Contract;
using Lippi.BoletasWeb.Models;
using Microsoft.Extensions.Configuration;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;

namespace Lippi.BoletasWeb.Infraestructure.Implement
{
    public class SapRequests : ISapRequest
    {
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly string _baseUrl;

        public SapRequests(IHttpClientFactory httpClientFactory, IConfiguration configuration)
        {
            _httpClientFactory = httpClientFactory;
            _baseUrl = configuration["SapIntegrator:Invoice"]!;
        }

        public async Task<List<InvoicesResponse>> SendInvoicesSap(string json)
        {
            var client = _httpClientFactory.CreateClient("SapIntegrator");
            var content = new StringContent(json, Encoding.UTF8, "application/json");
            var response = await client.PostAsync(_baseUrl, content);
            response.EnsureSuccessStatusCode();
            var result = await response.Content.ReadFromJsonAsync<List<InvoicesResponse>>();
            return result ?? new List<InvoicesResponse>();
        }
    }
}
