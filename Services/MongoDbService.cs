using MongoDB.Driver;
using AIClientManager.Models;
using Microsoft.Extensions.Configuration;
using System.Collections.Generic;
using System.Threading.Tasks;
using System;

namespace AIClientManager.Services
{
    public class MongoDbService
    {
        private readonly IMongoCollection<Client> _clients;

        public MongoDbService(IConfiguration config)
        {
            var connectionString = config["MongoDb:ConnectionString"];
            var databaseName = config["MongoDb:DatabaseName"];

            var client = new MongoClient(connectionString);
            var database = client.GetDatabase(databaseName);
            _clients = database.GetCollection<Client>("Clients");

            // Create indexes for better performance
            CreateIndexes();
        }

        private void CreateIndexes()
        {
            try
            {
                // Index for opportunity scoring
                var opportunityScoreIndex = Builders<Client>.IndexKeys
                    .Ascending(c => c.EngagementSummary.OpportunityScore)
                    .Ascending(c => c.LastAnalyzed);

                var opportunityScoreIndexOptions = new CreateIndexOptions { Name = "OpportunityScore_LastAnalyzed" };
                var opportunityScoreIndexModel = new CreateIndexModel<Client>(opportunityScoreIndex, opportunityScoreIndexOptions);

                // Index for search
                var searchIndexKeys = Builders<Client>.IndexKeys
                    .Text(c => c.Name)
                    .Text(c => c.Company)
                    .Text(c => c.Notes)
                    .Text("Interactions.Notes")
                    .Text("Opportunities.Title");

                var searchIndexOptions = new CreateIndexOptions { Name = "SearchIndex" };
                var searchIndexModel = new CreateIndexModel<Client>(searchIndexKeys, searchIndexOptions);

                // Index for status and last contact
                var statusIndex = Builders<Client>.IndexKeys
                    .Ascending(c => c.Status)
                    .Descending(c => c.LastContact);

                var statusIndexOptions = new CreateIndexOptions { Name = "Status_LastContact" };
                var statusIndexModel = new CreateIndexModel<Client>(statusIndex, statusIndexOptions);

                // Create all indexes
                _clients.Indexes.CreateMany(new List<CreateIndexModel<Client>>
                {
                    opportunityScoreIndexModel,
                    searchIndexModel,
                    statusIndexModel
                });
            }
            catch (Exception ex)
            {
                // Log index creation error if needed
                Console.WriteLine($"Index creation error: {ex.Message}");
            }
        }

        // Basic CRUD Operations
        public async Task<List<Client>> GetClientsAsync() =>
            await _clients.Find(_ => true).ToListAsync();

        public async Task<Client> GetClientAsync(string id) =>
            await _clients.Find(c => c.Id == id).FirstOrDefaultAsync();

        public async Task CreateClientAsync(Client client)
        {
            client.CreatedDate = DateTime.UtcNow;
            client.LastUpdated = DateTime.UtcNow;
            await _clients.InsertOneAsync(client);
        }

        public async Task UpdateClientAsync(string id, Client client)
        {
            client.LastUpdated = DateTime.UtcNow;
            await _clients.ReplaceOneAsync(c => c.Id == id, client);
        }

        public async Task DeleteClientAsync(string id) =>
            await _clients.DeleteOneAsync(c => c.Id == id);

        // Enhanced Search
        public async Task<List<Client>> SearchClientsAsync(string query)
        {
            if (string.IsNullOrWhiteSpace(query))
                return await GetClientsAsync();

            var filter = Builders<Client>.Filter.Or(
                Builders<Client>.Filter.Regex("Name", new MongoDB.Bson.BsonRegularExpression(query, "i")),
                Builders<Client>.Filter.Regex("Company", new MongoDB.Bson.BsonRegularExpression(query, "i")),
                Builders<Client>.Filter.Regex("Email", new MongoDB.Bson.BsonRegularExpression(query, "i")),
                Builders<Client>.Filter.Regex("Notes", new MongoDB.Bson.BsonRegularExpression(query, "i")),
                Builders<Client>.Filter.Regex("EngagementSummary.KeyTopics", new MongoDB.Bson.BsonRegularExpression(query, "i")),
                Builders<Client>.Filter.Regex("Opportunities.Title", new MongoDB.Bson.BsonRegularExpression(query, "i")),
                Builders<Client>.Filter.Regex("Opportunities.Description", new MongoDB.Bson.BsonRegularExpression(query, "i")),
                Builders<Client>.Filter.Regex("Interactions.Notes", new MongoDB.Bson.BsonRegularExpression(query, "i"))
            );

            return await _clients.Find(filter).ToListAsync();
        }

        // Text Search (Full-text)
        public async Task<List<Client>> TextSearchClientsAsync(string searchText)
        {
            var filter = Builders<Client>.Filter.Text(searchText);
            return await _clients.Find(filter).ToListAsync();
        }

        // Interaction Management
        public async Task AddInteractionAsync(string clientId, Interaction interaction)
        {
            var update = Builders<Client>.Update
                .Push(c => c.Interactions, interaction)
                .Set(c => c.LastUpdated, DateTime.UtcNow)
                .Set(c => c.LastContact, interaction.Date);

            await _clients.UpdateOneAsync(c => c.Id == clientId, update);
        }

        public async Task<List<Interaction>> GetClientInteractionsAsync(string clientId, int limit = 50)
        {
            var client = await _clients.Find(c => c.Id == clientId)
                .Project<Client>(Builders<Client>.Projection
                    .Include(c => c.Interactions)
                    .Slice(c => c.Interactions, limit))
                .FirstOrDefaultAsync();

            return client?.Interactions ?? new List<Interaction>();
        }

        // Engagement Summary Management
        public async Task UpdateEngagementSummaryAsync(string clientId, EngagementSummary summary)
        {
            var update = Builders<Client>.Update
                .Set(c => c.EngagementSummary, summary)
                .Set(c => c.LastAnalyzed, DateTime.UtcNow)
                .Set(c => c.LastUpdated, DateTime.UtcNow);

            await _clients.UpdateOneAsync(c => c.Id == clientId, update);
        }

        // Opportunity Management
        public async Task AddOpportunityAsync(string clientId, Opportunity opportunity)
        {
            var update = Builders<Client>.Update
                .Push(c => c.Opportunities, opportunity)
                .Set(c => c.LastUpdated, DateTime.UtcNow);

            await _clients.UpdateOneAsync(c => c.Id == clientId, update);
        }

        public async Task UpdateOpportunityAsync(string clientId, string opportunityId, Opportunity updatedOpportunity)
        {
            var filter = Builders<Client>.Filter.And(
                Builders<Client>.Filter.Eq(c => c.Id, clientId),
                Builders<Client>.Filter.ElemMatch(c => c.Opportunities, o => o.Id == opportunityId)
            );

            var update = Builders<Client>.Update
                .Set("Opportunities.$", updatedOpportunity)
                .Set(c => c.LastUpdated, DateTime.UtcNow);

            await _clients.UpdateOneAsync(filter, update);
        }

        public async Task RemoveOpportunityAsync(string clientId, string opportunityId)
        {
            var update = Builders<Client>.Update
                .PullFilter(c => c.Opportunities, o => o.Id == opportunityId)
                .Set(c => c.LastUpdated, DateTime.UtcNow);

            await _clients.UpdateOneAsync(c => c.Id == clientId, update);
        }

        // AI Analysis Management
        public async Task StoreAIAnalysisAsync(string clientId, AIAnalysisRecord analysis)
        {
            var update = Builders<Client>.Update
                .Push(c => c.AIAnalyses, analysis)
                .Set(c => c.LastAnalyzed, analysis.Timestamp)
                .Set(c => c.LastUpdated, DateTime.UtcNow);

            await _clients.UpdateOneAsync(c => c.Id == clientId, update);
        }

        public async Task<List<AIAnalysisRecord>> GetClientAnalysesAsync(string clientId, int limit = 10)
        {
            var client = await _clients.Find(c => c.Id == clientId)
                .Project<Client>(Builders<Client>.Projection
                    .Include(c => c.AIAnalyses)
                    .Slice(c => c.AIAnalyses, limit))
                .FirstOrDefaultAsync();

            return client?.AIAnalyses ?? new List<AIAnalysisRecord>();
        }

        // Advanced Queries
        public async Task<List<Client>> GetClientsByOpportunityScoreAsync(int minScore)
        {
            var filter = Builders<Client>.Filter.Gte("EngagementSummary.OpportunityScore", minScore);
            return await _clients.Find(filter)
                .SortByDescending(c => c.EngagementSummary.OpportunityScore)
                .ToListAsync();
        }

        public async Task<List<Client>> GetClientsNeedingAnalysisAsync(DateTime cutoffDate)
        {
            var filter = Builders<Client>.Filter.Or(
                Builders<Client>.Filter.Eq(c => c.LastAnalyzed),
                Builders<Client>.Filter.Lt(c => c.LastAnalyzed, cutoffDate)
            );

            // Use Sort method instead of SortByAscending with nullable DateTime
            var sort = Builders<Client>.Sort.Ascending(c => c.LastAnalyzed);

            return await _clients.Find(filter)
                .Sort(sort)
                .ToListAsync();
        }

        public async Task<List<Client>> GetClientsByStatusAsync(string status)
        {
            var filter = Builders<Client>.Filter.Eq(c => c.Status, status);
            return await _clients.Find(filter)
                .SortByDescending(c => c.LastContact)
                .ToListAsync();
        }

        public async Task<List<Client>> GetHighPriorityClientsAsync(int opportunityScoreThreshold = 70)
        {
            var filter = Builders<Client>.Filter.And(
                Builders<Client>.Filter.Gte("EngagementSummary.OpportunityScore", opportunityScoreThreshold),
                Builders<Client>.Filter.Eq("Status", "Active")
            );

            return await _clients.Find(filter)
                .SortByDescending(c => c.EngagementSummary.OpportunityScore)
                .ToListAsync();
        }

        // Bulk Operations
        public async Task BulkUpdateAnalysesAsync(Dictionary<string, EngagementSummary> clientSummaries)
        {
            if (clientSummaries == null || clientSummaries.Count == 0)
                return;

            var bulkOperations = new List<WriteModel<Client>>();
            var now = DateTime.UtcNow;

            foreach (var kvp in clientSummaries)
            {
                var filter = Builders<Client>.Filter.Eq(c => c.Id, kvp.Key);
                var update = Builders<Client>.Update
                    .Set(c => c.EngagementSummary, kvp.Value)
                    .Set(c => c.LastAnalyzed, now)
                    .Set(c => c.LastUpdated, now);

                bulkOperations.Add(new UpdateOneModel<Client>(filter, update));
            }

            if (bulkOperations.Count > 0)
            {
                await _clients.BulkWriteAsync(bulkOperations);
            }
        }

        // Statistics
        public async Task<Dictionary<string, int>> GetClientStatisticsAsync()
        {
            var stats = new Dictionary<string, int>();

            // Count by status
            var statusCounts = await _clients.Aggregate()
                .Group(c => c.Status, g => new { Status = g.Key, Count = g.Count() })
                .ToListAsync();

            foreach (var status in statusCounts)
            {
                stats[$"Status_{status.Status}"] = status.Count;
            }

            // Count high opportunity clients
            var highOpportunityCount = await _clients.CountDocumentsAsync(
                Builders<Client>.Filter.Gte("EngagementSummary.OpportunityScore", 70));
            stats["HighOpportunityCount"] = (int)highOpportunityCount;

            // Count needing analysis (older than 7 days)
            var needsAnalysisCount = await _clients.CountDocumentsAsync(
                Builders<Client>.Filter.Lt("LastAnalyzed", DateTime.UtcNow.AddDays(-7)));
            stats["NeedsAnalysisCount"] = (int)needsAnalysisCount;

            return stats;
        }

        // Tag Management
        public async Task AddTagToClientAsync(string clientId, string tag)
        {
            var update = Builders<Client>.Update
                .AddToSet(c => c.Tags, tag)
                .Set(c => c.LastUpdated, DateTime.UtcNow);

            await _clients.UpdateOneAsync(c => c.Id == clientId, update);
        }

        public async Task RemoveTagFromClientAsync(string clientId, string tag)
        {
            var update = Builders<Client>.Update
                .Pull(c => c.Tags, tag)
                .Set(c => c.LastUpdated, DateTime.UtcNow);

            await _clients.UpdateOneAsync(c => c.Id == clientId, update);
        }

        public async Task<List<Client>> GetClientsByTagAsync(string tag)
        {
            var filter = Builders<Client>.Filter.AnyEq(c => c.Tags, tag);
            return await _clients.Find(filter).ToListAsync();
        }

        // Pagination Support
        public async Task<(List<Client> Clients, long TotalCount)> GetClientsPaginatedAsync(int page, int pageSize)
        {
            var totalCount = await _clients.CountDocumentsAsync(FilterDefinition<Client>.Empty);
            var clients = await _clients.Find(_ => true)
                .Skip((page - 1) * pageSize)
                .Limit(pageSize)
                .SortByDescending(c => c.LastUpdated)
                .ToListAsync();

            return (clients, totalCount);
        }
    }
}