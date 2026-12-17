#!/bin/zsh
set -eu
cd "${0:A:h}"
/usr/bin/time -l Control/Builds/InkCourt09_S2.app/Contents/MacOS/* -screen-fullscreen 0 -screen-width 1280 -screen-height 720 -relicStress -logFile "$PWD/Output/control.log" 2> Output/memoryS2.txt
