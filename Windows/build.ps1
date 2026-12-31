param([switch]$Test, [string]$OutDir = "$PSScriptRoot/build")
$ErrorActionPreference='Stop'
Push-Location $PSScriptRoot
try {
    $sdk='8.0.416'
    $installed=dotnet --list-sdks | Where-Object { $_.StartsWith("$sdk [") } | Select-Object -First 1
    if (!$installed) {throw "Install x64 .NET SDK $sdk"}
    $sdkRoot=$installed.Substring($sdk.Length+2).TrimEnd(']')
    $compiler=Join-Path $sdkRoot "$sdk/Roslyn/bincore/csc.dll"
    $refs=Join-Path ${env:ProgramFiles(x86)} 'Reference Assemblies/Microsoft/Framework/.NETFramework/v4.8'
    if (!(Test-Path $compiler)) {throw "Install x64 .NET SDK $sdk"}
    $dest=(New-Item -ItemType Directory -Force -Path $OutDir).FullName
    $options=@('/nologo','/noconfig','/nostdlib+','/deterministic+','/optimize+','/codepage:65001','/win32icon:PrismPad.ico')
    foreach($dll in 'mscorlib','System','System.Core','System.Windows.Forms','System.Drawing'){
        $options+="/reference:$refs/$dll.dll"
    }
    foreach($asset in 'Original.png','PrismPad.ico','Dual.mesh','Carbon.mesh','Translate.html','Languages.gz','Phrases.tsv','Unicode-LICENSE.txt'){
        $inputPath=$asset
        if($asset -match '\.(tsv|txt|html)$'){
            $inputPath=Join-Path $dest $asset
            [IO.File]::WriteAllText($inputPath,[IO.File]::ReadAllText("$PSScriptRoot/$asset").Replace("`r`n","`n"))
        }
        $options+="/resource:$inputPath,$asset"
    }
    $sources='PrismPad.cs','Lighting.cs','Branding.cs','About.cs','Audio.cs','Tester.cs','Models.cs','Stream.cs','Languages.cs','Carbon.cs','Diagnostics.cs'
    $exe="$dest/PrismPad.exe"
    dotnet $compiler @options /target:winexe "/out:$exe" @sources
    if ($LASTEXITCODE) {throw 'Windows compilation failed'}
    Get-FileHash $exe | Format-List Hash
    if($Test){
        dotnet $compiler @options /target:exe /main:Regression "/out:$dest/Regression.exe" @sources ../tests/Regression.cs
        if ($LASTEXITCODE) {throw 'Test compilation failed'}
        & "$dest/Regression.exe"
        if ($LASTEXITCODE) {throw 'Regression failed'}
        function Assert-ExitCode($flag,$expected){
            $p=Start-Process $exe -ArgumentList $flag -WindowStyle Hidden -PassThru
            if(!$p.WaitForExit(30000)){ $p.Kill(); throw "$flag timed out" }
            if($p.ExitCode -ne $expected){throw "$flag returned $($p.ExitCode), expected $expected"}
            Write-Host "$flag passed ($expected)"
        }
        Assert-ExitCode --invalid 2
        Assert-ExitCode --devices 0
        $profile="$dest/Test-Light-10000000000000000000000000000001-saved.txt"
        $locked=[IO.File]::Open($profile,'Open','Read','None')
        try {Assert-ExitCode --rgb-preview 1} finally {$locked.Dispose()}
        $lock=[IO.File]::Open("$dest/mapping-test.txt",'OpenOrCreate','ReadWrite','None')
        try {Assert-ExitCode --check 1} finally {$lock.Dispose()}
        Assert-ExitCode --check 0
        Assert-ExitCode --rgb-preview 0
    }
} finally { Pop-Location }
