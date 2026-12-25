#!/usr/bin/env bash
# Makes smaller copies of every uploaded video, so a phone does not download the camera's own file:
#   <id>-480.webm  <id>-720.webm  <id>-1080.webm  and  <id>-720.mp4 for browsers without WebM.
#   ./convert-videos.sh <media-folder>
# The number is the shorter side of the picture. Nothing is enlarged and the original is never changed.
# A copy appears only when it is complete. A file that cannot be converted gets <id>.failed and is not tried again.
set -euo pipefail

media=${1:?media folder is required}
work=$media/.work
max_hours=${MAX_HOURS:-3}
rm -rf "$work"; mkdir -p "$work"
trap 'rm -rf "$work"' EXIT

# Phone cameras record HDR; without this step its colours look washed out on ordinary screens.
hdr="zscale=t=linear:npl=100,format=gbrpf32le,zscale=p=bt709,tonemap=hable:desat=0,zscale=t=bt709:m=bt709:r=tv,"

probe() { ffprobe -v error -protocol_whitelist file -f mov -select_streams v:0 -show_entries "stream=$1" -of csv=p=0 "$2" | head -n 1 | tr -d '\r,'; }

# make <source> <target name> <shorter side> <encoder options...>
make() {
  local source=$1 name=$2 side=$3; shift 3
  [[ -e $media/$name ]] && return 0
  local filter="scale='if(lt(iw,ih),$side,-2)':'if(lt(iw,ih),-2,$side)':flags=lanczos,format=yuv420p"
  [[ $transfer == smpte2084 || $transfer == arib-std-b67 ]] && filter=$hdr$filter
  # Metadata is dropped: a phone writes the place of filming into it.
  timeout "${max_hours}h" ffmpeg -nostdin -v error -y -protocol_whitelist file -f mov -i "$source" \
    -map 0:v:0 -map '0:a:0?' -map_metadata -1 -map_chapters -1 -vf "$filter" -fpsmax 30 "$@" "$work/$name" || return 1
  chmod 644 "$work/$name"
  mv "$work/$name" "$media/$name"
  echo "made $name"
}

# webm <source> <id> <label> <shorter side> <quality> <highest bitrate>
webm() {
  make "$1" "$2-$3.webm" "$4" -c:v libvpx-vp9 -crf "$5" -b:v "$6" -deadline good -cpu-used 3 -row-mt 1 -tile-columns 2 -threads 4 -g 240 \
    -c:a libopus -b:a 96k -ac 2
}

convert() {
  local source=$1 id=$2 width height short
  width=$(probe width "$source") && height=$(probe height "$source") && transfer=$(probe color_transfer "$source") || return 1
  [[ $width =~ ^[0-9]+$ && $height =~ ^[0-9]+$ ]] || return 1
  short=$(( width < height ? width : height )); short=$(( short / 2 * 2 ))
  (( short > 0 )) || return 1

  make "$source" "$id-720.mp4" $(( short < 720 ? short : 720 )) -c:v libx264 -profile:v high -preset slow -crf 23 -maxrate 3500k -bufsize 7000k \
    -c:a aac -b:a 128k -ac 2 -movflags +faststart || return 1
  webm "$source" "$id" 480 $(( short < 480 ? short : 480 )) 34 1200k || return 1
  if (( short >= 720 )); then webm "$source" "$id" 720 720 33 2500k || return 1; fi
  if (( short >= 1080 )); then webm "$source" "$id" 1080 1080 33 4500k || return 1; fi
}

shopt -s nullglob
for source in "$media"/*.mp4; do
  id=$(basename "$source" .mp4)
  [[ $id =~ ^[0-9a-f]{32}$ && ! -e $media/$id.failed ]] || continue
  if ! convert "$source" "$id"; then
    echo "cannot convert $id.mp4" >&2
    : > "$media/$id.failed"
  fi
done
