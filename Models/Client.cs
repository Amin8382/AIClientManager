using System;
using System.Collections.Generic;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace AIClientManager.Models
{
    public class Client
    {
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        public string Id { get; set; }

        // Basic Information
        public string Name { get; set; }
        public string Email { get; set; }
        public string Phone { get; set; }
        public string Company { get; set; }
        public string Role { get; set; }

        // Tracking
        public DateTime CreatedDate { get; set; } = DateTime.UtcNow;
        public DateTime LastUpdated { get; set; } = DateTime.UtcNow;
        public DateTime LastContact { get; set; }

        // Engagement Data
        public List<Interaction> Interactions { get; set; } = new List<Interaction>();
        public EngagementSummary EngagementSummary { get; set; } = new EngagementSummary();
        public List<Opportunity> Opportunities { get; set; } = new List<Opportunity>();

        // AI Analysis Data
        public DateTime LastAnalyzed { get; set; }
        public List<AIAnalysisRecord> AIAnalyses { get; set; } = new List<AIAnalysisRecord>();

        // General Notes
        public string Notes { get; set; }

        // Status
        public string Status { get; set; } = "Lead"; // Lead, Active, Inactive, Lost

        // Tags for categorization
        public List<string> Tags { get; set; } = new List<string>();


        public string Priority { get; set; } = "Low"; // For backward compatibility
        public string Summary { get; set; } // For backward compatibility
        public List<string> Keywords { get; set; } = new List<string>(); // For backward compatibility
        public DateTime CreatedAt => CreatedDate;
    }

    public class Interaction
    {
        public DateTime Date { get; set; } = DateTime.UtcNow;
        public string Type { get; set; } // "Call", "Email", "Meeting", "Support", "Demo"
        public string Summary { get; set; }
        public string Notes { get; set; }
        public List<string> Participants { get; set; } = new List<string>();
        public string Outcome { get; set; }
        public Dictionary<string, object> Metadata { get; set; } = new Dictionary<string, object>();
        public double SentimentScore { get; set; } = 0; // -1 to 1
    }

    public class EngagementSummary
    {
        public int InteractionCount { get; set; }
        public DateTime LastContact { get; set; }
        public string SentimentTrend { get; set; } = "Neutral"; // "Positive", "Neutral", "Negative"
        public List<string> KeyTopics { get; set; } = new List<string>();
        public int OpportunityScore { get; set; } // 0-100
        public string RelationshipStrength { get; set; } = "New"; // "New", "Growing", "Strong", "Declining"
        public string EngagementLevel { get; set; } = "Low"; // "Low", "Medium", "High"
    }

    public class Opportunity
    {
        public string Id { get; set; } = Guid.NewGuid().ToString();
        public string Title { get; set; }
        public string Description { get; set; }
        public string Priority { get; set; } = "Medium"; // "High", "Medium", "Low"
        public DateTime IdentifiedDate { get; set; } = DateTime.UtcNow;
        public DateTime? EstimatedCloseDate { get; set; }
        public string Status { get; set; } = "Identified"; // "Identified", "Qualified", "Proposal", "Negotiation", "ClosedWon", "ClosedLost"
        public decimal EstimatedValue { get; set; }
        public string Confidence { get; set; } = "Medium"; // "High", "Medium", "Low"
        public List<string> NextSteps { get; set; } = new List<string>();
        public Dictionary<string, object> Metadata { get; set; } = new Dictionary<string, object>();
    }

    public class AIAnalysisRecord
    {
        public DateTime Timestamp { get; set; } = DateTime.UtcNow;
        public string AnalysisType { get; set; } // "Engagement", "Opportunity", "Sentiment"
        public string Summary { get; set; }
        public string FullAnalysis { get; set; }
        public int OpportunityScore { get; set; }
        public string Version { get; set; } = "1.0";
        public Dictionary<string, object> Insights { get; set; } = new Dictionary<string, object>();
        public List<string> Recommendations { get; set; } = new List<string>();
    }
}