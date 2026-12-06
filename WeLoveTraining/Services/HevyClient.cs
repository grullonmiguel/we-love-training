using System.Globalization;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using WeLoveTraining.Helpers;
using WeLoveTraining.Services.Interfaces;

namespace WeLoveTraining.Services;

/// <summary>Hevy API v1 (https://developers.hevy.com/openapi.json), with the personal key in the api-key header.</summary>
public sealed class HevyClient : IHevyClient
{
    private static readonly JsonSerializerOptions Json = new() { PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower };

    private const string NotUnderstood = "Hevy sent data the app doesn't understand.";

    private readonly Func<string> _apiKey;
    private readonly HttpClient _http;

    public HevyClient(ISettingsService settings)
        : this(() => Secrets.Unprotect(settings.Current.HevyApiKeyProtected),
               new HttpClient { BaseAddress = new Uri("https://api.hevyapp.com/"), Timeout = TimeSpan.FromSeconds(30) })
    {
    }

    /// <summary>Sends through <paramref name="http"/>, which must have its base address set (tests use a fake handler).</summary>
    public HevyClient(Func<string> apiKey, HttpClient http)
    {
        _apiKey = apiKey;
        _http = http;
    }

    public async Task<HevyUser> GetUserAsync(CancellationToken cancellationToken = default)
    {
        var json = await GetAsync("v1/user/info", cancellationToken);
        return Parse(json, root => Read<HevyUser>(root.GetProperty("data")));
    }

    public Task<HevyPage<HevyWorkout>> GetWorkoutsAsync(int page, CancellationToken cancellationToken = default) =>
        GetPageAsync<HevyWorkout>($"v1/workouts?page={page}&pageSize=10", "workouts", cancellationToken);

    public Task<HevyPage<HevyWorkoutEvent>> GetWorkoutEventsAsync(DateTimeOffset since, int page, CancellationToken cancellationToken = default) =>
        GetPageAsync<HevyWorkoutEvent>(
            $"v1/workouts/events?page={page}&pageSize=10&since={Uri.EscapeDataString(since.ToUniversalTime().ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture))}",
            "events",
            cancellationToken);

    public Task<HevyPage<HevyRoutine>> GetRoutinesAsync(int page, CancellationToken cancellationToken = default) =>
        GetPageAsync<HevyRoutine>($"v1/routines?page={page}&pageSize=10", "routines", cancellationToken);

    public Task<HevyPage<HevyExerciseTemplate>> GetExerciseTemplatesAsync(int page, CancellationToken cancellationToken = default) =>
        GetPageAsync<HevyExerciseTemplate>($"v1/exercise_templates?page={page}&pageSize=100", "exercise_templates", cancellationToken);

    private async Task<HevyPage<T>> GetPageAsync<T>(string path, string listName, CancellationToken cancellationToken)
    {
        var json = await GetAsync(path, cancellationToken);
        return Parse(json, root => new HevyPage<T>(
            root.GetProperty("page").GetInt32(),
            root.GetProperty("page_count").GetInt32(),
            Read<List<T>>(root.GetProperty(listName)),
            json));
    }

    /// <summary>Any shape Hevy didn't promise (missing field, wrong type, not JSON) becomes one message for her.</summary>
    private static T Parse<T>(string json, Func<JsonElement, T> read)
    {
        try
        {
            using var document = JsonDocument.Parse(json);
            return read(document.RootElement);
        }
        catch (Exception ex) when (ex is JsonException or KeyNotFoundException or InvalidOperationException or FormatException)
        {
            throw new HevyException(NotUnderstood, ex);
        }
    }

    private static T Read<T>(JsonElement element) => element.Deserialize<T>(Json) ?? throw new JsonException();

    private async Task<string> GetAsync(string path, CancellationToken cancellationToken)
    {
        var key = _apiKey();
        if (string.IsNullOrWhiteSpace(key))
        {
            throw new HevyException("Add your Hevy API key in Settings first.");
        }

        using var request = new HttpRequestMessage(HttpMethod.Get, path);
        request.Headers.Add("api-key", key);
        try
        {
            using var response = await _http.SendAsync(request, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                throw new HevyException(Explain(response.StatusCode));
            }

            return await response.Content.ReadAsStringAsync(cancellationToken);
        }
        catch (Exception ex) when (ex is HttpRequestException || (ex is TaskCanceledException && !cancellationToken.IsCancellationRequested))
        {
            throw new HevyException("Hevy couldn't be reached. Check the internet connection and try again.", ex);
        }
    }

    private static string Explain(HttpStatusCode status) => status switch
    {
        HttpStatusCode.Unauthorized => "Hevy refused the API key. Copy it again from Hevy's developer settings.",
        HttpStatusCode.Forbidden => "Hevy says this account can't use the API. The API needs Hevy Pro.",
        HttpStatusCode.TooManyRequests => "Too many requests to Hevy. Wait 5 minutes and try again.",
        >= HttpStatusCode.InternalServerError => "Hevy isn't answering right now. Try again later.",
        _ => $"Hevy returned an error ({(int)status}).",
    };
}
