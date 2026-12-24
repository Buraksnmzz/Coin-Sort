using IAP;

namespace Shop
{
    public class ShopNoAdsPack : ShopPackButton
    {
        protected override bool GrantsNoAds(CatalogProduct reward)
        {
            return true;
        }
    }
}
