param([ValidateSet('Check','Install','Restore')] [string]$Action='Check',[switch]$Elevated)
$ErrorActionPreference='Stop'
Set-StrictMode -Version Latest
function Read-Digest([string]$File) {
    if (![IO.File]::Exists($File)) { return 'missing' }
    if ([IO.File]::GetAttributes($File) -band [IO.FileAttributes]::ReparsePoint) { throw "拒绝链接文件 $File" }
    $sha=[Security.Cryptography.SHA256]::Create()
    $stream=[IO.File]::OpenRead($File)
    try {return [BitConverter]::ToString($sha.ComputeHash($stream)).Replace('-','')}
    finally {$stream.Dispose(); $sha.Dispose()}
}
function Assert-Digest($File,$Expected) {
    if ((Read-Digest $File) -ne $Expected) {throw "校验未通过 $File"}
}
function Invoke-StarChange {
    $root=[Environment]::GetFolderPath('Windows')
    $items=@(
        @{dir='System32'; file='weaselx64.dll'; original='E7469CF6B2E1E47755F41EDF8C0C3C5A3E9F68FF4D7D019BD24024E3BA8A67BE'; cat='3AF64B6E7ED06E86C3127A3F4E235FFEEE1DF8E4632A6F7A09E2FCA18C1E8F21'},
        @{dir='SysWOW64'; file='weasel.dll'; original='4AB57A84D3A8CD1CF6F782EC4DF31823C23EFCBE8287DC2276630A2B1EDCC9E5'; cat='6BD7EDF9B11E7560961117F1D58B429606B79B21E5C281B125FEABD575D8433D'}
    )
    $todo=@()
    foreach ($i in $items) {
        $i.live=Join-Path $root ($i.dir+'\weasel.dll')
        $i.backup=$i.live+'.starcat-0180.original.bak'
        $i.payload=Join-Path $PSScriptRoot $i.file
        $i.before=Read-Digest $i.live
        $saved=Read-Digest $i.backup
        if ($saved -notin @('missing',$i.original)) {throw "原始备份损坏，停止操作 $($i.backup)"}
        if ($i.before -eq $i.original) {$label='官方原版'}
        elseif ($i.before -eq $i.cat) {$label='星眠版'}
        elseif ($i.before -eq 'missing' -and $saved -eq $i.original -and $Action -eq 'Restore') {$label='等待恢复'}
        else {throw "文件缺失或版本不匹配，停止操作 $($i.live)"}
        Write-Host "$($i.live)  $label"
        if ($Action -ne 'Restore') {Assert-Digest $i.payload $i.cat}
        if ($Action -eq 'Check') {continue}
        if ($Action -eq 'Install') {$i.goal=$i.cat; $i.source=$i.payload}
        else {$i.goal=$i.original; $i.source=$i.backup}
        if ($i.before -eq $i.goal) {continue}
        if ($Action -eq 'Restore') {Assert-Digest $i.backup $i.original}
        $todo+=$i
    }
    if (!$todo.Count) {Write-Host '检查完成，无需写入。';return}
    $id=[guid]::NewGuid().ToString('N')
    $changed=New-Object System.Collections.Stack
    try {
        foreach ($i in $todo) {
            if ($Action -eq 'Install') {
                if (![IO.File]::Exists($i.backup)) {
                    $i.temp=$i.backup+'.'+$id
                    [IO.File]::Copy($i.live,$i.temp)
                    Assert-Digest $i.temp $i.original
                    [IO.File]::Move($i.temp,$i.backup)
                }
                Assert-Digest $i.backup $i.original
                Write-Host "已验证原件备份 $($i.backup)"
            }
            $i.stage=$i.live+'.'+$id+'.new'
            $i.old=$i.live+'.'+$id+'.old'
            [IO.File]::Copy($i.source,$i.stage)
            Assert-Digest $i.stage $i.goal
        }
        foreach ($i in $todo) {
            Assert-Digest $i.live $i.before
            if ($i.before -ne 'missing') {[IO.File]::Move($i.live,$i.old)}
            $changed.Push($i)
            [IO.File]::Move($i.stage,$i.live)
            Assert-Digest $i.live $i.goal
        }
    } catch {
        $cause=$_.Exception.Message
        while ($changed.Count) {
            $j=$changed.Pop()
            try {
                if ($j.before -eq 'missing') {continue}
                if ([IO.File]::Exists($j.live)) {
                    Assert-Digest $j.live $j.goal
                    [IO.File]::Move($j.live,$j.stage)
                }
                [IO.File]::Move($j.old,$j.live)
                Assert-Digest $j.live $j.before
                Write-Host "已回滚 $($j.live)"
            } catch {Write-Warning "回滚异常，请保留 $($j.old) 和 $($j.backup)，运行一键还原。$($_.Exception.Message)"}
        }
        throw "未完成操作。$cause"
    } finally {
        foreach ($i in $todo) {
            foreach ($key in 'stage','temp') {
                if ($i.ContainsKey($key)) {
                    try {[IO.File]::Delete($i[$key])} catch {Write-Warning "临时文件仍被占用 $($i[$key])"}
                }
            }
        }
    }
    foreach ($i in $todo) {
        try {[IO.File]::Delete($i.old)} catch {Write-Warning "应用仍引用旧副本，重启后可删除 $($i.old)"}
    }
    Write-Host '64 位和 32 位组件已校验。请回到启动窗口查看字形设置和生效步骤。' -ForegroundColor Green
}
try {
    if (![Environment]::Is64BitProcess -or $env:PROCESSOR_ARCHITECTURE -ne 'AMD64') {throw '请在 x64 Windows 上通过配套 CMD 启动。'}
    $principal=[Security.Principal.WindowsPrincipal]::new([Security.Principal.WindowsIdentity]::GetCurrent())
    $admin=$principal.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)
    if ($Action -eq 'Check') {
        if ($admin) {Write-Host '当前窗口已取得管理员权限。'} else {Write-Host '当前窗口为普通权限，可正常检查。'}
    } else {
        if (!$admin) {
            if ($Elevated) {throw '未取得管理员权限。'}
            $arg='-NoProfile -File "'+$PSCommandPath+'" -Action '+$Action+' -Elevated'
            $proc=Start-Process -FilePath "$PSHOME\powershell.exe" -ArgumentList $arg -Verb RunAs -Wait -PassThru
            exit $proc.ExitCode
        }
    }
    Invoke-StarChange
    $rc=0
} catch {Write-Host $_.Exception.Message -ForegroundColor Red; $rc=1}
if ($Elevated) { [void](Read-Host '按回车返回原窗口，继续查看后续步骤') }
exit $rc

