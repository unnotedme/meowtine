using Microsoft.AspNetCore.Components;

namespace Meowtine.UI;

// What the account screens share: the fields, their errors, and sending.
public abstract class AccountScreen : GameScreen
{
    [Inject] protected AccountService Account { get; set; } = default!;

    protected string email = "", password = "";
    protected string emailError = "", passwordError = "", formError = "";
    protected bool busy;

    protected static string NewPasswordHint => $"Use at least {AccountRules.ShortestPassword} characters.";

    // Runs one request. The button is off while it runs, so it can't be sent twice.
    // Gives back true when it worked.
    protected async Task<bool> SendAsync(Func<Task<string?>> request)
    {
        busy = true;
        formError = "";
        formError = await request() ?? "";
        busy = false;
        return formError == "";
    }
}
