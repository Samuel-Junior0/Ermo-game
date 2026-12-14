using System.Collections.Generic;
using UnityEngine;

namespace Ermo
{
    // Loads the three authored concrete tobogã variants. The flume centreline
    // comes from the real mesh; the exit socket is snapped to the pool edge so
    // only the tube tip crosses the waterline. Every support and the stairs
    // stay on the deck side.
    public static class TobogaModel
    {
        static readonly string[] ResourcePaths =
        {
            "Ermo/Toboga/Toboga_Alta",
            "Ermo/Toboga/Toboga_Curvada",
            "Ermo/Toboga/Toboga_Aberta"
        };
        sealed class Model
        {
            public GameObject prefab;
            public List<Vector3> centres;
            public Bounds body;
            public Vector3 edge, inward;
            public bool valid;
        }
        static readonly Model[] models = new Model[3];
        static readonly bool[] tried = new bool[3];

        public static bool Build(Transform sectorRoot,BalnearioLayout layout,BalnearioLayout.Pool runout,
            int variant,Material shell,Material metal,out GameObject model,out List<Vector3> path,
            out Vector3 start,out Vector3 exit)
        {
            model = null; path = null; start = exit = Vector3.zero;
            var data = Load(variant);
            if (data == null || !data.valid || data.prefab == null) return false;
            var instance = Object.Instantiate(data.prefab,sectorRoot,false);
            instance.name = "Authored tobogã "+variant;
            instance.transform.localPosition = Vector3.zero;
            instance.transform.localRotation = Quaternion.identity;
            instance.transform.localScale = Vector3.one;
            var filter = FindSlider(instance);
            if (filter == null || filter.sharedMesh == null || !filter.sharedMesh.isReadable)
            {
                Object.Destroy(instance);
                return false;
            }

            if (!ChooseEdge(layout,runout,data,out Vector3 edgePoint,out Vector2 inward))
            {
                // Last resort: the pool edge opposite the ladder, never the
                // middle of the water.
                int index = (runout.exitEdge+runout.outline.Count/2)%runout.outline.Count;
                Vector2 edge = runout.outline[index];
                edgePoint = new Vector3(edge.x,0f,edge.y);
                inward = -BalnearioLayout.OutwardNormal(runout,index).normalized;
            }
            Vector3 localInward = data.inward; localInward.y = 0f;
            Vector3 worldInward = new Vector3(inward.x,0f,inward.y);
            float yaw = localInward.sqrMagnitude > .001f && worldInward.sqrMagnitude > .001f
                ? Vector3.SignedAngle(localInward.normalized,worldInward.normalized,Vector3.up) : 0f;
            Quaternion rotation = Quaternion.Euler(0,yaw,0);
            Vector3 edgePlan = new Vector3(data.edge.x,0f,data.edge.z);
            Vector3 position = new Vector3(edgePoint.x,BalnearioLayout.LowerDeck,edgePoint.y)
                -rotation*edgePlan;
            position.y = BalnearioLayout.LowerDeck;
            instance.transform.localPosition = position;
            instance.transform.localRotation = rotation;
            instance.transform.localScale = Vector3.one;

            var trs = Matrix4x4.TRS(position,rotation,Vector3.one);
            path = new List<Vector3>(data.centres.Count*4);
            for (int i = 0; i < data.centres.Count; i++)
                path.Add(trs.MultiplyPoint3x4(data.centres[i]));
            path = Resample(path,4);
            start = path[0];
            exit = path[path.Count-1];

            Prepare(instance,filter,shell,metal);
            model = instance;
            return true;
        }

        static Model Load(int variant)
        {
            variant = Mathf.Clamp(variant,0,2);
            if (tried[variant]) return models[variant];
            tried[variant] = true;
            var model = new Model();
            models[variant] = model;
            model.prefab = Resources.Load<GameObject>(ResourcePaths[variant]);
            if (model.prefab == null) return model;
            var template = Object.Instantiate(model.prefab);
            template.name = "Toboga template";
            var filter = FindSlider(template);
            if (filter == null || filter.sharedMesh == null || !filter.sharedMesh.isReadable)
            {
                Object.Destroy(template);
                return model;
            }
            Matrix4x4 toRoot = template.transform.worldToLocalMatrix*filter.transform.localToWorldMatrix;
            model.centres = ExtractCentreline(filter.sharedMesh,toRoot);
            model.body = ModelBounds(template);
            var exit = FindTransform(template,"Exit_Socket");
            if (model.centres != null && model.centres.Count >= 2)
            {
                // Use the real tube tangent for the passage direction; the
                // socket marker is only the edge position (FBX axis-safe).
                model.inward = (model.centres[model.centres.Count-1]-
                    model.centres[model.centres.Count-2]).normalized;
                model.edge = exit != null
                    ? template.transform.InverseTransformPoint(exit.position)
                    : model.centres[model.centres.Count-1]-model.inward*.30f;
            }
            else if (exit != null)
            {
                model.edge = template.transform.InverseTransformPoint(exit.position);
                model.inward = template.transform.InverseTransformDirection(exit.forward);
            }
            Object.Destroy(template);
            model.valid = model.centres != null && model.centres.Count >= 4 &&
                model.inward.sqrMagnitude > .001f;
            return model;
        }

        // The body must sit on the deck; only the tube tip may cross the pool
        // edge. Candidate edges are scored by how much clear deck they leave.
        static bool ChooseEdge(BalnearioLayout layout,BalnearioLayout.Pool pool,Model data,
            out Vector3 point,out Vector2 inward)
        {
            point = Vector3.zero; inward = Vector2.zero;
            if (pool == null || pool.outline.Count < 8) return false;
            float best = float.MinValue; Vector3 bestPoint = Vector3.zero; Vector2 bestInward = Vector2.zero;
            Vector3 localInward = data.inward; localInward.y = 0f;
            for (int i = 0; i < pool.outline.Count; i += 2)
            {
                Vector2 edge = pool.outline[i];
                Vector2 direction = -BalnearioLayout.OutwardNormal(pool,i).normalized;
                if (direction.sqrMagnitude < .5f) continue;
                float yaw = localInward.sqrMagnitude > .001f
                    ? Vector3.SignedAngle(localInward.normalized,new Vector3(direction.x,0f,direction.y),Vector3.up) : 0f;
                Quaternion rotation = Quaternion.Euler(0,yaw,0);
                Vector3 root = new Vector3(edge.x,BalnearioLayout.LowerDeck,edge.y)
                    -rotation*new Vector3(data.edge.x,0f,data.edge.z);
                bool blocked = false;
                float clearance = float.MaxValue;
                for (int corner = 0; corner < 8; corner++)
                {
                    Vector3 local = new Vector3(
                        (corner & 1) == 0 ? data.body.min.x : data.body.max.x,
                        (corner & 2) == 0 ? data.body.min.y : data.body.max.y,
                        (corner & 4) == 0 ? data.body.min.z : data.body.max.z);
                    Vector3 world = root+rotation*local;
                    Vector2 plan = new Vector2(world.x,world.z);
                    float edgeDistance = pool.EdgeDistance(plan);
                    clearance = Mathf.Min(clearance,edgeDistance);
                    // Allow the designed 0.30 m tube tip over the coping only.
                    if (pool.Contains(plan) && edgeDistance > .55f) blocked = true;
                    if (layout.InCirculation(plan,.45f)) blocked = true;
                    foreach (var other in layout.pools)
                    {
                        if (other == pool) continue;
                        if (other.Contains(plan) || other.EdgeDistance(plan) < .9f) blocked = true;
                    }
                    foreach (Vector2 kiosk in layout.kiosks)
                        if (Vector2.Distance(plan,kiosk) < 1.8f) blocked = true;
                }
                if (blocked) continue;
                // Keep the deck clear near the pool's own exit ladder.
                if (Mathf.Abs(i-pool.exitEdge) < 6) clearance -= 8f;
                if (clearance > best) { best = clearance; bestPoint = new Vector3(edge.x,0f,edge.y); bestInward = direction; }
            }
            if (best == float.MinValue) return false;
            point = bestPoint; inward = bestInward;
            return true;
        }

        static Bounds ModelBounds(GameObject root)
        {
            bool first = true; Bounds bounds = new Bounds();
            foreach (var renderer in root.GetComponentsInChildren<Renderer>(true))
            {
                if (renderer is ParticleSystemRenderer) continue;
                var rb = renderer.bounds;
                for (int i = 0; i < 8; i++)
                {
                    Vector3 corner = new Vector3(
                        (i & 1) == 0 ? rb.min.x : rb.max.x,
                        (i & 2) == 0 ? rb.min.y : rb.max.y,
                        (i & 4) == 0 ? rb.min.z : rb.max.z);
                    Vector3 local = root.transform.InverseTransformPoint(corner);
                    if (first) { bounds = new Bounds(local,Vector3.zero); first = false; }
                    else bounds.Encapsulate(local);
                }
            }
            return bounds;
        }

        static Transform FindTransform(GameObject root,string name)
        {
            foreach (var child in root.GetComponentsInChildren<Transform>(true))
                if (child.name == name) return child;
            return null;
        }

        static MeshFilter FindSlider(GameObject root)
        {
            MeshFilter best = null; int most = 0;
            foreach (var filter in root.GetComponentsInChildren<MeshFilter>(true))
            {
                var mesh = filter.sharedMesh;
                if (mesh == null || mesh.vertexCount <= most) continue;
                best = filter; most = mesh.vertexCount;
            }
            return best;
        }

        static void Prepare(GameObject root,MeshFilter slider,Material shell,Material metal)
        {
            foreach (var filter in root.GetComponentsInChildren<MeshFilter>(true))
            {
                filter.gameObject.SetActive(true);
                bool isSlider = filter == slider;
                var renderer = filter.GetComponent<MeshRenderer>();
                if (renderer != null && isSlider) renderer.sharedMaterial = shell;
                if (isSlider) continue;
                if (filter.sharedMesh == null || filter.GetComponent<Collider>() != null) continue;
                var collider = filter.gameObject.AddComponent<MeshCollider>();
                collider.sharedMesh = filter.sharedMesh;
            }
        }

        static List<Vector3> ExtractCentreline(Mesh mesh,Matrix4x4 toRoot)
        {
            Vector3[] source = mesh.vertices;
            var canonical = new int[source.Length];
            var positions = new List<Vector3>();
            var lookup = new Dictionary<Vector3Int,int>();
            for (int i = 0; i < source.Length; i++)
            {
                Vector3 p = toRoot.MultiplyPoint3x4(source[i]);
                var key = new Vector3Int(Mathf.RoundToInt(p.x*1000f),Mathf.RoundToInt(p.y*1000f),Mathf.RoundToInt(p.z*1000f));
                if (!lookup.TryGetValue(key,out int index))
                {
                    index = positions.Count; positions.Add(p); lookup.Add(key,index);
                }
                canonical[i] = index;
            }

            var edgeCount = new Dictionary<long,int>();
            var adjacency = new List<int>[positions.Count];
            for (int i = 0; i < adjacency.Length; i++) adjacency[i] = new List<int>();
            int[] tris = mesh.triangles;
            for (int i = 0; i+2 < tris.Length; i += 3)
            {
                AddEdge(canonical[tris[i]],canonical[tris[i+1]],edgeCount,adjacency);
                AddEdge(canonical[tris[i+1]],canonical[tris[i+2]],edgeCount,adjacency);
                AddEdge(canonical[tris[i+2]],canonical[tris[i]],edgeCount,adjacency);
            }

            var boundary = new HashSet<int>();
            foreach (var pair in edgeCount)
                if (pair.Value == 1)
                {
                    boundary.Add((int)(pair.Key>>32));
                    boundary.Add((int)(pair.Key&0xffffffff));
                }
            if (boundary.Count == 0) return null;
            var loops = BoundaryLoops(boundary,edgeCount);
            if (loops.Count == 0) return null;
            List<int> top = loops[0]; float topY = float.MinValue;
            foreach (var loop in loops)
            {
                float y = 0f;
                foreach (int v in loop) y += positions[v].y;
                y /= loop.Count;
                if (y > topY) { topY = y; top = loop; }
            }

            var centres = new List<Vector3>();
            var ring = new HashSet<int>(top);
            var previous = new HashSet<int>();
            for (int guard = 0; guard < 128 && ring.Count > 0; guard++)
            {
                Vector3 centre = Vector3.zero;
                foreach (int v in ring) centre += positions[v];
                centres.Add(centre/ring.Count);
                var next = new HashSet<int>();
                foreach (int v in ring)
                foreach (int w in adjacency[v])
                    if (!ring.Contains(w) && !previous.Contains(w)) next.Add(w);
                previous = ring; ring = next;
            }
            return centres.Count >= 4 ? centres : null;
        }

        static List<List<int>> BoundaryLoops(HashSet<int> boundary,Dictionary<long,int> edgeCount)
        {
            var loops = new List<List<int>>();
            var seen = new HashSet<int>();
            var adjacency = new Dictionary<int,List<int>>();
            foreach (var pair in edgeCount)
            {
                if (pair.Value != 1) continue;
                int a = (int)(pair.Key>>32), b = (int)(pair.Key&0xffffffff);
                if (!adjacency.TryGetValue(a,out var la)) { la = new List<int>(); adjacency.Add(a,la); }
                if (!adjacency.TryGetValue(b,out var lb)) { lb = new List<int>(); adjacency.Add(b,lb); }
                la.Add(b); lb.Add(a);
            }
            foreach (int start in boundary)
            {
                if (!seen.Add(start)) continue;
                var loop = new List<int>();
                var stack = new Stack<int>(); stack.Push(start);
                while (stack.Count > 0)
                {
                    int v = stack.Pop(); loop.Add(v);
                    if (!adjacency.TryGetValue(v,out var links)) continue;
                    foreach (int w in links)
                        if (seen.Add(w)) stack.Push(w);
                }
                if (loop.Count >= 8) loops.Add(loop);
            }
            return loops;
        }

        static void AddEdge(int a,int b,Dictionary<long,int> count,List<int>[] adjacency)
        {
            if (a == b) return;
            int lo = Mathf.Min(a,b), hi = Mathf.Max(a,b);
            long key = ((long)lo<<32)|(uint)hi;
            if (!count.TryGetValue(key,out int n)) count.Add(key,1); else count[key] = n+1;
            if (!adjacency[lo].Contains(hi)) adjacency[lo].Add(hi);
            if (!adjacency[hi].Contains(lo)) adjacency[hi].Add(lo);
        }

        static List<Vector3> Resample(List<Vector3> points,int perSegment)
        {
            if (points.Count < 2) return points;
            var result = new List<Vector3>((points.Count-1)*perSegment+1);
            for (int i = 0; i < points.Count-1; i++)
            {
                Vector3 a = points[Mathf.Max(0,i-1)], b = points[i];
                Vector3 c = points[i+1], d = points[Mathf.Min(points.Count-1,i+2)];
                for (int s = 0; s < perSegment; s++)
                    result.Add(CatmullRom(a,b,c,d,s/(float)perSegment));
            }
            result.Add(points[points.Count-1]);
            return result;
        }

        static Vector3 CatmullRom(Vector3 a,Vector3 b,Vector3 c,Vector3 d,float t)
        {
            float t2 = t*t, t3 = t2*t;
            return .5f*((2f*b)+(-a+c)*t+(2f*a-5f*b+4f*c-d)*t2+(-a+3f*b-3f*c+d)*t3);
        }
    }
}
