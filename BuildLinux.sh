#!/usr/bin/env bash
# Builds the Linux x64 player, runs the packed copy, then replaces MoonBucket-Linux.tar.gz.
#   ./BuildLinux.sh          build and package
#   ./BuildLinux.sh check    run the test suite instead. More words go to the test program.
# Needs the .NET 10 SDK. Without a display it also needs xvfb.
set -euo pipefail
root=$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)
work=$(mktemp -d)
trap 'rm -rf "$work"' EXIT
fail(){ echo "FAIL $*" >&2; exit 1; }
command -v dotnet >/dev/null || fail 'Install the .NET 10 SDK first.'
screen=()
if [ -z "${DISPLAY:-}" ]; then
    command -v xvfb-run >/dev/null || fail 'Install xvfb to test without a display.'
    export MOON_PAIR_SECONDS="${MOON_PAIR_SECONDS:-900}"      # No graphics card either.
    screen=(xvfb-run -a -s '-screen 0 1280x800x24')
fi
grove="$root/MoonBucket/Assets/Resources/Grove"
game="$work/MoonBucket"

# Compile a copy, so no build files are left in the repository.
mkdir -p "$work/src/MoonBucket/Assets" "$work/src/Tools" "$game/Data"
cp -r "$root/MoonBucket/Assets/Game" "$work/src/MoonBucket/Assets/"
cp -r "$root/Tests" "$work/src/"
cp "$root"/Tools/*.cs "$work/src/Tools/"
cp -r "$root/Tools/Linux" "$work/src/Tools/"
publish(){ dotnet publish "$work/src/Tools/Linux/MoonBucket.csproj" -c Release --nologo -v quiet -o "$game" "$@" || fail 'The player did not build.'; }
cp "$grove"/*.bytes "$grove"/*.txt "$grove"/*.ogg "$game/Data/"
cp "$root/Tools/Linux/libraylib.so" "$game/"
cp "$root/MoonBucket/Assets/Icon.png" "$game/icon.png"

if [ "${1:-}" = check ]; then
    shift
    publish -p:Checks=true
    "${screen[@]}" "$game/Pair" "$@"
    exit
fi

version=$(sed -n 's/.*AssemblyInformationalVersion("\(.*\)").*/\1/p' "$root/Tools/Launcher.cs")
unity=$(sed -n 's/.*bundleVersion: *\([^[:space:]]*\).*/\1/p' "$root/MoonBucket/ProjectSettings/ProjectSettings.asset")
[ "$version" = "$unity" ] || fail "version $version in Tools/Launcher.cs, but $unity in the Unity project"
publish
cp "$root"/Play/{START,CREDITS,ALEGREYA-LICENSE,RAYLIB-LICENSE}.txt "$game/"
# Unity keeps a .meta beside each asset, so a .meta on its own means the asset was lost.
for meta in "$grove"/*.meta; do
    name=$(basename "$meta" .meta)
    [ -s "$game/Data/$name" ] || fail "missing or empty: Data/$name"
done
chmod -R u=rwX,go=rX "$game"
chmod 755 "$game/MoonBucket"
chmod 644 "$game/libraylib.so" "$game/icon.png"
tar -C "$work" --owner=0 --group=0 --sort=name -czf "$work/new.tar.gz" MoonBucket

# Run the copy a player would get, from another folder.
mkdir "$work/player"
tar -C "$work/player" -xzf "$work/new.tar.gz"
(cd "$work" && timeout 300 "${screen[@]}" "$work/player/MoonBucket/MoonBucket" --smoke --audio) || fail 'The packaged game failed its smoke run.'
cp "$work/new.tar.gz" "$root/MoonBucket-Linux.tar.gz"
echo "PASS packaged Linux version $version, $(du -h "$root/MoonBucket-Linux.tar.gz" | cut -f1)"
