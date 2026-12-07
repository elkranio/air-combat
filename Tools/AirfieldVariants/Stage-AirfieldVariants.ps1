param(
    [Parameter(Mandatory)]
    [string] $VerificationProject
)

$ErrorActionPreference = 'Stop'
$repository = (Resolve-Path (Join-Path $PSScriptRoot '../..')).Path
$source = Join-Path $repository 'Assets/Experiments/VerdantAirfield'
$project = (Resolve-Path $VerificationProject).Path
if ($project -eq $repository -or -not (Test-Path (Join-Path $project 'ProjectSettings/ProjectVersion.txt'))) {
    throw 'Pass a separate Unity verification project with the project settings and production camera already copied.'
}

$variants = @(
    @{ Folder = 'VerdantAirfieldArcade'; Scene = 'Verdant Airfield - Arcade'; AfterHours = 'false' }
    @{ Folder = 'GremlinDispatch'; Scene = 'Gremlin Dispatch - After Hours'; AfterHours = 'true' }
)

function Replace-RequiredText {
    param([string] $SourceText, [string] $Original, [string] $Replacement)
    if (-not $SourceText.Contains($Original)) {
        throw "The reference authoring source has changed at '$Original'."
    }
    return $SourceText.Replace($Original, $Replacement)
}

foreach ($variant in $variants) {
    $folder = $variant.Folder
    $output = Join-Path $project "Assets/Experiments/$folder"
    New-Item -ItemType Directory -Force "$output/Editor", "$output/Rendering" | Out-Null
    foreach ($directory in @('Editor', 'Rendering')) {
        $files = Get-ChildItem (Join-Path $source $directory) -File | Where-Object Extension -In '.cs', '.asmdef'
        foreach ($file in $files) {
            $code = (Get-Content -LiteralPath $file.FullName -Raw).Replace('VerdantAirfield', $folder)
            if ($file.Name -eq 'AirfieldAuthoring.cs') {
                $code = Replace-RequiredText $code 'Verdant Airfield.unity' ($variant.Scene + '.unity')
                $code = Replace-RequiredText $code 'Tools/Verdant Airfield/Rebuild authored map' ('Tools/' + $variant.Scene + '/Rebuild authored map')
                $code = Replace-RequiredText $code 'MakeLighting(MakeRenderProfile());' 'MakeLighting(MakeRenderProfile()); StyleSun();'
                $code = Replace-RequiredText $code 'Material[] palette = MakePalette();' 'Material[] palette = MakePalette(); StylePalette(palette);'
                $code = Replace-RequiredText $code 'BuildMovementArea(pavement, palette);' 'BuildVariantMovement(pavement, palette);'
                $code = Replace-RequiredText $code 'BuildFlightline(flightline, palette);' 'BuildFlightline(flightline, palette); FinishVariant(buildings, flightline, palette);'
            }
            if ($file.Name -eq 'AirfieldFacilities.cs') {
                $code = Replace-RequiredText $code 'Operations(palette)' 'AfterHours ? ReadyRoom(palette) : Operations(palette)'
            }
            $name = $file.Name.Replace('VerdantAirfield', $folder)
            Set-Content -LiteralPath "$output/$directory/$name" -Value $code -NoNewline -Encoding utf8NoBOM
        }
    }
    foreach ($template in Get-ChildItem -LiteralPath $PSScriptRoot -Filter '*.cs.in') {
        $code = (Get-Content -LiteralPath $template.FullName -Raw).
            Replace('VARIANT_NAMESPACE', $folder).
            Replace('AFTER_HOURS', $variant.AfterHours)
        Set-Content -LiteralPath "$output/Editor/$($template.BaseName)" -Value $code -NoNewline -Encoding utf8NoBOM
    }
}
