# Third-party asset notices

This file records the provenance and license status of assets shipped or referenced by PrismPad. It does not grant rights beyond the terms of the original licensors. Assets marked **unconfirmed** remain blocked from public redistribution until their source chain is proved.

## Windows/Dual.mesh — unconfirmed source

The repository audit identifies the missing source file as `ps5.controller.glb`. A plausible source is [PS5 Controller by Taohid Animation on Sketchfab](https://sketchfab.com/3d-models/ps5-controller-b7bb9c5102a04cb0b1966c6d02bad7d6), which the page labels **Creative Commons Attribution (CC BY 4.0)**. The license is [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/).

The original GLB and bake script are not in this checkout, and no hash or download record proves that this Sketchfab model produced `Windows/Dual.mesh`. Treat this as a lead, not as a license clearance. If confirmed, retain this attribution with the redistributed product:

> “PS5 Controller” by Taohid Animation, adapted for PrismPad from the Sketchfab model under CC BY 4.0: https://sketchfab.com/3d-models/ps5-controller-b7bb9c5102a04cb0b1966c6d02bad7d6

The controller design and marks remain third-party intellectual property; CC BY on a model does not establish rights to Sony trademarks or product trade dress.

## Windows/Carbon.mesh — source and license missing

`Windows/Carbon.mesh` was generated from a local `xbox.glb` whose embedded glTF generator is `controller-studio xbox tagger` and whose recorded SHA-256 is `397ef20ae20df679ea6026f25281f2198f7cad20369d995f5beed16ac21722e8`. No creator, download URL, license metadata, or permission document is embedded in the file or present in the repository. No attribution can be added responsibly until the original source is identified.

## PrismPad artwork — source and license missing

The following files have no source, copyright, or permission record in the repository:

- `Windows/Original.png`
- `Windows/PrismPad.ico`
- `Android/app/src/main/res/drawable-nodpi/emblem.png`
- `Android/app/src/main/res/drawable-nodpi/logo.png`
- `iPhone/PrismPad.swiftpm/Assets.xcassets/Logo.imageset/Logo.png`
- `iPhone/PrismPad.swiftpm/Assets.xcassets/AppIcon.appiconset/Icon.png`

The matching Android/iPhone logo hash shows reuse, not ownership or permission. These assets remain un-cleared; no third-party attribution is currently supportable.

## ModelCoverage reference scans — not shipped assets

The GameSir G7 Pro and Xbox wireless-controller URLs in `Windows/ModelCoverage.md` are research references only. No downloaded scan or mesh from those pages is part of the repository, so PrismPad does not rely on their licenses for the shipped build. They must not be treated as permission for `Carbon.mesh`, `Dual.mesh`, or any other embedded asset.

## Wikimedia language-data 2.0.4 — confirmed

The optional `Windows/LanguageData/language-data.json` and related catalog identify [Wikimedia language-data 2.0.4](https://github.com/wikimedia/language-data) under **GPL-2.0-or-later**, as recorded by the upstream [package metadata](https://github.com/wikimedia/language-data/blob/master/package.json). Keep `Windows/LanguageData/COPYING` and the source notice in `Windows/LanguageData/README.md` with any redistribution. GPL obligations apply to the covered data/catalog; the application can also run without this optional directory.

## Unicode CLDR 49.1.0 — confirmed for data, restricted for publications

The optional aliases in `Windows/LanguageData/additional.tsv` identify [Unicode CLDR 49.1.0](https://cldr.unicode.org/index/downloads). Unicode states that data files and software are under the permissive **Unicode License v3**, provided the copyright/permission notice is retained; `Windows/LanguageData/Unicode-LICENSE.txt` is that notice. Unicode’s standards, specifications and publications have separate public-distribution restrictions; PrismPad must not treat those broader materials as equivalent to the data-file permission. The current bundle contains data, not the CLDR specification.

## Gradle 8.9 wrapper — confirmed

`Android/gradle/wrapper/gradle-wrapper.jar` and the wrapper scripts select the official [Gradle 8.9 distribution](https://services.gradle.org/distributions/gradle-8.9-bin.zip), pinned by SHA-256 in `Android/gradle/wrapper/gradle-wrapper.properties`. Gradle’s build tool is under the **Apache License 2.0**; retain `Android/gradle/LICENSE` and `Android/gradle/NOTICE`. The NOTICE also identifies bundled Apache Software Foundation, Groovy, SLF4J, JUnit, JCIFS and HttpClient components; their notices are covered by the included Gradle license file.
