# PrismPad

## [Windows](Windows)
[Windows 1.7.1 executable](Windows/PrismPad.exe) for .NET Framework 4.8. Download the raw file and run in a writable folder. Unsigned. Build instructions in Windows/AGENTS.md. The included Dual.mesh is already prepared. Model and artwork redistribution rights have not been verified.

Open Stream, select a game and open the overlay. If upgrading, reselect the PrismPad Inputs window in OBS to pick up its distinct window class. Capture the PrismPad Inputs client area in OBS, with cursor and audio disabled. Use a green chroma key for green backgrounds. F10 pauses. All apps can reveal private typing. Use a specific game when possible. OBS scene collections and personal settings are excluded.

### Windows 1.7.1

Xbox and XInput devices automatically use the Carbon Black Series X model. With one active XInput slot the tester follows it. With several, select XInput 1–4 in the upper left. Offline slots still preview the model. XInput cannot identify the physical controller by slot alone. Lighting and Customize still target DualSense. The 46-part model was converted from the supplied Carbon-R03 study and is an approximation.

Select Languages below the controller list. Search native names, codes and translated names from Unicode CLDR. English and Spanish work offline. For the extended list, keep the optional LanguageData directory beside the executable. See its README and licenses. Native names and aliases are limited to the available data.

For another language, choose Translate. The generated local HTML includes only static UI phrases. Use a compatible browser translator, review the translation, save the TSV and choose Import in PrismPad. Browser translation can send phrases to its provider. Availability varies by language, font and browser. Apply and restart after saving your work. Built-in key legends, device identifiers and OBS window titles stay stable.

## [Android](Android)
[Android 1.1 preview APK](Android/PrismPad.apk). Download the raw APK to Android 6 or newer and open it for personal testing. Signed with the existing debug key. RGB needs Android 12 or newer and a supported light. Opening Input tester pauses Android lighting. Use a current Android System WebView.

## [iPhone](iPhone)
Download the repository ZIP, extract it and open iPhone/PrismPad.swiftpm on a Mac with Xcode. Choose a signing team and a unique bundle identifier, select your connected iPhone with Developer Mode enabled and press Run. Requires iOS 16 or newer. Source only, uncompiled and unsigned.

## Mobile input tester
Choose Auto, Keys + mouse or Controller. Green screen supplies a solid backdrop for capture. Enlarged labels, bounded movement dots, mouse buttons and directional scroll arrows follow foreground events exposed by the OS. Press a controller button to activate detection. Mappings depend on the device and WebView. Mobile previews have no cross-app tracking, desktop OBS link, 3D editor, audio routing, adaptive trigger output or remapping. Mock rendering tests only, no phone hardware tests.
