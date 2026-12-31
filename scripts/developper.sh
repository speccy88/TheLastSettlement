#!/bin/bash
# L'outil local est prioritaire. Sur une nouvelle machine, le SDK du PATH convient.
set -eu
cd "$(dirname "$0")/.."
if [ -x "$PWD/.triforge/dotnet/dotnet" ]; then
    export DOTNET_ROOT="$PWD/.triforge/dotnet"
    export PATH="$DOTNET_ROOT:$PATH"
elif [ -n "${DOTNET_ROOT:-}" ]; then
    export PATH="$DOTNET_ROOT:$PATH"
fi
if ! command -v dotnet >/dev/null 2>&1; then
    echo 'Il faut le SDK .NET 9 pour compiler. Le paquet ne nécessite que le lanceur Triforge.' >&2
    exit 1
fi
export DOTNET_CLI_HOME="$PWD/.triforge/home"
export DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1 PYTHONDONTWRITEBYTECODE=1
case "${1:-tests}" in
    tests)
        dotnet run -c Release --project tests/Simulation.csproj
        ;;
    build)
        dotnet build
        ;;
    run)
        profil="$PWD/.triforge/jeu-dev"
        mkdir -p "$profil"
        if [ ! -e "$profil/settings.json" ]; then cp scripts/settings.json "$profil/settings.json"; fi
        dotnet run --no-launch-profile -- --profile "$profil"
        ;;
    publier)
        dotnet publish -p:PublishProfile=Triforge
        paquet="TheLastSettlement-1.1.0.tfmod"
        python3 scripts/controler.py ".triforge/Packages/$paquet"
        mkdir -p dist
        cp ".triforge/Packages/$paquet" dist/
        ;;
    cli)
        python3 tests/cli.py
        ;;
    *)
        echo 'Commandes disponibles   tests   build   run   publier   cli' >&2
        exit 2
        ;;
esac
