package com.cankirkgz.huehop;

import android.app.Activity;
import com.android.billingclient.api.*;
import java.nio.charset.StandardCharsets;
import java.security.*;
import java.util.*;
import org.json.JSONObject;
import static com.unity3d.player.UnityPlayer.events;

// See Test-Billing.ps1. Synthetic receipts are signed in memory, never stored.
public final class BillingTest {
    private static final String SUB = "huehop_no_ads", STAR = "huehop_starlight", TREE = "huehop_woodland";
    private static final String PKG = "com.cankirkgz.renkyolu";
    private static final String MONTHLY = """
        {"productId":"huehop_no_ads","type":"subs","subscriptionOfferDetails":[
            {"basePlanId":"monthly","offerIdToken":"abcde","pricingPhases":[
                {"formattedPrice":"₺59,00","billingPeriod":"P1M","recurrenceMode":1}
            ]}
        ]}
        """;
    private static final String PACK = """
        {"productId":"huehop_starlight","type":"inapp",
         "oneTimePurchaseOfferDetails":{"formattedPrice":"$2.99","offerIdToken":"stardust"}}
        """;
    private final StubClient play = new StubClient();
    private final HuehopBilling bridge = new HuehopBilling(new Activity(), "Bridge");
    private int assertions;
    private PrivateKey privateKey;

    private Purchase sign(String id, String token, int state, boolean acknowledged, String pkg, boolean suspended)
            throws Exception {
        String json = new JSONObject().put("productId", id).put("packageName", pkg).put("purchaseState", state)
            .put("acknowledged", acknowledged).put("purchaseToken", token).put("suspended", suspended).toString();
        Signature signer = Signature.getInstance("SHA1withRSA");
        signer.initSign(privateKey);
        signer.update(json.getBytes(StandardCharsets.UTF_8));
        return new Purchase(json, Base64.getEncoder().encodeToString(signer.sign()));
    }

    private void check(boolean result) {
        if (!result) throw new AssertionError("Assertion " + (assertions + 1) + " failed. Events " + events);
        assertions++;
    }

    private void got(String... messages) {
        for (String message : messages) check(events.contains(message));
    }

    private BillingResult code(int value) { return BillingResult.newBuilder().setResponseCode(value).build(); }

    private void purchases(int result, Purchase... rows) {
        play.callbacks.remove(0).onQueryPurchasesResponse(code(result), List.of(rows));
    }

    private void prices(int result, String... offers) {
        List<ProductDetails> products = Arrays.stream(offers).map(StubClient::detail).toList();
        play.offers.remove(0).onProductDetailsResponse(code(result), QueryProductDetailsResult.create(products, List.of()));
    }

    private void update(int result, Purchase... rows) throws Exception {
        var listener = HuehopBilling.class.getDeclaredMethod("updated", BillingResult.class, List.class);
        listener.setAccessible(true);
        listener.invoke(bridge, code(result), List.of(rows));
    }

    public static void main(String[] args) throws Exception { new BillingTest().run(); }

    private void run() throws Exception {
        for (String action : List.of("start", "resume", "restore", SUB, STAR, TREE)) bridge.command(action);
        check(events.equals(Collections.nCopies(6, "status:unconfigured")));
        events.clear();

        var generator = KeyPairGenerator.getInstance("RSA");
        generator.initialize(2048);
        KeyPair pair = generator.generateKeyPair();
        privateKey = pair.getPrivate();
        PlayKey.PUBLIC_KEY = Base64.getEncoder().encodeToString(pair.getPublic().getEncoded());
        var client = HuehopBilling.class.getDeclaredField("client");
        client.setAccessible(true);
        client.set(bridge, play);

        Purchase sub = sign(SUB, "s", 0, false, PKG, false);
        Purchase star = sign(STAR, "resolved", 0, true, PKG, false);
        Purchase pending = sign(STAR, "pending", 4, false, PKG, false);
        Purchase bad = new Purchase(star.getOriginalJson().replace(STAR, TREE), star.getSignature());
        Purchase stolen = sign(STAR, "foreign", 0, false, PKG + ".other", false);
        Purchase suspended = sign(SUB, "suspended", 0, false, PKG, true);
        Purchase empty = sign(TREE, "", 0, false, PKG, false);

        bridge.command("start");
        purchases(0, sub);
        purchases(0, star);
        got("owned:" + SUB + ":1", "owned:" + STAR + ":1", "owned:" + TREE + ":0", "status:ready");
        check(play.acks.equals(List.of("s")));
        prices(0, MONTHLY);
        prices(0, PACK);
        got("price:" + SUB + ":₺59,00", "price:" + STAR + ":$2.99", "price:" + TREE + ":");

        events.clear();
        bridge.command("resume");
        purchases(0);
        purchases(0, pending);
        got("pending:" + STAR + ":1", "pending:" + SUB + ":0", "owned:" + SUB + ":0",
            "owned:" + STAR + ":0", "owned:" + TREE + ":0", "status:pending");
        prices(0);
        prices(2);
        got("price:" + SUB + ":");
        check(!events.contains("price:" + STAR + ":")); // No price eviction on transport failure.

        events.clear();
        bridge.command("restore");
        purchases(0, suspended);
        purchases(0, bad, stolen, empty);
        got("owned:" + SUB + ":0", "owned:" + STAR + ":0", "owned:" + TREE + ":0", "status:failed");
        check(play.acks.equals(List.of("s")));
        prices(0, MONTHLY);
        prices(0, PACK);

        // Stale successes and current transport failures cannot revoke ownership.
        events.clear();
        bridge.command("resume");
        bridge.command("restore");
        purchases(0);
        purchases(0);
        prices(0);
        prices(0);
        purchases(2);
        purchases(2);
        prices(2);
        prices(2);
        check(events.stream().allMatch(event -> event.startsWith("status:")));
        got("status:unavailable");

        events.clear();
        bridge.command("restore");
        purchases(0);
        purchases(0, star);
        prices(0, MONTHLY);
        prices(0, PACK);
        got("status:restored", "owned:" + STAR + ":1", "owned:" + SUB + ":0", "pending:" + STAR + ":0");

        // A second click cannot open another checkout. Wrong billing periods are unavailable.
        events.clear();
        bridge.command(SUB);
        bridge.command(STAR);
        check(play.offers.size() == 1);
        prices(0, MONTHLY.replace("P1M", "P1Y"));
        got("status:unavailable", "price:" + SUB + ":");
        check(play.launched == 0);
        bridge.command(SUB);
        prices(0, MONTHLY);
        check(play.launched == 1);
        update(1);
        got("status:cancelled");

        events.clear();
        update(0, bad);
        got("status:failed");
        check(!events.contains("owned:" + TREE + ":1"));
        update(0, pending);
        got("pending:" + STAR + ":1", "status:pending");
        check(play.acks.equals(List.of("s")));

        // Pending payment completes while both foreground inventory queries are outstanding.
        bridge.command("resume");
        events.clear();
        update(0, star);
        got("status:purchased", "owned:" + STAR + ":1", "pending:" + STAR + ":0");
        check(!events.contains("owned:" + SUB + ":0"));
        check(play.callbacks.size() == 4 && play.offers.size() == 4);
        purchases(0);
        purchases(0);
        prices(0);
        prices(0);
        check(!events.contains("owned:" + STAR + ":0") && !events.contains("price:" + SUB + ":"));
        purchases(0, sub);
        purchases(0); // Even a stale follow-up must preserve the just-delivered pack.
        prices(0, MONTHLY);
        prices(0);
        got("owned:" + SUB + ":1", "pending:" + SUB + ":0", "owned:" + TREE + ":0",
            "price:" + SUB + ":₺59,00", "price:" + STAR + ":");
        check(!events.contains("owned:" + STAR + ":0"));
        check(events.stream().filter(event -> event.startsWith("status:")).count() == 1);

        // A subsequent authoritative refresh can revoke the pack again.
        events.clear();
        update(BillingClient.BillingResponseCode.ITEM_ALREADY_OWNED);
        purchases(0);
        purchases(0);
        got("status:restored", "owned:" + STAR + ":0");
        events.clear();
        bridge.command("dispose");
        bridge.command("restore");
        prices(0, MONTHLY);
        prices(0, PACK);
        check(events.isEmpty());
        System.out.println(assertions + " assertions passed against Billing 9.2.1");
    }
}
