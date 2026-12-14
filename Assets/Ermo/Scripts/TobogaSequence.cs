using System.Collections;
using UnityEngine;

namespace Ermo
{
    // The special tobogã's second half. It lives on the same sector root as
    // the flumes: the park closed tube hands the rider here, the sky flume
    // continues above the cloud sea, and the dark water pulls the camera into
    // the whirlpool. The Atacarejo loads while the lens is already underwater.
    public sealed class TobogaSequence : MonoBehaviour
    {
        FirstPersonWalker walker;
        WaterSlideRide parkRide, skyRide;
        Vector3 skyStart, vortexCenter;
        float skyYaw, skyPitch, waterSurface;
        Vector3 approach;
        float approachYaw;
        bool entered, vortexStarted;

        public void Initialize(WaterSlideRide park, WaterSlideRide sky,
            Vector3 start, float yaw, float pitch, Vector3 vortex, float surface)
        {
            parkRide = park; skyRide = sky; skyStart = start;
            skyYaw = yaw; skyPitch = pitch; vortexCenter = vortex; waterSurface = surface;
            if (skyRide != null) skyRide.SetSkyEnd(Vortex);
        }

        // Sector-local standing spot at the top of the model's own stairs.
        public Vector3 Approach => approach;
        public float ApproachForward => approachYaw;
        public void SetApproach(Vector3 point,float yaw) { approach = point; approachYaw = yaw; }

        // Called by the park ride when the closed tube ends. The rider is
        // already lying down and the park is far below the cloud layer.
        public void Enter(FirstPersonWalker player, WaterSlideRide from)
        {
            if (entered || player == null) return;
            entered = true;
            walker = player;
            if (from != null) from.StopRide(false);
            Vector3 feet = transform.TransformPoint(skyStart-Vector3.up*1.08f);
            player.SetSlidePose(feet,skyYaw,skyPitch,.38f);
            Physics.SyncTransforms();
            if (skyRide != null) skyRide.BeginRide(player,9f);
        }

        // Called by the sky ride when the dark water covers the camera.
        public void Vortex()
        {
            if (vortexStarted) return;
            vortexStarted = true;
            StartCoroutine(VortexRoutine());
        }

        IEnumerator VortexRoutine()
        {
            if (skyRide != null) skyRide.StopRide(false);
            var passage = walker != null ? walker.GetComponent<WaterPassage>() : null;
            passage?.SetSlideImmersion(true);
            float elapsed = 0f;
            const float duration = 3.4f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float u = Mathf.Clamp01(elapsed/duration);
                float angle = u*Mathf.PI*4.6f;
                float radius = Mathf.Lerp(15f,1.4f,u*u);
                float y = Mathf.Lerp(waterSurface+1.5f,waterSurface-16f,u*u);
                Vector3 point = transform.TransformPoint(vortexCenter+
                    new Vector3(Mathf.Cos(angle)*radius,y-vortexCenter.y,Mathf.Sin(angle)*radius));
                walker.SetVortexPose(point,angle*Mathf.Rad2Deg,Mathf.Lerp(3f,-26f,u),Mathf.Lerp(0f,46f,u),1.15f);
                yield return null;
            }
            yield return new WaitForSeconds(.3f);
            FreezerArrival.RequestArrival();
            if (PhaseTransition.Go(new PhaseDestination
                { scenePath = AtacarejoWorld.ScenePath, useSceneSpawn = true },Color.black)) yield break;
            // A failed transition must never leave the player stuck underwater.
            walker?.EndTraversal();
        }
    }
}
