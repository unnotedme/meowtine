# Meowtine

A habit tracker with a cat, written in C# with Blazor.

## Run it

Open Docker Desktop first. Then start the database, which only this computer can reach:

```bash
docker compose up -d
```

And start the server, which also serves the app:

```bash
dotnet watch --project src/Meowtine.Api
```

Then open http://localhost:5129. The page updates when you save a file. Press Ctrl+C to stop.

While you work on it, two things are pretend:

- **Emails** are not sent. Read them at http://localhost:5129/dev/emails.
- **Payments** in the fish market take no money. See below.

## Test payments with Stripe

Without a key, the market has its own pretend checkout. With a Stripe **test** key, it uses Stripe's real payment page, still without real money.

1. Make an account at https://dashboard.stripe.com/register and copy the test **secret** key (`sk_test_…`) from https://dashboard.stripe.com/test/apikeys
2. Save the key. It is kept outside this folder, so it can't be shared by accident.

```bash
bash tools/stripe-key.sh
```

3. Restart the server. Pay with card 4242 4242 4242 4242, any future date and any CVC.

To go back to the pretend checkout:

```bash
dotnet user-secrets remove "Stripe:SecretKey" --project src/Meowtine.Api
```

Live keys are refused on purpose for now.

### Messages from Stripe

Stripe tells the server when something happens to a payment. Two things only work while those messages can get in:

- Fish arrive even if someone pays and closes the page before coming back.
- Fish go back after a refund or a dispute.

On your own computer, Stripe's command-line tool passes the messages on. Install it once:

```bash
npm install -g @stripe/cli
```

Then run this in its own Terminal tab, and leave it open while you test payments:

```bash
bash tools/stripe-listen.sh
```

It uses the key you already saved, so you don't need to log in. The first time, and after you change the key, it asks you to restart the server.

Messages sent while it is closed don't arrive. If you make a refund then, the fish stay until another message about the same payment comes in.

### Refunds

Refund a payment in Stripe's dashboard, not in Meowtine. The fish follow the money:

| What happened | The fish |
|---|---|
| Full refund | All of them go back |
| Part refund | The same share goes back |
| Dispute opened or lost | All of them go back |
| Dispute won, or a refund that failed | They return to the player |

If the fish were already spent, the balance goes below zero. The player keeps their things and earns the fish back. The rule is in `MoneyBack.cs`.

## The iPhone app

It shows the same screens as the browser, and it can send reminders. It works without the server. Only accounts and backup need it.

You need Xcode 26.3 and about 3 GB of free space. Install Microsoft's iPhone tools once. It asks for your Mac's password:

```bash
sudo dotnet workload install maui-ios --version 10.0.108
```

Keep that version number. Newer versions need a newer Xcode.

Tell your Mac to use Xcode, also once:

```bash
sudo xcode-select -s /Applications/Xcode.app
```

Then open the app in the iPhone simulator:

```bash
dotnet build src/Meowtine.Phone -t:Run
```

A few things are different from the browser, and `Device.cs` lists them. There is no fish market in the app, because Apple wants its own payments for things like that.

### How reminders work

After every change, `ReminderPlanner.cs` lists the reminders for the next seven days, and the phone sends them by itself. It leaves out habits that are done, napping or in quiet hours. If nobody opens the app for a week, the reminders stop.

## Change the database

After changing a class in `Rows.cs` or `AppDb.cs`, make a migration. The server applies it when it starts.

```bash
dotnet tool restore
```

```bash
dotnet ef migrations add DescribeYourChange --project src/Meowtine.Api
```

## Test it

```bash
dotnet test
```

GitHub also runs these tests on every upload. The instructions are in `.github/workflows/tests.yml`, and the results are in the repository's **Actions** tab.

## Where things are

| Folder | What is in it |
|---|---|
| `src/Meowtine.Core` | The rules: fish, habits, cats, shop. No screens. Start with `Game.cs`. |
| `src/Meowtine.UI` | Everything you see. `Pages` are screens, `Parts` are shared pieces, `Layout` is the frame. |
| `src/Meowtine.Web` | Runs the app in a browser and saves on the device. |
| `src/Meowtine.Phone` | The iPhone app: saves to a file, stays logged in and sends reminders. |
| `src/Meowtine.Api` | The server: accounts, backup, the fish market and the database. Start with `Program.cs`. |
| `tools` | Small scripts for Stripe: saving the test key and passing its messages on. |
| `tests` | Automatic checks for the rules and the screens. |

## Done and still to do

- Done: guest play (plan stages 1 to 4), accounts and backup (5), a fish market with test payments and refunds
- Next: putting it online (6), phone app and reminders (7), sounds and polish (8)
- Before the market can take real money: a verified Stripe account, the webhook at its real address, tax, terms, a privacy policy, and allowing live keys in `StripeSetup.cs` and `Program.cs`
