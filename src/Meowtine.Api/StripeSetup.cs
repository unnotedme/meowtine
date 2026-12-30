using Stripe;

namespace Meowtine.Api;

// Chooses who takes the payments, using the settings.
public static class StripeSetup
{
    public static IPayments ChoosePayments(IConfiguration settings)
    {
        var key = settings["Stripe:SecretKey"];
        if (string.IsNullOrWhiteSpace(key)) return new PretendPayments();

        // Real keys start with sk_live_. They stay blocked until the market is ready for real money.
        if (!key.StartsWith("sk_test_") && !key.StartsWith("rk_test_"))
            throw new InvalidOperationException(
                "Stripe:SecretKey must be a test key. Test keys start with sk_test_ or rk_test_.");

        var options = new StripeClientOptions { ApiKey = key };
        if (settings["Stripe:ApiBase"] is { } address) options.ApiBase = address; // a stand-in for Stripe, for tests

        return new StripePayments(new StripeClient(options), settings["PublicUrl"]!);
    }
}
