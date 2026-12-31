$ErrorActionPreference='Stop'
& C:/Windows/Microsoft.NET/Framework64/v4.0.30319/csc.exe /nologo /target:winexe /resource:sprites.png,sprites.png /win32icon:cat.ico /out:StarCatWeType.exe SearchCheck.cs Notice.cs Login.cs Host.cs Sprite.cs Cat.cs
if ($LASTEXITCODE -ne 0) {throw 'compile'}
foreach($flag in @('--check','--smoke')){
 $proc=Start-Process -FilePath .\StarCatWeType.exe -ArgumentList $flag -Wait -PassThru -WindowStyle Hidden
 Write-Output "$flag exit $($proc.ExitCode)"
 if ($proc.ExitCode -ne 0) {throw 'check'}
}




