using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Meowtine.Core;

namespace Meowtine.UI;

// How the last backup went.
public enum Backup { NotYet, Saved, Offline, LoggedOut, Problem }

// Talks to the server. Each method gives back an error to show, or nothing when it worked.
public class AccountService(HttpClient http)
{
    public const string OfflineText = "Can't reach Meowtine. Check your internet and try again.";
    private const string ProblemText = "Something went wrong on our side. Try again in a minute.";

    public Task<string?> RegisterAsync(string email, string password) =>
        PostAsync("register", new { email, password }, (_, text) =>
            text.Contains("Duplicate") ? "That email already has an account. Log in instead."
            : text.Contains("InvalidEmail") ? "Check the email. It should look like name@example.com."
            : ProblemText);

    public Task<string?> LogInAsync(string email, string password) =>
        PostAsync("login?useCookies=true", new { email, password }, (_, text) =>
            text.Contains("LockedOut")
                ? "Too many tries. Wait 5 minutes, or reset your password."
                : "That email and password don't match. Try again, or reset your password.");

    public Task<string?> LogOutAsync() => PostAsync("logout", new { }, (_, _) => ProblemText);

    public Task<string?> ForgotAsync(string email) => PostAsync("forgot", new { email }, (_, _) => ProblemText);

    public Task<string?> ResetAsync(Guid id, string code, string newPassword) =>
        PostAsync("reset", new { id, code, newPassword }, (_, _) =>
            "This link is too old or was already used. Ask for a new one.");

    public Task<string?> ChangePasswordAsync(string current, string @new) =>
        PostAsync("password", new { current, @new }, WrongPassword);

    public Task<string?> DeleteAsync(string password) => PostAsync("delete", new { password }, WrongPassword);

    // Sends the save, and gets back the one combined with other devices.
    public async Task<(Backup Result, SaveFile? Save)> BackUpAsync(SaveFile save)
    {
        try
        {
            var response = await http.PostAsJsonAsync("api/save", save);
            if (response.StatusCode == HttpStatusCode.Unauthorized) return (Backup.LoggedOut, null);
            if (!response.IsSuccessStatusCode) return (Backup.Problem, null);
            return (Backup.Saved, await response.Content.ReadFromJsonAsync<SaveFile>());
        }
        catch (Exception e) when (IsOffline(e))
        {
            return (Backup.Offline, null);
        }
        catch (JsonException)
        {
            return (Backup.Problem, null); // the answer did not come from Meowtine
        }
    }

    private static string WrongPassword(HttpStatusCode status, string text) =>
        status == HttpStatusCode.Unauthorized
            ? "You've been logged out. Log in again first."
            : "That password isn't right. Try again.";

    private async Task<string?> PostAsync(string address, object body, Func<HttpStatusCode, string, string> explain)
    {
        try
        {
            var response = await http.PostAsJsonAsync($"api/account/{address}", body);
            if (response.IsSuccessStatusCode) return null;

            return response.StatusCode is HttpStatusCode.BadRequest or HttpStatusCode.Unauthorized
                ? explain(response.StatusCode, await response.Content.ReadAsStringAsync())
                : ProblemText;
        }
        catch (Exception e) when (IsOffline(e))
        {
            return OfflineText;
        }
    }

    // A server that takes too long counts as offline too.
    private static bool IsOffline(Exception e) => e is HttpRequestException or TaskCanceledException;
}
