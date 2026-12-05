#!/usr/bin/env bash

set -Eeuo pipefail

ROOT_DIR="$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")/.." && pwd)"
cd "$ROOT_DIR"

if ! git rev-parse --git-dir >/dev/null 2>&1; then
    printf '%s\n' 'Git hooks were not installed because this directory is not a Git worktree.'
    exit 0
fi

git config core.hooksPath .githooks
printf '%s\n' 'Git hooks configured through .githooks.'
