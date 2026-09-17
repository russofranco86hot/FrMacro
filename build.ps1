$csc = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if (-not (Test-Path $csc)) {
    $csc = "C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe"
}

if (-not (Test-Path $csc)) {
    Write-Error "No se encontro el compilador de C# (csc.exe)"
    exit 1
}

$output = "FrMacro.exe"
$sources = @(
    "MacroEvent.cs",
    "InputHook.cs",
    "InputSimulator.cs",
    "MacroManager.cs",
    "MainForm.cs",
    "Program.cs"
)

$references = @(
    "System.dll",
    "System.Windows.Forms.dll",
    "System.Drawing.dll",
    "System.Web.Extensions.dll"
)

$refArgs = $references | ForEach-Object { "/r:$_" }
$argsList = @("/nologo", "/target:winexe", "/optimize+", "/platform:anycpu", "/win32icon:app.ico", "/out:$output") + $refArgs + $sources

Write-Host "Compilando FrMacro.exe..." -ForegroundColor Cyan
& $csc $argsList

if ($LASTEXITCODE -eq 0 -and (Test-Path $output)) {
    $sizeKb = [Math]::Round((Get-Item $output).Length / 1KB, 2)
    Write-Host "Compilacion exitosa! Archivo generado: $output ($sizeKb KB)" -ForegroundColor Green
} else {
    Write-Error "Fallo la compilacion."
    exit 1
}
