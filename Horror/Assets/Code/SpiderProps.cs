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
        readonly GameObject[] groups = new GameObject[4];
        readonly Material[] finishes = new Material[4];
        int active;
        readonly int[] floors = new int[4];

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

        static int Index(int prop) => prop == 49 ? 0 : prop == 55 ? 1 : prop == 70 ? 2 : 3;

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
            if (!finishes[finish])
            {
                var shade = finish == 0 ? new Color(.009f,.007f,.006f) : finish == 1 ? new Color(.34f,.09f,.055f) :
                    finish == 2 ? new Color(.66f,.44f,.19f) : new Color(.13f,.073f,.047f);
                var material = new Material(Shader.Find("Standard")) { color = shade };
                material.SetFloat("_Glossiness",finish == 2 ? .53f : .13f);
                material.SetFloat("_Metallic",finish == 2 ? .53f : 0f);
                finishes[finish] = material;
            }
            var part = new GameObject("Element");
            part.transform.SetParent(root.transform,false);
            part.transform.localPosition = new Vector3(x,y,z);
            part.transform.localScale = new Vector3(w,h,d);
            part.AddComponent<MeshFilter>().sharedMesh = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
            var renderer = part.AddComponent<MeshRenderer>();
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.sharedMaterial = finishes[finish];
        }

        public void Dispose()
        {
            foreach (var group in groups) if (group) Object.Destroy(group);
            foreach (var material in finishes) if (material) Object.Destroy(material);
        }
    }
}
