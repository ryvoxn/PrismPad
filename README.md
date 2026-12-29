# PrismPad

## [Windows](Windows)
[Windows 1.6.8 executable](Windows/PrismPad.exe) for .NET Framework 4.8. Download the raw file and run in a writable folder. Unsigned. Build instructions in Windows/AGENTS.md. The included Dual.mesh is already prepared. Keep this repository private pending artwork and model redistribution rights.

Open Stream, select a game and open the overlay. Capture the PrismPad Inputs client area in OBS, with cursor and audio disabled. Use a green chroma key for green backgrounds. F10 pauses. All apps can reveal private typing. Use a specific game when possible. OBS scene collections and personal settings are excluded.

## [Android](Android)
[Android 1.1 preview APK](Android/PrismPad.apk). Download the raw APK to Android 6 or newer and open it for personal testing. Signed with the existing debug key. RGB needs Android 12 or newer and a supported light. Opening Input tester pauses Android lighting. Use a current Android System WebView.

## [iPhone](iPhone)
Download the repository ZIP, extract it and open iPhone/PrismPad.swiftpm on a Mac with Xcode. Choose a signing team and a unique bundle identifier, select your connected iPhone with Developer Mode enabled and press Run. Requires iOS 16 or newer. Source only, uncompiled and unsigned.

## Mobile input tester
Choose Auto, Keys + mouse or Controller. Green screen supplies a solid backdrop for capture. Enlarged labels, bounded movement dots, mouse buttons and directional scroll arrows follow foreground events exposed by the OS. Press a controller button to activate detection. Mappings depend on the device and WebView. Mobile previews have no cross-app tracking, desktop OBS link, 3D editor, audio routing, adaptive trigger output or remapping. Mock rendering tests only, no phone hardware tests.
