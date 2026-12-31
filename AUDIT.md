# Release review · Windows 1.7.14 and Android 1.2-preview

**Hold public distribution.** This inventory records evidence available at revision f390feabf2da and the local changes. No permission documents for the meshes or branding were present. The project also has no top-level license. Keep these assets private pending documented provenance, redistribution terms and attribution review. Removing the original files alone leaves copies embedded in binaries.

| Material | Evidence and outstanding action |
|---|---|
| Windows/Dual.mesh | Possible source: [PS5 Controller by Taohid Animation](https://sketchfab.com/3d-models/ps5-controller-b7bb9c5102a04cb0b1966c6d02bad7d6), labeled CC BY 4.0. The original GLB and Bake.ps1 are absent and no hash links that model to this mesh. See [third-party notices](THIRD_PARTY_NOTICES.md); attribution is conditional, and public redistribution remains uncleared. |
| Windows/Carbon.mesh | Local `xbox.glb` is SHA-256 `397ef20ae20df679ea6026f25281f2198f7cad20369d995f5beed16ac21722e8` with generator “controller-studio xbox tagger”. No original download URL, creator, license or permission was found. No attribution can be verified. |
| Windows Original.png and PrismPad.ico, Android emblem and logo, iOS icon and logo | No source or grant located. Matching mobile logo hashes prove reuse only. Attribution and redistribution permission remain undocumented. |
| Languages.gz and optional LanguageData | Wikimedia language-data 2.0.4 is GPL-2.0-or-later and CLDR 49.1.0 data is under Unicode License v3. Keep `COPYING`, `Unicode-LICENSE.txt` and the source notices. Unicode publications/specifications have separate restrictions; this bundle contains data, not the CLDR specification. |
| Gradle wrapper 8.9 | Official distribution URL and SHA-256 are pinned. Apache-2.0 and the required distribution NOTICE are included in `Android/gradle/LICENSE` and `Android/gradle/NOTICE`. |

## Physical Xbox verification · Windows 1.7.14

One wireless Xbox controller was tested on XInput slot 1. The nine-screenshot HTML report is a conversation artifact and is intentionally not included in Git. It records the following observed results:

- Initial stick rest was 6.2% left and 2.1% right; after repeated circles it was 1.7% and 1.2%. The repeat used 139 direct readings. Both sticks reached 36/36 circle sectors, with 7.0% and 6.6% radial error.
- Both triggers rested at 0% and reached 100%. A fresh LT-only check reached 100% while RT remained 0%, then both returned to zero.
- Ten timing snapshots measured 91.7–98.5 Hz software polls with 10.15–10.90 ms means. These are successful Windows/XInput reads, not the controller’s hardware report rate or end-to-end latency.
- Reset cleared prior readings. Powering the controller off cleared all four slots; powering it on recovered slot 1 automatically without restarting PrismPad. No confirmed PrismPad defect was found.
- XInput battery calls succeeded but returned type 0 and level 0, so PrismPad correctly displayed battery and charge status as unavailable. Zero is not interpreted as an empty battery.

The isolated quick stick flick was not confirmed. DualSense USB and Bluetooth physical checks remain pending. Movement between software polls cannot be measured, the 4 ms polling request is not a guaranteed cadence, and this single-controller run does not establish hardware tolerances or general reliability.

## Artifact evidence

- The baseline commit had no Git signature. Its unsigned Windows executable had SHA-256 27e91e06821a21049539ea734a904bb69346a591db0030d925d831089088ea55. Treat it as a recovery copy. Its source correspondence was unverified.
- [SHA256SUMS](SHA256SUMS) covers the replacement Windows executable, retained old APK, binary assets, wrapper JAR and Unix launcher. Review manifest changes against a separately trusted revision. An editable manifest cannot authenticate its own publisher.
- Windows 1.7.10 is unsigned. Two independent output directories produced matching bytes. Defender reported no threats in the staged file. Require a trusted signing identity and verification of the final signed bytes before public release.
- Android/PrismPad.apk is historical 1.1. Its signature verified with apksigner, subject Android Debug, certificate SHA-256 4406f5e1d131db5df82dc0518b1c207f67be96dac66eb48419e666111522a51f. No matching private key was supplied. Do not uninstall to bypass a signer mismatch. Plan a supported migration before changing signing identities.
- Two clean local 1.2-preview unsigned release builds matched SHA-256 6eb01687d125dc4b59fec2e19fcf80b781bbd3811825260505097e26ca447f8c. This is a build comparison only. Keep private keys out of Git and CI logs. Verify signer, package ID, version and upgrade behavior before installation. Recompute hashes after signing.
- iPhone remains source only. No physical devices, macOS build, real OBS capture or hosted Actions run were available during the local checks.

## Input boundaries

Only F10 is polled globally for pause while the Windows overlay is open. Keyboard and raw mouse handling require the selected source and an enabled keyboard mode. Game matching checks both window and process. All apps remains explicit and can expose passwords. Consent labels use built-in text even with imported translations. Pause clears displayed state and stops overlay sampling except for F10. Controller testing elsewhere in the app remains independent. The toggle uses polling, so verify the blank overlay before private typing.

Diagnostics are local and can contain device names, capabilities and endpoint status. Do not share them unreviewed. Mapping and RGB reports omit live trigger readings. Android uses the bundled WebView document, no Internet permission, blocked network loads and navigation, restricted file access and a single native controller owner. Switching, disconnecting, backgrounding or losing focus clears input. The OS may still capture screen content during intentional streaming.
