# Builds dist\onni.exe and the tests with the compiler that comes with Windows.
$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
[void][IO.Directory]::CreateDirectory("$root\dist")
$net = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319"
$common = '/nologo', '/optimize+', '/debug-', '/warn:4', '/warnaserror+', '/platform:anycpu', "/win32manifest:$root\src\app.manifest", "/lib:$net\WPF",
    '/r:System.dll', '/r:System.Core.dll', '/r:System.Drawing.dll', '/r:System.Windows.Forms.dll', '/r:UIAutomationClient.dll', '/r:UIAutomationTypes.dll', '/r:WindowsBase.dll'
& $net\csc.exe $common /target:winexe "/win32icon:$root\src\onni.ico" "/resource:$root\src\onni.ico,onni.ico" "/out:$root\dist\onni.exe" "$root\src\*.cs"
if ($LASTEXITCODE) { exit 1 }
& $net\csc.exe $common /target:exe /main:UnitTests "/out:$root\dist\unit-tests.exe" "$root\src\*.cs" "$root\tests\UnitTests.cs"
if ($LASTEXITCODE) { exit 1 }
& $net\csc.exe $common /target:exe "/out:$root\dist\ui-tests.exe" "$root\tests\UiTests.cs"
exit $LASTEXITCODE
