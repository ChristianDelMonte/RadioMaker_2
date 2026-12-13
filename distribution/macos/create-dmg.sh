#!/bin/bash
set -euo pipefail

fail() {
    printf '%s\n' "$*" >&2
    exit 1
}

[[ "$(uname -s)" == Darwin ]] || fail "Generá el DMG en macOS."
[[ $# -ge 2 && $# -le 4 ]] || fail "Uso: bash create-dmg.sh <osx-x64|osx-arm64> <publicación> [versión] [salida]"

rid=$1
published=$2
version=${3:-}
output=${4:-"$PWD"}
case "$rid" in
    osx-x64) architecture=x86_64; label=Intel ;;
    osx-arm64) architecture=arm64; label="Apple Silicon" ;;
    *) fail "Arquitectura macOS no válida: $rid" ;;
esac
[[ -d "$published" ]] || fail "No se encontró la publicación: $published"
if [[ -z "$version" ]]; then
    [[ -r "$published/radiomaker-version.txt" ]] || fail "La publicación no contiene radiomaker-version.txt. Pasá la versión como tercer argumento."
    version=$(cat "$published/radiomaker-version.txt")
fi
if [[ "$version" =~ ^([0-9]+)\.([0-9]+)\.([0-9]{4})([0-9]{2})\.([0-9]{2})[0-9]{2}$ ]]; then
    short_version="$((10#${BASH_REMATCH[1]})).$((10#${BASH_REMATCH[2]})).0"
    build_version="$((10#${BASH_REMATCH[3]})).$((10#${BASH_REMATCH[4]})).$((10#${BASH_REMATCH[5]}))"
else
    fail "La versión debe tener el formato de RadioMaker: mayor.menor.AAMMDD.HHmm."
fi

published=$(cd "$published" && pwd -P)
mac_files=$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd -P)
repository=$(cd "$mac_files/../.." && pwd -P)
executables=(RadioMaker Addons/RMVoice/RMVoice Addons/RMWave/RMWave Addons/RMCast/RMCast)
required=("${executables[@]}" RadioMaker.dll RadioMaker.deps.json RadioMaker.runtimeconfig.json libcoreclr.dylib
    Addons/RMVoice/RMVoice.Core.dll Addons/RMWave/RMWave.Core.dll
    Addons/RMCast/RMCast.dll Addons/RMCast/RMCast.Core.dll Addons/RMCast/RMCast.deps.json
    Addons/RMCast/RMCast.runtimeconfig.json Addons/RMCast/ManagedBass.dll Addons/RMCast/ManagedBass.Enc.dll
    "runtimes/$rid/native/libbass.dylib" "runtimes/$rid/native/libbassmix.dylib" "runtimes/$rid/native/libbass_fx.dylib")
for library in libbass.dylib libbassenc.dylib libbassenc_mp3.dylib; do
    required+=("Addons/RMCast/runtimes/$rid/native/$library")
done
if [[ -e "$published/libRadioMakerVst3.dylib" ]]; then
    required+=(libRadioMakerVst3.dylib VST3-SDK-LICENSE.txt)
else
    printf '%s\n' "El DMG para $rid se generará sin el puente VST3."
fi
for file in "${required[@]}"; do
    [[ -f "$published/$file" && -s "$published/$file" ]] || fail "Falta un archivo válido para $rid: $file"
done

mkdir -p "$output"
output=$(cd "$output" && pwd -P)
image="RadioMaker-$version-mac-${rid#osx-}.dmg"
work=$(mktemp -d "${TMPDIR:-/tmp}/radiomaker-dmg.XXXXXX")
temporary_output=
cleanup() {
    [[ -z "$temporary_output" ]] || rm -f -- "$temporary_output"
    rm -rf -- "$work"
}
trap cleanup EXIT
trap 'exit 130' INT
trap 'exit 143' TERM

disk="$work/disk"
app="$disk/RadioMaker.app"
contents="$app/Contents"
macos="$contents/MacOS"
frameworks="$contents/Frameworks"
resources="$contents/Resources"
payload="$resources/Runtime"
mkdir -p "$macos" "$frameworks" "$resources/docs"
ditto "$published" "$payload"
rm -rf -- "$payload/docs"
rm -f -- "$payload/first-run.sh" "$payload/run.sh" "$payload/README-MAC.md" "$payload/README-MAC.en.md"

# Preserve the layout used by the .NET apphost and the add-on launcher.
shopt -s nullglob
for prefix in "$payload" "$payload/Addons/RMVoice" "$payload/Addons/RMWave" "$payload/Addons/RMCast"; do
    for foreign in "$prefix/runtimes"/{win-,linux-,osx-}*; do
        [[ "${foreign##*/}" == "$rid" ]] || rm -rf -- "$foreign"
    done
done

sed -e "s/@SHORT_VERSION@/$short_version/g" -e "s/@BUILD_VERSION@/$build_version/g" \
    "$mac_files/Info.plist.in" > "$contents/Info.plist"
plutil -lint "$contents/Info.plist"
cp "$mac_files/RadioMaker.icns" "$repository/LICENSE" "$resources/"
ditto "$mac_files/en.lproj" "$resources/en.lproj"
ditto "$mac_files/es.lproj" "$resources/es.lproj"
cp "$repository/RadioMaker/docs/manual-usuario.md" "$repository/RadioMaker/docs/user-manual.en.md" "$resources/docs/"

# Keep managed assemblies out of the bundle's code directory while preserving
# the original paths used by the .NET apphost and RadioMaker's add-on launcher.
mv "$payload/RadioMaker" "$macos/RadioMaker"
for library in "$payload"/*.dylib; do
    name="${library##*/}"
    mv "$library" "$frameworks/$name"
    ln -s "../../Frameworks/$name" "$library"
done
shopt -s dotglob
for entry in "$payload"/*; do
    name="${entry##*/}"
    ln -s "../Resources/Runtime/$name" "$macos/$name"
done
shopt -u dotglob

# Validate the actual CPU slices before signing anything.
helpers=()
for exe in "${executables[@]:1}"; do
    helpers+=("$payload/$exe")
done
for exe in "$macos/RadioMaker" "${helpers[@]}"; do
    chmod +x "$exe"
    lipo "$exe" -verify_arch "$architecture"
done
find "$frameworks" "$payload" -type f -name '*.dylib' -print0 > "$work/libraries"
while IFS= read -r -d '' library; do
    lipo "$library" -verify_arch "$architecture"
done < "$work/libraries"

printf '%s\n' "Firmando RadioMaker y sus complementos para $label (ad hoc)..."
while IFS= read -r -d '' library; do
    codesign --force --sign - --timestamp=none "$library"
    codesign --verify --strict "$library"
done < "$work/libraries"
for exe in "${helpers[@]}"; do
    codesign --force --sign - --timestamp=none "$exe"
    codesign --verify --strict "$exe"
done
codesign --force --sign - --timestamp=none "$app"
codesign --verify --deep --strict "$app"

ln -s /Applications "$disk/Applications"
cp "$repository/distribution/README-MAC.md" "$repository/distribution/README-MAC.en.md" "$disk/"
printf '%s\n' "Creando $image..."
hdiutil create -volname "RadioMaker ($label)" -srcfolder "$disk" -fs HFS+ -format UDZO "$work/$image"
hdiutil verify "$work/$image"
temporary_output=$(mktemp "$output/.$image.XXXXXX")
cp "$work/$image" "$temporary_output"
mv -f "$temporary_output" "$output/$image"
temporary_output=
printf '%s\n' "DMG listo: $output/$image"
