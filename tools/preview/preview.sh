#!/usr/bin/bash
#
# Pictures of the compass without starting KSP: compiles the mod's sources with Preview.cs, runs the real mesh code
# of the custom graphics (bezel, window, card, shades) with Mono and draws the triangles. Text is drawn with DejaVu,
# so it differs a little from KSP's font.
#
#   tools/preview/preview.sh <KSP_x64_Data/Managed> <out folder> [heading ...]
#   WAYPOINT=<bearing> tools/preview/preview.sh ...    also draws a waypoint marker (a stand-in shape)
#
# Needs Mono (csc, mono) and Python 3 with numpy and Pillow.
set -euo pipefail
managed="$1"; out="$2"; shift 2
headings=("${@:-287}")
here="$(cd "$(dirname "$0")" && pwd)"
repo="$(cd "$here/../.." && pwd)"
mkdir -p "$out"
refs=()
for dll in Assembly-CSharp Assembly-CSharp-firstpass UnityEngine UnityEngine.CoreModule UnityEngine.UI UnityEngine.UIModule UnityEngine.TextRenderingModule mscorlib System System.Core; do
    refs+=("-r:$managed/$dll.dll")
    [[ "$dll" == mscorlib || "$dll" == System* ]] || ln -sf "$managed/$dll.dll" "$out/"
done
csc -nologo -nostdlib -noconfig -target:exe -out:"$out/Preview.exe" "${refs[@]}" "$here/Preview.cs" $(find "$repo/src" -name '*.cs')
for heading in "${headings[@]}"; do
    # Mono complains about Unity's attributes on stdout; only the mesh lines are kept
    mono "$out/Preview.exe" "$heading" ${WAYPOINT:-} 2>/dev/null | grep -v "^Can't find" > "$out/mesh_$heading.txt"
    python3 "$here/raster.py" "$out/mesh_$heading.txt" "$heading"
    echo "$out/mesh_$heading.png"
done
