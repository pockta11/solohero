# 원스토어 게임의 보상형 광고: 네트워크 비교

조사일 2026-12-26. 링크한 문서는 모두 이날 읽었다. 가입, 문의, SDK 시험 빌드는 하지 않았다.

> **정정 (2026-12-26).** 처음 판은 갤럭시 스토어에 함께 올리라고 권하면서 "사업자등록이 없는 개인도 된다"고 적었다. 오래된 안내서를 보고 쓴 **틀린 내용**이다. 갤럭시 스토어는 2022년 12월 1일부터 Android 앱을 사업자에게만 받는다. 아래는 바로잡은 내용이고, 사용자는 **Google Play에 함께 올리는 방법**을 골랐다(D-189).

## 결론

**AdMob을 그대로 쓰고, 결제 상품을 뺀 같은 게임을 Google Play에도 같은 패키지 이름으로 올려 AdMob에 연결한다.** 네트워크를 바꿔서 확실히 풀리는 길은 찾지 못했다.

- 조사한 업체 가운데 원스토어를 앱 마켓으로 고를 수 있다고 적은 곳은 [Moloco](https://help.publisher.moloco.com/hc/en-us/articles/26774514524183-Create-and-manage-apps) 하나다. 그런데 Moloco는 AppLovin MAX나 Unity LevelPlay 같은 플랫폼 위에서만 동작하고([FAQ](https://help.publisher.moloco.com/hc/en-us/articles/28449905072151-FAQs)), 그 두 플랫폼은 원스토어를 지원한다고 적지 않았다.
- 원스토어가 직접 운영하던 광고 서비스 원애드맥스는 [종료](https://www.oneadmax.com/)됐다. 지금 원스토어가 주는 인앱 광고는 [웹 게임 전용](https://onestore-dev.gitbook.io/dev/docs/apps/product/monetization/iaa)이다.
- AdMob은 제한을 푸는 방법을 문서에 적어 두었다. [지원하는 스토어 한 곳에 연결하면 심사가 시작되고, 승인되면 앱에 걸린 제한이 풀린다](https://support.google.com/admob/answer/10564477?hl=en).

원스토어에만 내겠다면 애드팝콘 SSP에 먼저 문의한다.

## 비교

| 방법 | 원스토어에만 올린 앱 | 게임에 넣을 때 | 개인 정산 |
|---|---|---|---|
| **AdMob + Google Play 등록** (선택) | Google Play에 함께 올려서 [연결](https://support.google.com/admob/answer/10037806?hl=en)한다 | 광고 코드는 그대로. 원스토어 결제를 뺀 Google Play용 빌드가 필요하다 | 가능. [100달러부터](https://support.google.com/admob/answer/2772208?hl=en) |
| AdMob 그대로 | [심사를 받지 못해 제한 게재가 계속된다](https://support.google.com/admob/answer/10037806?hl=en) | 바꿀 것 없음 | 위와 같음 |
| 애드팝콘 SSP | 받는지 문서에 없다. [원스토어용 SDK](https://adpopcornssp.gitbook.io/ssp-sdk/undefined-2/extra-guide/undefined-1/ads)를 만든 이력이 있다 | [2.0.4](https://adpopcornssp.gitbook.io/ssp-sdk/sdk/unity)가 Unity 2022.3용. [3.0.0](https://adpopcornssp.gitbook.io/ssp-sdk/sdk/unity/unity-v-3.0.0+)은 Unity 6과 JDK 17이 필요해 쓸 수 없다 | [서류 안내](https://www.adpopcorn.com/policy/privacy)가 모호하다. [수수료 20%](https://www.adpopcorn.com/policy/media) |
| Unity Ads 단독 | [공식 지원은 아니다](https://discussions.unity.com/t/how-to-use-unityads-if-the-app-is-not-released-on-googleplay/943493). [스토어 ID가 없어도 광고 표시를 막지는 않는다](https://docs.unity.com/en-us/grow/dashboard/get-started/project/settings) | Unity 2022.3에서는 [4.19.0](https://packages.unity.com/com.unity.ads)이 마지막 버전 | 가능. [60일 이내 지급](https://docs.unity.com/en-us/grow/ads/references/faq) |
| AppLovin MAX (+ Moloco) | [공식 지원은 아니고 자기 책임](https://support.applovin.com/en/max/max-dashboard/ad-units/create-an-ad-unit). 계정 승인이 필요하고 정책은 [공식 앱 스토어](https://legal.applovin.com/introduction-to-applovins-publisher-content-policies/) 출시를 요구한다 | Unity 2021.3 이상, [16 KB 지원을 명시](https://github.com/AppLovin/AppLovin-MAX-SDK-Android/releases/tag/release_12_6_1) | 가능. [100달러부터](https://support.applovin.com/en/max/faq/faq-applovin-monetization-payment) |

## 추천안을 고른 이유

- AdMob이 연결해 주는 스토어 가운데 **개인이 바로 쓸 수 있는 곳은 Google Play**다(아래 표).
- 제한은 [앱 단위로 걸리고 그 앱의 모든 광고에 적용된다](https://support.google.com/admob/answer/9493252?hl=en). 그래서 AdMob 안에 다른 네트워크를 붙이는 방법으로는 피할 수 없고, 연결 승인을 받으면 앱 전체가 풀린다. 심사는 보통 2~3일이다.
- Google Play는 [결제 상품이 없는 앱도 받고, 다른 스토어에 함께 내는 것도 막지 않는다](https://support.google.com/googleplay/android-developer/answer/10281818?hl=ko).
- 원스토어 앱도 2027년부터는 Google의 Android 개발자 인증을 받아야 하는데, [Play Console 계정 하나로 함께 처리](https://developer.android.com/developer-verification/guides/google-play-console?hl=ko)할 수 있다.

### AdMob이 연결해 주는 스토어와 개인 가입

| 스토어 | 개인이 앱을 올릴 수 있나 |
|---|---|
| **Google Play** | 가능. [등록비 25달러](https://support.google.com/googleplay/android-developer/answer/6112435?hl=ko). 2023년 11월 13일 이후 만든 개인 계정은 [테스터 12명이 14일 연속 참여](https://support.google.com/googleplay/android-developer/answer/14151465?hl=ko)해야 공개할 수 있다 |
| 갤럭시 스토어 | **불가.** 2022년 12월 1일부터 [무료 앱도 사업자만](https://seller.samsungapps.com/notice/getNoticeDetail.as?csNoticeID=0000007412&localeLanguage=ko) 올린다. [사업자등록, 통신판매업 신고, D-U-N-S 번호](https://seller.samsungapps.com/getSellerGuide.as#/ko/0301010000)가 필요하다. D-U-N-S는 국내 발급이 [50만 원(부가세 별도), 7영업일](https://global.nicednb.com/intro-duns)이고, 미국 본사에 [무료로 신청하면 최대 30일](https://support.google.com/googleplay/android-developer/answer/13628312?hl=ko)이다 |
| vivo | 불가. [개인 개발자 가입을 받지 않는다](https://developer.vivo.com/doc/detail?id=61) |
| OPPO | 불가로 보인다. 개발자 사이트가 개인의 앱 출시를 잠시 막았다고 안내한다(검색 결과로만 확인. 원문은 로그인이 필요하다) |
| Xiaomi GetApps | 불분명. [가입 안내](https://global.developer.mi.com/document?doc=accountRegistration.becomeADeveloper)에 회사 절차만 적혀 있다 |
| Amazon Appstore | [개인도 가능](https://developer.amazon.com/docs/app-submission/manage-account-and-permissions.html)하지만 2025년 8월부터 [Fire 태블릿과 Fire TV 전용](https://developer.amazon.com/apps-and-games/blogs/2025/02/upcoming-changes-to-amazon-appstore-for-android-devices-and-coins-program)이다. Google 서비스가 없는 기기라 게임을 따로 손봐야 한다 |

## 감수할 것

1. **원스토어로 설치한 이용자에게도 광고가 정상으로 나오는지 Google이 직접 밝힌 문서는 없다.** 제한이 앱 단위이므로 함께 풀릴 것으로 본다(추정). Google SDK 지원팀은 지원하지 않는 스토어용 앱을 기존 AdMob 앱에 연결해도 되느냐는 질문에 [된다고 답했지만](https://groups.google.com/g/google-admob-ads-sdk/c/lRmk6KJ2SbI)(2024-09-24), 제한 여부는 답하지 않았다. 승인 뒤 원스토어 설치본의 광고 노출을 직접 확인해야 한다.
2. **공개까지 시간이 걸린다.** 새 개인 계정이면 비공개 테스트 14일과 프로덕션 검토(보통 7일 안), AdMob 심사(보통 2~3일)를 거친다. 원스토어 출시는 그동안 먼저 해도 된다.
3. **Google Play판에서는 팔지 않는다.** Google Play에서 앱 안의 상품을 팔려면 [Google Play 결제](https://support.google.com/googleplay/android-developer/answer/9858738?hl=ko)를 써야 하고, 다른 곳에서 결제하라고 안내할 수도 없다. 그래서 결제 상품을 뺀 빌드를 올린다.
4. **두 스토어의 서명 키가 다르다.** 한 기기에 두 버전을 함께 설치할 수 없고, 다른 스토어 버전으로 바꾸려면 지우고 다시 설치해야 한다. AdMob이 한 앱으로 심사하려면 패키지 이름은 같아야 한다.
5. Google Play에 법적 이름, 국가, 이메일이 공개되고, 관리할 스토어가 하나 늘어난다.

## 진행 순서

원스토어 출시는 미루지 않아도 된다. 두 스토어의 빌드가 같은 AdMob 앱 ID를 쓰므로 승인된 뒤 원스토어 앱을 업데이트할 필요도 없다. Play Console 화면 순서와 넣을 값, 테스터 안내는 [google-play/play-console.md](../../implementation-artifacts/store/google-play/play-console.md)에 있다.

## 원스토어에만 낼 때의 순서

1. **애드팝콘 SSP에 문의한다**(monetize@adpopcorn.com). 물을 것은 네 가지다.
   - Google Play에 없고 원스토어에만 있는 앱을 등록할 수 있는가
   - 자체 보상형 광고만으로 시작할 수 있는가, AppLovin·Unity Ads 키도 발급해 주는가
   - 사업자등록이 없는 개인도 정산받는가, 최소 지급액과 지급일은 언제인가
   - Unity 2022.3용 2.x를 언제까지 지원하는가, 네이티브 라이브러리가 16 KB로 정렬되어 있는가
2. **안 된다고 하면 Unity Ads를 단독으로 시험한다.** 정보를 받는 회사가 하나라 동의 문구가 단순하고, 원애드맥스도 원스토어 앱의 보상형에 [Unity Ads, AppLovin, Vungle](https://one-admax-organization.gitbook.io/one-admax-sdk/sdk)을 권했다. 다만 Unity는 [출시되지 않은 게임에서 실제 광고를 누르거나 광고한 앱을 설치하면 부정행위로 보고 그 게임을 막는다](https://docs.unity.com/en-us/grow/ads/references/faq). 스토어 ID가 없는 앱이 그렇게 오인될 위험이 있다(추정).
3. **AppLovin MAX에 Moloco를 붙이는 방법은 마지막이다.** 계정 승인을 받을 수 있을지 알 수 없고, 네트워크마다 따로 가입하고 정산받아야 한다.

네트워크를 바꾸면 게임에서는 `AdService`와 `AdConsent`, 동의 화면과 개인정보처리방침의 받는 곳·보유 기간, 수집정보 답변, 빌드 검사를 고친다. `ConsentService.TermsVersion`도 올려서 이미 동의한 이용자에게 다시 묻는다.

## 제외한 곳

| 업체 | 이유 |
|---|---|
| Unity LevelPlay | [App Store·Google Play에 없는 앱은 임시 이름으로만 등록](https://docs.unity.com/en-us/grow/levelplay/platform/get-started/add-app)하고, 실제 광고가 나오는지 문서가 분명하지 않다. Unity 2022에서 [빌드 오류](https://docs.unity.com/en-us/grow/levelplay/sdk/unity/troubleshoot-android-build-failures)가 알려져 있고, D-187에서 뺀 [`com.unity.services.core`](https://packages.unity.com/com.unity.services.levelplay)가 다시 들어온다 |
| Pangle | [Google Play나 App Store에 출시된 앱만](https://www.pangleglobal.com/knowledge/set-up-apps) 등록할 수 있다 |
| Meta Audience Network | [사전 서면 승인 없이는 두 스토어의 앱만](https://developers.facebook.com/documentation/audience-network/optimization/best-practices/an-policy) 쓸 수 있다 |
| Liftoff(Vungle) | 활성 상태가 [두 스토어에 출시된 앱 전용](https://support.vungle.com/hc/en-us/articles/115000493152-Add-and-Edit-Your-App-in-the-Dashboard)이다 |
| Appodeal | [App Store·Google Play·Amazon 중 한 곳에 있어야](https://docs.appodeal.com/faq-and-troubleshooting/faq/sdk-integration/platforms-devices-supported-stores) 하고, 없으면 [노출 2,000회로 제한](https://docs.appodeal.com/faq-and-troubleshooting/faq/ad-mediation/traffic-limit)된다 |
| Chartboost | [공식 스토어 출시와 일일 이용자 250명 이상](https://docs.chartboost.com/en/monetization/publishing/publisher-app-review/)이 필요하다 |
| Yandex Ads | [지원 목록](https://boost.yandex.com/doc/en/ad-monetization/monetization/app/add)에 원스토어가 없다 |
| InMobi | 계정 승인에 [유효한 앱 URL](https://support.inmobi.com/monetize/getting-started)이 필요하다. 원스토어 URL을 인정하는지는 적혀 있지 않다 |
| DT Exchange | 광고 요청에 [App Store·Google Play URL](https://www.digitalturbine.com/legal/supply-content-guidelines)을 요구하고 [최소 지급액이 1,000달러](https://www.digitalturbine.com/legal/msa-supply)다 |
| 비드매드 | [Unity 6, AGP 8.6, Java 17 이상](https://github.com/bidmad/Bidmad-Unity)이 필요하다 |
| 애드파이 | 가입은 [따로 받은 링크](https://docs.google.com/document/d/e/2PACX-1vQP0k007YGBLFlYo0H3ljP0zhn4Co_NYwv069Px4Rcioz3QaPSwqphtiCVR4U1udcWZq6dGEAsXMWyp/pub)로만 되고, [Unity 플러그인](https://platform-business.gitbook.io/adpie/unity/changelog)은 2024년 9월에 멈췄다 |
| DARO | [지급정보 양식](https://guide.daro.so/ko/how-to-use/enter-payment-info)이 사업자 정보를 요구하고, [app-ads.txt 안내](https://guide.daro.so/ko/app-ads-txt-settings)가 Google Play나 App Store를 전제로 한다 |
| TNK팩토리 | [Unity 플러그인](https://github.com/tnkfactory/android-sdk)이 2021년 11월에 멈췄다 |
| 카울리, 모비위드, 엑셀비드, 버즈빌 | Unity 지원 문서를 찾지 못했다 |

Mintegral, BIGO Ads, CAS.AI, BidMachine은 공개 문서에 원스토어 언급이 없어 판정하지 못했다.

## 단가 참고

원스토어 앱의 단가나 채움률을 공개한 자료는 없다. 아래는 규모를 가늠하는 참고값이다.

- 2026년 4~8월 한국 앱 실측에서, 한 사람이 하루 7~9회 보는 앱의 보상형 1,000회 노출당 수익은 [2,810~15,310원](https://daro.so/blog/ecpm-benchmark-2026-by-category)이었다. 게임이 아닌 앱 3개의 값이고, 광고 회사가 자사 고객 자료로 낸 수치다.
- 게임만 따로 낸 값은 2024년 2분기 한국 안드로이드 [22.01달러](https://gamedevreports.substack.com/p/tenjin-ad-monetization-in-mobile-00b)가 마지막이다. 오래됐으므로 매출 예측에 그대로 쓰지 않는다.

## 어느 방법이든 함께 볼 것

- 원스토어는 [성인물이나 도박처럼 청소년에게 해로운 광고](https://onestore-dev.gitbook.io/dev/docs/review/one-store-review-guideline/undefined-7)를 금지한다. 광고 네트워크의 차단 설정에서 그런 분류를 막는다.
- 같은 문서는 다른 앱 마켓으로 유도하는 링크도 금지한다. 광고를 눌러 Google Play가 열리는 경우도 해당하는지는 적혀 있지 않다. 원스토어는 [타사 광고 SDK를 제약 없이 쓸 수 있다](https://onestore-dev.gitbook.io/dev/help/faq/global)고 답하고 직접 운영한 원애드맥스도 같은 방식의 광고를 내보냈으므로, 문제가 될 가능성은 낮다고 본다(추정).
- 애드팝콘, Unity Ads, LevelPlay 문서에는 16 KB 페이지 지원 언급이 없다. 넣게 되면 `tools/spike/Check16Kb.ps1`로 검사한다.
