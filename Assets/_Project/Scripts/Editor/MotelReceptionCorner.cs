using UnityEngine;
using static UnityEngine.Mathf;
using static Motel.Editor.MotelReceptionArt;
using B=Motel.Editor.MotelReceptionArt.Batch;

namespace Motel.Editor
{
    public static partial class MotelReceptionSceneSetup
    {
        // Real silhouettes across the road and beyond the east lot. No geometry on the glass,
        // no colliders, global sky/lighting changes or path changes.
        static void WindowScenery(Transform room)
        {
            var b=new B();
            var rand=new System.Random(851);
            float R(float a,float z)=>Lerp(a,z,(float)rand.NextDouble());
            for(int i=0;i<100;i++)
            {
                bool near=i%2==0;
                float a=i<58? i*1.095f-20.5f : (i-58)*1.24f-30;
                float offset=near?R(0,2):R(4,8);
                var center=i<58?V(a,-.52f,-27-offset):V(36+offset,-.52f,a);
                float height=R(4.5f,9.3f)+offset*.52f;
                b.Turn("Bark",center,7,(0,.14f),(height*.86f,.046f));
                for(int j=0;j<7;j++)
                {
                    float y=height*(.265f+.091f*j),rad=(1-j*.108f)*height*.152f;
                    float phase=R(0,6);
                    Vector3 Spruce(float u,float v)
                    {
                        float angle=2*PI*u;
                        float sweep=Sin(angle*7+phase)*.09f+Cos(angle*11+phase)*.12f+Sin(angle*19)*.09f;
                        float r=rad*Pow(1.02f-v,1.34f)*(1+sweep);
                        return center+V(r*Cos(angle),y+height*.212f*v-r*sweep-.09f*r*Sin(17*angle),-r*Sin(angle));
                    }
                    b.Grid(near?(j%2==0?"Needles":"Pine"):"Distant",42,3,Spruce,null,null,true);
                    // Groups of low, hanging boughs break up the silhouette at eye level.
                    if(near && j<5) for(int k=0;k<8;k++)
                    {
                        float az=phase+k*PI*.25f, span=rad*R(.97f,1.52f);
                        Vector3 dir=V(Cos(az),0,Sin(az)),across=V(dir.z,0,-dir.x);
                        Vector3 Branch(float u,float v)
                        {
                            float tooth=Cos(20*u)*.022f;
                            return center+dir*(u*span)+across*((v-.5f)*rad*(1-u)*.74f)+
                                V(0,y+span*(.46f-.58f*u+.088f*u*u+tooth-Abs(v-.5f)*.219f),0);
                        }
                        b.Grid("Pine",6,2,Branch,null,null,true);
                    }
                }
            }
            for(int i=0;i<2;i++)
            {
                b.Grid("Distant",94,2,(u,v)=>{
                    float d=-51+u*110,h=-2+v*(6.81f+Sin(25*u)+.73f*Cos(71*u));
                    return i==0?V(d,h,-38):V(49,h,d);
                },null,null,true);
            }
            // Recessed strip behind the road to keep trunk feet below the skyline.
            b.B("Needles",6,-.273f,-32,78,.45f,13,0);
            b.B("Needles",40,-.275f,0,14,.45f,58,0);
            foreach(var p in new[]{V(2,0,-25.5f),V(16,0,-25.5f),V(32,0,-3),V(32,0,-19)})
            {
                b.Turn("DarkMetal",p,12,(-.2f,.102f),(.47f,.102f),(.55f,.054f),(4.34f,.041f));
                b.Orb("Tube",p+V(0,4.36f,0),.38f,.294f,.38f);
                b.Turn("DarkMetal",p,16,(4.409f,.29f),(4.59f,.104f),(4.606f,0));
            }
            var grove=b.Save(room,"Roadside trees and lamps");
            grove.GetComponent<Renderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        static void WaterCorner(Transform room)
        {
            // Between the wall outlet and the last bay of the credenza, facing into the room.
            var group=Node(room,"Guest refreshment corner",V(West+.226f,.004f,-17.233f),-90);
            var b=new B();
            b.Shadow(0,.002f,-.04f,.652f,.685f);
            b.B("PlasticEdge",0,.494f,.021f,.329f,.959f,.306f,.024f);
            b.B("DarkMetal",0,.023f,.019f,.319f,.046f,.307f,.011f);
            b.B("Plastic",0,.312f,-.136f,.333f,.523f,.087f,.019f);
            b.B("Ivory",0,.922f,-.147f,.335f,.139f,.083f,.019f);
            b.B("Ivory",0,.983f,.004f,.352f,.056f,.376f,.017f);
            b.B("Rubber",0,.957f,.034f,.328f,.007f,.288f);
            b.B("PlasticEdge",0,.715f,-.124f,.296f,.328f,.026f,.009f);
            b.B("Bag",0,.707f,-.141f,.272f,.279f,.012f,.02f);
            foreach(int i in new[]{-1,1})
            {
                b.B("Ivory",i*.150f,.705f,-.152f,.035f,.319f,.058f,.013f);
                b.B("PlasticEdge",i*.167f,.315f,0,.005f,.517f,.278f);
                b.B("Plastic",i*.057f,.817f,-.169f,.044f,.034f,.062f,.009f);
                b.Line("Ivory",.013f,V(i*.057f,.817f,-.192f),V(i*.057f,.779f,-.193f));
                b.Line("Ink",.009f,V(i*.057f,.779f,-.193f),V(i*.057f,.776f,-.193f));
                b.At(V(i*.057f,.848f,-.198f),Q(-18),()=>b.B(i==1?"Cold":"RedBinder",0,0,0,.038f,.011f,.069f));
                b.Orb(i==1?"Cold":"RedBinder",V(i*.018f,.923f,-.188f),.009f,.009f,.006f);
            }
            b.B("Ivory",0,.574f,-.181f,.29f,.034f,.118f,.013f);
            b.B("DarkMetal",0,.591f,-.19f,.249f,.004f,.087f);
            for(int i=-10;i<=10;i++)b.B("Metal",i*.0113f,.594f,-.19f,.006f,.004f,.084f);
            for(int i=0;i<7;i++)
                b.B("Bag",0,.105f+.011f*i,-.180f,.202f,.0042f,.002f);
            b.Turn("PlasticEdge",V(0,1.009f,0),40,(0,.142f),(.012f,.126f),(.023f,.079f),(.023f,.06f));
            b.Turn("Cold",V(0,1.02f,0),32,(0,.049f),(.035f,.048f),(.039f,.055f),(.044f,.055f));
            // Follow both skirting boards just above the trim, then rise into the existing socket.
            b.Cable("Rubber",.0045f,V(-.148f,.216f,.119f),V(-.175f,.204f,.17f),V(-.238f,.15f,.212f),
                V(-.364f,.148f,.215f),V(-1.06f,.148f,.215f),V(-1.195f,.148f,.206f),V(-1.247f,.148f,.152f),
                V(-1.254f,.148f,.053f),V(-1.254f,.148f,-1.24f),V(-1.242f,.148f,-1.382f),
                V(-1.188f,.162f,-1.429f),V(-1.178f,.261f,-1.429f),V(-1.196f,.301f,-1.429f),V(-1.232f,.305f,-1.429f));
            foreach(float x in new[]{-.33f,-.79f,-1.11f}) b.B("Bag",x,.148f,.215f,.015f,.024f,.02f);
            foreach(float z in new[]{.031f,-.393f,-.797f,-1.218f}) b.B("Bag",-1.254f,.148f,z,.025f,.022f,.015f);
            b.B("Rubber",-1.221f,.305f,-1.429f,.046f,.055f,.05f);
            Solid(b.Save(group,"Water dispenser"),V(0,.51f,0),V(.343f,1.019f,.371f));
            b=new B();
            b.Turn("Bottle",Vector3.zero,48,(1.053f,.043f),(1.087f,.045f),(1.114f,.092f),(1.13f,.124f),
                (1.149f,.134f),(1.166f,.146f),(1.186f,.146f),(1.193f,.137f),
                (1.23f,.137f),(1.24f,.144f),(1.266f,.144f),(1.276f,.136f),
                (1.359f,.136f),(1.368f,.144f),(1.39f,.144f),(1.4f,.137f),
                (1.429f,.137f),(1.437f,.145f),(1.462f,.145f),(1.477f,.129f),(1.48f,.093f),(1.471f,.081f),(1.47f,0));
            b.Turn("Water",Vector3.zero,48,(1.054f,.041f),(1.09f,.042f),(1.135f,.121f),(1.155f,.132f),
                (1.341f,.132f),(1.336f,.127f),(1.336f,0));
            b.Save(group,"Returnable water bottle");
            Brochures(group);
            b=new B();
            b.Shadow(0,.001f,0,.61f,.61f);
            b.Turn("Bag",Vector3.zero,36,(0,.11f),(.02f,.115f),(.319f,.141f),(.331f,.149f),(.348f,.146f),(.349f,.134f),(.016f,.105f),(.016f,0));
            b.Hoop("Metal",V(0,.338f,0),.142f,.009f,true);
            // One continuous inner skin, starting at the bottom, rounding the rim and falling over the outside.
            b.Grid("Liner",128,48,(u,v)=>{
                float a=2*PI*u;
                float waves=Sin(7*a)+.63f*Sin(13*a+.6f)+.29f*Sin(25*a);
                float crease=Pow(.5f+.5f*Cos(15*a+1.6f*v+1.21f*Sin(6*a-2*v)),5);
                float radius, height;
                if(v<.20f)
                {
                    float t=v/.20f;
                    radius=.097f*t;
                    height=.027f+t*(.005f+.005f*crease+.001f*waves);
                }
                else if(v<.72f)
                {
                    float t=(v-.20f)/.52f;
                    radius=.097f+.03f*t-.008f*crease+.0024f*waves;
                    height=.033f+.306f*t+.003f*waves;
                }
                else if(v<.858f)
                {
                    float t=(v-.72f)/.138f;
                    radius=.127f+.032f*(1-Cos(PI*t))*.5f+.0024f*waves-.008f*crease*(1-t);
                    height=.339f+.024f*Sin(PI*t)+.003f*waves;
                }
                else
                {
                    float t=(v-.858f)/.142f;
                    radius=.159f-.006f*t+.0024f*waves+.005f*crease*t;
                    height=.339f+.003f*waves-t*(.053f+.015f*waves+.012f*Sin(4*a));
                }
                return V(radius*Cos(a),height,radius*Sin(a));
            },null,null,true);
            var bin=b.Save(group,"Lined waste basket",V(-.431f,0,-.106f));
            var body=Node(bin,"Basket body",V(0,.18f,0));
            var side=body.gameObject.AddComponent<MeshCollider>();
            side.sharedMesh=Resources.GetBuiltinResource<Mesh>("Cylinder.fbx");
            // Use the imported mesh bounds. The built-in Cylinder mesh may have a unit radius.
            Vector3 size=side.sharedMesh.bounds.size;
            body.localScale=V(.302f/size.x,.36f/size.y,.302f/size.z);
            side.convex=true;
        }

        static void Brochures(Transform group)
        {
            var b=new B();
            b.Shadow(0,.002f,0,.764f,.62f);
            b.B("Wood",0,.554f,.111f,.447f,1.10f,.025f);
            b.B("DarkOak",0,.036f,0,.434f,.07f,.258f);
            foreach(float i in new[]{-1,1})b.B("WoodEdge",i*.222f,.544f,0,.029f,1.088f,.29f,.007f);
            b.B("Wood",0,.076f,0,.426f,.026f,.282f);
            for(int i=0;i<5;i++)
            {
                b.At(V(.012f,.095f+i*.012f,0),Q(0,i*3-5),()=>{
                    b.B("Paper",0,0,0,.307f,.012f,.191f);
                    b.Print("Newspaper",0,.0063f,0,.296f,.189f,true);
                });
            }
            string[] covers={"Newspaper","Magazine0","RoadGuide","Magazine1","Magazine0","RoadGuide"};
            for(int j=0;j<3;j++)
            {
                b.At(V(0,.261f+.279f*j,-.06f),Q(24),()=>{
                    b.B("Wood",0,0,.015f,.422f,.019f,.169f);
                    b.B("Wood",0,.144f,.040f,.423f,.275f,.019f);
                    for(int i=0;i<2;i++)
                    {
                        float x=i==0?-.098f:.098f,h=i==0?.248f:.268f;
                        b.B("Paper",x,h/2+.011f,.007f,.178f,h,.045f);
                        b.Print(covers[2*j+i],x,h/2+.011f,-.016f,.176f,h);
                    }
                    b.B("WoodEdge",0,.052f,-.052f,.421f,.091f,.022f);
                });
            }
            Solid(b.Save(group,"Travel literature",V(.57f,0,0)),V(0,.543f,0),V(.47f,1.086f,.29f));
        }
    }
}
