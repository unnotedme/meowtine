using System.Collections.Concurrent;
using System.Net;
using Microsoft.AspNetCore.Identity;

namespace Meowtine.Api;

// While you work on your own computer, nothing is really emailed.
// Messages wait here instead. Open /dev/emails to read them.
public class DevMailbox : IEmailSender<AppUser>
{
    private readonly ConcurrentQueue<(DateTime When, string To, string Subject, string Link)> messages = [];

    public Task SendConfirmationLinkAsync(AppUser user, string email, string link) =>
        Add(email, "Confirm your email", link);

    public Task SendPasswordResetLinkAsync(AppUser user, string email, string link) =>
        Add(email, "Choose a new password", link);

    public Task SendPasswordResetCodeAsync(AppUser user, string email, string code) => Task.CompletedTask;

    private Task Add(string email, string subject, string link)
    {
        messages.Enqueue((DateTime.Now, email, subject, link));
        return Task.CompletedTask;
    }

    public string ToHtml()
    {
        // The links arrive ready for HTML. Email addresses are typed by people, so make those safe.
        var rows = messages.Reverse().Select(m =>
            $"<p>{m.When:HH:mm:ss} to <b>{WebUtility.HtmlEncode(m.To)}</b><br><a href=\"{m.Link}\">{m.Subject}</a></p>");
        return "<!doctype html><title>Test emails</title><body style='font: 16px system-ui; padding: 16px'>"
            + "<h1>Test emails</h1>" + (messages.IsEmpty ? "<p>Nothing yet.</p>" : string.Concat(rows));
    }
}
