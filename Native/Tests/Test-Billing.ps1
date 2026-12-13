# Run with PowerShell 7: pwsh -File Native/Tests/Test-Billing.ps1
# Compiles the production bridge against Unity's SDK, then runs synthetic JVM tests.
param(
    [string]$AndroidPlayer,
    [string]$Cache = (Join-Path ([System.IO.Path]::GetTempPath()) "HuehopBillingTests")
)
$ErrorActionPreference = "Stop"
$repo = (Resolve-Path (Join-Path $PSScriptRoot "../..")).Path
if (!$AndroidPlayer) {
    $version = (Get-Content "$repo/ProjectSettings/ProjectVersion.txt" -First 1).Split(" ")[1]
    $AndroidPlayer = "$env:ProgramFiles/Unity/Hub/Editor/$version/Editor/Data/PlaybackEngines/AndroidPlayer"
}
$jdk = "$AndroidPlayer/OpenJDK/bin"
$android = "$AndroidPlayer/SDK/platforms/android-36/android.jar"
$unity = "$AndroidPlayer/Variations/il2cpp/Release/Classes/classes.jar"
foreach ($path in $jdk, $android, $unity) {
    if (!(Test-Path -LiteralPath $path)) { throw "Missing Unity Android component at $path" }
}
function Get-TestDependency([string]$Name, [string]$Url, [string]$Sha256) {
    if (!(Test-Path -LiteralPath $Name)) { Invoke-WebRequest $Url -OutFile $Name }
    if ((Get-FileHash -LiteralPath $Name).Hash -ne $Sha256) { throw "Checksum mismatch for $Name" }
}

New-Item -ItemType Directory -Path "$Cache/src" -Force | Out-Null
Push-Location $Cache
try {
    Get-TestDependency "billing.aar" "https://dl.google.com/dl/android/maven2/com/android/billingclient/billing/9.2.1/billing-9.2.1.aar" "6B337B7C7231AC09FA0EB60D7DBA45D4F33F1912875192D2A5EC282C136DDBBB"
    Get-TestDependency "json.jar" "https://repo.maven.apache.org/maven2/org/json/json/20250517/json-20250517.jar" "3EA61B2A06E31EDF1C91134FE9106B0EBB16628BE169F3DB75BC7A2B06B45796"
    & "$jdk/jar" xf billing.aar classes.jar
    if ($LASTEXITCODE) { throw "Could not extract Billing AAR" }
    Set-Content src/PlayKey.java 'package com.cankirkgz.huehop; final class PlayKey { static String PUBLIC_KEY = ""; }'
    & "$jdk/javac" -encoding UTF-8 -cp "$android;$unity;classes.jar" -d bin "$repo/Native/Android/HuehopBilling.java" src/PlayKey.java
    if ($LASTEXITCODE) { throw "Billing bridge compilation failed" }

    # Desktop Android API shims. The SDK's Purchase, ProductDetails, query and flow
    # builders remain the real classes. No emulator, Play account or saved key.
    Set-Content src/Context.java 'package android.content; public class Context {}'
    Set-Content src/Activity.java @'
package android.app;
public class Activity extends android.content.Context {
    public boolean isFinishing() { return false; }
    public boolean isDestroyed() { return false; }
    public boolean hasWindowFocus() { return true; }
    public String getPackageName() { return "com.cankirkgz.renkyolu"; }
}
'@
    Set-Content src/Looper.java 'package android.os; public class Looper { public static Looper getMainLooper() { return new Looper(); } }'
    Set-Content src/Handler.java @'
package android.os;
public class Handler {
    public Handler(Looper l) {}
    public boolean post(Runnable r) { r.run(); return true; }
    public void removeCallbacksAndMessages(Object x) {}
    public void removeCallbacks(Runnable r) {}
    public boolean postDelayed(Runnable r, long delay) { return true; }
}
'@
    Set-Content src/Base64.java 'package android.util; public class Base64 { public static byte[] decode(String x,int f) { return java.util.Base64.getDecoder().decode(x); } }'
    Set-Content src/Log.java 'package android.util; public class Log { public static int w(String tag, String message) { throw new AssertionError(message); } }'
    Set-Content src/TextUtils.java @'
package android.text;
public class TextUtils {
    public static boolean isEmpty(CharSequence x) { return x == null || x.length() == 0; }
    public static boolean equals(CharSequence a, CharSequence b) { return java.util.Objects.equals(a, b); }
}
'@
    Set-Content src/UnityPlayer.java @'
package com.unity3d.player;
public class UnityPlayer {
    public static java.util.List<String> events = new java.util.ArrayList<>();
    public static void UnitySendMessage(String name, String method, String payload) {
        if (!"OnBillingEvent".equals(method)) throw new AssertionError(method);
        events.add(payload);
    }
}
'@

    # Implement the four transport methods exercised by the harness. Generate
    # throwing overrides for unrelated abstract SDK methods from the pinned jar.
    Set-Content src/StubClient.java @'
package com.android.billingclient.api;
import java.util.*;
@SuppressWarnings("deprecation")
public class StubClient extends BillingClient {
    public final List<PurchasesResponseListener> callbacks = new ArrayList<>();
    public final List<ProductDetailsResponseListener> offers = new ArrayList<>();
    public final List<String> acks = new ArrayList<>();
    public int launched;
    private final BillingResult ok = BillingResult.newBuilder().setResponseCode(0).build();
    public static ProductDetails detail(String s) { return new ProductDetails(s); }
    public void endConnection() {}
    public void queryPurchasesAsync(QueryPurchasesParams p, PurchasesResponseListener listener) { callbacks.add(listener); }
    public void queryProductDetailsAsync(QueryProductDetailsParams p, ProductDetailsResponseListener listener) { offers.add(listener); }
    public void acknowledgePurchase(AcknowledgePurchaseParams p, AcknowledgePurchaseResponseListener listener) {
        acks.add(p.getPurchaseToken());
        listener.onAcknowledgePurchaseResponse(ok);
    }
    public BillingResult launchBillingFlow(android.app.Activity a, BillingFlowParams p) { launched++; return ok; }
'@
    $implemented = "endConnection", "queryPurchasesAsync", "queryProductDetailsAsync", "acknowledgePurchase", "launchBillingFlow"
    $api = & "$jdk/javap" -cp classes.jar com.android.billingclient.api.BillingClient
    foreach ($line in $api) {
        if ($line -notmatch 'public abstract (\S+) (\w+)\((.*)\);') { continue }
        $returnType, $name, $types = $Matches[1], $Matches[2], $Matches[3]
        if ($implemented -contains $name) { continue }
        $i = 0
        $parameters = if ($types) { foreach ($type in $types.Split(", ")) { "$type p$i"; $i++ } }
        $method = "public $returnType $name($($parameters -join ', ')) { throw new UnsupportedOperationException(); }"
        Add-Content src/StubClient.java $method.Replace('$', '.')
    }
    Add-Content src/StubClient.java '}'
    $sources = (Get-ChildItem src -File -Filter *.java).FullName
    $classpath = "bin;json.jar;classes.jar;$android"
    & "$jdk/javac" -encoding UTF-8 -cp $classpath -d bin $sources "$PSScriptRoot/BillingTest.java"
    if ($LASTEXITCODE) { throw "Billing harness compilation failed" }
    & "$jdk/java" -cp $classpath com.cankirkgz.huehop.BillingTest
    if ($LASTEXITCODE) { throw "Billing assertions failed" }
} finally {
    Pop-Location
}
