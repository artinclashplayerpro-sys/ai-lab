# GUI test: launch the real app, click «اتصال» via UI Automation, take screenshots.
$ErrorActionPreference = 'Continue'
Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes, System.Windows.Forms, System.Drawing
New-Item -ItemType Directory shots -Force | Out-Null
$log = 'gui-test.log'
function Log($m) { $l = "[{0:HH:mm:ss}] $m" -f (Get-Date); $l | Tee-Object -Append $log }
function Shot($n) {
  $b = [System.Windows.Forms.Screen]::PrimaryScreen.Bounds
  $bmp = New-Object System.Drawing.Bitmap $b.Width, $b.Height
  $g = [System.Drawing.Graphics]::FromImage($bmp); $g.CopyFromScreen($b.Location, [System.Drawing.Point]::Empty, $b.Size)
  $bmp.Save("shots\$n.png"); $g.Dispose(); $bmp.Dispose(); Log "shot $n ($($b.Width)x$($b.Height))"
}
$AE = [System.Windows.Automation.AutomationElement]
$TS = [System.Windows.Automation.TreeScope]
$True_ = [System.Windows.Automation.Condition]::TrueCondition
function Win($pid_) { $c = New-Object System.Windows.Automation.PropertyCondition($AE::ProcessIdProperty, $pid_); $AE::RootElement.FindAll($TS::Children, $c) }
function Dump($pid_) {
  foreach ($w in (Win $pid_)) {
    Log "WINDOW '$($w.Current.Name)'"
    foreach ($e in $w.FindAll($TS::Descendants, $True_)) {
      $t = $e.Current.ControlType.ProgrammaticName -replace 'ControlType.',''
      if ($e.Current.Name -and $t -in 'Button','Text','Edit','Document','ComboBox','CheckBox') { Log "  [$t] $($e.Current.Name -replace "`r?`n",' | ')" }
      if ($t -in 'Edit','Document') { try { $v = $e.GetCurrentPattern([System.Windows.Automation.ValuePattern]::Pattern).Current.Value; if ($v) { Log "  [$t value] $($v.Substring(0,[Math]::Min(1500,$v.Length)) -replace "`r?`n",' | ')" } } catch {} }
    }
  }
}
function Click($pid_, $name) {
  foreach ($w in (Win $pid_)) {
    foreach ($e in $w.FindAll($TS::Descendants, $True_)) {
      if ($e.Current.ControlType.ProgrammaticName -eq 'ControlType.Button' -and $e.Current.Name -eq $name -and $e.Current.IsEnabled) {
        $e.GetCurrentPattern([System.Windows.Automation.InvokePattern]::Pattern).Invoke(); Log "CLICKED '$name'"; return $true }
    }
  }
  Log "button '$name' not found/enabled"; return $false
}
$p = Start-Process -FilePath .\VPN-Engine-v8.exe -PassThru
Start-Sleep 8; Shot '01-opened'; Dump $p.Id
# close any first-run dialog by accepting it
foreach ($n in 'Yes','تأیید','موافقم','بله','OK') { if (Click $p.Id $n) { Start-Sleep 2 } }
$t0 = Get-Date
Click $p.Id 'اتصال' | Out-Null
Start-Sleep 2; Shot '02-clicked'
$connected = $false
for ($i = 1; $i -le 18; $i++) {
  Start-Sleep 10
  foreach ($n in 'Yes','OK') { $null = Click $p.Id $n }
  $names = foreach ($w in (Win $p.Id)) { foreach ($e in $w.FindAll($TS::Descendants, $True_)) { $e.Current.Name } }
  $badge = $names | Where-Object { $_ -like '●*' } | Select-Object -First 1
  Log "t+$([int]((Get-Date)-$t0).TotalSeconds)s badge='$badge'"
  if ($i % 3 -eq 0) { Shot ("03-progress-{0:d2}" -f $i) }
  if ($badge -like '*متصل*') { $connected = $true; break }
}
Start-Sleep 3; Shot '04-result'; Dump $p.Id
Log "CONNECTED=$connected after $([int]((Get-Date)-$t0).TotalSeconds)s"
if ($connected) {
  $tr = curl.exe -s -m 15 https://www.cloudflare.com/cdn-cgi/trace | Select-String '^(ip|colo|loc|warp)='
  Log "system-wide trace (no proxy): $($tr -join ' ')"
  $tr2 = curl.exe -s -m 15 -x socks5h://127.0.0.1:10801 https://www.cloudflare.com/cdn-cgi/trace | Select-String '^(colo|warp)='
  Log "via socks 10801: $($tr2 -join ' ')"
  Click $p.Id 'سنجش وضعیت' | Out-Null
  Start-Sleep 20; Shot '05-after-test'
  Click $p.Id 'قطع' | Out-Null; Start-Sleep 6; Shot '06-disconnected'
}
Get-ChildItem "$env:LOCALAPPDATA\RahVPN\logs" -ErrorAction SilentlyContinue | ForEach-Object { Copy-Item $_.FullName shots\ }
Stop-Process -Id $p.Id -Force -ErrorAction SilentlyContinue
Get-Process aether, sing-box -ErrorAction SilentlyContinue | Stop-Process -Force
