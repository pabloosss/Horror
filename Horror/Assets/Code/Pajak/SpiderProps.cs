using UnityEngine;
using UnityEngine.Rendering;

namespace Winda
{
    // Door centres from Modele/Korytarze/pietra.py, expressed relative to the
    // cabin. The operator can force a different landing by making a mistake.
    readonly struct SpiderRooms
    {
        public readonly Vector3 Left, Right, Gap;
        public readonly Quaternion GapRotation;
        SpiderRooms(float half, float left, float right, bool rear = false)
        {
            Left = new Vector3(-.22f-half+.059f,0f,left);
            Right = new Vector3(-.22f+half-.059f,0f,right);
            Gap = rear ? new Vector3(-.22f,0f,8.622f) : Left;
            GapRotation = Quaternion.Euler(0,rear ? 180 : 90,0);
        }

        public static SpiderRooms At(int floor) => floor switch
        {
            1 => new SpiderRooms(1.05f,5.75f,7.25f),
            3 => new SpiderRooms(1.10f,5.70f,6.80f),
            4 => new SpiderRooms(1.05f,6.35f,5.55f),
            5 => new SpiderRooms(1.53f,4.95f,6.10f),
            6 => new SpiderRooms(1.53f,7.35f,5.20f),
            7 => new SpiderRooms(1.18f,6f,7.50f),
            _ => new SpiderRooms(1.53f,5.05f,6.55f,true)
        };
    }

    // The exported hotel is baked in one mesh. Put dark reveals on the faces
    // of the two room doors only for the run, without editing that mesh.
    sealed class SpiderProps
    {
        readonly Transform cabin;
        readonly GameObject[] groups = new GameObject[5];
        readonly Material[] finishes = new Material[4];
        int active;
        readonly int[] floors = new int[5];
        Mesh gouges;
        GameObject scars;
        Vector3[] vertices;
        float lastCut;
        int markedTrip = -1;

        public SpiderProps(Transform cabin) => this.cabin = cabin;

        public void Show(int prop,int floor = 0)
        {
            if (active == prop) return;
            if (active != 0) groups[Index(active)].SetActive(false);
            active = prop;
            if (prop == 0) return;
            int index = Index(prop);
            if (groups[index] && floors[index] != floor) Object.Destroy(groups[index]);
            if (!groups[index] || floors[index] != floor)
            {
                groups[index] = Build(prop,floor);
                floors[index] = floor;
            }
            groups[index].SetActive(true);
        }

        static int Index(int prop) => prop == 49 ? 0 : prop == 55 ? 1 : prop == 70 ? 2 : prop == 75 ? 4 : 3;

        GameObject Build(int prop,int floor)
        {
            var root = new GameObject("Pająk — rekwizyt " + prop);
            root.SetActive(false);
            root.transform.SetParent(cabin,false);
            var rooms = SpiderRooms.At(floor);
            if (prop == 49 || prop == 47)
            {
                // Floor 2: rooms 201 and 202.
                Box(root,0,rooms.Left.x,1.016f,rooms.Left.z,.012f,2.032f,.87f);
                if (prop == 49) Box(root,0,rooms.Right.x,1.016f,rooms.Right.z,.012f,2.032f,.87f);
            }
            else if (prop == 55)
            {
                root.transform.localPosition = rooms.Gap;
                root.transform.localRotation = rooms.GapRotation;
                Box(root,0,0,.054f,0,.878f,.108f,.015f);
            }
            else if (prop == 75)
            {
                // The stationary sill hides the seam while the hands emerge.
                Box(root,0,-.22f,.005f,1.375f,1.39f,.007f,.186f);
                Box(root,2,-.22f,.009f,1.278f,1.40f,.012f,.014f);
            }
            else
            {
                // Luggage rack at reception. A brass runner, dark leather
                // pad and four slim legs frame the eyes just below the rail.
                Box(root,1,-.22f,.755f,3.54f,1.71f,.108f,.56f);
                Box(root,2,-.22f,.682f,3.54f,1.74f,.042f,.59f);
                Box(root,3,-.22f,.634f,3.54f,1.68f,.055f,.53f);
                for (int i = 0; i < 4; ++i)
                {
                    float x = i < 2 ? -.99f : .55f;
                    float z = i % 2 == 0 ? 3.33f : 3.75f;
                    Box(root,3,x,.316f,z,.062f,.632f,.062f);
                    Box(root,2,x,.044f,z,.073f,.088f,.073f);
                }
                for (int i = 0; i < 2; ++i)
                    Box(root,2,-.22f+(i == 0 ? -.57f : .57f),.81f,3.54f,.044f,.012f,.56f);
            }
            return root;
        }

        void Box(GameObject root,int finish,float x,float y,float z,float w,float h,float d)
        {
            var part = new GameObject("Element");
            part.transform.SetParent(root.transform,false);
            part.transform.localPosition = new Vector3(x,y,z);
            part.transform.localScale = new Vector3(w,h,d);
            part.AddComponent<MeshFilter>().sharedMesh = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
            var renderer = part.AddComponent<MeshRenderer>();
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.sharedMaterial = Finish(finish);
        }

        Material Finish(int finish)
        {
            if (!finishes[finish])
            {
                var shade = finish == 0 ? new Color(.009f,.007f,.006f) : finish == 1 ? new Color(.34f,.09f,.055f) :
                    finish == 2 ? new Color(.66f,.44f,.19f) : new Color(.13f,.073f,.047f);
                var material = new Material(Shader.Find("Standard")) { color = shade };
                material.SetFloat("_Glossiness",finish == 2 ? .53f : .13f);
                material.SetFloat("_Metallic",finish == 2 ? .53f : 0f);
                finishes[finish] = material;
            }
            return finishes[finish];
        }

        // Four irregular cuts, each with a sliver of exposed wood. Reuse
        // one small mesh, updating only the tips while the hand is moving.
        const int Claws = 4, Sections = 14;
        void MakeScars()
        {
            scars = new GameObject("Ślady pazurów");
            scars.transform.SetParent(cabin,false);
            vertices = new Vector3[Claws*(Sections+1)*3];
            var normals = new Vector3[vertices.Length];
            for (int i = 0; i < normals.Length; ++i) normals[i] = Vector3.right;
            gouges = new Mesh { name = "Rysy na fornirze", vertices = vertices, normals = normals, subMeshCount = 2 };
            gouges.MarkDynamic();
            var indices = new int[Claws*Sections*6];
            for (int strip = 0; strip < 2; ++strip)
            {
                int n = 0;
                for (int claw = 0; claw < Claws; ++claw)
                for (int i = 0; i < Sections; ++i)
                {
                    int v = (claw*(Sections+1)+i)*3 + strip;
                    indices[n++] = v;
                    indices[n++] = v+1;
                    indices[n++] = v+3;
                    indices[n++] = v+3;
                    indices[n++] = v+1;
                    indices[n++] = v+4;
                }
                gouges.SetTriangles(indices,strip,false);
            }
            scars.AddComponent<MeshFilter>().sharedMesh = gouges;
            var renderer = scars.AddComponent<MeshRenderer>();
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.sharedMaterials = new[] { Finish(0), Finish(2) };
        }

        public void Mark(int trip, float depth)
        {
            if (trip != markedTrip || trip < 0)
            {
                if (scars) scars.SetActive(false);
                markedTrip = trip;
                lastCut = 0;
            }
            if (depth <= lastCut) return;
            if (!scars) MakeScars();
            for (int claw = 0; claw < Claws; ++claw)
            for (int i = 0; i <= Sections; ++i)
            {
                float t = Mathf.Min(depth,i/(float)Sections);
                var center = SpiderStaging.Gouge(t);
                center.y -= Mathf.Abs(1.3f-claw) * .026f * (1f-2f*t);
                center.z += (claw-1.5f)*(.043f+.022f*t) + .008f*Mathf.Sin(16f*t+claw);
                float width = .001f + .006f*Mathf.Sin(t*Mathf.PI);
                int v = (claw*(Sections+1)+i)*3;
                vertices[v] = center - Vector3.forward*width;
                vertices[v+1] = center + Vector3.forward*width;
                vertices[v+2] = center + Vector3.forward*(1.46f*width);
            }
            gouges.vertices = vertices;
            gouges.RecalculateBounds();
            if (lastCut == 0f) scars.SetActive(true);
            lastCut = depth;
        }

        public void Dispose()
        {
            if (scars) Object.Destroy(scars);
            if (gouges) Object.Destroy(gouges);
            foreach (var group in groups) if (group) Object.Destroy(group);
            foreach (var material in finishes) if (material) Object.Destroy(material);
        }
    }
}
