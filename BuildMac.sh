#!/usr/bin/env bash
# Builds the macOS player for Apple silicon and replaces MoonBucket-Mac.zip.
#   ./BuildMac.sh          build and package. On a Mac this also runs the packed copy first.
#   ./BuildMac.sh check    run the test suite instead, on a Mac. More words go to the test program.
# Needs the .NET 10 SDK. Away from a Mac it also needs rcodesign, zip and unzip: see Tools/Mac/Dockerfile.
# Keep to what bash 3.2 understands, which is the version macOS has.
set -euo pipefail
root=$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)
work=$(mktemp -d)
trap 'rm -rf "$work"' EXIT
fail(){ echo "FAIL $*" >&2; exit 1; }
command -v dotnet >/dev/null || fail 'Install the .NET 10 SDK first.'
mac=no
if [ "$(uname -s)" = Darwin ]; then mac=yes; fi
grove="$root/MoonBucket/Assets/Resources/Grove"

# Compile a copy, so no build files are left in the repository.
mkdir -p "$work/src/MoonBucket/Assets" "$work/src/Tools"
cp -R "$root/MoonBucket/Assets/Game" "$work/src/MoonBucket/Assets/"
cp -R "$root/Tests" "$work/src/"
cp "$root"/Tools/*.cs "$root/Tools/MoonBucket.csproj" "$work/src/Tools/"
publish(){ dotnet publish "$work/src/Tools/MoonBucket.csproj" -r osx-arm64 -c Release --nologo -v quiet "$@" || fail 'The player did not build.'; }
# macOS drops DYLD_ variables on the way into its own shells and tools, so set this one last.
play(){ if [ -n "${MOON_PRELOAD:-}" ]; then DYLD_INSERT_LIBRARIES="$MOON_PRELOAD" "$@"; else "$@"; fi; }
assets(){ mkdir -p "$1"; cp "$grove"/*.bytes "$grove"/*.txt "$grove"/*.ogg "$1/"; }

if [ "${1:-}" = check ]; then
    shift
    [ $mac = yes ] || fail 'The macOS tests only run on a Mac.'
    publish -o "$work/check" -p:Checks=true
    assets "$work/check/Data"
    cp "$root/Tools/Mac/libraylib.dylib" "$work/check/"
    play "$work/check/Pair" "$@"
    exit
fi

version=$(sed -n 's/.*AssemblyInformationalVersion("\(.*\)").*/\1/p' "$root/Tools/Launcher.cs")
unity=$(sed -n 's/.*bundleVersion: *\([^[:space:]]*\).*/\1/p' "$root/MoonBucket/ProjectSettings/ProjectSettings.asset")
[ "$version" = "$unity" ] || fail "version $version in Tools/Launcher.cs, but $unity in the Unity project"
app="$work/MoonBucket/MoonBucket.app"
mkdir -p "$app/Contents/MacOS"
publish -o "$work/publish"
cp "$work/publish/MoonBucket" "$root/Tools/Mac/libraylib.dylib" "$app/Contents/MacOS/"
assets "$app/Contents/Resources/Data"
cp "$root/Tools/Mac/MoonBucket.icns" "$app/Contents/Resources/"
sed "s/VERSION/$version/" "$root/Tools/Mac/Info.plist" > "$app/Contents/Info.plist"
for name in START CREDITS ALEGREYA-LICENSE RAYLIB-LICENSE; do cp "$root/Play/$name.txt" "$work/MoonBucket/"; done
# Unity keeps a .meta beside each asset, so a .meta on its own means the asset was lost.
for meta in "$grove"/*.meta; do
    name=$(basename "$meta" .meta)
    [ -s "$app/Contents/Resources/Data/$name" ] || fail "missing or empty: Data/$name"
done
chmod -R u=rwX,go=rX "$work/MoonBucket"
find "$work/MoonBucket" -type f -exec chmod 644 {} +
chmod 755 "$app/Contents/MacOS/MoonBucket"

# Apple silicon refuses unsigned programs, and calls an app with an incomplete signature damaged.
# This signature names nobody, so macOS still asks before the first run.
if [ $mac = yes ]; then
    codesign --force --sign - "$app/Contents/MacOS/libraylib.dylib"
    codesign --force --sign - "$app"
    codesign --verify --deep --strict "$app" || fail 'The signature is not valid.'
else
    rcodesign sign "$app" >"$work/sign.log" 2>&1 || { cat "$work/sign.log" >&2; fail 'The app could not be signed.'; }
    [ -s "$app/Contents/_CodeSignature/CodeResources" ] || fail 'The app was not signed.'
fi
(cd "$work" && zip -qrX new.zip MoonBucket)

# Unpack the copy a player would get, in another folder, and run it if this is a Mac.
mkdir "$work/player"
(cd "$work/player" && unzip -q ../new.zip)
program="$work/player/MoonBucket/MoonBucket.app/Contents/MacOS/MoonBucket"
[ -x "$program" ] || fail 'The packaged game cannot be run.'
if [ $mac = yes ]; then
    (cd "$work" && play "$program" --smoke --audio) || fail 'The packaged game failed its smoke run.'
fi
cp "$work/new.zip" "$root/MoonBucket-Mac.zip"
echo "PASS packaged macOS version $version, $(du -h "$root/MoonBucket-Mac.zip" | cut -f1)"
[ $mac = yes ] || echo 'NOTE This is not a Mac, so the packaged game was not run.'
