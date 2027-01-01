namespace Meowtine.UI;

// What the screens may show here. The browser and the phone app are a little different.
//   Phone:     has reminders, and says "this phone" instead of "this browser".
//   No market: Apple only lets apps sell things like fish through its own payments, not Stripe.
//   No download link: a phone app has no downloads folder.
public record Device(bool IsPhone);
