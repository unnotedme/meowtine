#!/bin/bash
# Passes Stripe's test messages on to Meowtine on this Mac, so refunds and disputes reach the fish.
# Leave it open while you test payments. Press Ctrl+C to stop.
# Run it:  bash tools/stripe-listen.sh

cd "$(dirname "$0")/.." || exit 1

address="localhost:5129/api/stripe/webhook"

events="checkout.session.completed,checkout.session.async_payment_succeeded"
events="$events,refund.created,refund.updated,refund.failed"
events="$events,charge.dispute.created,charge.dispute.updated,charge.dispute.closed"
events="$events,charge.dispute.funds_withdrawn,charge.dispute.funds_reinstated"

if ! command -v stripe > /dev/null; then
    echo "Stripe's command-line tool is missing. Install it with: npm install -g @stripe/cli"
    exit 1
fi

# The settings you saved for the server, kept outside this folder.
if ! settings=$(dotnet user-secrets list --project src/Meowtine.Api); then
    echo "Couldn't read the saved settings:"
    echo "$settings"
    exit 1
fi
saved() { printf '%s\n' "$settings" | sed -n "s/^$1 = //p"; }

key=$(saved "Stripe:SecretKey")
case "$key" in
    sk_test_*|rk_test_*) ;;
    "") echo "There is no Stripe key yet. Save one first with: bash tools/stripe-key.sh"; exit 1 ;;
    *)  echo "The saved Stripe key is not a test key, so nothing was started."; exit 1 ;;
esac

# Stripe's tool reads the key from here, so you don't need "stripe login".
export STRIPE_API_KEY="$key"

# Stripe signs each message. The server needs this secret to check the signature.
secret=$(stripe listen --print-secret 2> /dev/null)
case "$secret" in
    whsec_*) ;;
    *) echo "Stripe didn't answer. Check your internet connection, and that the saved key still works."; exit 1 ;;
esac

restart=no
if [ "$secret" != "$(saved "Stripe:WebhookSecret")" ]; then
    if ! printf '{"Stripe:WebhookSecret":"%s"}' "$secret" | dotnet user-secrets set --project src/Meowtine.Api > /dev/null; then
        echo "The signing secret could not be saved."
        exit 1
    fi
    echo "Saved Stripe's signing secret for the server."
    restart=yes
fi

# Knock on the server's door without a signature. "400" means it is listening for Stripe.
case "$(curl -s -o /dev/null -w '%{http_code}' --max-time 5 -X POST "http://$address")" in
    000) echo "The server isn't running yet. Start it in another Terminal tab." ;;
    400) [ "$restart" = yes ] && echo "Restart the server now, so it uses the new secret." ;;
    *)   echo "Restart the server now, so it starts listening for Stripe." ;;
esac

echo "Connecting to Stripe..."
stripe listen --events "$events" --forward-to "$address" 2>&1 |
    while IFS= read -r line; do
        case "$line" in
            *whsec_*) echo "Ready. Leave this open. Press Ctrl+C to stop." ;; # hides the secret
            *)        printf '%s\n' "$line" ;;
        esac
    done
echo "Stopped. Stripe's messages no longer reach Meowtine."
