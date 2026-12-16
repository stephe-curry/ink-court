#!/bin/zsh
cd "${0:A:h}"
Builds/InkCourt08_M2.app/Contents/MacOS/InkCourt -screen-fullscreen 0 -screen-width 1280 -screen-height 720 -m1perf -logFile "$PWD/Output/bench.log"
