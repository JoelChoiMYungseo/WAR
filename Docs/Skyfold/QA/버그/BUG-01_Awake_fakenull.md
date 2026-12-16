**제목**: [코드] Game.Awake `GetComponent<T>() ?? AddComponent<T>()` — 컴포넌트 부재 시 NRE
**심각도**: S4  **영역**: 코드/UI  **재현율**: 5/5 (EditMode 테스트 셋업)
**빌드·환경**: 1cfa509+WIP · 에디터 · 마우스 시뮬 · 관련 TC: 없음
**전제**: MissileSwarm/InputLayer/SkyfoldAudio가 없는 GameObject에 Game 추가
**재현 절차**: 1. 빈 GameObject에 `Game` 추가 2. `Awake` 실행
**기대 결과**: 누락 컴포넌트 자동 추가
**실제 결과**: Unity 에디터의 fake-null 때문에 `??`가 대체하지 않아 NRE (`MissileSwarm.Release`)
**증거**: 테스트 SetUp 스택트레이스(MissileSwarm.cs:96 ← Game.Teardown)
**추정 원인**: UnityEngine.Object에 `??` 사용
**비고**: 현 씬은 컴포넌트가 선배치되어 플레이 영향 없음. CR-01
