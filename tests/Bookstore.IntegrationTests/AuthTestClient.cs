using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Bookstore.IntegrationTests;

public sealed class AuthTestClient : IDisposable
{
    public const string CsrfHeaderName = "X-CSRF-TOKEN";

    private readonly bool _ownsFactory;

    private AuthTestClient(TestAppFactory factory, HttpClient client, bool ownsFactory)
    {
        Factory = factory;
        Client = client;
        _ownsFactory = ownsFactory;
    }

    public TestAppFactory Factory { get; }
    public HttpClient Client { get; }

    public AuthTestClient CreateSecondaryClient()
    {
        var client = Factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            HandleCookies = true
        });
        return new AuthTestClient(Factory, client, ownsFactory: false);
    }

    public static AuthTestClient Create(
        string environment = "Development",
        Dictionary<string, string?>? overrides = null,
        string? adminEmail = null,
        string? adminPassword = null,
        Action<IWebHostBuilder>? configureWebHost = null)
    {
        var settings = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase)
        {
            ["Database:ApplyMigrationsOnStartup"] = "true",
            ["SeedData:Enabled"] = "false",
            ["RateLimiting:Auth:PermitLimit"] = "1000",
            ["RateLimiting:Auth:WindowSeconds"] = "60",
            ["Cors:AllowedOrigins:0"] = "http://localhost:5173"
        };

        if (!string.IsNullOrWhiteSpace(adminEmail))
        {
            settings["Admin:Email"] = adminEmail;
        }

        if (!string.IsNullOrWhiteSpace(adminPassword))
        {
            settings["Admin:Password"] = adminPassword;
        }

        if (overrides is not null)
        {
            foreach (var pair in overrides)
            {
                settings[pair.Key] = pair.Value;
            }
        }

        var factory = new TestAppFactory(environment, settings, configureWebHost: configureWebHost);
        var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            HandleCookies = true
        });

        return new AuthTestClient(factory, client, ownsFactory: true);
    }

    public async Task<string> GetCsrfTokenAsync()
    {
        var response = await Client.GetAsync("/api/v1/auth/csrf");
        response.EnsureSuccessStatusCode();

        var payload = await response.Content.ReadFromJsonAsync<JsonElement>();
        var token = payload.GetProperty("token").GetString();
        Assert.False(string.IsNullOrWhiteSpace(token));
        return token!;
    }

    public async Task<HttpResponseMessage> SendJsonAsync(
        HttpMethod method,
        string path,
        object? body = null,
        string? csrfToken = null,
        bool useCsrf = true)
    {
        var token = useCsrf ? csrfToken ?? await GetCsrfTokenAsync() : csrfToken;
        using var request = new HttpRequestMessage(method, path);
        if (body is not null)
        {
            request.Content = JsonContent.Create(body);
        }

        if (token is not null)
        {
            request.Headers.TryAddWithoutValidation(CsrfHeaderName, token);
        }

        return await Client.SendAsync(request);
    }

    public Task<HttpResponseMessage> PostJsonAsync(
        string path,
        object? body = null,
        string? csrfToken = null,
        bool useCsrf = true)
    {
        return SendJsonAsync(HttpMethod.Post, path, body, csrfToken, useCsrf);
    }

    public Task<HttpResponseMessage> PutJsonAsync(
        string path,
        object? body = null,
        string? csrfToken = null,
        bool useCsrf = true)
    {
        return SendJsonAsync(HttpMethod.Put, path, body, csrfToken, useCsrf);
    }

    public Task<HttpResponseMessage> PatchJsonAsync(
        string path,
        object? body = null,
        string? csrfToken = null,
        bool useCsrf = true)
    {
        return SendJsonAsync(HttpMethod.Patch, path, body, csrfToken, useCsrf);
    }

    public Task<HttpResponseMessage> DeleteAsync(
        string path,
        string? csrfToken = null,
        bool useCsrf = true)
    {
        return SendJsonAsync(HttpMethod.Delete, path, null, csrfToken, useCsrf);
    }

    public async Task<HttpResponseMessage> PostMultipartFileAsync(
        string path,
        string fieldName,
        byte[] content,
        string fileName,
        string contentType,
        string? csrfToken = null,
        bool useCsrf = true)
    {
        var token = useCsrf ? csrfToken ?? await GetCsrfTokenAsync() : csrfToken;
        using var request = new HttpRequestMessage(HttpMethod.Post, path);
        var form = new MultipartFormDataContent();
        var fileContent = new ByteArrayContent(content);
        fileContent.Headers.ContentType = new MediaTypeHeaderValue(contentType);
        form.Add(fileContent, fieldName, fileName);
        request.Content = form;

        if (token is not null)
        {
            request.Headers.TryAddWithoutValidation(CsrfHeaderName, token);
        }

        return await Client.SendAsync(request);
    }

    public Task<HttpResponseMessage> RegisterAsync(
        string fullName,
        string email,
        string password,
        string? csrfToken = null,
        bool useCsrf = true)
    {
        return PostJsonAsync(
            "/api/v1/auth/register",
            new { fullName, email, password },
            csrfToken,
            useCsrf);
    }

    public Task<HttpResponseMessage> LoginAsync(
        string email,
        string password,
        bool rememberMe = false,
        string? csrfToken = null,
        bool useCsrf = true)
    {
        return PostJsonAsync(
            "/api/v1/auth/login",
            new { email, password, rememberMe },
            csrfToken,
            useCsrf);
    }

    public Task<HttpResponseMessage> LogoutAsync(string? csrfToken = null, bool useCsrf = true)
    {
        return PostJsonAsync("/api/v1/auth/logout", null, csrfToken, useCsrf);
    }

    public Task<HttpResponseMessage> GetMeAsync()
    {
        return Client.GetAsync("/api/v1/auth/me");
    }

    public void Dispose()
    {
        Client.Dispose();
        if (_ownsFactory)
        {
            Factory.Dispose();
        }
    }

    public static string[] GetSetCookieHeaders(HttpResponseMessage response)
    {
        return response.Headers.TryGetValues("Set-Cookie", out var values)
            ? values.ToArray()
            : [];
    }

    public static async Task<JsonElement> AssertProblemAsync(
        HttpResponseMessage response,
        HttpStatusCode expectedStatus)
    {
        Assert.Equal(expectedStatus, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);

        var payload = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal((int)expectedStatus, payload.GetProperty("status").GetInt32());
        Assert.False(string.IsNullOrWhiteSpace(payload.GetProperty("title").GetString()));
        return payload;
    }
}
