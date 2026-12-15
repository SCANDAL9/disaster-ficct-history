using UnityEngine;

namespace FicctModulo236.Destruction
{
    /// <summary>
    /// Build-safe catalog (stored in Resources/PyroURP/PyroEffectsCatalog) holding
    /// URP-adapted PyroParticles prefabs and real .ogg audio clips.
    /// </summary>
    [CreateAssetMenu(fileName = "PyroEffectsCatalog", menuName = "FICCT/Destruction/Pyro Effects Catalog")]
    public sealed class PyroEffectsCatalog : ScriptableObject
    {
        public GameObject fireExplosionPrefab;
        public GameObject smallFiresPrefab;
        public GameObject campFirePrefab;
        public GameObject fireballPrefab;
        public GameObject flamestrikePrefab;
        public GameObject flamethrowerPrefab;

        public Texture2D smokeCloudTexture;
        public Material smokeAlphaMaterial;

        public AudioClip[] explosionClips;
        public AudioClip[] fireLoopClips;
        public AudioClip[] fireShootClips;

        public static PyroEffectsCatalog LoadDefault()
        {
            return Resources.Load<PyroEffectsCatalog>("PyroURP/PyroEffectsCatalog");
        }
    }
}
