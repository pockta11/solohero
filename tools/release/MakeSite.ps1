#requires -Version 7
<#
.SYNOPSIS
  Puts together the website the stores and AdMob ask for (D-189): the privacy policy, the odds page and app-ads.txt.

.DESCRIPTION
  Writes to tools/firebase/site, which is git-ignored: the repository is public and its pages keep the blanks for the
  developer's name and address.
    index.html        the website itself (Google Play: developer website, the page AdMob starts from)
    privacy.html      store/privacy-policy.html, filled in; privacy.html#delete is Google Play's data deletion address
    probability.html  store/probability-ko.html, the odds of every summon (ONE store description)
    app-ads.txt       has to stand at the root of the developer website; the publisher ID comes from the AdMob app ID
  Firebase Hosting serves the folder free of charge; the last lines this script prints are the commands.

.EXAMPLE
  pwsh tools/release/MakeSite.ps1 -Name "Hong Gildong" -Email "dev@example.com" -Date 2027-01-05
#>
param(
    [Parameter(Mandatory = $true)][string]$Name,
    [Parameter(Mandatory = $true)][string]$Email,
    [Parameter(Mandatory = $true)][datetime]$Date
)

$ErrorActionPreference = 'Stop'
$repo = (Resolve-Path (Join-Path $PSScriptRoot '../..')).Path
$store = Join-Path $repo '_bmad-output/implementation-artifacts/store'
$site = Join-Path $repo 'tools/firebase/site'
if ($Email -notmatch '^[^@\s<>]+@[^@\s<>]+\.[^@\s<>]+$') { throw "이메일 주소가 아닙니다: $Email" }

$blanks = [ordered]@{
    '&lt;개발자 이름&gt;'   = [System.Net.WebUtility]::HtmlEncode($Name.Trim())
    '&lt;개발자 이메일&gt;' = [System.Net.WebUtility]::HtmlEncode($Email.Trim())
    '&lt;시행일&gt;'        = '{0}년 {1}월 {2}일' -f $Date.Year, $Date.Month, $Date.Day
}
$pages = [ordered]@{
    'index.html'       = 'site-index.html'
    'privacy.html'     = 'privacy-policy.html'
    'probability.html' = 'probability-ko.html'
}

New-Item -ItemType Directory -Force $site | Out-Null
$utf8 = [System.Text.UTF8Encoding]::new($false)
foreach ($page in $pages.Keys) {
    $html = [System.IO.File]::ReadAllText((Join-Path $store $pages[$page]))
    foreach ($blank in $blanks.Keys) { $html = $html.Replace($blank, $blanks[$blank]) }
    # The same check as SetPrivacyPolicyUrl.ps1, before the page is public.
    $left = [regex]::Match($html, '&lt;[^&<>/!]*[가-힣][^&<>]*&gt;')
    if ($left.Success) { throw "$($pages[$page]) 에 이 스크립트가 모르는 빈칸이 있습니다: $($left.Value)" }
    [System.IO.File]::WriteAllText((Join-Path $site $page), $html, $utf8)
}

$settings = [System.IO.File]::ReadAllText((Join-Path $repo 'Assets/GoogleMobileAds/Resources/GoogleMobileAdsSettings.asset'))
$publisher = [regex]::Match($settings, 'adMobAndroidAppId: ca-app-(pub-\d{16})~')
if (-not $publisher.Success) { throw 'GoogleMobileAdsSettings.asset 에서 AdMob 앱 ID를 찾지 못했습니다.' }
[System.IO.File]::WriteAllText((Join-Path $site 'app-ads.txt'), "google.com, $($publisher.Groups[1].Value), DIRECT, f08c47fec0942fa0`n", $utf8)

Write-Host "사이트를 만들었습니다: $site"
Write-Host '브라우저로 privacy.html 을 열어 이름·이메일·시행일을 확인한 뒤, 아래 명령을 하나씩 실행해 올립니다.'
Write-Host '(처음 한 번은 Firebase 콘솔의 Hosting 화면에서 "시작하기"를 눌러 두어야 합니다.)'
Write-Host '  cd tools/firebase'
Write-Host '  npm install'
Write-Host '  npx firebase login'
Write-Host '  npx firebase deploy --only hosting --project solohero-5744f'
Write-Host '올린 뒤 저장소 폴더에서 방침 주소를 게임에 넣고 커밋합니다:'
Write-Host '  pwsh tools/release/SetPrivacyPolicyUrl.ps1 -Url https://solohero-5744f.web.app/privacy.html'
