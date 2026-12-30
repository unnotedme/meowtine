using System.Net;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;

namespace Meowtine.Api;

public record ForgotRequest(string Email);
public record ResetRequest(Guid Id, string Code, string NewPassword);
public record ChangePasswordRequest(string Current, string New);
public record DeleteRequest(string Password);

// Everything under /api/account.
public static class AccountEndpoints
{
    public static void MapAccount(this WebApplication app)
    {
        var account = app.MapGroup("/api/account");

        account.MapIdentityApi<AppUser>(); // register, login and more, made by Microsoft

        account.MapPost("/logout", async (SignInManager<AppUser> signIn) =>
        {
            await signIn.SignOutAsync();
            return Results.Ok();
        });

        // Always answers OK, so nobody can use it to find out who has an account.
        account.MapPost("/forgot", async (ForgotRequest request, UserManager<AppUser> users,
            IEmailSender<AppUser> email, IConfiguration settings) =>
        {
            var user = await users.FindByEmailAsync(request.Email);
            if (user is not null)
            {
                var token = await users.GeneratePasswordResetTokenAsync(user);
                var code = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token));
                var link = $"{settings["PublicUrl"]}/new-password?id={user.Id}&code={code}";
                await email.SendPasswordResetLinkAsync(user, user.Email!, WebUtility.HtmlEncode(link));
            }

            return Results.Ok();
        });

        account.MapPost("/reset", async (ResetRequest request, UserManager<AppUser> users) =>
        {
            var user = await users.FindByIdAsync(request.Id.ToString());
            if (user is null) return Results.BadRequest();

            string token;
            try
            {
                token = Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(request.Code));
            }
            catch (FormatException)
            {
                return Results.BadRequest(); // the link was cut short
            }

            var result = await users.ResetPasswordAsync(user, token, request.NewPassword);
            if (!result.Succeeded) return Results.BadRequest();

            // Opening the link proves the email is theirs, so let them straight back in.
            user.EmailConfirmed = true;
            user.LockoutEnd = null;
            user.AccessFailedCount = 0;
            await users.UpdateAsync(user);
            return Results.Ok();
        });

        account.MapPost("/password", async (ChangePasswordRequest request, ClaimsPrincipal who,
            UserManager<AppUser> users, SignInManager<AppUser> signIn) =>
        {
            var user = await users.GetUserAsync(who);
            if (user is null) return Results.Unauthorized();

            var result = await users.ChangePasswordAsync(user, request.Current, request.New);
            if (!result.Succeeded) return Results.BadRequest();

            await signIn.RefreshSignInAsync(user); // stay logged in on this device
            return Results.Ok();
        }).RequireAuthorization();

        account.MapPost("/delete", async (DeleteRequest request, ClaimsPrincipal who,
            UserManager<AppUser> users, SignInManager<AppUser> signIn) =>
        {
            var user = await users.GetUserAsync(who);
            if (user is null) return Results.Unauthorized();
            if (!await users.CheckPasswordAsync(user, request.Password)) return Results.BadRequest();

            await users.DeleteAsync(user); // the database removes everything that belongs to them
            await signIn.SignOutAsync();
            return Results.Ok();
        }).RequireAuthorization();
    }
}
