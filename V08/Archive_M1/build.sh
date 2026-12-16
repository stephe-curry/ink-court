#!/bin/zsh
set -e
cd "${0:A:h}"
mkdir -p Output/Saved Scratch Builds
sh plugin.sh
/Applications/Unity/Hub/Editor/6000.6.11f1/Unity.app/Contents/MacOS/Unity -batchmode -quit -projectPath "$PWD/Game" -executeMethod CourtBuild.Mac -logFile "$PWD/Output/build.log"
codesign --force --deep --sign - Builds/InkCourt08_M1.app
zsh replay.sh matrix
python3 stats.py matrix
zsh bench.sh
python3 publish.py
