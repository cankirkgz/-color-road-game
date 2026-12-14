# Run with PowerShell 7. Uses a disposable Android project and Unity's bundled
# Gradle/Android SDK. No Unity process, emulator, ad requests or signed artifact.
param([string]$AndroidPlayer)
$ErrorActionPreference = 'Stop'
$repo = (Resolve-Path (Join-Path $PSScriptRoot '../..')).Path
if (!$AndroidPlayer) {
    $version = (Get-Content "$repo/ProjectSettings/ProjectVersion.txt" -First 1).Split(' ')[1]
    $AndroidPlayer = "$env:ProgramFiles/Unity/Hub/Editor/$version/Editor/Data/PlaybackEngines/AndroidPlayer"
}
$jdk = "$AndroidPlayer/OpenJDK/bin"
$gradle = Get-ChildItem "$AndroidPlayer/Tools/gradle/lib" -Filter 'gradle-launcher-*.jar' | Select-Object -First 1
$tmp = Join-Path ([IO.Path]::GetTempPath()) ('HuehopAdsTest-' + [Guid]::NewGuid().ToString('N'))
$oldLive = $env:HUEHOP_ADMOB_LIVE
try {
    $env:HUEHOP_ADMOB_LIVE = '0'
    foreach ($module in 'launcher','unityLibrary') {
        [void][IO.Directory]::CreateDirectory("$tmp/$module/src/main")
        Set-Content "$tmp/$module/src/main/AndroidManifest.xml" '<manifest xmlns:android="http://schemas.android.com/apk/res/android"><application/></manifest>'
    }
    $source = Get-Content "$repo/Assets/Editor/RoadAdsBuild.cs" -Raw
    Add-Type -TypeDefinition ("#define UNITY_ANDROID" + [Environment]::NewLine + $source + @'
namespace UnityEditor.Android { public interface IPostGenerateGradleAndroidProject {} }
namespace UnityEditor.Build { public class BuildFailedException : Exception { public BuildFailedException(string s):base(s) {} } }
namespace UnityEngine {
    public static class Application { public static string dataPath; }
    public static class Debug { public static void Log(string s) { Console.WriteLine(s); } }
}
'@)
    [UnityEngine.Application]::dataPath = "$repo/Assets"
    $hook = [RenkYolu.Editor.RoadAdsBuild]::new()
    Set-Content "$tmp/local.properties" ("sdk.dir=" + (Resolve-Path "$AndroidPlayer/SDK").Path.Replace('\','/'))
    Set-Content "$tmp/gradle.properties" "android.useAndroidX=true"
    Set-Content "$tmp/settings.gradle" @'
pluginManagement { repositories { gradlePluginPortal(); google(); mavenCentral() } }
dependencyResolutionManagement { repositories { google(); mavenCentral() } }
include ':launcher', ':unityLibrary'
'@
    Set-Content "$tmp/build.gradle" @'
plugins {
    id 'com.android.application' version '8.10.0' apply false
    id 'com.android.library' version '8.10.0' apply false
}
'@
    Set-Content "$tmp/launcher/build.gradle" @'
apply plugin: 'com.android.application'
android {
    namespace "com.cankirkgz.renkyolu"
    compileSdk 36
    buildToolsVersion "36.0.0"
    defaultConfig { minSdk 25; targetSdk 36 }
}
dependencies { implementation project(':unityLibrary') }
'@
    Set-Content "$tmp/unityLibrary/build.gradle" @"
apply plugin: 'com.android.library'
android {
    namespace "com.unity3d.player"
    compileSdk 36
    buildToolsVersion "36.0.0"
    defaultConfig { minSdk 25 }
}
dependencies { compileOnly files('$($AndroidPlayer.Replace('\','/'))/Variations/il2cpp/Release/Classes/classes.jar') }
tasks.withType(JavaCompile).configureEach {
    doLast {
        project.file('bridge-classpath.txt').text = destinationDirectory.get().asFile.path + File.pathSeparator + classpath.asPath
    }
}
"@
    # Repeat the hook to exercise incremental builds.
    $hook.OnPostGenerateGradleAndroidProject("$tmp/unityLibrary")
    $hook.OnPostGenerateGradleAndroidProject("$tmp/unityLibrary")
    $tasks = ':launcher:processReleaseMainManifest', ':unityLibrary:compileReleaseJavaWithJavac'
    & "$jdk/java" -cp $gradle.FullName org.gradle.launcher.GradleMain --no-daemon --max-workers=2 -p $tmp @tasks --quiet
    if ($LASTEXITCODE) { throw "Ads bridge compilation or manifest merging failed" }
    [xml]$doc = Get-Content "$tmp/launcher/build/intermediates/merged_manifest/release/processReleaseMainManifest/AndroidManifest.xml" -Raw
    $permissions = $doc.manifest.'uses-permission'.name
    if ($permissions -match 'AD_ID$|ACCESS_ADSERVICES_' -or
        $doc.manifest.application.provider.name -contains 'com.google.android.gms.ads.MobileAdsInitProvider') {
        throw "Advertising identity or automatic startup found in merged manifest"
    }
    if ('com.google.android.gms.ads.APPLICATION_ID' -notin $doc.manifest.application.'meta-data'.name) {
        throw "Missing AdMob app configuration"
    }
    Write-Output 'Ad bridge compiled and merged manifest verified.'

    # JVM shims run queued commands synchronously. The actual Google configuration,
    # consent parameters, bridge and Android SDK types come from the Gradle classpath.
    Set-Content "$tmp/Context.java" 'package android.content; public class Context {}'
    Set-Content "$tmp/Activity.java" @'
package android.app;
public class Activity extends android.content.Context {
    public boolean isFinishing() { return false; }
    public boolean isDestroyed() { return false; }
}
'@
    Set-Content "$tmp/Looper.java" 'package android.os; public class Looper { public static Looper getMainLooper() { return new Looper(); } }'
    Set-Content "$tmp/Handler.java" @'
package android.os;
public class Handler {
    public Handler(Looper l) {}
    public boolean post(Runnable r) { r.run(); return true; }
    public void removeCallbacksAndMessages(Object token) {}
}
'@
    Set-Content "$tmp/Log.java" @'
package android.util;
public class Log {
    public static int w(String tag, String msg) { return 0; }
    public static int e(String tag, String msg, Throwable t) { throw new AssertionError(msg, t); }
}
'@
    Set-Content "$tmp/UnityPlayer.java" 'package com.unity3d.player; public class UnityPlayer { public static void UnitySendMessage(String a, String b, String c) {} }'
    Set-Content "$tmp/UserMessagingPlatform.java" @'
package com.google.android.ump;
public class UserMessagingPlatform {
    public static ConsentInformation current;
    public static int lookups;
    public static ConsentInformation getConsentInformation(android.content.Context context) {
        lookups++;
        return current;
    }
}
'@
    $bridge = (Get-Content "$tmp/unityLibrary/bridge-classpath.txt" -Raw).Trim()
    $cp = "$tmp/bin;$bridge;$AndroidPlayer/SDK/platforms/android-36/android.jar"
    $sources = (Get-ChildItem $tmp -Filter '*.java' -File).FullName
    & "$jdk/javac" -cp $cp -d "$tmp/bin" $sources "$PSScriptRoot/AdsTest.java"
    if ($LASTEXITCODE) { throw "Ads test harness compilation failed" }
    & "$jdk/java" -cp $cp com.cankirkgz.huehop.AdsTest
    if ($LASTEXITCODE) { throw "Ads assertions failed" }
} finally {
    $env:HUEHOP_ADMOB_LIVE = $oldLive
    if (Test-Path -LiteralPath $tmp) {
        $resolved = (Resolve-Path -LiteralPath $tmp).Path
        if ((Split-Path $resolved -Parent) -eq [IO.Path]::GetTempPath().TrimEnd('\','/') -and
            (Split-Path $resolved -Leaf) -match '^HuehopAdsTest-[a-f0-9]{32}$') {
            Remove-Item -LiteralPath $resolved -Recurse -Force
        }
    }
}
