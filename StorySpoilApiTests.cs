
using NUnit.Framework;
using RestSharp;
using RestSharp.Authenticators;
using System.Net;
using System.Text.Json;
using StorySpoil.ApiTests.DTOs;

namespace StorySpoil.ApiTests
{
    [TestFixture]
    [NonParallelizable]
    public class StorySpoilApiTests
    {
        private RestClient _client = null!;
        private string _accessToken = string.Empty;
        private static string? _storyId;

        private const string BaseUrl =
            "http://144.91.123.158:100";

        private const string Username = "VerTlse";
        private const string Password = "Test1234";

        [OneTimeSetUp]
        public async Task SetUp()
        {
            // Create a client for authentication
            using var loginClient = new RestClient(BaseUrl);

            // Prepare login request
            var loginRequest = new RestRequest(
                "/api/User/Authentication",
                Method.Post);

            loginRequest.AddJsonBody(new
            {
                userName = Username,
                password = Password
            });

            // Send login request
            var loginResponse =
                await loginClient.ExecuteAsync(loginRequest);

            // Verify login response
            Assert.That(
                loginResponse.StatusCode,
                Is.EqualTo(HttpStatusCode.OK),
                "Login failed. Check your credentials and API availability.");

            Assert.That(
                loginResponse.Content,
                Is.Not.Null.And.Not.Empty);

            // Extract JWT token
            using var json = JsonDocument.Parse(
                loginResponse.Content!);

            _accessToken = json.RootElement
                .GetProperty("accessToken")
                .GetString()!;

            Assert.That(_accessToken, Is.Not.Null.And.Not.Empty);

            // Configure authenticated RestClient
            var options = new RestClientOptions(BaseUrl)
            {
                Authenticator =
                    new JwtAuthenticator(_accessToken)
            };

            _client = new RestClient(options);
        }



        [Test, Order(0)]
        public void Authentication_ShouldProvideValidToken()

        {
            Assert.That(_accessToken, Is.Not.Null.And.Not.Empty);
        }


        [Test, Order(1)]
        public async Task CreateStory_WithRequiredFields_ShouldReturnCreated()
        {
            // Arrange
            var story = new StoryDTO
            {
                Title = "My Test Story " + Guid.NewGuid().ToString(),
                Description = "This is a story created by an automated API test.",
                Url = ""
            };

            var request = new RestRequest(
                "/api/Story/Create",
                Method.Post);

            request.AddJsonBody(story);

            // Act
            var response =
                await _client.ExecuteAsync<ApiResponseDTO>(request);

            // Assert
            Assert.That(response.StatusCode,
                Is.EqualTo(HttpStatusCode.Created),
                response.Content);

            Assert.That(response.Data, Is.Not.Null);

            Assert.That(response.Data!.StoryId,
                Is.Not.Null.And.Not.Empty);

            Assert.That(response.Data.Msg,
                Is.EqualTo("Successfully created!"));

            // Store the StoryId for subsequent tests
            _storyId = response.Data.StoryId;
        }


        [Test, Order(2)]
        public async Task EditStory_ShouldReturnSuccess()
        {
            // Arrange
            Assert.That(_storyId, Is.Not.Null.And.Not.Empty,
                "A story must be created before editing.");

            var editedStory = new StoryDTO
            {
                Title = "Edited Test Story",
                Description = "This story has been successfully edited.",
                Url = ""
            };

            var request = new RestRequest(
                "/api/Story/Edit/{storyId}",
                Method.Put);

            request.AddUrlSegment("storyId", _storyId!);
            request.AddJsonBody(editedStory);

            // Act
            var response =
                await _client.ExecuteAsync<ApiResponseDTO>(request);

            // Assert
            Assert.That(response.StatusCode,
                Is.EqualTo(HttpStatusCode.OK),
                response.Content);

            Assert.That(response.Data, Is.Not.Null);

            Assert.That(response.Data!.Msg,
                Is.EqualTo("Successfully edited"));
        }


        [Test, Order(3)]
        public async Task GetAllStories_ShouldReturnNonEmptyArray()
        {
            // Arrange
            var request = new RestRequest(
                "/api/Story/All",
                Method.Get);

            // Act
            var response = await _client.ExecuteAsync(request);

            // Assert
            Assert.That(response.StatusCode,
                Is.EqualTo(HttpStatusCode.OK),
                response.Content);

            Assert.That(response.Content,
                Is.Not.Null.And.Not.Empty);

            using var json = JsonDocument.Parse(response.Content!);

            Assert.That(json.RootElement.ValueKind,
                Is.EqualTo(JsonValueKind.Array));

            Assert.That(json.RootElement.GetArrayLength(),
                Is.GreaterThan(0));
        }



        [Test, Order(4)]
        public async Task DeleteStory_ShouldReturnSuccess()
        {
            // Arrange
            Assert.That(_storyId, Is.Not.Null.And.Not.Empty,
                "A story must be created before deleting.");

            var request = new RestRequest(
                "/api/Story/Delete/{storyId}",
                Method.Delete);

            request.AddUrlSegment("storyId", _storyId!);

            // Act
            var response =
                await _client.ExecuteAsync<ApiResponseDTO>(request);

            // Assert
            Assert.That(response.StatusCode,
                Is.EqualTo(HttpStatusCode.OK),
                response.Content);

            Assert.That(response.Data, Is.Not.Null);

            Assert.That(response.Data!.Msg,
                Is.EqualTo("Deleted successfully!"));
        }



        [Test, Order(5)]
        public async Task CreateStory_WithoutRequiredFields_ShouldReturnBadRequest()
        {
            // Arrange
            var story = new
            {
                url = ""
            };

            var request = new RestRequest(
                "/api/Story/Create",
                Method.Post);

            request.AddJsonBody(story);

            // Act
            var response = await _client.ExecuteAsync(request);

            // Assert
            Assert.That(response.StatusCode,
                Is.EqualTo(HttpStatusCode.BadRequest),
                response.Content);
        }


        [Test, Order(6)]
        public async Task EditNonExistingStory_ShouldReturnNotFound()
        {
            // Arrange
            string nonExistingStoryId = Guid.NewGuid().ToString();

            var story = new StoryDTO
            {
                Title = "Non-existing Test Story",
                Description = "Attempt to edit a story that does not exist.",
                Url = ""
            };

            var request = new RestRequest(
                "/api/Story/Edit/{storyId}",
                Method.Put);

            request.AddUrlSegment("storyId", nonExistingStoryId);
            request.AddJsonBody(story);

            // Act
            var response =
                await _client.ExecuteAsync<ApiResponseDTO>(request);

            // Assert
            Assert.That(response.StatusCode,
                Is.EqualTo(HttpStatusCode.NotFound),
                response.Content);

            Assert.That(response.Data, Is.Not.Null);

            Assert.That(response.Data!.Msg,
                Does.StartWith("No spoilers"));
        }


        [Test, Order(7)]
        public async Task DeleteNonExistingStory_ShouldReturnBadRequest()
        {
            // Arrange
            string nonExistingStoryId = Guid.NewGuid().ToString();

            var request = new RestRequest(
                "/api/Story/Delete/{storyId}",
                Method.Delete);

            request.AddUrlSegment("storyId", nonExistingStoryId);

            // Act
            var response =
                await _client.ExecuteAsync<ApiResponseDTO>(request);

            // Assert
            Assert.That(response.StatusCode,
                Is.EqualTo(HttpStatusCode.BadRequest),
                response.Content);

            Assert.That(response.Data, Is.Not.Null);

            Assert.That(response.Data!.Msg,
                Is.EqualTo("Unable to delete this story spoiler!"));
        }


        [OneTimeTearDown]
        public void TearDown()
        {
            _client?.Dispose();
        }



    }
}

