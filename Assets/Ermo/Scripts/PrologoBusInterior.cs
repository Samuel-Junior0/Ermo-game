using UnityEngine;

namespace Ermo
{
    // Props for the imported ERMO bus. The model already carries its own
    // cabin — floor, side walls, ceiling, glass panes and the eight rows of
    // paired seats — so this class only adds what the model does not have: the
    // cabin lights and the passenger's backpack. The numbers below come from
    // Onibus.obj, whose origin is the centre of the base (front +Z, doorway
    // +X): the cabin floor is at y = 1.284, the aisle on x = 0, the rows at
    // z = 2.635, 1.625, 0.58, -0.36, ... and the window seats at x = ±1.30.
    // The bus itself is placed at (-7.6, 0, 52), so world = that plus local.
    // Seat 14 is the left-hand window seat of the fourth row.
    public sealed class PrologoBusInterior : MonoBehaviour
    {
        public const float CenterX = -7.6f;
        public const float CenterZ = 52f;
        public const float FloorY = 1.284f;
        public const float SeatLocalZ = -.36f;
        public const float WindowSeatLocalX = -1.30f;

        public Vector3 SeatFeet => new Vector3(CenterX + WindowSeatLocalX, FloorY, CenterZ + SeatLocalZ);
        public Vector3 SeatEye => SeatFeet + Vector3.up * 1.12f;
        public Vector3 AisleSeat => new Vector3(CenterX, FloorY, CenterZ + SeatLocalZ);
        public Vector3 SeatPrompt => new Vector3(CenterX, FloorY + .6f, CenterZ + SeatLocalZ);
        public Vector3 StandFeet => new Vector3(CenterX, FloorY, CenterZ + 3.4f);

        private GameObject backpack;

        public void Build(EstacaoAssets art, RodoviariaGeometry geo)
        {
            transform.position = Vector3.zero;
            transform.rotation = Quaternion.identity;

            // The imported cabin has no light fixtures, and its windows are
            // glass, so the interior carries its own two warm lamps.
            CabinLight(CenterZ + 1.6f);
            CabinLight(CenterZ - 1.8f);

            // Backpack dropped in the aisle beside seat 14.
            Vector3 local = new Vector3(CenterX - .35f, FloorY + .25f, CenterZ + SeatLocalZ - .02f);
            backpack = geo.Box("Mochila no chão", local, new Vector3(.38f, .5f, .3f),
                art.Backpack, false, false, transform);
            if (backpack == null) return;
            var handle = geo.Box("Alça da mochila", local + Vector3.up * .26f,
                new Vector3(.06f, .14f, .24f), art.BusDark, false, false, transform);
            if (handle != null) handle.transform.SetParent(backpack.transform, true);
            backpack.SetActive(false);
        }

        private void CabinLight(float z)
        {
            var lightObject = new GameObject("Luz interna do ônibus");
            lightObject.transform.SetParent(transform, false);
            lightObject.transform.position = new Vector3(CenterX, FloorY + 1.35f, z);
            var light = lightObject.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1f, .93f, .78f);
            light.intensity = .8f;
            light.range = 6.5f;
            light.shadows = LightShadows.None;
        }

        public void SetVisible(bool visible) => gameObject.SetActive(visible);

        public void ShowBackpack()
        {
            if (backpack != null) backpack.SetActive(true);
        }

        private void OnDestroy()
        {
            FirstPersonWalker.LockCursor(false);
        }
    }
}
