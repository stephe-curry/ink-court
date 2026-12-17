#!/bin/zsh
set -eu
cd "${0:A:h}"
NODE_PATH="$HOME/.cache/codex-runtimes/codex-primary-runtime/dependencies/node/node_modules" node checkGallery3a.cjs
