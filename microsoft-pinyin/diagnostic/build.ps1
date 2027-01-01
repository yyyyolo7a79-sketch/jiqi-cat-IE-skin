$ErrorActionPreference='Stop'
Push-Location $PSScriptRoot
try {
 $csc="$env:WINDIR\Microsoft.NET\Framework\v4.0.30319\csc.exe"
 $opts=@('/nologo','/utf8output','/codepage:65001','/win32manifest:app.manifest','/win32icon:..\src\cat.ico','MainForm.cs','Probe.cs','..\src\Host.cs')
 & $csc /target:winexe /out:PinyinProbe.exe @opts
 if($LASTEXITCODE){throw 'build'}
 $test=Join-Path $env:TEMP ("ProbeTest-"+[Guid]::NewGuid()+".exe")
 try{
  & $csc /target:exe /main:Tests "/out:$test" @opts Tests.cs
  if($LASTEXITCODE){throw 'compile tests'}
  & $test
  if($LASTEXITCODE){throw 'tests'}
 } finally {if(Test-Path $test){Remove-Item -LiteralPath $test}}
} finally {Pop-Location}
