param([switch]$Test)
$ErrorActionPreference = 'Stop'
Push-Location $PSScriptRoot
try {
    $version = '1.0.3537.50'
    New-Item -ItemType Directory -Force build | Out-Null
    if (!(Test-Path build/sdk.zip)) {
        Invoke-WebRequest "https://api.nuget.org/v3-flatcontainer/microsoft.web.webview2/$version/microsoft.web.webview2.$version.nupkg" -OutFile build/sdk.zip
    }
    if ((Get-FileHash build/sdk.zip).Hash -ne '5EA526BBD728ADDA0DA4D31219267E96460494A427E4894C4E09D9F320F4B9AA') {
        throw 'WebView2 SDK 校验失败'
    }
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    $archive = [IO.Compression.ZipFile]::OpenRead("$PSScriptRoot\build\sdk.zip")
    try {
        foreach ($entry in 'LICENSE.txt','NOTICE.txt','build/native/x64/WebView2Loader.dll',
            'lib/net462/Microsoft.Web.WebView2.Core.dll','lib/net462/Microsoft.Web.WebView2.WinForms.dll') {
            $target = "$PSScriptRoot\build\refs\$entry"
            [IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($target)) | Out-Null
            $stream = $archive.GetEntry($entry).Open()
            try { $hash = (Get-FileHash -InputStream $stream).Hash }
            finally { $stream.Dispose() }
            if (!(Test-Path $target) -or (Get-FileHash $target).Hash -ne $hash) {
                [IO.Compression.ZipFileExtensions]::ExtractToFile($archive.GetEntry($entry),$target,$true)
            }
        }
    } finally { $archive.Dispose() }
    Copy-Item build/refs/LICENSE.txt WebView2-LICENSE.txt
    Copy-Item build/refs/NOTICE.txt WebView2-NOTICE.txt
    $argsList = @('/nologo','/target:winexe','/platform:x64','/optimize+','/win32icon:HyperNote.ico',
        '/resource:desktop.html,page','/resource:build/refs/build/native/x64/WebView2Loader.dll,loader')
    foreach ($name in 'Core','WinForms') {
        $dll = "Microsoft.Web.WebView2.$name.dll"
        $argsList += "/reference:build/refs/lib/net462/$dll","/resource:build/refs/lib/net462/$dll,$dll"
    }
    if ($Test) { $argsList += '/define:TEST','/out:build/test.exe' }
    else { $argsList += '/out:HyperNote.exe' }
    & "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" @argsList HyperNote.cs
    if ($LASTEXITCODE) { throw '编译失败' }
} finally { Pop-Location }





