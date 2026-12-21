#!/bin/sh
# sheet.sh <folder> [Clip ...]: contact sheets of the authored movement.
cd "$(dirname "$0")"
"/c/Program Files (x86)/Steam/steamapps/common/Blender/blender.exe" -b DUNGEON_Forsaken_King.blend --python king.py -- sheet "$@" 2>&1 | grep -v "Saved\|Time:\|^$\|Fra:"
