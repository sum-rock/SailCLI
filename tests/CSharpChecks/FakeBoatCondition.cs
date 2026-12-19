// Models a boat with independently configurable damage, capacity and purchase support.
using SailCLI.Boat;

namespace SailCLI.Tests
{
    internal sealed class FakeBoatCondition : IBoatCondition
    {
        public string Label => "Test boat";
        public bool HasDamageModel { get; set; } = true;
        public bool Sunk { get; set; }
        public float Damage { get; set; } = 0.25f;
        public float Water { get; set; } = 0.5f;
        public float Capacity { get; set; } = 200f;
        public bool Purchasable { get; set; } = true;
        public bool Owned { get; private set; }

        public bool TrySetOwned(bool owned)
        {
            if (!Purchasable)
                return false;
            Owned = owned;
            return true;
        }
    }
}
