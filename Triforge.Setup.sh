#!/bin/bash
# The mod's own copy of Triforge on Linux and macOS (Triforge.Setup.ps1 on Windows): .triforge/Game in this project, made
# from the game installed on this computer (its place kept in .triforge/engine.txt), with only what the game needs to
# run: no save, no settings, no other mod. The game's data comes with it (Assets): the installed game's own, else the
# data its launcher made from the player's ROM (LauncherData/roms: the one of the profile chosen there, else the last
# original game added). Run by Triforge.Mod.targets:
#   --mode design  an editor opened the project: never asks, never says a word
#   --mode build   a build: looks for the game and asks if it is not found; copies again when the installed game is newer
#   --mode launch  writes Properties/launchSettings.json (dotnet run, an editor's Play): --exe GAME --mods FOLDER
#                  --build PROJECT --config CONFIGURATION
#   --mode update  copies again (dotnet build -t:TriforgeUpdateGame), asking where the game is
# --game PLACE (the build's -p:TriforgeGame=...) answers without asking. A place is the folder with Triforge and
# Triforge.Api.dll in it, a folder that holds it (Triforge.app, a Flatpak's), or the .AppImage.
# Tests: --answer PLACE (what would be typed, or "cancel").
# (Written for the bash of macOS too, 3.2.)
set -u
project=""; mode=build; wanted=""; answer=""; exe=""; mods=""; built=""; config=""
while [ $# -gt 0 ]; do
  case "$1" in
    --project) project=$2 ;; --mode) mode=$2 ;; --game) wanted=$2 ;; --answer) answer=$2 ;;
    --exe) exe=$2 ;; --mods) mods=$2 ;; --build) built=$2 ;; --config) config=$2 ;;
    *) echo "Triforge setup: unknown argument $1"; exit 2 ;;
  esac
  shift 2
done
[ -d "$project" ] || { echo "Triforge setup: --project is needed"; exit 2; }
state=$project/.triforge
game=$state/Game
data=zelda3_assets.dat
engine_file=$state/engine.txt
flatpak_id=io.github.lejiww.triforge
mac=""; [ "$(uname)" = Darwin ] && mac=1
unpacked=""; lock=""
trap '[ -z "$unpacked" ] || rm -rf "$unpacked"; [ -z "$lock" ] || rm -rf "$lock"' EXIT
trap 'exit 130' INT TERM

say() { echo "Triforge setup: $*"; }
fail() { say "$*"; exit 1; }
is_engine() { [ -n "$1" ] && [ -f "$1/Triforge" ] && [ -f "$1/Triforge.Api.dll" ]; }
is_appimage() { [ -f "$1" ] && case "$1" in *.[Aa]pp[Ii]mage) true ;; *) false ;; esac; }

# What was typed, dropped on the terminal or picked, as a place: quotes, spaces and file:// taken away, ~ understood.
clean() {
  local p=$1
  p=$(printf '%s' "$p" | sed -e 's/^[[:space:]]*//' -e 's/[[:space:]]*$//' -e "s/^'\(.*\)'\$/\1/" -e 's/^"\(.*\)"$/\1/' -e 's#^file://##')
  [ -e "$p" ] || p=$(printf '%s' "$p" | sed 's/\\\(.\)/\1/g')   # (macOS's terminal writes a dropped folder's spaces as "\ ")
  case "$p" in "~") p=$HOME ;; "~/"*) p=$HOME/${p#\~/} ;; esac
  [ "$p" = / ] || p=${p%/}
  printf '%s' "$p"
}

# The game's folder in a place: itself, Triforge.app's, a Flatpak's, or the folder of the program named. Nothing: no game there.
engine_in() {
  local p=$1 d
  [ -n "$p" ] || return 1
  if is_appimage "$p"; then printf '%s' "$p"; return 0; fi
  [ -f "$p" ] && p=$(dirname "$p")
  for d in "$p" "$p/Contents/Resources/Triforge" "$p/Triforge.app/Contents/Resources/Triforge" "$p/Triforge" "$p/files/lib/triforge" "$p/.."; do
    if is_engine "$d"; then (cd "$d" && pwd); return 0; fi
  done
  return 1
}

# Where Triforge is most often: proposed, or taken when nothing can be asked.
usual() {
  local p
  if [ -n "$mac" ]; then
    set -- /Applications/Triforge.app "$HOME/Applications/Triforge.app"
  else
    set -- "$HOME/.local/share/flatpak/app/$flatpak_id/current/active" "/var/lib/flatpak/app/$flatpak_id/current/active" \
           "$HOME/Triforge" "$HOME/Games/Triforge" /opt/Triforge /opt/triforge
  fi
  for p in "$@"; do engine_in "$p" && return 0; done
  return 1
}

# The folders where the player's files of that game may be (src/Triforge.Game/PlayerFolder.cs): the game's own when it
# can be written to, else the system's.
player_folders() {
  printf '%s\n' "$1"
  if [ -n "$mac" ]; then
    printf '%s\n' "$HOME/Library/Application Support/Triforge"
  else
    case "$1" in *"/$flatpak_id/"*) printf '%s\n' "$HOME/.var/app/$flatpak_id/data/Triforge" ;; esac
    printf '%s\n' "${XDG_DATA_HOME:-$HOME/.local/share}/Triforge"
  fi
}

# A value of a JSON file the launcher wrote: json FILE NAME (a word, or true/false)
json() { [ -f "$1" ] && tr -d '\r\n' < "$1" | sed -n "s/.*\"$2\"[[:space:]]*:[[:space:]]*\"\{0,1\}\([^\",}]*\).*/\1/p" | sed 's/[[:space:]]*$//'; }

# The game's data of a game: its Assets, else the launcher's (the chosen profile's, else the last original game added,
# else the last one). Sets data_folder and data_name; false when there is none.
find_data() {
  local root d id chosen added best="" best_added="" any="" any_added=""
  data_folder=""; data_name=""
  if [ -f "$1/Assets/$data" ]; then data_folder=$1/Assets; data_name="the game's own"; return 0; fi
  while IFS= read -r root; do
    [ -d "$root/LauncherData/roms" ] || continue
    chosen=$(json "$root/LauncherData/launcher.json" selected)
    [ -z "$chosen" ] || chosen=$(json "$root/Profiles/$chosen/profile.json" rom)
    for d in "$root/LauncherData/roms"/*/; do
      d=${d%/}; id=$(basename "$d")
      [ -f "$d/$data" ] || continue
      # The Last Settlement needs the original data, even if a GD project is selected.
      [ "$(json "$d/rom.json" edited)" = true ] && continue
      if [ -n "$chosen" ] && [ "$(printf '%s' "$id" | tr A-Z a-z)" = "$(printf '%s' "$chosen" | tr A-Z a-z)" ]; then best=$d; break; fi
      added=$(json "$d/rom.json" added)   # (a date, year first: compared as text)
      if [ "$(json "$d/rom.json" edited)" != true ] && { [ -z "$best" ] || [[ "$added" > "$best_added" ]]; }; then best=$d; best_added=$added; fi
      if [ -z "$any" ] || [[ "$added" > "$any_added" ]]; then any=$d; any_added=$added; fi
    done
    data_folder=${best:-$any}
    [ -n "$data_folder" ] || continue
    data_name=$(json "$data_folder/rom.json" name)
    [ -n "$data_name" ] || { data_name=$(json "$data_folder/rom.json" label); data_name="A Link to the Past${data_name:+ ($data_name)}"; }
    return 0
  done <<EOF
$(player_folders "$1")
EOF
  return 1
}

# The copy's Assets made as that data (nothing of another data left); says which, or that there is none.
copy_data() {
  if ! find_data "$1"; then
    say "no game data for the Triforge in $1 yet. Start it and add your ROM, then build again: playing needs it."
    return
  fi
  rm -rf "$game/Assets" && mkdir -p "$game/Assets" && cp -Rp "$data_folder/." "$game/Assets/" || fail "the game's data could not be copied"
  rm -f "$game/Assets/rom.sfc" "$game/Assets/rom.json" "$game/Assets/title.tfclip"
  say "game data: $data_name."
}

# An .AppImage is one file: its game taken out of it, for the time of the copy.
unpack() {
  unpacked=$(mktemp -d) || fail "no temporary folder could be made"
  say "taking the game out of $1"
  cp "$1" "$unpacked/t.AppImage" && chmod +x "$unpacked/t.AppImage" || fail "$1 could not be read"
  (cd "$unpacked" && ./t.AppImage --appimage-extract 'usr/lib/triforge/*' > /dev/null 2>&1)
  is_engine "$unpacked/squashfs-root/usr/lib/triforge" || fail "no Triforge was found in $1"
}

copy_game() {
  local from=$1 at=$1 f d r
  if is_appimage "$from"; then unpack "$from"; at=$unpacked/squashfs-root/usr/lib/triforge; fi
  say "copying what the game needs from $from to $game"
  mkdir -p "$game" || fail "$game could not be made"
  # the program, its libraries (the .NET runtime's too, for a self-contained game), its settings of .NET, the libraries'
  # comments (the editor's help) and symbols, then its folders (the game's data apart); never settings.json, saves, Mods
  for f in "$at"/Triforge "$at"/createdump "$at"/*.dll "$at"/*.json "$at"/*.pdb "$at"/*.xml "$at"/*.txt "$at"/*.so "$at"/*.so.* "$at"/*.dylib; do
    [ -f "$f" ] || continue
    case "$(basename "$f")" in settings.json|panel.json) continue ;; esac
    cp -p "$f" "$game/" || fail "$f could not be copied"
  done
  for d in Branding Content; do
    [ -d "$at/$d" ] || continue
    mkdir -p "$game/$d" && cp -Rp "$at/$d/." "$game/$d/" || fail "$at/$d could not be copied"
  done
  # the native libraries: this system's only
  for r in "$at"/runtimes/*/; do
    r=${r%/}
    case "$(basename "$r")" in linux*) [ -z "$mac" ] || continue ;; osx*) [ -n "$mac" ] || continue ;; unix*) ;; *) continue ;; esac
    mkdir -p "$game/runtimes/$(basename "$r")" && cp -Rp "$r/." "$game/runtimes/$(basename "$r")/" || fail "$r could not be copied"
  done
  chmod -R u+w "$game"; chmod +x "$game/Triforge"   # (a Flatpak's files are read only)
  # as new as the place it was taken from, which a build compares it to
  if is_appimage "$from"; then touch -r "$from" "$game/Triforge.Api.dll"; fi
  copy_data "$from"
  printf '%s\n' "$from" > "$engine_file"
  rm -f "$state/setup-skipped"
  say "done ($(du -sm "$game" | cut -f1) MB in .triforge/Game)."
}

# Where the game is: the desktop's own window to choose a folder if there is one, else the terminal. Sets source, or
# leaves it empty (cancelled, or nobody to ask).
ask() {
  local known=$1 title="Where is Triforge on this computer?" p found
  source=""
  if [ -n "$answer" ]; then
    [ "$answer" = cancel ] && return
    source=$(engine_in "$(clean "$answer")") || fail "--answer: no Triforge there"
    return
  fi
  # a terminal somebody is at
  if { : > /dev/tty; } 2> /dev/null; then
    {
      echo; echo "$title"
      echo "This mod is tried in its own copy of the game, made once from the Triforge installed here: no save, no settings,"
      if [ -n "$mac" ]; then echo "no other mod. Type its place, or drop Triforge.app here."
      else echo "no other mod. Type the folder with Triforge.Api.dll in it, or the .AppImage, or drop it here."; fi
    } > /dev/tty
    while :; do
      if [ -n "$known" ]; then printf 'Triforge [%s]: ' "$known" > /dev/tty; else printf 'Triforge (nothing: cancel): ' > /dev/tty; fi
      IFS= read -r p < /dev/tty || return
      p=$(clean "$p"); [ -n "$p" ] || p=$known
      [ -n "$p" ] || return
      if found=$(engine_in "$p"); then source=$found; return; fi
      echo "No Triforge (with Triforge.Api.dll) in $p." > /dev/tty
    done
  fi
  # an editor's build: a window
  if [ -n "$mac" ]; then
    p=$(osascript -e "POSIX path of (choose file of type {\"com.apple.application-bundle\", \"public.folder\"} with prompt \"$title\")" 2> /dev/null)
  elif [ -n "${DISPLAY:-}${WAYLAND_DISPLAY:-}" ] && command -v zenity > /dev/null; then
    p=$(zenity --file-selection --directory --title="$title" ${known:+--filename="$known/"} 2> /dev/null)
  elif [ -n "${DISPLAY:-}${WAYLAND_DISPLAY:-}" ] && command -v kdialog > /dev/null; then
    p=$(kdialog --title "$title" --getexistingdirectory "${known:-$HOME}" 2> /dev/null)
  else
    # nobody to ask: where it usually is, if it is there
    [ -z "$known" ] || { source=$known; say "found in $source"; }
    return
  fi
  p=$(clean "${p:-}")
  [ -n "$p" ] || return
  source=$(engine_in "$p") || { source=""; say "no Triforge (with Triforge.Api.dll) in $p."; }
}

if [ "$mode" = design ]; then exit 0; fi
if [ "$mode" = launch ]; then
  quoted() { printf '%s' "$1" | sed -e 's/\\/\\\\/g' -e 's/"/\\"/g'; }
  file=$project/Properties/launchSettings.json
  mkdir -p "$project/Properties" || fail "$project/Properties could not be made"
  text=$(printf '{\n  "profiles": {\n    "Triforge": {\n      "commandName": "Executable",\n      "executablePath": "%s",\n      "commandLineArgs": "%s",\n      "workingDirectory": "%s"\n    }\n  }\n}' \
    "$(quoted "$exe")" "$(quoted "--debug --mods \"$mods\" --build \"$built\" --build-config $config")" "$(quoted "$game")")
  [ -f "$file" ] && [ "$(cat "$file")" = "$text" ] || printf '%s\n' "$text" > "$file" || fail "$file could not be written"
  exit 0
fi

# One setup at a time for this project (a solution's build may ask twice at once). A lock left by a setup that was
# stopped is not waited for.
mkdir -p "$state" || fail "$state could not be made"
[ -w "$state" ] || fail "$state cannot be written to"
nobody=0
while ! mkdir "$state/setup.lock" 2> /dev/null; do
  owner=$(cat "$state/setup.lock/pid" 2> /dev/null)
  if [ -n "$owner" ]; then kill -0 "$owner" 2> /dev/null && sleep 1 || rm -rf "$state/setup.lock"
  elif [ $((nobody += 1)) -gt 10 ]; then rm -rf "$state/setup.lock" || fail "$state/setup.lock could not be taken away"
  else sleep 1; fi
done
lock=$state/setup.lock
echo $$ > "$lock/pid"

known=""; [ -f "$engine_file" ] && known=$(head -n 1 "$engine_file" | tr -d '\r')
source=""
if [ -n "$wanted" ]; then
  source=$(engine_in "$(clean "$wanted")") || fail "no Triforge (with Triforge.Api.dll) in $wanted."
  [ "$source" != "$(cd "$game" 2> /dev/null && pwd)" ] || source=""   # (the copy itself: the game building its own mods)
fi
if [ -z "$source" ] && [ "$mode" != update ]; then source=$(engine_in "$known") || source=""; fi

if is_engine "$game" && [ "$mode" != update ]; then
  # a build: the installed game changed since the copy -> copied again
  [ -n "$source" ] || exit 0
  # (a folder is told by what it holds: every file of a Flatpak has the same date)
  if is_appimage "$source"; then [ "$source" -nt "$game/Triforge.Api.dll" ]; else ! cmp -s "$source/Triforge.Api.dll" "$game/Triforge.Api.dll"; fi
  if [ $? -ne 0 ]; then
    # the copy has no game data yet (the ROM was not added when it was made): looked for again
    [ -f "$game/Assets/$data" ] || copy_data "$source"
    exit 0
  fi
  if ps -A -o command= 2> /dev/null | grep -F -- "$game/Triforge" | grep -qvF grep; then
    say "the installed game is newer, but this copy runs now: it is copied at the next build."; exit 0
  fi
  say "the installed game is newer than this copy."
elif [ -z "$source" ]; then
  if [ -n "$known" ] && engine_in "$known" > /dev/null; then ask "$known"; else ask "$(usual)"; fi
  if [ -z "$source" ]; then
    say "no game chosen. Build again to choose it, or give its place: dotnet build -p:TriforgeGame=PLACE"
    exit 0   # the build says it (TriforgeCheckGame)
  fi
fi
copy_game "$source"
exit 0
