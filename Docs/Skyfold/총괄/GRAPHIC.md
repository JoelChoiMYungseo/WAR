## 현재 상태
- 완료: 8개 FBX 내보내기(제트·호버·항모·디오라마(베이스/바다/돔)·적2·보스·미사일), 전부 ≤650 tris
- 완료: 자료조사 `Docs\Skyfold\GRAPHIC\자료조사.md`, 모델 표 `GRAPHIC\모델목록.md`
- 막힘: 없음(Blender 애드온 구버전 protocol 19이나 동작). 머티리얼은 단색뿐, Unity 쪽 URP 머티리얼 매핑·유리 돔 투명 설정 미적용
- 다음: Unity 임포트 확인(.meta 생성됨)·프리팹/머티리얼 연결은 코드 세션, 디테일 업(항모 갑판, 보스), 구름/노을 에셋
- 산출물: `Assets\Art\Skyfold\Models\*.fbx`, `Art_Source\Skyfold\Skyfold_Models.blend`+`scripts\`

## 자료조사 TOP5 (전체: Docs\Skyfold\GRAPHIC\자료조사.md)
1. EdyJ/blender-to-unity-fbx-exporter (MIT, ★1292): Blender→Unity FBX 좌표/스케일 해결
2. ColinLeung-NiloCat/UnityURPToonLitShaderExample (MIT, ★7904): 저폴리 툰 셰이더 베이스
3. CyberAgentGameEntertainment/NovaShader (MIT, ★1684): 미사일 트레일/폭발 URP 파티클
4. Cyanilux/URP_BlitRenderFeature (MIT, ★703): 틸트시프트 패스 뼈대
5. oculus-samples/Unity-NorthStar (MIT, ★474): Quest URP 설정 참조(포비티드 근거 Patney 2016)

## 런 로그
### 런 1 (2026-12-16)
- Blender MCP 연결 실패(9876, blender.exe 없음) → 모델 0개, 스크립트 2종 작성(Art_Source\Skyfold\scripts)
- 자료조사.md 작성(깃 8/논문 7, 인기순)
### 런 2 (2026-12-16)
- Blender 5.3.1 연결 후 8개 FBX 제작·내보내기(모델목록.md 표), .blend 저장
- 버그 수정: 머티리얼 태깅(bmesh 면 슬라이스→버텍스 기준), yz 미러, 미익 간격
- 렌더 확인: 전투기·항모·전체 배치 컷만(머티리얼 뷰포트). 유리 돔은 알파재질→Unity 측 투명 설정 필요
- 결정: 제트/호버는 별도 메시, 원점=기체 중심, 기수 +Z, 단색 머티리얼 `SKY_*`
