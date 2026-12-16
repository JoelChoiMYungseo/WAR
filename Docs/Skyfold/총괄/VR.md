## 현재 상태
- 완료: VR 입력 통합 조사·계획, 기준기기 Quest Pro·시선 1순위로 개정(§2②, U4/U4b, §5-1)
- 진행: 없음 / 막힘: Meta Core 210↔Unity 6000.5.3f1 공식 호환 문구 ❓(U1에서 설치 검증)
- 핵심: Quest Pro Depth API 미지원(손 오클루더 대안), 시선 정확도 약 1.7~2.2° → 흡착≥2.5°, U4b 오선택률 측정 씬
- 다음: 코드 세션이 U0(PointerState pickRay/dragRay 분리)→U1(패키지 설치) / 산출물 `VR/통합계획.md`

## 런 로그
### 런 1 (2026-12-16)
- 산출 `Docs/Skyfold/VR/통합계획.md`; Unity 프로젝트·manifest 무변경, 커밋·푸시 없음
- 패키지: OpenXR 1.18.1 / XR Hands 1.10.0 / Meta Core·MRUK 210.0.0(min 6000.0.66f2) / XRI 3.7.0(보류) / Simulator=독립 런타임
- 설계: PointerState에 pickRay·dragRay 추가, InputLayer.AddSource, `Input/XR/` 별도 asmdef(versionDefines)
- 개정: 기준 Quest Pro+시선 1순위(OVRPlugin 시선 API, ETFR), Quest 3/3S는 폴백
- 단위 U0~U9, 실기기 불가=시선 정확도·오클루전 체감·성능·권한 다이얼로그
- 샘플: TheWorldBeyond 371·FirstHand 316·Discover 310(MIT), DepthAPI 294(라이선스 ❓ 링크만)
