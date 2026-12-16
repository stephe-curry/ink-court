#!/bin/zsh
set -e
cd "${0:A:h}"
Builds/InkCourt08_M2.app/Contents/MacOS/InkCourt -batchmode -m1 -logFile "$PWD/Output/$1.log"
