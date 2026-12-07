# Ashen Trial

Unity로 제작한 싱글 플레이 3D 보스 러시 액션 프로젝트입니다. 플레이어 전투와 보스별 패턴을 중심으로 업그레이드 선택, 결과 확인, 기록 저장까지 한 번의 플레이 흐름으로 연결했습니다.

**핵심 구현 기술**

- 스크립트 기반 전투 상태 머신과 애니메이션·공격 판정 동기화
- 보스별 공격 패턴과 투사체 Object Pool
- 업그레이드 미리보기와 실제 적용 로직 공유
- 게임 진행 상태 관리와 전투 통계·최고 기록
- 한국어·영어 Localization과 환경설정

[GitHub](https://github.com/jglee22/Ashen-Trial) · [전투 시스템 시연 영상(이전 버전)](https://youtu.be/GOsEh-dBHrQ)

<img width="640" height="360" alt="AshenTrial_README_Showcase" src="https://github.com/user-attachments/assets/58c8cf5e-2dd4-473a-9f0b-9518e745e9b2" />

## 프로젝트 개요

| 항목 | 내용 |
|---|---|
| 장르 | 3D 보스 러시 액션 |
| 엔진 | Unity 6000.4.2f1, URP 17.4.0 |
| 조작 | 키보드와 마우스 |
| 주요 기술 | C#, Input System, uGUI, TextMeshPro, Localization, AudioMixer |
| 빌드 씬 | `Title` → `Main` |

타이틀에서 게임을 시작하면 세 보스와 순서대로 전투합니다. 첫 번째와 두 번째 보스 처치 후 업그레이드를 선택하며, 사망 또는 최종 보스 처치 시 결과를 확인하고 재시도하거나 타이틀로 돌아갈 수 있습니다.

```text
타이틀 → 보스 1 → 업그레이드 → 보스 2 → 업그레이드 → 보스 3 → 클리어
                     전투 중 사망 → 게임 오버 → 재시도 / 타이틀
```

## 조작 방법

| 입력 | 동작 |
|---|---|
| WASD | 이동 |
| 마우스 왼쪽 | 일반 공격 및 3연타 콤보 |
| 마우스 오른쪽 | 강공격 |
| Space | 회피 |
| Esc | 전투 중 일시정지 / 재개 |

## 핵심 구현

### 플레이어 전투와 애니메이션 동기화

- `PlayerCombat`은 공격을 `Idle → Windup → Active → Recovery` 상태로 관리합니다. Recovery의 콤보 입력 구간에서 다음 공격을 예약하고, 강공격은 별도 준비·판정·회복 시간과 판정 크기를 사용합니다. 일반 공격은 Straight → Hook → Uppercut의 3연타이며 FINISHER 효과는 3타에 적용됩니다.
- 판정 누락을 줄이기 위해 Active 시작 시 `OverlapBox`로 이미 겹친 대상을 확인하고, 이동 중 `BoxCastAll`과 Trigger를 사용합니다. 공격 한 번에 같은 `Health`를 중복 타격하지 않도록 대상 집합을 관리합니다.
- `PlayerAnimationDriver`는 게임플레이의 Windup·Active·Recovery 구간과 애니메이션의 타격·회복 지점을 대응시켜 구간별 재생 속도를 조정합니다. 공격 속도 업그레이드와 Hit Stop이 있어도 게임플레이 판정에 맞춰 애니메이션을 재생하도록 구성했습니다.
- 이동과 회피는 `CharacterController`를 사용하고, 회피 중 무적 시간을 적용합니다. 이동 방향은 Blend Tree에 전달합니다. 별도 `IKTest` 씬에서는 Animation Rigging의 `TwoBoneIKConstraint` 가중치를 전환하는 실험을 구성했습니다.

### 보스와 환경 상호작용

| 보스 | 주요 패턴 |
|---|---|
| Boss 01 — 근접 | 근접 콤보, 경로를 고정하는 돌진, 원형 범위 공격 |
| Boss 02 — 원거리 | 거리 유지, 직선·부채꼴 투사체, 지면 범위 공격 |
| Boss 03 — 기동 | 돌진 타격, 방사형 투사체, 순차 지면 폭발 |

보스별 Config와 Controller를 사용하며 체력이 50%에 도달하면 Phase 2로 전환합니다. 시작한 패턴은 당시의 Phase 값을 유지합니다. Boss 02와 Boss 03의 투사체는 Object Pool에서 재사용하고, 비활성화 및 사망 시 회수합니다.

파괴 가능한 기둥은 Boss 01의 Charge와 Boss 03의 DashStrike에 반응합니다. 파괴 전후 오브젝트를 전환하고 파편에 힘을 가하며, 다음 보스 전투 전 원상 복구합니다. 카메라 흔들림, Hit Stop, 피해 숫자, 피격 플래시와 효과음으로 전투 결과를 전달합니다.

### 업그레이드 선택과 미리보기

<img src="Captures/upgrade.png" alt="업그레이드 선택 및 능력치 미리보기" width="640" />

보스 1·2 처치 후 7종 중 아직 선택하지 않은 업그레이드 3개를 무작위로 제시합니다. `UpgradeDefinition`은 정적 효과를, `PlayerUpgradeState`는 현재 Run의 배율을 관리해 원본 Config를 변경하지 않습니다.

카드는 현재 수치와 선택 후 예상 수치를 표시합니다. 배율 미리보기와 실제 적용은 `PreviewMultiplier`를 공유하며, 체력 증가도 `Health`의 미리보기 메서드를 사용합니다. 체력 변화로 조건부 공격력에 영향이 있을 때 관련 수치도 표시합니다. 획득 목록과 카드 등장·호버·선택 피드백을 제공하고 선택 완료 후 다음 보스로 전환합니다.

| 업그레이드 | 효과 |
|---|---|
| POWER | 공격력 증가 |
| SWIFT | 이동 속도 증가 |
| VITALITY | 최대 체력 증가 및 체력 회복 |
| FURY | 공격 속도 증가 |
| QUICKSTEP | 회피 쿨다운 감소 |
| FINISHER | 콤보 3타 피해 증가 |
| DESPERATION | 체력이 50% 이하일 때 공격력 증가 |

### 게임 진행, 일시정지, 통계와 기록

<img src="Captures/run_complete_events.png" alt="도전 완료 및 전투 통계 화면" width="640" />

| 일시정지 | 최고 기록 |
|---|---|
| <img src="Captures/pause.png" alt="일시정지 화면" width="480" /> | <img src="Captures/records_events.png" alt="최고 기록 화면" width="480" /> |

결과와 기록 화면은 Unity 연동 도구로 전투 이벤트와 업그레이드 선택을 재현해 촬영한 예시입니다.

`GameFlowController`가 전투, 보스 처치, Game Over, Run Complete 상태와 보스 전환을 관리합니다. 전투 중에만 일시정지할 수 있으며, 시간 배율과 플레이어 입력을 제어하고 재개 시 이전 시간 배율을 복원합니다. 재시작과 타이틀 전환 전에 시간 상태를 정리합니다.

`RunCombatStats`는 보스별 전투 시간, 가한 피해와 받은 피해, 처치 및 최종 체력을 집계합니다. 실제 경과 시간을 사용하면서 일시정지 구간은 제외합니다. 결과 화면에서 전투 통계와 획득 업그레이드를 보여주고, `PersonalRecords`는 보스별 처치 시간과 전체 클리어 최고 기록을 `PlayerPrefs`에 저장해 최초 기록·신기록 등을 비교합니다.

### UI, 현지화와 오디오

| 타이틀 | 환경설정 |
|---|---|
| <img src="Captures/title.png" alt="타이틀 화면" width="480" /> | <img src="Captures/settings.png" alt="환경설정 화면" width="480" /> |

- `Health`와 게임 진행 상태 이벤트를 HUD·결과 및 피드백에 연결하고, 활성화·비활성화 시 구독을 관리합니다.
- Unity Localization String Table과 TextMeshPro를 사용해 한국어·영어 UI를 제공하며 언어 변경 시 관련 화면을 갱신합니다.
- 환경설정에서 Master·BGM·SFX 볼륨과 언어를 조절합니다. 슬라이더 값을 데시벨로 변환해 AudioMixer에 적용하고 설정은 `PlayerPrefs`에 저장합니다.

## 성능 분석과 알려진 제한

Unity Profiler로 Editor 전투 환경의 CPU·GPU 사용과 프레임 시간, GC Alloc, 렌더링 지표를 분석했습니다. 이는 Editor 측정 결과이며 독립 실행 빌드의 성능과 구분합니다.

Windows Release 빌드의 자동화 검증 중 종료 시 네이티브 크래시가 발생했습니다. 이후 직접 실행하고 종료한 검증에서는 3회 연속 Exit Code 0을 확인했습니다. 크래시의 근본 원인은 확인되지 않았으며, 특정 빌드에서 문제가 해결됐다고 단정하지 않습니다.

## 에셋 및 구현 범위

캐릭터, 애니메이션, 환경, 오디오의 일부는 서드파티 에셋입니다. 플레이어 전투 규칙, 보스 로직, 진행 흐름, 업그레이드, 기둥 상호작용 및 연출 연동은 프로젝트에서 구현했습니다.

타이틀 배경 이미지는 AI로 생성한 이미지를 사용했습니다.

타이틀 제목에는 Cinzel SemiBold를 사용합니다. 폰트 라이선스는 `Assets/Fonts/Cinzel/OFL.txt`의 SIL Open Font License 1.1입니다.

강화 아이콘은 Lorc의 [Crossed Swords](https://game-icons.net/1x1/lorc/crossed-swords.html), [Wingfoot](https://game-icons.net/1x1/lorc/wingfoot.html), [Heart Bottle](https://game-icons.net/1x1/lorc/heart-bottle.html), [Quick Slash](https://game-icons.net/1x1/lorc/quick-slash.html), [Sprint](https://game-icons.net/1x1/lorc/sprint.html), [Blade Fall](https://game-icons.net/1x1/lorc/blade-fall.html), [Broken Heart](https://game-icons.net/1x1/lorc/broken-heart.html)를 [Game-icons.net](https://game-icons.net/)에서 제공하는 [CC BY 3.0](https://creativecommons.org/licenses/by/3.0/)에 따라 사용했습니다. PNG 원본은 수정하지 않았으며 게임 UI에서 크기와 색상을 적용합니다.
