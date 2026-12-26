param([string]$OutDir='build',[switch]$Test,[switch]$LocalLogs,[switch]$Smoke,[switch]$RestartTest)
$ErrorActionPreference='Stop'
Push-Location -LiteralPath $PSScriptRoot
try {
    $fx=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
    $csc=Join-Path $fx 'csc.exe'
    New-Item -ItemType Directory -Path $OutDir -Force | Out-Null
    $dest=(Resolve-Path -LiteralPath $OutDir).Path
    $meta=Join-Path $env:WINDIR 'System32\WinMetadata'
    $rt=(Get-ChildItem "$env:WINDIR\Microsoft.NET\assembly\GAC_MSIL\System.Runtime\*\System.Runtime.dll" | Select-Object -First 1).FullName
    $core=@('/nologo','/optimize+','/codepage:65001','/platform:x64','/r:System.Web.Extensions.dll','Model.cs','Sheet.cs','Hunt.cs')
    $ui=@("/r:$fx\WPF\PresentationFramework.dll","/r:$fx\WPF\PresentationCore.dll","/r:$fx\WPF\WindowsBase.dll",'/r:System.Xaml.dll','/r:System.Windows.Forms.dll','/r:System.Drawing.dll','/r:System.Runtime.WindowsRuntime.dll',"/r:$rt","/r:$meta\Windows.Foundation.winmd","/r:$meta\Windows.Graphics.winmd","/r:$meta\Windows.Media.winmd","/r:$meta\Windows.Globalization.winmd","/r:$meta\Windows.Storage.winmd",'/resource:Overlay.xaml,Overlay.xaml','Bars.cs','App.cs','TargetDisplay.cs','TargetVision.cs')
    $core+=@('Effects.cs','Sessions.cs','RunStats.cs')
    $core+='TargetSignals.cs'
    $http=(Get-ChildItem "$env:WINDIR\Microsoft.NET\assembly\GAC_MSIL\System.Net.Http\*\System.Net.Http.dll" | Select-Object -First 1).FullName
    $core+=@("/r:$http","Updates.cs","UpdateInstaller.cs")
    $ui+='UpdateDisplay.cs'
    if($RestartTest){
        $fixture=New-Item -ItemType Directory -Path (Join-Path $dest ("Restart test "+[guid]::NewGuid().ToString("N")))
        $old=Join-Path $fixture.FullName "Tracker with spaces.exe"
        $new=Join-Path $fixture.FullName "GorgonProdigy.exe"
        $sources=@('/nologo','/optimize+','/codepage:65001','/platform:x64','/r:System.Web.Extensions.dll',"/r:$http",'Updates.cs','UpdateInstaller.cs','RestartTest.cs')
        & $csc "/out:$new" @sources
        if($LASTEXITCODE){throw 'Old fixture compilation failed'}
        Move-Item -LiteralPath $new -Destination $old
        & $csc /define:NEXT_BUILD "/out:$new" @sources
        if($LASTEXITCODE){throw 'New fixture compilation failed'}
        $hash=(Get-FileHash -LiteralPath $new).Hash
        Move-Item -LiteralPath $new -Destination (Join-Path $fixture.FullName 'candidate.bin')
        New-Item -ItemType File -Path (Join-Path $fixture.FullName 'fixture-only') | Out-Null
        & $old
        if($LASTEXITCODE){throw 'Restart fixture failed'}
        $marker=Join-Path $fixture.FullName 'restarted.txt'
        for($i=0;$i -lt 100 -and !(Test-Path -LiteralPath $marker);$i++){Start-Sleep -Milliseconds 100}
        if((Get-Content -Raw -LiteralPath $marker) -ne "$old|1.11.0.0" -or (Get-FileHash -LiteralPath $old).Hash -ne $hash){
            throw 'Restart changed the location or did not launch the correct version'
        }
        if(Get-ChildItem -LiteralPath $fixture.FullName -Filter 'GorgonProdigy-*.bak*'){throw 'Temporary update files remain'}
        Write-Output 'PASS verified upgrade and restart with the same path, filename and no leftover backup'
    }
    $core+=@('/resource:CombatSkills.tsv,CombatSkills.tsv','CombatClock.cs')
    $ui+=@('CombatDisplay.cs','SessionDisplay.cs','RunDisplay.cs')
    $ui+=@('/resource:Effects.tsv,Effects.tsv','EffectReader.cs','BuffDisplay.cs')
    $extra=@()
    if($LocalLogs){$extra+=('--local')}
    if($Test){
        & $csc /target:exe "/out:$dest\Checks.exe" @core Checks.cs
        if($LASTEXITCODE){throw 'Check compilation failed'}
        & "$dest\Checks.exe" $dest @extra
        if($LASTEXITCODE){throw 'Checks failed'}
    }
    & $csc /target:exe /main:GorgonProdigy.Preview "/out:$dest\Preview.exe" @core @ui Preview.cs
    if($LASTEXITCODE){throw 'Preview compilation failed'}
    & "$dest\Preview.exe" $dest @extra
    if($LASTEXITCODE){throw 'Preview failed'}
    if($Smoke) {
        & $csc /target:exe /main:GorgonProdigy.Smoke "/out:$dest\Smoke.exe" @core @ui Smoke.cs
        if($LASTEXITCODE){throw 'Smoke compilation failed'}
        & "$dest\Smoke.exe" $dest
        if($LASTEXITCODE){throw 'Smoke test failed'}
    }
    & $csc /target:winexe "/out:$dest\GorgonProdigy.exe" "/win32icon:$dest\Prodigy.ico" /win32manifest:app.manifest @core @ui
    if($LASTEXITCODE){throw 'Application compilation failed'}
    Write-Output "Built $dest\GorgonProdigy.exe"
} finally {Pop-Location}
