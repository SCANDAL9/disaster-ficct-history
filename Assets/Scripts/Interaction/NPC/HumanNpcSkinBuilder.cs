using System.Collections.Generic;
using UnityEngine;

namespace FicctModulo236.Interaction.NPC
{
    /// <summary>
    /// Applies the player's primary StarterAssets PlayerArmature character skin to human NPCs
    /// so every NPC shares the full Idle/Walk/Run animation set while varying ONLY material colors.
    /// </summary>
    public static class HumanNpcSkinBuilder
    {
        public const string ResourcesBasePrefabPath = "NPC/HumanNpcArmatureBase";

        /// <summary>
        /// Strips player-control components from an instantiated PlayerArmature so it acts purely
        /// as an animated visual rig under an NPC NavMeshAgent root.
        /// </summary>
        public static void StripPlayerControlComponents(GameObject armatureRoot)
        {
            if (armatureRoot == null) return;

            string[] stripTypeNames =
            {
                "ThirdPersonController",
                "PlayerInput",
                "BasicRigidBodyPush",
                "StarterAssetsInputs"
            };

            foreach (var mb in armatureRoot.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (mb == null) continue;
                string typeName = mb.GetType().Name;
                for (int i = 0; i < stripTypeNames.Length; i++)
                {
                    if (typeName == stripTypeNames[i])
                    {
                        Object.DestroyImmediate(mb);
                        break;
                    }
                }
            }

            foreach (var cc in armatureRoot.GetComponentsInChildren<CharacterController>(true))
                Object.DestroyImmediate(cc);

            foreach (var cam in armatureRoot.GetComponentsInChildren<Camera>(true))
                Object.DestroyImmediate(cam.gameObject);

            // Remove PlayerCameraRoot helper if present so it doesn't clutter NPC hierarchy
            var camRoot = armatureRoot.transform.Find("PlayerCameraRoot");
            if (camRoot != null)
                Object.DestroyImmediate(camRoot.gameObject);
        }

        /// <summary>
        /// Clones and tints the armature renderer materials cleanly without modifying shared project assets.
        /// Body/arms/legs get primary & secondary color variations to visually distinguish roles.
        /// </summary>
        public static List<Material> ApplyColorTint(GameObject armatureRoot, Color primaryColor, Color secondaryColor)
        {
            var createdMats = new List<Material>();
            if (armatureRoot == null) return createdMats;

            var matCache = new Dictionary<Material, Material>();
            foreach (var r in armatureRoot.GetComponentsInChildren<Renderer>(true))
            {
                var shared = r.sharedMaterials;
                bool dirty = false;
                for (int i = 0; i < shared.Length; i++)
                {
                    Material src = shared[i];
                    if (src == null) continue;

                    if (!matCache.TryGetValue(src, out Material tinted))
                    {
                        tinted = new Material(src);
                        string matName = src.name.ToLowerInvariant();
                        bool isSecondary = matName.Contains("leg") || matName.Contains("joint") || i > 0;
                        Color c = isSecondary ? secondaryColor : primaryColor;

                        tinted.color = c;
                        if (tinted.HasProperty("_BaseColor")) tinted.SetColor("_BaseColor", c);
                        if (tinted.HasProperty("_Color")) tinted.SetColor("_Color", c);
                        tinted.name = $"{src.name}_Tint";

                        matCache[src] = tinted;
                        createdMats.Add(tinted);
                    }
                    shared[i] = tinted;
                    dirty = true;
                }
                if (dirty) r.sharedMaterials = shared;
            }
            return createdMats;
        }
    }
}
