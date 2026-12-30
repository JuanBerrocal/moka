
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Moka.Models;
using Moka.DTOs;
using Moka.Tests.Infrastructure;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace Moka.Tests.Controllers
{
    public class AuthControllerTests
    {
        private const string TestEmail = "test@moka.com";
        private const string TestPassword = "Test123!Password";

        [Fact]
        public async Task Login_ReturnsOk_WhenCredentialsAreValid()
        {
            using var factory = new CustomWebApplicationFactory();
            await factory.InitializeDatabaseAsync();

            await CreateUserAsync(factory);

            using var client = factory.CreateClient();

            var response = await client.PostAsJsonAsync(
                "/api/Auth/login",
                new LoginDto
                {
                    Email = TestEmail,
                    Password = TestPassword
                });

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);

            var json = await response.Content.ReadFromJsonAsync<JsonElement>();

            Assert.True(json.TryGetProperty("accessToken", out var token));
            Assert.False(string.IsNullOrWhiteSpace(token.GetString()));
        }

        [Fact]
        public async Task Login_ReturnsUnauthorized_WhenPasswordIsIncorrect()
        {
            using var factory = new CustomWebApplicationFactory();
            await factory.InitializeDatabaseAsync();

            await CreateUserAsync(factory);

            using var client = factory.CreateClient();

            var response = await client.PostAsJsonAsync(
                "/api/Auth/login",
                new LoginDto
                {
                    Email = TestEmail,
                    Password = "WrongPassword123!"
                });

            Assert.Equal(
                HttpStatusCode.Unauthorized,
                response.StatusCode);
        }

        [Fact]
        public async Task GetStores_ReturnsUnauthorized_WhenTokenIsMissing()
        {
            using var factory = new CustomWebApplicationFactory(
                requireAuthentication: true);

            await factory.InitializeDatabaseAsync();

            using var client = factory.CreateClient();

            var response = await client.GetAsync("/api/Store");

            Assert.Equal(
                HttpStatusCode.Unauthorized,
                response.StatusCode);
        }

        [Fact]
        public async Task GetStores_ReturnsOk_WhenTokenIsValid()
        {
            using var factory = new CustomWebApplicationFactory(
                requireAuthentication: true);

            await factory.InitializeDatabaseAsync();

            await CreateUserAsync(factory);

            using var client = factory.CreateClient();

            var token = await GetAccessTokenAsync(client);

            client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", token);

            var response = await client.GetAsync("/api/Store");

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }
        [Fact]
        public async Task GetStores_ReturnsUnauthorized_WhenUserIsDeactivated()
        {
            using var factory = new CustomWebApplicationFactory(
                requireAuthentication: true);

            await factory.InitializeDatabaseAsync();

            // 1. Create an active user.
            await CreateUserAsync(factory);

            using var client = factory.CreateClient();

            // 2. Log in and obtain a JWT.
            var token = await GetAccessTokenAsync(client);

            // 3. Deactivate the user.
            await using (var scope = factory.Services.CreateAsyncScope())
            {
                var userManager = scope.ServiceProvider
                    .GetRequiredService<UserManager<ApplicationUser>>();

                var user = await userManager.FindByEmailAsync(TestEmail);

                Assert.NotNull(user);

                user.IsActive = false;

                var result = await userManager.UpdateAsync(user);

                Assert.True(
                    result.Succeeded,
                    string.Join("; ", result.Errors.Select(e => e.Description)));
            }

            // 4. Reuse the original JWT.
            client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", token);

            // 5. Verify that access is rejected.
            var response = await client.GetAsync("/api/Store");

            Assert.Equal(
                HttpStatusCode.Unauthorized,
                response.StatusCode);
        }

        private static async Task CreateUserAsync(
            CustomWebApplicationFactory factory)
        {
            await using var scope = factory.Services.CreateAsyncScope();

            var userManager = scope.ServiceProvider
                .GetRequiredService<UserManager<ApplicationUser>>();

            var user = new ApplicationUser
            {
                UserName = TestEmail,
                Email = TestEmail,
                EmailConfirmed = true,
                IsActive = true
            };

            var result = await userManager.CreateAsync(
                user,
                TestPassword);

            Assert.True(
                result.Succeeded,
                string.Join("; ", result.Errors.Select(e => e.Description)));
        }

        private static async Task<string> GetAccessTokenAsync(
            HttpClient client)
        {
            var response = await client.PostAsJsonAsync(
                "/api/Auth/login",
                new LoginDto
                {
                    Email = TestEmail,
                    Password = TestPassword
                });

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);

            var json = await response.Content.ReadFromJsonAsync<JsonElement>();

            return json.GetProperty("accessToken").GetString()
                ?? throw new InvalidOperationException(
                    "Access token was not returned.");
        }
    }
}
