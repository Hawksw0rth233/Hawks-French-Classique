param(
    [Parameter(Mandatory)][string]$SPTRoot,
    [string]$FikaRoot = "$SPTRoot/BepInEx/plugins/Fika"
)
$ErrorActionPreference = "Stop"
foreach ($folder in "Server", "Client") {
    foreach ($project in Get-ChildItem "$PSScriptRoot/$folder" -Recurse -Filter *.csproj) {
        dotnet build $project.FullName -c Release "-p:SPTRoot=$SPTRoot" "-p:FikaRoot=$FikaRoot"
        if ($LASTEXITCODE) { throw "Build failed for $($project.Name)" }
    }
}
