#requires -Version 5.1
<#
    余烬防线 / Emberline 一键编译脚本
    - 由项目根目录的“一键编译并运行.bat”调用；也可在 PowerShell 中直接运行：
        powershell -NoProfile -ExecutionPolicy Bypass -File tools\BuildAndRun.ps1
    - 默认：构建 Windows 版 -> 更新 zip -> 启动新 exe（若有旧 Emberline.exe 会先关闭）。
    - 仅编译不启动：追加 -NoRun。
    - 指定其他 Unity：追加 -UnityExe "C:\...\Unity.exe"，或先设置环境变量 UNITY_EXE。
#>
[CmdletBinding()]
param(
    [switch]$NoRun,
    [string]$UnityExe = ""
)

$ErrorActionPreference = 'Stop'
$project = Split-Path -Parent $PSScriptRoot
if ([string]::IsNullOrWhiteSpace($project)) { $project = (Get-Location).Path }

$out  = Join-Path $project 'Build\Windows\Emberline.exe'
$log  = Join-Path $project 'Build\build.log'
$zip  = Join-Path $project 'Build\Emberline_Windows_x64.zip'

if ([string]::IsNullOrWhiteSpace($UnityExe)) {
    if (-not [string]::IsNullOrWhiteSpace($env:UNITY_EXE)) {
        $UnityExe = $env:UNITY_EXE
    } else {
        $UnityExe = 'D:\Unity\Editors\6000.3.26f1\Editor\Unity.exe'
    }
}

function Show-BuildFailure([string]$message) {
    Write-Host ''
    Write-Host "[失败] $message" -ForegroundColor Red
    if (Test-Path -LiteralPath $log) {
        Write-Host "日志：$log"
        $matches = Select-String -LiteralPath $log -Pattern 'error CS|No valid Unity Editor license|BUILD_FAILED' -ErrorAction SilentlyContinue | Select-Object -First 20
        foreach ($match in $matches) { Write-Host $match.Line -ForegroundColor Red }
        if (-not $matches) { Write-Host '日志里没有找到 error CS / license / BUILD_FAILED，请查看完整日志。' }
    }
    Write-Host '请把上面的错误行或日志发给我。'
    exit 1
}

try {
    if (-not (Test-Path -LiteralPath $UnityExe -PathType Leaf)) {
        Show-BuildFailure "未找到 Unity 编辑器：$UnityExe`n可设置环境变量 UNITY_EXE，或修改 tools\BuildAndRun.ps1 内的默认路径。"
    }

    # 构建会重建 Build\Windows，运行中的旧 exe 必须先退出。
    $running = @(Get-Process -Name 'Emberline' -ErrorAction SilentlyContinue)
    if ($running.Count -gt 0) {
        Write-Host '[提示] 检测到 Emberline.exe 正在运行，先自动关闭旧进程……'
        foreach ($proc in $running) {
            try { Stop-Process -Id $proc.Id -Force -ErrorAction SilentlyContinue } catch { }
        }
        Start-Sleep -Milliseconds 700
    }

    New-Item -ItemType Directory -Path (Split-Path -Parent $log) -Force | Out-Null

    # 与自动化构建相同的环境清理：避免 Electron/Unity 环境变量干扰。
    Remove-Item Env:ELECTRON_RUN_AS_NODE -ErrorAction SilentlyContinue
    $env:NO_PROXY = '*'
    $env:no_proxy = '*'

    Write-Host '[1/3] 正在用 Unity 批处理编译并打包 Windows 版，请稍候……'
    Write-Host "      工程：$project"
    Write-Host "      Unity：$UnityExe"
    Write-Host "      日志：$log"

    $args = @(
        '-batchmode', '-quit',
        '-projectPath', ('"' + $project + '"'),
        '-executeMethod', 'Emberline.EditorTools.EmberBuild.BuildWindowsBatch',
        '-logFile', ('"' + $log + '"')
    )
    $proc = Start-Process -FilePath $UnityExe -ArgumentList $args -PassThru -WindowStyle Hidden
    if (-not $proc.WaitForExit(300000)) {
        try { $proc.Kill() } catch { }
        Show-BuildFailure 'Unity 编译超过 5 分钟仍未结束，已中止等待。'
    }
    if ($proc.ExitCode -ne 0) {
        Show-BuildFailure "Unity 编译失败，退出码 $($proc.ExitCode)。"
    }
    if (-not (Test-Path -LiteralPath $out -PathType Leaf)) {
        Show-BuildFailure "未找到新生成的 Emberline.exe：$out"
    }
    if (-not (Select-String -LiteralPath $log -SimpleMatch 'EMBERLINE_BUILD_OK' -Quiet)) {
        Show-BuildFailure 'Unity 已退出，但日志中没有 EMBERLINE_BUILD_OK。'
    }

    # 同步更新分发包，避免 zip 还是旧版本。
    Write-Host '[2/3] 编译成功，正在更新可分发 zip……'
    try {
        if (Test-Path -LiteralPath $zip) { Remove-Item -LiteralPath $zip -Force }
        Compress-Archive -Path (Join-Path $project 'Build\Windows\*') -DestinationPath $zip -CompressionLevel Optimal -Force
        Write-Host "      zip：$zip"
    } catch {
        Write-Host ("[警告] zip 更新失败，但 exe 已经构建成功：" + $_.Exception.Message) -ForegroundColor Yellow
    }

    if ($NoRun) {
        Write-Host '[3/3] 已按要求仅编译，不启动游戏。'
        Write-Host ''
        Write-Host "[成功] 已编译：$out" -ForegroundColor Green
        exit 0
    }

    Write-Host '[3/3] 正在启动新版本……'
    Start-Process -FilePath $out -WorkingDirectory (Split-Path -Parent $out)
    Write-Host ''
    Write-Host '[成功] 已编译并启动。以后改完 .cs 重新双击“一键编译并运行.bat”即可。' -ForegroundColor Green
    exit 0
}
catch {
    Show-BuildFailure $_.Exception.Message
}
