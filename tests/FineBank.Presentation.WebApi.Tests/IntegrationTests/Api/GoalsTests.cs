using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace FineBank.Presentation.WebApi.Tests.IntegrationTests.Api;

[TestFixture]
public class GoalsTests : ApiTestBase
{
    private ApiFactory _api = null!;

    private HttpClient _browser = null!;

    [OneTimeSetUp]
    public void StartApi() => _api = new ApiFactory(TestDatabase.ConnectionString);

    [OneTimeTearDown]
    public async Task StopApi() => await _api.DisposeAsync();

    [SetUp]
    public async Task LogInAndUseOwnClock()
    {
        _browser = _api.CreateBrowser();
        await _browser.PostAsJsonAsync(
            "/api/auth/register", new { fullName = "Ana Smith", email = Email, password = Password });
        await _browser.PostAsJsonAsync("/api/auth/login", new { email = Email, password = Password });
    }

    [TearDown]
    public void CloseOwnBrowser() => _browser.Dispose();

    [Test]
    public async Task Given_NoGoalYet_When_RequestingTheGoal_Then_ItIsZeroAndEditable()
    {
        var goal = await GetAsync("/api/goals");

        Assert.That(Decimal(goal, "targetAmount"), Is.Zero);
        Assert.That(Decimal(goal, "presentAmount"), Is.Zero);
        Assert.That(goal.GetProperty("isEditable").GetBoolean(), Is.True);
        Assert.That(goal.GetProperty("previousMonth").ValueKind, Is.EqualTo(JsonValueKind.Null));
    }

    [Test]
    public async Task Given_AGoal_When_ItIsSetAndRequestedAgain_Then_TheNewValuesComeBack()
    {
        await SetGoalAsync(1000, 250);

        var goal = await GetAsync("/api/goals");

        Assert.That(Decimal(goal, "targetAmount"), Is.EqualTo(1000));
        Assert.That(Decimal(goal, "presentAmount"), Is.EqualTo(250));
    }

    [TestCase(0, 10)]
    [TestCase(-5, 10)]
    [TestCase(1000, -1)]
    public async Task Given_AnInvalidAmount_When_TheGoalIsSet_Then_ReturnsBadRequest(decimal target, decimal present)
    {
        var response = await SetGoalAsync(target, present);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
    }

    [Test]
    public async Task Given_ANewMonthStarts_When_TheGoalIsRequested_Then_TheTargetIsCopiedAndProgressResets()
    {
        await SetGoalAsync(1000, 600);
        _api.Clock.Advance(TimeSpan.FromDays(32));
        await _browser.PostAsJsonAsync("/api/auth/login", new { email = Email, password = Password });

        var goal = await GetAsync("/api/goals");

        Assert.That(Decimal(goal, "targetAmount"), Is.EqualTo(1000));
        Assert.That(Decimal(goal, "presentAmount"), Is.Zero);
        Assert.That(Decimal(goal.GetProperty("previousMonth"), "targetAmount"), Is.EqualTo(1000));
        Assert.That(Decimal(goal.GetProperty("previousMonth"), "presentAmount"), Is.EqualTo(600));
    }

    [Test]
    public async Task Given_APastMonthWithNoGoal_When_ItIsRequested_Then_ItIsZeroAndNotEditable()
    {
        var today = DateOnly.FromDateTime(_api.Clock.GetUtcNow().UtcDateTime);
        var lastMonth = today.AddMonths(-1).ToString("yyyy-MM-dd");

        var goal = await GetAsync($"/api/goals?month={lastMonth}");

        Assert.That(Decimal(goal, "targetAmount"), Is.Zero);
        Assert.That(goal.GetProperty("isEditable").GetBoolean(), Is.False);
    }

    [Test]
    public async Task Given_AnotherUsersGoal_When_RequestingTheGoal_Then_ItIsNotIncluded()
    {
        await SetGoalAsync(1000, 600);
        using var otherBrowser = _api.CreateBrowser();
        var otherEmail = $"other-{Email}";
        await otherBrowser.PostAsJsonAsync(
            "/api/auth/register", new { fullName = "Ben Smith", email = otherEmail, password = Password });
        await otherBrowser.PostAsJsonAsync("/api/auth/login", new { email = otherEmail, password = Password });

        var goal = await otherBrowser.GetFromJsonAsync<JsonElement>("/api/goals");

        Assert.That(Decimal(goal, "targetAmount"), Is.Zero);
    }

    [Test]
    public async Task Given_NoLogin_When_TheGoalIsRequested_Then_ReturnsUnauthorized()
    {
        using var guest = _api.CreateBrowser();

        var response = await guest.GetAsync("/api/goals");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    [Test]
    public async Task Given_NoLimitsSet_When_CategoryLimitsAreRequested_Then_AllSixCategoriesComeBackEmpty()
    {
        var limits = (await GetAsync("/api/goals/category-limits")).GetProperty("limits").EnumerateArray().ToList();

        Assert.That(limits, Has.Count.EqualTo(6));
        Assert.That(limits.All(x => x.GetProperty("amount").ValueKind == JsonValueKind.Null), Is.True);
    }

    [Test]
    public async Task Given_ALimit_When_ItIsSetAndRequestedAgain_Then_OnlyThatCategoryHasIt()
    {
        await _browser.PatchAsJsonAsync("/api/goals/category-limits/Food", new { amount = 300 });

        var limits = (await GetAsync("/api/goals/category-limits")).GetProperty("limits").EnumerateArray().ToList();

        var food = limits.Single(x => x.GetProperty("category").GetString() == "Food");
        Assert.That(Decimal(food, "amount"), Is.EqualTo(300));
        Assert.That(
            limits.Where(x => x.GetProperty("category").GetString() != "Food")
                .All(x => x.GetProperty("amount").ValueKind == JsonValueKind.Null),
            Is.True);
    }

    [TestCase("Food", 0)]
    [TestCase("Food", -1)]
    [TestCase("Income", 100)]
    public async Task Given_AnInvalidLimit_When_ItIsSet_Then_ReturnsBadRequest(string category, decimal amount)
    {
        var response = await _browser.PatchAsJsonAsync(
            $"/api/goals/category-limits/{category}", new { amount });

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
    }

    private Task<HttpResponseMessage> SetGoalAsync(decimal target, decimal present) =>
        _browser.PatchAsJsonAsync("/api/goals", new { targetAmount = target, presentAmount = present });

    private Task<JsonElement> GetAsync(string path) => _browser.GetFromJsonAsync<JsonElement>(path);

    private static decimal Decimal(JsonElement element, string property) => element.GetProperty(property).GetDecimal();
}
