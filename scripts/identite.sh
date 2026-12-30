#!/bin/bash
# Seuls les motifs créés par le code de l'accueil sont utilisés.
set -eu
cd "$(dirname "$0")/.."
if [ -x "$PWD/.triforge/dotnet/dotnet" ]; then
    export DOTNET_ROOT="$PWD/.triforge/dotnet"
    export PATH="$DOTNET_ROOT:$PATH"
fi
export DOTNET_CLI_HOME="$PWD/.triforge/home"
export DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
dotnet run -c Release --project tests/Simulation.csproj -- --identite .triforge/identite
for name in icon banner; do
  magick ".triforge/identite/$name.ppm" -sample '400%' -strip "PNG24:Package/$name.png"
done
