namespace Booster
{
    public readonly struct BoosterUnlockData
    {
        public BoosterType BoosterType { get; }

        public BoosterUnlockData(BoosterType boosterType)
        {
            BoosterType = boosterType;
        }
    }
}
