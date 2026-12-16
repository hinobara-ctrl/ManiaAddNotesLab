# PowerShell 7. Only creates synthetic inputs in a new private temporary directory.
param([Parameter(Mandatory)][string] $Runtime)
$ErrorActionPreference = 'Stop'
$bin = Join-Path $PSScriptRoot 'bin/Release/net8.0'
$exe = Join-Path $bin 'S2Panel.exe'
$dir = [IO.Directory]::CreateTempSubdirectory('S2-test-').FullName
$inputDir = (New-Item -ItemType Directory "$dir/input").FullName
$manifest = Get-Content "$PSScriptRoot/s2-request.json" -Raw | ConvertFrom-Json
$manifest.status = 'SYNTHETIC'
$manifest.commit = git -C $PSScriptRoot rev-parse HEAD
$manifest.runtime = $Runtime
$manifest.assemblySha256 = (Get-FileHash "$bin/S2Panel.dll").Hash
$manifest.coreSha256 = (Get-FileHash "$bin/ManiaAddNotesLab.Core.dll").Hash
$manifest.sourceRootRef = $inputDir
$manifest.localOutputRef = "$dir/panel.json"
$manifest.approvalReference = 'fixtures-only'

$manifest.submissionOrderRef = "synthetic-order"
$registry = "$dir/design-exclusions.json"
@{chartId=@("excluded"); chartSetId=@("old-set"); mapperPseudonym=@("prior"); sha256UpperHex=@(("A"*64))} |
    ConvertTo-Json | Set-Content $registry -Encoding utf8NoBOM
$manifest.designExclusionManifestSha256 = (Get-FileHash $registry).Hash
$i = 0
foreach ($k in 4,7,10) {
    foreach ($n in 100,299,300,600) {
        $i++
        $name = 'S2-{0:D2}.osu' -f $i
        $lines = [Collections.Generic.List[string]]::new()
        foreach ($line in '[General]','Mode:3','[Difficulty]',"CircleSize:$k",'[TimingPoints]','0,500','[HitObjects]') {
            $lines.Add($line)
        }
        for ($j=0; $j -lt $n; $j++) {
            $lanes = 1
            if ($n -eq 300 -and $j -lt 2) { $lanes = $k - $j }
            if ($n -in 299,600 -and $j % 2 -eq 0) { $lanes = 2 }
            for ($l=0; $l -lt $lanes; $l++) {
                $x = [int][math]::Floor((2*$l+1)*256/$k)
                $lines.Add("$x,192,$($j*100),1,0")
            }
        }
        $path = Join-Path $inputDir $name
        [IO.File]::WriteAllLines($path,$lines)
        $manifest.entries += [pscustomobject]@{
            chartId="c$i"; chartSetId="s$i"; mapperPseudonym="m$i"; setHostPseudonym="h$i"; sourceRef=$name
            consentOrLicenseRef='synthetic'; disjointAttestation=$true
            sha256UpperHex=(Get-FileHash $path).Hash; bytes=(Get-Item $path).Length
            keys=$k; objects=$lines.Count-7; events=$n; styleDeclared='fixture'; exportVersion='test'
        }
    }
}
function Invoke-SyntheticPanel([bool] $Success, [bool] $WrongDigest = $false) {
    $path = "$dir/manifest.json"
    $manifest | ConvertTo-Json -Depth 10 | Set-Content $path -Encoding utf8NoBOM
    $digest = if ($WrongDigest) { 'A'*64 } else { (Get-FileHash $path).Hash }
    $msg = & $exe $path $digest 2>&1
    if (($LASTEXITCODE -eq 0) -ne $Success) { throw "Unexpected status $LASTEXITCODE $msg" }
    if (!$Success -and (Test-Path $manifest.localOutputRef)) { throw 'Partial publication' }
}
Invoke-SyntheticPanel $false $true
$manifest.entries[0].setHostPseudonym = "prior"
Invoke-SyntheticPanel $false
$manifest.entries[0].setHostPseudonym = "h1"
$manifest.entries[1].mapperPseudonym = 'm1'
Invoke-SyntheticPanel $false
$manifest.entries[1].mapperPseudonym = 'm2'
$manifest.entries[0].sha256UpperHex = '0'*64
Invoke-SyntheticPanel $false
$manifest.entries[0].sha256UpperHex = (Get-FileHash "$inputDir/S2-01.osu").Hash
Invoke-SyntheticPanel $true
$panel = Get-Content $manifest.localOutputRef -Raw | ConvertFrom-Json
if ($panel.Valid -ne 12 -or $panel.Cells.Count -ne 6 -or $panel.Verdict -ne 'technical-feasibility') { throw 'Wrong panel' }
foreach ($c in $panel.Charts) {
    if ($c.PeakJobBytes -le 0 -or $c.PeakJobBytes -gt 2GB) { throw "Memory accounting" }
    $m = $c.Metrics
    if ($c.Events -eq 100 -and ($null -ne $m.CD -or $null -ne $m.ExpectedDifference)) { throw 'Undefined denominator' }
    if ($c.Events -eq 300 -and ($m.U -ne 1 -or $m.Forced -ne 1 -or $m.CD -ne 0)) { throw 'Forced match' }
    if ($c.Events -in 299,600 -and ($m.U -ne [math]::Floor($c.Events/2) -or $m.CD -ne 1 -or
        [math]::Abs($m.ExpectedDifference - (1-1/($c.Keys-1))) -gt 1e-12)) { throw 'Contrast' }
    if ($c.Rows[2].EarlierIdentical -ne 1 -and $c.Events -in 299,600) { throw 'Recurrence' }
}

$published = (Get-FileHash $manifest.localOutputRef).Hash
$ignored = & $exe "$dir/manifest.json" (Get-FileHash "$dir/manifest.json").Hash 2>&1
if ($LASTEXITCODE -eq 0 -or (Get-FileHash $manifest.localOutputRef).Hash -ne $published) { throw "Overwrite" }
$manifest.localOutputRef = "$dir/incomplete.json"
$source = "$inputDir/S2-01.osu"
$lines = [IO.File]::ReadAllLines($source)
$lines[7] = $lines[7].Replace(",1,0",",128,0,50:0:0:0:0:")
[IO.File]::WriteAllLines($source,$lines)
$manifest.entries[0].sha256UpperHex = (Get-FileHash $source).Hash
$manifest.entries[0].bytes = (Get-Item $source).Length
Invoke-SyntheticPanel $true
$partial = Get-Content $manifest.localOutputRef -Raw | ConvertFrom-Json
if ($partial.Valid -ne 11 -or $partial.Excluded -ne 1 -or $partial.Verdict -ne "indeterminate" -or
    $partial.Charts[0].Exclusions[0] -ne "LongNotePresent") { throw "Scientific exclusion" }
$panel.Overall | ConvertTo-Json
$panel.Charts | ForEach-Object {
    "$($_.Keys)K n=$($_.Events) peak=$($_.PeakJobBytes) ms=$($_.WallMs) U=$($_.Metrics.U) D=$($_.Metrics.Different)"
}
"PASS bytes=$((Get-Item $manifest.localOutputRef).Length)"

$v4 = Get-Content "$PSScriptRoot/s2-request-r4.json" -Raw | ConvertFrom-Json
foreach ($key in 'status','commit','runtime','assemblySha256','coreSha256','sourceRootRef','approvalReference','submissionOrderRef','designExclusionManifestSha256') {
    $v4.$key = $manifest.$key
}
$v4.panelDesign = 's2-tap-corpus-pilot.2'
$v4.cells.perKey = @(1,2,2)
$v4.cells.distinctAuthors = $v4.cells.distinctSets = 5
$v4.localOutputRef = "$dir/keymode-pilot.json"
$v4.apphostSha256 = (Get-FileHash $exe).Hash
$v4.depsSha256 = (Get-FileHash "$bin/S2Panel.deps.json").Hash
$v4.runtimeConfigSha256 = (Get-FileHash "$bin/S2Panel.runtimeconfig.json").Hash
$v4.entries = @($manifest.entries[1], $manifest.entries[4], $manifest.entries[5], $manifest.entries[8], $manifest.entries[9])
$manifest = $v4
$first = $manifest.entries[0]
$firstPath = Join-Path $inputDir $first.sourceRef
$extended = [Collections.Generic.List[string]]::new()
$extended.AddRange([IO.File]::ReadAllLines($firstPath))
for ($j=299; $j -lt 601; $j++) { $extended.Add("64,192,$($j*100),1,0") }
[IO.File]::WriteAllLines($firstPath, $extended)
$first.events = 601
$first.objects = $extended.Count - 7
$first.bytes = (Get-Item $firstPath).Length
$first.sha256UpperHex = (Get-FileHash $firstPath).Hash
$first.events = 3001
Invoke-SyntheticPanel $false
$first.events = 601
$pin = $manifest.apphostSha256
$manifest.apphostSha256 = '0'*64
Invoke-SyntheticPanel $false
$manifest.apphostSha256 = $pin
$last = $manifest.entries[-1]
$manifest.entries = $manifest.entries[0..3]
Invoke-SyntheticPanel $false
$manifest.entries += $last
Invoke-SyntheticPanel $true
$pilot = Get-Content $manifest.localOutputRef -Raw | ConvertFrom-Json
if ($pilot.Offered -ne 5 -or $pilot.Valid -ne 5 -or $pilot.Charts[0].Events -ne 601 -or
    $pilot.Assignment.WithoutIntervention -ne 2 -or $pilot.Verdict -ne 'technical-feasibility' -or
    $pilot.PSObject.Properties['Cells'] -or $pilot.PanelDesign -ne 's2-tap-corpus-pilot.2') { throw 'R4 design mismatch' }
$expected = ($pilot.Charts | ForEach-Object { $_.Metrics.ExpectedDifference ?? 0 } | Measure-Object -Average).Average
if ([math]::Abs($pilot.Assignment.ExpectedDifferencePerAssignment-$expected) -gt 1e-12) { throw 'Assignment denominator' }
"PASS R4 n=$($pilot.Charts[0].Events) assigned=$($pilot.Offered)"
