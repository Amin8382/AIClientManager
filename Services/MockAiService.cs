using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace AIClientManager.Services
{
    public class MockAiService
    {
        private readonly Random _random = new Random();

        // Expanded keyword database
        private readonly List<string> _allKeywords = new List<string>
        {
            // Business terms
            "urgent", "important", "critical", "priority", "deadline",
            "meeting", "call", "discussion", "presentation", "demo",
            "proposal", "quote", "estimate", "contract", "agreement",
            "negotiation", "deal", "partnership", "collaboration",
            
            // Client status
            "prospect", "lead", "active", "inactive", "vip", "loyal",
            "new", "existing", "potential", "strategic",
            
            // Industries
            "tech", "technology", "software", "saas", "it",
            "finance", "banking", "investment", "insurance",
            "healthcare", "medical", "hospital", "pharma",
            "retail", "ecommerce", "manufacturing", "construction",
            
            // Actions
            "follow-up", "followup", "contact", "reach-out",
            "schedule", "plan", "review", "evaluate", "assess",
            "upgrade", "renewal", "expansion", "growth",
            
            // Business values
            "revenue", "profit", "roi", "value", "investment",
            "budget", "cost", "savings", "efficiency"
        };

        public async Task<(string priority, string summary, List<string> keywords)> AnalyzeClientAsync(string notes)
        {
            // Simulate AI processing time
            await Task.Delay(200 + _random.Next(400));

            if (string.IsNullOrWhiteSpace(notes))
            {
                return ("Low", "No notes provided for analysis.",
                    new List<string> { "needs-info", "follow-up", "pending" });
            }

            notes = notes.ToLower();

            // 1. Determine Priority (smarter logic)
            string priority = DeterminePriority(notes);

            // 2. Generate Summary (context-aware)
            string summary = GenerateSummary(notes);

            // 3. Extract Keywords (based on actual content)
            List<string> keywords = ExtractKeywords(notes);

            return (priority, summary, keywords);
        }

        private string DeterminePriority(string notes)
        {
            int score = 0;

            // Urgency indicators
            if (ContainsAny(notes, new[] { "urgent", "asap", "immediate", "today", "tomorrow", "deadline" }))
                score += 3;

            // Importance indicators
            if (ContainsAny(notes, new[] { "important", "critical", "essential", "vital", "priority" }))
                score += 2;

            // Value indicators
            if (ContainsAny(notes, new[] { "ceo", "director", "vp", "executive", "decision-maker" }))
                score += 2;
            if (ContainsAny(notes, new[] { "contract", "deal", "agreement", "partnership" }))
                score += 2;
            if (ContainsAny(notes, new[] { "million", "budget", "revenue", "investment" }))
                score += 2;

            // Negative indicators
            if (ContainsAny(notes, new[] { "problem", "issue", "complaint", "angry", "unhappy" }))
                score += 2;

            // Length indicator
            if (notes.Length > 200) score += 1;
            if (notes.Length > 400) score += 1;

            // Determine priority
            if (score >= 6) return "High";
            if (score >= 3) return "Medium";
            return "Low";
        }

        private string GenerateSummary(string notes)
        {
            var summaries = new List<string>();

            // Detect context and add relevant summary parts
            if (ContainsAny(notes, new[] { "meeting", "call", "discuss", "zoom", "teams" }))
                summaries.Add("Upcoming communication scheduled.");

            if (ContainsAny(notes, new[] { "proposal", "quote", "estimate", "bid" }))
                summaries.Add("Proposal under review.");

            if (ContainsAny(notes, new[] { "contract", "agreement", "deal", "partnership" }))
                summaries.Add("Contract negotiation in progress.");

            if (ContainsAny(notes, new[] { "technical", "demo", "trial", "poc", "proof-of-concept" }))
                summaries.Add("Technical evaluation phase.");

            if (ContainsAny(notes, new[] { "ceo", "director", "vp", "executive" }))
                summaries.Add("Engaging with senior leadership.");

            if (ContainsAny(notes, new[] { "urgent", "asap", "immediate" }))
                summaries.Add("Requires prompt attention.");

            // Add industry context
            string industry = DetectIndustry(notes);
            if (industry != "General")
                summaries.Add($"{industry} sector client.");

            // Create final summary
            if (summaries.Any())
            {
                string baseSummary = "AI analysis indicates ";
                if (summaries.Count == 1) return baseSummary + summaries[0].ToLower();

                string combined = string.Join(" ", summaries.Take(2))
                    .ToLower().Replace(".", ", ") + "and " + summaries.Last().ToLower();
                return baseSummary + combined;
            }

            // Default summary based on content
            if (notes.Length > 150)
                return "Detailed client profile with multiple engagement points identified.";
            if (notes.Length > 50)
                return "Client shows initial engagement interest with clear contact information.";

            return "Basic client information recorded. More details recommended for better analysis.";
        }

        private List<string> ExtractKeywords(string notes)
        {
            var foundKeywords = new List<string>();

            // Find matching keywords from our database
            foreach (var keyword in _allKeywords)
            {
                if (notes.Contains(keyword) && foundKeywords.Count < 6)
                {
                    foundKeywords.Add(keyword);
                }
            }

            // Add industry keyword
            string industry = DetectIndustry(notes);
            if (industry != "General" && !foundKeywords.Contains(industry.ToLower()))
            {
                foundKeywords.Add(industry.ToLower());
            }

            // Ensure we have at least 3 keywords (add relevant ones if needed)
            if (foundKeywords.Count < 3)
            {
                // Add context-appropriate default keywords
                var defaultKeywords = new List<string>();

                if (ContainsAny(notes, new[] { "meeting", "call", "discuss" }))
                    defaultKeywords.AddRange(new[] { "communication", "schedule" });
                else if (ContainsAny(notes, new[] { "proposal", "contract", "deal" }))
                    defaultKeywords.AddRange(new[] { "business", "negotiation" });
                else if (ContainsAny(notes, new[] { "tech", "software", "app" }))
                    defaultKeywords.AddRange(new[] { "technology", "digital" });
                else
                    defaultKeywords.AddRange(new[] { "client", "engagement", "relationship" });

                foreach (var keyword in defaultKeywords)
                {
                    if (!foundKeywords.Contains(keyword) && foundKeywords.Count < 6)
                        foundKeywords.Add(keyword);
                }
            }

            // Shuffle and limit to 5 keywords
            return foundKeywords
                .OrderBy(x => _random.Next())
                .Take(5)
                .Distinct()
                .ToList();
        }

        private string DetectIndustry(string notes)
        {
            if (ContainsAny(notes, new[] { "tech", "software", "app", "code", "developer", "it" }))
                return "Technology";
            if (ContainsAny(notes, new[] { "health", "medical", "hospital", "patient", "doctor", "pharma" }))
                return "Healthcare";
            if (ContainsAny(notes, new[] { "bank", "finance", "loan", "investment", "money", "capital" }))
                return "Finance";
            if (ContainsAny(notes, new[] { "school", "education", "student", "teacher", "university", "course" }))
                return "Education";
            if (ContainsAny(notes, new[] { "retail", "shop", "store", "ecommerce", "product", "sell" }))
                return "Retail";
            if (ContainsAny(notes, new[] { "manufacturing", "factory", "production", "assembly", "product" }))
                return "Manufacturing";

            return "General";
        }

        private bool ContainsAny(string text, string[] words)
        {
            foreach (var word in words)
            {
                if (text.Contains(word))
                    return true;
            }
            return false;
        }
    }
}