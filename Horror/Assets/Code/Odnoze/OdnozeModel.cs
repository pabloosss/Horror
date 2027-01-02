using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Winda.OdnozePose;

namespace Winda
{
    // One procedural, skinned mesh in the reference pose. A bone-local profile
    // describes each anatomical part. Built once by OdnozeRig, never in LateUpdate.
    sealed class OdnozeModel
    {
        const int Capacity = 17000;
        readonly List<Vector3> vertices = new List<Vector3>(Capacity);
        readonly List<Color> colors = new List<Color>(Capacity);
        readonly List<BoneWeight> weights = new List<BoneWeight>(Capacity);
        readonly List<int> indices = new List<int>(Capacity*6);
        readonly Matrix4x4[] rest = new Matrix4x4[Count];

        // Albedo and sheen. The shader adds stable grain in bind space.
        static readonly Color Hide = new Color(.148f,.126f,.11f,.41f);
        static readonly Color Ash = new Color(.225f,.193f,.163f,.53f);
        static readonly Color Tendon = new Color(.102f,.077f,.065f,.57f);
        static readonly Color Horn = new Color(.43f,.364f,.287f,.81f);
        static readonly Color Ivory = new Color(.87f,.775f,.657f,.48f);
        static readonly Color Fang = new Color(.79f,.672f,.51f,.72f);
        static readonly Color Gum = new Color(.283f,.119f,.079f,.89f);
        static readonly Color Void = new Color(.026f,.011f,.013f,.09f);

        public Mesh Make(OdnozePose bind)
        {
            var inverse = new Matrix4x4[Count];
            for (int i=0; i<Count; ++i)
            {
                rest[i] = bind.Matrix(i);
                inverse[i] = rest[i].inverse;
            }
            Thorax();
            Spine();
            Mask();
            for (int b=Arm; b<Count; b+=HandBones) Leg(b);
            var mesh = new Mesh { name = "Monsters/Odnoze" };
            mesh.SetVertices(vertices);
            mesh.colors = colors.ToArray();
            mesh.SetTriangles(indices,0);
            mesh.bindposes = inverse;
            mesh.boneWeights = weights.ToArray();
            mesh.RecalculateNormals();
            // The moving skin carries its rest coordinates into the shader.
            // Avoid screen-space noise when the camera turns to the mirror.
            var uv = new Vector2[vertices.Count];
            var depth = new Vector2[vertices.Count];
            for (int i=0; i<vertices.Count; ++i)
            {
                Vector3 p = vertices[i];
                uv[i] = new Vector2(p.x,p.y);
                depth[i] = new Vector2(p.z,0);
            }
            mesh.uv = uv;
            mesh.uv2 = depth;
            return mesh;
        }

        static Color Tone(Color c, float k) => new Color(c.r*k,c.g*k,c.b*k,c.a);

        // Unity reads influences in descending order of weight.
        static BoneWeight Pair(int a, int b, float t) => t <= .5f
            ? new BoneWeight { boneIndex0=a, weight0=1f-t, boneIndex1=b, weight1=t }
            : new BoneWeight { boneIndex0=b, weight0=t, boneIndex1=a, weight1=1f-t };

        void Vertex(int b, Vector3 local, Color color, float mix = 0)
        {
            Vector3 p = rest[b].MultiplyPoint3x4(local);
            if (mix > 0) p = Vector3.Lerp(p,rest[b+1].MultiplyPoint3x4(local),mix);
            vertices.Add(p);
            colors.Add(color);
            weights.Add(Pair(b,mix>0 ? b+1 : b,mix));
        }

        void Triangle(int a,int b,int c)
        {
            indices.Add(a);
            indices.Add(b);
            indices.Add(c);
        }

        void Stitch(int sides, bool flip=false, bool open=false)
        {
            int a=vertices.Count-2*sides, b=a+sides;
            for (int j=0; j<(open ? sides-1 : sides); ++j)
            {
                int k=(j+1)%sides;
                int u=flip?k:j, v=flip?j:k;
                Triangle(a+u,a+v,b+u);
                Triangle(a+v,b+v,b+u);
            }
        }

        readonly struct Section
        {
            public readonly Vector3 P;
            public readonly float X,Y;
            public Section(float x,float y,float z,float rx,float ry)
            {
                P=new Vector3(x,y,z);
                X=rx;
                Y=ry;
            }
        }

        static Section At(float x,float y,float z,float r,float ry=0) =>
            new Section(x,y,z,r,ry>0 ? ry : r);

        // Parallel transport keeps a swept cross section from rolling at a bend.
        void Sweep(int b, Color c, int sides, params Section[] rings)
        {
            Vector3 right=Vector3.right;
            int first=vertices.Count;
            for (int k=0;k<rings.Length;++k)
            {
                var joint=rings[k];
                Vector3 tangent=(rings[Min(k+1,rings.Length-1)].P-rings[Max(k-1,0)].P).normalized;
                right=Vector3.ProjectOnPlane(right,tangent).normalized;
                if (right.sqrMagnitude < .01f) right=Vector3.Cross(tangent,Vector3.up).normalized;
                Vector3 up=Vector3.Cross(tangent,right);
                for (int j=0;j<sides;++j)
                {
                    float a=2*PI*j/sides;
                    float grain=Sin(3*a+.57f*b+.42f*k)+.5f*Cos(5*a-.56f*k);
                    var radial=right*(joint.X*Cos(a))+up*(joint.Y*Sin(a));
                    Vertex(b,joint.P+radial*(1+.052f*grain),Tone(c,1+.105f*grain));
                }
                if (k>0) Stitch(sides);
            }
            int last=vertices.Count-sides;
            for (int j=1; j<sides-1; ++j)
            {
                Triangle(first,first+j+1,first+j);
                Triangle(last,last+j,last+j+1);
            }
        }

        void Thorax()
        {
            Sweep(Body,Hide,20,At(0,0,-.52f,.06f),At(0,.01f,-.41f,.194f,.131f),
                At(0,.035f,-.29f,.22f,.159f),At(.01f,.041f,-.12f,.181f,.132f),
                At(.01f,.06f,.11f,.136f,.09f),At(0,.028f,.23f,.096f,.078f),
                At(0,0,.33f,.175f,.122f),At(0,.014f,.455f,.089f),At(0,.033f,.5f,.031f));
            Sweep(Body,Ash,10,At(0,-.13f,-.435f,.029f),At(0,-.217f,-.325f,.036f,.021f),
                At(0,-.224f,-.148f,.028f,.016f),At(0,-.19f,.038f,.015f),At(0,-.139f,.14f,.004f));
            for (int s=-1; s<=1; s+=2)
            {
                for (int j=0;j<9;++j)
                {
                    float z=-.382f+.074f*j;
                    float w=.187f+.064f*Sin(.46f*j+.21f)+.006f*s;
                    float depth=.172f+.065f*Sin(.46f*j+.21f);
                    float gap=.011f+Max(0,j-5)*.021f;
                    Sweep(Body,Tone(Ash,1+.14f*Sin(3*j+s)),9,At(.061f*s,.12f,z,.026f),
                        At(w*.76f*s,.114f,z,.029f,.022f),At(w*s,.022f,z+.023f,.019f,.029f),
                        At(w*.96f*s,-.073f,z+.047f,.016f,.026f),
                        At(w*.75f*s,-depth*.77f,z+.058f,.014f,.023f),
                        At(s*(gap+.043f),-depth*.94f,z+.018f,.012f,.02f),
                        At(s*gap,-depth*.95f,z-.019f,.008f,.013f));
                }
                for (int j=0;j<4;++j)
                {
                    float x=s*(.038f+j*.018f);
                    Sweep(Body,j%2==0?Tendon:Hide,7,At(x,-.119f,-.23f,.018f),
                        At(x*1.52f,-.085f,.024f,.014f),At(x,-.041f,.18f,.009f),
                        At(s*.15f,-.04f,.31f,.032f));
                }
            }
        }

        void Spine()
        {
            // Alternating flanges, grooves and overlapping spurs along the S-bend.
            const int n=16;
            for (int k=0; k<Links; ++k)
            {
                int b=Neck+k;
                float r=.074f+.015f*Cos(k*.51f);
                for (int q=0;q<2;++q)
                {
                    if (q==1 && k==Links-1) break;
                    for (int j=0;j<n;++j)
                    {
                        float a=2*PI*j/n;
                        float ridge=Sin(6*a-.48f*k);
                        float scale=r*(q==0?1.06f:.89f)*(1+.098f*ridge);
                        Vertex(b,new Vector3(Cos(a)*scale,Sin(a)*scale,0),
                            Tone(q==0 ? Ash : Hide, .94f+.16f*ridge),q*.5f);
                    }
                    if (k>0 || q>0) Stitch(n);
                }
            }
            for (int k=0; k<Links; ++k)
            {
                float w=.073f+.013f*Cos(.51f*k);
                for (int side=-1;side<=1;side+=2)
                {
                    Sweep(Neck+k,Ash,7,At(side*w*.6f,-.015f,-.024f,.028f),
                        At(side*w,.016f,0,.018f),At(side*(w+.026f),.048f,-.026f,.014f),
                        At(side*(w+.033f),.059f,-.048f,.002f));
                }
                Sweep(Neck+k,Ash,8,At(0,-w*.7f,-.01f,.029f),At(0,-w-.012f,0,.022f),
                    At(0,-w-.05f,-.035f,.002f));
            }
            // Tendons stretch through all twelve segments, winding towards
            // the mask. Keep the centre of each strand just inside the neck.
            for (int j=0; j<7; ++j)
            {
                for (int k=0; k<Links; ++k)
                {
                    float a=2*PI*j/7 + .13f*k + .084f*Sin(.64f*k+j);
                    float r=.074f+.015f*Cos(.51f*k);
                    for (int q=0; q<6; ++q)
                    {
                        float turn=PI*q/3;
                        float thick=.011f+.003f*Sin(2.42f*j+.98f*k);
                        var p=new Vector3(r*Cos(a)+thick*Cos(turn),r*Sin(a)+thick*Sin(turn),0);
                        Vertex(Neck+k,p,Tone(Ash,.64f+.31f*Cos(turn-a)+.09f*Sin(k*.78f)));
                    }
                    if (k>0) Stitch(6);
                }
            }
        }

        void Leg(int b)
        {
            // The upper arm and forearm use normalized z along the bone.
            Sweep(b,Hide,13,At(0,0,-.08f,.041f),At(0,0,.012f,.093f,.079f),
                At(.008f,.009f,.145f,.071f,.058f),At(.016f,0,.31f,.048f,.059f),
                At(.011f,.007f,.58f,.036f,.041f),At(.009f,0,.83f,.038f,.044f),
                At(0,0,.96f,.057f),At(0,0,1.025f,.061f),At(0,0,1.069f,.022f));
            ++b;
            Sweep(b,Hide,12,At(0,0,-.056f,.032f),At(0,0,0,.068f,.075f),At(0,0,.085f,.052f),
                At(-.011f,.004f,.297f,.039f,.046f),At(-.006f,0,.59f,.026f,.03f),
                At(0,0,.82f,.022f,.027f),At(0,0,.96f,.043f),At(0,0,1.022f,.028f));
            for (int s=-1;s<=1;s+=2)
            {
                Sweep(b-1,Ash,7,At(.037f*s,0,.06f,.032f),At(.056f*s,-.03f,.25f,.015f),
                    At(.035f*s,-.019f,.69f,.009f),At(.043f*s,-.025f,.97f,.018f));
                Sweep(b,Tone(Ash,.98f),7,At(.012f*s,-.057f,.033f,.016f),
                    At(.012f*s,-.044f,.274f,.008f),At(-.002f+.01f*s,-.028f,.53f,.007f),
                    At(-.011f*s,-.019f,.74f,.005f),At(-.03f*s,-.006f,.966f,.011f));
                Sweep(b,Tone(Ash,.79f),7,At(.026f*s,0,.054f,.012f),
                    At(.033f*s,-.026f,.32f,.011f),At(.027f*s,-.014f,.62f,.009f),
                    At(.022f*s,-.012f,.82f,.006f),At(.027f*s,0,.98f,.016f));
            }
            ++b;
            Sweep(b,Hide,12,At(-.026f,0,-.032f,.018f),At(0,0,0,.036f,.047f),
                At(.02f,0,.044f,.031f,.076f),At(.03f,0,.079f,.017f,.04f));
            for (int j=0;j<5;++j)
            {
                float l=.195f-.019f*Abs(j-2);
                Sweep(b,Tone(Ash,.83f),6,At(-.015f,0,-.016f,.01f),
                    At(-.007f,(j-2)*.02f,.039f,.009f),At(.026f,(j-2)*.027f,.069f,.012f));
                int finger=b+1+j;
                Sweep(finger,Hide,9,At(0,0,-.022f,.014f),At(0,0,0,.021f),
                    At(-.017f,0,.31f*l,.013f),At(-.022f,.007f,.48f*l,.016f),
                    At(-.023f,.007f,.58f*l,.011f),At(-.008f,.003f,.79f*l,.012f),
                    At(-.01f,0,.84f*l,.008f));
                Sweep(finger,Horn,8,At(-.014f,.006f,.74f*l,.013f),
                    At(-.006f,0,.9f*l,.01f),At(.013f,0,.977f*l,.006f),At(.031f,0,l,.0007f));
            }
        }

        static float Ridge(float distance, float width)
        {
            float t=Clamp01(1-Abs(distance)/width);
            return t*t*(3-2*t);
        }

        // A winding suture runs down the mask. Each side is carved separately,
        // but the same cut locates the roots of the teeth and the soft tissue.
        static Vector3 Shell(float u, float angle, int side, out float age)
        {
            float bulb=Pow(Max(.0001f,Sin(PI*u)),.51f)*(1.28f-.67f*u);
            float front=1-SmoothStep(0,1,angle*.61f);
            float seam=.0017f+.015f*SmoothStep(0,1,(u-.21f)*4.1f)*(1.05f-.59f*u);
            float split=.008f*Sin(u*14)+.0045f*Sin(31*u)+.0023f*Sin(76*u);
            float cut=angle+.13f*Sin(u*9+side*.4f)+.034f*Cos(43*u)+side*.063f;
            float lip=Ridge(angle-.103f,.125f);
            float furrow=Ridge(cut-.47f,.116f);
            float brow=Ridge(cut-.65f,.2f);
            float temple=Ridge(u-.44f+.095f*Cos(4*angle+side),.162f)*Ridge(angle-1.08f,.75f);
            float crack=u-.24f-.123f*angle+.026f*Sin(5*angle+side)+.011f*Sin(17*angle);
            float fracture=Ridge(crack,.025f)+.8f*Ridge(crack-.26f-.065f*Sin(4*angle+2*side),.022f);
            float grit=Sin(12*angle+5*u)+.5f*Sin(19*angle-13*u)+.4f*Cos(57*u+21*angle);
            float relief=.00195f*grit + .006f*lip - .012f*furrow + .009f*brow
                       - .021f*temple - .006f*fracture + .0021f*Sin(69*u+side)*front;
            float x=Sin(angle)*(.175f+relief)*bulb + seam*(1f-u*.73f);
            float z=-.012f-.212f*u*u-Cos(angle)*(.19f+relief)*bulb;
            float stain=Sin(26*u+3*angle+side)+.65f*Sin(52*u+13*angle);
            age=(.88f+.073f*grit+.053f*stain+.122f*lip+.103f*brow
                -.32f*furrow-.27f*temple-.39f*fracture)*(1-.29f*u*u);
            return new Vector3(side*x+bulb*split*front,.044f-.567f*u,z);
        }

        // Skin folds stretch between the jaws. The folds tighten around a
        // recessed gullet; its centre stays dark even when facing the light.
        static Vector3 Lining(float u, float f, Vector3 left, Vector3 right, out Color tissue)
        {
            float x=2*f-1;
            float valley=1-x*x;
            float arch=(.126f+.012f*Cos(23*f))*Pow(valley,.48f)*Pow(u,4);
            float y=4.2f*(u-.56f)+.046f*Sin(8*x);
            float r=Sqrt(x*x+y*y);
            float pulse=Cos(21*r+Sin(9*x+2*y)+.35f*Sin(27*x));
            float folds=Ridge(r-.55f,.5f);
            float wet=folds*(.55f+.45f*pulse);
            float throat=Ridge(r,.44f);
            float flesh=Clamp01(.17f+.63f*wet+.51f*(1-valley)-throat);
            tissue=Tone(Color.Lerp(Void,Gum,flesh),1+.145f*Sin(32*x+4*y)+.12f*Sin(27*y+4*x));
            return Vector3.Lerp(left,right,f)+new Vector3(.003f*x,arch,
                .028f+valley*(.096f+.074f*throat-.022f*wet)*Sin(PI*u));
        }

        void Span(Vector3 pos, float f, Color color)
        {
            vertices.Add(Vector3.Lerp(rest[LeftJaw].MultiplyPoint3x4(pos),
                rest[RightJaw].MultiplyPoint3x4(pos),f));
            colors.Add(color);
            weights.Add(Pair(LeftJaw,RightJaw,f));
        }

        void Palate()
        {
            const int strips=26, rows=54;
            for (int k=0;k<=rows;++k)
            {
                float u=.035f+.864f*k/rows;
                Vector3 left=Shell(u,0,-1,out _), right=Shell(u,0,1,out _);
                for (int j=0;j<=strips;++j)
                {
                    float f=(float)j/strips;
                    Vector3 pos=Lining(u,f,left,right,out var tissue);
                    Span(pos,f,tissue);
                }
                if (k>0) Stitch(strips+1,false,true);
            }
            // Smaller throat hooks emerge only as the palate unfurls.
            for (int i=0;i<18;++i)
            {
                float angle=i*PI/9+.071f*Cos(3.21f*i);
                float r=.425f+.04f*Sin(1.48f*i);
                float x=r*Cos(angle);
                float u=.56f+(r*Sin(angle)-.046f*Sin(8*x))/4.2f;
                Vector3 root=Lining(u,.5f+x*.5f,Shell(u,0,-1,out _),Shell(u,0,1,out _),out _);
                float length=.155f+.049f*Sin(2.6f*i);
                for (int k=0;k<=3;++k)
                {
                    float t=k/3f;
                    float radius=.063f*(1.025f-t*t);
                    float bend=angle+.35f*t*Sin(3*i);
                    for (int j=0;j<7;++j)
                    {
                        float a=2*PI*j/7;
                        float dx=radius*Cos(a)-length*t*Cos(bend);
                        float dy=radius*Sin(a)-length*t*Sin(bend);
                        var p=root+new Vector3(dx*.012f,-dy*.127f,.009f-.031f*t*(2-t));
                        Span(p,.5f*(1+x+dx),Color.Lerp(Gum,Tone(Fang,.72f),t));
                    }
                    if (k>0) Stitch(7);
                }
            }
        }

        void Mask()
        {
            Palate();
            for (int s=-1; s<=1; s+=2)
            {
                int b=s<0?LeftJaw:RightJaw;
                const int n=42, rings=54;
                for (int k=0;k<=rings;++k)
                {
                    float u=.001f+.998f*k/rings;
                    for (int j=0;j<=n;++j)
                    {
                        // Concentrate the profile samples at the fractured rim.
                        float v=(float)j/n;
                        float angle=PI*v*(.59f+.41f*v);
                        Vector3 point=Shell(u,angle,s,out var age);
                        float bone=SmoothStep(.13f,1f,j*.46f);
                        // Charred mineral patches collect around the torn rim and
                        // the joint where each ivory plate grows from the spine.
                        float weather=Sin(23*u+7*angle+s)+.56f*Cos(51*u-19*angle+s);
                        float crust=SmoothStep(0,1,angle-1.09f+.15f*weather)
                            + .86f*Ridge(angle-.165f,.23f)*Clamp01(weather-.12f)
                            + .5f*Ridge(u-.19f-.17f*angle,.065f)*Clamp01(.34f-weather);
                        var enamel=Color.Lerp(Ivory,Ash,Clamp01(crust));
                        Vertex(b,point,Tone(Color.Lerp(Gum,enamel,bone),Max(.11f,age)));
                        if (u < .36f)
                        {
                            float hinge=SmoothStep(0,1,u/.36f);
                            weights[weights.Count-1]=Pair(Skull,b,hinge);
                        }
                    }
                    Vector3 rim=Shell(u,0,s,out _);
                    Vertex(b,new Vector3(rim.x,rim.y,-.014f-.2f*u*u),Void);
                    Vertex(b,rim+new Vector3(s*.003f,0,.026f),Gum);
                    if (k>0) Stitch(n+3,s<0);
                }
                Teeth(b,s);
            }
        }

        void Teeth(int b,int s)
        {
            // Alternating long recurved canines and shorter hooks. The tips
            // turn back into the cavity so they disappear as the plates meet.
            for (int j=0; j<21; ++j)
            {
                float u=.355f+.027f*j+(s>0?.012f:0);
                var gum=Shell(u,.027f,s,out _);
                float size=Sin(8.9f*j+s);
                float l=.016f+.027f*size*size;
                if (j==3 || j==9 || j==15) l+=.031f;
                float curve=.007f*Sin(1.38f*j+s);
                float radius=.0069f+.0021f*Sin(j*2.35f);
                Sweep(b,Tone(Fang,.88f+.1f*size),8,
                    At(gum.x+s*.007f,gum.y,gum.z+.022f,radius),
                    At(gum.x-s*.003f,gum.y,gum.z+.017f,radius*1.12f),
                    At(gum.x-s*l*.53f,gum.y+curve*.4f,gum.z+.011f,radius*.73f),
                    At(gum.x-s*l*.85f,gum.y+curve,gum.z+.013f,radius*.41f),
                    At(gum.x-s*l,gum.y+curve+.012f,gum.z+.024f,.00055f));
                if (j%3!=1)
                    Sweep(b,Tone(Fang,.68f+.14f*size),7,
                        At(gum.x,gum.y, gum.z+.047f,.007f),
                        At(gum.x-s*.012f,gum.y+.004f,gum.z+.038f,.006f),
                        At(gum.x-s*.025f,gum.y+.008f,gum.z+.033f,.003f),
                        At(gum.x-s*(.032f+.01f*size),gum.y+.013f,gum.z+.037f,.0005f));
            }
        }
    }
}
