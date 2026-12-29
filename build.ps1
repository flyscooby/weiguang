$ErrorActionPreference = 'Stop'
Push-Location $PSScriptRoot
$log = Join-Path $PSScriptRoot 'build-error.log'
try {
    if (Test-Path -LiteralPath $log) { Remove-Item -LiteralPath $log -Force }
    $compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
    if (-not (Test-Path -LiteralPath $compiler)) { throw '.NET Framework C# compiler was not found.' }
    New-Item -ItemType Directory -Path 'bin' -Force | Out-Null
    $output = & $compiler /nologo /target:winexe /platform:anycpu /optimize+ /win32icon:brightness.ico /reference:System.Windows.Forms.dll /reference:System.Drawing.dll /reference:System.Management.dll /out:bin\Weiguang.exe Brightness.cs ColorControl.cs ComfortWindow.cs Automation.cs Extras.cs 2>&1
    $code = $LASTEXITCODE
    if ($code -ne 0) {
        $output | Out-File -LiteralPath $log -Encoding utf8
        throw "Build failed. Details written to $log"
    }
    Get-ChildItem -LiteralPath $PSScriptRoot -File | Where-Object {$_.Extension -eq '.html' -or $_.Extension -eq '.txt'} | Copy-Item -Destination 'bin' -Force
    Write-Output 'Build succeeded: bin\Weiguang.exe'
} catch {
    if ($_.Exception.Message -notlike 'Build failed.*' -and -not (Test-Path -LiteralPath $log)) {
        ($_ | Out-String) | Out-File -LiteralPath $log -Encoding utf8
    }
    Write-Output $_.Exception.Message
    exit 1
} finally { Pop-Location }
