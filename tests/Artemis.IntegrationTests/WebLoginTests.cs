using System.Net;
using System.Text.RegularExpressions;
using Artemis.Infrastructure.Identity;
using Artemis.Infrastructure.Persistence;
using Artemis.Infrastructure.Seeders;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Artemis.IntegrationTests;

[Trait("Category", "SqlServer")]
public class WebLoginTests(IdentityWebFixture fixture) : IClassFixture<IdentityWebFixture>
{
    [Theory]
    [InlineData("admin", "Administrador")]
    [InlineData("cajero", "Cajero")]
    [InlineData("cliente", "Cliente")]
    public async Task Active_web_user_reaches_only_their_home(string userName, string role)
    {
        using var client = fixture.CreateClient();
        using var login = await LoginAsync(client, userName, fixture.Password);
        Assert.Equal(HttpStatusCode.Redirect, login.StatusCode);

        using var index = await client.GetAsync("/");
        Assert.Equal($"/Home/{role}", index.Headers.Location?.OriginalString);
        using var home = await client.GetAsync(index.Headers.Location);
        Assert.Equal(HttpStatusCode.OK, home.StatusCode);
        Assert.Contains($"Home de {role}", await home.Content.ReadAsStringAsync());
    }

    [Theory]
    [InlineData("comercio", "no tiene permisos")]
    [InlineData("inactivo", "inactiva")]
    public async Task Restricted_user_receives_no_session(string userName, string expectedMessage)
    {
        using var client = fixture.CreateClient();
        using var response = await LoginAsync(client, userName, fixture.Password);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var html = WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync());
        Assert.Contains(expectedMessage, html);
        using var home = await client.GetAsync("/Home/Cliente");
        Assert.Equal(HttpStatusCode.Redirect, home.StatusCode);
        Assert.Equal("/Account/Login", home.Headers.Location?.AbsolutePath);
    }

    [Fact]
    public async Task Invalid_password_does_not_create_a_session_or_echo_the_password()
    {
        using var client = fixture.CreateClient();
        const string invalidPassword = "Not-the-password-1!";
        using var response = await LoginAsync(client, "admin", invalidPassword);
        var html = WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync());
        Assert.Contains("Los datos de acceso son inválidos.", html);
        Assert.DoesNotContain(invalidPassword, html);
        using var home = await client.GetAsync("/Home/Administrador");
        Assert.Equal(HttpStatusCode.Redirect, home.StatusCode);
    }

    [Fact]
    public async Task Login_post_without_antiforgery_token_is_rejected()
    {
        using var client = fixture.CreateClient();
        using var response = await client.PostAsync("/Account/Login",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["UserName"] = "admin",
                ["Password"] = fixture.Password
            }));
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Direct_url_to_another_roles_home_is_denied()
    {
        using var client = fixture.CreateClient();
        using var login = await LoginAsync(client, "cajero", fixture.Password);
        Assert.Equal(HttpStatusCode.Redirect, login.StatusCode);
        using var response = await client.GetAsync("/Home/Administrador");
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/Account/AccessDenied", response.Headers.Location?.AbsolutePath);
        using var denied = await client.GetAsync(response.Headers.Location);
        Assert.Equal(HttpStatusCode.Forbidden, denied.StatusCode);
    }

    [Fact]
    public async Task Authenticated_user_is_redirected_away_from_login()
    {
        using var client = fixture.CreateClient();
        using var login = await LoginAsync(client, "admin", fixture.Password);
        Assert.Equal(HttpStatusCode.Redirect, login.StatusCode);
        using var response = await client.GetAsync("/Account/Login");
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/", response.Headers.Location?.OriginalString);
    }

    [Fact]
    public async Task Logout_requires_a_post_and_invalidates_the_session()
    {
        using var client = fixture.CreateClient();
        using var login = await LoginAsync(client, "cliente", fixture.Password);
        Assert.Equal(HttpStatusCode.Redirect, login.StatusCode);
        using var get = await client.GetAsync("/Account/Logout");
        Assert.Equal(HttpStatusCode.MethodNotAllowed, get.StatusCode);
        using var missingToken = await client.PostAsync("/Account/Logout", new StringContent(""));
        Assert.Equal(HttpStatusCode.BadRequest, missingToken.StatusCode);

        var token = await GetAntiforgeryTokenAsync(client, "/Home/Cliente");
        using var logout = await client.PostAsync("/Account/Logout",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = token
            }));
        Assert.Equal(HttpStatusCode.Redirect, logout.StatusCode);
        using var home = await client.GetAsync("/Home/Cliente");
        Assert.Equal(HttpStatusCode.Redirect, home.StatusCode);
        Assert.Equal("/Account/Login", home.Headers.Location?.AbsolutePath);
    }

    [Fact]
    public async Task Deactivation_invalidates_an_existing_session_on_the_next_request()
    {
        using var client = fixture.CreateClient();
        using var login = await LoginAsync(client, "admin-api", fixture.Password);
        Assert.Equal(HttpStatusCode.Redirect, login.StatusCode);
        await using var scope = fixture.Factory.Services.CreateAsyncScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var user = await users.FindByNameAsync("admin-api");
        Assert.NotNull(user);
        user.IsActive = false;
        Assert.True((await users.UpdateAsync(user)).Succeeded);
        try
        {
            using var response = await client.GetAsync("/Home/Administrador");
            Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
            Assert.Equal("/Account/Login", response.Headers.Location?.AbsolutePath);
        }
        finally
        {
            user.IsActive = true;
            Assert.True((await users.UpdateAsync(user)).Succeeded);
        }
    }

    [Fact]
    public async Task Seeding_twice_does_not_duplicate_users_or_reset_passwords()
    {
        await using var scope = fixture.Factory.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<ArtemisDbContext>();
        var count = await context.Users.CountAsync();
        await scope.ServiceProvider.GetRequiredService<DevelopmentIdentitySeeder>()
            .SeedAsync($"Different-Aa1!{Guid.NewGuid():N}");
        Assert.Equal(count, await context.Users.CountAsync());
        Assert.Equal(4, await context.Roles.CountAsync());
        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var user = await users.FindByNameAsync("admin");
        Assert.NotNull(user);
        Assert.True(await users.CheckPasswordAsync(user, fixture.Password));
    }

    private static async Task<HttpResponseMessage> LoginAsync(
        HttpClient client, string userName, string password)
    {
        var token = await GetAntiforgeryTokenAsync(client, "/Account/Login");
        return await client.PostAsync("/Account/Login",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["UserName"] = userName,
                ["Password"] = password,
                ["__RequestVerificationToken"] = token
            }));
    }

    private static async Task<string> GetAntiforgeryTokenAsync(HttpClient client, string path)
    {
        using var response = await client.GetAsync(path);
        response.EnsureSuccessStatusCode();
        var html = await response.Content.ReadAsStringAsync();
        var match = Regex.Match(html,
            "name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"");
        Assert.True(match.Success, "Expected an antiforgery token in the HTML form.");
        return WebUtility.HtmlDecode(match.Groups[1].Value);
    }
}
