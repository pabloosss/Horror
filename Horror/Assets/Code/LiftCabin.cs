using System.Collections.Generic;
using UnityEngine;
using static Winda.HotelCamera;

namespace Winda
{
    // Geometry is in metres. The doorway is centred at (-.39, 0, 1.12).
    public sealed class LiftCabin
    {
        const float DoorX = -.39f;
        readonly Transform root, leftDoor, rightDoor, receiver;
        readonly GameObject bag, landing, businessman, maid, model;
        readonly TextMesh floor, shiftClock;
        readonly Material metal, dark, black, wood, oak, carpet, dim, on, shade, wallpaper, paper;
        readonly Dictionary<Collider,int> interact = new Dictionary<Collider,int>();
        readonly MeshRenderer[] keys = new MeshRenderer[5];
        readonly TextMesh[] digits = new TextMesh[5];
        readonly TextMesh[] roomLabels = new TextMesh[2];
        readonly Shader surface, glass;
        readonly Font lettering;
        readonly MeshRenderer phoneDot;
        readonly Dictionary<string, Texture2D> art = new Dictionary<string,Texture2D>();
        public readonly Material mirror;

        public LiftCabin(Transform owner)
        {
            root = owner;
            surface = Resources.Load<Shader>("Shaders/HotelSurface");
            glass = Resources.Load<Shader>("Shaders/Glass");
            lettering = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            foreach (var id in new[] {"guests","faces","watch","case","halls","four"})
                art[id] = Resources.Load<Texture2D>("Stills/"+id);
            Noise();
            metal = Tint("Mosiądz", "C69A60",2);
            dark = Tint("Patyna","785133",2);
            black = Tint("Bakelit","211A18",5);
            wood = Tint("Orzech","885034",1);
            oak = Tint("Dąb","533524",1);
            carpet = Tint("Wykładzina","822F27",3);
            dim = Tint("Zgaszona lampka","483127",5);
            on = Tint("Bursztyn","FFAD45",7);
            shade = Tint("Mleczne szkło","FFDBA2",8);
            paper = Tint("Kinkiet","FFCD83",9);
            wallpaper = Tint("Tapeta","837654",4);
            var statics = Group("Kabina");
            Shell(statics);
            leftDoor = Door(-1);
            rightDoor = Door(1);
            floor = Panel(statics);
            phoneDot = Phone(statics,out receiver);
            mirror = Glass(statics);
            landing = Hall(statics);
            Box(statics,metal,.786f,1.884f,1.028f,.302f,.115f,.031f);
            Box(statics,black,.786f,1.884f,1.006f,.271f,.091f,.016f);
            shiftClock = Mark(root,"22:00",.786f,1.884f,.988f,.055f,new Color(1,.70f,.42f));
            Batch(statics);
            bag = Case();
            businessman = People.Build(false,root,art["guests"],surface);
            maid = People.Build(true,root,art["guests"],surface);
            model = People.FromModel(root,surface);
            HideGuest();
            Open(1);
            Landing(0);
            Lamps(1,1);
        }

        // Cable turns and architectural trim share materials. Batch the fixed pieces once,
        // keeping all interactive, moving and numbered parts independent.
        static void Batch(Transform owner)
        {
            var groups = new Dictionary<Material,List<CombineInstance>>();
            var old = new List<GameObject>();
            foreach (var filter in owner.GetComponentsInChildren<MeshFilter>())
            {
                Mesh mesh = filter.sharedMesh;
                if (!mesh || !mesh.isReadable || filter.GetComponent<TextMesh>()) continue;
                Material mat=filter.GetComponent<MeshRenderer>().sharedMaterial;
                if (!groups.TryGetValue(mat,out var group)) groups[mat]=group=new List<CombineInstance>();
                group.Add(new CombineInstance { mesh=mesh, transform=owner.worldToLocalMatrix * filter.transform.localToWorldMatrix });
                old.Add(filter.gameObject);
            }
            foreach (var pair in groups)
            {
                var chunk=new GameObject(pair.Key.name);
                chunk.transform.SetParent(owner,false);
                var mesh = new Mesh { name = pair.Key.name };
                mesh.CombineMeshes(pair.Value.ToArray(),true,true);
                mesh.RecalculateBounds();
                chunk.AddComponent<MeshFilter>().sharedMesh = mesh;
                chunk.AddComponent<MeshRenderer>().sharedMaterial = pair.Key;
            }
            foreach (var item in old) { item.SetActive(false); Object.Destroy(item); }
        }

        static void Noise()
        {
            Texture2D tex = new Texture2D(256,256,TextureFormat.RGBA32,true,true)
                { name="Słoje i patyna", wrapMode=TextureWrapMode.Repeat, filterMode=FilterMode.Bilinear };
            var pixels = new Color32[65536];
            var rng = new System.Random(625);
            for (int i=0; i<pixels.Length; ++i)
            {
                byte c = (byte)rng.Next(0,256);
                pixels[i] = new Color32(c,c,c,255);
            }
            tex.SetPixels32(pixels); tex.Apply(true,true);
            Shader.SetGlobalTexture("_HotelNoise",tex);
        }

        Material Tint(string name, string hex, int style)
        {
            var mat = new Material(surface) { name = name };
            ColorUtility.TryParseHtmlString("#"+hex,out Color color);
            mat.SetColor("_Tint",color);
            mat.SetFloat("_Style",style);
            return mat;
        }

        Transform Group(string name)
        {
            Transform t = new GameObject(name).transform;
            t.SetParent(root,false);
            return t;
        }

        MeshRenderer Shape(Transform parent, Material mat, PrimitiveType type, Vector3 pos, Vector3 size)
        {
            GameObject g = GameObject.CreatePrimitive(type);
            g.name = mat.name;
            g.transform.SetParent(parent,false);
            g.transform.localPosition = pos; g.transform.localScale = size;
            if (g.TryGetComponent(out Collider c)) { c.enabled=false; Object.Destroy(c); }
            var r = g.GetComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            return r;
        }

        MeshRenderer Box(Transform p, Material m, float x,float y,float z,float w,float h,float d)
            => Shape(p,m,PrimitiveType.Cube,new Vector3(x,y,z),new Vector3(w,h,d));

        MeshRenderer Rod(Transform p, Material m, Vector3 a,Vector3 b,float diameter)
        {
            var tube = Shape(p,m,PrimitiveType.Cylinder,(a+b)*.5f,new Vector3(diameter,(b-a).magnitude*.5f,diameter));
            tube.transform.localRotation = Quaternion.FromToRotation(Vector3.up,b-a);
            return tube;
        }

        MeshRenderer Disc(Transform p, Material m,float x,float y,float z,float diameter,float depth)
            => Rod(p,m,new Vector3(x,y,z+depth*.5f),new Vector3(x,y,z-depth*.5f),diameter);

        TextMesh Mark(Transform p, string s,float x,float y,float z,float h,Color ink,float yaw=0)
        {
            var g = new GameObject("Napis");
            g.transform.SetParent(p,false);
            g.transform.localPosition = new Vector3(x,y,z);
            g.transform.localRotation = Quaternion.Euler(0,yaw,0);
            var t = g.AddComponent<TextMesh>();
            t.font = lettering; t.fontSize=80; t.characterSize=h*.17f;
            t.anchor = TextAnchor.MiddleCenter; t.color = ink; t.text = s;
            // Keep the text depth-tested so the closed doors conceal the hotel numbers.
            var mat = new Material(Resources.Load<Shader>("Shaders/Letter")) { mainTexture = lettering.material.mainTexture };
            g.GetComponent<MeshRenderer>().sharedMaterial = mat;
            return t;
        }

        void Shell(Transform s)
        {
            Box(s,carpet,0,-.045f,-.1f,2.60f,.09f,2.58f);
            Box(s,wood,0,1.24f,-1.405f,2.59f,2.51f,.065f);
            Box(s,oak,0,2.51f,-.1f,2.58f,.10f,2.61f);
            Box(s,metal,0,2.445f,-.1f,1.82f,.05f,1.61f);
            Box(s,shade,0,2.411f,-.1f,1.74f,.023f,1.52f);
            Box(s,dark,0,2.396f,-.1f,.02f,.016f,1.52f);
            Box(s,dark,0,2.396f,-.1f,1.74f,.016f,.018f);
            for (int side=-1;side<=1;side+=2)
            {
                float x = side*1.25f;
                Box(s,wood,x+side*.042f,1.23f,-.105f,.084f,2.46f,2.72f);
                Box(s,dark,x,2.408f,-.105f,.072f,.096f,2.69f);
                Box(s,dark,x,.039f,-.105f,.046f,.078f,2.65f);
                for (int j=0;j<6;++j) Box(s,oak,x,1.22f,-1.32f+j*.48f,.012f,2.4f,.008f);
                Rod(s,metal,new Vector3(side*1.131f,.925f,-1.13f),new Vector3(side*1.131f,.925f,.955f),.048f);
                foreach (float z in new[] { -.894f,.802f })
                {
                    Rod(s,metal,new Vector3(side*1.252f,.925f,z),new Vector3(side*1.225f,.925f,z),.096f);
                    Rod(s,metal,new Vector3(side*1.242f,.925f,z),new Vector3(side*1.13f,.925f,z),.031f);
                }
                float jamb = DoorX+side*.767f;
                Box(s,metal,jamb,1.10f,1.061f,.081f,2.2f,.104f);
                Box(s,dark,jamb+side*.046f,1.10f,1.02f,.025f,2.2f,.036f);
            }
            // The doors retract behind the wooden jambs.
            Box(s,wood,-1.207f,1.24f,1.077f,.174f,2.48f,.08f);
            Box(s,wood,.812f,1.24f,1.077f,.948f,2.48f,.08f);
            Box(s,wood,DoorX,2.315f,1.077f,1.49f,.31f,.08f);
            Box(s,metal,DoorX,2.16f,1.06f,1.598f,.072f,.10f);
            Box(s,metal,DoorX,.009f,1.088f,1.53f,.018f,.166f);
            for (int i=0;i<5;++i) Box(s,dark,DoorX,.018f,1.027f+i*.032f,1.53f,.005f,.006f);
            Box(s,metal,DoorX,2.321f,1.028f,.448f,.179f,.031f);
            Box(s,black,DoorX,2.321f,1.005f,.41f,.153f,.024f);
        }

        Transform Door(int sign)
        {
            var d = Group(sign<0?"Lewe drzwi":"Prawe drzwi");
            Box(d,metal,0,1.084f,0,.739f,2.168f,.054f);
            Box(d,dark,-sign*.363f,1.084f,-.027f,.009f,2.168f,.008f);
            Box(d,dark,0,.044f,-.028f,.73f,.063f,.004f);
            return d;
        }

        void Hotspot(int i, Vector3 front, Vector3 size)
        {
            var t = Group("Przycisk "+i);
            t.position = front;
            var c = t.gameObject.AddComponent<BoxCollider>();
            c.size=size;
            interact[c]=i;
        }

        void Plate(Transform s,float x,float width)
        {
            Box(s,oak,x,1.402f,1.021f,width+.018f,.711f,.036f);
            Box(s,metal,x,1.402f,1.001f,width,.697f,.026f);
            foreach (int a in new[] {-1,1})
                foreach (int b in new[] {-1,1})
                    Disc(s,dark,x+a*(width*.5f-.019f),1.402f+b*.327f,.987f,.016f,.007f);
        }

        TextMesh Panel(Transform s)
        {
            Plate(s,.634f,.218f);
            for (int i=0;i<5;++i)
            {
                float y = 1.153f + i*.124f;
                Disc(s,dark,.634f,y,.982f,.108f,.026f);
                keys[i] = Disc(root,black,.634f,y,.964f,.087f,.024f);
                digits[i] = Mark(root,i.ToString(),.634f,y,.947f,.052f,new Color(1,.855f,.68f));
                Hotspot(i,new Vector3(.634f,y,.955f),new Vector3(.158f,.121f,.04f));
            }
            return Mark(root,"0",DoorX,2.321f,.987f,.119f,new Color(1,.64f,.18f));
        }

        MeshRenderer Phone(Transform s,out Transform handset)
        {
            Plate(s,.942f,.251f);
            Hotspot(5,new Vector3(.942f,1.405f,.912f),new Vector3(.25f,.698f,.142f));
            handset = Group("Słuchawka");
            foreach (float y in new[] {1.258f,1.61f})
            {
                Disc(s,dark,.932f,y,.97f,.128f,.045f);
                Disc(handset,black,.932f,y,.92f,.116f,.081f);
                Shape(handset,black,PrimitiveType.Sphere,new Vector3(.932f,y,.888f),new Vector3(.117f,.115f,.069f));
            }
            Rod(handset,black,new Vector3(.932f,1.27f,.888f),new Vector3(.932f,1.60f,.888f),.059f);
            Vector3 last = new Vector3(.932f,1.22f,.918f);
            for (int k=1;k<=90;k++)
            {
                float t=k/90f;
                Vector3 p = new Vector3(.932f+.081f*t+.008f*Mathf.Sin(t*107f),1.22f-.091f*t-.212f*Mathf.Sin(Mathf.PI*t),.918f+.055f*t+.008f*Mathf.Cos(t*107f));
                Rod(s,black,last,p,.009f); last=p;
            }
            return Disc(root,dim,1.015f,1.706f,.983f,.027f,.014f);
        }

        static MeshRenderer ScreenQuad(Transform p, Material mat, Vector3 bl, Vector3 br, Vector3 tr, Vector3 tl)
        {
            GameObject g = new GameObject(mat.name);
            g.transform.SetParent(p,false);
            var mesh = new Mesh { name = "Tafla" };
            mesh.vertices = new[] { bl,br,tr,tl };
            mesh.uv = new[] { Vector2.zero, Vector2.right, Vector2.one, Vector2.up };
            mesh.triangles = new[] {0,2,1,0,3,2};
            mesh.RecalculateBounds();
            g.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = mat;
            return r;
        }

        Material Glass(Transform s)
        {
            var material = new Material(glass) { name = "Lustro" };
            var r = ScreenQuad(root,material,
                new Vector3(GlassX,GlassBottom,GlassZ0),new Vector3(GlassX,GlassBottom,GlassZ1),
                new Vector3(GlassX,GlassTop,GlassZ1),new Vector3(GlassX,GlassTop,GlassZ0));
            r.gameObject.layer = MirrorLayer;
            foreach (float y in new[] {GlassBottom,GlassTop})
            {
                Box(s,metal,GlassX,y,(GlassZ0+GlassZ1)*.5f,.044f,.042f,GlassZ1-GlassZ0+.044f);
                Box(s,dark,GlassX-.022f,y,(GlassZ0+GlassZ1)*.5f,.009f,.009f,GlassZ1-GlassZ0+.044f);
            }
            foreach (float z in new[] {GlassZ0,GlassZ1})
            {
                Box(s,metal,GlassX,1.655f,z,.044f,1.08f,.042f);
                Box(s,dark,GlassX-.022f,1.655f,z,.009f,1.08f,.009f);
            }
            return material;
        }

        GameObject Hall(Transform s)
        {
            Box(s,carpet,DoorX,-.038f,3.98f,2.48f,.076f,5.62f);
            Box(s,oak,DoorX,2.726f,3.98f,2.47f,.076f,5.62f);
            for (int side=-1;side<=1;side+=2)
            {
                float x=DoorX+1.225f*side;
                Box(s,wallpaper,x,1.34f,3.98f,.055f,2.68f,5.62f);
                Box(s,oak,x-side*.05f,.39f,3.98f,.05f,.78f,5.62f);
                Box(s,dark,x-side*.082f,.78f,3.98f,.03f,.036f,5.62f);
                Box(s,oak,x-side*.095f,1.035f,3.75f,.07f,2.07f,.99f);
                Box(s,wood,x-side*.133f,1.02f,3.75f,.026f,2.04f,.88f);
                Box(s,metal,x-side*.158f,1.61f,3.75f,.02f,.104f,.236f);
                roomLabels[side>0?1:0] = Mark(s,"301",x-side*.174f,1.61f,3.75f,.063f,new Color(.19f,.14f,.08f),side*90);
                Rod(s,metal,new Vector3(x-side*.137f,.95f,3.425f),new Vector3(x-side*.229f,.95f,3.425f),.051f);
                Box(s,metal,x-side*.149f,.941f,3.48f,.038f,.032f,.181f);
                Box(s,dark,x-side*.067f,1.81f,2.949f,.064f,.182f,.118f);
                Rod(s,metal,new Vector3(x-side*.061f,1.81f,2.949f),new Vector3(x-side*.219f,1.81f,2.949f),.035f);
                Shape(s,paper,PrimitiveType.Sphere,new Vector3(x-side*.215f,1.94f,2.949f),new Vector3(.16f,.24f,.16f));
            }
            var mat = new Material(glass) { name = "Perspektywa korytarza" };
            mat.SetFloat("_Silver",0);
            mat.SetTexture("_Spirit",art["halls"]);
            var r = ScreenQuad(root,mat,new Vector3(-1.65f,0,4.545f),new Vector3(.87f,0,4.545f),new Vector3(.87f,2.73f,4.545f),new Vector3(-1.65f,2.73f,4.545f));
            return r.gameObject;
        }

        GameObject Case()
        {
            var b=Group("Teczka");
            b.position = new Vector3(-.336f,.013f,1.775f);
            b.rotation = Quaternion.Euler(0,-29,0);
            Box(b,oak,0,.168f,0,.46f,.336f,.123f);
            Box(b,wood,0,.236f,-.065f,.458f,.188f,.012f);
            Box(b,dark,0,.339f,0,.451f,.012f,.106f);
            Box(b,metal,0,.156f,-.08f,.044f,.066f,.018f);
            foreach (float x in new[] { -.065f,.065f }) Box(b,black,x,.365f,0,.018f,.058f,.024f);
            Box(b,black,0,.396f,0,.149f,.018f,.024f);
            b.gameObject.SetActive(false);
            return b.gameObject;
        }

        static void Region(Material m, int i)
        {
            float x=(i%2)*.5f,y=i<2 ? .5f:0;
            m.SetVector("_BL",new Vector4(x+.004f,y+.005f,0,0));
            m.SetVector("_BR",new Vector4(x+.496f,y+.005f,0,0));
            m.SetVector("_TL",new Vector4(x+.004f,y+.495f,0,0));
            m.SetVector("_TR",new Vector4(x+.496f,y+.495f,0,0));
        }

        public void Landing(int level, int variant=0)
        {
            var m = landing.GetComponent<MeshRenderer>().sharedMaterial;
            m.SetTexture("_Spirit",art[level==4?"four":"halls"]);
            Region(m,level==4?variant:level);
            Color[] tint = { new Color(1,.75f,.5f), new Color(.86f,.79f,.58f),
                new Color(.96f,.72f,.42f), new Color(.55f,.74f,.68f), new Color(.49f,.65f,.73f) };
            Shader.SetGlobalColor("_LandingTone",tint[level]);
            for (int i=0;i<2;++i)
                roomLabels[i].text = level==0?(i==0?"WC":"BAR"):(100*level+i+1).ToString();
        }

        public void Reflection(string image, float strength)
        {
            mirror.SetFloat("_Power",strength);
            if (strength<=0) return;
            if (image=="smile" || image=="porter")
            {
                mirror.SetTexture("_Spirit",art[image=="smile"?"watch":"case"]);
                mirror.SetVector("_BL",new Vector4(.615f,.400f,0,0));
                mirror.SetVector("_BR",new Vector4(.932f,.240f,0,0));
                mirror.SetVector("_TL",new Vector4(.615f,.802f,0,0));
                mirror.SetVector("_TR",new Vector4(.932f,.960f,0,0));
            }
            else
            {
                mirror.SetTexture("_Spirit",art["faces"]);
                Region(mirror,image=="stare"?1:image=="maidSmile"?3:image=="maid"?2:0);
            }
        }

        public void Open(float t)
        {
            float offset = .37f+.735f*t;
            leftDoor.localPosition = new Vector3(DoorX-offset,0,1.161f);
            rightDoor.localPosition = new Vector3(DoorX+offset,0,1.161f);
        }

        public void HideGuest()
        {
            businessman.SetActive(false); maid.SetActive(false);
            if (model) model.SetActive(false);
            Shader.SetGlobalVector("_Guest",Vector4.zero);
        }

        public void Guest(string kind, bool inside, bool useObj=false)
        {
            HideGuest();
            if (kind=="none") return;
            GameObject actor = kind=="maid"?maid:useObj && model ? model:businessman;
            actor.SetActive(true);
            var p = inside ? new Vector3(-.77f,.012f,.80f) : new Vector3(-.395f,.012f,1.91f);
            actor.transform.SetPositionAndRotation(p, Quaternion.Euler(0,inside?-33:-6,0));
            Shader.SetGlobalVector("_Guest",new Vector4(p.x,p.z,0,1));
        }

        public void LeaveCase(bool show) => bag.SetActive(show);
        public void Hour(string hour) => shiftClock.text=hour;
        int previous = -1;
        public void Number(int i)
        {
            if (previous==i) return;
            previous=i;
            floor.text=i.ToString();
        }
        int lastKey = -2, lastHover = -2;
        public void Button(int selected, int highlighted)
        {
            if (lastKey==selected && lastHover==highlighted) return;
            lastKey=selected;
            lastHover=highlighted;
            for (int i=0; i<5; ++i)
            {
                bool lit = selected==i;
                keys[i].sharedMaterial = lit?on:i==highlighted?dark:black;
                digits[i].color = lit?Color.black:new Color(1,.855f,.68f);
                keys[i].transform.localPosition = new Vector3(.634f,1.153f + i*.124f,lit ? .974f:.964f);
            }
        }

        public void Lamps(float room,float hall)
        {
            Shader.SetGlobalFloat("_CabinLamp",room);
            Shader.SetGlobalFloat("_HallLamp",hall);
        }

        public void Ring(bool lit,bool offHook)
        {
            phoneDot.sharedMaterial = lit?on:dim;
            receiver.gameObject.SetActive(!offHook);
        }

        public int Hit(Ray ray)
        {
            if (Physics.Raycast(ray,out RaycastHit hit,5) && interact.TryGetValue(hit.collider,out int action)) return action;
            return -1;
        }
    }
}
