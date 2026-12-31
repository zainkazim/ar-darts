#!/bin/sh
# Compiles the scoring rules without Unity and tests them. Uses the C# compiler that ships with Windows.
cd "$(dirname "$0")/.." || exit 1
out="$(mktemp -d)"
CSC="${CSC:-/c/Windows/Microsoft.NET/Framework64/v4.0.30319/csc.exe}"
"$CSC" -nologo -out:"$(cygpath -w "$out/test.exe")" 'Assets\Scripts\DartboardLayout.cs' 'Tests\LayoutTest.cs' && "$out/test.exe"
