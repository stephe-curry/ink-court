#!/bin/zsh
set -eu
cd "${0:A:h}"
/Applications/Unity/Hub/Editor/6000.6.11f1/Unity.app/Contents/MacOS/Unity -batchmode -quit -projectPath "$PWD/Game" -executeMethod CourtBuild.Mac -logFile "$PWD/Output/buildS2.log" && codesign --force --deep --sign - Builds/InkCourt09_S2.app
codesign --verify --deep --strict --verbose=2 Builds/InkCourt09_S2.app
Builds/InkCourt09_S2.app/Contents/MacOS/* -screen-fullscreen 0 -screen-width 1280 -screen-height 720 -inkReview -logFile "$PWD/Output/reviewS2.log"
Builds/InkCourt09_S2.app/Contents/MacOS/* -screen-fullscreen 0 -screen-width 1280 -screen-height 720 -relicStress -logFile "$PWD/Output/stressS2.log"
grep COMPLETE Output/stressS2.log
Builds/InkCourt09_S2.app/Contents/MacOS/* -screen-fullscreen 0 -screen-width 1280 -screen-height 720 -plumVerify -logFile "$PWD/Output/plum.log"
Builds/InkCourt09_S2.app/Contents/MacOS/* -screen-fullscreen 0 -screen-width 1280 -screen-height 720 -runVerify -logFile "$PWD/Output/run.log"
