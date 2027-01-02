#!/usr/bin/env bash
# Proves that the mistakes the types and settings of Game.Core are there to stop do fail its build: each case below is compiled
# into Game.Core on its own and must fail with the code given. Breaks if a warning is no longer an error, an id loses its type,
# or a switch gets away with a missing value. It builds Game.Core once per case, and once without a case first.
set -euo pipefail

cd "$(dirname "$0")/../.."
project=src/Game.Core
probe=$project/DeliberateCompileError.cs
[[ ! -e $probe ]] || { echo "$probe is in the way" >&2; exit 2; }
trap 'rm -f "$probe"' EXIT

build() { dotnet build "$project" --nologo -v quiet 2>&1; }

build > /dev/null || { echo "$project does not build without a probe" >&2; exit 1; }

# expect <code> <what> <members of a class>
failed=0
expect() {
  local code=$1 what=$2 members=$3 output
  printf 'using Game.Core.Entities;\nusing Game.Core.Maps;\nnamespace Game.Core;\nstatic class DeliberateCompileError\n{\n%s\n}\n' "$members" > "$probe"
  if output=$(build); then
    echo "FAIL: $what built" >&2; failed=1
  elif ! grep -q "error $code:" <<< "$output"; then
    echo "FAIL: $what failed without $code:" >&2; grep ' error ' <<< "$output" >&2 || echo "$output" >&2; failed=1
  else
    echo "ok: $what is $code"
  fi
}

expect CS8509 "a switch expression that misses a value" \
  'internal static int Of(Facing facing) => facing switch { Facing.North => 1, Facing.East => 2, Facing.South => 3 };'
expect CS8846 "a missing value behind a when arm" \
  'internal static int Of(Facing facing, bool any) => facing switch { Facing.North => 1, Facing.East => 2, Facing.South => 3, var other when any => 4 };'
expect IDE0010 "a switch statement that misses a value" \
  'internal static void Of(Facing facing) { switch (facing) { case Facing.North: break; default: break; } }'
expect CS1503 "an item id given as an entity id" \
  'internal static bool Of(World world) => world.Submit(new OpenChest(TypeTables.TorchItem)).Accepted;'
expect CS1503 "a bare number given as an entity id" \
  'internal static bool Of(World world) => world.Submit(new OpenChest(1)).Accepted;'
expect VOG009 "an id made from nothing" \
  'internal static EntityId Of() => default;'

exit "$failed"
