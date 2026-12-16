#!/bin/sh
# 클론 후 1회 실행: sh tools/setup.sh "<UnityYAMLMerge.exe 경로>"
# 예) sh tools/setup.sh "C:/Program Files/Unity/Hub/Editor/6000.3.30f1/Editor/Data/Tools/UnityYAMLMerge.exe"
git config core.hooksPath .githooks
[ -n "$1" ] && git config merge.unityyamlmerge.name "Unity SmartMerge" && git config merge.unityyamlmerge.driver "\"$1\" merge -h -p --force %O %B %A %A"
