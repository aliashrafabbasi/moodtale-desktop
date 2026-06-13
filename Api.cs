using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;

namespace MoodTale;

// File 2/4 — HTTP client, session, shared core (OOP: Interface, Singleton, Inheritance)

public static class AppConfig
{
    public const string EnvVarName = "MOODTALE_API_URL";
    public const string FallbackLocalUrl = "http://127.0.0.1:8000";

    private static bool _envFileLoaded;

    public static string ResolveApiUrl()
    {
        LoadEnvFile();
        var fromEnv = Environment.GetEnvironmentVariable(EnvVarName);
        if (!string.IsNullOrWhiteSpace(fromEnv))
            return fromEnv.Trim().TrimEnd('/');

        return FallbackLocalUrl;
    }

    private static void LoadEnvFile()
    {
        if (_envFileLoaded) return;
        _envFileLoaded = true;

        foreach (var path in new[]
        {
            Path.Combine(AppContext.BaseDirectory, ".env"),
            Path.Combine(Directory.GetCurrentDirectory(), ".env"),
        })
        {
            if (!File.Exists(path)) continue;

            foreach (var line in File.ReadAllLines(path))
            {
                var trimmed = line.Trim();
                if (trimmed.Length == 0 || trimmed.StartsWith('#')) continue;

                var eq = trimmed.IndexOf('=');
                if (eq <= 0) continue;

                var key = trimmed[..eq].Trim();
                var value = trimmed[(eq + 1)..].Trim().Trim('"');
                Environment.SetEnvironmentVariable(key, value);
            }

            break;
        }
    }
}

// Singleton + Encapsulation
public sealed class Session
{
    private static readonly Lazy<Session> _instance = new(() => new Session());
    public static Session Instance => _instance.Value;

    public string? Token { get; private set; }
    public UserDto? User { get; private set; }

    private Session() { }

    public void SetLogin(string token, UserDto user) { Token = token; User = user; }
    public void Clear() { Token = null; User = null; }
}

public sealed class ApiException : Exception
{
    public ApiException(string message) : base(message) { }
}

// Interface — used for polymorphism
public interface IApiClient
{
    Task<T> GetAsync<T>(string path, bool auth = false);
    Task<T> PostAsync<T>(string path, object? body = null, bool auth = false);
    Task<T> DeleteAsync<T>(string path, bool auth = false);
}

public sealed class ApiClient : IApiClient
{
    private static readonly JsonSerializerOptions Json = new()
    {
        PropertyNameCaseInsensitive = true,
        PropertyNamingPolicy = JsonSnakeCase.Instance,
    };

    private readonly HttpClient _http;
    private readonly Func<string?> _token;

    public ApiClient(string baseUrl, Func<string?> token)
    {
        _token = token;
        _http = new HttpClient
        {
            BaseAddress = new Uri(baseUrl.TrimEnd('/') + "/"),
            Timeout = TimeSpan.FromMinutes(2),
        };
    }

    public Task<T> GetAsync<T>(string path, bool auth = false) =>
        Send<T>(HttpMethod.Get, path, null, auth);

    public Task<T> PostAsync<T>(string path, object? body = null, bool auth = false) =>
        Send<T>(HttpMethod.Post, path, body, auth);

    public Task<T> DeleteAsync<T>(string path, bool auth = false) =>
        Send<T>(HttpMethod.Delete, path, null, auth);

    private async Task<T> Send<T>(HttpMethod method, string path, object? body, bool auth)
    {
        using var req = new HttpRequestMessage(method, path.TrimStart('/'));

        if (auth)
        {
            var t = _token();
            if (string.IsNullOrWhiteSpace(t))
                throw new ApiException("Not logged in");
            req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", t);
        }

        if (body is not null)
            req.Content = JsonContent.Create(body, options: Json);

        using var res = await _http.SendAsync(req);
        var json = await res.Content.ReadAsStringAsync();

        if (!res.IsSuccessStatusCode)
        {
            using var doc = JsonDocument.Parse(json);
            var msg = doc.RootElement.TryGetProperty("error", out var err)
                && err.TryGetProperty("message", out var m)
                ? m.GetString() ?? "Request failed"
                : "Request failed";
            throw new ApiException(msg);
        }

        return JsonSerializer.Deserialize<T>(json, Json)
            ?? throw new ApiException("Could not parse response");
    }
}

internal sealed class JsonSnakeCase : JsonNamingPolicy
{
    public static JsonSnakeCase Instance { get; } = new();

    public override string ConvertName(string name)
    {
        if (string.IsNullOrEmpty(name)) return name;
        var sb = new StringBuilder(name.Length + 8);
        for (var i = 0; i < name.Length; i++)
        {
            var c = name[i];
            if (char.IsUpper(c)) { if (i > 0) sb.Append('_'); sb.Append(char.ToLowerInvariant(c)); }
            else sb.Append(c);
        }
        return sb.ToString();
    }
}

// Inheritance — all services extend this base class
public abstract class BaseService
{
    protected IApiClient Api { get; }
    protected BaseService(IApiClient api) => Api = api;
}

// Service registration (similar to backend app startup)
public static class AppServices
{
    private static string _baseUrl = AppConfig.ResolveApiUrl();

    public static IAuthService Auth { get; private set; } = null!;
    public static IChatService Chats { get; private set; } = null!;
    public static IMoodService Moods { get; private set; } = null!;
    public static string BaseUrl => _baseUrl;

    public static void Init(string? baseUrl = null)
    {
        _baseUrl = string.IsNullOrWhiteSpace(baseUrl)
            ? AppConfig.ResolveApiUrl()
            : baseUrl.Trim().TrimEnd('/');

        IApiClient api = new ApiClient(_baseUrl, () => Session.Instance.Token);
        Auth = new AuthService(api);
        Moods = new MoodService(api);
        Chats = new ChatService(api);
    }
}
