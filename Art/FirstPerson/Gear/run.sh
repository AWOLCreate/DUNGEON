#!/bin/sh
# ./run.sh <Piece|all> [res 1024] [grey] [nopic] [noexport]
S=pieces; case "$1" in Fist*) S=fists;; esac
"/c/Program Files (x86)/Steam/steamapps/common/Blender/blender.exe" -b --factory-startup -P "C:/Users/Titan/Documents/Dungeon/Art/FirstPerson/Gear/$S.py" -- "$@" 2>&1 | grep -vE "^Fra|Saved|Time:|^$|Blender 5|quit|Deprec|use_nodes" | tail -40
