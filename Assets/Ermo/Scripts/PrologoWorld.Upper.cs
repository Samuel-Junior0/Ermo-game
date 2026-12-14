using UnityEngine;

namespace Ermo
{
    public sealed partial class PrologoWorld
    {
        // The Sítios as seen from underneath: a rotated copy of the rural
        // vocabulary (field, road, white houses, poles, trees) hanging above
        // the bus. It only becomes visible when the player looks up after the
        // silence, and it is deliberately coarse: it is a memory, not a level.
        private void BuildUpperWorld()
        {
            upper = Child("Sítios — de cabeça para baixo");
            upper.position = new Vector3(0f, 46f, 0f);
            upper.rotation = Quaternion.Euler(180f, 0f, 0f);

            var grass = Art.Tiled(Art.Grass, "upper grass", 300, 300, 9);
            LocalBox("Campo suspenso", upper, new Vector3(0f, -.12f, 0f),
                new Vector3(300f, .24f, 300f), grass, false, false);

            // A wide pale road cutting the field, visible from directly below.
            LocalBox("Estrada suspensa", upper, new Vector3(0f, -.02f, 30f),
                new Vector3(7f, .04f, 230f), Art.Tiled(Art.RoadAsphalt, "upper road", 7, 230, 4), false, false);
            for (float z = -70f; z < 130f; z += 9f)
                LocalBox("Faixa suspensa", upper, new Vector3(0f, .005f, z),
                    new Vector3(.16f, .02f, 4f), Art.RoadCenter, false, false);

            UpperHills();
            UpperHouse(new Vector3(-22f, 0f, -4f), 0f, 1.5f);
            UpperHouse(new Vector3(24f, 0f, 34f), 180f, 1.3f);
            UpperHouse(new Vector3(-30f, 0f, 58f), 0f, 1.1f);
            UpperHouse(new Vector3(20f, 0f, -34f), 180f, 1.6f);
            UpperHouse(new Vector3(-14f, 0f, 90f), 0f, .9f);

            for (int i = 0; i < 9; i++)
            {
                float x = i % 2 == 0 ? -17f - i * 1.7f : 14f + i * 2.2f;
                float z = -50f + i * 22f;
                UpperTree(new Vector3(x, 0f, z), .9f + (i % 3) * .25f);
            }

            for (int i = 0; i < 4; i++)
            {
                float z = -40f + i * 44f;
                LocalBox("Poste suspenso", upper, new Vector3(-12f, 4f, z),
                    new Vector3(.22f, 8f, .22f), Art.Pole, false, false);
                LocalBox("Cruzeta suspensa", upper, new Vector3(-12f, 7.7f, z),
                    new Vector3(2f, .12f, .12f), Art.Pole, false, false);
            }
        }

        private void UpperHills()
        {
            for (int i = -2; i <= 2; i++)
            {
                LocalPrimitive(PrimitiveType.Sphere, "Morro suspenso", upper,
                    new Vector3(i * 62f, 3f, -20f + i * 16f),
                    new Vector3(80f, 22f, 70f), Art.HillGrass, false);
            }
        }

        private void UpperHouse(Vector3 localPosition, float yaw, float scale)
        {
            var root = Anchor("Casa suspensa", upper, localPosition);
            root.localRotation = Quaternion.Euler(0f, yaw, 0f);
            root.localScale = Vector3.one * scale;

            var wall = Art.Tiled(Art.HouseWall, "upper house wall", 6, 3, 3);
            var roof = Art.Tiled(Art.HouseRoof, "upper house roof", 6.5f, 3, 2);
            LocalBox("Corpo", root, new Vector3(0f, 1.5f, 0f), new Vector3(6f, 3f, 5f), wall, false, false);
            var left = LocalBox("Telhado", root, new Vector3(0f, 3.28f, -1.18f),
                new Vector3(6.5f, .18f, 3.05f), roof, false, false);
            left.transform.localRotation = Quaternion.Euler(-24f, 0f, 0f);
            var right = LocalBox("Telhado", root, new Vector3(0f, 3.28f, 1.18f),
                new Vector3(6.5f, .18f, 3.05f), roof, false, false);
            right.transform.localRotation = Quaternion.Euler(24f, 0f, 0f);
            LocalBox("Porta", root, new Vector3(3.02f, 1.02f, .2f), new Vector3(.08f, 2.04f, 1.1f), Art.HouseDoor, false, false);
            LocalBox("Janela", root, new Vector3(3.02f, 1.62f, -1.35f), new Vector3(.08f, 1f, .9f), Art.Dark, false, false);
            LocalBox("Janela", root, new Vector3(3.02f, 1.62f, 1.6f), new Vector3(.08f, 1f, .9f), Art.Dark, false, false);
        }

        private void UpperTree(Vector3 localPosition, float scale)
        {
            var root = Anchor("Árvore suspensa", upper, localPosition);
            root.localScale = Vector3.one * scale;
            LocalPrimitive(PrimitiveType.Cylinder, "Tronco", root, new Vector3(0f, 1.15f, 0f),
                new Vector3(.26f, 1.15f, .26f), Art.TreeTrunk, false);
            LocalPrimitive(PrimitiveType.Sphere, "Copa", root, new Vector3(0f, 2.85f, 0f),
                new Vector3(2.6f, 2f, 2.6f), Art.TreeLeaf, false);
            LocalPrimitive(PrimitiveType.Sphere, "Copa", root, new Vector3(.5f, 3.5f, .2f),
                new Vector3(1.6f, 1.4f, 1.6f), Art.TreeLeaf, false);
        }
    }
}
