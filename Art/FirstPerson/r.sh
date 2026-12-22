#!/bin/sh
# ./r.sh <sheet> [high]
"/c/Program Files (x86)/Steam/steamapps/common/Blender/blender.exe" -b --factory-startup -P "C:/Users/Titan/Documents/Dungeon/Art/FirstPerson/review.py" -- "$@" 2>&1 | grep -vE "^Fra|Saved|Time:|^$|Blender 5|quit" | tail -25
