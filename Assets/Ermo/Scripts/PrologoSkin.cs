using UnityEngine;

namespace Ermo
{
    // Photo textures authored for the daylight prologue. They are kept in
    // Assets/Ermo/Textures/prologo, outside Resources, so this asset is the
    // bridge the station materials load at runtime. Every slot is optional:
    // an empty one falls back to the procedural texture of the same surface.
    [CreateAssetMenu(menuName = "Ermo/Prologo Skin", fileName = "PrologoSkin")]
    public sealed class PrologoSkin : ScriptableObject
    {
        public Texture2D hallFloor;
        public Texture2D concreteWall;
        public Texture2D asphaltLine;
        public Texture2D grass;
        public Texture2D blueTile;
        public Texture2D platformFloor;
        public Texture2D bandedWall;
        public Texture2D stripedConcrete;
        public Texture2D safetyStripes;
        public Texture2D darkConcrete;
        public Texture2D stainedWall;
        public Texture2D lightTile;
        public Texture2D darkAsphalt;
        public Texture2D wornYellow;

        public static PrologoSkin Load() => Resources.Load<PrologoSkin>("Ermo/PrologoSkin");
    }
}
