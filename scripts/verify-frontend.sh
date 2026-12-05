#!/usr/bin/env bash

set -Eeuo pipefail

ROOT_DIR="$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")/.." && pwd)"
cd "$ROOT_DIR"

if ! command -v npm >/dev/null 2>&1; then
    printf 'Error: npm is required but was not found.\n' >&2
    exit 1
fi

printf '%s\n' 'Running frontend verification.'
npm run typecheck
npm run lint
npm run format:check
npm audit --audit-level=high
npm test
npm run build
npm run test:e2e

printf '%s\n' 'Frontend verification passed.'
