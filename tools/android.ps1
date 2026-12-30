param(
    [string]$Tools="$env:ANDROID_HOME\build-tools\35.0.0",
    [string]$Platform="$env:ANDROID_HOME\platforms\android-35\android.jar",
    [string]$Java="$env:JAVA_HOME\bin"
)
$ErrorActionPreference='Stop'
Set-Location (Join-Path $PSScriptRoot '..')
$root=$PWD.Path
$out="$root\checks\portable\android"
$src="$root\src\android"
$lib=if(Test-Path "$Tools\lib\d8.jar"){"$Tools\lib"}else{$Tools}
function Invoke-AndroidBuildTool {
    param([string]$Exe,[string[]]$Arguments)
    & $Exe @Arguments
    if($LASTEXITCODE -ne 0){throw "$Exe failed ($LASTEXITCODE)"}
}
New-Item -ItemType Directory -Path "$out\classes","$out\dex" -Force | Out-Null
Invoke-AndroidBuildTool "$Tools\aapt2.exe" @('compile','--dir',"$out\res",'-o',"$out\res.zip")
Invoke-AndroidBuildTool "$Tools\aapt2.exe" @('link','-I',$Platform,'-o',"$out\base.apk",'--manifest',"$src\AndroidManifest.xml",'-A',"$out\assets","$out\res.zip")
Invoke-AndroidBuildTool "$Java\javac.exe" @('-encoding','UTF-8','--release','8','-classpath',$Platform,'-d',"$out\classes","$src\MainActivity.java")
$classes=@(Get-ChildItem "$out\classes" -Recurse -Filter '*.class' | ForEach-Object {$_.FullName})
Invoke-AndroidBuildTool "$Java\java.exe" (@('-cp',"$lib\d8.jar",'com.android.tools.r8.D8','--release','--min-api','26','--lib',$Platform,'--output',"$out\dex")+$classes)
Add-Type -AssemblyName System.IO.Compression.FileSystem
$zip=[IO.Compression.ZipFile]::Open("$out\base.apk",[IO.Compression.ZipArchiveMode]::Update)
try{[IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip,"$out\dex\classes.dex","classes.dex")|Out-Null}finally{$zip.Dispose()}
Invoke-AndroidBuildTool "$Tools\zipalign.exe" @('-f','4',"$out\base.apk","$out\aligned.apk")
# A dedicated local key for this app. Keep the key and DPAPI password out of the repository.
$keys=Join-Path $env:LOCALAPPDATA 'FlaskPaw-Build'
New-Item -ItemType Directory -Path $keys -Force |Out-Null
$key=Join-Path $keys 'mobile.p12'
$pass=Join-Path $keys 'mobile.dpapi'
if(!(Test-Path $pass)){
    if(Test-Path $key){throw 'Existing key requires its original password.'}
    $bytes=New-Object byte[] 32
    $rng=[Security.Cryptography.RandomNumberGenerator]::Create()
    try{$rng.GetBytes($bytes)}finally{$rng.Dispose()}
    $secure=ConvertTo-SecureString ([Convert]::ToBase64String($bytes)) -AsPlainText -Force
    $secure | ConvertFrom-SecureString | Set-Content -LiteralPath $pass -Encoding Ascii
}
$secret=Get-Content -LiteralPath $pass | ConvertTo-SecureString
$env:FLASKPAW_STORE_PASS=([pscredential]::new('paw',$secret)).GetNetworkCredential().Password
try{
    if(!(Test-Path $key)){
        Invoke-AndroidBuildTool "$Java\keytool.exe" @('-genkeypair','-keystore',$key,'-storetype','PKCS12','-alias','paw','-storepass:env','FLASKPAW_STORE_PASS','-keyalg','RSA','-keysize','3072','-validity','10000','-dname','CN=FlaskPaw')
    }
    $apk="$root\checks\portable\FlaskPaw.apk"
    Invoke-AndroidBuildTool "$Java\java.exe" @('-jar',"$lib\apksigner.jar",'sign','--ks',$key,'--ks-pass','env:FLASKPAW_STORE_PASS','--ks-key-alias','paw','--out',$apk,"$out\aligned.apk")
}finally{Remove-Item Env:FLASKPAW_STORE_PASS -ErrorAction SilentlyContinue}
Invoke-AndroidBuildTool "$Java\java.exe" @('-jar',"$lib\apksigner.jar",'verify','--verbose',$apk)
Invoke-AndroidBuildTool "$Tools\zipalign.exe" @('-c','4',$apk)
Invoke-AndroidBuildTool "$Tools\aapt2.exe" @('dump','badging',$apk) | Select-String 'package:|SdkVersion:|sdkVersion:|launchable-activity:|uses-permission:'
