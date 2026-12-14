using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.SceneManagement;

namespace Ermo
{
    // Development shortcuts available in every phase: 1 = sítios, 2 = balneário,
    // 3 = atacarejo, 4 = escola, 5 = rodoviária, 6 = shopping, 7 = prólogo. The
    // balneário is additive to the sítios, so entering it from the atacarejo
    // first loads the sítios and then uses its water passage.
    public sealed class PhaseHotkeys : MonoBehaviour
    {
        private const string Sitios = "Assets/Ermo/Scenes/Sitios.unity";
        private const string Atacarejo = AtacarejoWorld.ScenePath;
        private const string Escola = SchoolWorld.ScenePath;
        private const string Rodoviaria = RodoviariaBootstrap.ScenePath;
        private const string Shopping = ShoppingWorld.ScenePath;
        private const string Prologo = PrologoBootstrap.ScenePath;
        private const string CisternCode = "cisterna";
        private static readonly Key[] CisternLetterKeys = { Key.C, Key.I, Key.S, Key.T, Key.E, Key.R, Key.N, Key.A };
        private static bool pendingBalnearioEntry;
        private FirstPersonWalker walker;
        private string typed = "";
        private float typedAt;

        public void Initialize(FirstPersonWalker player) => walker = player;

        private void Update()
        {
            if (walker == null || walker.MenuOpen || walker.InputLocked ||
                PhaseTransition.Busy || Keyboard.current == null) return;
            var keyboard = Keyboard.current;
            TickCisternCode(keyboard);
            if (Pressed(keyboard.digit1Key, keyboard.numpad1Key)) Load(Sitios);
            else if (Pressed(keyboard.digit2Key, keyboard.numpad2Key)) EnterBalneario();
            else if (Pressed(keyboard.digit3Key, keyboard.numpad3Key)) Load(Atacarejo);
            else if (Pressed(keyboard.digit4Key, keyboard.numpad4Key)) Load(Escola);
            else if (Pressed(keyboard.digit5Key, keyboard.numpad5Key)) Load(Rodoviaria);
            else if (Pressed(keyboard.digit6Key, keyboard.numpad6Key)) Load(Shopping);
            else if (Pressed(keyboard.digit7Key, keyboard.numpad7Key)) Load(Prologo);
        }

        // Typing "cisterna" (only those letters matter, so WASD never interferes
        // beyond its own A/S presses) teleports the player to the nearest
        // authored cistern, loading that chunk's data when necessary.
        private void TickCisternCode(Keyboard keyboard)
        {
            if (walker.TraversalActive || walker.WakingUp) { typed = ""; return; }
            for (int i = 0; i < CisternLetterKeys.Length; i++)
            {
                var key = CisternLetterKeys[i];
                if (!keyboard[key].wasPressedThisFrame) continue;
                if (Time.unscaledTime - typedAt > 3f) typed = "";
                typedAt = Time.unscaledTime;
                typed += (char)('a' + ((int)key - (int)Key.A));
                if (typed.Length > 24) typed = typed.Substring(typed.Length - 24);
                if (!typed.EndsWith(CisternCode)) continue;
                typed = "";
                TeleportToCistern();
                return;
            }
        }

        private void TeleportToCistern()
        {
            var world = walker.GetComponentInParent<ProceduralWorld>();
            if (world == null || world.Settings == null)
            {
                Debug.LogWarning("Atalho 'cisterna': nenhuma cisterna nesta cena.");
                return;
            }

            // Look at real chunk data, not only the loaded ring: the nearest
            // cistern is often outside the streamed chunks around the player.
            Vector3 from = walker.transform.position;
            Vector2Int chunk = world.Coordinate(from);
            int radius = Mathf.Clamp(Mathf.CeilToInt(world.Settings.locationSpacing / world.Settings.chunkSize) + 1, 2, 4);
            PropRecord best = null; float bestDistance = float.MaxValue;
            for (int x = -radius; x <= radius; x++)
                for (int z = -radius; z <= radius; z++)
                {
                    var coordinate = chunk + new Vector2Int(x, z);
                    var record = world.Store.Load(coordinate) ?? world.Sampler.Generate(coordinate);
                    foreach (var prop in record.props)
                    {
                        if (prop.kind != PropKind.WaterTower) continue;
                        float distance = (new Vector2(prop.position.x - from.x, prop.position.z - from.z)).sqrMagnitude;
                        if (distance >= bestDistance) continue;
                        bestDistance = distance; best = prop;
                    }
                }
            if (best == null)
            {
                Debug.LogWarning("Atalho 'cisterna': não encontrei uma cisterna próxima.");
                return;
            }

            // If this cistern is already built, use its authored hatch to pick
            // the side; otherwise the hatch sits on the model's local +Z.
            Vector3 root = best.position;
            CisternAccess built = null;
            foreach (var access in CisternAccess.Live)
            {
                Vector2 delta = new Vector2(access.transform.position.x - root.x, access.transform.position.z - root.z);
                if (delta.sqrMagnitude < 2.25f) { built = access; break; }
            }
            Vector3 outward = built != null
                ? new Vector3(built.OpeningCenter.x - root.x, 0f, built.OpeningCenter.z - root.z)
                : Quaternion.Euler(0f, best.rotation, 0f) * Vector3.forward;
            if (outward.sqrMagnitude < .01f) outward = Vector3.forward;
            outward.Normalize();
            Vector3 spot = root + outward * 3.2f;
            spot.y = world.Sampler.MeshHeight(spot.x, spot.z) + .06f;
            float yaw = Quaternion.LookRotation(new Vector3(root.x - spot.x, 0f, root.z - spot.z)).eulerAngles.y;
            walker.Teleport(spot, yaw);
            Debug.Log($"Atalho 'cisterna': {Mathf.Sqrt(bestDistance):0} m até {best.id}.");
        }

        private void EnterBalneario()
        {
            var passage = walker.GetComponentInParent<WaterPassage>();
            if (passage != null)
            {
                passage.JumpToWaterWorld();
                return;
            }

            // Atacarejo has no water passage. Return to its host phase first;
            // ErmoBootstrap completes this request once the player is created.
            pendingBalnearioEntry = true;
            Load(Sitios);
        }

        private static void Load(string path)
        {
            if (PhaseTransition.Busy || SceneManager.GetActiveScene().path == path) return;
            PhaseTransition.Go(new PhaseDestination { scenePath = path, useSceneSpawn = true }, Color.black);
        }

        private static bool Pressed(KeyControl topRow, KeyControl keypad) =>
            topRow.wasPressedThisFrame || keypad.wasPressedThisFrame;

        public static void CompletePendingBalnearioEntry(WaterPassage passage)
        {
            if (!pendingBalnearioEntry || passage == null) return;
            pendingBalnearioEntry = false;
            passage.JumpToWaterWorld();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => pendingBalnearioEntry = false;
    }
}
