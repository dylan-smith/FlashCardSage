#!/usr/bin/env bash
# Removes the npm overrides from android/package.json, for the Android overrides check workflow, and resolves the
# lock file again without them. The overrides move packages Bubblewrap brings in past versions with known
# vulnerabilities, so they're needed for as long as npm audit reports a package without them that it doesn't
# report with them. (It reports some either way, which have no fix and whose alerts are dismissed.) Writes
# needed=true or false to $GITHUB_OUTPUT, and leaves package.json and package-lock.json edited for
# open-cleanup-pr.sh. Fails if there are no overrides, so the check doesn't report them as removable before
# they're there. Runs from android/.
set -euo pipefail

if [ "$(npm pkg get overrides)" = "{}" ]; then
  echo "::error::android/package.json has no overrides, so there's nothing to check."
  exit 1
fi

# The names of the packages npm audit reports, one a line. npm audit fails when it reports any, and a failed
# request leaves no list of them, which fails here.
vulnerable_packages() {
  npm audit --package-lock-only --json >"$1.json" || true
  node -e '
    const { vulnerabilities } = JSON.parse(require("node:fs").readFileSync(process.argv[1], "utf8"))
    console.log(Object.keys(vulnerabilities).sort().join("\n"))
  ' "$1.json" >"$1"
}

temp="${RUNNER_TEMP:-/tmp}"
vulnerable_packages "$temp/audit-with-overrides.txt"

npm pkg delete overrides
npm install --package-lock-only --ignore-scripts
git diff --stat

vulnerable_packages "$temp/audit-without-overrides.txt"
added=$(comm -13 "$temp/audit-with-overrides.txt" "$temp/audit-without-overrides.txt")

if [ -z "$added" ]; then
  echo "needed=false" >>"$GITHUB_OUTPUT"
else
  echo "::notice::Without the overrides, the Android project generator has vulnerable packages it doesn't have with them:" $added
  echo "needed=true" >>"$GITHUB_OUTPUT"
fi
