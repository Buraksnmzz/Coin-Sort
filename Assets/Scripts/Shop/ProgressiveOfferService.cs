using System;
using General;
using IAP;
using SavedData;
using UI.Settings;

namespace Shop
{
    public class ProgressiveOfferService
    {
        private const int FirstTier = 1;
        private const int LastTier = 6;
        private static readonly TimeSpan RepeatInterval = TimeSpan.FromHours(12);
        private static readonly string[] ProductIdsByTier =
        {
            ProductIds.ProgressiveTier1,
            ProductIds.ProgressiveTier2,
            ProductIds.ProgressiveTier3,
            ProductIds.ProgressiveTier4,
            ProductIds.ProgressiveTier5,
            ProductIds.ProgressiveTier6
        };

        private readonly ISavedDataService _savedDataService = ServiceLocator.GetService<ISavedDataService>();
        private readonly IIAPService _iapService = ServiceLocator.GetService<IIAPService>();

        public static bool IsProgressiveProduct(string productId)
        {
            return Array.IndexOf(ProductIdsByTier, productId) >= 0;
        }

        public bool TryGetAvailableOffer(out string productId, out TimeSpan remaining)
        {
            var now = DateTime.Now;
            var weekStart = GetWeekStart(now);
            remaining = TimeZoneInfo.ConvertTimeToUtc(weekStart.AddDays(7)) - DateTime.UtcNow;
            productId = null;
            var settings = _savedDataService.GetModel<SettingsModel>();
            if (!_iapService.IsInitialized || !_iapService.IsPurchased(ProductIds.WelcomeOffer) ||
                now < weekStart.AddDays(5) ||
                settings.ProgressiveOfferPurchasedWeekendTicks == weekStart.Ticks)
                return false;

            AdvanceToWeekend(settings, weekStart);
            productId = ProductIdsByTier[settings.ProgressiveOfferTier - FirstTier];
            return true;
        }

        public bool ShouldShowAutomatically(string productId)
        {
            if (!TryGetAvailableOffer(out var currentProductId, out _) || currentProductId != productId)
                return false;

            var lastShown = _savedDataService.GetModel<SettingsModel>().ProgressiveOfferLastShownUtcTicks;
            return lastShown == 0 || DateTime.UtcNow - new DateTime(lastShown, DateTimeKind.Utc) >= RepeatInterval;
        }

        public void MarkShown()
        {
            var settings = _savedDataService.GetModel<SettingsModel>();
            settings.ProgressiveOfferLastShownUtcTicks = DateTime.UtcNow.Ticks;
            _savedDataService.SaveData(settings);
        }

        public void RecordPurchase(string productId)
        {
            if (!TryGetAvailableOffer(out var currentProductId, out _) || productId != currentProductId)
                throw new InvalidOperationException($"Progressive offer is not available for purchase: {productId}");

            var settings = _savedDataService.GetModel<SettingsModel>();
            settings.ProgressiveOfferPurchasedWeekendTicks = GetWeekStart(DateTime.Now).Ticks;
            _savedDataService.SaveData(settings);
        }

        private void AdvanceToWeekend(SettingsModel settings, DateTime weekStart)
        {
            if (settings.ProgressiveOfferLastWeekendTicks == 0)
            {
                settings.ProgressiveOfferTier = FirstTier;
            }
            else if (weekStart.Ticks > settings.ProgressiveOfferLastWeekendTicks)
            {
                var elapsedWeekends = (int)((weekStart.Ticks - settings.ProgressiveOfferLastWeekendTicks) / TimeSpan.TicksPerDay / 7);
                var purchasedLastWeekend = settings.ProgressiveOfferPurchasedWeekendTicks == settings.ProgressiveOfferLastWeekendTicks;
                var nextTier = settings.ProgressiveOfferTier + (purchasedLastWeekend ? 1 : -1) - (elapsedWeekends - 1);
                settings.ProgressiveOfferTier = Math.Max(FirstTier, Math.Min(LastTier, nextTier));
            }
            else
            {
                return;
            }

            settings.ProgressiveOfferLastWeekendTicks = weekStart.Ticks;
            _savedDataService.SaveData(settings);
        }

        private static DateTime GetWeekStart(DateTime localNow)
        {
            var daysSinceMonday = ((int)localNow.DayOfWeek + 6) % 7;
            var monday = localNow.Date.AddDays(-daysSinceMonday).AddHours(10);
            return localNow < monday ? monday.AddDays(-7) : monday;
        }
    }
}
