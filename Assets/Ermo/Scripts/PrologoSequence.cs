using System.Collections;
using UnityEngine;

namespace Ermo
{
    // The prologue screenplay, beat by beat:
    //   hall -> turnstile -> platform -> board -> seat 14 -> backpack -> earbuds
    //   -> departure -> normal road -> heavy blink -> repetition -> silence
    //   -> ceiling gone -> fall -> hard black -> wake lying in the Sítios.
    // The three look beats (window, down, up) drive the film, but every one of
    // them also has a timeout so the sequence never waits for the player.
    public sealed class PrologoSequence : MonoBehaviour
    {
        private enum Stage
        {
            Hall, Platform, Boarding, Inside, Seated, Backpack, Earbuds,
            Departure, Ride, Blink, Repeat, Silence, Ceiling, Fall, Black, Done
        }

        private FirstPersonWalker walker;
        private PrologoWorld world;
        private PrologoAudio audio;

        private Stage stage = Stage.Hall;
        private float stageTime;
        private float introFade = 1f;
        private float blinkAmount;
        private float blackAmount;
        private float promptAlpha;
        private string prompt;
        private bool seated;
        private float seatYaw, seatPitch = -5f, seatRoll;
        private bool autoFrame;
        private float autoFrameUntil;
        private float vibration;
        private bool stationHidden, repeatStarted;
        private bool ceilingRevealed;
        private float lookedDownAt = -1f;
        private bool autoDown;
        private float fallYaw;
        private Vector3 fallStart;
        private int glitchIndex;
        private bool arriving;
        private string caption;
        private float captionUntil;
        private GUIStyle promptStyle, hintStyle, captionStyle, cueStyle;

        private const float LookDownPitch = 42f;
        private const float LookUpPitch = -42f;

        public void Initialize(FirstPersonWalker player, PrologoWorld station, PrologoAudio sound,
            WorldSettings configuration)
        {
            walker = player;
            world = station;
            audio = sound;
            caption = "ALTO-FALANTE   Embarque do ERMO, box 2, quatorze e quarenta.";
            captionUntil = Time.time + 7f;
        }

        private void Update()
        {
            if (walker == null || world == null) return;
            if (walker.MenuOpen) return;

            float dt = Mathf.Min(Time.deltaTime, .05f);
            stageTime += dt;
            introFade = Mathf.MoveTowards(introFade, 0f, dt / 2.4f);
            promptAlpha = Mathf.MoveTowards(promptAlpha, prompt != null ? 1f : 0f, dt * 5f);

            switch (stage)
            {
                case Stage.Hall:
                    UpdateWalkingPrompt();
                    if (walker.InputLocked) break;
                    if (prompt == "passar a catraca" && GameInput.InteractPressed())
                    {
                        world.PassTurnstile();
                        audio.PlayTicket();
                        audio.PlayTurnstile();
                        prompt = null;
                        stage = Stage.Platform;
                        stageTime = 0f;
                    }
                    else if (prompt == "embarcar" && GameInput.InteractPressed())
                        StartCoroutine(Board());
                    break;

                case Stage.Platform:
                    UpdateWalkingPrompt();
                    if (walker.InputLocked) break;
                    if (prompt == "embarcar" && GameInput.InteractPressed())
                        StartCoroutine(Board());
                    break;

                case Stage.Boarding:
                    break;

                case Stage.Inside:
                    UpdateWalkingPrompt();
                    if (walker.InputLocked) break;
                    if (prompt == "sentar no assento 14" && GameInput.InteractPressed())
                        Sit();
                    break;

                case Stage.Seated:
                    UpdateSeatedLook(dt);
                    if (stageTime > .9f) prompt = "guardar a mochila";
                    if (prompt == "guardar a mochila" && GameInput.InteractPressed())
                    {
                        world.Bus.ShowBackpack();
                        audio.PlayRustle();
                        prompt = null;
                        stage = Stage.Backpack;
                        stageTime = 0f;
                    }
                    break;

                case Stage.Backpack:
                    UpdateSeatedLook(dt);
                    if (stageTime > .7f) prompt = "pôr os fones";
                    if (prompt == "pôr os fones" && GameInput.InteractPressed())
                    {
                        audio.SetMuffled(true);
                        audio.PlayRustle();
                        prompt = null;
                        stage = Stage.Earbuds;
                        stageTime = 0f;
                    }
                    break;

                case Stage.Earbuds:
                    UpdateSeatedLook(dt);
                    vibration = Mathf.MoveTowards(vibration, 1f, dt * .8f);
                    if (stageTime > 1.4f) BeginDeparture();
                    break;

                case Stage.Departure:
                    UpdateSeatedLook(dt);
                    UpdateDeparture(dt);
                    break;

                case Stage.Ride:
                    UpdateSeatedLook(dt);
                    vibration = 1f;
                    audio.SetEngine(.17f);
                    audio.SetRoad(.15f);
                    if (stageTime > 16f) BeginBlink();
                    break;

                case Stage.Blink:
                    UpdateSeatedLook(dt);
                    UpdateBlink(dt);
                    break;

                case Stage.Repeat:
                    UpdateSeatedLook(dt);
                    vibration = 1.25f;
                    world.Road.SetSpeed(22f + Mathf.Min(stageTime, 8f) * .45f);
                    audio.SetEngine(.18f);
                    audio.SetRoad(.17f);
                    int beat = Mathf.FloorToInt(stageTime / 4f);
                    if (beat > glitchIndex)
                    {
                        glitchIndex = beat;
                        audio.PlayGlitch();
                    }
                    if (stageTime > 14f) BeginSilence();
                    break;

                case Stage.Silence:
                    UpdateSeatedLook(dt);
                    UpdateSilence();
                    break;

                case Stage.Ceiling:
                    UpdateSeatedLook(dt);
                    if (!ceilingRevealed)
                    {
                        ceilingRevealed = true;
                        world.HideInterior();
                        world.RevealUpperWorld();
                        audio.PlayWind();
                        fallStart = walker.View.transform.position;
                        fallYaw = seatYaw;
                    }
                    if (stageTime > .8f)
                    {
                        stage = Stage.Fall;
                        stageTime = 0f;
                    }
                    break;

                case Stage.Fall:
                    UpdateFall(dt);
                    break;

                case Stage.Black:
                    if (!arriving && stageTime > 2f) LoadSitios();
                    break;

                case Stage.Done:
                    break;
            }
        }

        // ---------------- walking prompts ----------------

        private void UpdateWalkingPrompt()
        {
            prompt = null;
            if (stage == Stage.Hall)
            {
                if (Near(world.TurnstilePoint, 2.7f, .05f)) prompt = "passar a catraca";
                else if (Near(world.BusDoorPoint, 2.6f, -.05f)) prompt = "embarcar";
            }
            else if (stage == Stage.Platform)
            {
                if (Near(world.BusDoorPoint, 2.6f, -.05f)) prompt = "embarcar";
            }
            else if (stage == Stage.Inside && world.Bus != null)
            {
                if (Near(world.Bus.SeatPrompt, 1.7f, -1f)) prompt = "sentar no assento 14";
            }
        }

        private bool Near(Vector3 point, float radius, float minimumDot)
        {
            if (walker.View == null) return false;
            Vector3 eye = walker.View.transform.position;
            Vector3 flat = new Vector3(point.x - eye.x, 0f, point.z - eye.z);
            float distance = flat.magnitude;
            if (distance > radius) return false;
            Vector3 forward = walker.View.transform.forward;
            forward.y = 0f;
            if (forward.sqrMagnitude < .01f) return true;
            return Vector3.Dot(forward.normalized, flat.normalized) > minimumDot;
        }

        // ---------------- boarding and sitting ----------------

        private IEnumerator Board()
        {
            stage = Stage.Boarding;
            prompt = null;
            walker.InputLocked = true;
            audio.PlayDoor();
            for (float t = 0f; t < .36f; t += Time.deltaTime)
            {
                blackAmount = Mathf.Clamp01(t / .36f);
                yield return null;
            }
            blackAmount = 1f;
            world.HideBusExterior();
            world.ShowInterior();
            walker.SetSlidePose(world.Bus.StandFeet + Vector3.up * .02f, 180f, -3f, 1.65f);
            Physics.SyncTransforms();
            yield return null;
            walker.InputLocked = false;
            stage = Stage.Inside;
            stageTime = 0f;
            for (float t = 0f; t < .45f; t += Time.deltaTime)
            {
                blackAmount = 1f - Mathf.Clamp01(t / .45f);
                yield return null;
            }
            blackAmount = 0f;
        }

        private void Sit()
        {
            if (!walker.BeginTraversal(true)) return;
            seated = true;
            seatYaw = 0f;
            seatPitch = -5f;
            seatRoll = 0f;
            audio.PlaySeat();
            prompt = null;
            stage = Stage.Seated;
            stageTime = 0f;
            ApplySeatedPose();
        }

        private void UpdateSeatedLook(float dt)
        {
            if (!seated) return;
            Vector2 look = GameInput.LookDelta(dt);
            if (autoFrame)
            {
                if (look.sqrMagnitude > .0001f || Time.time > autoFrameUntil) autoFrame = false;
                else
                {
                    seatYaw = Mathf.MoveTowards(seatYaw, -68f, dt * 52f);
                    seatPitch = Mathf.MoveTowards(seatPitch, 0f, dt * 28f);
                }
            }
            seatYaw = Mathf.Clamp(seatYaw + look.x, -84f, 84f);
            seatPitch = Mathf.Clamp(seatPitch - look.y, -72f, 72f);
            ApplySeatedPose();
        }

        private void ApplySeatedPose()
        {
            if (!seated || world.Bus == null || walker.ViewOrientation == null) return;
            Vector3 feet = world.Bus.SeatFeet;
            float time = Time.time;
            if (vibration > .001f)
            {
                feet += Vector3.up * (Mathf.Sin(time * 26f) * .006f + Mathf.Sin(time * 11.3f) * .003f) * vibration;
                feet += Vector3.right * (Mathf.Sin(time * 17f) * .004f) * vibration;
            }
            walker.SetSlidePose(feet, seatYaw, seatPitch, 1.12f);
            float roll = seatRoll + Mathf.Sin(time * 3.1f) * .35f * vibration;
            walker.ViewOrientation.localRotation = Quaternion.Euler(seatPitch, 0f, roll);
        }

        // ---------------- the ride ----------------

        private void BeginDeparture()
        {
            audio.StartEngine();
            audio.SetEngine(.16f);
            audio.SetRoad(.04f);
            audio.PlayDeparturePA();
            if (world.Bus != null) world.Bus.ShowBackpack();
            autoFrame = true;
            autoFrameUntil = Time.time + 3.2f;
            stage = Stage.Departure;
            stageTime = 0f;
            caption = "PLATAFORMA 2   O ônibus parte para ERMO.";
            captionUntil = Time.time + 4f;
        }

        private void UpdateDeparture(float dt)
        {
            vibration = Mathf.MoveTowards(vibration, 1f, dt * .9f);
            if (!stationHidden && stageTime > 1.4f)
            {
                stationHidden = true;
                world.HideStation();
                world.ShowRoad();
                world.Road.SetSpeed(8f);
            }
            if (stationHidden)
            {
                world.Road.SetSpeed(Mathf.MoveTowards(world.Road.Speed, 16f, dt * 3f));
                audio.SetRoad(.13f);
            }
            if (stageTime > 5.5f)
            {
                stage = Stage.Ride;
                stageTime = 0f;
                world.Road.SetSpeed(16f);
            }
        }

        private void BeginBlink()
        {
            stage = Stage.Blink;
            stageTime = 0f;
            repeatStarted = false;
        }

        private void UpdateBlink(float dt)
        {
            float t = stageTime;
            blinkAmount = t < .16f ? Mathf.Clamp01(t / .16f)
                : t < .34f ? 1f
                : Mathf.Clamp01(1f - (t - .34f) / .24f);
            if (!repeatStarted && t > .16f)
            {
                repeatStarted = true;
                world.Road.EnterRepeat();
                world.Road.Jolt(19f);
                audio.PlayGlitch();
                // During the closed eyes, frame the left window so the
                // repetition is already there when the blink opens.
                seatYaw = -72f;
                seatPitch = -1f;
                autoFrame = false;
            }
            if (t > .9f)
            {
                blinkAmount = 0f;
                stage = Stage.Repeat;
                stageTime = 0f;
                glitchIndex = 0;
            }
        }

        private void BeginSilence()
        {
            stage = Stage.Silence;
            stageTime = 0f;
            lookedDownAt = -1f;
            autoDown = false;
            audio.FadeOutEngine();
            world.Road.SetSpeed(0f);
            caption = null;
        }

        private void UpdateSilence()
        {
            if (lookedDownAt < 0f)
            {
                if (seatPitch > LookDownPitch)
                {
                    lookedDownAt = stageTime;
                }
                else if (stageTime > 6f && !autoDown)
                {
                    autoDown = true;
                    lookedDownAt = stageTime;
                }
            }

            if (lookedDownAt >= 0f)
            {
                float sinceDown = stageTime - lookedDownAt;
                if (seatPitch < LookUpPitch || sinceDown > 7f)
                {
                    stage = Stage.Ceiling;
                    stageTime = 0f;
                    repeatStarted = false;
                    blackAmount = 0f;
                    world.Road.SetVisible(false);
                    audio.SetMuffled(true);
                }
            }
        }

        private void UpdateFall(float dt)
        {
            float u = Mathf.Clamp01(stageTime / 4.5f);
            fallYaw += dt * 46f;
            float lift = u * u * 41f;
            Vector3 position = fallStart + Vector3.up * lift + Vector3.right * Mathf.Sin(u * 7f) * 2.2f;
            float pitch = Mathf.Lerp(seatPitch, 46f, u);
            float roll = Mathf.Sin(u * 8f) * 28f + u * 120f;
            walker.SetSlidePose(position, fallYaw, pitch, 0f);
            walker.ViewOrientation.localRotation = Quaternion.Euler(pitch, 0f, roll);
            vibration = 0f;

            if (stageTime > 4.1f)
                blackAmount = Mathf.Clamp01((stageTime - 4.1f) / .3f);
            if (stageTime > 4.5f)
            {
                blackAmount = 1f;
                audio.StopEverything();
                stage = Stage.Black;
                stageTime = 0f;
            }
        }

        private void LoadSitios()
        {
            arriving = true;
            GameSession.ArrivingFromPrologue = true;
            PhaseTransition.Go(new PhaseDestination
            {
                scenePath = PhaseDestination.SitioScene,
                useSceneSpawn = true
            }, Color.black);
            stage = Stage.Done;
        }

        // ---------------- fade-ins and overlays ----------------

        private void OnGUI()
        {
            if (walker == null) return;
            if (promptStyle == null)
            {
                promptStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 15, alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, wordWrap = false
                };
                hintStyle = new GUIStyle(GUI.skin.label) { fontSize = 12, alignment = TextAnchor.MiddleCenter };
                captionStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 12, alignment = TextAnchor.MiddleCenter, wordWrap = true, fontStyle = FontStyle.Bold
                };
                cueStyle = new GUIStyle(GUI.skin.label) { fontSize = 13, alignment = TextAnchor.MiddleCenter };
            }

            float scale = Mathf.Clamp(Screen.height / 800f, .8f, 1.8f);
            GUI.matrix = Matrix4x4.Scale(Vector3.one * scale);
            float width = Screen.width / scale, height = Screen.height / scale;

            if (prompt != null && promptAlpha > .01f && !walker.MenuOpen && blackAmount < .01f)
            {
                float alpha = promptAlpha * (1f - blackAmount);
                var box = new Rect(width * .5f - 150f, height - 96f, 300f, 32f);
                GUI.color = new Color(0f, 0f, 0f, .55f * alpha);
                GUI.DrawTexture(new Rect(box.x - 12f, box.y - 5f, box.width + 24f, box.height + 10f), Texture2D.whiteTexture);
                GUI.color = new Color(.95f, .93f, .82f, alpha);
                GUI.Label(box, GameInput.InteractPrompt + "   " + prompt, promptStyle);
                GUI.color = Color.white;
            }

            if (caption != null && Time.time < captionUntil && blackAmount < .01f && !walker.MenuOpen)
            {
                float alpha = Mathf.Clamp01((captionUntil - Time.time) / 1.2f) * .78f;
                GUI.color = new Color(0f, 0f, 0f, .42f * alpha);
                GUI.DrawTexture(new Rect(width * .18f, height * .12f, width * .64f, 44f), Texture2D.whiteTexture);
                GUI.color = new Color(.92f, .90f, .78f, alpha);
                GUI.Label(new Rect(width * .18f, height * .12f + 2f, width * .64f, 40f), caption, captionStyle);
                GUI.color = Color.white;
            }

            if (walker.MenuOpen) return;

            if (stage == Stage.Hall && stageTime < 10f && blackAmount < .01f && introFade < .7f)
            {
                GUI.color = new Color(.94f, .97f, .83f, .75f);
                GUI.Label(new Rect(20f, height - 46f, width - 40f, 30f),
                    GameInput.MovePrompt + "  caminhar     " + GameInput.LookPrompt + "  olhar     " +
                    GameInput.InteractPrompt + "  interagir     " + GameInput.CrouchPrompt + "  agachar     " +
                    GameInput.PausePrompt + "  pausa", hintStyle);
                GUI.color = Color.white;
            }

            if (stage == Stage.Silence && stageTime > 3f && blackAmount < .01f)
            {
                string cue = lookedDownAt < 0f ? "olhe para baixo" : "olhe para o teto";
                float alpha = Mathf.Clamp01((stageTime - 3f) / 2f) * .34f;
                GUI.color = new Color(.84f, .82f, .74f, alpha);
                GUI.Label(new Rect(0f, height * .5f - 12f, width, 24f), cue, cueStyle);
                GUI.color = Color.white;
            }

            if (introFade > .001f)
            {
                GUI.color = new Color(0f, 0f, 0f, introFade);
                GUI.DrawTexture(new Rect(0f, 0f, width, height), Texture2D.whiteTexture);
            }
            if (blinkAmount > .001f)
            {
                GUI.color = new Color(0f, 0f, 0f, blinkAmount);
                GUI.DrawTexture(new Rect(0f, 0f, width, height), Texture2D.whiteTexture);
            }
            if (blackAmount > .001f)
            {
                GUI.color = new Color(0f, 0f, 0f, blackAmount);
                GUI.DrawTexture(new Rect(0f, 0f, width, height), Texture2D.whiteTexture);
            }
            GUI.color = Color.white;
        }
    }
}
