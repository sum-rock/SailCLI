// Remembers shipyard presence after Sailwind unloads an island's scenery.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SailCLI.Util
{
    internal static class ShipyardIndex
    {
        private static readonly Dictionary<int, bool> known = new Dictionary<int, bool>();

        public static int IslandOf(Shipyard yard)
        {
            var scenery = yard.GetComponentInParent<IslandSceneryScene>();
            return scenery ? scenery.parentIslandIndex : yard.gameObject.scene.buildIndex;
        }

        public static void SceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (mode == LoadSceneMode.Single)
                known.Clear();

            int index = scene.buildIndex;
            var islands = Refs.islands;
            if (islands == null || index <= 0 || index >= islands.Length || !islands[index])
                return;

            known[index] = false;
            foreach (var root in scene.GetRootGameObjects())
            foreach (var yard in root.GetComponentsInChildren<Shipyard>(includeInactive: true))
                known[IslandOf(yard)] = true;
        }

        public static IReadOnlyDictionary<int, bool> Snapshot()
        {
            // Include already loaded scenes and yards registered after scene initialization.
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                var scene = SceneManager.GetSceneAt(i);
                if (scene.isLoaded && scene.buildIndex > 0)
                    known[scene.buildIndex] = false;
            }

            foreach (var yard in Resources.FindObjectsOfTypeAll<Shipyard>())
                if (yard && yard.gameObject.scene.isLoaded)
                    known[IslandOf(yard)] = true;
            return known;
        }
    }
}
