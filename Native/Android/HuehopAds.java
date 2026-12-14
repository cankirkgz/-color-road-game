package com.cankirkgz.huehop;

import android.app.Activity;
import android.os.Bundle;
import android.os.Handler;
import android.os.Looper;
import android.os.SystemClock;
import android.util.Log;
import android.view.Gravity;
import android.view.View;
import android.view.ViewGroup;
import android.widget.FrameLayout;

import com.google.ads.mediation.admob.AdMobAdapter;
import com.google.android.gms.ads.AdError;
import com.google.android.gms.ads.AdListener;
import com.google.android.gms.ads.AdRequest;
import com.google.android.gms.ads.AdSize;
import com.google.android.gms.ads.AdView;
import com.google.android.gms.ads.AgeRestrictedTreatment;
import com.google.android.gms.ads.FullScreenContentCallback;
import com.google.android.gms.ads.LoadAdError;
import com.google.android.gms.ads.MobileAds;
import com.google.android.gms.ads.RequestConfiguration;
import com.google.android.gms.ads.interstitial.InterstitialAd;
import com.google.android.gms.ads.interstitial.InterstitialAdLoadCallback;
import com.google.android.gms.ads.rewarded.RewardedAd;
import com.google.android.gms.ads.rewarded.RewardedAdLoadCallback;
import com.google.android.ump.ConsentForm;
import com.google.android.ump.ConsentInformation;
import com.google.android.ump.UserMessagingPlatform;
import com.google.android.ump.ConsentRequestParameters;
import com.unity3d.player.UnityPlayer;

// Unity calls into this class from its player thread. Keep the views, callbacks and
// all inventory state on the activity's main thread, including after a scene reload.
public final class HuehopAds {
    private static final String TAG = "HuehopAds";
    private static final long TTL = 55 * 60 * 1000L;
    private final Handler main = new Handler(Looper.getMainLooper());
    private final Activity activity;
    private final String target;
    private final boolean adult, family;
    private ConsentInformation consent;
    private ConsentForm form;
    private volatile boolean disposed;
    private boolean consentRefreshed, initializing, initialized, busy, paused;
    private int generation;
    private AdView banner;
    private int room, inset;
    private InterstitialAd interstitial;
    private RewardedAd rewarded;
    private final Slot breaks = new Slot("break");
    private final Slot videos = new Slot("video");
    private final Slot banners = new Slot("banner");

    // Unity passes a treatment, never the selected age range. Unknown values fail closed.
    public HuehopAds(Activity activity, String target, String treatment) {
        this.activity = activity;
        this.target = target;
        adult = "adult".equals(treatment);
        family = "family".equals(treatment);
    }

    private boolean accepts(String action) {
        return adult || "dispose".equals(action) || (family && ("start".equals(action) ||
                "banner".equals(action) || "pause".equals(action)));
    }

    public void command(String action, int value, int extra) {
        main.post(() -> {
            if (disposed || !accepts(action)) return;
            try {
                switch (action) {
                    case "start":
                        if (!alive() || consent != null) return;
                        consent = UserMessagingPlatform.getConsentInformation(activity);
                        // UMP does not forward this flag to Mobile Ads. Also set CHILD before initialization.
                        consent.requestConsentInfoUpdate(activity, new ConsentRequestParameters.Builder()
                            .setTagForUnderAgeOfConsent(family).build(),
                            this::updateConsent, error -> {
                                if (!alive()) return;
                                // A previous session's consent is insufficient on a shared device.
                                Log.w(TAG, "Consent refresh failed");
                                consentRefreshed = false;
                                checkPrivacy();
                            });
                        break;
                    case "banner":
                        if (room != value || inset != extra) {
                            room = value;
                            inset = extra;
                            updateBanner();
                        }
                        break;
                    case "pause":
                        paused = value != 0;
                        updateBanner();
                        if (!paused) prepare();
                        break;
                    case "consent": case "privacy":
                        openForm(action.equals("privacy"), value);
                        break;
                    case "break": case "video":
                        show(action.equals("video"), value);
                        break;
                    case "dispose":
                        disposed = true;
                        main.removeCallbacksAndMessages(null);
                        clear();
                        form = null;
                        break;
                }
            } catch (RuntimeException error) {
                if ("consent".equals(action) || "privacy".equals(action)) consentRefreshed = false;
                Log.e(TAG, action, error);
                if (value > 0 && !action.equals("banner") && !action.equals("pause"))
                    finish(value);
            }
        });
    }

    private boolean alive() {
        return (family || adult) && !disposed && !activity.isFinishing() && !activity.isDestroyed();
    }

    private void send(String message) {
        if (alive()) UnityPlayer.UnitySendMessage(target, "OnAdEvent", message);
    }

    private void checkPrivacy() {
        if (!adult) return;
        boolean required = consent.getPrivacyOptionsRequirementStatus()
            == ConsentInformation.PrivacyOptionsRequirementStatus.REQUIRED;
        send("privacy:" + (required ? 1 : 0));
    }

    private void updateConsent() {
        if (!alive()) return;
        if (family) {
            // Never ask minors for ad consent or reuse a previously obtained adult decision.
            consentRefreshed = consent.getConsentStatus() == ConsentInformation.ConsentStatus.NOT_REQUIRED
                && consent.getPrivacyOptionsRequirementStatus() != ConsentInformation.PrivacyOptionsRequirementStatus.REQUIRED;
            prepare();
            return;
        }
        consentRefreshed = true;
        checkPrivacy();
        if (consent.getConsentStatus() == ConsentInformation.ConsentStatus.REQUIRED) {
            // Unity will open it at a safe boundary, never in a timed round.
            UserMessagingPlatform.loadConsentForm(activity, loaded -> {
                if (!alive()) return;
                form = loaded;
                send("consent:1");
            }, error -> {
                consentRefreshed = false;
                Log.w(TAG, "Consent form unavailable");
            });
        } else {
            prepare();
        }
    }

    private void openForm(boolean privacy, int token) {
        if (!alive() || consent == null || busy || (!privacy && form == null)) {
            send("closed:" + token);
            return;
        }
        busy = true;
        clear();
        send("shown:" + token);
        ConsentForm.OnConsentFormDismissedListener done = error -> {
            if (!alive()) return;
            if (error != null) {
                consentRefreshed = false;
                Log.w(TAG, "Privacy update failed");
            }
            checkPrivacy();
            finish(token);
        };
        ConsentForm loaded = form;
        form = null;
        if (privacy) UserMessagingPlatform.showPrivacyOptionsForm(activity, done);
        else loaded.show(activity, done);
    }

    private boolean allowed() {
        if (!alive() || paused || busy || !consentRefreshed || form != null || consent == null) return false;
        int state = consent.getConsentStatus();
        if (family) return state == ConsentInformation.ConsentStatus.NOT_REQUIRED && consent.canRequestAds()
            && consent.getPrivacyOptionsRequirementStatus() != ConsentInformation.PrivacyOptionsRequirementStatus.REQUIRED;
        return (state == ConsentInformation.ConsentStatus.OBTAINED ||
            state == ConsentInformation.ConsentStatus.NOT_REQUIRED) && consent.canRequestAds();
    }

    RequestConfiguration adConfiguration() {
        return new RequestConfiguration.Builder()
            .setAgeRestrictedTreatment(adult ? AgeRestrictedTreatment.UNSPECIFIED : AgeRestrictedTreatment.CHILD)
            .setMaxAdContentRating(RequestConfiguration.MAX_AD_CONTENT_RATING_G)
            .setPublisherPrivacyPersonalizationState(RequestConfiguration.PublisherPrivacyPersonalizationState.DISABLED)
            .build();
    }

    private static AdRequest adRequest() {
        Bundle extras = new Bundle();
        extras.putInt("npa", 1);
        return new AdRequest.Builder().addNetworkExtrasBundle(AdMobAdapter.class, extras).build();
    }

    private void prepare() {
        if (!allowed()) return;
        if (!initialized) {
            if (initializing) return;
            // The SDK can preload during initialize. Apply the global limits first.
            initializing = true;
            try {
                MobileAds.setRequestConfiguration(adConfiguration());
                MobileAds.disableMediationAdapterInitialization(activity.getApplicationContext());
            } catch (RuntimeException e) {
                Log.w(TAG, "Ads disabled: configuration failed");
                return;
            }
            new Thread(() -> {
                try {
                    if (disposed) return;
                    MobileAds.initialize(activity.getApplicationContext(), status -> main.post(() -> {
                        if (!alive()) return;
                        // This API requires an initialized SDK. Do not request ads if disabling it fails.
                        try {
                            if (!MobileAds.putPublisherFirstPartyIdEnabled(false)) {
                                Log.w(TAG, "Ads disabled: publisher ID preference could not be saved");
                                return;
                            }
                        } catch (RuntimeException e) {
                            Log.w(TAG, "Ads disabled: publisher ID configuration failed");
                            return;
                        }
                        initialized = true;
                        Log.i(TAG, "SDK ready");
                        prepare();
                    }));
                } catch (RuntimeException error) {
                    Log.e(TAG, "Initialization failed", error);
                    main.post(() -> initializing = false);
                }
            }, TAG).start();
            return;
        }
        updateBanner();
        if (adult) {
            loadBreak();
            loadVideo();
        }
    }

    private void clear() {
        generation++;
        removeBanner();
        interstitial = null;
        rewarded = null;
        videos.reset();
        breaks.reset();
        banners.reset();
    }

    private final class Slot {
        final String name;
        boolean loading;
        long expires, retryAt;
        int failures;

        Slot(String name) { this.name = name; }

        boolean begin() {
            if (!allowed() || !initialized || loading || retryAt > SystemClock.elapsedRealtime()) return false;
            loading = true;
            return true;
        }

        boolean fresh() { return expires > SystemClock.elapsedRealtime(); }

        void loaded() {
            loading = false;
            failures = 0;
            expires = SystemClock.elapsedRealtime() + TTL;
            Log.i(TAG, name + " ready");
            if (!name.equals("banner")) {
                send(name + ":1");
                main.postDelayed(HuehopAds.this::prepare, TTL + 100);
            }
        }

        void failed(LoadAdError error) {
            Log.i(TAG, name + " load failed " + error.getCode() + ": " + error.getMessage());
            loading = false;
            long wait = 30000L << Math.min(3, failures++);
            retryAt = SystemClock.elapsedRealtime() + wait;
            main.postDelayed(HuehopAds.this::prepare, wait + 100);
        }

        void reset() {
            expires = retryAt = 0;
            loading = false;
            failures = 0;
            if (!name.equals("banner")) send(name + ":0");
        }
    }

    private void removeBanner() {
        if (banner == null) return;
        AdView old = banner;
        banner = null;
        if (old.getParent() instanceof ViewGroup) ((ViewGroup) old.getParent()).removeView(old);
        old.destroy();
    }

    private void updateBanner() {
        if (!initialized || !allowed() || room <= 0) {
            if (banner != null && banner.getVisibility() == View.VISIBLE) {
                banner.setVisibility(View.INVISIBLE);
                banner.pause();
            }
            return;
        }
        float density = activity.getResources().getDisplayMetrics().density;
        int width = activity.getWindow().getDecorView().getWidth();
        if (width / density < 320) {
            removeBanner();
            banners.reset();
            return;
        }
        AdSize size = AdSize.getLargeAnchoredAdaptiveBannerAdSize(activity, (int)(width / density));
        // Keep the space above the ad clear even on shorter phones.
        if (size.getHeightInPixels(activity) + Math.round(26 * density) > room)
            size = AdSize.BANNER;
        int height = size.getHeightInPixels(activity);
        if (height <= 0 || height + Math.round(26 * density) > room) {
            removeBanner();
            banners.reset();
            return;
        }
        if (banner != null && !size.equals(banner.getAdSize())) {
            removeBanner();
            banners.reset();
        }
        if (banner == null) {
            if (!banners.begin()) return;
            AdView ad = new AdView(activity);
            banner = ad;
            ad.setAdSize(size);
            ad.setAdUnitId(AdUnits.BANNER);
            ad.setAdListener(new AdListener() {
                @Override public void onAdLoaded() {
                    if (ad == banner) banners.loaded();
                }
                @Override public void onAdFailedToLoad(LoadAdError error) {
                    if (ad != banner) return;
                    removeBanner();
                    banners.failed(error);
                }
            });
            activity.addContentView(ad, bannerLayout(height));
            ad.loadAd(adRequest());
        } else {
            banner.setLayoutParams(bannerLayout(height));
            banner.setVisibility(View.VISIBLE);
            banner.resume();
        }
    }

    private FrameLayout.LayoutParams bannerLayout(int height) {
        FrameLayout.LayoutParams params = new FrameLayout.LayoutParams(ViewGroup.LayoutParams.WRAP_CONTENT,
            height, Gravity.BOTTOM | Gravity.CENTER_HORIZONTAL);
        params.bottomMargin = inset;
        return params;
    }

    private void loadBreak() {
        if (interstitial != null && breaks.fresh()) return;
        if (!breaks.begin()) return;
        int epoch = generation;
        interstitial = null;
        send("break:0");
        InterstitialAd.load(activity, AdUnits.INTERSTITIAL, adRequest(),
            new InterstitialAdLoadCallback() {
                @Override public void onAdLoaded(InterstitialAd ad) {
                    if (epoch != generation) return;
                    interstitial = ad;
                    breaks.loaded();
                }
                @Override public void onAdFailedToLoad(LoadAdError error) {
                    if (epoch == generation) breaks.failed(error);
                }
            });
    }

    private void loadVideo() {
        if (rewarded != null && videos.fresh()) return;
        if (!videos.begin()) return;
        int epoch = generation;
        rewarded = null;
        send("video:0");
        RewardedAd.load(activity, AdUnits.REWARDED, adRequest(),
            new RewardedAdLoadCallback() {
                @Override public void onAdLoaded(RewardedAd ad) {
                    if (epoch != generation) return;
                    rewarded = ad;
                    videos.loaded();
                }
                @Override public void onAdFailedToLoad(LoadAdError error) {
                    if (epoch == generation) videos.failed(error);
                }
            });
    }

    private void show(boolean video, int token) {
        if (!adult) return;
        boolean available = video ? rewarded != null && videos.fresh() : interstitial != null && breaks.fresh();
        if (!allowed() || !available) {
            send("closed:" + token);
            prepare();
            return;
        }
        busy = true;
        updateBanner();
        FullScreenContentCallback events = new FullScreenContentCallback() {
            @Override public void onAdShowedFullScreenContent() { send("shown:" + token); }
            @Override public void onAdDismissedFullScreenContent() { finish(token); }
            @Override public void onAdFailedToShowFullScreenContent(AdError error) {
                Log.w(TAG, "Show failed: " + error.getCode());
                finish(token);
            }
        };
        if (video) {
            RewardedAd ad = rewarded;
            rewarded = null;
            videos.reset();
            ad.setFullScreenContentCallback(events);
            ad.show(activity, reward -> send("earned:" + token));
        } else {
            InterstitialAd ad = interstitial;
            interstitial = null;
            breaks.reset();
            ad.setFullScreenContentCallback(events);
            ad.show(activity);
        }
    }

    private void finish(int token) {
        busy = false;
        send("closed:" + token);
        prepare();
    }
}
