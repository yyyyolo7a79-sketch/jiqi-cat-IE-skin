param([ValidateSet('Install','Restore','Language')][string]$Mode='Language')
$ErrorActionPreference='Stop'
Set-StrictMode -Version Latest
function Show-ReloadSteps {
    Write-Host ""
    Write-Host '请先保存所有工作，再重启电脑，让所有应用加载新组件。' -ForegroundColor Cyan
    Write-Host '点击「开始 → 电源 → 重启」。脚本不会自动重启。'
    Write-Host '重启后打开记事本，按 Win + 空格选择小狼毫，输入 jiqi 查看候选栏。'
}
function Set-StarLanguage {
    $dir=(Get-ItemProperty -LiteralPath 'HKCU:\Software\Rime\Weasel' -Name RimeUserDir).RimeUserDir
    if (![IO.Directory]::Exists($dir)) {throw '未找到当前用户的小狼毫目录。'}
    $file=Join-Path $dir 'luna_pinyin.custom.yaml'
    $compiled=Join-Path $dir 'build\luna_pinyin.schema.yaml'
    $patch="# StarCat Weasel 0.18.0 / luna_pinyin`r`npatch:`r`n  `"switches/@2/reset`": 1`r`n"
    $exists=Test-Path -LiteralPath $file
    if ($exists -and (([IO.File]::GetAttributes($file) -band [IO.FileAttributes]::ReparsePoint) -or [IO.File]::ReadAllText($file) -cne $patch)) {
        Write-Warning "已保留你的自定义文件 $file。可在小狼毫按 F4，展开方案选单中的字形选项，选择「简化字」。"
        return
    }
    if ($Mode -eq 'Restore' -and !$exists) {return}
    if ($Mode -eq 'Install' -and $exists) {Write-Host '已保留星眠的默认简体设置。';return}
    Write-Host ''
    Write-Host '朙月拼音 · 当前用户字形设置' -ForegroundColor Cyan
    if ($Mode -eq 'Restore') {
        $choice=Read-Host '是否同时撤销星眠添加的默认简体设置？输入 Y 撤销，直接回车保留'
        if ($choice -ne 'Y') {return}
        $undo=$true
    } else {
        if ($exists) {Write-Host '当前已添加星眠的默认简体设置。'}
        Write-Host '1  默认简体中文（仍可用 F4 手动切换）'
        if ($exists) {Write-Host '2  撤销星眠添加的字形设置'}
        $choice=Read-Host '输入编号并回车，直接回车保持原样。更改后会重新部署小狼毫，输入会短暂停顿'
        $undo=$exists -and $choice -eq '2'
        if (!$undo -and $choice -ne '1') {Write-Host '字形设置未更改。';return}
    }
    if ($undo) {
        if ([IO.File]::ReadAllText($file) -cne $patch) {throw '文件已改变，取消撤销。'}
        [IO.File]::Delete($file)
        Write-Host '已撤销星眠的默认简体设置。'
    } else {
        $schema=[IO.File]::ReadAllText($compiled)
        if ($schema -notmatch '(?m)^switches:\s*\r?\n  - [^\n]*(?:\n    [^\n]*)*\n  - [^\n]*(?:\n    [^\n]*)*\n  - [^\n]*(?:\n    [^\n]*)*?\n    options: \[zh_hant, zh_hans, zh_hant_hk, zh_hant_tw\]') {throw '拼音方案的字形选项顺序不匹配，未写入。'}
        if (!$exists) {
            $data=[Text.Encoding]::UTF8.GetBytes($patch)
            $out=[IO.File]::Open($file,[IO.FileMode]::CreateNew,[IO.FileAccess]::Write,[IO.FileShare]::None)
            try {$out.Write($data,0,$data.Length)} finally {$out.Dispose()}
        }
        Write-Host "默认简体配置已就绪 $file"
    }
    $manual='请右键任务栏小狼毫图标，点「重新部署」，完成后新开记事本输入 jiqi 检查。'
    $principal=[Security.Principal.WindowsPrincipal]::new([Security.Principal.WindowsIdentity]::GetCurrent())
    if ($principal.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)) {Write-Host $manual;return}
    try {
        $homeDir=(Get-ItemProperty -LiteralPath 'HKLM:\Software\WOW6432Node\Rime\Weasel' -Name WeaselRoot).WeaselRoot
        $exe=Join-Path $homeDir 'WeaselDeployer.exe'
        if (![IO.File]::Exists($exe)) {throw '未找到部署程序。'}
        $app=Start-Process -FilePath $exe -ArgumentList '/deploy' -WorkingDirectory $homeDir -PassThru -Wait
        if ($app.ExitCode -ne 0) {throw '部署程序未成功退出。'}
        $result=[IO.File]::ReadAllText($compiled)
        $simplified=$result -match '(?m)^    options: \[zh_hant, zh_hans, zh_hant_hk, zh_hant_tw\]\s+reset: 1\s'
        if ($simplified -eq $undo) {throw '未能确认部署后的字形设置。'}
        Write-Host '已核对部署后的字形设置。新开记事本输入 jiqi 检查。' -ForegroundColor Green
    } catch {Write-Warning "$($_.Exception.Message) $manual"}
}
$rc=0
try {Set-StarLanguage} catch {Write-Warning "字形设置未完成。$($_.Exception.Message)";$rc=1}
if ($Mode -ne 'Language') {Show-ReloadSteps}
exit $rc
