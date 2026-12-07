using System.Net;
using System.Net.Http;
using WeLoveTraining.Services;
using WeLoveTraining.Services.Interfaces;

namespace WeLoveTraining.Tests;

public class HevyClientTests
{
    // Shapes from https://developers.hevy.com/openapi.json (examples trimmed).
    private const string WorkoutsJson = """
        {"page":1,"page_count":3,"workouts":[{"id":"w1","title":"Lower","routine_id":"r1","description":null,
        "start_time":"2026-12-01T12:00:00Z","end_time":"2026-12-01T13:00:00Z","updated_at":"2026-12-01T13:05:00Z","created_at":"2026-12-01T13:05:00Z",
        "exercises":[{"index":0,"title":"Squat (Barbell)","notes":null,"exercise_template_id":"D04AC939","superset_id":null,
        "sets":[{"index":0,"type":"warmup","weight_kg":20,"reps":10,"distance_meters":null,"duration_seconds":null,"rpe":null,"custom_metric":null},
        {"index":1,"type":"normal","weight_kg":42.5,"reps":8,"rpe":8.5}]}]}]}
        """;

    private sealed class FakeHandler(HttpStatusCode status, string body) : HttpMessageHandler
    {
        public HttpRequestMessage? Last { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Last = request;
            return Task.FromResult(new HttpResponseMessage(status) { Content = new StringContent(body) });
        }
    }

    private static (HevyClient Client, FakeHandler Handler) Make(HttpStatusCode status, string body, string key = "secret")
    {
        var handler = new FakeHandler(status, body);
        return (new HevyClient(() => key, new HttpClient(handler) { BaseAddress = new Uri("https://api.hevyapp.com/") }), handler);
    }

    [Fact]
    public async Task Workouts_page_is_read_with_the_key_and_keeps_the_raw_json()
    {
        var (client, handler) = Make(HttpStatusCode.OK, WorkoutsJson);

        var page = await client.GetWorkoutsAsync(1, TestContext.Current.CancellationToken);

        Assert.Equal("secret", handler.Last!.Headers.GetValues("api-key").Single());
        Assert.Equal("/v1/workouts?page=1&pageSize=10", handler.Last.RequestUri!.PathAndQuery);
        Assert.Equal((1, 3), (page.Page, page.PageCount));
        Assert.Equal(WorkoutsJson, page.Json);
        var workout = Assert.Single(page.Items);
        Assert.Equal("r1", workout.RoutineId);
        var sets = Assert.Single(workout.Exercises).Sets;
        Assert.Equal(("normal", 42.5, 8.0, 8.5), (sets[1].Type, sets[1].WeightKg, sets[1].Reps, sets[1].Rpe));
    }

    [Fact]
    public async Task Events_send_since_in_utc_and_read_both_kinds()
    {
        var (client, handler) = Make(HttpStatusCode.OK, """
            {"page":1,"page_count":1,"events":[{"type":"deleted","id":"w9","deleted_at":"2026-12-02T00:00:00Z"},
            {"type":"updated","workout":{"id":"w1","title":"Lower","start_time":"2026-12-01T12:00:00Z","end_time":"2026-12-01T13:00:00Z","updated_at":"2026-12-01T13:05:00Z","exercises":[]}}]}
            """);

        var page = await client.GetWorkoutEventsAsync(new DateTimeOffset(2026, 12, 1, 8, 0, 0, TimeSpan.FromHours(-5)), 2, TestContext.Current.CancellationToken);

        Assert.EndsWith("page=2&pageSize=10&since=2026-12-01T13%3A00%3A00Z", handler.Last!.RequestUri!.AbsoluteUri);
        Assert.Equal(("deleted", "w9"), (page.Items[0].Type, page.Items[0].Id));
        Assert.Equal("w1", page.Items[1].Workout!.Id);
    }

    [Fact]
    public async Task User_and_routines_and_templates_are_read()
    {
        var user = await Make(HttpStatusCode.OK, """{"data":{"id":"u","weight_unit":"lbs","is_pro":true}}""").Client.GetUserAsync(TestContext.Current.CancellationToken);
        Assert.Equal(new HevyUser(true, "lbs"), user);

        var routines = await Make(HttpStatusCode.OK, """
            {"page":1,"page_count":1,"routines":[{"id":"r1","title":"Lower A","folder_id":42,"updated_at":"2026-11-30T12:00:00Z","created_at":"2026-11-30T12:00:00Z",
            "exercises":[{"index":0,"title":"Squat (Barbell)","rest_seconds":90,"notes":"Demo: https://example.com","exercise_template_id":"D04AC939","superset_id":null,
            "sets":[{"index":0,"type":"normal","weight_kg":null,"reps":null,"rep_range":{"start":8,"end":12}}]}]}]}
            """).Client.GetRoutinesAsync(1, TestContext.Current.CancellationToken);
        var exercise = Assert.Single(Assert.Single(routines.Items).Exercises);
        Assert.Equal((90, new HevyRepRange(8, 12)), (exercise.RestSeconds, exercise.Sets[0].RepRange));

        var templates = await Make(HttpStatusCode.OK, """
            {"page":1,"page_count":1,"exercise_templates":[{"id":"D04AC939","title":"Squat (Barbell)","type":"weight_reps","primary_muscle_group":"quadriceps",
            "secondary_muscle_groups":["glutes"],"equipment":"barbell","is_custom":false,"thumbnail_url":"https://example.com/squat.jpg"}]}
            """).Client.GetExerciseTemplatesAsync(1, TestContext.Current.CancellationToken);
        Assert.Equal(new HevyExerciseTemplate("D04AC939", "Squat (Barbell)", "weight_reps", "quadriceps", "barbell", false, "https://example.com/squat.jpg"), Assert.Single(templates.Items));
    }

    [Theory]
    [InlineData(HttpStatusCode.Unauthorized, "refused the API key")]
    [InlineData(HttpStatusCode.Forbidden, "needs Hevy Pro")]
    [InlineData(HttpStatusCode.TooManyRequests, "Wait 5 minutes")]
    [InlineData(HttpStatusCode.BadGateway, "isn't answering")]
    [InlineData(HttpStatusCode.NotFound, "error (404)")]
    public async Task Failures_become_her_messages(HttpStatusCode status, string message)
    {
        var ex = await Assert.ThrowsAsync<HevyException>(() => Make(status, "{}").Client.GetUserAsync(TestContext.Current.CancellationToken));
        Assert.Contains(message, ex.Message);
    }

    [Theory]
    [InlineData("<html>maintenance</html>")]
    [InlineData("""{"page":1,"workouts":[]}""")]
    [InlineData("""{"page":1,"page_count":1,"workouts":{}}""")]
    public async Task Unexpected_bodies_are_refused(string body)
    {
        var ex = await Assert.ThrowsAsync<HevyException>(() => Make(HttpStatusCode.OK, body).Client.GetWorkoutsAsync(1, TestContext.Current.CancellationToken));
        Assert.Contains("doesn't understand", ex.Message);
    }

    [Fact]
    public async Task No_key_sends_nothing()
    {
        var (client, handler) = Make(HttpStatusCode.OK, WorkoutsJson, key: "");

        var ex = await Assert.ThrowsAsync<HevyException>(() => client.GetWorkoutsAsync(1, TestContext.Current.CancellationToken));

        Assert.Contains("Settings", ex.Message);
        Assert.Null(handler.Last);
    }
}
