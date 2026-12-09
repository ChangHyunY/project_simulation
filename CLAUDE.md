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

게임 규칙과 수치의 기준은 기획서다. 아래 요약과 기획서가 다르면 기획서를 따른다.

## 작업 규칙

- 프로토타입 UI는 UI 화면 모음을 기준으로 한다. 새 UI는 화면 모음에 먼저 만든 뒤 프로토타입에 옮긴다.
- 기획 수정은 기획서, 기술 구성서, 프로토타입 세 곳에 모두 반영한다.

## 주요 기획 결정 (2026-12-09 기준)

- 작업 종류: 건설, 응대, 운반, 진열, 조제, 정제, 연구, 정리, 조리, 채집. 작업별 우선순위는 x(안 함) 또는 -2~2 (기본 0), 실내/실외 구분이 있다.
- 직군은 고용 특성으로 표현한다: 정제사(정제), 연금술사(조제), 학자(연구), 요리사(조리), 짐꾼(운반).
- 욕구: 최대치에 도달해도 1시간은 버틴다. 그 뒤 피곤하면 그 자리에서 수면, 배고프면 식사.
  - 침대가 없으면 선 자리에서 자고 수면 시간 +2시간.
  - 식탁이 없으면 선 채로 먹고 회복량 80%.
  - 자유 시간에는 오락 가구를 우선 사용한다.
- 음식: 약초류에 베리 추가. 조리대의 첫 음식은 베리죽.
- 시설 완성품 칸은 최대 5개이며, 운반 작업으로 창고에 옮긴다.
