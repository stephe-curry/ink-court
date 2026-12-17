#!/bin/zsh
set -eu
cd "${0:A:h}/.."
Builds/InkCourt09_S27.app/Contents/MacOS/* -screen-fullscreen 0 -screen-width 1280 -screen-height 720 -frames27 -logFile "$PWD/Output/framesS27.log"
