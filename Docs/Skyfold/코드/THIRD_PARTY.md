# THIRD_PARTY — 반입 코드 기록
허용 라이선스(MIT/Apache/CC0)만 코드 반입. 후보 조사 전체는 [자료조사.md](자료조사.md).

| 출처 | 라이선스 | 가져온 파일 | 상태 |
|---|---|---|---|
| (없음) | — | — | 프로토 관문1의 `Assets/Scripts/Skyfold/*`는 전부 자체 작성. 알고리즘 개념(boids·비례항법·가우시안 흡착)만 문헌 참고, 코드 복사 없음 |

## 반입 후보(미반입, MIT)
- oculus-samples/Unity-TheWorldBeyond — scene-api 테이블 인식 단계
- oculus-samples/Unity-FirstHand — 손 핀치 구현 참고
- oculus-samples/Unity-NorthStar — MR 앵커/배치 구조

## 참고 링크만(라이선스 불명/비허용 — 코드 반입 금지)
- Unity-Technologies/XR-Interaction-Toolkit-Examples (NOASSERTION)
- oculus-samples/Unity-PassthroughCameraApiSamples, Unity-DepthAPI (NOASSERTION)
- Brackeys/Homing-Missile, Matthew-J-Spencer/Homing-Missile (무라이선스)
- ninpl/TacticTurnBased (GPL-3.0)

## 패키지
- manifest.json 변경 없음(Meta XR SDK 미추가). 입력은 기존 com.unity.inputsystem만 사용. Meta SDK/XR Hands는 실기기 단계에서 `IPointerSource` 구현과 함께 추가 예정.
