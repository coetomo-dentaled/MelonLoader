#!/usr/bin/env bash
# Usage: run.sh <directory containing a Linux x64 build of MelonLoader.dll (net6)>
set -euo pipefail
loader="$(cd "$1" && pwd)"
test_dir="$(cd "$(dirname "$0")" && pwd)"
scratch="$(mktemp -d)"
trap 'rm -rf "$scratch"' EXIT
mkdir "$scratch/found" "$scratch/missing"
${CC:-cc} -shared -nostdlib "$test_dir/fixture.c" -o "$scratch/found/GameAssembly.so"
${CC:-cc} -shared -nostdlib -DMISSING "$test_dir/fixture.c" -o "$scratch/missing/GameAssembly.so"
dotnet build "$test_dir/InjectorHelpersSetup.csproj" --nologo -v q -p:LoaderDir="$loader" \
    -p:BaseIntermediateOutputPath="$scratch/obj/" -o "$scratch/bin"
run() { LD_LIBRARY_PATH="$scratch/$1" dotnet "$scratch/bin/InjectorHelpersSetup.dll" "$2" "$3"; }
run missing false throws # reproduces the issue without the fix
run missing true skipped
run found true hooked
