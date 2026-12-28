// Maps a clear point on the boat's walk collider to the corresponding world deck.
using SailCLI.Util;
using UnityEngine;

namespace SailCLI.Player
{
    internal static class BoatBoarding
    {
        public static ConsoleLine Board(BoatRefs boat, int index)
        {
            var damage = boat.GetComponent<BoatDamage>();
            if (damage && damage.sunk)
                return ConsoleLine.Error($"Boat {index} has sunk.");
            if (
                GameState.currentBoat
                && GameState.currentBoat.GetComponentInParent<BoatRefs>() == boat
            )
                return $"Already aboard boat {index}.";
            var visibility = new BoatVisibility(boat);
            return visibility.WithActiveBoat(() => BoardActiveBoat(boat, index));
        }

        private static ConsoleLine BoardActiveBoat(BoatRefs boat, int index)
        {
            var model = boat.boatModel;
            var walk = boat.walkCol;
            foreach (var embark in boat.GetComponentsInChildren<BoatEmbarkCollider>())
            {
                if (!embark.walkCollider || !embark.walkCollider.gameObject.activeInHierarchy)
                    continue;
                model = embark.GetMeshParent();
                walk = embark.walkCollider;
                break;
            }
            if (!model || !model.gameObject.activeInHierarchy)
                return ConsoleLine.Error($"Boat {index} has no active model.");
            if (!walk || !walk.gameObject.activeInHierarchy)
                return ConsoleLine.Error($"Boat {index} has no active walk collider.");

            Physics.SyncTransforms();
            var controller = Refs.charController;
            var forward = Vector3.ProjectOnPlane(model.forward, Vector3.up);
            if (
                forward.sqrMagnitude < 0.001f
                || Vector3.Angle(model.up, Vector3.up) > controller.slopeLimit
            )
                return ConsoleLine.Error($"Boat {index} is tilted too far to board.");
            var rotation = Quaternion.LookRotation(forward);
            foreach (float z in new[] { 0f, -1f, 1f, -2f, 2f, -3f, 3f })
            foreach (float x in new[] { 0f, -0.6f, 0.6f })
            {
                var origin = walk.TransformPoint(new Vector3(x, 5f, z));
                foreach (
                    var hit in Physics.RaycastAll(
                        origin,
                        -walk.up,
                        6f,
                        Physics.AllLayers,
                        QueryTriggerInteraction.Ignore
                    )
                )
                {
                    if (
                        !hit.collider.transform.IsChildOf(walk)
                        || Vector3.Angle(hit.normal, walk.up) > controller.slopeLimit
                    )
                        continue;
                    var feet = hit.point + walk.up * (controller.skinWidth + 0.05f);
                    if (
                        Physics.CheckCapsule(
                            feet + walk.up * controller.radius,
                            feet + walk.up * (controller.height - controller.radius),
                            controller.radius,
                            Physics.DefaultRaycastLayers,
                            QueryTriggerInteraction.Ignore
                        )
                    )
                        continue;

                    var center = feet + walk.up * (controller.height * 0.5f);
                    var position =
                        model.TransformPoint(walk.InverseTransformPoint(center))
                        - rotation * controller.center;
                    if (PlayerPlacement.Move(position, rotation) == Placement.CannotDisembark)
                        return ConsoleLine.Error(
                            "Could not disembark. Leave the boat and try again."
                        );
                    return $"Moved to boat {index} ({boat.name}).";
                }
            }
            return ConsoleLine.Error($"No clear deck space on boat {index}.");
        }
    }
}
