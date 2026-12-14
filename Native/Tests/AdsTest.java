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
    private boolean failure, permit = true;
    private int status = ConsentStatus.NOT_REQUIRED;
    public boolean canRequestAds() { return permit; }
    public int getConsentStatus() { return status; }
    public PrivacyOptionsRequirementStatus getPrivacyOptionsRequirementStatus() {
        return PrivacyOptionsRequirementStatus.NOT_REQUIRED;
    }
    public boolean isConsentFormAvailable() { return false; }
    public void reset() { throw new AssertionError("Consent was reset"); }
    public void requestConsentInfoUpdate(Activity activity, ConsentRequestParameters params,
            OnConsentInfoUpdateSuccessListener ok, OnConsentInfoUpdateFailureListener failed) {
        if (params.isTagForUnderAgeOfConsent()) throw new AssertionError("Adult incorrectly tagged");
        if (failure) failed.onConsentInfoUpdateFailure(null);
        else ok.onConsentInfoUpdateSuccess();
    }

    private static void require(boolean condition, String message) {
        if (!condition) throw new AssertionError(message);
    }

    public static void main(String[] args) throws Exception {
        RequestConfiguration config = HuehopAds.adConfiguration();
        require(RequestConfiguration.MAX_AD_CONTENT_RATING_G.equals(config.getMaxAdContentRating()), "Rating");
        require(config.getPublisherPrivacyPersonalizationState() ==
                RequestConfiguration.PublisherPrivacyPersonalizationState.DISABLED, "Personalization");
        require(config.getAgeRestrictedTreatment() == AgeRestrictedTreatment.UNSPECIFIED, "Unexpected age tag");

        Method allowed = HuehopAds.class.getDeclaredMethod("allowed");
        allowed.setAccessible(true);
        AdsTest consent = new AdsTest();
        UserMessagingPlatform.current = consent;
        Activity activity = new Activity();
        HuehopAds blocked = new HuehopAds(activity, "test", false);
        for (String command : new String[]{"start", "pause", "banner", "privacy", "consent", "break", "video", "dispose"})
            blocked.command(command, 1, 0);
        require(UserMessagingPlatform.lookups == 0 && !(boolean)allowed.invoke(blocked), "Unscreened SDK access");

        HuehopAds stale = new HuehopAds(activity, "test", true);
        consent.failure = true;
        stale.command("start", 0, 0);
        require(UserMessagingPlatform.lookups == 1 && !(boolean)allowed.invoke(stale), "Stale UMP consent");

        HuehopAds adult = new HuehopAds(activity, "test", true);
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
        System.out.println("Ads age, consent, rating and privacy checks passed.");
    }
}
