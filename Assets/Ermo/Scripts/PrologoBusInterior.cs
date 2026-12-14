using UnityEngine;

namespace Ermo
{
    // Procedural interior of the ERMO bus, built to fit the imported exterior
    // (11.3 m long, 2.9 m wide). The exterior model has no interior, so this is
    // hidden until the player boards; from then on the exterior and its single
    // box collider are switched off and this shell takes over. Seat 14 is the
    // left-hand window seat of the fourth row.
    public sealed class PrologoBusInterior : MonoBehaviour
    {
        public const float CenterX = -7f;
        public const float CenterZ = 52f;
        public const float FloorY = .86f;
        public const float RowSpacing = .85f;
        public const float FirstRowZ = 55.8f;

        public Vector3 SeatFeet => new Vector3(-8.05f, FloorY, RowZ(4));
        public Vector3 SeatEye => SeatFeet + Vector3.up * 1.12f;
        public Vector3 SeatPrompt => new Vector3(-7.58f, FloorY + .6f, RowZ(4));
        public Vector3 AisleSeat => new Vector3(-7f, FloorY, RowZ(4));
        public Vector3 StandFeet => new Vector3(-7f, FloorY, 56.25f);

        private GameObject backpack;

        public static float RowZ(int row) => FirstRowZ - (row - 1) * RowSpacing;

        public void Build(EstacaoAssets art, RodoviariaGeometry geo)
        {
            transform.position = Vector3.zero;
            transform.rotation = Quaternion.identity;

            // Floor and lower body.
            geo.Box("Piso do ônibus", new Vector3(CenterX, FloorY - .06f, CenterZ),
                new Vector3(2.5f, .12f, 10.7f), art.BusFloor, true, false, transform);
            geo.Box("Lateral esquerda baixa", new Vector3(CenterX - 1.24f, FloorY + .38f, CenterZ),
                new Vector3(.09f, .76f, 10.7f), art.BusShell, true, false, transform);
            geo.Box("Lateral direita baixa", new Vector3(CenterX + 1.24f, FloorY + .38f, CenterZ),
                new Vector3(.09f, .76f, 10.7f), art.BusShell, true, false, transform);
            geo.Box("Lateral esquerda alta", new Vector3(CenterX - 1.24f, FloorY + 1.86f, CenterZ),
                new Vector3(.09f, .42f, 10.7f), art.BusShell, false, false, transform);
            geo.Box("Lateral direita alta", new Vector3(CenterX + 1.24f, FloorY + 1.86f, CenterZ),
                new Vector3(.09f, .42f, 10.7f), art.BusShell, false, false, transform);
            geo.Box("Teto do ônibus", new Vector3(CenterX, FloorY + 1.96f, CenterZ),
                new Vector3(2.56f, .08f, 10.7f), art.BusCeiling, true, false, transform);

            // Window pillars. The right front bay is the door and stays open.
            for (int i = 0; i <= 9; i++)
            {
                float z = 46.7f + i * 1.18f;
                Pillar(geo, art, CenterX - 1.24f, z);
                if (z < 56.2f || z > 57.3f) Pillar(geo, art, CenterX + 1.24f, z);
            }
            geo.Box("Moldura inferior da janela esquerda", new Vector3(CenterX - 1.24f, FloorY + .76f, CenterZ),
                new Vector3(.12f, .07f, 10.5f), art.BusDark, false, false, transform);
            geo.Box("Moldura inferior da janela direita", new Vector3(CenterX + 1.24f, FloorY + .76f, CenterZ),
                new Vector3(.12f, .07f, 10.5f), art.BusDark, false, false, transform);

            // Front bulkhead: dashboard, header and A-pillars. The windshield
            // is left open so the road ahead is visible from the aisle.
            geo.Box("Painel do ônibus", new Vector3(CenterX, FloorY + .35f, CenterZ + 5.28f),
                new Vector3(2.46f, .7f, .28f), art.BusDark, true, false, transform);
            geo.Box("Verga do para-brisa", new Vector3(CenterX, FloorY + 1.78f, CenterZ + 5.3f),
                new Vector3(2.46f, .3f, .1f), art.BusCeiling, false, false, transform);
            geo.Box("Coluna A esquerda", new Vector3(CenterX - 1.2f, FloorY + 1.2f, CenterZ + 5.3f),
                new Vector3(.12f, 1.2f, .12f), art.BusDark, false, false, transform);
            geo.Box("Coluna A direita", new Vector3(CenterX + 1.2f, FloorY + 1.2f, CenterZ + 5.3f),
                new Vector3(.12f, 1.2f, .12f), art.BusDark, false, false, transform);

            // Rear wall and the closed boarding door.
            geo.Box("Fundo do ônibus", new Vector3(CenterX, FloorY + .96f, CenterZ - 5.32f),
                new Vector3(2.5f, 1.92f, .1f), art.BusShell, true, false, transform);
            geo.Box("Porta fechada", new Vector3(CenterX + 1.26f, FloorY + .9f, CenterZ + 4.8f),
                new Vector3(.07f, 1.8f, .92f), art.BusGlass, true, false, transform);
            geo.Box("Moldura da porta", new Vector3(CenterX + 1.28f, FloorY + .9f, CenterZ + 4.32f),
                new Vector3(.08f, 1.86f, .08f), art.BusDark, false, false, transform);
            geo.Box("Moldura da porta", new Vector3(CenterX + 1.28f, FloorY + .9f, CenterZ + 5.28f),
                new Vector3(.08f, 1.86f, .08f), art.BusDark, false, false, transform);

            // Seats: two on each side of a 0.76 m aisle.
            float[] left = { CenterX - 1.05f, CenterX - .6f };
            float[] right = { CenterX + .6f, CenterX + 1.05f };
            for (int row = 1; row <= 8; row++)
            {
                float z = RowZ(row);
                for (int i = 0; i < 2; i++)
                {
                    Seat(geo, art, left[i], z, "janela");
                    Seat(geo, art, right[i], z, "corredor");
                }
            }

            // Overhead racks, curtains and the two interior light strips.
            geo.Box("Bagageiro esquerdo", new Vector3(CenterX - 1.02f, FloorY + 1.72f, CenterZ),
                new Vector3(.48f, .08f, 9.6f), art.BusDark, false, false, transform);
            geo.Box("Bagageiro direito", new Vector3(CenterX + 1.02f, FloorY + 1.72f, CenterZ),
                new Vector3(.48f, .08f, 9.6f), art.BusDark, false, false, transform);
            geo.Box("Cortina esquerda", new Vector3(CenterX - 1.22f, FloorY + 1.66f, CenterZ),
                new Vector3(.03f, .26f, 9.7f), art.BusCurtain, false, false, transform);
            geo.Box("Cortina direita", new Vector3(CenterX + 1.22f, FloorY + 1.66f, CenterZ),
                new Vector3(.03f, .26f, 9.7f), art.BusCurtain, false, false, transform);
            geo.Box("Luz do corredor esquerda", new Vector3(CenterX - .55f, FloorY + 1.9f, CenterZ),
                new Vector3(.1f, .03f, 8.4f), art.LightStrip, false, false, transform);
            geo.Box("Luz do corredor direita", new Vector3(CenterX + .55f, FloorY + 1.9f, CenterZ),
                new Vector3(.1f, .03f, 8.4f), art.LightStrip, false, false, transform);

            BuildDriver(geo, art);

            backpack = geo.Box("Mochila no chão", new Vector3(CenterX - .78f, FloorY + .26f, RowZ(4) + .1f),
                new Vector3(.38f, .5f, .3f), art.Backpack, false, false, transform);
            if (backpack != null)
            {
                geo.Box("Alça da mochila", new Vector3(CenterX - .78f, FloorY + .52f, RowZ(4) + .1f),
                    new Vector3(.06f, .14f, .24f), art.BusDark, false, false, transform);
                backpack.SetActive(false);
            }

            var lightObject = new GameObject("Luz interna do ônibus");
            lightObject.transform.SetParent(transform, false);
            lightObject.transform.position = new Vector3(CenterX, FloorY + 1.68f, CenterZ);
            var light = lightObject.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1f, .93f, .78f);
            light.intensity = .45f;
            light.range = 7f;
            light.shadows = LightShadows.None;

        }

        private void Pillar(RodoviariaGeometry geo, EstacaoAssets art, float x, float z)
        {
            geo.Box("Montante da janela", new Vector3(x, FloorY + 1.3f, z),
                new Vector3(.11f, .88f, .07f), art.BusShell, false, false, transform);
        }

        private void Seat(RodoviariaGeometry geo, EstacaoAssets art, float x, float z, string side)
        {
            geo.Box("Assento " + side, new Vector3(x, FloorY + .36f, z),
                new Vector3(.42f, .12f, .52f), art.BusSeat, true, false, transform);
            geo.Box("Encosto " + side, new Vector3(x, FloorY + .68f, z - .22f),
                new Vector3(.42f, .58f, .1f), art.BusSeat, true, false, transform);
            geo.Box("Apoio de cabeça " + side, new Vector3(x, FloorY + 1.02f, z - .22f),
                new Vector3(.34f, .18f, .09f), art.BusSeatTrim, false, false, transform);
            geo.Box("Pé do assento " + side, new Vector3(x, FloorY + .18f, z),
                new Vector3(.3f, .36f, .34f), art.BusSeatTrim, false, false, transform);
        }

        private void BuildDriver(RodoviariaGeometry geo, EstacaoAssets art)
        {
            float x = CenterX + .9f, z = CenterZ + 4.55f;
            geo.Box("Assento do motorista", new Vector3(x, FloorY + .36f, z),
                new Vector3(.52f, .12f, .52f), art.BusSeatTrim, true, false, transform);
            geo.Box("Encosto do motorista", new Vector3(x, FloorY + .7f, z - .24f),
                new Vector3(.52f, .62f, .1f), art.BusSeatTrim, true, false, transform);
            geo.Cylinder("Volante", new Vector3(x, FloorY + .82f, z + .18f), .18f, .05f,
                art.BusDark, false, transform);
            // A still, low-detail driver silhouette keeps the bus normal before
            // the passenger sits down; it reads only at the edge of the frame.
            geo.Box("Motorista", new Vector3(x, FloorY + .78f, z - .02f),
                new Vector3(.38f, .64f, .26f), art.ClothA, false, false, transform);
            geo.Box("Cabeça do motorista", new Vector3(x, FloorY + 1.22f, z - .02f),
                new Vector3(.24f, .24f, .22f), art.Skin, false, false, transform);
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
