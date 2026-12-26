#requires -Version 7
<#
.SYNOPSIS
  Creates the upload key for ONE store and Google Play (launch plan P0-1) and prints what the Release workflow needs.

.DESCRIPTION
  Run once, by the developer. Writes an RSA 4096 keystore valid for 30 years OUTSIDE the repository (default
  %USERPROFILE%\.solohero\upload.keystore) with a random password, then prints:
    - the SHA-1 / SHA-256 fingerprints of the upload key,
    - the values for the GitHub secrets UPLOAD_KEYSTORE_BASE64 / UPLOAD_KEYSTORE_PASS / UPLOAD_KEY_ALIAS /
      UPLOAD_KEY_PASS (written to secrets.txt next to the keystore).
  Back the keystore and secrets.txt up in two offline places: every update must be signed with this same key, and a lost
  one can only be replaced through ONE store's support (contact > technical support).
  Signing option when the first AAB is registered: "ONE store manages and protects the app signing key" on ONE store, the
  key Google generates on Google Play (D-189). Each store then signs what players install with its own key; this key only
  uploads, to both. Whatever asks for the app's certificate (Google's Android developer verification, Firebase) needs the
  stores' fingerprints (ONEconsole > the binary > signing key information; Play Console > app signing), not this one.

.EXAMPLE
  pwsh tools/release/NewUploadKey.ps1
  pwsh tools/release/NewUploadKey.ps1 -OutDir D:\keys -DName "CN=SoloSoft, C=KR"
#>
param(
    [string] $OutDir = (Join-Path $env:USERPROFILE ".solohero"),
    [string] $Alias = "upload",
    [string] $DName = "CN=SoloSoft, O=SoloSoft, C=KR",
    [string] $Keytool = ""
)

$ErrorActionPreference = "Stop"

if (-not $Keytool) {
    $unityJdk = "C:\Program Files\Unity\Hub\Editor\2022.3.62f3\Editor\Data\PlaybackEngines\AndroidPlayer\OpenJDK\bin\keytool.exe"
    if (Test-Path $unityJdk) { $Keytool = $unityJdk }
    elseif (Get-Command keytool -ErrorAction SilentlyContinue) { $Keytool = (Get-Command keytool).Source }
    else { throw "keytool을 찾지 못했습니다. JDK를 설치하거나 -Keytool 로 경로를 알려 주세요." }
}

$repo = (Resolve-Path (Join-Path $PSScriptRoot "..\..")).Path
New-Item -ItemType Directory -Force $OutDir | Out-Null
$outFull = (Resolve-Path $OutDir).Path
if ($outFull.StartsWith($repo, [System.StringComparison]::OrdinalIgnoreCase)) {
    throw "업로드 키는 저장소($repo) 밖에 두어야 합니다."
}

$keystore = Join-Path $outFull "upload.keystore"
if (Test-Path $keystore) { throw "$keystore 가 이미 있습니다. 업로드 키는 한 번만 만듭니다. 한 번도 쓰지 않은 키일 때만 직접 지우고 다시 실행하세요." }

# 32 random characters from an alphabet that needs no quoting.
$alphabet = "ABCDEFGHJKLMNPQRSTUVWXYZabcdefghijkmnopqrstuvwxyz23456789"
$bytes = [byte[]]::new(32)
[System.Security.Cryptography.RandomNumberGenerator]::Fill($bytes)
$password = -join ($bytes | ForEach-Object { $alphabet[$_ % $alphabet.Length] })

& $Keytool -genkeypair -v -keystore $keystore -storetype PKCS12 -alias $Alias -keyalg RSA -keysize 4096 `
    -validity 10950 -storepass $password -keypass $password -dname $DName | Out-Host
if ($LASTEXITCODE -ne 0) { throw "keytool이 실패했습니다." }

$listing = & $Keytool -list -v -keystore $keystore -alias $Alias -storepass $password
$sha1 = ($listing | Select-String "SHA1:").ToString().Trim()
$sha256 = ($listing | Select-String "SHA256:").ToString().Trim()
$base64 = [Convert]::ToBase64String([System.IO.File]::ReadAllBytes($keystore))

$secrets = Join-Path $outFull "secrets.txt"
@(
    "# GitHub > Settings > Secrets and variables > Actions (Release 워크플로)에 넣을 값입니다. 이 파일은 오프라인에 보관하세요.",
    "UPLOAD_KEYSTORE_PASS=$password",
    "UPLOAD_KEY_ALIAS=$Alias",
    "UPLOAD_KEY_PASS=$password",
    "UPLOAD_KEYSTORE_BASE64=$base64",
    "# 업로드 키 인증서 지문 (이용자에게 배포되는 앱의 지문은 ONEconsole의 바이너리 > 서명 키 정보, Play Console의 앱 서명에 있습니다):",
    "# $sha1",
    "# $sha256"
) | Set-Content -Encoding utf8 $secrets

Write-Host ""
Write-Host "업로드 키 : $keystore"
Write-Host "시크릿    : $secrets"
Write-Host $sha1
Write-Host $sha256
Write-Host ""
Write-Host "다음 할 일:"
Write-Host "  1. 두 파일을 오프라인 두 곳에 백업합니다."
Write-Host "  2. secrets.txt의 값 4개와 GOOGLE_SERVICES_JSON_BASE64를 GitHub 시크릿에 넣습니다. 마지막 값은 이렇게 만듭니다:"
Write-Host "     [Convert]::ToBase64String([IO.File]::ReadAllBytes('Assets\google-services.json'))"
Write-Host "  3. 'Release AAB (store upload)' 워크플로를 스토어마다 한 번씩 실행합니다(store: onestore 또는 googleplay)."
Write-Host "  4. AAB를 처음 올릴 때 서명 옵션은 ONEconsole에서는 'ONE store가 앱 서명키를 관리 보호', Play Console에서는 Google이 만드는 앱 서명 키를 고릅니다."
