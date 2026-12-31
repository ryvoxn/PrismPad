# Build and verification

Run checks from the repository root. CI uses read-only permissions, pinned action revisions, no signing secrets and no publishing steps. It compares clean builds and verifies the checked-in Windows binary and asset inventory.

## Windows

Use PowerShell 7, x64 .NET SDK 8.0.416 and the .NET Framework 4.8 targeting pack on Windows. Run in an interactive desktop session. The compiler uses the resources in [the project checklist](Windows/AGENTS.md), deterministic output and normalized embedded text. The prepared meshes and language archive are build inputs. Recreating them from upstream materials is outside this build.

~~~powershell
./Windows/build.ps1 -Test
./Windows/build.ps1 -OutDir "$pwd/Windows/build/repeat"
Get-FileHash Windows/PrismPad.exe,Windows/build/PrismPad.exe,Windows/build/repeat/PrismPad.exe
~~~

All three hashes should agree for this revision. Tests use the build folder for simulated profiles and reports. Keep real preferences outside it. Back up the working program and settings, scan the staged EXE with Defender and follow the Windows checklist before replacement. The legacy compiler command produces a different binary.

Diagnostics accept one option. Exit 0 indicates success, 1 a failed check, timeout or runtime error, 2 invalid arguments and 3 no applicable audio hardware. Use Start-Process with -Wait -PassThru and check ExitCode. Reports may be stale if a write fails.

| Option | Coverage |
|---|---|
| --check | Mapping boundaries and hysteresis |
| --rgb-preview | Simulated lighting profiles, effects and trigger report layout |
| --devices | Initial, manual and periodic scans, bindings and simulated controller tabs. An empty successful scan is valid. |
| --audio-check | USB jack and endpoint readiness. Run separately on supported hardware. |

## Android

Set JAVA_HOME to JDK 17 and ANDROID_HOME to the SDK with platform 35 and build-tools 35.0.0. Gradle 8.9 and Android Gradle Plugin 8.7.3 are pinned. The first run needs dependency downloads. Use Node 22 or later for the WebView test.

~~~powershell
node tests/webview.cjs
javac --release 17 -d build Android/app/src/main/java/app/prismpad/mobile/PadState.java tests/PadStateTest.java
java -cp build app.prismpad.mobile.PadStateTest
Set-Location Android
./gradlew.bat --no-daemon clean assembleRelease lintRelease
Get-FileHash app/build/outputs/apk/release/app-release-unsigned.apk
./gradlew.bat --offline --no-daemon clean assembleRelease
Get-FileHash app/build/outputs/apk/release/app-release-unsigned.apk
~~~

On Linux run sh gradlew in Android. Compare hashes on the same toolchain. CI runs sha256sum -c SHA256SUMS from the root on Linux. The unsigned build is for verification. The old debug APK is separate. See [release review](AUDIT.md) for signing and the remaining hardware checks.

The Windows regression runner also checks native input precision, USB and Bluetooth packet validation, freshness, transport isolation, independent axes and slots, timed center measurements, angular coverage and radial error, test controls, disconnects and visual-only deadzone changes.

## Manual checks before release

Bluetooth fixtures cover 10-byte and Windows-padded 78-byte basic 0x01 reports (axes at bytes 1–4), and 78-byte extended 0x31 reports (axes at bytes 2–5). Extended input requires a little-endian CRC32 over 0xA1 followed by the first 74 bytes. Lighting output uses 0xA2. See [SDL’s DualSense reader](https://github.com/libsdl-org/SDL/blob/main/src/joystick/hidapi/SDL_hidapi_ps5.c) and [the Linux PlayStation HID driver](https://github.com/torvalds/linux/blob/master/drivers/hid/hid-playstation.c). Test vectors use independently computed checksums.

On USB DualSense, Bluetooth DualSense and each available XInput slot, verify Diagnostics against a known input monitor. Check neutral, cardinal and diagonal travel, run the two-second hands-off test, then sweep each rim slowly. Verify incomplete coverage, repeat and reset. Switch sources mid-test and disconnect the active device. Confirm the model and overlay still follow USB and XInput. For Bluetooth, check the source label, compare raw counts with an independent HID capture, disconnect while testing, then reconnect and switch to USB. Confirm the Bluetooth Diagnostics reader closes when leaving the tab.

While Diagnostics is visible, flick each stick in both directions and tap both triggers. Compare recorded ranges and peaks with the acquired samples after release and across delayed redraws. Check reset, disconnect and source isolation. Verify background polling stops when hidden or minimized.

On each source, compare both analog triggers with an independent monitor at rest, half travel and full travel. Include both Bluetooth packet formats. Test rest, adjust each visual deadzone and activation threshold separately, then verify peaks, reset, source changes and unchanged game and overlay input.

Check the power row while charging, unplugging and reconnecting. Compare USB and extended Bluetooth charge bands with the raw status byte. Basic Bluetooth must show unavailable. Check wired and wireless XInput slots against Windows, including unavailable battery data and slot changes.

Compare USB and Bluetooth report timing with a timestamped HID capture. Check the live graph, frequency, mean, range and jitter. Verify XInput identifies software polls even with unchanged sticks. Reset, switch slots and disconnect to check that old intervals disappear.

Test F10 while a game has focus in each layout, hold it through a focus change, then release and press again. Verify the paused OBS client stays blank. Use dummy input to test revocation, live mode changes and remembered access. Exercise all four existing slots across languages. On Android alternate two controllers while holding buttons, disconnect the active pad, then switch apps and resume. Check for neutral inputs until new activity. Confirm lighting stops on entering the tester. Test iPhone on macOS separately.
