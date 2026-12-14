using UnityEngine;

namespace Ermo
{
    public sealed partial class PrologoWorld
    {
        // ---------------- primitive helpers ----------------

        private GameObject LocalBox(string name, Transform parent, Vector3 localCenter, Vector3 size,
            Material material, bool collider = true, bool shadows = true)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localCenter;
            go.transform.localScale = size;
            var renderer = go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = shadows
                ? UnityEngine.Rendering.ShadowCastingMode.On
                : UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = true;
            if (!collider) Object.Destroy(go.GetComponent<Collider>());
            return go;
        }

        private GameObject LocalPrimitive(PrimitiveType type, string name, Transform parent, Vector3 localCenter,
            Vector3 localScale, Material material, bool collider = false, Quaternion? rotation = null)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localCenter;
            go.transform.localScale = localScale;
            if (rotation.HasValue) go.transform.localRotation = rotation.Value;
            var renderer = go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            if (!collider) Object.Destroy(go.GetComponent<Collider>());
            return go;
        }

        private Transform Anchor(string name, Transform parent, Vector3 localPosition)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            return go.transform;
        }

        // ---------------- ground and shell ----------------

        private void BuildGround()
        {
            var grass = Art.Tiled(Art.Grass, "station ground", 340, 340, 7);
            geo.Box("Terreno da estação", new Vector3(0f, -.35f, 40f), new Vector3(340f, .4f, 340f),
                grass, true, false);
            // The access street just outside the glazed entrance.
            geo.Box("Rua da entrada", new Vector3(0f, -.12f, -46f), new Vector3(54f, .12f, 20f),
                Art.Tiled(Art.RoadAsphalt, "street asphalt", 54, 20, 4), true, false);
        }

        private void BuildHall()
        {
            var hallFloor = Art.Tiled(Art.FloorHall, "hall floor", 44, 58, 3);
            // One photo height per wall puts the painted wainscot at the floor
            // instead of repeating it up the wall.
            var wall = Art.Tiled(Art.Wall, "hall walls", 58, 8.6f, 8.6f);
            var band = Art.Tiled(Art.WallBand, "hall band", 58, 1.1f, 2f);
            geo.Box("Piso do saguão", new Vector3(0f, -.08f, -3f), new Vector3(44f, .16f, 58f), hallFloor);

            // Side walls and their green wainscot band.
            geo.Box("Parede oeste", new Vector3(-22.2f, 4.3f, -3f), new Vector3(.4f, 8.6f, 58f), wall);
            geo.Box("Parede leste", new Vector3(22.2f, 4.3f, -3f), new Vector3(.4f, 8.6f, 58f), wall);
            geo.Box("Rodapé oeste", new Vector3(-21.95f, .55f, -3f), new Vector3(.1f, 1.1f, 58f), band, false);
            geo.Box("Rodapé leste", new Vector3(21.95f, .55f, -3f), new Vector3(.1f, 1.1f, 58f), band, false);

            // South wall, with the glazed entrance opening.
            geo.Box("Parede sul esquerda", new Vector3(-12.3f, 4.3f, -32.2f), new Vector3(19.4f, 8.6f, .4f), wall);
            geo.Box("Parede sul direita", new Vector3(12.3f, 4.3f, -32.2f), new Vector3(19.4f, 8.6f, .4f), wall);
            geo.Box("Verga da entrada", new Vector3(0f, 5.95f, -32.2f), new Vector3(5.2f, 5.3f, .4f), wall);

            // North wall, with the platform opening.
            geo.Box("Parede norte esquerda", new Vector3(-13f, 4.3f, 26.2f), new Vector3(18f, 8.6f, .4f), wall);
            geo.Box("Parede norte direita", new Vector3(13f, 4.3f, 26.2f), new Vector3(18f, 8.6f, .4f), wall);
            geo.Box("Verga da plataforma", new Vector3(0f, 5.9f, 26.2f), new Vector3(8f, 5.4f, .4f), wall);

            // Concrete pilasters and the longitudinal roof beams.
            for (int i = -2; i <= 2; i++)
            {
                float x = i * 6.4f;
                geo.Box("Pilar " + i, new Vector3(x, 4.1f, -28f), new Vector3(.42f, 8.2f, .42f), Art.Concrete);
                geo.Box("Pilar " + i + " norte", new Vector3(x, 4.1f, 20f), new Vector3(.42f, 8.2f, .42f), Art.Concrete);
                geo.Box("Viga " + i, new Vector3(x, 8.44f, -3f), new Vector3(.22f, .3f, 58f), Art.Concrete, false);
            }
            for (int z = -26; z <= 22; z += 12)
                geo.Box("Viga transversal", new Vector3(0f, 8.42f, z), new Vector3(44f, .3f, .26f), Art.Concrete, false);

            // Green ribbed ceiling and the three daylight strips.
            var ceiling = Art.Tiled(Art.Ceiling, "hall ceiling", 44, 58, 3);
            geo.Box("Forro verde", new Vector3(0f, 8.66f, -3f), new Vector3(44.8f, .16f, 58.4f), ceiling, false);
            for (int i = -1; i <= 1; i++)
            {
                geo.Box("Clarabóia " + i, new Vector3(i * 13f, 8.57f, -3f),
                    new Vector3(1.7f, .05f, 56f), Art.Skylight, false);
                geo.Box("Caixilho " + i, new Vector3(i * 13f, 8.5f, -3f),
                    new Vector3(1.9f, .06f, 56.4f), Art.SignalMetal, false, false);
            }

            BuildMezzanine();
            BuildEntrance();
        }

        private void BuildMezzanine()
        {
            var floor = Art.Tiled(Art.MezzanineFloor, "mezzanine", 7, 36, 2);
            geo.Box("Mezanino", new Vector3(-18.5f, 4.4f, -14f), new Vector3(7f, .35f, 36f), floor);
            for (int z = -28; z <= 0; z += 8)
                geo.Box("Coluna do mezanino", new Vector3(-15.4f, 2.2f, z), new Vector3(.36f, 4.4f, .36f), Art.Concrete);
            geo.Railing(new Vector3(-15f, 4.4f, -32f), new Vector3(-15f, 4.4f, 4f), 1.05f, Art.Metal);
            geo.Railing(new Vector3(-22f, 4.4f, 4f), new Vector3(-20f, 4.4f, 4f), 1.05f, Art.Metal, 2f);
            geo.StairFlight("Escada do mezanino", new Vector3(-18.5f, 4.4f, 4f), 8f, 3f, 4.4f, 14,
                Art.FloorPlatform, Art.Concrete);
        }

        private void BuildEntrance()
        {
            // The entrance is a real opening onto the street, so daylight and a
            // little exterior green are visible from the first frame.
            geo.Box("Batente esquerdo", new Vector3(-2.6f, 1.65f, -32.2f), new Vector3(.16f, 3.3f, .16f), Art.DarkMetal);
            geo.Box("Batente direito", new Vector3(2.6f, 1.65f, -32.2f), new Vector3(.16f, 3.3f, .16f), Art.DarkMetal);
            geo.Box("Travessa da entrada", new Vector3(0f, 3.24f, -32.2f), new Vector3(5.3f, .16f, .16f), Art.DarkMetal);
            geo.Box("Vidro esquerdo", new Vector3(-4.4f, 1.7f, -32.18f), new Vector3(3.2f, 3.3f, .06f), Art.BusGlass, false);
            geo.Box("Vidro direito", new Vector3(4.4f, 1.7f, -32.18f), new Vector3(3.2f, 3.3f, .06f), Art.BusGlass, false);
            geo.Box("Capacho", new Vector3(0f, .015f, -30.4f), new Vector3(3.6f, .03f, 1.6f), Art.RoadShoulder, false);
        }

        // ---------------- ticket counters and furniture ----------------

        private void BuildCounters()
        {
            var tile = Art.Tiled(Art.TileBlue, "counter tile", 14f, 1.1f, .5f);
            geo.Box("Balcão dos guichês", new Vector3(-19.6f, .5f, -22f), new Vector3(1.2f, 1f, 14f), tile);
            geo.Box("Tampo do balcão", new Vector3(-19.6f, 1.06f, -22f), new Vector3(1.52f, .08f, 14.4f), Art.CounterTop);

            float[] centers = { -26.8f, -23.2f, -19.6f, -16f };
            string[] names = { "SERENA", "EXPRESSO NORTE", "TRANSCAMPO", "ERMO" };
            Color board = new Color(.07f, .18f, .36f);
            Color ink = new Color(.93f, .94f, .89f);
            for (int i = 0; i < centers.Length; i++)
            {
                // A monitor and a small ledger inside each booth.
                LocalBox("Monitor " + i, structure, new Vector3(-20.25f, 1.3f, centers[i]),
                    new Vector3(.34f, .38f, .42f), Art.Dark, false, false);
                LocalBox("Ledger " + i, structure, new Vector3(-19.3f, 1.11f, centers[i] - .8f),
                    new Vector3(.5f, .02f, .36f), Art.Paper, false, false);
                Signs.PlateWidth(structure, "Guichê " + names[i],
                    names[i], new Vector3(-19.72f, 2.55f, centers[i]), Vector3.right, 2.5f, ink, board);
            }

            // Glass partition with four openings, and the posts between them.
            for (int i = 0; i < centers.Length; i++)
            {
                float z = centers[i];
                geo.Box("Poste do guichê", new Vector3(-19.85f, 1.72f, z - 1.15f), new Vector3(.1f, 1.2f, .1f), Art.DarkMetal, false);
                geo.Box("Poste do guichê", new Vector3(-19.85f, 1.72f, z + 1.15f), new Vector3(.1f, 1.2f, .1f), Art.DarkMetal, false);
            }
            float[] gaps = { -29.25f, -25.6f, -24.35f, -22.1f, -20.85f, -18.5f, -17.25f, -14.55f };
            for (int i = 0; i < gaps.Length; i += 2)
            {
                float a = gaps[i], b = gaps[i + 1];
                geo.Box("Vidro do guichê", new Vector3(-19.85f, 1.72f, (a + b) * .5f),
                    new Vector3(.06f, 1.2f, b - a), Art.BusGlass, false);
            }
            geo.Box("Travessa dos guichês", new Vector3(-19.85f, 2.3f, -22f), new Vector3(.08f, .08f, 14.4f), Art.Metal, false);

            Signs.PlateWidth(structure, "Bilheteria", "BILHETERIA", new Vector3(-19.7f, 3.12f, -22f),
                Vector3.right, 4.4f, new Color(.88f, .90f, .86f), new Color(.10f, .23f, .34f));

            // The departure board, legible from the middle of the hall.
            string boardText = "PARTIDAS\n\nERMO            14:40   PLAT 2\nSERENA          15:10   PLAT 1\nEXPRESSO NORTE  15:30   PLAT 3\nTRANSCAMPO      16:05   PLAT 2";
            Signs.PlateWidth(structure, "Quadro de partidas", boardText, new Vector3(10f, 3.7f, 25.65f),
                Vector3.back, 8.2f, new Color(.55f, .84f, .58f), new Color(.012f, .018f, .016f), true, 1.6f);
        }

        private void Bench(Vector3 position, float yaw, int seats, Transform parent)
        {
            var root = Anchor("Banco verde", parent, position);
            root.localRotation = Quaternion.Euler(0f, yaw, 0f);
            float total = seats * .82f + .2f;
            LocalBox("Estrutura do banco", root, new Vector3(0f, .42f, 0f), new Vector3(total, .08f, .52f), Art.SeatFrame);
            for (int i = 0; i < 3; i++)
            {
                float x = -total * .5f + .35f + i * (total - .7f) * .5f;
                LocalBox("Pé do banco", root, new Vector3(x, .21f, 0f), new Vector3(.09f, .42f, .46f), Art.SeatFrame);
            }
            for (int i = 0; i < seats; i++)
            {
                float x = (i - (seats - 1) * .5f) * .82f;
                LocalBox("Assento", root, new Vector3(x, .49f, .02f), new Vector3(.76f, .08f, .48f), Art.SeatGreen);
                LocalBox("Encosto", root, new Vector3(x, .79f, -.23f), new Vector3(.76f, .56f, .08f), Art.SeatGreen);
                LocalBox("Braço", root, new Vector3(x - .4f, .63f, -.02f), new Vector3(.05f, .24f, .46f), Art.SeatFrame);
            }
            LocalBox("Braço externo", root, new Vector3(total * .5f - .04f, .63f, -.02f),
                new Vector3(.05f, .24f, .46f), Art.SeatFrame);
        }

        private void BuildBenches()
        {
            for (int row = 0; row < 2; row++)
            {
                float z = row == 0 ? -13f : -6f;
                Bench(new Vector3(-8f, 0f, z), 0f, 4, props);
                Bench(new Vector3(8f, 0f, z), 0f, 4, props);
            }

            geo.Cylinder("Lixeira", new Vector3(10f, .35f, -1f), .25f, .7f, Art.Metal);
            geo.Cylinder("Lixeira da plataforma", new Vector3(7f, .35f, 34f), .25f, .7f, Art.Metal);
        }

        private void BuildTurnstiles()
        {
            // Solid wings on both sides of the single working gate. The wings
            // reach the walls, so the only way through is the central catraca.
            geo.Box("Guarda-corpo esquerdo", new Vector3(-11.5f, .52f, TurnstileZ),
                new Vector3(21f, 1.04f, .14f), Art.SignalMetal);
            geo.Box("Guarda-corpo direito", new Vector3(11.5f, .52f, TurnstileZ),
                new Vector3(21f, 1.04f, .14f), Art.SignalMetal);
            geo.Box("Tampa esquerda", new Vector3(-11.5f, 1.06f, TurnstileZ),
                new Vector3(21.1f, .06f, .22f), Art.DarkMetal, false);
            geo.Box("Tampa direita", new Vector3(11.5f, 1.06f, TurnstileZ),
                new Vector3(21.1f, .06f, .22f), Art.DarkMetal, false);
            geo.Barrier("Bloqueio lateral esquerdo", new Vector3(-11.5f, 1.5f, TurnstileZ),
                new Vector3(21f, 3f, .16f));
            geo.Barrier("Bloqueio lateral direito", new Vector3(11.5f, 1.5f, TurnstileZ),
                new Vector3(21f, 3f, .16f));

            // Two pedestals and the rotating arms of the central catraca.
            geo.Box("Pedestal esquerdo", new Vector3(-1.05f, .55f, TurnstileZ), new Vector3(.34f, 1.1f, .34f), Art.Metal);
            geo.Box("Pedestal direito", new Vector3(1.05f, .55f, TurnstileZ), new Vector3(.34f, 1.1f, .34f), Art.Metal);
            geo.Box("Leitor", new Vector3(-1.05f, 1.16f, TurnstileZ - .02f), new Vector3(.28f, .1f, .22f), Art.Dark, false);
            var lamp = geo.Box("Luz da catraca", new Vector3(-1.05f, 1.22f, TurnstileZ), new Vector3(.1f, .04f, .1f), Art.SafetyYellow, false);
            if (lamp != null) lamp.transform.localRotation = Quaternion.Euler(0f, 0f, 0f);

            var barrier = geo.Barrier("Bloqueio da catraca", new Vector3(0f, 1.5f, TurnstileZ),
                new Vector3(1.9f, 3f, .14f));
            turnstileBarrier = barrier.GetComponent<BoxCollider>();

            armPivot = Anchor("Braços da catraca", structure, new Vector3(-.95f, 1.02f, TurnstileZ));
            for (int i = 0; i < 3; i++)
            {
                var arm = LocalBox("Braço " + i, armPivot, Vector3.zero, new Vector3(1.75f, .055f, .055f), Art.Metal, false);
                arm.transform.localPosition = new Vector3(.85f, 0f, 0f);
                arm.transform.localRotation = Quaternion.Euler(0f, i * 120f, 0f);
            }

            // Decorative red lamps on the side wings, like the real gate bank.
            for (int s = -1; s <= 1; s += 2)
                for (int i = 0; i < 2; i++)
                {
                    var lampObject = LocalPrimitive(PrimitiveType.Sphere, "Sinaleira",
                        structure, new Vector3(s * (4.4f + i * 1.6f), 1.12f, TurnstileZ - .03f),
                        Vector3.one * .11f, Art.SafetyYellow, false);
                    lampObject.GetComponent<MeshRenderer>().sharedMaterial = Art.SafetyYellow;
                }
        }

        // ---------------- platform and bus ----------------

        private void BuildPlatform()
        {
            var floor = Art.Tiled(Art.FloorPlatform, "platform floor", 32, 50, 3);
            geo.Box("Piso da plataforma", new Vector3(0f, -.08f, 51f), new Vector3(32f, .16f, 50f), floor);
            var tactile = Art.Tiled(Art.Tactile, "tactile strip", .42f, 50f, .84f);
            geo.Box("Faixa tátil", new Vector3(-2.9f, .035f, 51f), new Vector3(.42f, .07f, 50f), tactile, false, false);
            geo.Box("Guia da plataforma", new Vector3(-3.55f, .08f, 51f), new Vector3(.3f, .16f, 50f),
                Art.PlatformCurb, false);

            // The canopy: a flat corrugated roof over a line of concrete columns.
            var roof = Art.Tiled(Art.Base.Roof, "platform roof", 24, 50, 3);
            geo.Box("Cobertura da plataforma", new Vector3(0f, 5.4f, 51.15f), new Vector3(24f, .22f, 49.7f),
                roof, false);
            geo.Box("Testeira sul", new Vector3(0f, 5.12f, 26.55f), new Vector3(24f, .5f, .16f), Art.SignalMetal, false);
            geo.Box("Testeira norte", new Vector3(0f, 5.12f, 75.7f), new Vector3(24f, .5f, .16f), Art.SignalMetal, false);
            for (int z = 30; z <= 70; z += 12)
            {
                geo.Box("Coluna da cobertura", new Vector3(-10.6f, 2.6f, z), new Vector3(.36f, 5.2f, .36f), Art.Concrete);
                geo.Box("Coluna da cobertura", new Vector3(10.6f, 2.6f, z), new Vector3(.36f, 5.2f, .36f), Art.Concrete);
                geo.Beam("Viga da cobertura", new Vector3(-10.6f, 5.2f, z), new Vector3(10.6f, 5.2f, z),
                    .18f, Art.Concrete);
            }
            geo.Box("Luminária da plataforma", new Vector3(0f, 5.26f, 48f), new Vector3(5f, .05f, .32f), Art.LightStrip, false, false);

            Bench(new Vector3(6f, 0f, 40f), -90f, 3, props);
            Bench(new Vector3(6f, 0f, 58f), -90f, 3, props);

            // Plate at the gate: the only bus in this prologue is ERMO's.
            geo.Cylinder("Poste do box", new Vector3(-3.85f, 1.1f, 56.8f), .05f, 2.2f, Art.SignalMetal, false);
            Signs.Plate(structure, "Placa do box", "BOX 2\nERMO", new Vector3(-3.85f, 2.35f, 56.8f),
                Vector3.right, .9f, new Color(.10f, .20f, .34f), new Color(.90f, .91f, .86f));
        }

        private void BuildBusExterior()
        {
            // Kept outside the station root: during the road sequence the
            // station is hidden but the bus (and its real cabin) has to stay.
            busExterior = Art.Base.Place("Onibus", transform,
                new Vector3(-7.6f, 0f, BusCenterZ), Vector3.forward, 0f, 0f);
            if (busExterior == null)
            {
                Debug.LogWarning("Prólogo: modelo Onibus ausente em Resources/Ermo/Rodoviaria/Modelos.");
                return;
            }
            var busSigns = busExterior.transform;
            // Place() already attached the separate door on its hinge; the
            // cutscene only needs to swing it.
            busDoor = busExterior.GetComponentInChildren<BusDoor>();
            var door = busDoor != null ? busDoor.Door : null;

            Signs.Plate(busSigns, "Letreiro ERMO", "ERMO", new Vector3(-7.6f, 2.55f, BusCenterZ + 5.52f),
                Vector3.forward, .42f, new Color(.98f, .88f, .58f), new Color(.06f, .06f, .06f), true, 2.4f);
            Signs.Plate(door != null ? door : busSigns, "Destino na porta", "ERMO\n14:40",
                new Vector3(-5.86f, 1.9f, BusCenterZ + 4.2f),
                Vector3.right, .34f, new Color(.96f, .88f, .60f), new Color(.05f, .05f, .05f), true, 2f);
        }

        // ---------------- small background figures ----------------

        private void Figure(Vector3 feet, float yaw, bool seated, Material shirt, Material trousers, Material hair)
        {
            var root = Anchor("Figura", props, feet);
            root.localRotation = Quaternion.Euler(0f, yaw, 0f);
            float hip = seated ? .5f : .86f;
            LocalBox("Pernas", root, new Vector3(0f, hip * .55f, 0f), new Vector3(.34f, hip, .26f), trousers, false);
            LocalBox("Torso", root, new Vector3(0f, hip + .35f, 0f), new Vector3(.42f, .7f, .24f), shirt, false);
            LocalBox("Braço esquerdo", root, new Vector3(-.26f, hip + .38f, 0f), new Vector3(.12f, .56f, .16f), shirt, false);
            LocalBox("Braço direito", root, new Vector3(.26f, hip + .38f, 0f), new Vector3(.12f, .56f, .16f), shirt, false);
            LocalPrimitive(PrimitiveType.Sphere, "Cabeça", root,
                new Vector3(0f, hip + .87f, 0f), Vector3.one * .3f, Art.Skin, false);
            LocalBox("Cabelo", root, new Vector3(0f, hip + .98f, -.02f), new Vector3(.29f, .12f, .27f), hair, false);
            LocalBox("Sapato esquerdo", root, new Vector3(-.1f, .04f, seated ? .18f : .02f),
                new Vector3(.14f, .08f, seated ? .4f : .28f), Art.Dark, false);
            LocalBox("Sapato direito", root, new Vector3(.1f, .04f, seated ? .18f : .02f),
                new Vector3(.14f, .08f, seated ? .4f : .28f), Art.Dark, false);
            if (seated) LocalBox("Pernas sentadas", root, new Vector3(0f, .52f, .27f), new Vector3(.3f, .16f, .45f), trousers, false);
        }

        private void BuildPeople()
        {
            var navy = Art.ClothA;
            var green = Art.ClothB;
            var rust = Art.ClothC;
            var sand = Art.ClothD;
            var black = Art.Dark;

            Figure(new Vector3(-17.6f, 0f, -26.8f), 270f, false, rust, black, black);
            Figure(new Vector3(-17.6f, 0f, -20.4f), 270f, false, green, sand, black);
            Figure(new Vector3(-7.2f, 0f, -13.2f), 0f, true, navy, black, black);
            Figure(new Vector3(9.4f, 0f, -13.2f), 0f, true, sand, navy, black);
            Figure(new Vector3(7.6f, 0f, -6.2f), 0f, true, green, black, black);
            Figure(new Vector3(-5.4f, 0f, 1.4f), 180f, false, navy, sand, black);
            Figure(new Vector3(3.2f, 0f, 36f), 0f, false, rust, black, black);
            Figure(new Vector3(8.2f, 0f, 61f), 180f, false, sand, navy, black);
        }

        // ---------------- station signs and lights ----------------

        private void BuildStationSigns()
        {
            Signs.PlateWidth(structure, "Nome da estação", "ESTACAO RODOVIARIA",
                new Vector3(21.95f, 4.3f, -9f), Vector3.left, 9f,
                new Color(.92f, .93f, .89f), new Color(.08f, .20f, .34f));
            Signs.PlateWidth(structure, "Saída", "SAIDA  PLATAFORMA",
                new Vector3(0f, 3.55f, 25.7f), Vector3.back, 5.4f,
                new Color(.94f, .92f, .82f), new Color(.12f, .24f, .32f));
            Signs.PlateWidth(structure, "Plataforma 2", "PLATAFORMA 2",
                new Vector3(0f, 4.25f, 30f), Vector3.back, 4.6f,
                new Color(.94f, .92f, .82f), new Color(.12f, .24f, .32f));
            Signs.PlateWidth(props, "Aviso de embarque",
                "EMBARQUE PELO BOX 2\nMOSTRE A PASSAGEM",
                new Vector3(8.5f, 1.7f, 30.2f), Vector3.back, 3.2f,
                new Color(.16f, .16f, .14f), new Color(.84f, .82f, .70f));
        }

        private void BuildStationLights()
        {
            AddPointLight("Saguão oeste", new Vector3(-10f, 7.4f, -16f), new Color(1f, .94f, .82f), .55f, 26f);
            AddPointLight("Saguão leste", new Vector3(10f, 7.4f, -16f), new Color(1f, .94f, .82f), .55f, 26f);
            AddPointLight("Saguão norte", new Vector3(0f, 7.4f, 14f), new Color(1f, .95f, .86f), .5f, 24f);
            AddPointLight("Bilheteria", new Vector3(-17f, 3.2f, -22f), new Color(1f, .90f, .74f), .4f, 12f);
            AddPointLight("Plataforma sul", new Vector3(0f, 4.6f, 38f), new Color(1f, .95f, .86f), .45f, 18f);
            AddPointLight("Plataforma norte", new Vector3(0f, 4.6f, 64f), new Color(1f, .95f, .86f), .45f, 18f);
        }

        private void AddPointLight(string name, Vector3 position, Color color, float intensity, float range)
        {
            var go = new GameObject(name);
            go.transform.SetParent(lights, false);
            go.transform.localPosition = position;
            var light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = color;
            light.intensity = intensity;
            light.range = range;
            light.shadows = LightShadows.None;
        }
    }
}
