param([Parameter(Mandatory)][string] $Runtime)
$ErrorActionPreference = 'Stop'
$bin = Join-Path $PSScriptRoot 'bin/Release/net8.0'
$exe = Join-Path $bin 'S2Panel.exe'
$dir = [IO.Directory]::CreateTempSubdirectory('rice-panel-').FullName
$src = (New-Item -Type Directory "$dir/input").FullName
$m = Get-Content "$PSScriptRoot/s2-request-rice.json" -Raw | ConvertFrom-Json
$m.status = 'SYNTHETIC'
$m.commit = git -C $PSScriptRoot rev-parse HEAD
$m.runtime = $Runtime
$m.approvalReference = 'synthetic fixture'
$m.sourceRootRef = $src
$m.localOutputRef = "$dir/result.json"
$m.submissionOrderRef = 'fixed fixture order'
@{coverage='historical exact bytes only'; chartId=@(); chartSetId=@(); mapperPseudonym=@(); sha256UpperHex=@(('A'*64))} |
    ConvertTo-Json | Set-Content "$dir/design-exclusions.json" -Encoding utf8NoBOM
$m.designExclusionManifestSha256 = (Get-FileHash "$dir/design-exclusions.json").Hash
'Fixed synthetic manifest protocol' | Set-Content "$dir/rice-protocol.md" -Encoding utf8NoBOM
$m.protocolSha256 = (Get-FileHash "$dir/rice-protocol.md").Hash
$pins = @{
    assemblySha256='S2Panel.dll'; coreSha256='ManiaAddNotesLab.Core.dll'; apphostSha256='S2Panel.exe'
    depsSha256='S2Panel.deps.json'; runtimeConfigSha256='S2Panel.runtimeconfig.json'
}
foreach ($pin in $pins.Keys) { $m.$pin = (Get-FileHash "$bin/$($pins[$pin])").Hash }
$i = 0
foreach ($k in 4,7,10) {
    for ($case=1; $case -le 4; $case++) {
        $i++
        $mixed = $case % 2 -eq 0
        $n = if ($i -eq 1) { 5500 } else { 101 + $i }
        $lines = [Collections.Generic.List[string]]::new()
        $lines.AddRange([string[]] @('[General]','Mode:3','[Difficulty]',"CircleSize:$k",'[TimingPoints]','0,500','[HitObjects]'))
        $step = 80 + $i
        for ($j=0; $j -lt $n; $j++) {
            $t = $step*$j
            $lines.Add("$([int][math]::Floor(256/$k)),192,$t,1,0")
            if ($i -eq 1 ? $j -lt 3000 : $j % 2 -eq 0) {
                $lines.Add("$([int][math]::Floor(768/$k)),192,$t,1,0")
            }
            if ($mixed -and $j -eq 1) {
                $lines.Add("$([int][math]::Floor(1280/$k)),192,$t,128,0,$(3*$step):0:0:0:0:")
            }
        }
        $name = 'S2-{0:D2}.osu' -f $i
        [IO.File]::WriteAllLines("$src/$name",$lines)
        $m.entries += [pscustomobject]@{
            chartId="chart-$i"; sourceRef=$name; chartSetId="set-$i"; mapperPseudonym="author-$k";
            authorStatus='confirmed'; setHostPseudonym="host-$k"; stratum='unresolved'; disjointAttestation=$false;
            consentOrLicenseRef='synthetic'; styleDeclared='synthetic'; exportVersion='fixture';
            sha256UpperHex=(Get-FileHash "$src/$name").Hash; bytes=(Get-Item "$src/$name").Length
            keys=$k; events=$n; objects=$lines.Count-7;
            population=@{RiceEvents=$n; Domain=$n-3*[int]$mixed; Interior=[int]$mixed;
                Endpoint=2*[int]$mixed; LnOnly=0; LongNotes=[int]$mixed}
        }
    }
}

function Invoke-RiceFixture([bool]$Success) {
    $path = "$dir/manifest.json"
    $m | ConvertTo-Json -Depth 12 | Set-Content $path -Encoding utf8NoBOM
    $message = & $exe $path (Get-FileHash $path).Hash 2>&1
    if (($LASTEXITCODE -eq 0) -ne $Success) { throw "Unexpected fixture status $message" }
    if (!$Success -and (Test-Path $m.localOutputRef)) { throw 'Partial result' }
}

$protocolPin=$m.protocolSha256
$m.protocolSha256='0'*64
Invoke-RiceFixture $false
$m.protocolSha256=$protocolPin
$m.entries[0].stratum='independent'
$m.entries[0].disjointAttestation=$true
Invoke-RiceFixture $false
$m.entries[0].stratum='unresolved'
$m.entries[0].disjointAttestation=$false
$m.entries[0].population.RiceEvents--
$m.entries[0].population.Domain--
Invoke-RiceFixture $false
$m.entries[0].population.RiceEvents++
$m.entries[0].population.Domain++
Invoke-RiceFixture $true
$r=Get-Content $m.localOutputRef -Raw | ConvertFrom-Json
if ($r.Valid -ne 12 -or $r.ConfirmedAuthors.Authors -ne 3 -or $r.Overall.Interior -ne 6 -or $r.Overall.Endpoint -ne 12 -or
    $r.Overall.RiceEvents - $r.Overall.Domain -ne 18 -or $r.Charts[0].Objects -ne 8500 -or $r.Charts[0].Events -ne 5500) {
    throw 'Wrong Rice populations or clusters'
}
$r.Charts | ForEach-Object {"$($_.Keys)K heads=$($_.Events) objects=$($_.Objects) wallMs=$($_.WallMs) peakJobBytes=$($_.PeakJobBytes)"}
"PASS Rice-based charts=$($r.Valid) bytes=$((Get-Item $m.localOutputRef).Length)"
