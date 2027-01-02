#!/usr/bin/env bash
# Sets up what .github/workflows/board-status.yml needs: the `project-board` environment, open to `main` only, and its
# PROJECT_TOKEN secret (docs/adr/167-project-board-token.md). Run it in your own terminal: only the owner may do this.
# Usage: tools/issues/set-project-token.sh [--backfill]   (--backfill places the open issues now)
set -euo pipefail

REPO=stickleprojects/dungeon-crawler1
OWNER=stickleprojects
ENVIRONMENT=project-board
BRANCH=main
SECRET=PROJECT_TOKEN
WORKFLOW=board-status.yml

if [[ $# -gt 1 || (-n ${1:-} && $1 != --backfill) ]]; then
    echo "Unknown argument: $*" >&2
    exit 1
fi

login=$(gh api user --jq .login 2>/dev/null) || login=
if [[ $login != "$OWNER" ]]; then
    echo "gh must be signed in as $OWNER (it is: ${login:-an app, or nobody}). Run this outside a Claude session." >&2
    exit 1
fi

echo "Step 1: the $ENVIRONMENT environment, for runs on $BRANCH only."
gh api --method PUT "repos/$REPO/environments/$ENVIRONMENT" --silent --input - <<'JSON'
{"deployment_branch_policy": {"protected_branches": false, "custom_branch_policies": true}}
JSON
policies="repos/$REPO/environments/$ENVIRONMENT/deployment-branch-policies"
others=$(gh api "$policies" --jq ".branch_policies[].name | select(. != \"$BRANCH\")")
if [[ -n $others ]]; then
    echo "The environment also lets these run: $others. Remove them in the repository's settings, then run again." >&2
    exit 1
fi
if [[ -z $(gh api "$policies" --jq ".branch_policies[] | select(.name == \"$BRANCH\") | .name") ]]; then
    gh api --method POST "$policies" -f name="$BRANCH" -f type=branch --silent
fi

echo
echo "Step 2: create the token at https://github.com/settings/tokens/new (a classic token, not a fine-grained one)."
echo "  Tick the 'project' scope and nothing else. Set an expiry date, and note it."
echo
echo "Step 3: paste the token (it starts ghp_; nothing shows as you paste), then press Enter."
gh secret set "$SECRET" --env "$ENVIRONMENT" --repo "$REPO"

echo
if [[ ${1:-} == --backfill ]]; then
    gh workflow run "$WORKFLOW" --repo "$REPO" --ref "$BRANCH"
    echo "Backfill started: https://github.com/$REPO/actions/workflows/$WORKFLOW"
else
    echo "To place the open issues now: gh workflow run $WORKFLOW --repo $REPO"
fi
