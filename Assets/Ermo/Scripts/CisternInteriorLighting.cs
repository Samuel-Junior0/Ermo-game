using UnityEngine;

namespace Ermo
{
    // Reuses the same room-lighting terms as HouseInteriorLighting, but the
    // bounds come from the reservoir shell. The outer concrete stays in the
    // meadow light while the inside reads as a sealed, dark chamber.
    public sealed class CisternInteriorLighting : MonoBehaviour
    {
        private Material material;
        private Bounds room;
        private Matrix4x4 lastMatrix;

        public Bounds RoomBounds => room;

        public void Initialize(Material wall, Bounds localRoom)
        {
            if (wall == null || wall.shader == null || wall.shader.name != "Ermo/Meadow") return;
            room = localRoom;
            material = new Material(wall) { name = wall.name + " — cistern interior" };
            material.SetFloat("_ErmoInteriorEnabled", 1);
            material.SetVector("_ErmoInteriorMin", room.min);
            material.SetVector("_ErmoInteriorMax", room.max);
            material.SetFloat("_ErmoInteriorRoof", 0);
            material.SetInteger("_ErmoPortalCount", 0);

            foreach (var renderer in GetComponentsInChildren<MeshRenderer>(true))
            {
                var slots = renderer.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < slots.Length; i++)
                {
                    if (slots[i] != wall) continue;
                    slots[i] = material;
                    changed = true;
                }
                if (changed) renderer.sharedMaterials = slots;
            }
            Refresh(true);
        }

        private void LateUpdate() => Refresh(false);

        private void Refresh(bool force)
        {
            if (material == null) return;
            Matrix4x4 matrix = transform.worldToLocalMatrix;
            if (!force && matrix == lastMatrix) return;
            lastMatrix = matrix;
            material.SetMatrix("_ErmoInteriorWorldToLocal", matrix);
            material.SetVector("_ErmoInteriorMin", room.min);
            material.SetVector("_ErmoInteriorMax", room.max);
        }

        private void OnDestroy()
        {
            if (material == null) return;
            if (Application.isPlaying) Destroy(material);
            else DestroyImmediate(material);
        }
    }
}
