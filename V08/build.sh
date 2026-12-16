#!/bin/zsh
set -e
cd "${0:A:h}"
mkdir -p Output/Saved Scratch Builds
/Applications/Unity/Hub/Editor/6000.6.11f1/Unity.app/Contents/MacOS/Unity -batchmode -quit -projectPath "$PWD/Game" -executeMethod CourtBuild.Mac -logFile "$PWD/Output/build.log"
codesign --force --deep --sign - Builds/InkCourt08_M2.app
zsh replay.sh matrix
python3 stats.py matrix
zsh bench.sh
python3 colorcheck.py
python3 wall_m2.py
python3 report_m2.py
