using SavedData;
using UnityEngine;

namespace UI.Settings
{
    public class SettingsModel: IModel
    {
        public bool IsHapticOn { get; set; } = true;
        public bool IsSoundOn { get; set; } = true;
        public bool IsMusicOn { get; set; } = true;
        public bool IsNoAds { get; set; }
        public bool WelcomeOfferPurchased { get; set; }
        public bool WelcomeOfferFirstShown { get; set; }
        public long LastWelcomeOfferShownUtcTicks { get; set; }
        public bool StarterOfferFirstShown { get; set; }
        public bool StarterOfferPurchased { get; set; }
        public int ProgressiveOfferTier { get; set; } = 1;
        public long ProgressiveOfferLastWeekendTicks { get; set; }
        public long ProgressiveOfferPurchasedWeekendTicks { get; set; }
        public long ProgressiveOfferLastShownUtcTicks { get; set; }
        public SystemLanguage CurrentLanguage { get; set; } = SystemLanguage.Unknown;
    }
}