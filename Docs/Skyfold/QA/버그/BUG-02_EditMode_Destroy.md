**제목**: [코드] Vis.Prim 등 Destroy() 사용으로 EditMode에서 [Error] 로그
**심각도**: S4  **영역**: 코드  **재현율**: 5/5
**빌드·환경**: 에디터 EditMode 테스트  **관련 TC**: —
**전제**: EditMode에서 `Game.StartOperation`/`SpawnEnemy`
**재현 절차**: 1. EditMode 테스트에서 작전 시작
**기대 결과**: 로그 에러 없음  **실제 결과**: "Destroy may not be called from edit mode" 다수
**증거**: Vis.cs:13 스택트레이스
**비고**: 플레이 영향 없음. 테스트는 ignoreFailingMessages로 우회. CR-02
