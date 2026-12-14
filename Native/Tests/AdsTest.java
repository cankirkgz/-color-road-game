package com.cankirkgz.huehop;

import android.app.Activity;
import com.google.android.gms.ads.AgeRestrictedTreatment;
import com.google.android.gms.ads.RequestConfiguration;
import com.google.android.ump.ConsentInformation;
import com.google.android.ump.ConsentRequestParameters;
import com.google.android.ump.UserMessagingPlatform;
import java.lang.reflect.Method;

// Exercise the real bridge and Google request settings without connecting to an ad service.
public final class AdsTest implements ConsentInformation {
    private boolean failure, expectFamily, privacyRequired, permit = true;
    private int status = ConsentStatus.NOT_REQUIRED;
    public boolean canRequestAds() { return permit; }
    public int getConsentStatus() { return status; }
    public PrivacyOptionsRequirementStatus getPrivacyOptionsRequirementStatus() {
        return privacyRequired ? PrivacyOptionsRequirementStatus.REQUIRED : PrivacyOptionsRequirementStatus.NOT_REQUIRED;
    }
    public boolean isConsentFormAvailable() { return false; }
    public void reset() { throw new AssertionError("Consent was reset"); }
    public void requestConsentInfoUpdate(Activity activity, ConsentRequestParameters params,
            OnConsentInfoUpdateSuccessListener ok, OnConsentInfoUpdateFailureListener failed) {
        require(params.isTagForUnderAgeOfConsent() == expectFamily, "Unexpected UMP age treatment");
        if (failure) failed.onConsentInfoUpdateFailure(null);
        else ok.onConsentInfoUpdateSuccess();
    }

    private static void require(boolean condition, String message) {
        if (!condition) throw new AssertionError(message);
    }

    private static void verifyConfig(HuehopAds ads, AgeRestrictedTreatment age) {
        RequestConfiguration config = ads.adConfiguration();
        require(RequestConfiguration.MAX_AD_CONTENT_RATING_G.equals(config.getMaxAdContentRating()), "Rating");
        require(config.getPublisherPrivacyPersonalizationState() ==
                RequestConfiguration.PublisherPrivacyPersonalizationState.DISABLED, "Personalization");
        require(config.getAgeRestrictedTreatment() == age, "Unexpected age tag");
    }

    public static void main(String[] args) throws Exception {
        Method allowed = HuehopAds.class.getDeclaredMethod("allowed");
        allowed.setAccessible(true);
        AdsTest consent = new AdsTest();
        UserMessagingPlatform.current = consent;
        Activity activity = new Activity();
        HuehopAds blocked = new HuehopAds(activity, "test", "unknown");
        for (String command : new String[]{"start", "pause", "banner", "privacy", "consent", "break", "video", "dispose"})
            blocked.command(command, 1, 0);
        require(UserMessagingPlatform.lookups == 0 && !(boolean)allowed.invoke(blocked), "Unscreened SDK access");

        HuehopAds stale = new HuehopAds(activity, "test", "adult");
        consent.failure = true;
        stale.command("start", 0, 0);
        require(UserMessagingPlatform.lookups == 1 && !(boolean)allowed.invoke(stale), "Stale UMP consent");

        HuehopAds adult = new HuehopAds(activity, "test", "adult");
        verifyConfig(adult, AgeRestrictedTreatment.UNSPECIFIED);
        consent.failure = false;
        consent.permit = false;
        adult.command("start", 0, 0);
        require(!(boolean)allowed.invoke(adult), "UMP did not permit requests");
        consent.permit = true;
        consent.status = ConsentStatus.UNKNOWN;
        require(!(boolean)allowed.invoke(adult), "Unknown consent state");
        consent.status = ConsentStatus.REQUIRED;
        require(!(boolean)allowed.invoke(adult), "Consent still required");
        consent.status = ConsentStatus.OBTAINED;
        require((boolean)allowed.invoke(adult), "Adult with current consent blocked");
        adult.command("pause", 1, 0);
        require(!(boolean)allowed.invoke(adult), "Paused");
        adult.command("dispose", 0, 0);
        require(!(boolean)allowed.invoke(adult), "Disposed");
        consent.expectFamily = true;
        Method accepts = HuehopAds.class.getDeclaredMethod("accepts", String.class);
        accepts.setAccessible(true);
        for (int state : new int[]{ConsentStatus.UNKNOWN, ConsentStatus.REQUIRED, ConsentStatus.OBTAINED,
                ConsentStatus.NOT_REQUIRED}) {
            HuehopAds family = new HuehopAds(activity, "test", "family");
            verifyConfig(family, AgeRestrictedTreatment.CHILD);
            for (String command : new String[]{"break", "video", "privacy", "consent"})
                require(!(boolean)accepts.invoke(family, command), "Allowed " + command);
            require((boolean)accepts.invoke(family, "banner"), "Family banner blocked");
            // Keep the real SDK offline. Flip the simulated permission only after the callback.
            consent.permit = false;
            consent.status = state;
            family.command("start", 0, 0);
            require(!(boolean)allowed.invoke(family), "Family UMP refusal ignored");
            consent.permit = true;
            require((boolean)allowed.invoke(family) == (state == ConsentStatus.NOT_REQUIRED), "Family consent " + state);
            consent.privacyRequired = true;
            require(!(boolean)allowed.invoke(family), "Child would need privacy form");
            consent.privacyRequired = false;
            family.command("pause", 1, 0);
            require(!(boolean)allowed.invoke(family), "Family banner while paused");
            family.command("dispose", 0, 0);
        }
        consent.failure = true;
        HuehopAds offline = new HuehopAds(activity, "test", "family");
        offline.command("start", 0, 0);
        require(!(boolean)allowed.invoke(offline), "Stale child consent");
        System.out.println("Family banners, adult formats, consent, rating and privacy checks passed.");
    }
}
