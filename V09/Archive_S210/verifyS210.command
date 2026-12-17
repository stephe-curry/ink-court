#!/bin/zsh
set -eu
cd "${0:A:h}"
app=Builds/InkCourt09_S210.app
run_court(){
 caffeinate -i "$app"/Contents/MacOS/* -screen-fullscreen 0 -screen-width 1280 -screen-height 720 "$1" -logFile "$PWD/Output/$2S210.log"
}
for step in "$@"; do
 case $step in
 build)
 /Applications/Unity/Hub/Editor/6000.6.11f1/Unity.app/Contents/MacOS/Unity -batchmode -quit -projectPath "$PWD/Game" -executeMethod CourtBuild.Mac -logFile "$PWD/Output/buildS210.log"
 codesign --force --deep --sign - "$app"
 codesign --verify --deep --strict "$app";;
 shots) run_court -frames210 shots;;
 review) run_court -inkReview review;;
 stress) run_court -relicStress stress;;
 run) run_court -runVerify run;;
 film) run_court -showcase film
 ffmpeg -y -loglevel error -f rawvideo -pixel_format rgb24 -video_size 1280x720 -framerate 60 -i Output/s210.rgb -f s16le -ar 44100 -ac 1 -i Output/s210.pcm -vf vflip -c:v libx264 -crf 15 -pix_fmt yuv420p -c:a aac -b:a 192k -movflags +faststart Output/s210_showcase.mp4;;
 esac
done
