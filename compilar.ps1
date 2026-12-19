# Gera o SpotifyMiniPlayer.exe com o compilador que ja vem no Windows.
param([string]$Out = "$PSScriptRoot\SpotifyMiniPlayer.exe")
$fw = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319"
$winmd = Get-ChildItem "${env:ProgramFiles(x86)}\Windows Kits\10\UnionMetadata\10.*\Windows.winmd" | Select-Object -Last 1 -ExpandProperty FullName
$gac = "$env:WINDIR\Microsoft.NET\assembly\GAC_MSIL"
$facades = 'System.Runtime', 'System.Runtime.InteropServices.WindowsRuntime', 'System.Threading.Tasks' |
    ForEach-Object { (Get-ChildItem "$gac\$_\*\$_.dll" | Select-Object -First 1).FullName }
$refs = @('WindowsBase', 'PresentationCore', 'PresentationFramework', 'UIAutomationClient', 'UIAutomationTypes' | ForEach-Object { "$fw\WPF\$_.dll" }) +
    @("$fw\System.Xaml.dll", "$fw\System.Runtime.WindowsRuntime.dll", "$fw\System.Drawing.dll", "$fw\System.Web.Extensions.dll", $winmd) + $facades
$a = @('/nologo', '/codepage:65001', '/target:winexe', '/platform:x64', '/optimize', "/out:$Out", "/win32manifest:$PSScriptRoot\app.manifest") +
    ($refs | ForEach-Object { "/r:$_" }) + (Get-ChildItem "$PSScriptRoot\*.cs").FullName
& "$fw\csc.exe" $a
