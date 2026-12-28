param([string]$OutDir='build',[switch]$Test,[switch]$LocalLogs,[switch]$Smoke,[switch]$RestartTest,[switch]$Preview,[switch]$TestsOnly)
$ErrorActionPreference='Stop'
Push-Location -LiteralPath $PSScriptRoot
try {
    $fx=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
    $csc=Join-Path $fx 'csc.exe'
    foreach($component in @($csc,"$fx\csc.rsp","$csc.config")){
        $signature=Get-AuthenticodeSignature -LiteralPath $component
        if($signature.Status -ne 'Valid' -or $signature.SignerCertificate.Subject -notmatch '(^|, )O=Microsoft Corporation(,|$)'){
            throw "Cannot verify Microsoft compiler input $component"
        }
    }
    if(Get-ChildItem -LiteralPath $PSScriptRoot -File | Where-Object {$_.Extension -in '.dll','.rsp','.winmd'}){
        throw 'Build in a clean source directory without loose compiler references.'
    }
    New-Item -ItemType Directory -Path $OutDir -Force | Out-Null
    $dest=(Resolve-Path -LiteralPath $OutDir).Path
    $meta=Join-Path $env:WINDIR 'System32\WinMetadata'
    $rt=(Get-ChildItem "$env:WINDIR\Microsoft.NET\assembly\GAC_MSIL\System.Runtime\*\System.Runtime.dll" | Select-Object -First 1).FullName
    $core=@('/nologo','/optimize+','/codepage:65001','/platform:x64','/r:System.Web.Extensions.dll','Model.cs','Progress.cs','Sheet.cs','Hunt.cs')
    $ui=@("/r:$fx\WPF\PresentationFramework.dll","/r:$fx\WPF\PresentationCore.dll","/r:$fx\WPF\WindowsBase.dll",'/r:System.Xaml.dll','/r:System.Windows.Forms.dll','/r:System.Drawing.dll','/r:System.Runtime.WindowsRuntime.dll',"/r:$rt","/r:$meta\Windows.Foundation.winmd","/r:$meta\Windows.Graphics.winmd","/r:$meta\Windows.Media.winmd","/r:$meta\Windows.Globalization.winmd","/r:$meta\Windows.Storage.winmd",'/resource:Overlay.xaml,Overlay.xaml','Bars.cs','App.cs','TargetDisplay.cs','TargetVision.cs')
    $core+=@('Effects.cs','Sessions.cs','RunStats.cs')
    $core+=@('Loot.cs','LootArchive.cs','Gear.cs','/resource:LootItems.tsv,LootItems.tsv','/resource:LootPowers.gz,LootPowers.gz')
    $core+=@('FieldGuide.cs','Discovery.cs','Adventure.cs','MaterialPlan.cs','/resource:Discovery.gz,Discovery.gz','Crafting.cs','FieldStats.cs','FieldOptions.cs','/resource:FieldData.gz,FieldData.gz')
    $ui+=@('Navigation.cs','Workspace.cs','Comparison.cs','Continuity.cs','Layouts.cs','Diagnostics.cs','Supplies.cs','ToolsDisplay.cs','ReferenceDisplay.cs','CraftDisplay.cs','CraftProjects.cs','WorldDisplay.cs','AdventureDisplay.cs','AdventureWindows.cs','EconomyDisplay.cs','PlannerDisplay.cs','InsightsDisplay.cs','FieldWindows.cs','FieldAlerts.cs')
    $ui+=@('LootDisplay.cs','LootArt.cs','LootOverlay.cs','/resource:LootIcons.bin,LootIcons.bin')
    $core+=@('Farming.cs','SkillLists.cs','/resource:SkillCategories.tsv,SkillCategories.tsv')
    $ui+=@('ActivityDisplay.cs','TravelDisplay.cs')
    $ui+=@('FarmDisplay.cs','Notices.cs','ShareCard.cs','ListTools.cs')
    $core+=@('TargetSignals.cs','Activity.cs','LogCache.cs','Travel.cs')
    $http=(Get-ChildItem "$env:WINDIR\Microsoft.NET\assembly\GAC_MSIL\System.Net.Http\*\System.Net.Http.dll" | Select-Object -First 1).FullName
    $core+=@("/r:$http","Updates.cs","UpdateInstaller.cs","ReleaseTrust.cs")
    $ui+=@('UpdateDisplay.cs','Appearance.cs','Hotkeys.cs')
    if($RestartTest){
        $fixture=New-Item -ItemType Directory -Path (Join-Path $dest ("Restart test "+[guid]::NewGuid().ToString("N")))
        $source=Join-Path $fixture.FullName "parent.bin"
        $new=Join-Path $fixture.FullName "GorgonProdigy.exe"
        $sources=@('/nologo','/optimize+','/codepage:65001','/platform:x64','/r:System.Web.Extensions.dll',"/r:$http",'Updates.cs','UpdateInstaller.cs','ReleaseTrust.cs','RestartTest.cs')
        & $csc "/out:$new" @sources
        if($LASTEXITCODE){throw 'Old fixture compilation failed'}
        Move-Item -LiteralPath $new -Destination $source
        & $csc /define:NEXT_BUILD "/out:$new" @sources
        if($LASTEXITCODE){throw 'New fixture compilation failed'}
        $hash=(Get-FileHash -LiteralPath $new).Hash
        $candidate=Join-Path $fixture.FullName 'candidate.bin'
        Move-Item -LiteralPath $new -Destination $candidate
        & $csc /define:FOLLOW_UP "/out:$new" @sources
        if($LASTEXITCODE){throw 'Follow-up fixture compilation failed'}
        foreach($scenario in 'original','collision','locked','already named'){
            $dir=(New-Item -ItemType Directory -Path (Join-Path $fixture.FullName $scenario)).FullName
            $old=Join-Path $dir 'GorgonProdigy-v1.12.exe'
            $installed=Join-Path $dir 'GorgonProdigy-v1.12.1.exe'
            $expected=$installed
            $version='1.12.1.0'
            $digest=$hash
            New-Item -ItemType File -Path (Join-Path $dir 'fixture-only') | Out-Null
            if($scenario -eq 'original'){$old=Join-Path $dir 'Tracker with spaces.exe'}
            else{New-Item -ItemType File -Path (Join-Path $dir 'quick') | Out-Null}
            if($scenario -eq 'collision'){
                Set-Content -LiteralPath $installed -Value 'Other download' -NoNewline
                Copy-Item -LiteralPath $new -Destination (Join-Path $dir 'follow-up.bin')
                $version='1.13.0.0'
                $expected=Join-Path $dir 'GorgonProdigy-v1.13.exe'
                $digest=(Get-FileHash -LiteralPath $new).Hash
            }
            if($scenario -eq 'locked'){
                New-Item -ItemType File -Path (Join-Path $dir 'block-rename') | Out-Null
                $expected=$old
            }
            if($scenario -eq 'already named'){$old=$installed}
            Copy-Item -LiteralPath $source -Destination $old
            Copy-Item -LiteralPath $candidate -Destination $dir
            & $old
            if($LASTEXITCODE){throw "Restart fixture failed ($scenario)"}
            $unsigned=Join-Path $dir 'unsigned-rejected.txt'
            if(Test-Path -LiteralPath $unsigned){
                if(!(Test-Path -LiteralPath $old) -or (Get-FileHash -LiteralPath $old).Hash -ne (Get-FileHash -LiteralPath $source).Hash){
                    throw 'The unsigned parent was changed'
                }
                Write-Output "PASS unsigned restart rejected ($scenario), original intact"
                continue
            }
            $marker=Join-Path $dir 'restarted.txt'
            for($i=0;$i -lt 100 -and !(Test-Path -LiteralPath $marker);$i++){Start-Sleep -Milliseconds 100}
            if((Get-Content -Raw -LiteralPath $marker) -ne "$expected|$version" -or (Get-FileHash -LiteralPath $expected).Hash -ne $digest){
                throw "Unexpected startup version, path or contents ($scenario)"
            }
            if($scenario -eq 'collision'){
                $first=Get-Content -Raw -LiteralPath (Join-Path $dir 'first.txt')
                if($first -ne (Join-Path $dir 'GorgonProdigy-v1.12.1 (2).exe') -or (Test-Path -LiteralPath $first) -or
                    (Get-Content -Raw -LiteralPath $installed) -ne 'Other download'){throw 'Collision or second update failed'}
                Write-Output 'PASS existing download preserved and next update uses the renamed EXE'
            }
            if($old -ne $expected -and (Test-Path -LiteralPath $old)){throw 'Old path left behind'}
            if(Get-ChildItem -LiteralPath $dir -Filter 'GorgonProdigy-*.bak*'){throw 'Temporary update files remain'}
            Write-Output "PASS verified restart ($scenario) as $(Split-Path -Leaf $expected) without leftover backups"
        }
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
    if($Preview){
        & $csc /target:exe /main:GorgonProdigy.Preview "/out:$dest\Preview.exe" @core @ui Preview.cs
        if($LASTEXITCODE){throw 'Preview compilation failed'}
        & "$dest\Preview.exe" $dest @extra
        if($LASTEXITCODE){throw 'Preview failed'}
    }
    if($Smoke) {
        & $csc /target:exe /main:GorgonProdigy.Smoke "/out:$dest\Smoke.exe" @core @ui Smoke.cs
        if($LASTEXITCODE){throw 'Smoke compilation failed'}
        & "$dest\Smoke.exe" $dest
        if($LASTEXITCODE){throw 'Smoke test failed'}
    }
    if($TestsOnly){
        if(!$Test -and !$Smoke -and !$RestartTest -and !$Preview){throw 'Choose a test or preview with -TestsOnly'}
        return
    }
    & $csc /target:winexe "/out:$dest\GorgonProdigy.exe" "/win32icon:$PSScriptRoot\Prodigy.ico" /win32manifest:app.manifest @core @ui
    if($LASTEXITCODE){throw 'Application compilation failed'}
    $built=Get-Item -LiteralPath "$dest\GorgonProdigy.exe"
    $inputs=@($core+$ui | Where-Object {$_ -like '*.cs' -or $_ -like '/resource:*'} |
        ForEach-Object {($_ -replace '^/resource:','').Split(',')[0]})+@('build.ps1','Prodigy.ico','app.manifest')
    $inventory=foreach($name in $inputs | Sort-Object -Unique){
        [ordered]@{name=$name;sha256=(Get-FileHash -LiteralPath (Join-Path $PSScriptRoot $name)).Hash}
    }
    [ordered]@{
        version=$built.VersionInfo.FileVersion
        sha256=(Get-FileHash -LiteralPath $built.FullName).Hash
        bytes=$built.Length
        compiler=(Get-Item -LiteralPath $csc).VersionInfo.FileVersion
        compilerSha256=(Get-FileHash -LiteralPath $csc).Hash
        inputs=$inventory
    } | ConvertTo-Json -Depth 4 | Set-Content -LiteralPath "$dest\build-manifest.json" -Encoding UTF8
    Write-Output "Built $dest\GorgonProdigy.exe"
} finally {Pop-Location}
