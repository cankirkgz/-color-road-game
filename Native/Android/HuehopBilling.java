package com.cankirkgz.huehop;

import android.app.Activity;
import android.content.Intent;
import android.net.Uri;
import android.os.Handler;
import android.os.Looper;
import android.util.Base64;
import android.util.Log;

import com.android.billingclient.api.AcknowledgePurchaseParams;
import com.android.billingclient.api.BillingClient;
import com.android.billingclient.api.BillingClient.BillingResponseCode;
import com.android.billingclient.api.BillingClient.ProductType;
import com.android.billingclient.api.BillingClientStateListener;
import com.android.billingclient.api.BillingFlowParams;
import com.android.billingclient.api.BillingResult;
import com.android.billingclient.api.PendingPurchasesParams;
import com.android.billingclient.api.ProductDetails;
import com.android.billingclient.api.Purchase;
import com.android.billingclient.api.QueryProductDetailsParams;
import com.android.billingclient.api.QueryPurchasesParams;
import com.unity3d.player.UnityPlayer;

import java.nio.charset.StandardCharsets;
import java.security.GeneralSecurityException;
import java.security.KeyFactory;
import java.security.PublicKey;
import java.security.Signature;
import java.security.spec.X509EncodedKeySpec;
import java.util.ArrayList;
import java.util.Arrays;
import java.util.Collections;
import java.util.HashSet;
import java.util.List;
import java.util.Set;

// One client per Unity activity. All mutable state (including SDK callbacks) lives
// on the main looper. The bridge never exposes purchase tokens or receipts to Unity.
public final class HuehopBilling {
    private static final String TAG = "HuehopBilling";
    private static final String SUB = "huehop_no_ads";
    private static final String[] SUBS = { SUB };
    private static final String[] PACKS = { "huehop_starlight", "huehop_woodland" };
    private final Handler main = new Handler(Looper.getMainLooper());
    private final Activity activity;
    private final String target;
    private final Set<String> acknowledging = new HashSet<>();
    private PublicKey key;
    private BillingClient client;
    private boolean disposed, connecting, restoring, retryQueued;
    private int session, retries, attempt;
    private Snapshot refreshing;
    private String checkout;

    public HuehopBilling(Activity activity, String target) {
        this.activity = activity;
        this.target = target;
    }

    public void command(String action) {
        main.post(() -> {
            if (disposed) return;
            if ("dispose".equals(action)) {
                disposed = true;
                main.removeCallbacksAndMessages(null);
                close();
                return;
            }
            if (!alive()) return;
            if ("manage".equals(action)) {
                Uri uri = Uri.parse("https://play.google.com/store/account/subscriptions")
                    .buildUpon().appendQueryParameter("sku", SUB)
                    .appendQueryParameter("package", activity.getPackageName()).build();
                try { activity.startActivity(new Intent(Intent.ACTION_VIEW, uri)); }
                catch (RuntimeException e) { status("unavailable"); }
                return;
            }
            if (key == null) {
                if (PlayKey.PUBLIC_KEY.isEmpty()) { status("unconfigured"); return; }
                try {
                    byte[] der = Base64.decode(PlayKey.PUBLIC_KEY, Base64.DEFAULT);
                    key = KeyFactory.getInstance("RSA").generatePublic(new X509EncodedKeySpec(der));
                } catch (GeneralSecurityException | IllegalArgumentException e) {
                    status("unconfigured");
                    return;
                }
            }
            guarded(() -> {
                if ("start".equals(action) || "resume".equals(action) || "restore".equals(action)) {
                    retries = 0;
                    restoring |= "restore".equals(action);
                    if (checkout != null && "resume".equals(action)) {
                        // Recover if the payment activity closed without a result.
                        main.removeCallbacks(checkoutTimeout);
                        main.postDelayed(checkoutTimeout, 15000);
                    }
                    refresh();
                } else if (known(action) && checkout == null) {
                    if (client == null || connecting) { status("unavailable"); refresh(); return; }
                    attempt++;
                    checkout = action;
                    main.postDelayed(checkoutTimeout, 30000);
                    status("verifying");
                    // Fetch a new offer token for each launch. Never reuse cached ProductDetails.
                    products(new String[] { action }, true);
                }
            });
        });
    }

    private boolean alive() {
        return !disposed && !activity.isFinishing() && !activity.isDestroyed();
    }

    private void send(String message) {
        if (alive()) UnityPlayer.UnitySendMessage(target, "OnBillingEvent", message);
    }

    private void status(String code) { send("status:" + code); }

    private void guarded(Runnable work) {
        try { work.run(); }
        catch (RuntimeException e) {
            Log.w(TAG, "Billing error: " + e.getClass().getSimpleName());
            close();
            status("failed");
            retry();
        }
    }

    private void callback(int generation, Runnable work) {
        main.post(() -> {
            if (alive() && session == generation) guarded(work);
        });
    }

    private void close() {
        session++;
        refreshing = null;
        endCheckout();
        connecting = restoring = false;
        acknowledging.clear();
        BillingClient previous = client;
        client = null;
        if (previous != null) previous.endConnection();
    }

    private void endCheckout() {
        main.removeCallbacks(checkoutTimeout);
        checkout = null;
    }

    private final Runnable checkoutTimeout = () -> {
        if (alive() && checkout != null) {
            endCheckout();
            guarded(this::refresh);
        }
    };

    // Retry inventory and acknowledgements, never retry opening the payment sheet.
    private final Runnable retryRefresh = () -> {
        retryQueued = false;
        if (alive()) guarded(this::refresh);
    };

    private void retry() {
        if (retries >= 4 || retryQueued) return;
        retryQueued = true;
        main.postDelayed(retryRefresh, 2000L << retries++);
    }

    private void refresh() {
        if (connecting) return;
        if (checkout == null) status("verifying");
        if (client != null) {
            inventory(null);
            return;
        }
        connecting = true;
        int generation = ++session;
        client = BillingClient.newBuilder(activity)
            .enablePendingPurchases(PendingPurchasesParams.newBuilder().enableOneTimeProducts().build())
            .enableAutoServiceReconnection()
            .setListener((result, purchases) -> callback(generation, () -> updated(result, purchases)))
            .build();
        client.startConnection(new BillingClientStateListener() {
            @Override public void onBillingSetupFinished(BillingResult result) {
                callback(generation, () -> {
                    connecting = false;
                    if (ok(result)) inventory(null);
                    else {
                        close();
                        status("unavailable");
                        retry();
                    }
                });
            }

            @Override public void onBillingServiceDisconnected() {
                // The next API call reconnects automatically. Do not discard a live checkout.
                callback(generation, () -> {
                    if (connecting) { close(); status("unavailable"); }
                    retry();
                });
            }
        });
    }

    private static boolean ok(BillingResult result) {
        return result.getResponseCode() == BillingResponseCode.OK;
    }

    private static boolean known(String id) {
        if (SUB.equals(id)) return true;
        for (String pack : PACKS) if (pack.equals(id)) return true;
        return false;
    }

    private static String type(String id) {
        return SUB.equals(id) ? ProductType.SUBS : ProductType.INAPP;
    }

    private void inventory(Set<String> recentUpdates) {
        Snapshot snapshot = new Snapshot(recentUpdates);
        refreshing = snapshot;
        for (String[] ids : new String[][] { SUBS, PACKS }) {
            int generation = session;
            QueryPurchasesParams params = QueryPurchasesParams.newBuilder().setProductType(type(ids[0])).build();
            client.queryPurchasesAsync(params, (result, purchases) -> callback(generation, () -> {
                // A newer foreground refresh or purchase must win over stale empty results.
                if (snapshot != refreshing) return;
                if (ok(result)) snapshot.read(purchases, ids);
                else {
                    snapshot.unavailable = true;
                    retry();
                }
                if (--snapshot.outstanding == 0) {
                    if (checkout == null && recentUpdates == null) {
                        if (snapshot.invalid) status("failed");
                        else if (snapshot.pending) status("pending");
                        else if (snapshot.unavailable) status("unavailable");
                        else status(restoring ? "restored" : "ready");
                    }
                    restoring = false;
                }
            }));
            products(ids, false);
        }
    }

    private final class Snapshot {
        final Set<String> recent, changed = new HashSet<>();
        int outstanding = 2, priceRequests = 2;
        boolean pending, invalid, unavailable;

        Snapshot(Set<String> recent) { this.recent = recent; }

        // A purchase update is a delta. Only a successful full query for a type may
        // revoke a missing entitlement of that type. Network errors leave it untouched.
        boolean read(List<Purchase> purchases, String[] scope) {
            Set<String> owned = new HashSet<>(), awaiting = new HashSet<>();
            List<Purchase> deliveries = new ArrayList<>();
            for (Purchase purchase : purchases) {
                List<Purchase.Product> products = purchase.getProductsList();
                if (products.size() != 1) continue;
                String id = products.get(0).getProductId();
                if (!known(id) || (scope != null && !type(scope[0]).equals(type(id)))) continue;
                if (recent != null && recent.contains(id)) continue;
                if (purchase.getPurchaseState() == Purchase.PurchaseState.PENDING) {
                    awaiting.add(id);
                    continue;
                }
                if (purchase.getPurchaseState() != Purchase.PurchaseState.PURCHASED || purchase.isSuspended()) continue;
                if (!verified(purchase)) { invalid = true; continue; }
                owned.add(id);
                deliveries.add(purchase);
            }
            awaiting.removeAll(owned);
            pending |= !awaiting.isEmpty();
            changed.addAll(owned);
            changed.addAll(awaiting);
            for (String id : scope != null ? Arrays.asList(scope) : changed) {
                if (recent != null && recent.contains(id)) continue;
                send("pending:" + id + (awaiting.contains(id) ? ":1" : ":0"));
                if (scope != null || owned.contains(id)) send("owned:" + id + (owned.contains(id) ? ":1" : ":0"));
            }
            for (Purchase purchase : deliveries) acknowledge(purchase);
            return !owned.isEmpty();
        }
    }

    private boolean verified(Purchase purchase) {
        if (!activity.getPackageName().equals(purchase.getPackageName()) || purchase.getPurchaseToken().isEmpty())
            return false;
        try {
            Signature verifier = Signature.getInstance("SHA1withRSA");
            verifier.initVerify(key);
            verifier.update(purchase.getOriginalJson().getBytes(StandardCharsets.UTF_8));
            return verifier.verify(Base64.decode(purchase.getSignature(), Base64.DEFAULT));
        } catch (GeneralSecurityException | IllegalArgumentException e) {
            return false;
        }
    }

    private void acknowledge(Purchase purchase) {
        String token = purchase.getPurchaseToken();
        if (purchase.isAcknowledged() || !acknowledging.add(token)) return;
        int generation = session;
        client.acknowledgePurchase(AcknowledgePurchaseParams.newBuilder().setPurchaseToken(token).build(),
            result -> callback(generation, () -> {
                acknowledging.remove(token);
                if (!ok(result)) retry();
            }));
    }

    private void updated(BillingResult result, List<Purchase> purchases) {
        endCheckout();
        if (result.getResponseCode() == BillingResponseCode.ITEM_ALREADY_OWNED) {
            restoring = true;
            refresh();
        } else if (!ok(result)) {
            status(result.getResponseCode() == BillingResponseCode.USER_CANCELED ? "cancelled" : "failed");
        } else if (purchases == null || purchases.isEmpty()) {
            status("failed");
        } else {
            Snapshot update = new Snapshot(null);
            boolean delivered = update.read(purchases, null);
            if (delivered) status("purchased");
            else status(update.pending ? "pending" : "failed");
            if (refreshing != null && (refreshing.outstanding > 0 || refreshing.priceRequests > 0)) {
                // A delta can interrupt a foreground query. Re-fetch the other products
                // without replacing a newer purchase or its confirmation with stale data.
                if (refreshing.recent != null) update.changed.addAll(refreshing.recent);
                inventory(update.changed);
            }
        }
    }

    private void products(String[] ids, boolean buying) {
        int generation = session, order = attempt;
        Snapshot snapshot = refreshing;
        List<QueryProductDetailsParams.Product> request = new ArrayList<>();
        for (String id : ids) request.add(QueryProductDetailsParams.Product.newBuilder()
            .setProductId(id).setProductType(type(id)).build());
        QueryProductDetailsParams params = QueryProductDetailsParams.newBuilder().setProductList(request).build();
        client.queryProductDetailsAsync(params, (result, details) -> callback(generation, () -> {
            if (buying ? order != attempt || !ids[0].equals(checkout) : snapshot != refreshing) return;
            if (!buying) snapshot.priceRequests--;
            Set<String> missing = new HashSet<>(Arrays.asList(ids));
            if (ok(result)) for (ProductDetails product : details.getProductDetailsList()) {
                String id = product.getProductId();
                if (!missing.contains(id)) continue;
                Offer offer = offer(product);
                if (offer == null) continue;
                missing.remove(id);
                send("price:" + id + ":" + offer.price);
                if (buying) {
                    if (!activity.hasWindowFocus()) { endCheckout(); status("cancelled"); return; }
                    BillingFlowParams.ProductDetailsParams.Builder entry =
                        BillingFlowParams.ProductDetailsParams.newBuilder().setProductDetails(product);
                    if (offer.token != null && !offer.token.isEmpty()) entry.setOfferToken(offer.token);
                    BillingFlowParams flow = BillingFlowParams.newBuilder()
                        .setProductDetailsParamsList(Collections.singletonList(entry.build())).build();
                    main.removeCallbacks(checkoutTimeout);
                    BillingResult launched = client.launchBillingFlow(activity, flow);
                    if (!ok(launched)) updated(launched, null);
                    return;
                }
            }
            if (ok(result)) for (String id : missing) send("price:" + id + ":");
            if (buying) {
                endCheckout();
                status("unavailable");
            } else if (!ok(result)) retry();
        }));
    }

    private static final class Offer {
        final String price, token;
        Offer(String price, String token) { this.price = price; this.token = token; }
    }

    private static Offer offer(ProductDetails product) {
        if (SUB.equals(product.getProductId())) {
            List<ProductDetails.SubscriptionOfferDetails> plans = product.getSubscriptionOfferDetails();
            if (plans == null) return null;
            for (ProductDetails.SubscriptionOfferDetails plan : plans) {
                // Only the disclosed, auto-renewing monthly price, without trials or installments.
                if (!"monthly".equals(plan.getBasePlanId()) || plan.getOfferId() != null ||
                    plan.getInstallmentPlanDetails() != null || plan.getTransitionPlanDetails() != null) continue;
                List<ProductDetails.PricingPhase> phases = plan.getPricingPhases().getPricingPhaseList();
                if (phases.size() != 1) continue;
                ProductDetails.PricingPhase phase = phases.get(0);
                if ("P1M".equals(phase.getBillingPeriod()) &&
                    phase.getRecurrenceMode() == ProductDetails.RecurrenceMode.INFINITE_RECURRING)
                    return new Offer(phase.getFormattedPrice(), plan.getOfferToken());
            }
        } else {
            ProductDetails.OneTimePurchaseOfferDetails pack = product.getOneTimePurchaseOfferDetails();
            if (pack != null && pack.getRentalDetails() == null && pack.getPreorderDetails() == null)
                return new Offer(pack.getFormattedPrice(), pack.getOfferToken());
        }
        return null;
    }
}
