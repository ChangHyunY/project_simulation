# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## 프로젝트 개요

연금술 가게 경영 시뮬레이션. Unity 6.3 LTS, PC 대상, 3D 탑뷰 로우폴리.

현재 저장소는 비어 있다 (아직 Unity 프로젝트, 빌드·테스트 설정, README 없음). Unity 프로젝트가 추가되면 이 파일에 빌드·테스트 명령과 코드 구조를 채워 넣는다.

## 참고 문서

- 기획서: https://claude.ai/artifact/UEs8shTFNkMZYKwS7BFLjg
- 기술 구성서: https://claude.ai/artifact/SVkZwUsH5EgqRwqpjeGrB4
- 플레이 프로토타입: https://claude.ai/artifact/SGbe7AMc9JMrwjZe54Fz7N
- 버튼별 UI 화면 모음: https://claude.ai/artifact/F48XMnWubvqUvg4qKMTAfc
- 가게 3D 목업: https://claude.ai/artifact/WFspMktC5crd8fwAeBRpY7
- 약초 채집지 3D 목업: https://claude.ai/artifact/WstqdnqkMknwCWdpwHUt4N

게임 규칙과 수치의 기준은 기획서다.

## 작업 규칙

- 프로토타입 UI는 UI 화면 모음을 기준으로 한다. 새 UI는 화면 모음에 먼저 만든 뒤 프로토타입에 옮긴다.
- 기획 수정은 기획서, 기술 구성서, 프로토타입 세 곳에 모두 반영한다.

## PR 충돌 방지 규칙

- 한 PR은 한 씬을 맡는다. 같은 씬을 여러 PR이 동시에 수정하지 않는다.
- 씬에 직접 배치하지 않고 기능별 프리팹으로 나눈다. (예: HUD 창 하나 = 프리팹 하나)
- 공용 파일(메인 씬, 공용 UI 루트 프리팹)을 고쳐야 하면 먼저 알리고, 그 PR을 먼저 머지한다.
- 기획 변경 PR은 한 번에 하나만 열어 둔다.
- 브랜치 이름은 `feature/주제`처럼 의미 있게 짓고, PR 본문에 건드릴 파일을 적는다.