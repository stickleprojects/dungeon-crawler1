#!/usr/bin/env bash
# Stores the Claude subscription token that .github/workflows/refine.yml needs. Run it in your own terminal: only the
# owner may set a secret, and only the owner's label starts a refinement.
# Usage: tools/issues/set-refine-token.sh [issue number to refine again]
set -euo pipefail

REPO=stickleprojects/dungeon-crawler1
OWNER=stickleprojects
SECRET=CLAUDE_CODE_OAUTH_TOKEN
LABEL=refine
issue=${1:-}

if [[ -n $issue && ! $issue =~ ^[0-9]+$ ]]; then
    echo "Not an issue number: $issue" >&2
    exit 1
fi

login=$(gh api user --jq .login 2>/dev/null) || login=
if [[ $login != "$OWNER" ]]; then
    echo "gh must be signed in as $OWNER (it is: ${login:-an app, or nobody}). Run this outside a Claude session." >&2
    exit 1
fi

echo "Step 1: sign in, then copy the token that is printed."
claude setup-token

echo
echo "Step 2: paste the token printed above (it starts sk-ant-oat; nothing shows as you paste), then press Enter."
gh secret set "$SECRET" --repo "$REPO"

if [[ -n $issue ]]; then
    # Removing and adding the label is what starts the workflow again.
    gh issue edit "$issue" --repo "$REPO" --remove-label "$LABEL"
    gh issue edit "$issue" --repo "$REPO" --add-label "$LABEL"
    echo "Refinement of #$issue started: https://github.com/$REPO/issues/$issue"
fi
