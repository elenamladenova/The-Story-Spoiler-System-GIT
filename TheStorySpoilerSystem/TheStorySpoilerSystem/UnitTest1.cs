using System.Text.Json;
using System.Text.Json.Serialization;
using RestSharp;
using RestSharp.Authenticators;
using TheStorySpoilerSystem.DTO;

namespace TheStorySpoilerSystem
{
    [TestFixture]
    [NonParallelizable]
    public class Tests
    {
        private const string ApiBaseUrl = "http://144.91.123.158:100/api/";
        private const string UserName = "Ely";
        private const string Password = "123456";
        private static readonly string MissingStoryId = Guid.NewGuid().ToString();
        private static RestClient? _client;

        public static string? StoryId { get; private set; }

        [OneTimeSetUp]
        public async Task AuthenticateAsync()
        {
            using var authenticationClient = new RestClient(ApiBaseUrl);
            var authenticationRequest = new RestRequest("User/Authentication", Method.Post)
                .AddJsonBody(new { userName = UserName, password = Password });
            var authenticationResponse = await authenticationClient.ExecutePostAsync<AuthenticationResponse>(authenticationRequest);

            Assert.That(authenticationResponse.StatusCode, Is.EqualTo(System.Net.HttpStatusCode.OK), authenticationResponse.Content);
            Assert.That(authenticationResponse.Data?.AccessToken, Is.Not.Null.And.Not.Empty, authenticationResponse.Content);

            _client = new RestClient(new RestClientOptions(ApiBaseUrl)
            {
                Authenticator = new JwtAuthenticator(authenticationResponse.Data!.AccessToken!)
            });
        }

        [OneTimeTearDown]
        public void DisposeClient()
        {
            _client?.Dispose();
        }

        [Test, Order(1)]
        public async Task CreateStoryWithRequiredFields_ReturnsCreatedAndStoryId()
        {
            var request = new RestRequest("Story/Create", Method.Post)
                .AddJsonBody(new StoryDTO
                {
                    Title = $"API test story {Guid.NewGuid():N}",
                    Description = "Created by the RestSharp API test suite.",
                    Url = string.Empty
                });

            var response = await Client.ExecutePostAsync<ApiResponseDTO>(request);

            Assert.That(response.StatusCode, Is.EqualTo(System.Net.HttpStatusCode.Created), response.Content);
            Assert.That(response.Data?.StoryId, Is.Not.Null.And.Not.Empty, response.Content);
            Assert.That(response.Data?.Msg, Is.EqualTo("Successfully created!"));
            StoryId = response.Data!.StoryId;
        }

        [Test, Order(2)]
        public async Task EditCreatedStory_ReturnsSuccessMessage()
        {
            var request = new RestRequest($"Story/Edit/{CreatedStoryId}", Method.Put)
                .AddJsonBody(new StoryDTO
                {
                    Title = "Edited API test story",
                    Description = "Updated by the RestSharp API test suite.",
                    Url = string.Empty
                });

            var response = await Client.ExecutePutAsync<ApiResponseDTO>(request);

            Assert.That(response.StatusCode, Is.EqualTo(System.Net.HttpStatusCode.OK), response.Content);
            Assert.That(response.Data?.Msg, Is.EqualTo("Successfully edited"));
        }

        [Test, Order(3)]
        public async Task GetAllStories_ReturnsNonEmptyArray()
        {
            var response = await Client.ExecuteGetAsync<JsonElement>(new RestRequest("Story/All"));

            Assert.That(response.StatusCode, Is.EqualTo(System.Net.HttpStatusCode.OK), response.Content);
            Assert.That(response.Data.ValueKind, Is.EqualTo(JsonValueKind.Array), response.Content);
            Assert.That(response.Data.GetArrayLength(), Is.GreaterThan(0), response.Content);
        }

        [Test, Order(4)]
        public async Task DeleteCreatedStory_ReturnsSuccessMessage()
        {
            var request = new RestRequest($"Story/Delete/{CreatedStoryId}", Method.Delete);
            var response = await Client.ExecuteAsync<ApiResponseDTO>(request);

            Assert.That(response.StatusCode, Is.EqualTo(System.Net.HttpStatusCode.OK), response.Content);
            Assert.That(response.Data?.Msg, Is.EqualTo("Deleted successfully!"));
        }

        [Test, Order(5)]
        public async Task CreateStoryWithoutRequiredFields_ReturnsBadRequest()
        {
            var request = new RestRequest("Story/Create", Method.Post)
                .AddJsonBody(new StoryDTO());

            var response = await Client.ExecutePostAsync<ApiResponseDTO>(request);

            Assert.That(response.StatusCode, Is.EqualTo(System.Net.HttpStatusCode.BadRequest), response.Content);
        }

        [Test, Order(6)]
        public async Task EditNonExistingStory_ReturnsNotFoundMessage()
        {
            var request = new RestRequest($"Story/Edit/{MissingStoryId}", Method.Put)
                .AddJsonBody(new StoryDTO
                {
                    Title = "Non-existing story",
                    Description = "This story should not exist.",
                    Url = string.Empty
                });

            var response = await Client.ExecutePutAsync<ApiResponseDTO>(request);

            Assert.That(response.StatusCode, Is.EqualTo(System.Net.HttpStatusCode.NotFound), response.Content);
            Assert.That(response.Data?.Msg, Does.Contain("No spoilers..."));
        }

        [Test, Order(7)]
        public async Task DeleteNonExistingStory_ReturnsBadRequestMessage()
        {
            var request = new RestRequest($"Story/Delete/{MissingStoryId}", Method.Delete);
            var response = await Client.ExecuteAsync<ApiResponseDTO>(request);

            Assert.That(response.StatusCode, Is.EqualTo(System.Net.HttpStatusCode.BadRequest), response.Content);
            Assert.That(response.Data?.Msg, Is.EqualTo("Unable to delete this story spoiler!"));
        }

        private static RestClient Client => _client ??
            throw new InvalidOperationException("The API client has not been initialized.");

        private static string CreatedStoryId => StoryId ??
            throw new InvalidOperationException("The create-story test must run before this test.");

        private sealed class AuthenticationResponse
        {
            [JsonPropertyName("accessToken")]
            public string? AccessToken { get; set; }
        }
    }
}
