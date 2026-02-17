using Microsoft.AspNetCore.Mvc;
using AIClientManager.Models;
using AIClientManager.Services;
using System.Threading.Tasks;

namespace AIClientManager.Controllers
{
    public class ClientController : Controller
    {
        private readonly MongoDbService _mongoDbService;
        private readonly MockAiService _aiService;

        public ClientController(MongoDbService mongoDbService, MockAiService aiService)
        {
            _mongoDbService = mongoDbService;
            _aiService = aiService;
        }

        public async Task<IActionResult> Index(string search)
        {
            var clients = string.IsNullOrWhiteSpace(search)
                ? await _mongoDbService.GetClientsAsync()
                : await _mongoDbService.SearchClientsAsync(search);
            return View(clients);
        }

        public IActionResult Create() => View();

        [HttpPost]
        public async Task<IActionResult> Create(Client client)
        {
            if (!string.IsNullOrWhiteSpace(client.Notes))
            {
                var analysis = await _aiService.AnalyzeClientAsync(client.Notes);
                client.Priority = analysis.priority;
                client.Summary = analysis.summary;
                client.Keywords = analysis.keywords;
            }

            await _mongoDbService.CreateClientAsync(client);
            return RedirectToAction("Index");
        }

        public async Task<IActionResult> Edit(string id) =>
            View(await _mongoDbService.GetClientAsync(id));

        [HttpPost]
        public async Task<IActionResult> Edit(string id, Client client)
        {
            await _mongoDbService.UpdateClientAsync(id, client);
            return RedirectToAction("Index");
        }

        public async Task<IActionResult> Delete(string id)
        {
            await _mongoDbService.DeleteClientAsync(id);
            return RedirectToAction("Index");
        }

        public async Task<IActionResult> Dashboard()
        {
            var clients = await _mongoDbService.GetClientsAsync();

            // Count priorities
            var highPriority = clients.Count(c => c.Priority == "High");
            var mediumPriority = clients.Count(c => c.Priority == "Medium");
            var lowPriority = clients.Count(c => c.Priority == "Low");
            var totalClients = clients.Count;

            // Pass data to ViewBag
            ViewBag.High = highPriority;
            ViewBag.Medium = mediumPriority;
            ViewBag.Low = lowPriority;
            ViewBag.Total = totalClients;

            // NEW: Calculate percentages for charts
            ViewBag.HighPercentage = totalClients > 0 ?
                ((double)highPriority / totalClients * 100).ToString("0.0") : "0.0";
            ViewBag.MediumPercentage = totalClients > 0 ?
                ((double)mediumPriority / totalClients * 100).ToString("0.0") : "0.0";
            ViewBag.LowPercentage = totalClients > 0 ?
                ((double)lowPriority / totalClients * 100).ToString("0.0") : "0.0";

            // NEW: Pass keyword data for the keywords cloud
            ViewBag.HasKeywords = clients.Any(c => c.Keywords != null && c.Keywords.Count > 0);
            ViewBag.TotalKeywords = clients
                .Where(c => c.Keywords != null)
                .SelectMany(c => c.Keywords)
                .Count();

            return View(clients);
        }
    }
}