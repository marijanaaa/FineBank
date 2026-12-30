using System.Net;
using System.Net.Http.Json;

namespace FineBank.Presentation.WebApi.Tests.IntegrationTests.Api.Users;

[TestFixture]
public class SettingsTests : ApiTestBase
{
    [Test]
    public async Task Given_LoggedInUser_When_ProfileIsUpdated_Then_TheChangesArePersisted()
    {
        await GivenLoggedInUserAsync();

        var response = await UpdateProfileAsync(fullName: "Ana Updated", username: "ana.updated", phoneNumber: "+1 555 0100");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var me = await GetMeAsync(Browser);
        Assert.That(await me.Content.ReadAsStringAsync(), Does.Contain("Ana Updated").And.Contain("ana.updated").And.Contain("555 0100"));
    }

    [Test]
    public async Task Given_AUsernameAlreadyTakenByAnotherUser_When_ProfileIsUpdated_Then_ReturnsConflict()
    {
        using var otherBrowser = Api.CreateBrowser();
        await otherBrowser.PostAsJsonAsync(
            "/api/auth/register", new { fullName = "Ben Jones", email = "first@example.com", password = Password });
        (await otherBrowser.PostAsJsonAsync(
            "/api/auth/login", new { email = "first@example.com", password = Password })).EnsureSuccessStatusCode();
        (await otherBrowser.PatchAsJsonAsync(
            "/api/users/me", new { fullName = "Ben Jones", username = "ben-jones" })).EnsureSuccessStatusCode();
        await GivenLoggedInUserAsync();

        var response = await UpdateProfileAsync(username: "ben-jones");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Conflict));
    }

    [Test]
    public async Task Given_LoggedInUser_When_AProfilePictureIsUploaded_Then_ItIsStoredAsADataUrl()
    {
        await GivenLoggedInUserAsync();

        var response = await UploadProfilePictureAsync([137, 80, 78, 71], "image/png");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(await response.Content.ReadAsStringAsync(), Does.Contain("data:image/png;base64,"));
    }

    [Test]
    public async Task Given_LoggedInUser_When_AnUnsupportedFileIsUploaded_Then_ReturnsBadRequest()
    {
        await GivenLoggedInUserAsync();

        var response = await UploadProfilePictureAsync([1, 2, 3], "application/pdf");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
    }

    [Test]
    public async Task Given_AStoredProfilePicture_When_ItIsRemoved_Then_TheUserHasNoProfilePicture()
    {
        await GivenLoggedInUserAsync();
        await UploadProfilePictureAsync([137, 80, 78, 71], "image/png");

        var response = await Browser.DeleteAsync("/api/users/me/picture");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(await response.Content.ReadAsStringAsync(), Does.Contain("\"profilePictureUrl\":null"));
    }

    [Test]
    public async Task Given_TheCorrectOldPassword_When_PasswordIsChanged_Then_OnlyTheNewPasswordLogsIn()
    {
        const string newPassword = "a-brand-new-password";
        await GivenLoggedInUserAsync();

        var response = await ChangePasswordAsync(Password, newPassword);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));
        Assert.That((await LogInAsync()).StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
        Assert.That((await LogInAsync(newPassword)).StatusCode, Is.EqualTo(HttpStatusCode.OK));
    }

    [Test]
    public async Task Given_TheCurrentSession_When_PasswordIsChanged_Then_ThatSessionStaysSignedIn()
    {
        await GivenLoggedInUserAsync();

        await ChangePasswordAsync(Password, "a-brand-new-password");

        Assert.That((await GetMeAsync(Browser)).StatusCode, Is.EqualTo(HttpStatusCode.OK));
    }

    [Test]
    public async Task Given_TheWrongOldPassword_When_PasswordIsChanged_Then_ReturnsBadRequest()
    {
        await GivenLoggedInUserAsync();

        var response = await ChangePasswordAsync("wrong-old-password", "a-brand-new-password");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
    }

    private Task<HttpResponseMessage> UpdateProfileAsync(
        string fullName = "Ana Smith", string username = "ana.smith", string? phoneNumber = null) =>
        Browser.PatchAsJsonAsync("/api/users/me", new { fullName, username, phoneNumber });

    private Task<HttpResponseMessage> ChangePasswordAsync(string oldPassword, string newPassword) =>
        Browser.PostAsJsonAsync("/api/users/me/password", new { oldPassword, newPassword });

    private async Task<HttpResponseMessage> UploadProfilePictureAsync(byte[] bytes, string contentType)
    {
        using var content = new MultipartFormDataContent();
        var fileContent = new ByteArrayContent(bytes);
        fileContent.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue(contentType);
        content.Add(fileContent, "photo", "photo");
        return await Browser.PutAsync("/api/users/me/picture", content);
    }
}
