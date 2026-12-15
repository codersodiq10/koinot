$ErrorActionPreference = 'Stop'

$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path $compiler)) {
    throw '64-bit C# compiler topilmadi.'
}

$dependencies = Join-Path $root 'Dependencies\WebView2'
$bootstrapper = Join-Path $dependencies 'MicrosoftEdgeWebview2Setup.exe'
if (-not (Test-Path $bootstrapper)) {
    throw 'Microsoft WebView2 Runtime bootstrapper topilmadi.'
}
$signature = Get-AuthenticodeSignature -FilePath $bootstrapper
if ($signature.Status -ne 'Valid' -or
    $signature.SignerCertificate.Subject -notmatch 'CN=Microsoft Corporation') {
    throw 'WebView2 bootstrapper Microsoft tomonidan imzolanmagani uchun yaratish to''xtatildi.'
}

$appOutput = Join-Path $root 'Koinot laboratoriyasi.exe'
$setupOutput = Join-Path $root 'Koinot laboratoriyasi Setup.exe'
$commonSources = @(
    (Join-Path $root 'AppSupport.cs')
)
$webViewReferences = @(
    ('/reference:' + (Join-Path $dependencies 'Microsoft.Web.WebView2.Core.dll')),
    ('/reference:' + (Join-Path $dependencies 'Microsoft.Web.WebView2.WinForms.dll'))
)

$appArguments = @(
    '/nologo',
    '/target:winexe',
    '/platform:x64',
    ('/out:' + $appOutput),
    ('/win32icon:' + (Join-Path $root 'Koinot.ico')),
    '/reference:System.Windows.Forms.dll',
    '/reference:System.Drawing.dll'
) + $webViewReferences + @(
    ('/resource:' + (Join-Path $root 'Koinot laboratoriyasi.html') + ',KoinotContent.html'),
    ('/resource:' + (Join-Path $root 'three.min.js') + ',KoinotContent.three.min.js'),
    ('/resource:' + (Join-Path $root 'logo.png') + ',KoinotContent.logo.png'),
    (Join-Path $root 'KoinotApp.cs')
) + $commonSources

& $compiler @appArguments
if ($LASTEXITCODE -ne 0) {
    throw 'Koinot laboratoriyasi.exe yaratilmadi.'
}

Copy-Item (Join-Path $dependencies 'Microsoft.Web.WebView2.Core.dll') $root -Force
Copy-Item (Join-Path $dependencies 'Microsoft.Web.WebView2.WinForms.dll') $root -Force
Copy-Item (Join-Path $dependencies 'WebView2Loader.dll') $root -Force

$setupArguments = @(
    '/nologo',
    '/target:winexe',
    '/platform:x64',
    ('/out:' + $setupOutput),
    ('/win32icon:' + (Join-Path $root 'Koinot.ico')),
    '/reference:System.Windows.Forms.dll',
    '/reference:System.Drawing.dll',
    ('/resource:' + $appOutput + ',KoinotSetup.App.exe'),
    ('/resource:' + (Join-Path $dependencies 'Microsoft.Web.WebView2.Core.dll') + ',KoinotSetup.Core.dll'),
    ('/resource:' + (Join-Path $dependencies 'Microsoft.Web.WebView2.WinForms.dll') + ',KoinotSetup.WinForms.dll'),
    ('/resource:' + (Join-Path $dependencies 'WebView2Loader.dll') + ',KoinotSetup.Loader.dll'),
    ('/resource:' + (Join-Path $dependencies 'LICENSE.txt') + ',KoinotSetup.License.txt'),
    ('/resource:' + $bootstrapper + ',KoinotSetup.WebView2Bootstrapper.exe'),
    ('/resource:' + (Join-Path $root 'logo.png') + ',KoinotSetup.Logo.png'),
    (Join-Path $root 'KoinotSetup.cs')
) + $commonSources

& $compiler @setupArguments
if ($LASTEXITCODE -ne 0) {
    throw 'Koinot laboratoriyasi Setup.exe yaratilmadi.'
}

Write-Output ('Ilova: ' + $appOutput)
Write-Output ('O''rnatuvchi: ' + $setupOutput)
