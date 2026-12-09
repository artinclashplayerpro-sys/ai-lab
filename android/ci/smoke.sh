#!/usr/bin/env bash
# Emulator smoke test: install, grant VPN consent via appops, auto-connect, verify trace through the tunnel, screenshot.
set -x
APK="$1"; PKG=com.rahvpn.app; OUT=smoke; mkdir -p $OUT
# shell (uid 2000) traffic goes through the VPN, unlike the app itself (excluded so aether doesn't loop)
TRACE_CMD='if command -v curl >/dev/null; then curl -s -m 20 http://www.cloudflare.com/cdn-cgi/trace; else (printf "GET /cdn-cgi/trace HTTP/1.1\r\nHost: www.cloudflare.com\r\nConnection: close\r\n\r\n"; sleep 12) | nc www.cloudflare.com 80; fi; echo "rc=$?"'
adb install -r "$APK" 2>&1 | tee $OUT/install.txt
adb shell appops set $PKG ACTIVATE_VPN allow
adb shell appops get $PKG ACTIVATE_VPN | tee $OUT/appops.txt
adb shell "ls /system/bin | grep -E '^(nc|curl|toybox|netcat)\$'; toybox nc --help 2>&1 | head -5" > $OUT/tools.txt 2>&1
adb shell "$TRACE_CMD" > $OUT/trace-before.txt 2>&1
adb logcat -c
adb shell am start -n $PKG/.MainActivity --ez autoconnect true --ei mode 0
sleep 3; adb exec-out screencap -p > $OUT/screen-start.png
ok=0
for i in $(seq 1 45); do
  sleep 2
  if adb logcat -d -s RahVPN:I | grep -q RAH_CONNECTED; then ok=1; break; fi
done
sleep 4
adb exec-out screencap -p > $OUT/screen.png
adb shell dumpsys connectivity | grep -iE "VPN|tun" | head -20 > $OUT/connectivity.txt
for t in 1 2 3; do adb shell "$TRACE_CMD" > $OUT/trace-after.txt 2>&1; grep -q "warp=" $OUT/trace-after.txt && break; sleep 3; done
adb logcat -d > $OUT/logcat.txt
adb logcat -d -s RahVPN:* > $OUT/rahvpn-log.txt
adb shell "run-as $PKG sh -c 'cat files/logs/*.log'" > $OUT/aether-logs.txt 2>&1
echo "connected_in_app=$ok" | tee $OUT/result.txt
grep -E "^(ip|loc|colo|warp)=" $OUT/trace-before.txt | sed 's/^/before: /' | tee -a $OUT/result.txt
grep -E "^(ip|loc|colo|warp)=" $OUT/trace-after.txt | sed 's/^/after: /' | tee -a $OUT/result.txt
# verified = shell (system) traffic exits with the race winner's IP, which differs from the runner's direct IP
WIN_IP=$(grep -o "RAH_CONNECTED .*" $OUT/rahvpn-log.txt | grep -o "ip=[^ ]*" | head -1 | cut -d= -f2)
BEFORE_IP=$(grep "^ip=" $OUT/trace-before.txt | cut -d= -f2 | tr -d '\r')
AFTER_IP=$(grep "^ip=" $OUT/trace-after.txt | cut -d= -f2 | tr -d '\r')
echo "winner_ip=$WIN_IP before_ip=$BEFORE_IP after_ip=$AFTER_IP" | tee -a $OUT/result.txt
if [ -n "$AFTER_IP" ] && [ "$AFTER_IP" = "$WIN_IP" ] && [ "$AFTER_IP" != "$BEFORE_IP" ]; then echo "TUNNEL_VERIFIED (system traffic exits via winner $WIN_IP)" | tee -a $OUT/result.txt; else echo "TUNNEL_NOT_VERIFIED" | tee -a $OUT/result.txt; fi

# --- pass 2 (informational): Psiphon mode (warp-psiphon / psiphon-only) ---
adb shell am start -n $PKG/.MainActivity --ez disconnect true
sleep 6
adb logcat -c
adb shell am start -n $PKG/.MainActivity --ez autoconnect true --ei mode 4
pok=0
for i in $(seq 1 75); do
  sleep 2
  if adb logcat -d -s RahVPN:I | grep -q RAH_CONNECTED; then pok=1; break; fi
done
sleep 4
adb exec-out screencap -p > $OUT/screen-psiphon.png
for t in 1 2 3; do adb shell "$TRACE_CMD" > $OUT/trace-psiphon.txt 2>&1; grep -q "loc=" $OUT/trace-psiphon.txt && break; sleep 3; done
adb logcat -d > $OUT/logcat-psiphon.txt
echo "psiphon_connected_in_app=$pok" | tee -a $OUT/result.txt
grep -E "^(ip|loc|colo|warp)=" $OUT/trace-psiphon.txt | sed 's/^/psiphon-after: /' | tee -a $OUT/result.txt
grep " RahVPN" $OUT/logcat-psiphon.txt | grep -E "RAH_CONNECTED|RAH_VERIFY|✓|✗" | tee -a $OUT/result.txt
P_WIN=$(grep -o "RAH_CONNECTED .*" $OUT/logcat-psiphon.txt | grep -o "ip=[^ ]*" | head -1 | cut -d= -f2)
P_AFTER=$(grep "^ip=" $OUT/trace-psiphon.txt | cut -d= -f2 | tr -d '\r')
if [ -n "$P_AFTER" ] && [ "$P_AFTER" = "$P_WIN" ] && [ "$P_AFTER" != "$BEFORE_IP" ]; then echo "PSIPHON_TUNNEL_VERIFIED ($P_WIN)" | tee -a $OUT/result.txt; else echo "PSIPHON_TUNNEL_NOT_VERIFIED" | tee -a $OUT/result.txt; fi
adb shell am start -n $PKG/.MainActivity --ez disconnect true

[ "$ok" = 1 ] || exit 1
grep -q "TUNNEL_VERIFIED" $OUT/result.txt || exit 1
