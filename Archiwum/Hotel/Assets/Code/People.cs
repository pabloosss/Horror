using System.Collections.Generic;
using UnityEngine;

namespace Winda
{
    internal static class People
    {
        static GameObject Add(string name, Transform parent, Mesh mesh, Texture tex,Shader surface)
        {
            var g = new GameObject(name);
            g.transform.SetParent(parent,false);
            g.AddComponent<MeshFilter>().sharedMesh = mesh;
            var material = new Material(surface) { mainTexture = tex };
            material.SetFloat("_Style",6);
            material.SetColor("_Tint",new Color(1,.998f,.985f));
            g.AddComponent<MeshRenderer>().sharedMaterial = material;
            return g;
        }

        public static GameObject FromModel(Transform parent, Shader shader)
        {
            Mesh mesh = Resources.Load<Mesh>("GuestCache/Guest");
            Texture suit = Resources.Load<Texture>("GuestCache/Suit");
            return mesh && suit ? Add("Gość z biura",parent,mesh,suit,shader) : null;
        }

        // Separate UV strips for each limb and the torso of a stationary passenger.
        // Coordinates in the concept atlas are normalized here, independent of the import size.
        public static GameObject Build(bool maid,Transform parent, Texture atlas, Shader shader)
        {
            var verts = new List<Vector3>(); var uv = new List<Vector2>(); var tris = new List<int>();
            float center = maid ? 770 : 263;
            float ground = maid ? 730 : 1492;
            float scale = maid ? 1.72f/611 : 1.82f/625;
            void Strip(params int[] row)
            {
                int start = verts.Count;
                for (int k=0;k<row.Length;k+=3)
                {
                    int y=row[k],l=row[k+1],r=row[k+2];
                    int ix=verts.Count;
                    verts.Add(new Vector3((l-center)*scale,(ground-y)*scale,0));
                    verts.Add(new Vector3((r-center)*scale,(ground-y)*scale,0));
                    uv.Add(new Vector2(l/1024f,1-y/1536f)); uv.Add(new Vector2(r/1024f,1-y/1536f));
                    if (ix>start) tris.AddRange(new[]{ix-2,ix-1,ix,ix-1,ix+1,ix});
                }
            }

            if (maid)
            {
                Strip(120,762,778,126,750,789,145,735,798,170,734,800,195,743,794,
                      209,750,789,224,745,793,241,707,831,257,701,839,312,684,855,
                      319,691,849,348,688,850,366,701,841,377,721,821,480,699,844,
                      575,685,856,587,720,817);
                Strip(582,730,769,625,734,767,686,751,769,714,737,767,726,740,760);
                Strip(582,777,815,631,780,807,686,778,795,716,779,810,727,785,810);
            }
            else
            {
                Strip(869,245,268,880,230,285,903,220,295,936,231,288,954,237,281,
                      966,222,303,985,182,323,1017,174,327,1052,172,323,1075,168,325,
                      1140,164,338,1195,166,351,1210,204,330);
                Strip(969,310,323,984,309,342,1005,314,370,1020,306,384,1033,312,390,
                      1044,326,384,1051,342,375);
                Strip(1199,206,270,1240,206,269,1330,205,252,1439,206,254,1461,209,246,1489,198,226);
                Strip(1196,269,334,1251,275,330,1322,278,323,1435,272,319,1465,281,327,1482,310,331);
                Strip(1190,172,196,1219,172,201,1237,181,203,1257,172,221);
                Strip(1238,150,164,1261,145,227,1328,135,226,1361,199,223);
            }
            var m = new Mesh { name = maid?"Pokojówka":"Pasażer" };
            m.SetVertices(verts); m.SetUVs(0,uv); m.SetTriangles(tris,0);
            m.RecalculateNormals(); m.RecalculateBounds();
            return Add(m.name,parent,m,atlas,shader);
        }
    }
}
