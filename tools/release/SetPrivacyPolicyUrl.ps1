#requires -Version 7
<#
.SYNOPSIS
  Puts the address of the published privacy policy into the game (D-188).

.DESCRIPTION
  Fill in the blanks of _bmad-output/implementation-artifacts/store/privacy-policy.html (developer, e-mail, date), publish
  it at a public https address and pass that address as -Url. The script reads the page, checks that it is the policy this
  game version asks consent for and that no blank is left, and writes the address to
  Assets/SoloHero/Data/Config/BuildConfig.asset (commit that file). The consent screen links to it; release builds refuse
  to build without it.

.EXAMPLE
  pwsh tools/release/SetPrivacyPolicyUrl.ps1 -Url "https://example.com/solohero/privacy.html"
#>
param(
    [Parameter(Mandatory = $true)][string]$Url
)

$ErrorActionPreference = 'Stop'
$repo = (Resolve-Path (Join-Path $PSScriptRoot '../..')).Path
$parsed = $null
if (-not [Uri]::TryCreate($Url, [UriKind]::Absolute, [ref]$parsed) -or $parsed.Scheme -ne 'https' -or $Url -match '\s') {
    throw "https:// 로 시작하는 공개 주소를 넣어 주세요: $Url"
}

$service = Get-Content -Raw (Join-Path $repo 'Assets/SoloHero/Scripts/Core/Privacy/ConsentService.cs')
$terms = [regex]::Match($service, 'TermsVersion = (\d+);').Groups[1].Value
try {
    $page = (Invoke-WebRequest -Uri $Url -TimeoutSec 20 -UseBasicParsing).Content
} catch {
    throw "페이지를 열 수 없습니다. 로그인 없이 열리는 주소인지 확인해 주세요: $($_.Exception.Message)"
}

if ($page -notmatch "data-consent-terms=`"$terms`"") {
    throw "이 게임의 동의 화면(버전 $terms)과 맞는 방침이 아닙니다. store/privacy-policy.html 을 그대로 게시했는지 확인해 주세요."
}

$blanks = [regex]::Matches($page, '(?:&lt;|<)[^&<>/!]*[가-힣][^&<>]*(?:&gt;|>)') | ForEach-Object { $_.Value } | Select-Object -Unique
if ($blanks) {
    throw "게시한 방침에 채우지 않은 칸이 있습니다: $($blanks -join ', ')"
}

$file = 'Assets/SoloHero/Data/Config/BuildConfig.asset'
$path = Join-Path $repo $file
$asset = [System.IO.File]::ReadAllText($path)
$line = [regex]'(?m)^  privacyPolicyUrl:[^\r\n]*'
if (-not $line.IsMatch($asset)) { throw "$file 에 privacyPolicyUrl 줄이 없습니다." }
$asset = $line.Replace($asset, { param($m) "  privacyPolicyUrl: '" + $Url.Replace("'", "''") + "'" }, 1)
[System.IO.File]::WriteAllText($path, $asset, [System.Text.UTF8Encoding]::new($false))
Write-Host "방침 주소를 $file 에 넣었습니다: $Url"
Write-Host '이 파일을 커밋해 주세요.'
