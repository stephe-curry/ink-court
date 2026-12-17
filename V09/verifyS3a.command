#!/bin/zsh
set -eu
cd "${0:A:h}"
app=Builds/InkCourt09_S3a.app
run_court(){
 local logfile="$PWD/Output/${2}S3a.log"
 local -a flags
 flags=(-screen-fullscreen 0 -screen-width 1280 -screen-height 720 "$1" -logFile "$logfile")
 if [[ "$2" == stress || "$2" == run ]]; then
   # Use LaunchServices for timed passes. open -W does not propagate the player's exit code.
   : > "$logfile"
   caffeinate -i /usr/bin/open -W -n "$PWD/$app" --args "${flags[@]}"
   grep -E '^(RUN )?COMPLETE errors=0$' "$logfile" || { grep -E 'FAIL|Exception|COMPLETE' "$logfile"; return 2; }
 else
   caffeinate -i "$app"/Contents/MacOS/* "${flags[@]}"
 fi
}
for step in "$@"; do
 case $step in
 build)
 caffeinate -i /Applications/Unity/Hub/Editor/6000.6.11f1/Unity.app/Contents/MacOS/Unity -batchmode -quit -projectPath "$PWD/Game" -executeMethod CourtBuild.Mac -logFile "$PWD/Output/buildS3a.log"
 codesign --force --deep --sign - "$app"
 codesign --verify --deep --strict "$app";;
 pilot) run_court -pilotOnly pilot;;
 shots) run_court -frames3a shots;;
 review) run_court -inkReview review;;
 stress) run_court -relicStress stress;;
 run) run_court -runVerify run;;
 film) run_court -showcase film
 ffmpeg -y -loglevel error -f rawvideo -pixel_format rgb24 -video_size 1280x720 -framerate 60 -i Output/s3a.rgb -f s16le -ar 44100 -ac 1 -i Output/s3a.pcm -vf vflip -c:v libx264 -crf 15 -pix_fmt yuv420p -c:a aac -b:a 192k -movflags +faststart Output/s3a_showcase.mp4
 ffmpeg -v error -i Output/s3a_showcase.mp4 -f null -
 ffmpeg -hide_banner -i Output/s3a_showcase.mp4 -af volumedetect -f null - 2>Output/s3a-levels.log
 rm Output/s3a.rgb Output/s3a.pcm;;
 esac
done
