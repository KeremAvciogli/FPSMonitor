# Release check: installs a setup silently and checks the installed app.
# Usage (from the repo root, with a game open in a window):
#   powershell -ExecutionPolicy Bypass -File tools\release-check.ps1 [-Tag <tag> | -Setup <path>]
#   (none)  checks dist\FPSMonitor-Setup-<csproj version>.exe
#   -Tag    downloads the setup of that tag's GitHub release (drafts too) with gh into dist\<tag>\ and checks it
#   -Setup  checks the given setup file
# Elevates itself once (UAC may ask, depending on its setting), then writes dist\release-check-<version or tag>.txt with Geçti/Kaldı per check;
# its first line is the SHA256 of the tested setup.
# The real settings file is only read (a broken one is tried in a throwaway APPDATA); f) changes three boxes for its
# measurement and restores the file afterwards. Exit code = failed checks.
param([string]$Tag, [string]$Setup)
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot
if ($Tag -and -not $Setup) {
    # Downloaded before elevating, with the user's own gh login; the elevated copy gets -Setup.
    $dl = "$root\dist\$Tag"
    Remove-Item -Recurse -Force $dl -ErrorAction SilentlyContinue
    gh release download $Tag --pattern 'FPSMonitor-Setup-*.exe' --dir $dl
    if ($LASTEXITCODE) { throw "gh release download $Tag failed" }
    $Setup = (Get-Item "$dl\FPSMonitor-Setup-*.exe").FullName
}
if (-not $Setup) {
    $v = ([xml](Get-Content "$root\src\FPSMonitor\FPSMonitor.csproj")).Project.PropertyGroup.Version | Where-Object { $_ } | Select-Object -First 1
    $Setup = "$root\dist\FPSMonitor-Setup-$v.exe"
}
$Setup = [IO.Path]::GetFullPath($Setup)
$version = (Split-Path $Setup -Leaf) -replace '^FPSMonitor-Setup-(.+)\.exe$', '$1'
$report = "$root\dist\release-check-$(if ($Tag) { $Tag } else { $version }).txt"

$identity = [Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()
if (-not $identity.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)) {
    Remove-Item $report -ErrorAction SilentlyContinue
    $arguments = '-NoProfile', '-ExecutionPolicy', 'Bypass', '-File', "`"$PSCommandPath`"", '-Setup', "`"$Setup`""
    if ($Tag) { $arguments += '-Tag', $Tag }
    # Not -Wait: it also waits for the FPSMonitor the check restarts at the end, so it would never return.
    $p = Start-Process powershell.exe -Verb RunAs -PassThru -ArgumentList $arguments
    $p.WaitForExit()
    if (Test-Path $report) { Get-Content $report -Encoding UTF8 | Write-Host } else { Write-Host "Rapor yazılmadı: $report" }
    exit $p.ExitCode
}

$data = "$env:APPDATA\FPSMonitor"
$settings = "$data\settings.json"
$log = "$data\error.log"
$uninstallKey = 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\{A6B019A4-7301-4BBF-B033-7373274DB7B2}_is1'
$dir = $null
$exe = $null
$app = $null
$leftover = $false

$results = New-Object System.Collections.Generic.List[string]
$counts = @{ 'Geçti' = 0; 'Kaldı' = 0; 'Atlandı' = 0 }
# $body returns ($ok, $detail); $ok = $null means skipped. An exception is a failure.
function Check([string]$name, [scriptblock]$body) {
    Write-Host "$name ..."
    try { $ok, $detail = & $body } catch { $ok = $false; $detail = "hata: $($_.Exception.Message)" }
    $label = if ($null -eq $ok) { 'Atlandı' } elseif ($ok) { 'Geçti' } else { 'Kaldı' }
    $counts[$label]++
    $line = '{0,-8} {1,-55} {2}' -f $label, $name, $detail
    $results.Add($line)
    Write-Host $line
}

# Started directly (no shell) so an environment variable can be given; this script is already elevated.
function Start-App([string]$arguments, [string]$appData) {
    $si = New-Object Diagnostics.ProcessStartInfo $script:exe, $arguments
    $si.UseShellExecute = $false
    if ($appData) { $si.EnvironmentVariables['APPDATA'] = $appData }
    [Diagnostics.Process]::Start($si)
}

function PresentMons { @(Get-Process PresentMon -ErrorAction SilentlyContinue | Where-Object { $_.Path -like "$script:dir\*" }) }

# Names of running ETW sessions that start with FPSMonitor.
function Sessions {
    $ErrorActionPreference = 'Continue'
    @(logman query -ets | Where-Object { $_ -match '^FPSMonitor\S*' } | ForEach-Object { ($_ -split '\s+')[0] })
}

function WaitFor([scriptblock]$condition, [double]$seconds) {
    $clock = [Diagnostics.Stopwatch]::StartNew()
    while ($clock.Elapsed.TotalSeconds -lt $seconds) {
        if (& $condition) { return $true }
        Start-Sleep -Milliseconds 100
    }
    [bool](& $condition)
}

function Hash([string]$path) { if (Test-Path $path) { (Get-FileHash $path).Hash } }

# For f): is the app's overlay window shown, wholly on one screen, and which process owns the foreground window.
Add-Type @'
using System;
using System.Runtime.InteropServices;
public static class ReleaseCheckWin {
    [StructLayout(LayoutKind.Sequential)] struct RECT { public int Left, Top, Right, Bottom; }
    [StructLayout(LayoutKind.Sequential)] struct MONITORINFO { public int cbSize; public RECT Monitor, Work; public int Flags; }
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr FindWindowEx(IntPtr parent, IntPtr after, string cls, string title);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h, out RECT r);
    [DllImport("user32.dll")] static extern IntPtr MonitorFromWindow(IntPtr h, uint flags);
    [DllImport("user32.dll")] static extern bool GetMonitorInfo(IntPtr m, ref MONITORINFO i);
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern IntPtr SetThreadDpiAwarenessContext(IntPtr context);

    public static bool OverlayShown(int pid) {
        SetThreadDpiAwarenessContext(new IntPtr(-4)); // per-monitor v2: window and screen in the same physical pixels
        for (IntPtr h = IntPtr.Zero; (h = FindWindowEx(IntPtr.Zero, h, null, "FPSMonitor Overlay")) != IntPtr.Zero; ) {
            uint owner;
            GetWindowThreadProcessId(h, out owner);
            if (owner != pid) continue;
            RECT r;
            MONITORINFO m = new MONITORINFO();
            m.cbSize = Marshal.SizeOf(m);
            IntPtr mon = MonitorFromWindow(h, 0); // 0 = null when the window is on no screen
            return IsWindowVisible(h) && GetWindowRect(h, out r) && r.Right > r.Left && r.Bottom > r.Top
                && mon != IntPtr.Zero && GetMonitorInfo(mon, ref m)
                && r.Left >= m.Monitor.Left && r.Top >= m.Monitor.Top && r.Right <= m.Monitor.Right && r.Bottom <= m.Monitor.Bottom;
        }
        return false;
    }

    public static int ForegroundPid() {
        uint pid;
        GetWindowThreadProcessId(GetForegroundWindow(), out pid);
        return (int)pid;
    }
}
'@

function NewLogText([long]$from) {
    if (-not (Test-Path $log)) { return '' }
    $bytes = [IO.File]::ReadAllBytes($log)
    if ($bytes.Length -lt $from) { $from = 0 } # the log was cleared when it grew past 1 MB
    [Text.Encoding]::UTF8.GetString($bytes, $from, $bytes.Length - $from)
}

$wasRunning = @(Get-Process FPSMonitor -ErrorAction SilentlyContinue).Count -gt 0
if ($wasRunning) { Get-Process FPSMonitor | Stop-Process -Force; Start-Sleep 1 } # the installer cannot replace a running exe

$settingsBefore = Hash $settings
Check 'a1) Sessiz kurulum, kurulu exe sürümü' {
    if (-not (Test-Path $setup)) { return $false, "setup yok: $setup" }
    $p = Start-Process $setup -ArgumentList '/VERYSILENT', '/SUPPRESSMSGBOXES', '/NORESTART' -Wait -PassThru
    if ($p.ExitCode) { return $false, "setup çıkış kodu $($p.ExitCode)" }
    $script:dir = (Get-ItemProperty $uninstallKey).InstallLocation.TrimEnd('\')
    $script:exe = "$script:dir\FPSMonitor.exe"
    $v = ([version](Get-Item $script:exe).VersionInfo.FileVersion).ToString(3)
    return ($v -eq $version), "$script:exe sürüm $v (beklenen $version)"
}
Check 'a2) Ayar dosyası korundu' {
    if (-not $settingsBefore) { return $null, "ayar dosyası yok: $settings" }
    return ((Hash $settings) -eq $settingsBefore), 'kurulumdan önce ve sonra SHA256 aynı mı'
}

Check 'b) Kurulu exe ile --selftest' {
    $p = Start-App '--selftest'
    $p.WaitForExit()
    $summary = (Get-Content "$data\selftest.txt" -Encoding UTF8 | Select-String '^Sonuç').Line
    return ($p.ExitCode -eq 0), "$($p.ExitCode) kaldı; $summary"
}

Check 'c1) Zorla öldürünce PresentMon 2 sn içinde kapanıyor' {
    $script:app = Start-App '--tray'
    if (-not (WaitFor { (PresentMons).Count -gt 0 } 15)) { return $false, 'PresentMon 15 sn içinde başlamadı' }
    Start-Sleep 2
    $ids = (PresentMons).Id
    Stop-Process -Id $script:app.Id -Force
    $clock = [Diagnostics.Stopwatch]::StartNew()
    $gone = WaitFor { -not (Get-Process -Id $ids -ErrorAction SilentlyContinue) } 2
    $script:leftover = (Sessions) -contains 'FPSMonitor'
    $detail = if ($gone) { 'PresentMon {0:0.0} sn içinde kapandı' -f $clock.Elapsed.TotalSeconds } else { 'PresentMon 2 sn sonra hâlâ açık' }
    return $gone, $detail
}
Check 'c2) Yeniden açınca kalıntı oturum temizlenip PresentMon başlıyor' {
    $logBefore = if (Test-Path $log) { (Get-Item $log).Length } else { 0 }
    $script:app = Start-App '--tray'
    $was = if ($script:leftover) { 'vardı' } else { 'yoktu' }
    if (-not (WaitFor { (PresentMons).Count -gt 0 } 15)) { return $false, "PresentMon 15 sn içinde başlamadı (kalıntı oturum $was)" }
    Start-Sleep 5
    $alive = (PresentMons).Count -gt 0
    $session = (Sessions) -contains 'FPSMonitor'
    $errors = (NewLogText $logBefore) -match 'ETW|PresentMon exited'
    return ($alive -and $session -and -not $errors),
        "kalıntı oturum $was; 5 sn sonra PresentMon açık: $alive, FPSMonitor oturumu: $session, hata kaydında ETW hatası: $errors"
}
Check 'c3) Normal kapanınca FPSMonitor ETW oturumu kalmıyor' {
    (Start-App '--quit').WaitForExit()
    if (-not $script:app.WaitForExit(15000)) { return $false, 'uygulama 15 sn içinde kapanmadı' }
    $pmGone = WaitFor { (PresentMons).Count -eq 0 } 2
    $left = Sessions
    $detail = if ($left.Count) { "kalan oturum: $($left -join ', ')" } else { 'oturum yok' }
    return ($left.Count -eq 0 -and $pmGone), "$detail; PresentMon kapandı: $pmGone"
}

Check 'd) Otomatik başlatma görevi, UAC sormadan' {
    $t = Get-ScheduledTask -TaskPath '\' -TaskName FPSMonitor -ErrorAction SilentlyContinue
    if (-not $t) { return $false, 'görev yok ("Windows ile başlat" kapalı mı?)' }
    $a = $t.Actions[0]
    $logon = $t.Triggers[0].CimClass.CimClassName -eq 'MSFT_TaskLogonTrigger'
    $runKeys = @('HKCU:\Software\Microsoft\Windows\CurrentVersion\Run', 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Run' |
        ForEach-Object { (Get-ItemProperty $_).PSObject.Properties | Where-Object { "$($_.Value)" -like '*FPSMonitor*' } })
    $ok = $t.Principal.RunLevel -eq 'Highest' -and $a.Execute -eq $script:exe -and $a.Arguments -eq '--tray' -and $logon -and $runKeys.Count -eq 0
    return $ok, "oturum açılışında, en yüksek yetki: $($t.Principal.RunLevel), komut: $($a.Execute) $($a.Arguments), Run anahtarında kayıt: $($runKeys.Count)"
}

Check 'e) Bozuk ayar dosyası (geçici APPDATA)' {
    $tmp = Join-Path $env:TEMP "fpsmonitor-check-$PID"
    New-Item -ItemType Directory "$tmp\FPSMonitor" -Force | Out-Null
    Set-Content "$tmp\FPSMonitor\settings.json" '{ "FontSize": 20, ' -Encoding ASCII
    $real = Hash $settings
    $p = Start-App '--tray' $tmp
    Start-Sleep 6
    $alive = -not $p.HasExited
    $bak = Test-Path "$tmp\FPSMonitor\settings.json.bak"
    $crash = (Test-Path "$tmp\FPSMonitor\error.log") -and (Select-String -Path "$tmp\FPSMonitor\error.log" -Pattern ' (crash|UI|task) \|' -Quiet)
    (Start-App '--quit').WaitForExit()
    $closed = $p.WaitForExit(15000)
    $untouched = (Hash $settings) -eq $real
    Remove-Item -Recurse -Force $tmp
    return ($alive -and $bak -and -not $crash -and $closed -and $untouched),
        "6 sn sonra açık: $alive, .bak oluştu: $bak, hata kaydında çökme: $crash, kapandı: $closed, gerçek ayarlar aynı: $untouched"
}

Write-Host 'f) Oyunu pencereli olarak öne getirin (en fazla 2 dk bekler; oyun 3 sn kesintisiz önde kalınca 60 sn ölçer).' -ForegroundColor Yellow
# Measured while the installed app runs, so its overlay is in the screenshot; the probe uses its own ETW session.
# For the screenshot the overlay shows GPU power, 1% low and warning colors: the settings file is copied first
# and put back byte for byte once the app has closed (removed if there was none).
# Started with --tray so the settings window cannot cover the game. The probe measures once the game has been in front
# for 3 s without a break. Once a second this records whether the overlay is shown and which process is in front:
# over the 60 s measurement the game must be in front at least 95 % of the time, and the overlay shown at least 95 %
# of the time the game is in front (a one-second blip such as the task switcher does not fail it).
Check 'f) Uygulama açıkken --fpsprobe 60: "--" oranı %0, overlay oyunun önünde' {
    $shot = "$root\dist\fpsprobe-$version.png"
    Remove-Item "$data\fpsprobe.txt", "$data\fpsprobe.png", $shot -ErrorAction SilentlyContinue
    $backup = "$settings.release-check"
    $had = Test-Path $settings
    if ($had) { Copy-Item $settings $backup -Force }
    try {
        $s = if ($had) { Get-Content $settings -Raw -Encoding UTF8 | ConvertFrom-Json } else { New-Object PSObject }
        foreach ($box in 'GpuPower', 'OnePercentLow', 'WarningColors') { $s | Add-Member -NotePropertyName $box -NotePropertyValue $true -Force }
        New-Item -ItemType Directory $data -Force | Out-Null
        $s | ConvertTo-Json -Depth 10 | Set-Content $settings -Encoding UTF8

        $script:app = Start-App '--tray'
        if (-not (WaitFor { (PresentMons).Count -gt 0 } 15)) { return $false, 'uygulamanın PresentMon''u 15 sn içinde başlamadı' }
        $appPm = (PresentMons).Id
        $p = Start-App '--fpsprobe 60'
        $clock = [Diagnostics.Stopwatch]::StartNew()
        $seen = New-Object System.Collections.Generic.List[object]
        while (-not $p.WaitForExit(1000)) {
            if ($clock.Elapsed.TotalMinutes -ge 4) { $p.Kill(); return $false, '4 dk içinde bitmedi' }
            $front = [ReleaseCheckWin]::ForegroundPid()
            $seen.Add([pscustomobject]@{ T = $clock.Elapsed.TotalSeconds; Overlay = [ReleaseCheckWin]::OverlayShown($script:app.Id)
                Pid = $front; Name = (Get-Process -Id $front -ErrorAction SilentlyContinue).ProcessName })
        }
        # The measurement is the probe's last 60 s; 2 s off each end for the game wait before it and the report after it.
        $end = $clock.Elapsed.TotalSeconds
        $measured = @($seen | Where-Object { $_.T -ge $end - 58 -and $_.T -le $end - 2 })
        # Every PresentMon of the app still runs and its session is still there.
        $kept = @(Get-Process -Id $appPm -ErrorAction SilentlyContinue).Count -eq @($appPm).Count -and ((Sessions) -contains 'FPSMonitor')
        (Start-App '--quit').WaitForExit()
        $closed = $script:app.WaitForExit(15000)
    }
    finally {
        # An early return leaves the app open: close it first so it cannot save over the restored file.
        if ($script:app -and -not $script:app.HasExited) { (Start-App '--quit').WaitForExit(); $script:app.WaitForExit(15000) | Out-Null }
        if ($had) { Move-Item $backup $settings -Force } else { Remove-Item $settings -ErrorAction SilentlyContinue }
    }
    if (Test-Path "$data\fpsprobe.png") { Copy-Item "$data\fpsprobe.png" $shot }
    $lines = Get-Content "$data\fpsprobe.txt" -Encoding UTF8 | Select-Object -Skip 1 | Where-Object { $_ -notmatch '^Ekran görüntüsü' }
    $shotText = if (Test-Path $shot) { $shot } else { 'alınmadı' }
    $gamePid = if (($lines -join "`n") -match 'Süreç: .+ \(pid (\d+)\)') { [int]$Matches[1] }
    $inFront = @($measured | Where-Object { $gamePid -and $_.Pid -eq $gamePid })
    $shown = @($inFront | Where-Object { $_.Overlay }).Count
    $gameInFront = $measured.Count -gt 0 -and $inFront.Count -ge 0.95 * $measured.Count
    $overlay = $inFront.Count -gt 0 -and $shown -ge 0.95 * $inFront.Count
    # Seconds per foreground process (one sample a second), most first.
    $fronts = @($measured | Group-Object { if ($_.Name) { $_.Name } else { "pid $($_.Pid)" } } | Sort-Object Count -Descending |
        ForEach-Object { "$($_.Name) $($_.Count) sn" })
    $frontText = if ($fronts.Count) { $fronts -join ', ' } else { 'ölçülmedi' }
    return ($p.ExitCode -eq 0 -and $kept -and $closed -and $overlay -and $gameInFront),
        ("$($lines -join '; '); overlay görünür: $(if ($overlay) { 'evet' } else { 'hayır' }) (oyun öndeyken $shown/$($inFront.Count) sn); " +
         "öndeki süreç: $frontText; uygulamanın PresentMon'u ve oturumu yerinde: $kept; ekran görüntüsü: $shotText")
}

if ($wasRunning) { Start-App '--tray' | Out-Null }

$from = if ($Tag) { "  ($Tag release'inden indirildi)" }
$head = "SHA256 $(Hash $setup)  $setup$from",
        "FPSMonitor $version yayın kontrolü  $(Get-Date -Format 'yyyy-MM-dd HH:mm:ss')", ''
$tail = '', "Sonuç: $($counts['Geçti']) geçti, $($counts['Kaldı']) kaldı, $($counts['Atlandı']) atlandı"
$head + $results + $tail | Set-Content $report -Encoding UTF8
Write-Host "Rapor: $report"
Start-Sleep 3
exit $counts['Kaldı']
