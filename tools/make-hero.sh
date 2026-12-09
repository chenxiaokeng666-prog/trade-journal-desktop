#!/usr/bin/env bash
# Builds docs/media/hero.gif and hero.mp4 from the eight PNGs the Windows CI job uploads
# (artifact "app-screenshots", files <page>-<theme>.png). Usage: tools/make-hero.sh <folder-with-pngs>
set -euo pipefail
src=${1:?folder with app-*.png from the app-screenshots artifact}
out=docs/media
mkdir -p "$out"
order=(dashboard-dark trades-dark import-dark settings-dark
       dashboard-light trades-light import-light settings-light)
list=$(mktemp)
for name in "${order[@]}"; do
  f="$src/$name.png"
  [ -f "$f" ] || { echo "missing $f" >&2; exit 1; }
  cp "$f" "$out/app-$name.png"
  printf "file '%s'\nduration 2.2\n" "$(realpath "$f")" >> "$list"
done
printf "file '%s'\n" "$(realpath "$src/${order[-1]}.png")" >> "$list"
ffmpeg -y -loglevel error -f concat -safe 0 -i "$list" \
  -vf "scale=1280:-2:flags=lanczos,fps=25" -c:v libx264 -pix_fmt yuv420p -crf 24 -movflags +faststart "$out/hero.mp4"
ffmpeg -y -loglevel error -i "$out/hero.mp4" \
  -vf "fps=8,scale=960:-1:flags=lanczos,split[a][b];[a]palettegen=max_colors=128[p];[b][p]paletteuse=dither=bayer" "$out/hero.gif"
rm -f "$list"
echo "wrote $out/hero.mp4 and $out/hero.gif"
