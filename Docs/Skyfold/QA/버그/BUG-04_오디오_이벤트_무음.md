**제목**: [오디오] BattleStart/PlanPhase/ExecutePhase/BattleEnd 테이블 엔트리 없음
**심각도**: S4  **영역**: 오디오  **재현율**: 1/1
**빌드·환경**: 에디터  **관련 TC**: —
**재현 절차**: 1. `DataIntegrityTests.AudioTable_Assigned_WarnMissing` 경고 확인
**기대 결과**: 이벤트맵의 모든 이벤트에 클립/의도적 무음 표시  **실제 결과**: 4개 엔트리 없음(BGM 전환 트리거용일 수 있음)
**비고**: 의도라면 무시. SOUND 확인 필요. CR-05
