#!/bin/bash
# Saves your Stripe TEST key on this Mac, outside the project folder.
# Nothing shows while you paste it, so it can't end up in a screenshot or your history.
# Run it:  bash tools/stripe-key.sh

cd "$(dirname "$0")/.." || exit 1

printf 'Paste your Stripe test key, then press Return (nothing will show): '
read -rs key
echo
key="${key//[[:space:]]/}"

case "$key" in
    sk_test_*|rk_test_*) ;;
    pk_*)      echo "That is the publishable key. Copy the SECRET key instead. It starts with sk_test_"; exit 1 ;;
    sk_live_*|rk_live_*) echo "That key takes real money, so it was not saved. Use the one that starts with sk_test_"; exit 1 ;;
    *)         echo "That doesn't look like a Stripe test key. It should start with sk_test_"; exit 1 ;;
esac

# Ask Stripe if the key works. The key goes in through a pipe, so other programs can't see it.
status=$(printf 'user = "%s:"\n' "$key" |
    curl -s -o /dev/null -w '%{http_code}' --max-time 20 --config - 'https://api.stripe.com/v1/checkout/sessions?limit=1')
case "$status" in
    200) echo "Stripe accepted the key." ;;
    401) echo "Stripe doesn't know this key, so it was not saved. Copy it again."; exit 1 ;;
    403) echo "This restricted key needs permission to write Checkout Sessions. It was not saved."; exit 1 ;;
    *)   echo "Couldn't reach Stripe to check the key. Saving it anyway." ;;
esac

if printf '{"Stripe:SecretKey":"%s"}' "$key" | dotnet user-secrets set --project src/Meowtine.Api > /dev/null; then
    echo "Saved. Restart the server to use it."
else
    echo "The key could not be saved."
    exit 1
fi
