#!/bin/zsh
set -eu
cd "${0:A:h}/.."
/Applications/Unity/Hub/Editor/6000.6.11f1/Unity.app/Contents/MacOS/Unity -batchmode -quit -projectPath "$PWD/Game" -executeMethod CourtBuild.Mac -logFile "$PWD/Output/buildS27.log" || exit 1
 codesign --force --deep --sign - Builds/InkCourt09_S27.app
codesign --verify --deep --strict --verbose=2 Builds/InkCourt09_S27.app
Builds/InkCourt09_S27.app/Contents/MacOS/* -screen-fullscreen 0 -screen-width 1280 -screen-height 720 -inkReview -logFile "$PWD/Output/reviewS27.log"
/usr/bin/time -l Builds/InkCourt09_S27.app/Contents/MacOS/* -screen-fullscreen 0 -screen-width 1280 -screen-height 720 -relicStress -logFile "$PWD/Output/stressS27.log" 2> Output/memoryS27.txt
grep COMPLETE Output/stressS27.log
Builds/InkCourt09_S27.app/Contents/MacOS/* -screen-fullscreen 0 -screen-width 1280 -screen-height 720 -runVerify -logFile "$PWD/Output/runS27.log"
