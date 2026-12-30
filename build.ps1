$ErrorActionPreference='Stop'
Set-Location -LiteralPath $PSScriptRoot
$cc=Join-Path $env:windir 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if(!(Test-Path 'checks')){New-Item -ItemType Directory checks | Out-Null}
& $cc /nologo /target:exe /optimize+ /out:checks\icon.exe /r:System.Drawing.dll src\BuildIcon.cs
if($LASTEXITCODE){throw 'Icon compiler failed'}
& .\checks\icon.exe
if($LASTEXITCODE){throw 'Icon generator failed'}
$common=@('/nologo','/optimize+','/platform:x64','/r:System.Drawing.dll','/r:System.Windows.Forms.dll','/resource:src\atlas.png,art','/resource:src\jump.png,jump','/resource:flaskpaw.py,bridge','/resource:src\life.png,life','/resource:checks\reactions.png,reactions','src\Reactions.cs','src\Plans.cs','src\Feeds.cs','src\Routine.cs','src\LogReader.cs','src\Art.cs','src\Surface.cs')
& $cc /target:winexe /out:FlaskPaw2.exe /win32icon:src\paw.ico @common src\Pet.cs
if($LASTEXITCODE){throw 'Build failed'}
if(Test-Path src\Verify.cs){
    & $cc /target:exe /out:checks\Verify.exe @common src\Verify.cs
    if($LASTEXITCODE){throw 'Test harness build failed'}
}
