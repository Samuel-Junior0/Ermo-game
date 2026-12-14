using UnityEngine;

namespace Ermo
{
    // The last stretch of the prologue, after the cutscene has walked the
    // passenger to seat 14: earbuds, departure, the ride, and falling asleep.
    // Everything here is automatic — the prologue is a cutscene to the end,
    // so the player's only input during these beats is looking around.
    public sealed class PrologoSequence : MonoBehaviour
    {
        private enum Stage { Waiting, Earbuds, Departure, Ride, Sleep, Black, Done }

        private FirstPersonWalker walker;
        private PrologoWorld world;
        private PrologoAudio audio;

        private Stage stage = Stage.Waiting;
        private float stageTime;
        private float blackAmount;
        private bool seated;
        private float seatYaw, seatPitch = -5f, seatRoll;
        private bool autoFrame;
        private float autoFrameUntil;
        private float vibration;
        private bool stationHidden;
        private float roadFade;
        private bool muffledForSleep;
        private bool arriving;
        private string caption;
        private float captionUntil;
        private GUIStyle captionStyle;

        public void Initialize(FirstPersonWalker player, PrologoWorld station, PrologoAudio sound)
        {
            walker = player;
            world = station;
            audio = sound;
        }

        // Called by the opening film the moment the passenger sits down.
        public void BeginSleepSequence()
        {
            seated = true;
            seatYaw = 0f;
            seatPitch = -5f;
            seatRoll = 0f;
            vibration = 0f;
            stage = Stage.Earbuds;
            stageTime = 0f;
            ApplySeatedPose();
        }

        private void Update()
        {
            if (walker == null || world == null || stage == Stage.Waiting) return;
            if (walker.MenuOpen) return;

            float dt = Mathf.Min(Time.deltaTime, .05f);
            stageTime += dt;

            switch (stage)
            {
                case Stage.Earbuds:
                    UpdateSeatedLook(dt);
                    // He already owns the earbuds; the gesture is off-screen and
                    // what matters is the sound closing around him.
                    if (stageTime > 1.3f) audio.SetMuffled(true);
                    if (stageTime > 2.2f) BeginDeparture();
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
                    if (stageTime > 9f) BeginSleep();
                    break;

                case Stage.Sleep:
                    UpdateSleep(dt);
                    break;

                case Stage.Black:
                    if (!arriving && stageTime > 1.5f) LoadSitios();
                    break;

                case Stage.Done:
                    break;
            }
        }

        // ---------------- seated look ----------------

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

            if (!stationHidden)
            {
                if (stageTime > 1.4f)
                {
                    // The station gives way to the road inside a short fade, so
                    // the change of scenery does not snap.
                    roadFade += dt;
                    blackAmount = Mathf.Clamp01(roadFade / .5f);
                    if (roadFade >= .5f)
                    {
                        stationHidden = true;
                        blackAmount = 1f;
                        world.HideStation();
                        world.ShowRoad();
                        world.Road.SetSpeed(8f);
                    }
                }
            }
            else
            {
                blackAmount = Mathf.MoveTowards(blackAmount, 0f, dt / .85f);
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

        // ---------------- falling asleep ----------------

        private void BeginSleep()
        {
            stage = Stage.Sleep;
            stageTime = 0f;
            caption = null;
            muffledForSleep = false;
            autoFrame = false;
        }

        private void UpdateSleep(float dt)
        {
            // The head sinks as the eyelids come down: the view drifts to the
            // floor, then the black takes over.
            seatPitch = Mathf.MoveTowards(seatPitch, 26f, dt * 9f);
            seatYaw = Mathf.MoveTowards(seatYaw, 0f, dt * 10f);
            vibration = Mathf.MoveTowards(vibration, 0f, dt * .55f);
            ApplySeatedPose();

            if (!muffledForSleep && stageTime > .5f)
            {
                muffledForSleep = true;
                audio.SetMuffled(true);
                audio.FadeOutEngine();
                audio.SetRoad(0f);
            }

            float u = Mathf.Clamp01((stageTime - .5f) / 2.7f);
            blackAmount = u * u * (3f - 2f * u);

            if (stageTime > 3.6f)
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

        // ---------------- overlays ----------------

        private void OnGUI()
        {
            if (walker == null) return;
            if (captionStyle == null)
                captionStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 12, alignment = TextAnchor.MiddleCenter, wordWrap = true, fontStyle = FontStyle.Bold
                };

            float scale = Mathf.Clamp(Screen.height / 800f, .8f, 1.8f);
            GUI.matrix = Matrix4x4.Scale(Vector3.one * scale);
            float width = Screen.width / scale, height = Screen.height / scale;

            if (caption != null && Time.time < captionUntil && blackAmount < .01f && !walker.MenuOpen)
            {
                float alpha = Mathf.Clamp01((captionUntil - Time.time) / 1.2f) * .78f;
                GUI.color = new Color(0f, 0f, 0f, .42f * alpha);
                GUI.DrawTexture(new Rect(width * .18f, height * .12f, width * .64f, 44f), Texture2D.whiteTexture);
                GUI.color = new Color(.92f, .90f, .78f, alpha);
                GUI.Label(new Rect(width * .18f, height * .12f + 2f, width * .64f, 40f), caption, captionStyle);
                GUI.color = Color.white;
            }

            if (blackAmount > .001f)
            {
                GUI.color = new Color(0f, 0f, 0f, blackAmount);
                GUI.DrawTexture(new Rect(0f, 0f, width, height), Texture2D.whiteTexture);
                GUI.color = Color.white;
            }
        }
    }
}
