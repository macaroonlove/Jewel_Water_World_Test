# 💎 Jewel Water World Clone Project
> 쥬얼 워터 월드(Jewel Water World)의 핵심 메커니즘을 3일간 집중적으로 구현한 모작 프로젝트입니다.

---

## 📺 Project Showcase

| 에디터 가이드 (Editor View) | 게임 플레이 (Runtime View) |
| :---: | :---: |
| [![Editor Video](https://img.youtube.com/vi/DCwRA4hpi6M/0.jpg)](https://youtube.com/shorts/DCwRA4hpi6M) | [![Runtime Video](https://img.youtube.com/vi/wQboALTFXbI/0.jpg)](https://youtube.com/shorts/wQboALTFXbI) |
| *이미지를 클릭하면 유튜브 영상으로 이동합니다.* | *이미지를 클릭하면 유튜브 영상으로 이동합니다.* |

---

## 🛠 Project Overview

| 항목 | 상세 내용 |
| :--- | :--- |
| **개발 기간** | **2026.01.22 ~ 2026.01.24 (3일)** |
| **개발 환경** | Unity 6000.1.2f1, DOTween, UniTask |
| **핵심 목표** | 레벨 에디터 제작 및 3-Match 퍼즐 특수 알고리즘 구현 |

### ✅ 구현 기능 (Implemented)

#### 🛠 Level Design Tools (Editor)
* **Custom Map Editor**: 클릭만으로 타일을 생성/삭제하고 중력 방향(Next Direction)을 설정하는 직관적인 에디터 툴 구현.
* **Layout Serialization**: `ScriptableObject`를 활용하여 맵 구조, 초기 보석 배치, 타일 데이터를 에셋 형태로 저장 및 로드.
* **Palette System**: 퍼즐에 사용될 보석 종류와 특수 아이템 데이터를 SO 기반 팔레트로 관리하여 확장성 확보.

#### 🎮 Puzzle Logic (Runtime)
* **정밀 매칭 알고리즘**: 
    * 직선 3/4/5개 판정 및 무지개 보석 생성 로직.
    * **L자(폭탄)** vs **T자(X보석)** 구분 알고리즘 (교차점 위치 데이터 분석).
    * **2x2(가오리)** 사각형 매칭 판정.
* **커스텀 중력 & 흐름 시스템**: 타일별 데이터 기반 가변적 낙하 및 자동 리필 시스템.
* **비동기 FSM 구조**: `UniTask`를 사용하여 Swap -> Match -> Remove -> Gravity 단계를 연출과 동기화.

### ❌ 미구현 기능 (To-be-Implemented)
* **특수 블록 파괴 효과**: 생성된 특수 아이템 사용 시 실제 보드 파괴 로직(Line, Bomb 등).
* **특수 조합(Combo)**: 특수 아이템끼리 교체 시 발생하는 대규모 파괴 시너지.
* **인게임 UI**: 스코어 시스템, 턴 제한 및 목표 달성 팝업.
* **게임 클리어/실패**

---

## 🚀 Key Features

### 1. Flow-Field Baking System
단순한 하단 낙하 방식의 한계를 극복하기 위해 **웨이포인트 기반 플로우 필드(Flow-Field)** 알고리즘을 도입했습니다.
* **경로 사전 계산**: 에디터에서 설정한 노드들을 추적하여 타일 간 최단 경로 벡터를 사전 계산합니다.
* **최적화된 연산 효율 - O(1)**: 런타임 연산을 최소화하기 위해 구워진 데이터(`nextDirection`)를 즉시 참조하며, 복잡한 맵 구조에서도 연산 부하 없이 블록 흐름을 제어합니다.
* **유연한 레벨 설계**: 다중 `flowGroup` 지원으로 블록이 갈라지거나 합쳐지는 비정형 중력 기믹 설계가 가능합니다.

---

## 🏗 System Architecture
- **MapLayoutTemplate**: 맵의 구조와 타일 데이터를 담는 ScriptableObject.
- **BoardGravityLogic**: 타일의 방향 데이터를 해석하여 블록의 이동 경로를 계산하는 로직.
- **BoardMatchDetectorLogic**: 매칭 형태와 특수 블록 종류를 판정하는 핵심 엔진.
- **PuzzleFSM**: 퍼즐의 전체 상태를 제어하며 애니메이션과 데이터 갱신을 동기화.
