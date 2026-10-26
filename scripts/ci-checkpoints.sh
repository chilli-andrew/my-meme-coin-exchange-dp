#!/usr/bin/env bash
# Runs the checks on the checked-out commit (such as a pull request), on main,
# then on each Checkpoint on course: the commits from main to course, oldest
# first. Passes when course is missing or has no Checkpoints.
set -euo pipefail

head=$(git rev-parse HEAD)
main=$(git rev-parse origin/main)
commits=("$head")
if [[ "$main" != "$head" ]]; then
  commits+=("$main")
fi
if git rev-parse --verify --quiet origin/course >/dev/null; then
  while IFS= read -r commit; do
    if [[ "$commit" != "$head" ]]; then
      commits+=("$commit")
    fi
  done < <(git rev-list --reverse origin/main..origin/course)
else
  echo "There is no course branch yet, so there are no Checkpoints to check."
fi

for commit in "${commits[@]}"; do
  echo "::group::$(git log -1 --format='%h %s' "$commit")"
  # Only main's very first commit, from before the app, has nothing to check.
  if ! git cat-file -e "$commit:package.json" 2>/dev/null; then
    echo "This commit has no app yet, so there is nothing to check."
    echo "::endgroup::"
    continue
  fi
  # A clean checkout: -x also removes bin/, obj/, node_modules/ and data.db,
  # so each commit restores its own .NET and npm packages from scratch.
  git checkout --quiet --force --detach "$commit"
  git clean -fdx --quiet
  npm ci
  npm run verify
  npm run db:reset
  echo "::endgroup::"
done
