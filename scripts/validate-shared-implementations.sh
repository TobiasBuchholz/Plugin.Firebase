#!/usr/bin/env bash
set -euo pipefail

repo_root="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
project="$repo_root/scripts/shared-implementation-compatibility/SharedImplementationCompatibility.csproj"

# Requires the Release build of src/Auth for net10.0-android and net10.0-ios.
dotnet run --project "$project" -c Release -- "$repo_root/src"

echo "Validated net10.0 interface implementations against the Android and iOS assemblies."
