# PrismPad

**Private development build.** See [builds and tests](BUILD.md), [asset and release audit](AUDIT.md), [third-party notices](THIRD_PARTY_NOTICES.md) and [SHA-256 inventory](SHA256SUMS). Do not redistribute pending rights and signing review.

## [Windows](Windows)
Windows 1.7.16 is a source update. Build from source using BUILD.md. The older executable in this repository does not include these Bluetooth changes.

Open Stream, select a game and open the overlay. If upgrading, reselect the PrismPad Inputs window in OBS to pick up its distinct window class. Capture the PrismPad Inputs client area in OBS, with cursor and audio disabled. Use a green chroma key for green backgrounds. While the overlay is open, F10 toggles a blank display in every mode, including controller only and while another app has focus. Confirm the overlay is blank before typing. All apps can reveal private typing. Selecting Live test or a game revokes remembered access. Use a specific game when possible. OBS scene collections and personal settings are excluded.

Lighting slots use the controller ID and a fixed slot number. Existing English files take precedence, then Spanish, then a single matching custom-language file. Legacy files remain in place. Keep the existing settings files beside the executable when upgrading.

### Controller → Diagnostics

Choose **Analog triggers** under the stick plots for DualSense USB, basic or extended Bluetooth, or a connected XInput slot. Each bar shows the raw 0-255 reading and travel percentage. This measures trigger position, not physical force.

- Release both triggers and select **Test trigger rest**. The two-second mean turns amber if it exceeds that side's visual deadzone (default 5%).
- Press each trigger fully and release it. **Max travel** keeps the highest observed reading. **Reset** clears the session, including stick and timing data, and keeps your display settings.
- The white marker shows the activation threshold (default 50%). The indicator turns active at or above it. The amber zone and activation marker are independent visual references. Neither changes game input, resistance or overlay values. **Back to sticks** returns to the stick plots without clearing measurements.

**Controller power** appears above the timing graph. Switch sources or disconnect to clear the previous reading.

- DualSense USB and validated extended Bluetooth reports carry [charge bands and status](https://github.com/torvalds/linux/blob/master/drivers/hid/hid-playstation.c). A band such as 60–69% is the resolution the controller provides. Diagnostics shows charging, discharging, full or a reported fault. Basic Bluetooth reports leave battery and charge status unavailable.
- PrismPad checks the selected XInput slot every two seconds. [XInput battery information](https://learn.microsoft.com/en-us/windows/win32/api/xinput/ns-xinput-xinput_battery_information) can identify a wired device or an alkaline or NiMH battery with an empty, low, medium or full reading. [Wireless capability](https://learn.microsoft.com/en-us/windows/win32/api/xinput/ns-xinput-xinput_capabilities) can identify a wireless connection when battery data is missing. The exact radio transport, percentage and charging state are unavailable through XInput.

**Input timing** shows the last 128 intervals, newest on the right. The graph scales from zero to the displayed maximum. Frequency in Hz is 1,000 divided by the mean interval in milliseconds. Jitter is the population standard deviation of the intervals. A flat trace means evenly spaced samples. Spikes indicate longer gaps.

- **HID reports** count valid DualSense USB or Bluetooth reports as PrismPad receives them, including unchanged reports between screen updates. Windows scheduling and buffering can affect these intervals.
- **XInput software polls** count successful reads of the selected slot, including unchanged states, device checks and overlay reads. While Diagnostics is visible, a background timer also requests a poll every 4 ms. Windows scheduling and driver latency determine the actual cadence. XInput does not expose the controller’s hardware report rate here.

Select DualSense or a connected XInput slot in the main controller selector. For more than one DualSense, choose the controller under Lighting. Each valid HID report or successful selected-slot poll updates stick ranges, trigger peaks and active tests before display. The plots refresh roughly every 30 ms. A peak can appear in the recorded extremes even if the live marker has returned to rest. Movement entirely between hardware reports or software polls cannot be recovered. Disconnected sources show no marker. Changing sources, leaving Diagnostics or a sampling gap over half a second clears the run.

**DualSense Bluetooth** — Pair a standard DualSense (054C:0CE6) in Windows and select DualSense in PrismPad. Bluetooth / Live input confirms current reports. The 3D tester, overlay, trigger preview and diagnostics share input. The 3D touchpad shows up to two fingers in mint and amber. Touch and battery information require USB or extended Bluetooth reports. If Bluetooth is in basic mode, Apply live sends your selected lighting and can enable extended reports. Select Apply live for lighting. Resistance is optional under Triggers and can be cleared with Restore. Trigger feel and physical color are unverified. The hair trigger preview does not remap games. Controller audio, headset and Windows mic controls require USB.

- The white numbers are device counts. DualSense over USB or Bluetooth uses bytes 0–255 centered at 128 with raw Y increasing down. XInput uses the original signed 16-bit axes centered at zero. Colored percentages and both range rows use right and up as positive, scaling each half-axis separately. The square shows the full possible range, including diagonals outside the reference circle.
- Release both sticks and choose **Test center**. After two seconds, each side shows mean and peak distance from center. An amber exclamation flags a mean above the chosen deadzone. Movement during this test counts toward the result. Repeat at rest before drawing conclusions.
- Choose **Test circle** and slowly sweep both sticks along their outer edges. Each of 36 ten-degree sectors keeps its farthest observed point. Travel below 25% is ignored for this test only. The result is the mean absolute difference between those radii and 100% travel. Both overshoot and undershoot count. A partial turn shows coverage only. Stop freezes the circle results. Starting another circle clears just that test.
- The deadzone is a visual reference and warning threshold. It never changes measured values or game input. Reset clears timing, both stick plots and ranges while keeping the chosen threshold. Measurements remain in memory only.

### Windows 1.7.7

Each active XInput slot gets one Series X model entry. Unused slots stay blank. Choose DualSense for Sony input. XInput identifies slots, so the model may differ from your physical controller. The 147-part textured Xbox mesh comes from the supplied xbox.glb. Choose Customize > Xbox for 11 solid color palettes plus Original and four local design slots. Special edition colors approximate the palette only.

Select Languages below the controller list. Search native names, codes and translated names from Unicode CLDR. English and Spanish work offline. For the extended list, keep the optional LanguageData directory beside the executable. See its README and licenses. Native names and aliases are limited to the available data.

For another language, choose Translate. The generated local HTML includes only static UI phrases. Use a compatible browser translator, review the translation, save the TSV and choose Import in PrismPad. Browser translation can send phrases to its provider. Availability varies by language, font and browser. Apply and restart after saving your work. Built-in key legends, device identifiers and OBS window titles stay stable.

## [Android](Android)
Build 1.2-preview from source for the input fixes. The historical PrismPad.apk is the previous debug-signed 1.1 preview and lacks these fixes. Keep your installed app and data until a matching signer is available. RGB needs Android 12 or newer and a supported light. Opening Input tester pauses Android lighting. Use a current Android System WebView.

## [iPhone](iPhone)
Download the repository ZIP, extract it and open iPhone/PrismPad.swiftpm on a Mac with Xcode. Choose a signing team and a unique bundle identifier, select your connected iPhone with Developer Mode enabled and press Run. Requires iOS 16 or newer. Source only, uncompiled and unsigned.

## Mobile input tester
Choose Auto, Keys + mouse or Controller. Green screen supplies a solid backdrop for capture. Enlarged labels, bounded movement dots, mouse buttons and directional scroll arrows follow foreground events exposed by the OS. Press a controller button to activate detection. Mappings depend on the device and WebView. Mobile previews have no cross-app tracking, desktop OBS link, 3D editor, audio routing, adaptive trigger output or remapping. Mock rendering tests only, no phone hardware tests.
