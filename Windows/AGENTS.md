# PrismPad release checklist

Every feature or fix must include an About.cs history entry. For each new release, increment CurrentVersion, replace the prior first row’s CurrentVersion reference with its literal old version, then prepend a new group using CurrentVersion. Put all changes in that release in the first group. Retain older groups in descending order. Never type NEW markers into entries. AboutPage marks only the first group automatically. Builds before 1.0.0 had no assigned versions.

Update purpose and support notes when capabilities change. Distinguish preview from hardware support. Back up the working build and preserve preferences. Build from this folder in PowerShell.

& C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe /nologo /target:winexe /out:PrismPadNext.exe /win32icon:PrismPad.ico /resource:Original.png,Original.png /resource:PrismPad.ico,PrismPad.ico /codepage:65001 Languages.cs Carbon.cs /resource:Carbon.mesh,Carbon.mesh /resource:Translate.html,Translate.html /resource:Languages.gz,Languages.gz /resource:Phrases.tsv,Phrases.tsv /resource:Unicode-LICENSE.txt,Unicode-LICENSE.txt PrismPad.cs Lighting.cs Branding.cs About.cs Audio.cs Tester.cs Models.cs Stream.cs Diagnostics.cs /resource:Dual.mesh,Dual.mesh /optimize+

Check the staged executable with Defender, replace PrismPad.exe after closing the previous window, and launch PrismPad.exe. Verify the visible version matches the executable, newest entries alone say NEW -, older notes scroll into view and controller tabs still work.





Append UI phrases to Phrases.tsv using a new numeric ID and English and Spanish text. Use Lang.T(id) only for display. Keep identifiers and protocol values stable.
