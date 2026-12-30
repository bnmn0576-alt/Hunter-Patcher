$ErrorActionPreference='Stop'
$dot="$env:ProgramFiles/dotnet"
$t="$PSScriptRoot/../kit/tools"
$refs=foreach($pack in 'Microsoft.NETCore.App.Ref','Microsoft.WindowsDesktop.App.Ref'){
 Get-ChildItem "$dot/packs/$pack/10.0.16/ref/net10.0/*.dll"|ForEach-Object {"/r:$($_.FullName)"}
}
& "$dot/dotnet.exe" "$dot/sdk/10.0.405/Roslyn/bincore/csc.dll" /nologo /nostdlib /noconfig /optimize+ /deterministic+ /platform:x64 /target:exe "/out:$t/Hunter.Patcher.dll" @refs "/r:$t/Andre.SoulsFormats.dll" "$PSScriptRoot/Patcher.cs" "$PSScriptRoot/Merge.cs"
if($LASTEXITCODE){throw 'Compilation failed'}
