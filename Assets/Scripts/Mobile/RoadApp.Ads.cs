using System;
using System.Collections;
using RenkYolu.Campaign;
using UnityEngine;
using UnityEngine.Scripting;
using UnityEngine.UI;

namespace RenkYolu.Mobile
{
    public sealed partial class RoadApp
    {
        internal readonly RoadAdCadence Cadence = new RoadAdCadence();
        internal Action<string, int, int> AdCommand;
        private bool breakReady, videoReady, needsConsent, privacyRequired;
        private int bannerRoom, bannerInset, requestId;
        private bool reserveBanner, previousAudioPause, displayed, granted;
        private float waiting;
        private string activeAd;
        private Action<bool> onFinished;
        private int memorySeconds;
        private bool CanRequestAds => (AdultPlayer || FamilyPlayer) && adsAllowed && !AdFree;
        private bool CanReserveBanner => CanRequestAds && (Application.platform == RuntimePlatform.Android
            ? Application.internetReachability != NetworkReachability.NotReachable : AdCommand != null);
        // The only modal with its own reserved banner area is a first win for a family player.
        private int VisibleBannerRoom => CanRequestAds && (modal == null ||
            (FamilyPlayer && phase == Phase.Result && returnToResult == null)) ? bannerRoom : 0;

#if UNITY_ANDROID && !UNITY_EDITOR
        private AndroidJavaObject platform;

        private IEnumerator Start()
        {
            // Let the first interactive frame reach the display before touching the SDK.
            yield return null;
            Debug.Log("Huehop first home frame");
            StartBilling();
        }

        private void StartAds()
        {
            if (!CanRequestAds || platform != null) return;
            try
            {
                using var unity = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using var activity = unity.GetStatic<AndroidJavaObject>("currentActivity");
                platform = new AndroidJavaObject("com.cankirkgz.huehop.HuehopAds", activity, gameObject.name,
                    FamilyPlayer ? "family" : "adult");
                AdCommand = (command, value, extra) => platform.Call("command", command, value, extra);
                SendAdCommand("start");
                SendAdCommand("banner", VisibleBannerRoom, bannerInset);
            }
            catch (AndroidJavaException error)
            {
                Debug.LogWarning("AdMob unavailable. " + error.Message);
            }
        }

        private void OnDestroy()
        {
            SendBilling("dispose");
            store?.Dispose();
            SendAdCommand("dispose");
            platform?.Dispose();
            if (activeAd != null) AudioListener.pause = previousAudioPause;
        }
#endif

        private bool SendAdCommand(string command, int value = 0, int extra = 0)
        {
            if (AdCommand == null || (!AdultPlayer && !FamilyPlayer)) return false;
            if (FamilyPlayer && command != "start" && command != "banner" && command != "pause" &&
                command != "dispose") return false;
            try
            {
                AdCommand(command, value, extra);
                return true;
            }
            catch (AndroidJavaException error)
            {
                Debug.LogWarning("AdMob command failed. " + error.Message);
                return false;
            }
        }

        private void UpdateBanner(ref Rect area)
        {
            int room = reserveBanner ? Mathf.CeilToInt(Mathf.Min(area.height * .15f, area.width * .28f)) : 0;
            int inset = Mathf.RoundToInt(area.yMin);
            area.yMin += room;
            if (bannerRoom == room && bannerInset == inset) return;
            bannerRoom = room;
            bannerInset = inset;
            SendAdCommand("banner", VisibleBannerRoom, inset);
        }

        private bool UpdateAds()
        {
            if (suspended) return true;
            if (activeAd != null)
            {
                // A missing native response must not trap the player on the results screen.
                if (!displayed && (waiting += Mathf.Min(Time.unscaledDeltaTime, .5f)) >= 10)
                    FinishAd();
                return true;
            }
            if (AdultPlayer && !InDemo && needsConsent && phase == Phase.Home && modal == null)
            {
                needsConsent = false;
                OpenAd("consent", null);
                return true;
            }
            if (AdultPlayer && !AdFree && modal == null && phase != Phase.Home && phase != Phase.Result &&
                CurrentRound.Mode == RoadMode.Campaign && Difficulty.Level == progress.unlocked)
                Cadence.Play(PlayDelta);
            return false;
        }

        private void OpenAd(string format, Action<bool> finished)
        {
            if (!AdultPlayer) { finished?.Invoke(false); return; }
            if (activeAd != null) return;
            activeAd = format;
            onFinished = finished;
            displayed = granted = false;
            waiting = 0;
            previousAudioPause = AudioListener.pause;
            AudioListener.pause = true;
            canvas.GetComponent<GraphicRaycaster>().enabled = false;
            if (!SendAdCommand(format, ++requestId)) FinishAd();
        }

        private void FinishAd()
        {
            if (activeAd == null) return;
            holdThroughFrame = Time.frameCount + 1;
            activeAd = null;
            AudioListener.pause = previousAudioPause;
            canvas.GetComponent<GraphicRaycaster>().enabled = true;
            var done = onFinished;
            onFinished = null;
            done?.Invoke(granted);
        }

        // Only the SDK's earned callback for this exact video may credit a reward.
        [Preserve]
        public void OnAdEvent(string message)
        {
            if (!AdultPlayer) return;
            if (packs.Contains(RoadShop.AdFree) && activeAd == null) return;
            int split = message.IndexOf(':');
            if (split < 1 || !int.TryParse(message.Substring(split + 1), out int value)) return;
            string kind = message.Substring(0, split);
            switch (kind)
            {
                case "consent": needsConsent = value == 1; return;
                case "privacy": privacyRequired = value == 1; return;
                case "break": breakReady = value == 1; return;
                case "video":
                    videoReady = value == 1;
                    if (refreshShop == ShowShop) shopDirty = true;
                    return;
            }

            if (activeAd == null || value != requestId) return;
            if (kind == "shown" && !displayed)
            {
                displayed = true;
                if (activeAd == "break") Cadence.InterstitialShown();
            }
            if (kind == "earned" && activeAd == "video" && !granted)
            {
                RefreshDay();
                granted = stampTarget == null ? progress.ClaimVideo() : progress.Stamp(stampTarget);
                if (granted) SaveProgress();
            }
            if (kind == "closed") FinishAd();
        }

        private void NextLevel(int number, bool due)
        {
            if (activeAd != null) return;
            if (!AdultPlayer || AdFree || !due || !breakReady)
            {
                StartLevel(number);
                return;
            }
            breakReady = false;
            OpenAd("break", _ => StartLevel(number));
        }

        private void VideoOffer(RectTransform card, Action waiveBreak)
        {
            RectTransform offer = theme.Box(card, "Video reward", 27, card.rect.height - 137, 414, 114,
                RoadTheme.Background, 23).rectTransform;
            string title = (AdFree ? T("Collect", "Забрать", "Abholen", "Recoger", "Topla") : T("Watch ad", "Смотреть рекламу", "Werbespot", "Ver anuncio", "Reklam izle")) + "   +" + RoadProgress.VideoCrystals +
                T(" crystals", " кристалла", " Kristalle", " cristales", " kristal");
            string seconds = "+" + RoadProgress.MemoryBonusSeconds + T("s to memorize your next timed board", " с на запоминание в игре на время", " s zum Merken im nächsten Zeitspiel", " s para memorizar el próximo tablero con reloj", " sn ek ezber süresi (sonraki süreli tur)");
            Button watch = theme.Button(offer, title, 9, 8, 396, 59, RoadTheme.Mint, RoadTheme.Ink, null, "play");
            if (language != RoadLanguage.English)
                watch.GetComponentInChildren<Text>().resizeTextMaxSize = 18;
            Text detail = Label(offer, seconds, 9, 70, 396, 34, 17, RoadTheme.Cream, theme.Bold, TextAnchor.MiddleCenter);
            FitNumber(detail, 14);
            watch.onClick.AddListener(() =>
            {
                if (activeAd != null || !watch.interactable) return;
                watch.interactable = false;
                waiveBreak();
                if (!InDemo) Cadence.ResetBreak();
                if (AdFree)
                {
                    bool claimed = progress.ClaimVideo();
                    if (claimed) SaveProgress();
                    Feedback(claimed);
                }
                else if (videoReady)
                {
                    videoReady = false;
                    OpenAd("video", Feedback);
                }
                else Feedback(false);
            });

            void Feedback(bool success)
            {
                watch.gameObject.SetActive(false);
                theme.Icon(offer, success ? "gem" : "close", 31, 26, 39, success ? RoadTheme.Mint : RoadTheme.Muted);
                string result = success ? T("+3 crystals collected!", "+3 кристалла получено!", "+3 Kristalle gesammelt!", "¡Has ganado 3 cristales!", "+3 kristal kazandın!") :
                    T("No reward this time", "Награда не получена", "Diesmal keine Belohnung", "Esta vez no hay premio", "Bu kez ödül yok");
                FitNumber(Label(offer, result, 82, 15, 307, 54, 23, RoadTheme.Cream, theme.Bold), 16);
                if (!success)
                    detail.text = T("Continue playing whenever you're ready.", "Можно продолжить игру.", "Spiel weiter, wenn du bereit bist.", "Sigue jugando cuando quieras.", "Hazır olduğunda oyuna devam edebilirsin.");
            }
        }
    }
}
