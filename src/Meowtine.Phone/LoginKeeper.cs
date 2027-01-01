using System.Net.Http.Headers;

namespace Meowtine.Phone;

// The server gives out a cookie when you log in. A browser remembers it by itself, but an app
// has to do that. This adds the cookie to every request, and keeps it in the phone's locked safe.
public class LoginKeeper : DelegatingHandler
{
    private const string Name = "meowtine"; // the cookie's name, from Program.cs in Meowtine.Api

    private string? cookie;
    private bool opened;

    // Not the usual HttpClientHandler: on an iPhone that one hides the login cookie from this class.
    public LoginKeeper() : base(new SocketsHttpHandler { UseCookies = false }) { }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken stop)
    {
        if (!opened)
        {
            cookie = await SecureStorage.GetAsync(Name);
            opened = true;
        }

        if (cookie is not null) request.Headers.Add("Cookie", $"{Name}={cookie}");

        var response = await base.SendAsync(request, stop);
        if (NewCookie(response.Headers) is { } value)
        {
            if (value == "") Forget(); // logged out
            else await SecureStorage.SetAsync(Name, cookie = value);
        }

        return response;
    }

    public void Forget()
    {
        cookie = null;
        opened = true;
        SecureStorage.Remove(Name);
    }

    // The header looks like "meowtine=abc123; expires=...; path=/". Only the middle part matters.
    private static string? NewCookie(HttpResponseHeaders headers) =>
        headers.TryGetValues("Set-Cookie", out var all)
            ? all.LastOrDefault(c => c.StartsWith(Name + "="))?.Split(';')[0][(Name.Length + 1)..]
            : null;
}
