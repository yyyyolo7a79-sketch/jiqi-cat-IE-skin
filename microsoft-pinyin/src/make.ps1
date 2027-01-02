$ErrorActionPreference='Stop'
Push-Location $PSScriptRoot
try {
 & C:/Windows/Microsoft.NET/Framework64/v4.0.30319/csc.exe /nologo /utf8output /codepage:65001 /target:winexe /win32manifest:app.manifest /resource:sprites.png,sprites.png /win32icon:cat.ico /out:StarCat.exe Notice.cs Login.cs Host.cs Sprite.cs Cat.cs
 if ($LASTEXITCODE -ne 0) {throw 'compile'}
 foreach($flag in @('--check','--smoke')){
  $proc=Start-Process -FilePath .\StarCat.exe -ArgumentList $flag -Wait -PassThru -WindowStyle Hidden
  Write-Output "$flag exit $($proc.ExitCode)"
  if ($proc.ExitCode -ne 0) {throw "check failed ($flag): $($proc.ExitCode)"}
 }
} finally {
 Pop-Location
}
