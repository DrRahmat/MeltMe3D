using System;
using UnityEngine;

namespace MeltMe.Monetization
{
    /// <summary>
    /// Clean abstraction layer for Android monetization (Google AdMob + Google Play Billing).
    /// Swap the simulated callbacks below with the real SDK calls before Play Store submission.
    /// </summary>
    public static class MonetizationHooks
    {
        public static void ShowRewardedAd(string placementId, Action<bool> onCompleted)
        {
            Debug.Log($"[Monetization] Rewarded ad requested: {placementId}");
            // TODO: Integrate GoogleMobileAds RewardedAd here.
            // Editor/dev fallback grants reward immediately so revive flow is testable.
            onCompleted?.Invoke(true);
        }

        public static void ShowInterstitialIfAllowed()
        {
            if (Core.SaveSystem.Data.adsRemoved)
                return;

            Debug.Log("[Monetization] Interstitial ad checkpoint.");
            // TODO: Integrate GoogleMobileAds InterstitialAd here.
        }

        public static void PurchaseRemoveAds(Action<bool> onCompleted)
        {
            Debug.Log("[Monetization] Purchase Remove Ads requested.");
            // TODO: Integrate Unity IAP / Google Play Billing product 'remove_ads'.
            Core.SaveSystem.Data.adsRemoved = true;
            Core.SaveSystem.Save();
            onCompleted?.Invoke(true);
        }

        public static void PurchaseSkinPack(string productId, Action<bool> onCompleted)
        {
            Debug.Log($"[Monetization] Purchase cosmetic pack requested: {productId}");
            // TODO: Integrate Unity IAP / Google Play Billing here.
            onCompleted?.Invoke(false);
        }
    }
}
