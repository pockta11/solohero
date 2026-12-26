# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project Overview

**SoloHero** — 세로 화면 2D 횡스크롤 **방치형 RPG**(잉크 셀 그림체, D-168) (1인 개발, Android 단독).
히어로가 오른쪽으로 자동 전진하며 적을 처치하고, 플레이어는 전투를 조작하지 않는다. 입력은 성장 결정(강화·가챠·스킬·파밍 스테이지·광고)뿐이다. 앱을 끈 시간이 골드가 되는 오프라인 축적(최대 6시간)과, 확률을 공시하는 100회 천장 장비 가챠가 두 축이다.

**설계 기조: 장르 표준 모방.** 버섯커 키우기·세븐나이츠 키우기·Soul Strike의 관습을 따르고 고유 설계는 두지 않는다.

- **Engine**: Unity **2022.3.62f3** — **Personal/Pro로 받을 수 있는 마지막 2022.3 패치** (63f1+는 Industry/Enterprise 전용 xLTS). Unity 6 아님, `Awaitable` 없음, C# 9
- **Render**: URP 14.0.12, `Renderer2D`, Pixel Perfect (기준 270×480 정수 4배, 아트 1칸 = PPU 32 단위; D-168 잉크 셀 캐릭터는 PPU 96, 이펙트 PPU 64, 맵 PPU 96)
- **Screen**: **Portrait 1080×1920** 고정
- **Platform**: Android AAB, 타깃 API 36, minSdk 24. **출시 스토어 = 원스토어(ONE store)** (D-187, 2026-12-26에 Google Play에서 전환) **+ Google Play**(결제 상품을 뺀 같은 게임, AdMob 광고 제한을 풀려고 — D-189)
- **Payments**: 원스토어 인앱결제 SDK V21(21.04.00), 공식 Unity 플러그인 v1.3.4 (`Assets/OneStoreCorpPlugins`, 벤더 원본 — 수정 금지). Google Play 빌드에는 들어가지 않는다
- **Backend**: Firebase Auth(익명) / Realtime Database / Analytics
- **Ads**: Google Mobile Ads Unity 11.5.0 (Android `play-services-ads` 25.4.0), 보상형만
- **Async**: UniTask v2.5.11 · **Tween**: DOTween · **JSON**: Newtonsoft 3.2.1 · **UI**: uGUI + TMP

## 현재 상태 (2026-10-15)

**2D 리빌드 — E1~E8 구현 완료(대부분 review), E9 출시 준비·QA 진행 중.** 3D 쿼터뷰 구현은 2026-09-19에 전면 폐기했다. 1-09(빌드 파이프라인·API 36·16 KB, JDK 11 확정)와 1-03(정리·구조 이행) 완료. 레거시 격리 폴더는 2026-09-28 이식 완료로 삭제.

| 문서 | 경로 | 역할 |
|---|---|---|
| **GDD** | `_bmad-output/planning-artifacts/gdds/gdd-solohero-2026-09-20/gdd.md` | 설계 단일 출처. `Number Balancing` 상수표가 모든 수치의 원본 |
| Epics | 같은 폴더 `epics.md` | 10 에픽 / 144 스토리 (E10 = 출시 후 1년 로드맵) |
| Decision log | 같은 폴더 `decision-log.md` | D-001~D-189 |
| **Architecture** | `_bmad-output/planning-artifacts/architecture/arch-solohero-2026-09-20/game-architecture.md` | 결정 D1~D15, ADR 1~7, 구조, 패턴(코드 예시), 검증 |
| **Project context** | `_bmad-output/project-context.md` | **코드를 만지기 전에 읽는 규칙 62개.** 아키텍처와 충돌 시 아키텍처가 우선 |
| 출시 후 1년 계획 | `_bmad-output/planning-artifacts/roadmap/content-roadmap-2026-10-14.md` | 365일 시뮬 측정, 후반 곡선, 콘텐츠 로드맵 L-01~L-24. 맨 위 진행 기록에 채택된 항목(D 번호). P0(L-01·02·03·04·08·11·16) 완료 = D-151~D-156 |

코드 작업은 `project-context.md` → 해당 절의 `game-architecture.md` 순으로 읽고 시작한다.

### 2026-09-27 진행
- **9-01 밸런스 시뮬레이터** `Tools > Balance > Run Simulation` (Core/Balance, 실제 `StageRunner` 헤드리스). 결과 `_bmad-output/implementation-artifacts/balance/`
- **9-02 튜닝** D-053~D-061 반영 — 무광고 1일 2-8 · 3일 3-9~4-2 · 7일 5-7. 남은 FAIL은 경계값 V-6a·V-7뿐. 중복 강화(D-062)·V-3a 가치 균형(D-063)·광고 부스터 1회(D-064)
- **성장 패널** 하단 탭바 + 캐릭터·장비·소환·스킬 패널. `Tools > Setup > Build Growth UI`로 씬 재생성
- Core 규칙 누락 수정: 보스 골드·EXP ×5, 스킬 해금 레벨, 기본 공격 히트 연결, 클리어 저장, 재실행 후 후퇴 유지, v1 장비 id 변환
- **E8 연출·오디오·적 다양화** (D-068~D-071): 적 8종·보스 3종(당시 돼지 5종 + 색 변형 — D-082로 교체), 풀 VFX·카메라 셰이크·크리티컬 숫자·골드 카운트업·강화 펀치·레벨업 링, 가챠 카드 연출, BGM 6 + SFX 18(CC0), 설정 팝업(BGM/SFX/이펙트 축소/30fps). `Tools > Setup > Build Art`가 전부 재생성. 보스 공격 배율 1.1(D-069) — 무광고 남은 FAIL은 V-7(플레이어 모델 의존)뿐
- **2026-09-28 출시 준비·QA** (D-072~D-076): 분석 이벤트(`GameplayTelemetry` + Firebase Analytics), 스토어 자료 `_bmad-output/implementation-artifacts/store/`, 저장 리비전(강제 종료 유실 방지), 스테이지 선택·뒤로가기·세이프 영역·보스 등장 배너·젬 골드 패키지·장비 아이콘, Legacy 폴더 삭제. QA 보고서 `implementation-artifacts/qa/`
- **에뮬레이터 QA**: `pwsh tools/qa/Qa.ps1 smoke|forcekill|idle|coldstart|scenarios|firstsession` (adb root로 저장 판독). 광고 WebView가 에뮬레이터에서 약 85초 후 앱을 죽이므로 QA는 `SOLOHERO_NO_ADS=1` 빌드로 (실기기 확인 필요, release-gate B-001)
- **2026-09-28 스킬 확장** (D-078~D-080): 스킬 3종 고정 → 24종 도감·스킬 소환(소환 탭의 장비/스킬 전환)·6슬롯·보유 효과. 컬러 스킬 VFX 14종·아이콘 24종·SFX 5종(절차 생성, `Art/Vfx`, `Art/Icons/Skills`), 화면 플래시·스킬명 팝업·적 상태 색. 스킬 패널 = 장착 슬롯 + 도감 그리드 + 상세(강화/장착). 무광고 곡선 유지(7일차 5-7~5-8)
- **2026-09-28 몹 무리·캐릭터 교체** (D-081~D-082): 몹 4마리씩 무리 등장(`SPAWN_WAVE_SIZE/GAP/SPACING`), 캐릭터 아트 Kings and Pigs → LuizMelo CC0(영웅 Hero Knight, 적 4종+색 변형, 보스 5종), 발밑 그림자. 변환 규칙: 여백 자르고 발 바닥 중앙, 적·보스 좌우 반전
- **2026-09-28 특성 트리·스킬 수동 발동·2등신 영웅** (D-085~D-088): 스킬 패널을 "스킬 / 특성" 두 페이지로 나누고 특성 트리(공격·수호·비전 3갈래 × 4단계, 레벨당 1포인트, 초기화 100젬, `Core/Talents`)를 추가. 스킬바 위 AUTO 토글(수동이면 슬롯 탭 발동). 시뮬 무광고 7일차 5-6~5-8. 탭 = 캐릭터·장비·소환·스킬·특성, 설정은 오른쪽 메뉴 레일, 광고 보상은 왼쪽 레일(D-089)
- **2026-09-29 귀여운 캐릭터·2.5D 전투** (D-090~D-092): 영웅·적 8종·보스 5종을 운빨존많겜식 절차 생성 도트로(`tools/art/charkit.py` + `hero.py` + `cast.py`, 보스도 1배). 전투는 원근 바닥(`floorgen.py`) + 몹 깊이 레인·레인별 크기·정렬(`Game/Combat/DepthLanes`), 카메라 y -0.6. 판정은 X축 그대로. 에뮬레이터 설치가 멈추면 `bundletool build-apks` 후 `adb install-multiple`
- **2026-10-01~02 3D 캐릭터·게임 품질** (D-096~D-099): 캐릭터 15종을 Blender 3D → 도트로(`python tools/art/build3d.py`, Blender 5.2), 클립 12장·20 fps·적 달리기 클립. 카메라는 `PixelCameraFit`(정수 배율; 2D Pixel Perfect 패키지 컴포넌트는 URP에서 동작 안 함). 전투 손맛(히트스톱·넉백·처치 튕김·흰 플래시 셰이더 `SoloHero/SpriteFlash`·처치 코인·숫자 쌓기). 배경·바닥·앱 아이콘 자체 제작(`bggen.py`·`floorgen.py`·`appicon.py`). 스킬 콤보(파쇄·점화), 고유 VFX 4종, 출석·일일 미션(`Core/Daily`, 메뉴 "일일 보상"), 일일 던전 골드·경험치(D-100, 메뉴 "던전"), 영웅 승급 4단계(D-101 → D-104 전직으로 대체), 동료 4종(D-102 → D-114 펫으로 확장). 골렘 = 3장 보스. 개발 빌드는 FPS 표시. 진행표 `implementation-artifacts/qa/quality-plan-2026-10-01.md`
- **2026-10-02 전직** (D-104): 메이플식 1·2차 전직(`Core/Jobs` `JobCatalog`·`JobService`, 저장 `jobId`). 초보자는 섬광 베기 + 기본 스킬 3종만, Lv 10 전사·마법사·궁수, Lv 30 2차 6종(나이트·버서커·화염술사·빙뢰술사·레인저·저격수). 직업이 주공격(섬광 베기 대체)·숙련 패시브·궁극기(2차, 스킬바 옆 별도 슬롯)를 정하고, 뽑기 스킬 21종은 계열 7종씩 같은 계열만 장착. 캐릭터 패널 초상화 아래 전직 버튼 → 선택 팝업(두 번 눌러 확정). 외형 `chibi3d.py` `JOB_LOOKS`(jobmage·jobpyro·jobcryo·jobarcher·jobranger·jobsniper), 전사 계열은 knight1·2·4 재사용. 시뮬은 `SimSettings.Job1/Job2` 경로로 돈다. 자동 스킬은 무리가 다 사거리에 들어오거나 영웅이 멈춰 교전할 때만 발동(D-105). UI 글꼴은 `Art/Fonts/SoloHeroJua.ttf`(둥근 Jua, 테두리+그림자), 상단바는 초상·체력·경험치 얇은 줄, 캐릭터 창 2×2 카드, 장비 창은 영웅 좌우 장비 칸(D-106)
- **2026-10-06 UI·아이콘·연출 다듬기** (D-107~D-108): 전직 후 자기 계열 스킬만·계열당 12종·몹 6마리 무리(D-107). 스킨 v3: 크림 판넬·금테 팝업·광택 버튼·남색 HUD/탭바(`tools/art/uigen3.py` → `Art/UI/Hd`, 1px = 1 캔버스 단위, `UiSkin.Hd`), 매끈한 UI 아이콘 30·장비 16·스킬 55종(`icongen3.py`·`equipgen3.py`·`skillgen3.py`, `UiSkin.Icon`·ArtBuilder가 Hd 우선), 판넬 항상 열림·팝업 리본/X/바깥 탭 닫기·눌림 탄성, 로딩 화면(`LoadingScreen`, 게임 씬 비동기 로드), 굵은 기본 VFX(`vfxgen2.py`), 무기 키운 캐릭터 재렌더. 판넬 글자색은 `UiPalette`(크림 위 진한 갈색), HUD 글자는 흰색+외곽선
- **2026-10-07 장신구·스킬·몹 확장** (D-109): 장비 8슬롯(장갑·목걸이·반지·귀걸이 추가, 32종, `EquippedSlots`)·장비 보유 효과(ATK +0.5/1/2/4%×강화), 장비 창 좌 장비 2×2·우 장신구 2×2. 스킬 계열당 16종(51종) + 표식(받는 피해 +%, `vfxmark`)·가속(쿨타임 가속) 효과. 몹 8마리 무리 × 2 = 스테이지 16마리, 적 성장률 1.155로 곡선 유지(무광고 7일 5-4~5-9). 밸런스 반복은 Mono 시뮬 드라이버(`BalanceSimulator.Run` 직접 호출), Core 테스트도 Mono로 빠르게 돌릴 수 있다
- **2026-10-07 전투 자연스러움·리텐션** (D-110~D-111): 몹이 걸어와 앞 3마리가 동시에 공격하고 나머지는 줄 서서 대기(`CombatWorld.AssignStands`), 역할 4종(고블린 일반·눈알 돌격·버섯 탱커·해골 뼈 투척, `EnemyRole`/`EnemyWaves`, 무리 HP 정규화). 적 HP 45·공격 2.6·성장 1.185, 보스 공격 2.5배·1장 보스 HP 6배, 오프라인 제수 2000, 스테이지 목표 12~25초. 첫 1분: 로딩 직후 환영 선물 + 무료 소환 카드 연출 + 강화 버튼 손가락. 가이드 퀘스트 바(`GuideQuestCatalog`/`Service`, 저장 `guideQuest`)와 전투력 표시·"+N" 팝업(`CombatPower`). 시뮬 무광고 1일 2-5~2-8 · 7일 5-3~5-9
- **2026-10-07 테두리·타격감** (D-112): `SoloHero/SpriteFlash` 셰이더가 캐릭터 실루엣 바깥 1텍셀 테두리(남색, 보스 진홍)를 그리고 피격 번쩍임에 함께 번쩍인다. UI 큰 영웅은 uGUI Outline. 피격 찌그러짐(치명타·콤보 더 세게 + 넉백 2배)·영웅 휘두름 늘어남·픽셀 파편(`HitParticles`, 원점 파티클은 `AlwaysSimulate` 필수 — 자동 컬링이면 카메라가 멀어질 때 멈춰 안 보인다)·영웅 피격 빨간 번쩍임·타격음 ±8% 음높이
- **2026-10-07 장비 7등급** (D-113): 장비만 일반·고급·희귀·영웅·전설·신화·고대 7단계(`GearGrade`; 스킬·동료·직업은 4단계 `Grade`, UI는 `ToGearGrade()`로 같은 색·테두리). 확률 60/28/9/2.5/0.45/0.045/0.005 %(`GEAR_RATE_*`, `GearTableValues`), 천장 200회 전설(`GEAR_PITY`), 뽑기 150골드/10연 1,350, 환영 선물 무료 10연. 장비 56종 아이콘(`equipgen3.py`의 `VARIANTS`: 기존 모양에 재질 교체)·테두리 7종(`uigen3.py` `hd9_slot{c,u,r,e,l,m,a}`). 시뮬 무광고 7일 5-3~6-6. 보스 실패 후 직전 일반 스테이지 반복은 D-077 그대로
- **2026-10-07 펫** (D-114): 동료를 펫으로 이름을 바꾸고 16종으로(`Core/Pets` `PetCatalog`·`PetService`·`PetSummonService`, 전투 `PetCaster`, 뷰 `PetView`, 창 `PetPresenter`; 저장 키 `companionEquipped`·`companionLevels`는 유지, 새 키 `petOwned`·`petEnhance`·`petPityCount`). 소환 화면 세 번째 탭 "펫 소환"(300 / 10연 2,700 / 젬 200, 장비 7등급표·200회 천장, 1-10 처치 후 개방), 중복 강화·레벨업·보유 효과, 펫 창은 상세 + 4×4 도감. 신규 12종 그림은 `chibi3d.py` `build_pet`(`PET_BODY`·`PET_WINGS`·`HOPPERS`; 꼬리는 화면 왼쪽인 몸 −Y로 펼쳐야 보인다), `python tools/art/build3d.py pet...`. 시뮬 무광고 7일 5-6~6-8
- **2026-10-07~08 성장 축·리텐션** (D-115~D-126): 소환 단계(장비·스킬·펫 각각, 누적 뽑기로 Lv 10까지, `Core/Gacha/SummonLevel`)가 **메이플 키우기식으로 등급을 연다**(D-123: 1단계 일반만, 단계마다 한 등급 — 장비·펫 고급 2·희귀 3·영웅 4·전설 5·신화 6·고대 7, 스킬 희귀 2·영웅 3·전설 4; 장비 단계 100회 단위로 누적 100/300/600/1,000…) 희귀 이상 확률도 올린다. 확률표는 `AtLevel`에서만 계산 — 새 뽑기 경로도 반드시 `AtLevel`을 거칠 것. 천장은 전설이 열린 단계부터만 센다(`PityOpen`). 시뮬 플레이어는 지출의 30 %를 장비·10 %를 스킬 소환에 쓴다(`GearPullShare`·`SkillPullShare`; 한 번의 가치로는 단계 투자를 못 본다). 환급은 소환 레벨 최대에서도 10연 단가의 ½ 미만으로(그 이상이면 뽑을수록 골드가 남는다). 장비 승급(+10 → 한 등급 위 +5, 영웅까지, 장비 창 `일괄 승급`, `Core/Equipment/EquipPromotion`), 업적 10계열(`Core/Progression/Achievement*`, 메뉴 "업적"), 로컬 알림(Unity Mobile Notifications 2.3.2, `Game/Infrastructure/LocalNotifications`, 설정 `알림`), 광고 무료 소환(장비 10회 ×2·펫 10회 ×1/일, `AdSlot.FreeGearSummon/FreePetSummon`). 골드만으로는 조금 더디게: `STAGE_GOLD_GROWTH` 1.035(D-122). 보스는 체력의 벽(D-124: 공격 ×0.5·체력 ×26, 1장 ×14, 실패 대부분 시간 초과 — 판정 V-8). 일반 스테이지는 이어 달린다(D-125: 클리어 대기 중 `HeroBrain.RunOn`, 다음 일반 스테이지는 `Reset(stats, keepPosition)`으로 x 유지; 보스·새 챕터·재시작은 0). 환생은 제외(D-126: 코드·예약 저장 필드 삭제, 후반은 소환 단계·승급·펫·업적). 시뮬 무광고 1일 2-7~2-9 · 3일 3-6~3-9 · 7일 4-10~5-6, 광고 7일 5-4~6-1, 14일 5-6~6-9
- **2026-10-08 전투력·탑·상점·2배속·6~10장** (D-127~D-132): 권장 전투력(`CombatPower.Recommended` 150 × 1.15^(g−1) → D-145 185 × 1.172^(g−1), 보스 ×1.1; HUD 전투력 칸 아래 초록/빨강, 보스 배너·탑 창, 큰 상승은 중앙 배너)과 숫자 표기(유효숫자 3자리, 끝 0 제거, 버림: 1K·1.35K·12.3K — `BigNumberFormat` 하나로). 소환권(장비·스킬·펫, `TryPullTickets`)과 일일 상점(`ShopService`: 무료 장비 소환권·특가·골드 상자, 소환 화면 골드 패키지 자리는 소환권 버튼). 광고 2배속(A-6, 30분 × 하루 1, `Time.timeScale` — 실제 시간 타이머는 그대로). 무한의 탑(`TowerService`·`StageRunner.StartTower`, 던전 모드 재사용, N층 = 스테이지 4+N 보스, 젬 3+0.1N·소환권). 6~10장(사막·화산·늪·수정 동굴·마왕성: `bggen.py`·`floorgen.py`·`chibi3d.py` 보스 5·적 색 변형 4, 골렘 `mat_*` 재질 교체). 오른쪽 메뉴 2열 9칸. 시뮬 무광고 7일 5-2~5-9, 광고 6-6~7-8, 14일 6-8~8-4
- **2026-10-08 알려진 한계·오류 정리** (D-133~D-138): 신뢰 시각 `TrustedClock`(서버 시각 + 절전에도 흐르는 단조 시계, 기기 시계 조작 무효) — 오프라인 보상은 백그라운드 복귀에도 지급, 서버 시각을 모르면 연결될 때까지 보류, 하루 넘게 쉬어도 상한 지급, 하루 초기화는 늦은 날만(`DayKey`). 네트워크 없이 켜면 로딩에서 멈추던 치명 결함 수정(원격 6초·로그인 10초 제한). 설정 → 계정: 계정 ID, 기기 이전 코드(`transfers/{code}`, 24시간), 모든 데이터 삭제(`AccountService`, 끝나면 앱 재시작). UMP 동의 후 광고 시작(`AdConsent`), C# 예외 → `app_exception` 분석 이벤트. 토스트를 팝업 위로, 가이드 퀘스트 띠를 16:9에서 영웅을 가리지 않는 곳으로. RTDB 규칙 보강 + 에뮬레이터 검사(`tools/firebase`, `npm install && npm test`, Java 11+ 필요). 출시 경로: `Release AAB` 워크플로(서명·Firebase 설정 주입, versionCode 1000+실행 번호), `tools/release/NewUploadKey.ps1`. 스토어 소개문·스크린샷 8장(1080×1920)·대표 이미지(`tools/art/storegen.py`)·등급·데이터 보안·방침 갱신, 인게임 크레딧에 실제 글꼴(Jua OFL) 고지. DB 접근은 `GameDatabase.Instance`만(개발 빌드는 기기의 `files/db_emulator.txt`로 Firebase 에뮬레이터에 붙일 수 있음)
- **2026-10-08 캐릭터 성장 축·성장 곡선 늦춤** (D-140~D-145): 공격 스탯은 안에서 하나, 표시는 계열별(전사 힘·공격력·검 / 마법사 지능·**주문력**·지팡이 / 궁수 민첩·공격력·활) — 문자열 값의 `{atk}`·`{main}`·`{weapon}`을 `Strings.UseTermSet`(`JobTerms.Apply`, 부팅·전직 때)이 바꾸고 `LocalizedText`는 `TermsChanged`로 다시 읽는다. 무기 칸 아이콘 지팡이·활 7종씩(`EquipmentIconSet.Get(slot, grade, WeaponKind)`). 레벨업 AP(`HeroAp`·`ApService`, 레벨당 3, 자동 2:1 = 이전 레벨 보너스, 직접 분배·젬 50 초기화, 저장 `apMain`·`apVit`·`apManual`). 능력치 6줄(`UpgradeLane.Crit`·`CritDmg`, Lv 15·25 개방)과 스킬·펫 타격의 치명타(`HitKind.SkillCrit`). 한계 돌파(`LaneRules`: 10레벨마다, k번째 돌파석 10k, 저장 `laneBreaks`·`breakStones`; 던전 한 판 2·탑 층 1·10층마다 +5; 던전은 1-10 이후). 탑 보스 체력 ×2(`TOWER_BOSS_HP_MULT`). 캐릭터 창은 `능력치 / 스탯` 두 페이지(2×3 줄 카드, 주황 `돌파` 버튼, 돌파석 수). 곡선: 적 성장 1.21(체력·공격), 오프라인 제수 1800, 권장 전투력 185 × 1.172 — 시뮬(일일 던전 포함) 무광고 1일 2-5~2-6 · 3일 3-2~3-6 · 7일 4-4~4-10 · 14일 5-5~6-6, 광고 7일 5-4~6-5
- **2026-10-08 화려한 스킬 연출** (D-146, 보기만): 스킬 연출은 `Game/Combat/SkillFx`(`CombatFx`는 주공격·피격·처치만). 시전 = 영웅 발밑 등급 마법진(`vfxcircle1~4`: 일반 은빛 고리 → 전설 금빛 별, 궁극기 4) + 등급 색 입자 상승 + 영웅 번쩍임(`CombatWorldView.FlashHero`), 영웅 이상 빛기둥(`vfxpillar`, 정렬 6 = 캐릭터 뒤), 전설 이름 리본·직업 궁극기 컷인 띠(`UI/Common/SkillCutIn`, `GameUiBuilder.BuildSkillCutIn`, 데미지 숫자 위·팝업 아래). 효과 시트마다 가산 광채 `*glow` 시트(`python tools/art/vfxgen3.py` → `Art/Vfx`, ArtBuilder `SkillClips`에 이름이 있어야 `VfxClip.glow`로 연결), 셰이더 `SoloHero/SpriteAdditive`(Universal2D + UniversalForward 패스만 — 패스를 더 두면 두 번 그린다, 재질 `Art/Materials/VfxAdditive`·`SkillParticle`), `VfxPool.Play(…, sortingOrder, additive)`·용량 72. 착탄 = 광역 바닥 충격파(`vfxshock`)·영웅 이상 별빛(`vfxflash`)·속성 입자(`SkillLooks`가 클립 이름·색에서 10속성 판정, `SkillParticles` 정렬 262), 스킬 타격 = 속성 색 불꽃(`SkillAutoCaster.ActiveDef`). 등급별 클립 크기·광채·셰이크·히트스톱·흰빛 위주 화면 번쩍임(금빛 번쩍임은 붉은 챕터에서 탁해진다), 스킬바 슬롯 발동 번짐(`BattleHud`: 남은 쿨이 늘면 발동). 이펙트 축소 = 클립·이름·소리만. 스킬 데이터는 그대로
- **2026-10-09 드로우콜·선명한 캐릭터** (D-149~D-150): 드로우콜 초과(E9-19)의 원인은 아틀라스 없는 UI(이미지 148개가 텍스처 67장)와 꺼진 동적 배칭(월드 스프라이트 하나에 하나)이었다. 아틀라스 4장(`Editor/SpriteAtlases.cs`, `Art/Atlases/UiHd·UiItems·UiPixel·Vfx.spriteatlasv2`, ArtBuilder가 재생성; UiPixel·Vfx는 Point) + URP 동적 배칭 켬 + 가산 셰이더를 URP 스프라이트 구조로 → 전투 평소 47, 구간 최고 66~70(이전 130~300). 개발 빌드 측정기 `Game/Diagnostics/DrawCallProbe.cs`(기기 `files/dc_probe.txt`; 묶음별 비용, 숫자 N이면 N 초과 프레임 기록, `spikes`면 그것만; 월드는 `forceRenderingOff`로 숨긴다 — 전투 화면이 렌더러를 매 프레임 다시 켠다). 캐릭터 49종 재렌더: 키 라이트 옆으로(-0.7, 0.55, 0.45)·그림자 경계 0.45(얼굴 0.28, 바위 0.1)와 OKLab 팔레트 벌리기(`tools/art/punch.py`, `pixelize.py`가 적용, `repalette.py`는 재렌더 없이 색만). `python tools/art/build3d.py` 전체는 도트 변환이 파이썬 직렬이라 약 15분. 장시간 세션에서 에뮬레이터 FPS가 점점 떨어지면(60 → 3) 콜드 재시작
- **2026-10-14 출시 후 1년 로드맵 P0** (D-151~D-156, 로드맵 문서 진행 기록): 365일 시뮬(3페르소나 × 6경로 × 2시드)로 후반 곡선을 나눴다 — g > 70은 적 HP ×1.125·ATK ×1.07, 초반 ATK 1.21 → 1.17(영웅 체력이 적 공격을 못 따라가 2주차부터 보스가 영웅을 쓰러뜨리던 것), 권장 전투력 두 구간. 라이트 무광고 12회 중앙 1개월 8-2 · 3개월 14-4 · 6개월 20-1 · 1년 25-9, 7일 곡선 그대로(1일 2-6~2-7 · 7일 4-6~4-10), 보스 실패는 1년 내내 시간 초과. 검증 `Tools > Balance > Run Long-term Simulation (365 days)`(`LongTermChecks` V-L1~V-L4, `SimSettings.Heavy`). 난이도 단계(`DifficultyTier`: 10장마다 노멀·하드·헬·악몽·심연…, "하드 3-7" 표기, 단계 색 `TierLook`, 보스 접두, 단계 개방 보상·리본), 레벨 보상(10레벨마다)·업적 단계 연장, 주간 미션(일일 보상 창 탭, 월요일 0시), 이벤트 틀(`Core/Events`, 메뉴 "이벤트", 일정은 RTDB `config/events` 공개 읽기 — 개발 빌드는 기기 `files/event_test.txt`). Mono 테스트·Unity EditMode 모두 통과, 규칙 에뮬레이터 31/31, 에뮬레이터에서 단계 전환·이벤트·주간 탭 확인
- **2026-10-14~15 로드맵 P1** (D-157~D-167): 3차 전직 Lv 60(2차마다 직선 계승 6종, 주공격·숙련·궁극기, 3차 전용 계열 스킬 12종 → 도감 63종, `SkillDef.JobTier`), 직업 특성 페이지(계열당 5노드 × 6랭크, 랭크당 2포인트, `TalentCatalog.Job`), 소환 단계 20(11단계부터 뽑기 수 2배·신화/고대만 상승·단계 보상 소환권), 돌파석 장비 강화 +11~+20(영웅 이상, `StoneEnhance`, 비용 30×(L−10)), 던전 소탕·점수 던전(허수아비 30초 피해 → 구간 → 돌파석, `DungeonKind.Score`), 탑 50층 마일스톤, 무료 시즌 패스 28일 30단계(`Core/Pass`, 메뉴 "패스"), 컬렉션 도감 18세트(`CollectionCatalog`, 메뉴 "도감"), 월간 출석 28일판·누적 출석. 곡선 재조정 D-167(후반 적 체력 1.145·후반 권장 전투력 1.127): 라이트 무광고 1개월 8-6 · 3개월 14-7 · 6개월 19-10 · 1년 24-9, 헤비 19-9 · 24-9 · 27-9 · 29-9. 원자료 `balance/longterm-2026-10-14/raw/p1_*`
- **2026-10-15 잉크 셀 그림체** (D-168): 도트 → 매끈한 잉크 셀. 캐릭터 55종은 `python tools/art/build3d.py`(Blender ×6 → `hdize.py`, 3텍셀/칸, 클립마다 발 기준으로 잘라 4096 넘으면 줄바꿈 `_{n}r{rows}`; `--pixel`은 옛 경로, 전체 1.5~2시간), 머리 0.75배·다리 1.3배. 영웅·직업 `skill` 클립(스킬 시전마다 `CombatWorldView.PlayHeroSkill`). 이펙트는 `vfxhd.py`(도트 시트 → 매끈 ×2, 광채 1배), 맵은 `mapgen_hd.py`(bggen·floorgen 테마 그대로 ×3). 임포터 `SpriteImportPreset`이 폴더별 PPU·바이리니어·Android ASTC 6×6. UI 속 캐릭터 크기는 `UiFlipbook.Fit`. 전직 단계마다 갑옷·머리 장식이 늘어난다(D-169, `chibi3d.build_gear`, 초보자는 맨머리·목검, 영웅 몸 1.25배)
- **2026-10-15 출시 준비 정리** (D-170): 스토어 스크린샷 8장·대표 이미지·소개문을 잉크 셀 빌드로 갱신(촬영은 1080×1920 `wm size` + 저장 시드, 비개발 x86_64 빌드 — 개발 빌드는 FPS가 찍힌다). 분석 `stage_stall`·`axis_cap`·`tier_enter`(로드맵 §6, `GameplayTelemetry` + 신뢰 시계). 던전·탑 `나가기`(`StageRunner.LeaveRun`). 펫 칸·카드 크기, 전투력 띠 가림 수정. 패스 기준일 2026-10-12. P1 화면 에뮬레이터 QA 완료
- **2026-10-15 보상 연출** (D-171): `Game/UI/Common/RewardFx`(아이콘이 받은 자리에서 자기 칸으로 날아가고 칸이 튐, "+N", 입자; `RewardSnapshot` 전후 차이로 판단, `_rewardFx` 필드가 있는 씬 컴포넌트는 UI 빌더가 자동 연결)와 `ClaimGate`(가이드 퀘스트 0.6초, 그 밖 받기 0.35초). 큰 순간은 `RewardFx.Celebrate`(리본+번쩍임+`SfxId.Fanfare`) — 장 첫 클리어·단계 개방·전직·컬렉션 세트·탑 50층, `CombatFx`가 저장 변화를 보고 재생. 효과음 추가는 `sfxgen.py` + `SfxId` + `ArtBuilder.BuildAudioBatch`(아트 재임포트 없이 사운드 뱅크만)
- **2026-10-15 100회 소환·픽업·재료 던전·주간 레이드** (D-172~D-175, 로드맵 출시 후 항목을 앞당김): 소환 아래 줄 10회 / 100회 / 젬 10회(`TryPullTens`), 소환권 한 번에 100장, 10개 넘는 결과는 10×10 칸 격자(`GachaTile`). 픽업 소환(`PickupCatalog`, 등급 안 70%, 일정은 `config/events`에 `template: pickup_pet_{id}`·`pickup_skill_{k}` — 이벤트와 동시에, 확률 공시에 픽업 줄). 재료 던전(`DungeonKind.Material`, 2마리마다 각성석) + 스킬 각성(최대 레벨 스킬 ★1~5, 저장 `awakenStones`·`ownedSkillStars`, 스킬 창 레벨업 버튼이 각성으로 바뀜). 주간 레이드(`RaidService`·`RaidPatterns`·`StageRunner.StartRaid`, `RaidPresenter` — 메뉴의 크레딧 자리, 주 3회·10단계·60초·패턴 3종·메달 상점, 저장 `raid*`). 365일 시뮬(라이트 무광고 6경로 × 2시드, Mono 드라이버): 각성·레이드 없음 1개월 8-6 · 3개월 14-8 · 6개월 20-2 · 1년 24-9 → 둘 다 넣고 8-8 · 14-9 · 20-9 · 25-9(무광고 목표 띠 30일 7~8장·90일 12~15·180일 16~20·1년 23~29 안), 각성 별 중앙 1년 109개, 레이드 처치 단계 중앙 30일 1 · 90일 5 · 180일 8 · 1년 10.
- **2026-10-16 펫 4종·펫 외형 다듬기·펫 각성** (D-176~D-177): 유니콘(영웅)·백호(전설)·기린(신화)·별고래(고대) 추가로 펫 20종(영웅 이상 모든 등급이 2종 이상 → 픽업 배너 가능). `chibi3d.build_pet` 재작성: 모든 펫에 턱 밑 몸통·발(`PET_CHIBI`), 종별 홍채(`PET_IRIS`), 큰 눈·입·장식; 펫 창 5열. 펫 각성 = 최대 레벨 펫 ★1~5(비용 `10 × (s+1) × 1.6^등급` 각성석, ★당 공격 +20%·보유 +10%, 저장 `petStars`), 각성석은 스킬과 공유. 365일 시뮬(라이트 무광고 6경로 × 2시드, Mono 드라이버): 1개월 8-8 · 3개월 14-9 · 6개월 20-9 · 1년 26-9(펫 각성 전 25-9 — 무광고 목표 띠 30일 7~8장·90일 12~15·180일 16~20·1년 23~29 안), 스킬 별 중앙 1년 105(전 109), 펫 별 중앙 180일 3 · 1년 5(시뮬 플레이어가 펫을 Lv 50까지 잘 키우지 않는 펫 투자 모델의 한계 — 출시 후 실측), 1년 각성석 보유 중앙 218.
- **2026-10-16 직업·레벨 출시 전 QA**: 보고서 `implementation-artifacts/qa/job-level-qa-2026-10-16.md`. 새 회귀 테스트 `JobLevelQaTests`(6경로 × Lv 1~100 게이트·로드아웃·스탯·포인트, 16 직업 헤드리스 전투, 스킬 소환 9직업 × 소환 단계 20, 용어, 레벨 보상, 잘못된 jobId)·`JobContentTests`(외형 시트·`Hero_*.asset`·`Game.unity` 배열 순서·HD 아이콘·VFX 클립·효과음 매핑·숙련 문구). Unity EditMode 492/492. 6경로 시뮬 7일 4-5~4-9, 3차 전직 라이트 무광고 24~29일. 결함 0, 개선 후보는 전직 분석 이벤트(`job_advance`)뿐
- **2026-10-16 전직 미리보기·전직 연출·가이드 촘촘·BM·팝업 수정** (D-179~D-182): 전직 팝업 카드의 `미리보기`(`JobPreviewPresenter`: 가지 트리 + 계열 스킬 20종 + 상세) 와 전직 확정 전체 화면 연출(`JobAdvanceFx`, `CombatFx.CheckJob`이 시작, 끝나면 리본). 가이드 퀘스트 60단계(한 번 10~30젬, 합계 유지; 초기 `강화 N회` 목표는 그 전에 준 골드로 채울 수 있어야 체인이 안 막힌다 — FS-5·V-6a). 상점 결제: `Core/Economy` `IapCatalog`·`PurchaseService`·`VipPerks`·`IPurchaseGateway`, `Game/Infrastructure/PurchaseGateways`(개발 빌드 `FakePurchaseGateway` 즉시 성공; 릴리스는 D-187부터 원스토어 `OneStorePurchaseGateway`), 저장 `vipUntilUtc`·`iapFirstBonusUsed`·`iapGrantedTokens`·`iapCount`, VIP = 2배속 상시·출석/미션 ×2·오프라인 12h·광고 생략. 팝업 창에 `TapBlocker`(창 안 탭이 딤의 닫기 버튼으로 새던 버그). 상품 id 5종: `solohero_vip_30`·`solohero_gem_300/1000/3300`·`solohero_gold_pack`
- **2026-11-09 결제 정비·변조 방지** (D-183~D-185, 출시 점검; **Unity IAP·`ProcessPurchase`·`PlayLicenseKey`·Play Console 부분은 D-187 원스토어 전환으로 대체됨** — 원장·지급 순서·변조 방지는 그대로): Unity IAP **4.15.1**(Google Play Billing 8.3.0 — 4.12.2의 6.2.1은 Play가 받지 않는다). 결제는 `ProcessPurchase` → 항상 `Pending` → 결제 대기면 지급 없이 둠 → `ReceiptCheck`(Google 서명·패키지·상품·Purchased·토큰, 키는 `PlayLicenseKey` = `pwsh tools/release/SetPlayLicenseKey.ps1 -Key <Play Console 라이선스 공개 키>`로 생성·커밋, 없으면 릴리스 빌드 실패) → `PurchaseService.DeliverAsync`(로컬 토큰 기록 → 결제 원장 `purchases/{sha256}` 1회·본인 계정 → 지급·저장 → granted) → 그 뒤에만 `ConfirmPendingPurchase`. 원장에 닿지 못하면 열어 둔 채 재시도, 다른 계정 영수증은 지급 안 함. 원장 없이는 상점 "준비 중"(개발·QA 빌드는 가짜 상점 + 메모리 원장). 변조 방지: 재화·소환권·돌파석·각성석·메달·천장·VIP는 `SecureDouble/Int/Long`(마스크 + 미끼, `TamperGuard` → `tamper_detected`), 로컬 백업은 `SealedSaveStore`/`SaveSeal`(HMAC, **키 불변** — 고정값 테스트), 봉인 안 됐거나 틀린 백업은 서버 사본이 없으면 `untrustedLocal` + 업로드 차단(서버 사본만 표시를 지움), 그 세션은 상점도 닫힘, 기기 이전 사본도 봉인. 상점 구매 전 고지 `shop.iap_notice`(씬 재생성 필요). 확률 공시 웹 페이지 `store/probability-ko.html`은 `Core/Gacha/RateDisclosure`가 실제 표로 생성(`Tools > Release > Export Rate Disclosure`, `RateDisclosureTests`가 페이지·`BalanceConfig.asset` 일치 검사). 픽업 잠금 문구 "절반" → 실제 70 %, 게임 안 확률 소수 넷째 자리, 패스 기준일 2026-12-07. 스토어·정책 문서 결제 기준 갱신. **CI 검증**: `ci/**` 브랜치에 push하면 Unity EditMode 테스트 → UI 씬 재생성(브랜치에 자동 커밋) → Android AAB(2026-11-09 `ci/iap-hardening`: 532/532·빌드 성공, ~25분). main·Release 빌드도 테스트를 먼저 돌린다. 이 PC에는 `gh`가 없고 Unity 라이선스도 없다 — 실행 상태는 공개 API(`api.github.com/repos/pockta11/solohero/actions/runs`, 주석은 check-runs annotations)로 본다. **Unity 라이선스 없이 검증하는 법**: Unity 내장 Roslyn(`Editor/Data/DotNetSdkRoslyn/csc.dll`을 `NetCoreRuntime/dotnet.exe`로, `NetStandard/ref/2.1.0` 참조)으로 Core·Game·Editor를 컴파일하고 NUnit 프레임워크 자체 실행기(`NUnitTestAssemblyRunner`)로 EditMode 532/532. 규칙 에뮬레이터 54/54(Windows에서 Java 소켓 오류면 `JAVA_TOOL_OPTIONS=-Djdk.net.unixdomain.tmpdir=<짧은 경로>`)
- **2026-12-26 원스토어 전환** (D-187): Unity IAP(Google Play Billing)를 빼고 원스토어 공식 플러그인으로 교체. 판단은 Core `StoreSession`(연결·조회·로그인·결제·재시도·소비 상태 머신, `IStoreClient`에만 의존, `StoreSessionTests`), 플러그인 호출은 Game `OneStorePurchaseGateway` 한 파일. **플러그인 함정**: 연결 실패한 클라이언트는 다시 못 쓴다(새로 만든다)·답이 오지 않는 요청이 있다(제한 시간)·결제창과 구매 조회가 콜백을 같이 쓴다(한 번에 하나)·콜백에서 던진 예외는 매 프레임 되풀이된다(`Guard`)·`Debug.Log`로 구매 토큰을 찍는다(릴리스는 로그 수준 Warning). 순서는 스토어 보고 → `ReceiptCheck`(Core `StoreSignature` SHA512withRSA + `StoreReceipt` 패키지·상품·상태·수량·토큰) → `PurchaseService.DeliverAsync`(D-183 원장) → 그 뒤에만 소비(consume); 소비하지 않은 구매는 원스토어가 3일 뒤 자동 취소. 라이선스 키는 `OneStoreLicenseKey` = `pwsh tools/release/SetOneStoreLicenseKey.ps1 -Key <ONEconsole 라이선스 키>`로 넣고 커밋(**아직 비어 있음** — 없으면 릴리스 빌드 실패). 매니페스트 `<queries>`·`link.xml`은 지우지 말 것, `BuildAutomator.VerifyStoreManifest`가 AAB를 검사. 확률형 아이템 종류 "캡슐형" 표기(`gacha.item_type`, 원스토어 검증 요구). 스토어 이미지는 `python tools/art/storegen.py`가 원스토어 규격(대표 1024×578, 스크린샷 720×1280 → `store/screenshots/onestore/`)으로 만든다. 등록 절차·값은 `store/listing-ko.md`(ONEconsole 화면 순서). EditMode 577/577(Roslyn + NUnit), Unity와 같은 Gradle 구성의 시험 AAB 성공. Unity 공식 테스트·AAB 빌드도 CI에서 통과(2026-12-26 `ci/onestore`). **미확인**: 실기기 Sandbox 결제. AdMob이 원스토어 앱을 연결해 주지 않아 광고 노출이 제한되는 문제는 D-189로 푼다
- **2026-12-26 첫 실행 개인정보 동의** (D-188): 부팅의 첫 단계가 `ConsentGate`(Core `Privacy/`: `ConsentService`·`ConsentForm`·`ConsentTerms`) — **동의 전에는 로그인·서버·통계·광고 SDK가 시작되지 않는다. 어떤 클래스도 자기 `Awake`/`Start`에서 SDK를 켜지 말 것.** 필수 = 만 14세 이상(사용자 결정)·게임 이용 정보, 선택 = 통계·광고(미리 체크 금지, 거부해도 끝까지 플레이). 화면 `Game/Boot/ConsentScreen`(`GameUiBuilder.BuildConsentScreen`, 부팅 씬, 정렬 90)은 설정 → 계정 → `개인정보 동의 설정`과 광고 버튼(광고 항목만)에서도 열린다. Firebase Analytics는 매니페스트에서 꺼 두고 `AnalyticsService`만 켠다. 화면 문구(`consent.*`)와 `store/privacy-policy.html`은 같은 문장(`ConsentTests`가 대조) — **수집 항목·목적·받는 곳·보유 기간이 바뀌면 둘 다 고치고 `ConsentService.TermsVersion`을 올린다**. 릴리스 빌드는 부팅 씬의 동의 화면과 방침 주소(`pwsh tools/release/SetPrivacyPolicyUrl.ps1 -Url <https 주소>`)가 없으면 실패. QA는 `Qa.ps1 consent`(다른 명령도 새 설치의 동의 화면을 스스로 통과). 씬은 2026-12-26 CI가 재생성(커밋 8ae752d) — 화면 코드를 고치면 다시 재생성(`ci/**` push), 동의 화면이 없는 씬은 로컬 모드로만 돈다. Unity `-runTests` 607/607. **미확인**: 실기기 화면
- **2026-12-26 Google Play에도 결제 없는 게임을** (D-189): AdMob은 원스토어에만 있는 앱을 심사하지 않아 광고를 제한한다 → 같은 패키지 이름·AdMob 앱 ID로 Google Play에도 올려 연결한다(사용자 결정; 갤럭시 스토어는 사업자만 Android 앱을 올릴 수 있어 제외). `SOLOHERO_STORE=googleplay` 빌드 = 정의 `SOLOHERO_GOOGLE_PLAY`(이 빌드에만) + 생성된 Gradle 프로젝트에서 원스토어 SDK 제거(`Editor/StoreBuild.cs`) → `Builds/game-googleplay.aab`, `BuildAutomator`가 매니페스트·dex에 SDK나 Google 결제 권한이 남았는지 검사. 코드는 `PurchaseGateways`에서만 갈라지고(`NoPurchaseGateway`) **화면은 정의가 아니라 `PurchaseService.HasStore`를 본다**. 이 빌드의 화면과 등록정보에 다른 곳에서 결제하라는 안내를 넣지 말 것(Google Play 정책). 등록 순서·값·테스터 안내는 `store/google-play/`, 방침·확률·`app-ads.txt` 웹사이트는 `pwsh tools/release/MakeSite.ps1`(이름·이메일은 저장소에 남지 않음). Unity `-runTests` 609/609, 두 스토어의 AAB 빌드와 검사 통과(2026-12-26 `ci/google-play`; `ci/**` push는 두 AAB를 모두 만든다). **미확인**: 실기기, 원스토어 설치본의 광고 제한이 함께 풀리는지
- 빌드는 `libFirebaseCppApp` 포함을 자동 검사하고, EDM4U가 pom을 `srcaar`로 바꾸면 빌드 전에 되돌린다
- 빠른 검증: Unity 없이 Mono로 Core+테스트 컴파일 가능(`Editor/Data/MonoBleedingEdge` csc). 공식 검증은 Unity `-runTests -testPlatform EditMode`

## Build Commands

### GitHub Actions (주 CI)
**스토어 업로드용 AAB는 `Release AAB (store upload)` 워크플로(`.github/workflows/release.yml`, 수동 실행, `store` = onestore 또는 googleplay와 versionName 입력, D-189)만 쓴다**: 시크릿 `GOOGLE_SERVICES_JSON_BASE64`·`UPLOAD_KEYSTORE_BASE64`·`UPLOAD_KEYSTORE_PASS`·`UPLOAD_KEY_ALIAS`·`UPLOAD_KEY_PASS`로 서명하고 `jarsigner`로 확인, versionCode = 1000 + 실행 번호, 산출물 `android-release-aab-<store>`(30일). 아래 빌드 워크플로는 확인용(디버그 서명, Firebase 설정 없음).

Push to `main` 또는 수동. `unityci/editor:ubuntu-2022.3.62f3-android-3` 이미지를 직접 `docker run`하고 `.github/scripts/unity-build.sh`가 **Unity Licensing Client로 Personal 시트 활성화 → `BuildAutomator.Build` → 시트 반환**을 수행한다. Secrets: `UNITY_EMAIL` / `UNITY_PASSWORD`만 (Unity가 Personal `.ulf` 수동 활성화를 폐지해 `game-ci/unity-builder`·`UNITY_LICENSE`는 쓸 수 없다). Artifact `android-aab` (7일). 빌드 전 `Free disk space` 단계 필수. 계정 2FA는 꺼져 있어야 하고 비밀번호가 `-`로 시작하면 안 된다(옵션으로 파싱됨). 취소·타임아웃에도 시트를 반환하도록 `--init` + trap(반환은 편집기 `-returnlicense`로 — 이 시트에는 `.ulf` 파일이 없어 Licensing Client의 `--return-ulf`로는 돌려줄 수 없고, 성공 여부는 종료 코드가 아니라 로그로 판정한다), 동시 실행은 `concurrency`로 직렬화, `**.md`·`_bmad-output/**`·`tools/**` 변경은 빌드를 트리거하지 않는다. ~22분/빌드.

### Jenkins (휴면)
로컬 Jenkins는 2026-09-21 현재 운영하지 않음. `Jenkinsfile`은 참고용:
```
"C:\Program Files\Unity\Hub\Editor\2022.3.62f3\Editor\Unity.exe" -quit -batchmode -projectPath "%WORKSPACE%" -executeMethod BuildAutomator.Build -logFile Builds/build.log
```

### Manual build in Unity Editor
`Tools > Build > Android AAB`(Google Play용은 `Android AAB (Google Play)` → `Builds/game-googleplay.aab`) → `BuildAutomator.Build` — `EditorBuildSettings`의 활성 씬으로 `Builds/game.aab` 생성 (현재 스파이크 `Boot.unity` 1개; 활성 씬이 0개일 때만 `SpikeSceneSetup`이 생성·등록).

## Architecture (요약 — 상세는 game-architecture.md)

### 어셈블리와 경계
```
SoloHero.Tests.EditMode ──▶ SoloHero.Core          (noEngineReferences: true — UnityEngine 참조 불가)
SoloHero.Editor ──▶ SoloHero.Game ──▶ SoloHero.Core
```
- **Core**: 순수 C#. `*Service`, `HeroBrain`/`EnemyBrain`/`StageRunner`(enum + `Tick(dt)` 상태 머신), `Formulas`/`StatAggregator`/`DamageCalc`, `SaveDataV2`/`MigrationV1ToV2`, `Result`, `Log`, `Services`, `IClock`/`IRandom`
- **Game**: MonoBehaviour만 — Boot, Infrastructure(Firebase/AdMob/PlayerPrefs 어댑터), 뷰·풀, UI Presenter, Audio, Debug(`#if`)
- **Editor**: `BuildAutomator`, DebugWindow, BalanceSimulator, GachaVerifier, SpriteImportPreset

### 핵심 규약
- **변경 → 이벤트 → `RequestSave()`** 순서. 저장 트리거 7종(스테이지 클리어·가챠 확정·장착·강화·스킬 레벨업·오프라인 수령·일시정지/종료)만 저장 요청
- 예상 실패(골드 부족·MAX·쿨다운)는 `Result.Fail(reason)` — 예외 금지. 외부 I/O 실패는 항상 폴백(원격→로컬, 광고→일반 수령)
- **런타임 `Instantiate` 0** — 적·데미지 텍스트·VFX·SFX는 `UnityEngine.Pool` 풀
- 서비스 로케이터(`Services.Register` in Boot 1회, `Services.Get<T>()`) + 서비스 소유 C# `event`
- 데이터는 **ScriptableObject 단일 출처**. `BalanceConfig` 필드명 = GDD 상수명(`ENEMY_HP_GROWTH`). 매직 넘버 금지
- 수치는 `double`(재화·스탯), `int`(레벨·카운트). 표기 K/M/B/T → aa/ab
- 저장: `users/{uid}/v2` 노드, Newtonsoft, 로컬 백업 + 250 ms 디바운스. v1 강화 레벨은 골드 **환급**(복사 금지)
- 물리 미사용(모듈은 유지) — 판정은 X축 거리. Animator는 Trigger/Bool만 받고 상태를 소유하지 않음
- **코드 안 텍스트는 영문만** (식별자·주석·로그·키). 한국어는 `Strings` 테이블 값에만
- 제거되어 재도입 금지: Addressables, Input System 패키지, `StreamingAssets/JSON`, `Resources/`, `SingletonMB`, `JsonDataManager`, Box-Muller `GachaSystem`, Unity IAP(`com.unity.purchasing`)·`com.unity.services.core`(D-187)

### 프로젝트 구조 (목표)
```
Assets/SoloHero/            # 프로젝트 소유 전부. 벤더(Firebase·GoogleMobileAds·EDM4U·OneStoreCorpPlugins·Plugins·TextMesh Pro)는 루트 유지
├── Scripts/{Core,Game,Editor,Tests/EditMode}/
├── Data/{Config,Equipment,Enemies,Bosses,Chapters,Skills,Gacha}/   # SO 인스턴스
├── Art/{Hero,Enemies,Bosses,Backgrounds,Icons,UI,Vfx,Placeholder,Fonts,Atlases}/
├── Animation/  Audio/  Prefabs/
└── Scenes/{Boot,Game}.unity
```
E1-03(2026-09-22)에서 이동 완료. 3D 시절 스크립트는 `Scripts/Legacy/`에 격리했다가 2026-09-28 전부 이식·삭제했다(장비 SO 16종도 코드 카탈로그 `GachaCatalog`로 대체되어 삭제). Addressables·Input System·collab-proxy 패키지, `StreamingAssets/JSON`, `AddressableAssetsData`는 제거됨. `Assets/Resources/DOTweenSettings.asset`은 벤더 필수 예외. Unity IAP와 Services Core는 D-187에서 제거했다(그들이 만들던 `Assets/Resources/BillingMode.json`도 함께). 다시 넣으면 Google 결제 권한이 매니페스트에 들어가 릴리스 빌드가 실패한다.

### 게임 규칙 요약 (GDD 상수표가 원본)
- 스테이지: 전역 인덱스 `g = (챕터−1)×10 + 스테이지`, 챕터당 10, 10번째가 보스(27배 HP, 30초, D-124·D-139). 킬 목표 16 고정(8마리 무리 × 2, D-109). 적은 걸어와 앞 3마리가 동시에 공격(D-110). 적 HP 기준 45·ATK 기준 2.6, 성장 HP 1.21·ATK 1.17, g > 70은 HP ×1.125·ATK ×1.07 (D-145 → D-151 후반 곡선 분할: 영웅 체력이 적 공격을 따라가게), 보스 ATK ×0.1·HP ×27·1장 보스 HP ×14 (D-124 → D-139: 보스 실패는 시간 초과로만), 골드 `50×1.035^(g−1)` (D-122), 보스 격파 골드·EXP ×5 (D-053·D-059). 일반 스테이지 사망 → 자동 한 칸 아래 파밍(아래가 보스면 그 아래, D-148), `도전`으로 복귀 (D-058)
- 강화 6줄 (D-142): HP·ATK·DEF **승산 ×1.16/레벨·상한 없음**, 공격속도 가산 +0.02·최대 100, 치명타 확률 +2%p·최대 25(Lv 15), 치명 피해 +10%p(Lv 25). 비용 `baseCost × 1.12^level` (base 300/450/450/600/300/300). **10레벨마다 한계 돌파**, k번째 돌파석 10k (D-143)
- 레벨업 AP (D-141): 레벨당 3, 주 스탯 1 = 기본 ATK +0.25, 활력 1 = 기본 HP +5, 자동 2:1(= 레벨당 ATK +0.5·HP +5). 치명타는 주공격·스킬·펫 모두(도트 제외, D-142)
- 방어: `DEF_REF = 3 × 적ATK`, `피격 = max(1, 적ATK × DEF_REF / (DEF_REF + DEF))`
- 가챠 (D-113): 150골드 / 10연 1,350 / 젬 200. 장비 확률 **일반 60 / 고급 28 / 희귀 9 / 영웅 2.5 / 전설 0.45 / 신화 0.045 / 고대 0.005 %**, 200회 천장(전설), 전설 이상 획득 시 pity 리셋. 중복 = 장비 강화 +1(최대 10, ×1.10/레벨), 최대 레벨만 환급 20~15,000 (D-062, D-115). **소환 단계**(장비 단계 100·펫 50·스킬 20, Lv 10): 1단계 일반만, 단계마다 한 등급 개방(고급 2·희귀 3·영웅 4·전설 5·신화 6·고대 7, 스킬 희귀 2·영웅 3·전설 4), 희귀 이상 ×(1 + 0.12×(L−1)), 천장은 전설 개방 후부터 (D-115, D-123). 승급 +10 → 윗등급 +5, `500 × 3^등급`, 영웅까지 (D-116). 광고 무료 소환 장비 10회 ×2·펫 10회 ×1/일 (D-120). 장비 **8슬롯 × 7등급 = 56종**(검·투구·갑옷·신발 + 장신구 장갑·목걸이·반지·귀걸이), 보유 효과 ATK +0.5/0.75/1/2/4/8/15 %×강화 (D-109)
- 스킬 쿨타임은 **보스전(챕터 보스·탑 층)에서만 초기화**, 일반 스테이지 사이·던전 입장은 쿨·버프를 이어 간다 (D-147, `StageRunner.Begin`)
- 스킬 (D-078~D-080, D-107, D-109): **시작 3종 + 계열당 16종(등급별 4) = 51종 도감** + 스킬 소환(4등급 표 C 55 / R 33 / E 10 / L 2 %·100회 천장, 카운터 별도, 5,000 / 10연 45,000 / 젬 200) + **6슬롯**(해금 Lv 1/5/12/20/30/45) 슬롯 순 자동 발동. 중복 = 레벨 +1(최대 10, ×1.9), 골드 레벨업 병행, 보유 효과 ATK +0.25/0.5/1/2 %×레벨 배율. 스킬 수치 원본은 `Core/Skills/SkillCatalog`. 화상/중독·기절(보스 ½)·버프 5종(가속 포함)·보호막·표식(받는 피해 +%)
- 펫 (D-114, D-176): 20종(일반 3·고급 3·희귀 3·영웅 4·전설 3·신화 2·고대 2), 펫 소환 300 / 10연 2,700 / 젬 200(장비 확률표·천장 공유, 카운터 별도, 1-10 처치 후). 장착 1마리가 공격(영웅 공격력 × 배율 × 1.1^레벨 × 1.1^강화), 보유 효과 ATK +2/3/5/8/15/30/60 % × 강화 × 레벨
- 오프라인: `파밍스테이지_골드 / 1800` 초당 (D-055, D-110, D-145), 상한 21,600초, 60초 미만 팝업 없음, 음수·상한 2배 초과 → 0. 광고 2배
- 이동 속도 상수 2.0 u/s — 스탯 아님. SP 없음(쿨다운만). 콤보 없음
- 평타 없음 (D-093): 기본 스킬 "섬광 베기"가 공격속도 간격으로 앞의 가까운 적 3명(2.4u)에게 ATK 300%. 몹 HP 기준 45 (D-094 → D-110)

## Environment Setup

| Requirement | Note |
|---|---|
| Unity 2022.3.62f3 (고정) | Android Build Support + SDK/NDK + **OpenJDK 11**. 63f1+는 xLTS(유료 라이선스)라 상향 불가 |
| Android SDK Platform 36 | Target API 36 (2026-08-31부터 신규 앱 필수) |
| JDK | **JDK 11 확정** (Unity 번들 OpenJDK 11.0.14.1). E1-09 스파이크 결과 A — 2022.3.62f3 + AGP 7.4.2로 16 KB 정렬 통과, JDK 17 불필요 |
| `Assets/google-services.json` | 커밋 금지. 없으면 부트가 `local` 모드로 진입해야 함 |
| DOTween | Utility Panel > Setup + **Create ASMDEF** |
| Android SDK 위치 | 도구 스크립트(`Emu.ps1`·`Play.ps1`·`Qa.ps1`·`Check16Kb.ps1`)는 `SOLOHERO_ANDROID_TOOLS` 환경변수, 없으면 `C:\Users\user\android-sdk-tools` |
| Android 에뮬레이터 (실기기 없음) | `pwsh tools/android/Emu.ps1 start` → AVD `solohero_fast` (Android 15 · Google APIs · 4 KB · 1080×2400 · host GPU RTX 4060 · 60 fps, 바탕화면 바로가기도 이것). 16 KB 확인은 `-Avd solohero16k35` (SwiftShader 전용, host GPU면 게임 화면이 검다). `install` / `run` / `shot`. SDK 루트 `C:\Users\user\android-sdk-tools` (bundletool·build-tools 35 포함) |
| MCP (선택) | `CoplayDev/unity-mcp`(에디터 조작), Context7(2022.3 API 문서), Higgsfield(배경·아이콘 생성) — 설치는 아키텍처 Development Environment 절 |

## Android Build Configuration

`Assets/Plugins/Android/`: `mainTemplate.gradle` / `settingsTemplate.gradle` / `gradleTemplate.properties`(EDM4U가 갱신), `AndroidManifest.xml`, `FirebaseApp.androidlib`, `GoogleMobileAdsPlugin.androidlib`. **AdMob App ID(`ca-app-pub-1435934257467286~9895276357`)는 `Assets/GoogleMobileAds/Resources/GoogleMobileAdsSettings.asset` 한 곳**이며 빌드 시 `GoogleMobileAdsPlugin.androidlib` 매니페스트에 주입된다(메인 매니페스트의 중복은 2026-10-08 삭제).
Gradle Java 호환성 11. 16 KB 페이지 정렬: `pwsh tools/spike/Check16Kb.ps1`로 로컬 검증 (2026-09-21 통과). 새 네이티브 SDK를 추가하면 다시 돌린다.

## Next Steps

1. **실기기 확인** — 광고 켠 릴리스 빌드 30분 무크래시(release-gate B-001), 기기 매트릭스(E9-12), 실기기 FPS (드로우콜·2시간 방치·16 KB는 에뮬레이터로 확인 완료)
2. **콘솔 작업(개발자)** — RTDB 보안 규칙 적용(`tools/firebase/database.rules.json`, 이전 코드 경로와 D-156 `config/events` 공개 읽기, D-183 `purchases` 포함 — 적용 전에는 기기 이전이 실패하고 이벤트 일정을 못 읽고 **결제가 하나도 지급되지 않는다**), ONEconsole 판매회원·정산정보 승인 → 상품 등록(값은 `store/listing-ko.md`) → 라이선스 키를 `SetOneStoreLicenseKey.ps1`로 넣고 커밋 → 인앱 상품 5종 등록 후 테스트 ID로 Sandbox 결제(1회 이상 해야 검증 요청 가능), 확률 공개 페이지(`store/probability-ko.html`)를 방침과 같은 사이트에 게시하고 소개문에 URL, Google Android 개발자 인증에 패키지 이름 + 원스토어 재서명 인증서 지문 등록·Play 프로텍트 사전 소명, 이벤트를 열 때 콘솔에서 `config/events/{id}` = `{template, start, end}`(UTC 초) 추가, **Google Play 등록**(D-189: 개인 계정 25달러 → 비공개 테스트 12명 × 14일 → 공개 → AdMob 연결, `store/google-play/play-console.md` — 원스토어 출시는 기다리지 않는다), 웹사이트 올리기(`pwsh tools/release/MakeSite.ps1 -Name -Email -Date`가 방침·확률 페이지·`app-ads.txt`를 모으고 올리는 명령을 보여 준다) → `pwsh tools/release/SetPrivacyPolicyUrl.ps1 -Url <https 주소>`로 게임에 넣고 커밋(D-188), Firebase Analytics 맞춤 측정기준(`app_exception`의 `message`·`where`, D-170의 `days`·`tier`·`axis`)
3. **출시일 정하기(Q-L6)** — 정해지면 패스 시즌 기준일 `PASS_EPOCH_UTC`(`BalanceValues`·`BalanceConfig`)를 출시 주 월요일 0시 UTC로, 출시 기념 이벤트 일정을 콘솔 `config/events`에
4. **출시 빌드** — `pwsh tools/release/NewUploadKey.ps1`로 업로드 키(오프라인 백업 2곳) → GitHub 시크릿 5개 → `Release AAB` 워크플로를 스토어마다 한 번
5. **동의 화면 확인** — 새로 설치해 `Qa.ps1 consent`와 눈으로 확인(D-188)
6. **ONEconsole** — AAB 업로드(서명키는 "ONE store가 앱 서명키를 관리 보호") → Sandbox 결제 테스트 → 검증 요청(영업일 최대 5일) → 배포
7. 출시 후 분석 이벤트로 V-7(재도전 간격)·보스 첫 도전 실패율 판정, Crashlytics(원스토어에는 크래시·ANR 통계가 없다)

## Development Milestones

| Milestone | Status |
|---|---|
| 3D 프로토타입 (전투·가챠·저장·오프라인) | ✅ 완료 후 폐기 (2026-09-19) |
| 2D 리빌드 GDD · 아키텍처 · project-context | ✅ 2026-09-20 |
| E1 2D 전환 기반 (스파이크·정리·골격·저장 v2·이관) | ✅ |
| E2~E8 전투 → 성장 → 가챠 → 경제 → UI → 아트 | ✅ 구현 (review) 2026-09-28 |
| E9 밸런싱·QA·원스토어 출시 (D-187) + 결제 없는 Google Play (D-189) | 🔶 시뮬·QA 진행, 실기기·콘솔 작업 대기 |
