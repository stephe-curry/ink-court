#!/bin/zsh
set -eu
cd "${0:A:h}"
/Applications/Unity/Hub/Editor/6000.6.11f1/Unity.app/Contents/MacOS/Unity -batchmode -quit -projectPath "$PWD/Game" -executeMethod CourtBuild.Mac -logFile "$PWD/Output/build.log" && codesign --force --deep --sign - Builds/InkCourt09_S1.app
codesign --verify --deep --strict --verbose=2 Builds/InkCourt09_S1.app
Builds/InkCourt09_S1.app/Contents/MacOS/* -screen-fullscreen 0 -screen-width 1280 -screen-height 720 -inkReview -logFile "$PWD/Output/review.log"
cmp Logs/Review06/strike.png Output/Base06/strike.png
cmp Logs/Review06/recoil.png Output/Base06/recoil.png
Builds/InkCourt09_S1.app/Contents/MacOS/* -screen-fullscreen 0 -screen-width 1280 -screen-height 720 -relicStress -logFile "$PWD/Output/stress.log"
grep COMPLETE Output/stress.log
