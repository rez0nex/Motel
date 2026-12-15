using System.Linq;
using UnityEngine;
using static UnityEngine.Mathf;
using static Motel.Editor.MotelReceptionArt;
using B=Motel.Editor.MotelReceptionArt.Batch;

namespace Motel.Editor
{
    public static partial class MotelReceptionSceneSetup
    {
        static void OfficeChair(Transform room)
        {
            var b=new B();
            b.Shadow(0,.005f,0,1.08f,1.08f);
            b.Turn("DarkMetal",Vector3.zero,20,(.071f,.054f),(.156f,.051f),(.18f,.035f),(.363f,.035f),(.377f,.12f),(.397f,.12f));
            b.Line("Metal",.024f,V(0,.181f,0),V(0,.347f,0));
            for(int i=0;i<5;i++)b.At(Vector3.zero,Q(0,i*72),()=>{
                b.Cable("DarkMetal",.025f,V(0,.121f,0),V(0,.117f,-.176f),V(0,.092f,-.292f),V(0,.071f,-.292f));
                b.Line("Metal",.012f,V(0,.077f,-.292f),V(0,.045f,-.292f));
                b.At(V(0,.04f,-.292f),Q(0,i*35),()=>{
                    b.Line("DarkMetal",.009f,V(-.032f,0,0),V(.032f,0,0));
                    foreach(int k in new[]{-1,1})b.At(V(.02f*k,0,0),Q(0,0,90),()=>
                        b.Turn("Rubber",Vector3.zero,20,(-.013f,0),(-.013f,.029f),(-.009f,.036f),(.009f,.036f),(.013f,.029f),(.013f,0)));
                });
            });
            b.Turn("Metal",V(0,.18f,0),20,(0,.037f),(.014f,.043f),(.032f,.037f));
            b.Line("DarkMetal",.009f,V(0,.362f,0),V(.219f,.327f,-.064f));
            b.B("Rubber",.221f,.329f,-.063f,.09f,.024f,.042f,.011f);
            b.B("BlackFabric",0,.435f,0,.526f,.121f,.492f,.058f);
            Seam(b,.262f,.245f,.436f,true,.058f);
            b.B("DarkMetal",0,.594f,.235f,.16f,.396f,.048f,.017f);
            b.At(V(0,.815f,.256f),Q(9),()=>{
                b.B("BlackFabric",0,0,0,.523f,.655f,.132f,.061f);
                for(int i=0;i<3;i++)
                    b.B("BlackFabric",0,(i-1)*.198f,-.068f,.473f,.20f,.086f,.041f);
                b.At(V(0,0,-.015f),Q(-90),()=>Seam(b,.260f,.325f,0,true,.061f));
            });
            foreach(int i in new[]{-1,1})
            {
                b.Cable("DarkMetal",.021f,V(i*.222f,.406f,-.125f),V(i*.292f,.406f,-.125f),V(i*.292f,.617f,-.125f),
                    V(i*.292f,.626f,.124f),V(i*.292f,.408f,.124f),V(i*.222f,.408f,.12f));
                b.B("BlackFabric",i*.292f,.65f,-.004f,.064f,.052f,.365f,.023f);
            }
            var seat=b.Save(room,"Reception Office Chair",V(.458f,0,-14.36f),-78);
            Solid(seat,V(0,.489f,.017f),V(.585f,.895f,.575f));
        }

        // Project both pots onto the same 48 cm patch. A square-to-disk grid keeps texels
        // uniform at the centre, where a radial fan would pinch the bark and soil grains.
        static void PottingMix(B b,float radius,float height,float scale)
        {
            float meters=radius*scale;
            int steps=CeilToInt(meters*2/.005f);
            Vector2 Disk(float u,float v)
            {
                float x=2*u-1,z=1-2*v;
                return new Vector2(x*Sqrt(1-z*z*.5f),z*Sqrt(1-x*x*.5f))*meters;
            }
            Vector3 Surface(float u,float v)
            {
                var p=Disk(u,v);
                float r=p.magnitude/meters;
                float coarse=PerlinNoise(35+p.x*39,27+p.y*39)-.5f;
                float fine=PerlinNoise(8+p.x*93,16+p.y*93)-.5f;
                float mound=Min(.012f,.056f*meters)*(1-r*r);
                float relief=(.008f*coarse+.004f*fine)*SmoothStep(0,1,(1-r)*6);
                return V(p.x,height*scale+mound+relief,p.y)/scale;
            }
            Vector2 Map(float u,float v)
            {
                var p=Disk(u,v);
                return new Vector2(.5f+p.x/.48f,.5f-p.y/.48f);
            }
            b.Grid("Soil",steps,steps,Surface,null,Map);
        }

        static void Plant(Transform parent,string name,Vector3 position,float scale)
        {
            var b=new B();
            b.Turn("Pot",Vector3.zero,24,(0,0),(0,.168f),(.025f,.172f),(.04f,.156f),(.317f,.212f),(.319f,.23f),(.37f,.23f),(.37f,.208f),(.33f,.203f));
            PottingMix(b,.206f,.34f,scale);
            b.Hoop("Binding",V(0,.315f,0),.21f,.005f,true);
            b.Shadow(0,.002f,0,.779f,.800f);
            var rng=new System.Random(442);
            for(int i=0;i<29;i++)
            {
                float j=(float)rng.NextDouble(),az=i*137.58f;
                float height=.515f+i*.031f;
                float reach=.46f+.22f*j-.006f*i;
                // Reserve space for the actual leaf half-width, central stem and the nearby seats.
                float right=Cos(az*Deg2Rad), south=Sin(az*Deg2Rad);
                reach=Min(reach,(right>0?.312f:.30f)/Max(.02f,Abs(right)),(south>0?.424f:.53f)/Max(.02f,Abs(south)));
                b.At(Vector3.zero,Q(0,az),()=>{
                    Vector3 joint=V(reach*.27f,height,0);
                    b.Cable("Leaf",.007f,V(.05f,.337f,0),V(.052f,Lerp(.34f,height,.7f),0),joint);
                    // The open end of the petiole is visible when looking down into the pot.
                    b.Orb("Leaf",joint,.0145f,.0145f,.0145f);
                    Vector3 Curve(float t,float v)
                    {
                        float f=Pow(Max(.001f,Sin(PI*t)),.725f),l=v-.5f;
                        float curl=.194f*Sin(t*PI*.91f)-.174f*t+(1-j)*.094f*t;
                        return joint+V(t*reach*.73f,curl+f*(-Abs(l)*.062f+.016f*Sin(16*t+j*17)*l+.027f*l*(j-.5f)),
                            f*(l*(.136f+j*.059f)+.024f*Sin(t*PI*1.6f)));
                    }
                    // Blade already includes the midrib. Swap the axes for the reverse side so that both
                    // faces share every triangle edge, including the diagonals along the curled edges.
                    Vector3 Surface(float u,float v)=>Curve(u,1-v);
                    b.Grid(i%3==0?"LeafTip":"Leaf",24,10,Surface);
                    b.Grid(i%3==0?"Leaf":"LeafTip",10,24,(v,u)=>Surface(u,v),null,(v,u)=>new Vector2(u,v));
                });
            }
            var pot=b.Save(parent,name,position,0,"Corner foliage");
            pot.localScale=Vector3.one*scale;
            Solid(pot,V(0,.3f,0),V(.413f,.6f,.413f));
        }

        // Crassula ovata, in metres from the bottom of the saucer. Nothing on the counter needs a collider.
        static void Crassula(Transform parent,Vector3 position)
        {
            var b=new B();
            b.Shadow(0,.0007f,0,.235f,.235f);
            b.Turn("Ceramic",Vector3.zero,36,(0,0),(0,.065f),(.003f,.07f),(.014f,.076f),
                (.017f,.075f),(.017f,.071f),(.007f,.063f),(.007f,0));
            b.Turn("Ceramic",Vector3.zero,36,(.007f,0),(.007f,.046f),(.012f,.048f),(.017f,.048f),
                (.079f,.064f),(.081f,.069f),(.09f,.069f),(.093f,.066f),(.093f,.061f),(.081f,.060f));
            b.Hoop("Ochre",V(0,.084f,0),.069f,.0012f,true);
            PottingMix(b,.061f,.083f,1);

            int leafIndex=0;
            // The profile swells towards the rounded tip. Each leaf is a single closed surface.
            void Leaf(Vector3 origin,float yaw,float pitch,float roll,float length,string finish)
            {
                b.At(origin,Q(0,yaw,0)*Q(roll,0,pitch),()=>{
                    Vector3 Surface(float u,float v)
                    {
                        float a=2*PI*(u-.5f), t=(1-Cos(PI*v))*.5f;
                        float width=Sin(PI*v)*(.64f+.65f*t);
                        return V(t,.115f*width*Cos(a)+.11f*t*t,.329f*width*Sin(a))*length;
                    }
                    Vector3 Normal(float u,float v)
                    {
                        if(v==0||v==1)return v==0?Vector3.left:Vector3.right;
                        return Vector3.Cross((Surface(u+.005f,v)-Surface(u-.005f,v))*100,
                            (Surface(u,v+.005f)-Surface(u,v-.005f))*100).normalized;
                    }
                    // Wrap one of four vein patterns around the leaf, with the seam underneath.
                    // Each 512px tile has a six-pixel gutter on all sides.
                    int tile=leafIndex++%4;
                    Vector2 Skin(float u,float v)=>new Vector2(
                        (tile%2)*512+6+250*(1-Cos(PI*v)),(tile/2)*512+6+500*u)/1024f;
                    b.Grid(finish,12,10,Surface,Normal,Skin);
                });
            }
            void Stem(Vector3 a,Vector3 c,float start,float end)
            {
                var branch=c-a;
                b.Orb("JadeStem",c,end*2.08f,end*2.08f,end*2.08f);
                b.At(a,Quaternion.FromToRotation(Vector3.up,branch),()=>
                    b.Turn("JadeStem",Vector3.zero,12,(-start*.45f,start*.88f),(0,start),(branch.magnitude,end)));
            }
            void Shoot(Vector3 a,Vector3 tip,float yaw,int pairs)
            {
                Stem(a,tip,.0055f,.0025f);
                for(int level=0;level<pairs;level++)
                {
                    float t=level/(float)(pairs-1);
                    var node=Vector3.Lerp(a,tip,.2f+.80f*t);
                    // Opposite pairs with a quarter-turn between successive nodes.
                    float az=yaw+level*94+Sin(yaw+level)*7;
                    for(int side=0;side<2;side++)
                    {
                        float phase=az*Deg2Rad+side*PI;
                        float length=Lerp(.048f,.024f,t*t)+.003f*Sin(3*phase);
                        string mat=level==pairs-1?"JadeBud":Sin(phase+level)>.1f?"JadeMint":"Jade";
                        Leaf(node,az+side*180,11+42*t*t+6*Sin(phase),10*Cos(phase),length,mat);
                    }
                }
            }

            var fork=V(-.007f,.136f,.002f);
            var crown=V(.003f,.198f,-.004f);
            Stem(V(.005f,.081f,0),fork,.011f,.008f);
            Stem(fork,crown,.0085f,.006f);
            Shoot(crown,V(.017f,.291f,-.014f),42,5);
            Shoot(crown,V(-.041f,.265f,-.037f),-24,4);
            Shoot(crown,V(.007f,.254f,.051f),12,4);
            for(int i=0;i<5;i++)
            {
                float a=i*72+12;
                var elbow=Vector3.Lerp(fork,crown,i*.12f)+Q(0,a)*V(.052f,.023f,0);
                Stem(Vector3.Lerp(fork,crown,i*.12f),elbow,.006f,.005f);
                Shoot(elbow,elbow+Q(0,a)*V(.032f,.066f+.013f*Cos(4*i),.006f),a+86,4);
            }
            b.Save(parent,"Counter plant",position,0,"Crassula");
        }

        static void Runner(Transform room)
        {
            // A bound, low-pile runner on the guest side. No colliders on the fabric.
            var b=new B();
            b.B("Seam",0,.005f,0,.984f,.010f,2.887f,.004f);
            b.B("Runner",0,.011f,0,.96f,.006f,2.86f,.002f);
            foreach(float inset in new[]{.039f,.057f})
            {
                float w=.48f-inset, d=1.43f-inset;
                foreach(int i in new[]{-1,1})
                {
                    b.B("RunnerWeave",i*w,.0145f,0,.007f,.001f,2*d,0);
                    b.B("RunnerWeave",0,.0145f,i*d,2*w-.007f,.001f,.007f,0);
                }
            }
            for(int i=-9;i<=9;i++)foreach(int s in new[]{-1,1})
                b.At(V(.379f*s,.0145f,.139f*i),Q(0,45),()=>
                    b.B("RunnerWeave",0,0,0,.026f,.001f,.026f,0));
            b.Save(room,"Guest counter runner",V(3.676f,.004f,-13.59f));
        }

        static void Waiting(Transform room)
        {
            var rug=new B();
            rug.B("Binding",0,.008f,0,3.126f,.015f,2.978f,.006f);
            rug.At(V(0,.016f,0),Q(0,90),()=>rug.Print("Carpet",0,0,0,2.942f,3.092f,true));
            rug.B("Seam",0,.009f,0,3.142f,.013f,2.994f,.006f);
            rug.Save(room,"Woven rug",V(4.151f,.005f,-16.922f));
            // Leave a continuous walkable aisle around the table, including the turn by the armchair.
            LoungeSeat(room,3,V(3.73f,.021f,-17.918f),180);
            LoungeSeat(room,1,V(5.32f,.021f,-15.98f),80);
            Plant(room,"Waiting Potted Plant",V(5.436f,.021f,-17.791f),1.107f);
            var b=new B();
            b.B("Wood",0,.386f,0,1.13f,.062f,.571f,.014f);
            b.B("WoodEdge",0,.36f,0,1.047f,.024f,.508f,.008f);
            b.B("DarkOak",0,.334f,0,.94f,.065f,.427f);
            foreach(int i in new[]{-1,1})foreach(int j in new[]{-1,1})
            {
                float x=.441f*i,z=.183f*j;
                b.B("Wood",x,.168f,z,.062f,.336f,.061f,.006f);
                b.Shadow(x,.002f,z,.25f,.235f);
            }
            b.Shadow(0,.001f,0,1.54f,.926f);
            for(int i=0;i<3;i++)
            {
                float y=.4215f+(i==2?.012f:0);
                b.At(V(i==0?-.218f:i==1?.16f:.194f,y,0),Q(0,i==0?-9:i==1?16:-5),()=>{
                    float w=i==0?.323f:.215f,d=i==0?.39f:.289f;
                    b.B("Paper",0,.001f,0,w,.011f,d,.003f);
                    b.Print(i==0?"Newspaper":"Magazine"+(i-1),0,.007f,0,w,d,true);
                    b.B("Binding",w/2,.001f,0,.006f,.009f,d);
                });
            }
            var table=b.Save(room,"Waiting Coffee Table",V(3.49f,.021f,-16.32f),180);
            Solid(table,V(0,.211f,0),V(1.13f,.417f,.571f));
        }

        static void LoungeSeat(Transform room,int count,Vector3 at,float yaw)
        {
            var b=new B();float pitch=count==1?.602f:.634f,width=count*pitch+.31f;
            b.Shadow(0,.005f,0,width*1.56f,1.47f);
            b.B("Leather",0,.197f,.006f,width-.062f,.193f,.824f,.046f);
            b.B("DarkOak",0,.103f,.012f,width-.075f,.058f,.734f,.011f);
            b.B("Leather",0,.534f,.359f,width-.031f,.789f,.183f,.068f);
            foreach(int side in new[]{-1,1})
            {
                float x=side*(width/2-.078f);
                foreach(int dir in new[]{-1,1})
                    b.B("DarkOak",side*(width*.5f-.102f),.047f,dir*.335f,.078f,.094f,.08f,.01f);
                b.B("Leather",x,.435f,-.047f,.165f,.481f,.823f,.072f);
                b.B("Leather",x,.626f,-.058f,.175f,.141f,.804f,.063f);
                b.At(V(x,.607f,-.058f),Quaternion.identity,()=>Seam(b,.087f,.401f,.018f,false,.063f));
            }
            for(int i=0;i<count;i++)
            {
                float x=(i-(count-1)*.5f)*pitch;
                b.UpholsteryOffset = new Vector2(.286f*i,.317f*i);
                b.At(V(x,.361f,-.108f),Q(.35f*i),()=>{
                    b.B("Leather",0,0,0,pitch-.006f,.151f,.662f,.065f);
                    Seam(b,pitch*.5f-.003f,.331f,.003f);
                });
                b.At(V(x,.695f,.219f),Q(11,0,(i-1)*.36f),()=>{
                    b.B("Leather",0,0,0,pitch-.006f,.528f,.208f,.082f);
                    b.At(V(0,0,-.005f),Q(-90),()=>Seam(b,pitch*.5f-.003f,.264f,0,false,.082f));
                });
            }
            var result=b.Save(room,count>1?"Waiting Sofa":"Visiting Armchair",at,yaw);
            Solid(result,V(0,.35f,0),V(width,.697f,.887f));
        }

        static void Seam(B b,float w,float h,float y,bool dark=false,float radius=.065f)
        {
            // Quarter-circle piping follows the rounded cushions, also on the narrow armrests.
            float r=Min(radius,w*.72f,h*.65f);
            Vector3 Point(float a)
            {
                float u=Cos(a),v=Sin(a);
                return V((w-r)*Sign(u)+r*u,y,(h-r)*Sign(v)+r*v);
            }
            var knots=Enumerable.Range(0,72).Select(i=>Point(PI*(i+.5f)/36)).ToList();
            knots.Add(knots[0]);
            b.Wire(dark?"Seam":"Piping",.0026f,knots.ToArray(),6);
            for(int k=0;k<knots.Count-1;k++)
            {
                Vector3 p=knots[k],q=knots[k+1];
                int n=FloorToInt(Vector3.Distance(p,q)/.014f);
                for(int j=0;j<n;j++)
                    b.Line(dark?"Bag":"Thread",.00095f,Vector3.Lerp(p,q,j/(float)n)+Vector3.up*.003f,
                        Vector3.Lerp(p,q,(j+.62f)/n)+Vector3.up*.003f);
            }
        }
    }
}
