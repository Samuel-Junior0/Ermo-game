using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;

namespace Ermo
{
    // The Balneário does not fade into a loading screen: the player wakes with
    // their face against the cold aisle's glass-door freezer. This component
    // builds that freezer portal, plays the recoil and owns the door/water.
    public sealed class FreezerArrival : MonoBehaviour
    {
        // Layout-space point in front of the central glass-door freezer.
        public static readonly Vector3 ArrivalPoint = new Vector3(100.55f,.1f,36.0f);
        public const float ArrivalYaw = 90f;
        // The portal root sits on the door hinge, not the freezer centre.
        static readonly Vector3 PortalPoint = new Vector3(100.83f,0f,36.575f);
        static bool requested;

        // The Balneário vortex asks for the freezer arrival. Starting
        // Atacarejo directly (menu, validation) keeps the old vestibule.
        public static void RequestArrival() => requested = true;
        public static bool ConsumeRequest()
        {
            bool value = requested; requested = false; return value;
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetRequest() => requested = false;

        AtacarejoWorld world;
        FreezerPortal portal;
        FirstPersonWalker walker;
        public bool Ready { get; private set; }

        public void Build(AtacarejoWorld market, FirstPersonWalker player, Vector3 arrival, float yaw)
        {
            world = market; walker = player;
            transform.position = world.LayoutToWorld(PortalPoint);
            portal = gameObject.AddComponent<FreezerPortal>();
            portal.Build(world);
            StartCoroutine(Recoil(arrival,yaw));
        }

        IEnumerator Recoil(Vector3 arrival, float yaw)
        {
            if (walker == null) yield break;
            walker.BeginTraversal(true);
            Vector3 point = world.LayoutToWorld(arrival);
            walker.SetSlidePose(point,yaw,7f,1.55f);
            // Let the black fade clear on the face against the glass before
            // the small impact/recoil.
            yield return new WaitForSeconds(.75f);
            Vector3 back = Quaternion.Euler(0,yaw,0)*Vector3.back;
            const float duration = .5f;
            for (float t = 0; t < duration; t += Time.deltaTime)
            {
                float u = Mathf.Clamp01(t/duration);
                walker.SetSlidePose(point+back*(.17f*u),yaw,Mathf.Lerp(7f,1f,u),1.55f);
                yield return null;
            }
            walker.EndTraversal();
            Ready = true;
            portal.Arm();
        }

        // Survive the floating origin: the portal follows its layout address.
        void LateUpdate()
        {
            if (world == null) return;
            transform.position = world.LayoutToWorld(PortalPoint);
            transform.rotation = Quaternion.identity;
        }
    }

    // A normal glass-door freezer that happens to be the threshold. The leaf
    // is a real hinged mesh; the prompt uses AtacarejoUse.
    public sealed class FreezerPortal : MonoBehaviour
    {
        const float OpenAngle = 100f;
        const float OpenSpeed = 150f;
        const float PourSeconds = 4.2f;

        Transform pivot;
        GameObject sheet, puddle, insideWater;
        Material waterMaterial;
        float angle, pourTime;
        bool open, armed, pouring;

        public bool IsOpen => open;
        public string Prompt => open
            ? "Aperte E para fechar o vidro do freezer"
            : "Aperte E para abrir o vidro do freezer";
        public bool Armed => armed;
        public void Arm() => armed = true;

        public void Build(AtacarejoWorld world)
        {
            Material shell, glass;
            MaterialsFromFreezer(world,out shell,out glass);

            // Frame and shallow interior, sitting in front of the authored
            // freezer so the player reads one continuous glass-door unit.
            Part("Freezer frame top",new Vector3(.05f,1.93f,0f),new Vector3(.12f,.12f,.86f),shell);
            Part("Freezer frame bottom",new Vector3(.05f,.12f,0f),new Vector3(.12f,.12f,.86f),shell);
            Part("Freezer frame left",new Vector3(.05f,1.02f,-.43f),new Vector3(.12f,1.9f,.08f),shell);
            Part("Freezer frame right",new Vector3(.05f,1.02f,.43f),new Vector3(.12f,1.9f,.08f),shell);
            Part("Freezer dark interior",new Vector3(.23f,1.02f,0f),new Vector3(.03f,1.78f,.76f),shell);
            for (int shelf = 0; shelf < 3; shelf++)
            {
                Part("Freezer shelf",new Vector3(.16f,.68f+shelf*.38f,-.36f),
                    new Vector3(.16f,.028f,.7f),glass);
                for (int item = 0; item < 3; item++)
                    Part("Frozen product",new Vector3(.16f,.73f+shelf*.38f,-.22f+item*.22f),
                        new Vector3(.09f,.12f,.09f),Tint(shell,new Color(.35f+item*.18f,.45f+shelf*.12f,.52f)));
            }

            // Inner water visible through the glass until it pours out.
            insideWater = Part("Water inside the freezer",new Vector3(.15f,.95f,0f),
                new Vector3(.13f,1.28f,.65f),WaterTint(glass));

            // Real hinged leaf. It opens toward the aisle, not into the body.
            pivot = new GameObject("Freezer glass hinge").transform;
            pivot.SetParent(transform,false);
            pivot.localPosition = new Vector3(.02f,0f,0f);
            var leaf = Part("Freezer glass leaf",new Vector3(0f,1.15f,-.375f),
                new Vector3(.04f,1.38f,.76f),glass,true);
            leaf.transform.SetParent(pivot,true);
            Part("Freezer door handle",new Vector3(-.07f,1.15f,-.06f),
                new Vector3(.04f,.22f,.05f),shell).transform.SetParent(pivot,true);

            // Water pouring out of the open leaf and the puddle it leaves.
            waterMaterial = SlideWater();
            sheet = Quad("Freezer water pouring out",new Vector3(-.03f,1.34f,-.375f),.6f,1.32f,waterMaterial);
            sheet.SetActive(false);
            puddle = FlatQuad("Water on the cold aisle floor",new Vector3(-.1f,.012f,-.375f),.95f,.62f,waterMaterial);
            puddle.transform.localScale = Vector3.zero;
            puddle.SetActive(false);
        }

        public void Use()
        {
            if (!armed) return;
            open = !open;
            if (open)
            {
                pouring = true; pourTime = 0f;
                if (sheet != null) sheet.SetActive(true);
                if (puddle != null) { puddle.SetActive(true); puddle.transform.localScale = Vector3.zero; }
                if (insideWater != null) insideWater.SetActive(true);
                var splash = Resources.Load<AudioClip>("Ermo/Audio/water_jump");
                if (splash != null) AudioSource.PlayClipAtPoint(splash,transform.position,.65f);
            }
            else
            {
                pouring = false;
                if (sheet != null) sheet.SetActive(false);
                if (insideWater != null) insideWater.SetActive(false);
            }
        }

        void Update()
        {
            angle = Mathf.MoveTowards(angle,open ? OpenAngle : 0f,Time.deltaTime*OpenSpeed);
            if (pivot != null) pivot.localRotation = Quaternion.Euler(0,angle,0);
            if (!pouring) return;
            pourTime += Time.deltaTime;
            if (sheet != null)
                sheet.transform.localScale = new Vector3(1f,Mathf.Clamp01(pourTime/.35f),1f);
            if (puddle != null)
            {
                float spread = Mathf.Clamp01(pourTime/.8f);
                puddle.transform.localScale = new Vector3(spread,1f,spread);
            }
            if (pourTime >= PourSeconds)
            {
                pouring = false;
                if (sheet != null) sheet.SetActive(false);
                // Looking back shows a normal, dry freezer with products.
                if (insideWater != null) insideWater.SetActive(false);
            }
        }

        static void MaterialsFromFreezer(AtacarejoWorld world,out Material shell,out Material glass)
        {
            shell = null; glass = null;
            var prefab = world != null && world.Kit != null ? world.Kit.freezer : null;
            if (prefab != null)
            {
                var renderer = prefab.GetComponentInChildren<Renderer>();
                if (renderer != null && renderer.sharedMaterials.Length > 0)
                {
                    shell = renderer.sharedMaterials[0];
                    glass = renderer.sharedMaterials.Length > 1 ? renderer.sharedMaterials[1] : shell;
                }
            }
            if (shell == null) shell = Fallback(new Color(.16f,.20f,.22f),false);
            if (glass == null) glass = Fallback(new Color(.62f,.82f,.9f,.35f),true);
        }

        static Material Fallback(Color color, bool transparent)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Sprites/Default");
            var material = new Material(shader) { color = color };
            material.SetColor("_BaseColor",color);
            if (transparent) material.renderQueue = 3000;
            return material;
        }

        static Material Tint(Material source,Color color)
        {
            var material = source != null ? new Material(source) : Fallback(color,false);
            material.color = color;
            material.SetColor("_BaseColor",color);
            return material;
        }

        static Material WaterTint(Material source)
        {
            var material = Tint(source,new Color(.36f,.7f,.82f,.55f));
            material.renderQueue = 3000;
            return material;
        }

        static Material SlideWater()
        {
            var shader = Resources.Load<Shader>("Ermo/Water/SlideWater");
            var material = shader != null ? new Material(shader) : Fallback(new Color(.45f,.8f,.9f,.55f),true);
            if (material.HasProperty("_FlowDirection")) material.SetFloat("_FlowDirection",1f);
            return material;
        }

        GameObject Part(string name,Vector3 position,Vector3 scale,Material material,bool solid = false)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name; go.transform.SetParent(transform,false);
            go.transform.localPosition = position; go.transform.localScale = scale;
            var renderer = go.GetComponent<Renderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            if (!solid) Destroy(go.GetComponent<Collider>());
            return go;
        }

        GameObject Quad(string name,Vector3 topCenter,float width,float height,Material material)
        {
            var mesh = new Mesh { name = name };
            float half = width*.5f;
            mesh.vertices = new[] {
                new Vector3(0f,0f,-half),new Vector3(0f,0f,half),
                new Vector3(0f,-height,half),new Vector3(0f,-height,-half)
            };
            mesh.uv = new[] { new Vector2(0,0),new Vector2(1,0),new Vector2(1,1),new Vector2(0,1) };
            mesh.triangles = new[] { 0,1,2,0,2,3 };
            mesh.RecalculateNormals();
            var go = new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));
            go.transform.SetParent(transform,false);
            go.transform.localPosition = topCenter;
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            go.GetComponent<MeshRenderer>().sharedMaterial = material;
            return go;
        }

        GameObject FlatQuad(string name,Vector3 center,float width,float depth,Material material)
        {
            var mesh = new Mesh { name = name };
            float hw = width*.5f, hd = depth*.5f;
            mesh.vertices = new[] {
                new Vector3(-hw,0f,-hd),new Vector3(hw,0f,-hd),
                new Vector3(hw,0f,hd),new Vector3(-hw,0f,hd)
            };
            mesh.uv = new[] { new Vector2(0,0),new Vector2(1,0),new Vector2(1,1),new Vector2(0,1) };
            mesh.triangles = new[] { 0,2,1,0,3,2 };
            mesh.RecalculateNormals();
            var go = new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));
            go.transform.SetParent(transform,false);
            go.transform.localPosition = center;
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            go.GetComponent<MeshRenderer>().sharedMaterial = material;
            go.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            return go;
        }
    }
}
