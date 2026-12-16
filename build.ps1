param([switch]$Test)
$ErrorActionPreference = 'Stop'
$env:DOTNET_CLI_HOME = Join-Path $PSScriptRoot '.build/cli'
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
$env:DOTNET_ADD_GLOBAL_TOOLS_TO_PATH = '0'
$env:DOTNET_GENERATE_ASPNET_CERTIFICATE = 'false'
$project = Join-Path $PSScriptRoot 'LabelMaker.csproj'
$version = ([xml](Get-Content -LiteralPath $project -Raw)).Project.PropertyGroup.Version
$output = Join-Path $PSScriptRoot "dist/LabelMaker-$version"
dotnet publish $project -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true -p:EnableSingleFileAnalyzer=false -p:DebugType=None -o $output --nologo
if ($LASTEXITCODE -ne 0) { throw 'Label Maker build failed.' }
$exe = Join-Path $output "Reaper's Label Maker.exe"
Move-Item -LiteralPath (Join-Path $output 'Label Maker.exe') -Destination $exe -Force
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'LICENSE.md') -Destination $output -Force
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'THIRD-PARTY-NOTICES.md') -Destination $output -Force
foreach ($folder in 'Native Game Note Atlases','Examples') {
    $destination = Join-Path $output $folder
    New-Item -ItemType Directory -Path $destination -Force | Out-Null
    Copy-Item -Path (Join-Path $PSScriptRoot "$folder/*") -Destination $destination -Force
}
Copy-Item -Path (Join-Path $PSScriptRoot 'Packaging/*') -Destination $output -Force
if ($Test) {
    $result = Start-Process -FilePath $exe -ArgumentList "--self-test --workspace `"$PSScriptRoot`"" -WindowStyle Hidden -Wait -PassThru
    if ($result.ExitCode -ne 0) { throw "Tests failed. See $output/self-test-error.txt" }
    $startup = Start-Process -FilePath $exe -ArgumentList '--shutdown-test' -WindowStyle Hidden -PassThru
    if (!$startup.WaitForExit(30000)) { $startup.Kill(); throw 'Startup test timed out.' }
    if ($startup.ExitCode -ne 0) { throw 'Startup test failed.' }
}
Write-Output "Built $exe"
