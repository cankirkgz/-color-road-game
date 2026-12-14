#requires -Version 7.3
[CmdletBinding()]
param(
    [Parameter(Mandatory)] [string] $Bundle,
    [string] $UnityEditor = "$env:ProgramFiles\Unity\Hub\Editor\6000.4.3f1\Editor",
    [string] $LocalTestApk,
    [switch] $Production,
    [switch] $ClosedTest
)

$ErrorActionPreference = 'Stop'
if ($ClosedTest -and $Production) { throw 'Choose either closed test or production.' }
$player = Join-Path $UnityEditor 'Data\PlaybackEngines\AndroidPlayer'
$env:JAVA_HOME = Join-Path $player 'OpenJDK'
$java = Join-Path $env:JAVA_HOME 'bin\java.exe'
$bundletool = (Get-ChildItem "$player\Tools\bundletool-all-*.jar" | Sort-Object Name -Descending | Select-Object -First 1).FullName
$buildTools = (Get-ChildItem "$player\SDK\build-tools" -Directory | Sort-Object Name -Descending | Select-Object -First 1).FullName
$elf = Join-Path $player 'NDK\toolchains\llvm\prebuilt\windows-x86_64\bin\llvm-objdump.exe'
$readelf = Join-Path (Split-Path $elf) 'llvm-readelf.exe'
$Bundle = (Resolve-Path -LiteralPath $Bundle).Path
if (!$bundletool -or [IO.Path]::GetExtension($Bundle) -ne '.aab') { throw 'Expected Unity Android tools and a .aab file.' }

function Invoke-AndroidCheck([string]$Tool, [string[]]$Arguments) {
    $output = & $Tool @Arguments
    if ($LASTEXITCODE -ne 0) { throw "$Tool failed with $LASTEXITCODE. $output" }
    return $output
}

function Invoke-BundleTool([string]$Command, [string[]]$Options = @()) {
    Invoke-AndroidCheck $java (@('-Xmx768m', '-jar', $bundletool, $Command) + $Options + @("--bundle=$Bundle"))
}

function Get-NativeBuildId([string]$Path) {
    # Symbol-only ELF files have no dynamic table. Only the GNU build-id note is needed.
    $notes = (& $readelf --notes $Path 2>$null) -join "`n"
    if ($LASTEXITCODE -ne 0) { throw "Could not read native notes for $Path" }
    if ($notes -notmatch 'Build ID:\s*([a-f0-9]+)') { throw "Missing native build ID in $Path" }
    return $Matches[1]
}

Invoke-BundleTool 'validate' | Out-Null
[xml] $manifest = (Invoke-BundleTool 'dump' 'manifest') -join [Environment]::NewLine
$app = $manifest.manifest
if ($app.package -ne 'com.cankirkgz.renkyolu') { throw "Unexpected package $($app.package)" }
if ([int]$app.'uses-sdk'.targetSdkVersion -lt 36) { throw 'Expected target API 36 or above.' }
if ($app.application.debuggable -eq 'true') { throw 'Debuggable app.' }
$permissions = $app.'uses-permission'.name
foreach ($permission in $permissions) {
    if ($permission -eq 'com.google.android.gms.permission.AD_ID' -or $permission -like 'android.permission.ACCESS_ADSERVICES_*') {
        throw "Unexpected advertising permission $permission"
    }
}
if ($app.application.provider.name -contains 'com.google.android.gms.ads.MobileAdsInitProvider') {
    throw 'Mobile Ads must not start before the local audience decision.'
}
foreach ($permission in 'com.android.vending.BILLING', 'android.permission.INTERNET') {
    if ($permissions -notcontains $permission) { throw "Missing permission $permission" }
}
$metadata = @{}
foreach ($entry in $app.application.'meta-data') { $metadata[$entry.name] = $entry.value }
if ($metadata['com.google.android.play.billingclient.version'] -ne '9.2.1') { throw 'Unexpected Play Billing version.' }
$ads = $metadata['com.google.android.gms.ads.APPLICATION_ID']
if (!$ads) { throw 'Missing AdMob app.' }
$signature = Invoke-AndroidCheck "$env:JAVA_HOME\bin\keytool.exe" @('-printcert', '-jarfile', $Bundle)
if ($Production -or $ClosedTest) {
    if (!$metadata['com.cankirkgz.huehop.PRIVACY_EMAIL']) { throw 'Missing public contact.' }
    if ($Production -and $ads -like 'ca-app-pub-3940256099942544*') { throw 'Sample AdMob app.' }
    if ($ClosedTest -and $ads -ne 'ca-app-pub-3940256099942544~3347511713') { throw 'Expected sample ads for closed testing.' }
    if ($signature -match 'Android Debug') { throw 'Debug certificate in Play bundle.' }
}
Invoke-AndroidCheck "$env:JAVA_HOME\bin\jarsigner.exe" @('-verify', $Bundle) | Out-Null
Write-Output "$($app.package) $($app.versionName) ($($app.versionCode)), target API $($app.'uses-sdk'.targetSdkVersion), Play Billing 9.2.1"
Write-Output "Bundle SHA256 $((Get-FileHash -LiteralPath $Bundle).Hash)"

# A fresh, disposable directory. Never remove a caller-supplied location.
$temp = [IO.Directory]::CreateTempSubdirectory('HuehopQA-').FullName
try {
    $archive = [IO.Compression.ZipFile]::OpenRead($Bundle)
    try {
        if (!($archive.Entries.FullName -match '^META-INF/[^/]+\.(RSA|DSA|EC)$')) {
            throw 'Missing JAR signature block.'
        }
        if (($Production -or $ClosedTest) -and @($archive.Entries.FullName -match '^META-INF/[^/]+\.(RSA|DSA|EC)$').Count -ne 1) {
            throw 'Expected one upload signer.'
        }
        $libs = @($archive.Entries | Where-Object FullName -Like 'base/lib/*/*.so')
        if (!($libs.FullName -like 'base/lib/arm64-v8a/libil2cpp.so')) { throw 'Missing ARM64 IL2CPP library.' }
        $playBuild = $Production -or $ClosedTest
        if ($playBuild) {
            $map = $archive.GetEntry('BUNDLE-METADATA/com.android.tools.build.obfuscation/proguard.map')
            if (!$map -or !$map.Length) { throw 'Missing R8 mapping in Play bundle.' }
            $reader = [IO.StreamReader]::new($map.Open())
            try { $mapping = $reader.ReadToEnd() } finally { $reader.Dispose() }
            if ($mapping -notmatch '(?m)^# compiler: R8') { throw 'Invalid R8 mapping.' }
            foreach ($bridge in 'HuehopAds','HuehopBilling') {
                $class = "com.cankirkgz.huehop.$bridge"
                if (!$mapping.Contains("$class -> ${class}:")) { throw "JNI bridge removed or renamed: $class" }
            }
            Write-Output 'R8 mapping found and Android bridge class names preserved.'
        }
        $verifiedSymbols = 0
        foreach ($lib in $libs) {
            $path = Join-Path $temp 'check.so'
            [IO.Compression.ZipFileExtensions]::ExtractToFile($lib, $path, $true)
            if ($playBuild -and $lib.Name -in 'libunity.so','libil2cpp.so','libmain.so') {
                $relative = $lib.FullName.Substring('base/lib/'.Length)
                $symbol = $archive.GetEntry("BUNDLE-METADATA/com.android.tools.build.debugsymbols/$relative.sym")
                if (!$symbol -or !$symbol.Length) { throw "Missing symbol table for $relative" }
                $symPath = Join-Path $temp 'check.sym'
                [IO.Compression.ZipFileExtensions]::ExtractToFile($symbol, $symPath, $true)
                if ((Get-NativeBuildId $path) -ne (Get-NativeBuildId $symPath)) {
                    throw "Mismatched native symbols for $relative"
                }
                $verifiedSymbols++
            }
            $segments = Invoke-AndroidCheck $elf @('-p', $path) | Where-Object { $_ -match '^\s*LOAD\s' }
            if (!$segments) { throw "No LOAD segments in $($lib.FullName)" }
            foreach ($line in $segments) {
                if ($line -notmatch 'align 2\*\*(\d+)' -or [int]$Matches[1] -lt 14) {
                    throw "Invalid 16 KB alignment in $($lib.FullName)"
                }
            }
        }
        Write-Output "$($libs.Count) native libraries passed 16 KB LOAD checks."
        if ($playBuild) { Write-Output "$verifiedSymbols native symbol tables matched their libraries." }
    }
    finally { $archive.Dispose() }

    if ($LocalTestApk) {
        if ($Production) { throw 'Only create a debug-signed APK from a test bundle.' }
        if ([IO.Path]::GetExtension($LocalTestApk) -ne '.apk' -or (Test-Path -LiteralPath $LocalTestApk)) {
            throw 'Specify an unused .apk output path.'
        }
        $apks = Join-Path $temp 'local.apks'
        Invoke-BundleTool 'build-apks' @('--mode=universal', "--output=$apks", '--max-threads=2') | Out-Null
        $archive = [IO.Compression.ZipFile]::OpenRead($apks)
        $apk = Join-Path $temp 'universal.apk'
        try { [IO.Compression.ZipFileExtensions]::ExtractToFile($archive.GetEntry('universal.apk'), $apk) }
        finally { $archive.Dispose() }
        Invoke-AndroidCheck "$buildTools\zipalign.exe" @('-c', '-P', '16', '4', $apk) | Out-Null
        Invoke-AndroidCheck "$buildTools\apksigner.bat" @('verify', '--verbose', $apk) | Out-Null
        Invoke-AndroidCheck "$buildTools\aapt.exe" @('dump', 'badging', $apk) |
            Where-Object { $_ -match "^(native-code|application-label:|launchable-activity)" }
        Copy-Item -LiteralPath $apk -Destination $LocalTestApk
        Write-Output "Local debug-signed test APK $LocalTestApk"
    }
}
finally {
    foreach ($file in 'check.so', 'check.sym', 'local.apks', 'universal.apk') {
        $path = Join-Path $temp $file
        if (Test-Path -LiteralPath $path) { Remove-Item -LiteralPath $path }
    }
    [IO.Directory]::Delete($temp)
}
