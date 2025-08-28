using BookRecommenderApi.Data;
using BookRecommenderApi.Models;
using OpenAI;
using OpenAI.Chat;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace BookRecommenderApi.Services
{
    public interface IBookRecommendationService
    {
        Task<List<AiRecommendation>?> GetAiRecommendationsAsync(int userId, string openAiApiKey, int maxRecommendations, string? additionalPreferences);
    }

    public class BookRecommendationService : IBookRecommendationService
    {
        private IUserService userService;

        public BookRecommendationService(IUserService userService)
        {
            this.userService = userService;
        }

        public async Task<List<AiRecommendation>?> GetAiRecommendationsAsync(int userId, string openAiApiKey, int maxRecommendations, string? additionalPreferences)
        {
            var readUserBooks = await userService.GetReadingHistory(userId);

            // Prepare user's reading history for OpenAI
            var readingHistory = readUserBooks.Select(ub => UserBookForRecommendation.FromUserBook(ub)).ToList();

            // Integrate with OpenAI here
            var openAi = new OpenAIClient(openAiApiKey);
            var titles = string.Join(", ", readUserBooks.Select(b => $"{b.Book.Title} by {b.Book.Author}"));
            var prompt = $"The user has read the following books: {titles}. Suggest {maxRecommendations} similar books with title and author." +
                (!string.IsNullOrEmpty(additionalPreferences) ? additionalPreferences : string.Empty) +
                @"Output ONLY valid JSON in the following format:
                [
                  { ""title"": ""Book Title"", ""author"": ""Author Name"", ""reason"": ""Why they might like it"", ""genre"": ""Book Genre"", ""description"": ""Short Book Description"", ""year"": ""Book Publication Year"" }
                ]";

            var messages = new ChatMessage[]
            {
                ChatMessage.CreateSystemMessage("You are a book recommendation engine."),
                ChatMessage.CreateUserMessage(prompt)
            };

            var chatClient = openAi.GetChatClient("gpt-4o-mini");
            var result = await chatClient.CompleteChatAsync(messages);

            var content = result.Value.Content[0].Text?.Trim();
            var cleanedContent = Regex.Replace(content!, @"```[a-zA-Z]*\s*", "", RegexOptions.Multiline)
                           .Replace("```", "")
                           .Trim();

            return JsonSerializer.Deserialize<List<AiRecommendation>>(cleanedContent!, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });
        }
    }
}
