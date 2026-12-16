#!/bin/sh
set -eu
cd "$(dirname "$0")/../V05/Test07/Logs/Review07"
ffmpeg -loglevel error -framerate 30 -i frame%03d.png -f s16le -ar 44100 -ac 1 -i effects.raw -c:v libx264 -crf 15 -pix_fmt yuv420p -c:a aac -b:a 128k -movflags +faststart ../../../../V07/剑过留彩-实战.mp4
ffmpeg -loglevel error -framerate 30 -i battle%03d.png -vf tpad=stop_mode=clone:stop_duration=1 -c:v libx264 -crf 15 -pix_fmt yuv420p -movflags +faststart ../../../../V07/剑过留彩-清场.mp4
