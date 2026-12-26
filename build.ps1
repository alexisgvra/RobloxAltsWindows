$ErrorActionPreference = 'Stop'
$compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
Push-Location $PSScriptRoot
try {
    if (-not (Test-Path -LiteralPath $compiler)) {
        throw 'The Windows .NET Framework 64-bit C# compiler is required.'
    }
    $version = '1.0.4443.33'
    $expectedHash = 'A570CB0767DB31C525040C4F889AA32CEDBD71FF92D5FC2E0E98B85F9530D44B'
    $libraries = @('Microsoft.Web.WebView2.Core.dll', 'Microsoft.Web.WebView2.WinForms.dll', 'WebView2Loader.dll')
    $missing = @($libraries | Where-Object { -not (Test-Path -LiteralPath $_) })
    if ($missing.Count -gt 0) {
        [Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12
        New-Item -ItemType Directory -Force -Path '.deps' | Out-Null
        $archive = Join-Path $PSScriptRoot '.deps\webview2.zip'
        Write-Output "Restoring Microsoft WebView2 $version from NuGet..."
        Invoke-WebRequest -UseBasicParsing -Uri "https://api.nuget.org/v3-flatcontainer/microsoft.web.webview2/$version/microsoft.web.webview2.$version.nupkg" -OutFile $archive
        if ((Get-FileHash -LiteralPath $archive -Algorithm SHA256).Hash -ne $expectedHash) {
            throw 'The downloaded WebView2 package checksum did not match. Build stopped.'
        }
        $unpacked = Join-Path $PSScriptRoot '.deps\webview2'
        Expand-Archive -LiteralPath $archive -DestinationPath $unpacked -Force
        Copy-Item -LiteralPath (Join-Path $unpacked 'lib\net462\Microsoft.Web.WebView2.Core.dll'), (Join-Path $unpacked 'lib\net462\Microsoft.Web.WebView2.WinForms.dll'), (Join-Path $unpacked 'runtimes\win-x64\native\WebView2Loader.dll') -Destination $PSScriptRoot
    }
    & $compiler /nologo /target:winexe /platform:x64 /out:RobloxAltsWindows.exe /reference:System.Windows.Forms.dll /reference:System.Drawing.dll /reference:System.Net.Http.dll /reference:System.Web.Extensions.dll /reference:System.Security.dll /reference:Microsoft.Web.WebView2.Core.dll /reference:Microsoft.Web.WebView2.WinForms.dll .\RobloxAltsWindows.cs
    if ($LASTEXITCODE -ne 0) { throw 'Compilation failed.' }
    Write-Output 'Built RobloxAltsWindows.exe. Double-click it to open.'
} finally {
    Pop-Location
}
