param([switch]$Portable)
$ErrorActionPreference='Stop'
Set-Location -LiteralPath $PSScriptRoot
$cc=Join-Path $env:windir 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if(!(Test-Path 'checks')){New-Item -ItemType Directory checks | Out-Null}
& $cc /nologo /target:exe /optimize+ /out:checks\icon.exe /r:System.Drawing.dll src\BuildIcon.cs
if($LASTEXITCODE){throw 'Icon compiler failed'}
& .\checks\icon.exe
if($LASTEXITCODE){throw 'Icon generator failed'}
$common=@('/nologo','/optimize+','/platform:x64','/r:System.Drawing.dll','/r:System.Windows.Forms.dll','/resource:src\atlas.png,art','/resource:src\jump.png,jump','/resource:python\flaskpaw.py,bridge','/resource:src\life.png,life','/resource:checks\reactions.png,reactions','src\Reactions.cs','src\Plans.cs','src\Feeds.cs','src\Routine.cs','src\LogReader.cs','src\Art.cs','src\Surface.cs')
& $cc /target:winexe /out:checks\FlaskPaw.exe /win32icon:checks\paw.ico @common src\Pet.cs
if($LASTEXITCODE){throw 'Build failed'}
if(Test-Path src\Verify.cs){
    & $cc /target:exe /out:checks\Verify.exe @common src\Verify.cs
    if($LASTEXITCODE){throw 'Test harness build failed'}
}
if($Portable) {
    & $cc /target:exe /out:checks\Frames.exe @common tools\Frames.cs
    if($LASTEXITCODE){throw 'Frame renderer compilation failed'}
    & .\checks\Frames.exe
    if($LASTEXITCODE){throw 'Frame renderer failed'}
    & node tools/frames.cjs
    if($LASTEXITCODE){throw 'WebP encoding failed'}
    & node tools/mobile.cjs
    if($LASTEXITCODE){throw 'Mobile build failed'}
}
