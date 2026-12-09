#!/usr/bin/env bash
# Emulator smoke test: install, grant VPN consent via appops, auto-connect, verify trace through the tunnel, screenshot.
set -x
APK="$1"; PKG=com.rahvpn.app; OUT=smoke; mkdir -p $OUT
TRACE_CMD='printf "GET /cdn-cgi/trace HTTP/1.1\r\nHost: www.cloudflare.com\r\nConnection: close\r\n\r\n" | timeout 20 nc -w 15 www.cloudflare.com 80'
adb install -r "$APK" 2>&1 | tee $OUT/install.txt
adb shell appops set $PKG ACTIVATE_VPN allow
adb shell appops get $PKG ACTIVATE_VPN | tee $OUT/appops.txt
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
if grep -q "warp=on\|warp=plus" $OUT/trace-after.txt; then echo "TUNNEL_VERIFIED (shell traffic through VPN shows warp=on)" | tee -a $OUT/result.txt; else echo "TUNNEL_NOT_VERIFIED" | tee -a $OUT/result.txt; fi
[ "$ok" = 1 ] || exit 1
grep -q "TUNNEL_VERIFIED" $OUT/result.txt || exit 1
