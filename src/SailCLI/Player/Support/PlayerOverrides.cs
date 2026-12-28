// Restores the original needs switch and movement multiplier when a session ends.
namespace SailCLI.Player
{
    internal static class PlayerOverrides
    {
        private static PlayerNeeds needs;
        private static bool originalGodMode;
        private static OVRPlayerController controller;
        private static float originalSpeed;

        public static bool TrySetNeedsDecay(bool enabled)
        {
            if (!PlayerNeeds.instance)
                return false;
            if (needs != PlayerNeeds.instance)
            {
                needs = PlayerNeeds.instance;
                originalGodMode = needs.godMode;
            }
            needs.godMode = !enabled;
            return true;
        }

        public static bool TrySetWalkSpeed(float speed)
        {
            if (!Refs.ovrController)
                return false;
            if (controller != Refs.ovrController)
            {
                controller = Refs.ovrController;
                controller.GetMoveScaleMultiplier(ref originalSpeed);
            }
            controller.SetMoveScaleMultiplier(speed);
            return true;
        }

        public static void Reset()
        {
            if (needs)
                needs.godMode = originalGodMode;
            if (controller)
                controller.SetMoveScaleMultiplier(originalSpeed);
            needs = null;
            controller = null;
        }
    }
}
