using General.EventDispatcher;

namespace Booster
{
    public enum BoosterType
    {
        Shuffle,
        Hammer,
        Hand
    }

    public class BoosterAmountChangedSignal : ISignal
    {
    }
}
