param(
    [string]$OutDir = 'build',
    [switch]$Test,
    [switch]$Smoke,
    [switch]$Preview,
    [switch]$LocalLogs
)
$ErrorActionPreference = 'Stop'
Push-Location -LiteralPath $PSScriptRoot
try {
    $framework = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
    $metadata = Join-Path $env:WINDIR 'System32\WinMetadata'
    $compiler = Join-Path $framework 'csc.exe'
    $runtime = Join-Path $env:WINDIR 'Microsoft.NET\assembly\GAC_MSIL\System.Runtime\v4.0_4.0.0.0__b03f5f7f11d50a3a\System.Runtime.dll'
    $dest = (New-Item -Path $OutDir -ItemType Directory -Force).FullName
    $logic = @(
        'Adventure','CombatClock','Crafting','Discovery','Effects',
        'Farming','FieldGuide','FieldOptions','FieldStats','Gear','GiftFavor','Hunt','Loot','LootArchive',
        'MaterialPlan','Model','Progress','RunStats','Sessions','Sheet','SkillLists','TargetSignals'
    )
    $views = @(
        'AdventureDisplay','AdventureWindows','App','Appearance','Bars','BuffDisplay',
        'CombatDisplay','Comparison','Continuity','CraftDisplay','CraftProjects','Diagnostics',
        'EconomyDisplay','EffectReader','FarmDisplay','FieldAlerts','FieldWindows','GiftDisplay','Hotkeys',
        'InsightsDisplay','Layouts','ListTools','LootArt','LootDisplay','LootOverlay','Navigation',
        'Notices','PlannerDisplay','ReferenceDisplay','RunDisplay','SessionDisplay','ShareCard',
        'Supplies','TargetDisplay','TargetVision','ToolsDisplay','Workspace','WorldDisplay'
    )
    $data = 'CombatSkills.tsv','Discovery.gz','FieldData.gz','LootItems.tsv','LootPowers.gz','SkillCategories.tsv'
    $graphics = 'Effects.tsv','LootIcons.bin','Overlay.xaml'
    $common = @('/noconfig','/nologo','/optimize+','/codepage:65001','/platform:x64')
    foreach ($library in 'System','System.Core','System.Web.Extensions','System.Xml') {
        $common += "/reference:$framework\$library.dll"
    }
    foreach ($item in $data) { $common += "/resource:$item,$item" }
    foreach ($unit in $logic) { $common += "$unit.cs" }
    $desktop = @("/reference:$runtime")
    foreach ($library in 'System.Xaml','System.Windows.Forms','System.Drawing','System.Runtime.WindowsRuntime','WPF\PresentationFramework','WPF\PresentationCore','WPF\WindowsBase') {
        $desktop += "/reference:$framework\$library.dll"
    }
    foreach ($library in 'Foundation','Graphics','Media','Globalization','Storage') {
        $desktop += "/reference:$metadata\Windows.$library.winmd"
    }
    foreach ($item in $graphics) { $desktop += "/resource:$item,$item" }
    foreach ($unit in $views) { $desktop += "$unit.cs" }

    $product = Join-Path $dest 'GorgonProdigy-v1.25-x64.exe'
    & $compiler /target:winexe /main:GorgonProdigy.Program /win32icon:Prodigy.ico /win32manifest:app.manifest "/out:$product" @common @desktop Program.cs
    if ($LASTEXITCODE) { throw 'Tracker compilation failed' }
    Write-Output "Built $product"

    foreach ($name in 'Checks','Smoke','Preview') {
        if (($name -eq 'Checks' -and !$Test) -or ($name -eq 'Smoke' -and !$Smoke) -or ($name -eq 'Preview' -and !$Preview)) { continue }
        $exe = Join-Path $dest "$name.exe"
        $source = @($common)
        if ($name -ne 'Checks') { $source += $desktop }
        & $compiler /target:exe "/main:GorgonProdigy.$name" "/out:$exe" @source "$name.cs"
        if ($LASTEXITCODE) { throw "$name compilation failed" }
        $params = @($dest)
        if ($LocalLogs -and $name -ne 'Smoke') { $params += '--local' }
        & $exe @params
        if ($LASTEXITCODE) { throw "$name failed" }
    }
} finally {
    Pop-Location
}
