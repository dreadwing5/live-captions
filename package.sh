#!/bin/bash
# Builds the program into a package for Ubuntu 24.04 and later: dist/pixel-caption_<version>_amd64.deb
set -euo pipefail

id=dev.dreadwing5.PixelCaption
here=$(cd "$(dirname "$0")" && pwd)
version=$(sed -n 's|.*<Version>\(.*\)</Version>.*|\1|p' "$here/Directory.Build.props")
package=$here/dist/pixel-caption_${version}_amd64.deb
nuget=${NUGET_PACKAGES:-$HOME/.nuget/packages}
root=$(mktemp -d)
trap 'rm -rf "$root"' EXIT

program=$root/usr/lib/pixel-caption
docs=$root/usr/share/doc/pixel-caption
dotnet publish "$here/src/PixelCaption" -c Release --self-contained -o "$program" --nologo -v quiet
rm -f "$program"/*.pdb

install -Dm644 "$here/install/$id.desktop" "$root/usr/share/applications/$id.desktop"
install -Dm644 "$here/install/$id.svg" "$root/usr/share/icons/hicolor/scalable/apps/$id.svg"
install -Dm644 "$here/install/copyright" "$docs/copyright"
install -Dm644 "$here/LICENSE" "$docs/licences/pixel-caption.txt"
install -Dm644 "$here/src/PixelCaption/Assets/Gelasio-OFL.txt" "$docs/licences/gelasio.txt"
install -Dm644 -t "$docs/licences" "$here"/install/licences/*.txt
mkdir -p "$root/usr/bin" "$root/DEBIAN" "$here/dist"
ln -s ../lib/pixel-caption/pixel-caption "$root/usr/bin/pixel-caption"

# NOTE: These licences ask for their text to go with the program. Where a download does not hold it, it is in install/licences. The project knows which of the downloaded versions it uses.
for part in skiasharp skiasharp.nativeassets.linux harfbuzzsharp harfbuzzsharp.nativeassets.linux whisper.net system.numerics.tensors; do
    used=$(sed -n "s|^ *\"$part/\([^\"]*\)\": {\$|\1|Ip" "$here/src/PixelCaption/obj/project.assets.json" | head -1)
    find "$nuget/$part/$used" -maxdepth 1 -iregex '.*/\(licen[sc]e\|third-?party-?notices\).*' | while read -r file; do
        install -Dm644 "$file" "$docs/licences/$part-$(basename "$file")"
    done
done

chmod -R u=rwX,go=rX "$root"
find "$root/usr" -type f ! -name pixel-caption -exec chmod 644 {} +
cat > "$root/DEBIAN/control" <<CONTROL
Package: pixel-caption
Version: $version
Architecture: amd64
Maintainer: dreadwing5 <dreadwing5@users.noreply.github.com>
Installed-Size: $(du -sk "$root/usr" | cut -f1)
Depends: libc6 (>= 2.38), libstdc++6, libgcc-s1, libgomp1, libfontconfig1, libfreetype6, libx11-6, libxext6, libxfixes3, libxi6, libxrandr2, libxcursor1, libice6, libsm6, libssl3t64 | libssl3, pipewire-bin
Recommends: libvulkan1, mesa-vulkan-drivers, gnome-shell-extension-appindicator, xwayland
Section: sound
Priority: optional
Homepage: https://github.com/dreadwing5/pixel-caption
Description: Live captions for your microphone and for computer sound
 Shows what is said on top of whatever you are doing. The speech is recognised
 on this PC. Can record the sound with a timed transcript and subtitles.
CONTROL
dpkg-deb --build --root-owner-group -Zxz "$root" "$package" > /dev/null
echo "$package: $(du -h "$package" | cut -f1)"
