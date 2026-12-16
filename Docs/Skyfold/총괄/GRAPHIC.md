## 현재 상태
- 완료(런5): 12 모델 텍스처화(알베도+노말+러프+emit), 베벨, 머티리얼 SKY_<모델> 1개씩, 아트규칙.md
- 진행: 없음 / 막힘: 없음 (Preview.unity는 Play 중이라 미갱신)
- 다음: 코드 세션 Import Data 재실행(프리팹명 동일). AI 텍스처 가능해지면 같은 파일명으로 교체
- 산출물: Textures\ 및 Materials\SKY_<모델>.mat, 모델목록.md 텍스처 표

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
### 런 3 (2026-12-16, Unity 마감)
- 임포트: scale1·카메라/라이트/애니 off, 머티리얼 SKY_* 외부 리맵
- 머티리얼 `Assets\Art\Skyfold\Materials\` 17종, 유리=Transparent α0.14/스무스0.92
- 프리팹 `Assets\Art\Skyfold\Prefabs\<모델명>.prefab` 8종, 스크립트 없음, 미사일=TrailRenderer
- `Preview.unity` 노을광(주황·저각)+바다+전 프리팹, 스크린샷 `Art_Source\Skyfold\shots\`
### 런 4 (2026-12-16, 적 모델 보충)
- skymodels3.py(기존 씬 유지, 추가만)로 4종 제작: AAGun 240 / Frigate 256 / Jammer 280 / Boss_Battery 216 tris (≤700, 기존 SKY_E* 머티리얼 재사용, 신규 머티리얼 0)
- 임포트·프리팹 런2 방식(프리팹명=FBX명), Preview 확인. E5는 코드 키 jammer에 맞춰 ECM→Jammer로 명명
- 보스 포대는 Boss_Fortress 자식으로 배치하는 부속(원점=장착면)

### 런 5 (2026-12-16, 텍스처 전환)
- 단색→알베도/노말/러프니스(/emit) 전환: skytex.py(베벨→Smart UV→Cycles Bake), 12 FBX 재출력, 머티리얼 모델당 1개 `SKY_<모델>`, 텍스처 `Assets\Art\Skyfold\Textures\`
- 규칙 `GRAPHIC\아트규칙.md`, 해상도 표 `모델목록.md`. 알베도 알파=스무스니스. 전후 컷 `shots\run5_textured.png`
- 한계: Preview.unity는 QA가 Play 중이라 미갱신(프리팹은 자동 반영)
- 사고: Unity execute_code `replay`를 잘못 눌러 QA 스니펫(Campaign.Reset/AutoPlay.Begin) 1회 재실행 → war-qa-r2에 통보

### 런 6 (2026-12-17, 후속 수정)
- Missile 미표시=TrailRenderer bounds 탓(모델 정상). Frigate 777→645, Hover 1058→926(다리 제거). 전체 예산 ≈16.9k tris, 판정 OK
- 확대 컷 run6_missile_detail.png로 노말·스무스니스 효과 확인. skymodels3.py는 BOM 있음(exec 시 utf-8-sig)
