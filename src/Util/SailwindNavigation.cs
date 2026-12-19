// Resolves scene targets and positions in the observer's floating-origin frame.
using System;
using SailCLI.Boat;
using UnityEngine;

namespace SailCLI.Util
{
    internal sealed partial class SailwindWorld
    {
        private static bool CanMoveNow =>
            PlayerPlacement.Available
            && !GameState.waitingForShift
            && !FloatingOriginManager.ShiftingThisFrame;

        private static Coordinates ObserverCoords()
        {
            var point = FloatingOriginManager.instance.GetGlobeCoords(
                Refs.observerMirror.transform
            );
            return new Coordinates(latitude: point.z, longitude: point.x);
        }

        private static Vector3 Destination(Coordinates coords)
        {
            // Derive the horizontal translation from the live observer, including any origin shift.
            var offset = coords.OffsetFrom(ObserverCoords());
            var position = Refs.observerMirror.transform.position;
            return new Vector3(position.x + offset.East, 0, position.z + offset.North);
        }

        public ConsoleLine GetCoordinates()
        {
            if (!Refs.observerMirror || !FloatingOriginManager.instance)
                return ConsoleLine.Error("Player coordinates are unavailable.");
            return $"Latitude and longitude: {ObserverCoords()}";
        }

        public ConsoleLine Measure(bool heading, string kind, string target)
        {
            if (!Refs.observerMirror)
                return ConsoleLine.Error("Player position is unavailable.");
            var destination = ResolveTarget(kind, target);
            if (!destination.HasValue)
                return ConsoleLine.Error($"Unknown {kind} {target}.");
            var delta = destination.Value - Refs.observerMirror.transform.position;
            return Coordinates.Reading(
                heading,
                east: delta.x,
                north: delta.z,
                timeScale: Sun.sun ? Sun.sun.initialTimescale : 0
            );
        }

        private Vector3? ResolveTarget(string kind, string target)
        {
            bool numeric = Movement.TryIndex(target, out int index);
            if (kind == "port")
            {
                if (Port.ports != null)
                    foreach (var port in Port.ports)
                        if (
                            port
                            && (
                                numeric
                                    ? port.portIndex == index
                                    : string.Equals(
                                        target,
                                        port.GetPortName(),
                                        StringComparison.OrdinalIgnoreCase
                                    )
                            )
                        )
                            return port.transform.position;
                return null;
            }
            if (kind == "boat")
            {
                if (
                    Movement.TryBoatId(this, target, out index)
                    && FindBoat(index, out var boat) == null
                )
                    return boat.transform.position;
                return null;
            }
            if (!numeric)
                return null;
            if (kind == "island" && index < IslandCount && Refs.islands[index])
            {
                var island = Refs.islands[index];
                var horizon = island.GetComponent<IslandHorizon>();
                return horizon ? horizon.GetPosition() : island.position;
            }
            return kind == "object" ? ObjectPosition(index) : null;
        }

        private static Vector3? ObjectPosition(int index)
        {
            var obj = SceneObject(index);
            if (!obj)
                return null;
            return obj.transform.position;
        }

        public ConsoleLine MovePlayerToObject(int index)
        {
            if (!CanMoveNow)
                return ConsoleLine.Error("Cannot move the player right now.");
            var position = ObjectPosition(index);
            if (!position.HasValue)
                return ConsoleLine.Error($"Unknown object {index}.");

            // A solid object's pivot can be inside its collider.
            return PlacePlayer(position.Value, $"Moved to object {index}.", clearanceSteps: 5);
        }

        public IIslandDestination[] SceneryAt(Coordinates coords, bool nearby)
        {
            if (!CanMoveNow || !FloatingOriginManager.instance || Refs.islands == null)
                return null;
            var target = Destination(coords);
            var scenery = new System.Collections.Generic.List<IIslandDestination>();
            foreach (var island in Refs.islands)
            {
                var horizon = island ? island.GetComponent<IslandHorizon>() : null;
                if (!horizon || horizon.islandIndex <= 0)
                    continue;
                var delta = horizon.GetPosition() - target;
                delta.y = 0;
                float radius = horizon.islandLoadDistance + (nearby ? BoatMove.NearbyRadius : 0f);
                if (delta.sqrMagnitude <= radius * radius)
                    scenery.Add(new CoordinateScenery(horizon));
            }
            return scenery.ToArray();
        }

        public ConsoleLine MoveBoat(int? boatId, Coordinates? destination, bool nearby)
        {
            if (!CanMoveNow || !FloatingOriginManager.instance)
                return ConsoleLine.Error("Cannot move the boat right now.");
            bool boarding = !destination.HasValue;
            if (boarding && GameState.currentBoat)
                return ConsoleLine.Error("Leave the current boat before bringing a boat here.");
            var error = SelectBoat(boatId, out var boat);
            if (error != null)
                return ConsoleLine.Error(error);
            var saved = boat ? boat.GetComponent<SaveableObject>() : null;
            if (!saved)
                return ConsoleLine.Error("No current or last boat. Specify a boat ID.");
            var target = boarding
                ? Refs.observerMirror.transform.position
                : Destination(destination.Value);
            return new BoatRelocation(boat, saved.sceneIndex, target, destination).Move(nearby);
        }

        public ConsoleLine MovePlayerUp(float meters)
        {
            if (!CanMoveNow)
                return ConsoleLine.Error("Cannot move the player right now.");
            var position = Refs.observerMirror.transform.position + Vector3.up * meters;
            return PlacePlayer(position, $"Moved up {meters} meters.");
        }

        public ConsoleLine MovePlayerTo(Coordinates coords)
        {
            if (!CanMoveNow || !FloatingOriginManager.instance)
                return ConsoleLine.Error("Cannot move the player right now.");
            Physics.SyncTransforms();
            var position = Destination(coords);
            position.y = 2f;
            if (
                Physics.Raycast(
                    position + Vector3.up * 1000f,
                    Vector3.down,
                    out var hit,
                    1002f,
                    Physics.DefaultRaycastLayers,
                    QueryTriggerInteraction.Ignore
                )
            )
                position.y = Mathf.Max(position.y, hit.point.y + Refs.charController.height);
            return PlacePlayer(position, $"Moved to {coords}.");
        }

        private static ConsoleLine PlacePlayer(
            Vector3 position,
            string message,
            int clearanceSteps = 0
        )
        {
            var rotation = Refs.observerMirror.transform.rotation;
            for (int step = 0; step <= clearanceSteps; step++)
            {
                var candidate = position + Vector3.up * step;
                if (!HasClearance(candidate, rotation))
                    continue;
                if (PlayerPlacement.Move(candidate, rotation) == Placement.CannotDisembark)
                    return ConsoleLine.Error("Could not disembark. Leave the boat and try again.");
                return message;
            }
            return ConsoleLine.Error("The player's destination is obstructed.");
        }

        private static bool HasClearance(Vector3 position, Quaternion rotation)
        {
            var controller = Refs.charController;
            var center = position + rotation * controller.center;
            var half = Vector3.up * Mathf.Max(0, controller.height / 2 - controller.radius);
            foreach (
                var hit in Physics.OverlapCapsule(
                    center - half,
                    center + half,
                    controller.radius,
                    Physics.DefaultRaycastLayers,
                    QueryTriggerInteraction.Ignore
                )
            )
            {
                if (
                    hit != controller
                    && !hit.transform.IsChildOf(controller.transform)
                    && !hit.transform.IsChildOf(Refs.observerMirror.transform)
                )
                    return false;
            }
            return true;
        }
    }
}
