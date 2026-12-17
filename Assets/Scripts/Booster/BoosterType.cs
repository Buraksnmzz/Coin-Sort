using General.EventDispatcher;

namespace Booster
{
    public enum BoosterType
    {
        Shuffle,
        Hammer,
        Hand,
        Swap
    }

    public class BoosterAmountChangedSignal : ISignal
    {
    }

    public sealed class BoosterUnlockClosedSignal : ISignal
    {
        public BoosterType BoosterType { get; }

        public BoosterUnlockClosedSignal(BoosterType boosterType)
        {
            BoosterType = boosterType;
        }
    }
}
