#!/usr/bin/env bash
# PreToolUse hook: block hand edits to existing EF migrations and generated files.
# Migration chain is only ever extended (real pugling.db must survive); generated files
# are rewritten by tests/tools, so a manual edit is lost or corrupts the contract.
# New migration files (not yet on disk) are allowed; exit 2 feeds the reason back to Claude.
set -uo pipefail

input=$(cat)
file=$(printf '%s' "$input" | python -c "import sys,json; print(json.load(sys.stdin).get('tool_input',{}).get('file_path',''))" 2>/dev/null || true)
norm=${file//'\'//}

case "$norm" in
  */Data/Migrations/*)
    # Creating a new migration file is fine; touching an existing one is not.
    if [ -e "$file" ]; then
      echo "Blocked: existing EF migration/snapshot '$norm'. Extend the chain with 'dotnet dotnet-ef migrations add <Name>' instead." >&2
      exit 2
    fi
    ;;
  */docs/openapi/v1.json|*/OpenApi/openapi-examples.generated.json|*/docs/api-examples/*)
    echo "Blocked: '$norm' is generated (tests/tooling rewrite it). Change the source and regenerate." >&2
    exit 2
    ;;
esac
exit 0
