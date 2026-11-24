using General.EventDispatcher;

namespace OutOfMoves
{
    public class ShuffleBoardSignal : ISignal
    {
        public bool IsFree { get; }

        public ShuffleBoardSignal(bool isFree = false)
        {
            IsFree = isFree;
        }
    }
}
