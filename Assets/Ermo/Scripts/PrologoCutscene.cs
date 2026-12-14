using System.Collections;
using UnityEngine;

namespace Ermo
{
    // The prologue is a first-person film from the first frame to the last:
    // the camera is the passenger's own eyes. He walks the hall, passes the
    // catraca, crosses the gate, reaches the bus, watches the door swing open,
    // climbs the stairs, walks the aisle, sets the backpack down and sits.
    // Nothing here is playable; Enter/Esc skips straight to the seat, where the
    // sleep sequence takes over.
    public sealed class PrologoCutscene : MonoBehaviour
    {
        private FirstPersonWalker walker;
        private PrologoWorld world;
        private PrologoSequence sequence;
        private PrologoAudio audio;
        private PauseMenu menu;

        // The walk before a cut fades out on its last steps and the walk after
        // it fades in already moving, so the passenger never stands still
        // between shots.
        private const float CutFadeOut = 1.1f;
        private const float CutFadeIn = 1f;

        private float black = 1f;
        private string caption;
        private float captionUntil, stepTimer, walkPhase;
        private bool skipping, finished, releaseMenu, turnstilePassed;
        private GUIStyle captionStyle, skipStyle;

        public void Initialize(FirstPersonWalker player, PrologoWorld station, PrologoSequence sleep,
            PrologoAudio sound, PauseMenu pause)
        {
            walker = player;
            world = station;
            sequence = sleep;
            audio = sound;
            menu = pause;
            if (walker != null) walker.InputLocked = true;
            if (menu != null) menu.Blocked = true;
        }

        private void Start()
        {
            if (walker != null && world != null) StartCoroutine(Play());
        }

        private void Update()
        {
            if (finished || walker == null) return;
            // The film owns the camera, so the controller stays inert: no
            // gravity or depenetration while the camera is inside the coach.
            // BeginTraversal refuses while the player is still "waking up", so
            // it is retried until the walker accepts it.
            if (!walker.TraversalActive) walker.BeginTraversal(true);
            if (GameInput.SubmitPressed() || GameInput.CancelPressed()) skipping = true;
        }

        // Unblock the pause screen one frame after the film so the Esc that
        // skipped it does not open the menu on the same press.
        private void LateUpdate()
        {
            if (!releaseMenu) return;
            releaseMenu = false;
            if (menu != null) menu.Blocked = false;
        }

        private IEnumerator Play()
        {
            // Fade in already walking into the hall.
            var walkStart = new Vector3(.45f, .06f, -28.2f);
            Pose(walkStart, 6f, -2f, 1.65f);
            for (float time = 0f; time < 1.2f; time += Time.deltaTime)
            {
                if (skipping) break;
                black = 1f - Mathf.Clamp01(time / 1.1f);
                yield return null;
            }
            black = 0f;
            if (skipping) { yield return EndFilm(); yield break; }

            // 1. The hall.
            if (audio != null) audio.PlayPA(0, .28f);
            Caption("RODOVIÁRIA MUNICIPAL · 14:32", 5f);
            yield return Walk(walkStart, new Vector3(.2f, .06f, -21.8f), 4.2f, 6f, -2f, -2f, -3f, cutOut: true);
            if (skipping) { yield return EndFilm(); yield break; }

            // 2. The catraca.
            yield return CutTo(new Vector3(0f, .06f, -1.6f), 0f, -5f);
            Caption("PASSAGEM · ERMO · BOX 2 · 14:40", 6f);
            yield return Walk(new Vector3(0f, .06f, -1.6f), new Vector3(0f, .06f, 7.4f), 5f,
                0f, 0f, -5f, -2f, cutIn: true, cutOut: true);
            if (skipping) { yield return EndFilm(); yield break; }

            // 3. Through the gate onto the platform.
            yield return CutTo(new Vector3(-.2f, .06f, 20.4f), -5f, -2f);
            yield return Walk(new Vector3(-.2f, .06f, 20.4f), new Vector3(-1.4f, .06f, 29.4f), 4.4f,
                -5f, -3f, -2f, 0f, cutIn: true, cutOut: true);
            if (skipping) { yield return EndFilm(); yield break; }

            // 4. The bus. Cut next to the box.
            yield return CutTo(new Vector3(-4.2f, .06f, 49.6f), -4f, -1f);
            Caption("PLATAFORMA 2 · EMBARQUE PELO BOX 2", 5f);
            yield return Walk(new Vector3(-4.2f, .06f, 49.6f), new Vector3(-4.5f, .06f, 55.9f), 4.2f,
                -4f, -14f, -1f, -3f, cutIn: true);
            if (skipping) { yield return EndFilm(); yield break; }

            // 5. Stop and look at the door.
            yield return Look(new Vector3(-4.5f, .06f, 55.9f), -14f, -71f, -3f, -9f, .8f);
            if (skipping) { yield return EndFilm(); yield break; }

            // 6. The door opens.
            world.SetBusDoorOpen(1f);
            if (audio != null) audio.PlayDoor();
            for (float time = 0f; time < 1.3f; time += Time.deltaTime)
            {
                if (skipping) break;
                Pose(new Vector3(-4.5f, .06f, 55.9f), -71f, -9f, 1.65f);
                yield return null;
            }
            if (skipping) { yield return EndFilm(); yield break; }

            // 7. Approach and climb the stairs, still in his eyes.
            yield return Board();
            if (skipping) { yield return EndFilm(); yield break; }

            // 8. Inside, in the aisle.
            yield return FlashCut(() =>
            {
                world.ShowInterior();
                Pose(new Vector3(-7.6f, 1.284f, 55.4f), 180f, -3f, 1.65f);
            });
            yield return Walk(new Vector3(-7.6f, 1.284f, 55.4f), new Vector3(-7.6f, 1.284f, 51.72f), 3.2f,
                180f, 180f, -3f, -5f, cutIn: true);
            if (skipping) { yield return EndFilm(); yield break; }

            // 9. Turn to seat 14.
            yield return Look(new Vector3(-7.6f, 1.284f, 51.72f), 180f, -90f, -5f, -16f, .6f);
            if (skipping) { yield return EndFilm(); yield break; }

            // 10. Set the backpack on the floor.
            yield return BagShot();
            if (skipping) { yield return EndFilm(); yield break; }

            // 11. Sit down.
            yield return SitShot();
            if (skipping) { yield return EndFilm(); yield break; }

            yield return EndFilm();
        }

        // ---------------- shots ----------------

        // A cut between two places. The shot before it has already faded out
        // over its last steps; this only holds the black for a beat and jumps,
        // and the next walk fades back in while the passenger is walking.
        private IEnumerator CutTo(Vector3 feet, float yaw, float pitch)
        {
            black = 1f;
            Pose(feet, yaw, pitch, 1.65f);
            // A single black frame hides the jump; the very next walk is already
            // in motion when the fade-in starts.
            yield return null;
        }

        private IEnumerator Walk(Vector3 fromFeet, Vector3 toFeet, float duration,
            float yawFrom, float yawTo, float pitchFrom, float pitchTo,
            bool cutIn = false, bool cutOut = false)
        {
            float speed = duration > .01f ? Vector3.Distance(fromFeet, toFeet) / duration : 0f;
            float stepInterval = Mathf.Clamp(.66f / Mathf.Max(speed, .2f), .3f, .8f);
            stepTimer = 0f;
            for (float time = 0f; time < duration; time += Time.deltaTime)
            {
                if (skipping) yield break;
                // Motion starts at full speed and eases down to the stop, so the
                // fade-in always lands on a shot that is clearly walking.
                float u = Mathf.Clamp01(time / duration);
                float k = 1f - Mathf.Pow(1f - u, 1.6f);
                Vector3 feet = Vector3.Lerp(fromFeet, toFeet, k);
                walkPhase += Time.deltaTime * speed * 5.6f;
                StepBob(ref feet);

                if (cutIn) black = Mathf.Clamp01(1f - time / CutFadeIn);
                if (cutOut) black = Mathf.Max(black, Mathf.Clamp01(1f - (duration - time) / CutFadeOut));

                float yaw = Mathf.LerpAngle(yawFrom, yawTo, k) + Mathf.Sin(walkPhase * .5f) * .7f;
                float pitch = Mathf.Lerp(pitchFrom, pitchTo, k) + Mathf.Sin(walkPhase) * .35f;
                Pose(feet, yaw, pitch, 1.65f);

                stepTimer += Time.deltaTime;
                if (stepTimer > stepInterval)
                {
                    stepTimer = 0f;
                    if (audio != null) audio.PlayStep();
                }
                if (!turnstilePassed && feet.z > 3.2f)
                {
                    turnstilePassed = true;
                    world.PassTurnstile();
                    if (audio != null)
                    {
                        audio.PlayTicket();
                        audio.PlayTurnstile();
                    }
                }
                yield return null;
            }
            if (cutIn || cutOut) black = cutOut ? 1f : 0f;
            Pose(toFeet, yawTo, pitchTo, 1.65f);
        }

        private IEnumerator Look(Vector3 feet, float yawFrom, float yawTo, float pitchFrom, float pitchTo,
            float duration)
        {
            for (float time = 0f; time < duration; time += Time.deltaTime)
            {
                if (skipping) yield break;
                float k = Mathf.SmoothStep(0f, 1f, time / duration);
                Pose(feet, Mathf.LerpAngle(yawFrom, yawTo, k), Mathf.Lerp(pitchFrom, pitchTo, k), 1.65f);
                yield return null;
            }
            Pose(feet, yawTo, pitchTo, 1.65f);
        }

        private IEnumerator Board()
        {
            // The imported coach has a high cabin: the door sill is at 0.53
            // and the aisle at 1.28, with treads at 0.68, 0.85 and 1.01 just
            // inside the door. The camera crosses the doorway while still low
            // so it passes under the header, then the black takes over.
            Vector3 from = new Vector3(-4.5f, .06f, 55.9f);
            Vector3 sill = new Vector3(-6.02f, .06f, 56.35f);
            Vector3 top = new Vector3(-6.96f, 1.01f, 56.35f);

            for (float time = 0f; time < 1f; time += Time.deltaTime)
            {
                if (skipping) yield break;
                float k = Mathf.SmoothStep(0f, 1f, time / 1f);
                Vector3 feet = Vector3.Lerp(from, sill, k);
                walkPhase += Time.deltaTime * 1.4f * 5.6f;
                StepBob(ref feet);
                Pose(feet, Mathf.LerpAngle(-71f, -86f, k), Mathf.Lerp(-9f, -16f, k), 1.65f);
                yield return null;
            }

            for (float time = 0f; time < 1.4f; time += Time.deltaTime)
            {
                if (skipping) yield break;
                float k = Mathf.SmoothStep(0f, 1f, time / 1.4f);
                Vector3 feet = Vector3.Lerp(sill, top, k);
                walkPhase += Time.deltaTime * .8f * 5.6f;
                StepBob(ref feet);
                // The last steps up the stairs already darken into the cut.
                black = Mathf.Max(black, Mathf.Clamp01(1f - (1.4f - time) / 1.25f));
                Pose(feet, Mathf.LerpAngle(-86f, -92f, k), Mathf.Lerp(-16f, -2f, k), 1.65f);
                yield return null;
            }
            if (audio != null) audio.PlayStep(.13f);
        }

        private IEnumerator BagShot()
        {
            Vector3 feet = new Vector3(-7.6f, 1.284f, 51.72f);
            bool bagDropped = false;
            for (float time = 0f; time < 1.9f; time += Time.deltaTime)
            {
                if (skipping) yield break;
                float phase = time / 1.9f;
                float bend = phase < .35f ? Mathf.SmoothStep(0f, 1f, phase / .35f)
                    : phase < .58f ? 1f
                    : Mathf.SmoothStep(1f, 0f, (phase - .58f) / .42f);
                if (!bagDropped && bend > .85f)
                {
                    bagDropped = true;
                    if (world.Bus != null) world.Bus.ShowBackpack();
                    if (audio != null) audio.PlayRustle();
                }
                Pose(feet, -90f, Mathf.Lerp(-16f, -58f, bend), Mathf.Lerp(1.65f, 1.05f, bend));
                yield return null;
            }
            Pose(feet, -90f, -16f, 1.65f);
        }

        private IEnumerator SitShot()
        {
            Vector3 from = new Vector3(-7.6f, 1.284f, 51.72f);
            Vector3 seat = world.Bus != null ? world.Bus.SeatFeet : new Vector3(-8.9f, 1.284f, 51.64f);
            for (float time = 0f; time < 1.3f; time += Time.deltaTime)
            {
                if (skipping) yield break;
                float k = Mathf.SmoothStep(0f, 1f, time / 1.3f);
                Pose(Vector3.Lerp(from, seat, k),
                    Mathf.LerpAngle(-90f, 0f, k),
                    Mathf.Lerp(-16f, -5f, k),
                    Mathf.Lerp(1.65f, 1.12f, k));
                yield return null;
            }
            Pose(seat, 0f, -5f, 1.12f);
        }

        // ---------------- transition into the interior ----------------

        // Cut into the bus: the door shot fades out, the switch happens in
        // black, and the aisle walk fades back in already walking.
        private IEnumerator FlashCut(System.Action action)
        {
            float from = black;
            for (float time = 0f; time < .3f; time += Time.deltaTime)
            {
                black = Mathf.Lerp(from, 1f, Mathf.Clamp01(time / .3f));
                yield return null;
            }
            black = 1f;
            action?.Invoke();
            for (float time = 0f; time < .08f; time += Time.deltaTime)
                yield return null;
        }

        private IEnumerator EndFilm()
        {
            for (float time = 0f; time < .45f; time += Time.deltaTime)
            {
                black = Mathf.Clamp01(time / .45f);
                yield return null;
            }
            black = 1f;
            world.SetBusDoorOpen(0f);

            // If the film was skipped before boarding, make sure the cabin is
            // the one the player wakes into.
            world.ShowInterior();
            if (world.Bus != null) world.Bus.ShowBackpack();

            if (walker != null && world != null && world.Bus != null)
            {
                walker.InputLocked = false;
                walker.BeginTraversal(true);
                walker.SetSlidePose(world.Bus.SeatFeet, 0f, -5f, 1.12f);
            }
            if (sequence != null) sequence.BeginSleepSequence();

            finished = true;
            releaseMenu = true;
            for (float time = 0f; time < .8f; time += Time.deltaTime)
            {
                black = 1f - Mathf.Clamp01(time / .8f);
                yield return null;
            }
            black = 0f;
        }

        // ---------------- camera ----------------

        private void StepBob(ref Vector3 feet)
        {
            feet.y += Mathf.Abs(Mathf.Sin(walkPhase)) * .028f;
        }

        private void Pose(Vector3 feet, float yaw, float pitch, float eyeHeight)
        {
            if (walker == null) return;
            walker.SetSlidePose(feet, yaw, pitch, eyeHeight);
            if (walker.ViewOrientation != null)
                walker.ViewOrientation.localRotation =
                    Quaternion.Euler(pitch, 0f, Mathf.Sin(walkPhase * .5f) * .8f);
        }

        private void Caption(string text, float seconds)
        {
            caption = text;
            captionUntil = Time.time + seconds;
        }

        private void OnGUI()
        {
            if (captionStyle == null)
            {
                captionStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 12, alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold
                };
                skipStyle = new GUIStyle(GUI.skin.label) { fontSize = 11, alignment = TextAnchor.MiddleRight };
            }

            Matrix4x4 previous = GUI.matrix;
            float scale = Mathf.Clamp(Screen.height / 800f, .8f, 1.8f);
            GUI.matrix = Matrix4x4.Scale(Vector3.one * scale);
            float width = Screen.width / scale, height = Screen.height / scale;
            float bar = height * .10f;

            if (!finished)
            {
                GUI.color = Color.black;
                GUI.DrawTexture(new Rect(0f, 0f, width, bar), Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(0f, height - bar, width, bar), Texture2D.whiteTexture);

                if (caption != null && Time.time < captionUntil)
                {
                    float alpha = Mathf.Clamp01((captionUntil - Time.time) / 1.2f) * .88f;
                    GUI.color = new Color(.92f, .90f, .78f, alpha);
                    GUI.Label(new Rect(0f, height - bar - 32f, width, 24f), caption, captionStyle);
                }

                GUI.color = new Color(.95f, .93f, .82f, .32f);
                GUI.Label(new Rect(width - 236f, height - bar - 26f, 210f, 20f),
                    GameInput.ConfirmPrompt + "   pular", skipStyle);
            }

            if (black > .001f)
            {
                GUI.color = new Color(0f, 0f, 0f, black);
                GUI.DrawTexture(new Rect(0f, 0f, width, height), Texture2D.whiteTexture);
            }

            GUI.color = Color.white;
            GUI.matrix = previous;
        }
    }
}
