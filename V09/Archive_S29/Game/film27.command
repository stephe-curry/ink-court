#!/bin/zsh
set -eu
cd "${0:A:h}/.."
Builds/InkCourt09_S27.app/Contents/MacOS/* -screen-fullscreen 0 -screen-width 1280 -screen-height 720 -showcase -logFile "$PWD/Output/filmS27.log"
cd Output
grep -q "SHOWCASE 900" filmS27.log
test $(stat -f %z s27.pcm) -eq 1323000
test $(stat -f %z s27.rgb) -eq 2488320000
/opt/homebrew/bin/ffmpeg -loglevel error -y -f rawvideo -pixel_format rgb24 -video_size 1280x720 -framerate 60 -i s27.rgb -f s16le -ar 44100 -ac 1 -i s27.pcm -af volume=-2dB -c:a aac -b:a 160k -vf vflip -c:v libx264 -preset fast -crf 16 -pix_fmt yuv420p -movflags +faststart s27_temp.mp4
/opt/homebrew/bin/ffprobe -v error -show_entries stream=width,height,duration,nb_frames,r_frame_rate s27_temp.mp4
test "$(/opt/homebrew/bin/ffprobe -v error -select_streams v:0 -count_frames -show_entries stream=nb_read_frames -of csv=p=0 s27_temp.mp4)" = 900
mv -f s27_temp.mp4 s27_showcase.mp4
