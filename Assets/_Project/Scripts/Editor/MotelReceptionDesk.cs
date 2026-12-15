using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object=UnityEngine.Object;
using static UnityEngine.Mathf;
using static Motel.Editor.MotelReceptionArt;
using B=Motel.Editor.MotelReceptionArt.Batch;

namespace Motel.Editor
{
    public static partial class MotelReceptionSceneSetup
    {
        static void DeskFurniture(Transform room,Transform root,out Renderer ledger,out Renderer crt)
        {
            // Build one shared asset. Scene-owned interactives keep their references across desk replacements.
            Directory.CreateDirectory(Folder+"/Prefabs");
            var p=Node(room,"Reception Desk");
            GameObject asset;
            try
            {
                DeskCase(p);Phone(p);Lamp(p);Computer(p);Fan(p);Bell(p);Crassula(p,V(-1.268f,High,.395f));
                asset=PrefabUtility.SaveAsPrefabAsset(p.gameObject,Folder+"/Prefabs/ReceptionDesk.prefab");
                if(asset==null)throw new IOException("Unable to save desk");
            }
            finally{Remove(p);}
            var desk=((GameObject)PrefabUtility.InstantiatePrefab(asset,room)).transform;
            desk.SetPositionAndRotation(DeskPosition,DeskRotation);
            crt=desk.Find("Guest terminal/Phosphor").GetComponent<Renderer>();
            ledger=Journal(root.GetComponentInChildren<GuestRegister>(true).transform);
            Clock(root.Find("Time Loop/Reception Clock"));
            OfficeChair(room);
        }

        static void DeskCase(Transform p)
        {
            var b=new B();
            // The guest front and side uprights meet the top. The work surface stops at the back rail.
            b.B("Wood",0,.557f,.457f,2.966f,.925f,.061f,.006f);
            b.B("DarkOak",0,.070f,.437f,3.019f,.132f,.137f,.008f);
            b.B("WoodEdge",0,.147f,.482f,3.024f,.024f,.086f,.006f);
            b.B("Wood",0,.985f,.504f,3.024f,.067f,.034f,.006f);
            b.B("Wood",0,High-.036f,.398f,3.16f,.072f,.326f,.012f);
            b.B("Wood",0,.889f,.368f,2.962f,.258f,.039f,.005f);
            b.B("WoodEdge",0,High-.058f,.561f,3.139f,.008f,.004f,.001f);
            b.B("Wood",0,Work-.032f,-.101f,3.112f,.064f,.978f,.011f);
            b.B("WoodEdge",0,.69f,-.559f,3.04f,.018f,.035f,.004f);
            b.B("Wood",0,.521f,.346f,1.655f,.34f,.047f);
            foreach(float x in new[]{-1.026f,0,1.026f})
            {
                float w=x==0?1.09f:.837f;
                b.At(V(x,.56f,.519f),Q(0,180),()=>{
                    b.B("Wood",0,0,.018f,w,.686f,.028f,.009f);
                    Frame(b,w-.012f,.702f,.043f,.043f,"DarkOak");
                    foreach(int s in new[]{-1,1})
                    {
                        b.B("WoodEdge",0,.330f*s,-.007f,w-.061f,.023f,.019f,.007f);
                        b.B("WoodEdge",(w/2-.032f)*s,0,-.007f,.023f,.639f,.019f,.007f);
                    }
                });
            }
            foreach(int s in new[]{-1,1})
            {
                float x=s*1.173f;
                b.B("Wood",1.497f*s,.350f,-.058f,.058f,.69f,.987f,.009f);
                b.B("Wood",1.497f*s,.855f,.409f,.058f,.324f,.039f);
                b.B("Wood",1.497f*s,.889f,.288f,.058f,.258f,.199f,.006f);
                b.B("WoodEdge",1.497f*s,.884f,.191f,.059f,.246f,.012f);
                b.B("Wood",1.505f*s,.578f,.469f,.044f,.879f,.078f,.006f);
                b.B("Wood",x,.044f,-.04f,.584f,.08f,.919f);
                b.B("Wood",x,.385f,.39f,.588f,.603f,.036f);
                b.B("Wood",s*.86f,.35f,-.058f,.049f,.69f,.986f);
                foreach(float h in new[]{.097f,.289f,.488f})
                    b.B("DarkOak",x,h,-.064f,.581f,.012f,.905f);
                for(int j=0;j<3;j++)
                    Drawer(p,x,.59f-j*.196f,-.54f,.193f,(s<0?1:4)+j,true);
                // The shallow bays sit behind the monitor, above the cable outlets.
                b.B("Wood",x,.887f,.277f,.590f,.022f,.142f,.003f);
                b.B("WoodEdge",x,.887f,.205f,.590f,.022f,.009f,.002f);
                b.B("Wood",s*.86f,.889f,.277f,.036f,.258f,.142f,.004f);
                for(int k=0;k<(s<0?4:3);k++)
                    b.B(k%2==0?"Paper":"Binding",x+.006f*(k%2),.906f+.016f*k,.274f,.369f,.016f,.122f,.002f);
            }
            // Small chips along handled edges and two worn strips, not a uniform bright border.
            var rng=new System.Random(814);
            for(int i=0;i<80;i++)
            {
                float x=(float)rng.NextDouble()*3-1.5f;
                b.B("Worn",x,i%2==0?.745f:1.074f,i%2==0?-.590f:.561f,.004f+.024f*(float)rng.NextDouble(),.0016f,.0015f,0);
            }
            b.B("BlackFabric",0,.765f,-.304f,.832f,.01f,.531f,.004f);
            b.Shadow(0,.006f,0,4.34f,2.49f);
            foreach(var x in new[]{-1.11f,0,1.11f})b.Shadow(x,.006f,.46f,2.60f,.91f);
            b.Save(p,"Raised rail and panelled carcass");
            Solid(p,V(0,.513f,.432f),V(3.045f,1.026f,.18f));
            Solid(p,V(0,.724f,-.105f),V(3.107f,.065f,.968f));
            Solid(p,V(0,1.054f,.397f),V(3.122f,.072f,.32f));
            foreach(int s in new[]{-1,1})Solid(p,V(s*1.167f,.345f,-.03f),V(.668f,.685f,.981f));
            b=new B();
            b.B("PlasticEdge",0,.243f,0,.211f,.453f,.43f,.013f);
            b.B("Plastic",0,.243f,-.226f,.217f,.457f,.033f,.009f);
            for(int j=0;j<3;j++)b.B("PlasticEdge",0,.433f-j*.056f,-.242f,.186f,.046f,.008f);
            b.B("Ink",0,.432f,-.247f,.13f,.005f,.006f);
            b.B("Ink",0,.319f,-.247f,.105f,.006f,.006f);
            b.Orb("Metal",V(.002f,.258f,-.25f),.031f,.031f,.016f);

            for(int j=0;j<15;j++)b.B("Ink",-.073f+.0104f*j,.126f,-.244f,.004f,.121f,.005f,0);
            b.B("Rubber",0,.018f,0,.197f,.029f,.406f);
            b.Save(p,"System tower",V(.712f,.002f,-.237f));
            Solid(p,V(.712f,.236f,-.237f),V(.22f,.47f,.482f));
        }

        static Renderer Journal(Transform register)
        {
            Clear(register);Place(register,Desk(0,.771f,-.30f),90);
            Hit(register,V(0,.026f,0),V(.619f,.057f,.426f));
            var b=new B();
            b.B("Binding",0,.007f,0,.621f,.013f,.424f,.005f);
            b.B("Worn",0,.01f,0,.032f,.02f,.43f);
            foreach(int s in new[]{-1,1})
            {
                b.B("Paper",s*.151f,.022f,0,.285f,.02f,.4f);
                for(int i=0;i<4;i++)b.B(i==3?"Paper":"Plastic",s*.151f,.031f+i*.0012f,0,.285f+i*.0006f,.0009f,.402f+i*.0007f,0);
                b.B("Binding",s*.309f,.012f,0,.004f,.004f,.422f,0);
            }
            b.Save(register,"Bound register");
            b=new B();
            for(int side=0;side<2;side++)
            {
                int i=side;
                b.Grid("Ledger0",32,7,(u,v)=>{
                    float f=i==0?u:1-u;
                    float y=.037f+.019f*Sin(Pow(f,3)*PI)-.015f*Pow(f,20)+.003f*Cos(v*PI*2)*Pow(1-f,7);
                    return V((i+u-1)*.297f,y,(v-.5f)*.404f);
                },(u,v)=>Vector3.up,(u,v)=>new Vector2((i+u)*.5f,v),true);
            }
            var sheets=b.Save(register,"Entries");
            b=new B();b.Line("Ink",.006f,V(0,0,-.073f),V(0,0,.066f));b.Line("Metal",.003f,V(0,0,-.086f),V(0,0,-.069f));
            b.Line("DarkMetal",.007f,V(0,0,.017f),V(0,0,.075f));
            b.Line("Chrome",.0019f,V(0,.008f,.065f),V(0,.01f,.062f),V(0,.01f,.02f));
            b.Line("Chrome",.004f,V(0,0,.075f),V(0,0,.084f));
            Remove(register.parent.Find("Desk pen"));
            b.Save(register.parent,"Desk pen",Desk(.359f,.778f,-.352f),78);
            return sheets.GetComponent<Renderer>();
        }
        static void Clock(Transform clock)
        {
            // The face points down local -Z. Tilt it towards the journal on the operator's left.
            Place(clock,Desk(.521f,.831f,-.09f),DeskRotation.eulerAngles.y+8f);
            var display=clock.Find("Digital Time");
            var housing=clock.Find("Clock Housing");
            clock.Find("Clock Stand").gameObject.SetActive(false);
            Remove(clock.Find("Display bezel"));
            housing.localScale=V(.268f,.117f,.084f);
            housing.localPosition=V(0,0,.056f);
            housing.GetComponent<Renderer>().sharedMaterial=Material("Rubber");
            display.GetComponent<WorldSign>().Configure(.232f,.072f);
            display.GetComponent<TextMesh>().color=new Color(.32f,1,.195f);
            var b=new B();b.B("Screen",0,0,.009f,.258f,.101f,.008f);
            foreach(int i in new[]{-1,1})
            {
                b.B("Rubber",.136f*i,0,.044f,.017f,.119f,.104f,.006f);
                b.B("Rubber",0,.056f*i,.041f,.274f,.016f,.103f,.006f);
                b.B("Rubber",.087f*i,-.064f,.044f,.052f,.015f,.074f);
            }
            for(int i=0;i<4;i++)b.B("DarkMetal",.032f*i-.046f,.066f,.032f,.023f,.009f,.033f);
            b.Cable("Rubber",.0037f,V(.062f,0,.09f),V(.062f,0,.118f),V(.067f,-.067f,.149f),V(.106f,-.067f,.184f),V(.155f,-.067f,.286f),V(.155f,-.071f,.30f));
            Grommet(b,.155f,.3f,-.071f);
            foreach(int x in new[]{-1,1})foreach(int y in new[]{-1,1})
                b.B("Digit",x*.040f,y*.011f,.0038f,.0047f,.0057f,.001f,.0004f);
            b.Shadow(0,-.0705f,.04f,.42f,.255f);
            BuildDigits(display,b.Save(clock,"Display bezel"));
        }
        static void Phone(Transform parent)
        {
            var phone=Node(parent,"Reception landline",V(-1.137f,Work,-.344f),-14);
            var b=new B();b.Shadow(0,.001f,0,.53f,.52f);
            b.B("PlasticEdge",0,.033f,.027f,.265f,.064f,.21f,.014f);
            b.At(V(0,.069f,0),Q(-12),()=>{
                b.B("Plastic",0,0,0,.279f,.052f,.264f,.016f);
                b.B("Ink",.049f,.026f,.083f,.136f,.007f,.04f);
                b.B("Screen",.049f,.03f,.083f,.124f,.004f,.028f);
                for(int i=0;i<4;i++)for(int j=0;j<4;j++)
                {
                    float x=.003f+i*.033f,z=.019f-j*.035f;
                    b.B(i==3?"PlasticEdge":"DarkMetal",x,.034f,z,.027f,.017f,.026f,.005f);
                    b.Legend("Dial",x,.043f,z,.018f,i==3?12+j:j*3+i);
                }
                for(int i=0;i<5;i++)b.B("PlasticEdge",-.003f+i*.026f,.031f,.049f,.021f,.01f,.009f);
                b.B("PlasticEdge",-.079f,.024f,0,.089f,.013f,.24f);
                foreach(int i in new[]{-1,1})
                {
                    b.B("Plastic",-.079f,.043f,i*.052f,.071f,.031f,.013f);
                    b.B("Plastic",-.079f,.067f,i*.094f,.08f,.069f,.081f,.024f);
                    for(int j=0;j<5;j++)b.B("DarkMetal",-.1185f,.062f,i*.094f+(j-2)*.007f,.002f,.016f,.003f,.0007f);
                }
                b.B("Plastic",-.079f,.088f,0,.058f,.041f,.195f,.018f);
            });
            var wire=Enumerable.Range(0,261).Select(i=>{
                float t=i/260f,a=t*PI*42;
                return V(-.169f-.033f*Sin(PI*t)+.011f*Cos(a),.017f+.011f*Sin(a),-.108f+t*.188f);
            }).ToArray();
            b.Wire("PlasticEdge",.0036f,wire,6);
            b.Cable("PlasticEdge",.004f,V(-.08f,.103f,-.127f),V(-.093f,.083f,-.148f),V(-.146f,.025f,-.153f),wire[0]);
            b.Cable("PlasticEdge",.004f,wire.Last(),V(-.141f,.031f,.097f),V(-.12f,.034f,.09f));
            b.Cable("Rubber",.0036f,V(0,.038f,.12f),V(.01f,.039f,.139f),V(.029f,.004f,.202f),V(.226f,.004f,.339f),V(.215f,.004f,.461f));
            Grommet(b,.215f,.461f);
            b.Save(phone,"Telephone body and handset");
        }

        static void Computer(Transform parent)
        {
            var pc=Node(parent,"Guest terminal",V(1.015f,Work,-.081f),14);
            var b=new B();
            b.Shadow(0,.001f,0,.72f,.55f);
            b.Turn("PlasticEdge",Vector3.zero,32,(0,0),(0,.153f),(.027f,.153f),(.041f,.131f),(.047f,.101f),(.057f,.095f),(.059f,0));
            b.B("PlasticEdge",0,.065f,0,.294f,.036f,.233f,.015f);
            b.B("Plastic",0,.247f,-.099f,.44f,.385f,.193f,.023f);
            b.B("Plastic",0,.254f,.06f,.351f,.326f,.151f,.024f);
            b.B("PlasticEdge",0,.254f,.153f,.313f,.295f,.104f,.021f);
            b.B("Plastic",0,.26f,.19f,.301f,.273f,.054f,.012f);
            for(int i=-10;i<=10;i++)
            {
                if(i==0)continue;
                b.B("Ink",.0121f*i,.417f,.068f,.005f,.002f,.092f,0);
                b.B("DarkMetal",.0121f*i,.32f,.217f,.006f,.094f,.002f,0);
            }
            foreach(int s in new[]{-1,1})
            {
                for(int i=0;i<12;i++)
                {
                    b.B("Ink",s*.1755f,.316f,.008f+i*.009f,.002f,.117f,.0036f,0);
                    b.B("DarkMetal",s*.22f,.33f,-.074f-i*.008f,.002f,.078f,.003f,0);
                }
                b.B("Plastic",s*.201f,.25f,-.198f,.039f,.349f,.024f,.008f);
            }
            b.B("Plastic",0,.409f,-.197f,.403f,.041f,.027f,.011f);
            b.B("Plastic",0,.102f,-.197f,.412f,.068f,.026f,.009f);
            b.B("DarkMetal",0,.263f,-.198f,.367f,.27f,.008f);
            for(int j=0;j<4;j++)b.B("PlasticEdge",-.022f+.027f*j,.102f,-.212f,.018f,.012f,.009f);
            b.B("Ink",-.122f,.105f,-.211f,.06f,.011f,.004f);
            b.B("Ink",0,.17f,.219f,.16f,.046f,.008f);
            foreach(int i in new[]{-1,1})
            {
                b.B("DarkMetal",.05f*i,.165f,.228f,.026f,.024f,.035f);
                b.Cable("Rubber",.005f,V(.05f*i,.165f,.237f),V(.05f*i,.165f,.272f),V(.05f*i,.09f,.285f),
                    V(.052f*i,.005f,.269f),V(-.069f+.014f*i,.005f,.279f),V(-.123f,.005f,.268f+i*.009f));
            }
            Grommet(b,-.123f,.268f);
            b.Save(pc,"Fourteen inch CRT");
            b=new B();
            b.Grid("Terminal0",24,18,(u,v)=>V((u-.5f)*.355f,.263f+(v-.5f)*.251f,-.215f+.024f*(Pow(u-.5f,2)+Pow(v-.5f,2))),
                (u,v)=>V((u-.5f)*.24f,(v-.5f)*.22f,-1).normalized,null,true);
            ComputerPower(pc,b.Save(pc,"Phosphor").GetComponent<Renderer>());
            b=new B();
            b.At(V(.889f,Work,-.456f),Q(0,9),()=>{
                b.Shadow(0,.001f,0,.68f,.27f);
                b.B("PlasticEdge",0,.012f,0,.48f,.023f,.17f,.008f);
                b.B("Plastic",0,.021f,0,.479f,.014f,.168f,.005f);
                b.B("Ink",0,.028f,-.012f,.467f,.003f,.123f);
                void Key(float x,float z,float w=.018f,float d=.018f,bool gray=false,int mark=-1)
                {
                    b.B(gray?"PlasticEdge":"Plastic",x,.036f,z,w,.015f,d,.003f);
                    if(mark>=0)b.Legend("Type",x,.044f,z,.012f,mark);
                }
                for(int row=0;row<5;row++)
                {
                    float z=.031f-.022f*row;
                    if(row==4)
                    {
                        Key(-.082f,z,.119f);
                        for(int i=0;i<3;i++){Key(-.214f+.028f*i,z,.025f,.018f,true);Key(-.006f+.026f*i,z,.023f,.018f,true);}
                    }
                    else
                    {
                        for(int c=0;c<11;c++)Key(-.188f+row*.003f+.021f*c,z,mark:row==0?c:row==1?16+c:row==2?26+c:35+c);
                        Key(-.213f,z,.025f+row*.003f,.018f,true);Key(.053f+row*.001f,z,.046f-row*.004f,.018f,true);
                    }
                    for(int i=0;i<3;i++)if(row<2||row==4||row==3&&i==1)Key(.095f+i*.02f,z);
                    for(int i=0;i<4;i++)if(!(row==4&&i==1))Key(.162f+i*.02f+(row==4&&i==0?.01f:0),z,row==4&&i==0?.036f:.017f,.018f,i==3,i==3?53:row==0?56:row==4?9:Min(9,(3-row)*3+i));
                }
                for(int i=0;i<13;i++)Key(-.211f+i*.021f+(i/4)*.009f,.064f,.017f,.014f,true);
                for(int i=1;i<3;i++)b.B("Ink",.167f+.017f*i,.029f,.061f,.008f,.002f,.004f,0);
            });
            b.Cable("Rubber",.0031f,V(.878f,Work+.015f,-.376f),V(.88f,Work+.014f,-.353f),
                 V(.79f,Work+.004f,-.3f),V(.696f,Work+.004f,-.32f),V(.665f,Work+.004f,-.183f),
                 V(.716f,Work+.004f,-.035f),V(.75f,Work+.004f,.14f),V(.817f,Work+.005f,.234f));
            Grommet(b,.817f,.234f,Work);
            b.At(V(1.292f,Work,-.405f),Q(0,14),()=>Mouse(b));
            b.Cable("Rubber",.003f,V(1.31f,.776f,-.334f),V(1.316f,.776f,-.303f),
                V(1.357f,.764f,-.227f),V(1.398f,.764f,-.112f),V(1.332f,.764f,.055f),
                V(1.374f,.764f,.15f),V(1.393f,.764f,.238f));
            Grommet(b,1.393f,.238f,Work);
            b.Save(parent,"Keyboard and wired mouse");
        }

        static void Grommet(B b,float x,float z,float y=0)
        {
            b.Turn("DarkMetal",V(x,y,z),18,(0,.022f),(.004f,.021f),(.004f,0));
            b.Hoop("Rubber",V(x,y+.004f,z),.015f,.002f,true);
        }

        static void Mouse(B b)
        {
            b.Shadow(0,.001f,0,.159f,.212f);
            // Continuous domed shell divided only at the two front paddles and wheel well.
            Vector3 Shell(float u,float v)
            {
                float a=(v-.5f)*PI;
                float r=.0355f*Pow(Max(0,Cos(a)),.63f)*(1-.078f*Sin(2*a));
                float crest=.032f*Pow(Max(0,Cos(a)),.58f)*(1-.28f*Sin(a));
                return V(-r*Cos(PI*u),.012f+crest*Pow(Max(0,Sin(PI*u)),.63f),.062f*Sin(a));
            }
            // Use matching rows at the shoulder and lower shell to avoid z-fighting on the rim.
            Vector3 Cap(float u,float v)
            {
                var point=Shell(1-u,v);
                return point+V(0,.0013f*Sin(PI*u),0);
            }
            b.Grid("Plastic",36,22,(u,v)=>Cap(u,v*.555f));
            b.Grid("Ink",36,1,(u,v)=>Cap(u,.555f+.009f*v));
            b.Grid("PlasticEdge",4,18,(u,v)=>Cap(.46f+u*.08f,.564f+.436f*v));
            for(int side=0;side<2;side++)
            {
                int edge=side;
                b.Grid("Plastic",16,18,(u,v)=>Cap(.54f*edge+u*.46f,.564f+.436f*v));
                Vector3 Lower(float u,float v)
                {
                    float row=u*41f;
                    float t=row<22 ? row*.555f/22 : row<23 ? .555f+(row-22)*.009f : .564f+(row-23)*.436f/18;
                    var pt=Cap(edge,t);
                    return V(pt.x*(1-.055f*v*v),.012f*(1-v),pt.z*(1-.027f*v*v));
                }
                b.Grid("PlasticEdge",41,4,Lower,null,null,true);
            }
            b.Orb("Rubber",V(0,.037f,.028f),.009f,.016f,.023f);
            for(int i=-3;i<=3;i++)b.Line("DarkMetal",.0005f,V(-.003f,.043f-i*i*.00027f,.028f+i*.002f),V(.003f,.043f-i*i*.00027f,.028f+i*.002f));
            b.Line("Ink",.005f,V(0,.016f,.057f),V(0,.016f,.074f));
            b.Orb("Rubber",V(0,.004f,0),.061f,.008f,.101f);
        }

        static void Fan(Transform parent)
        {
            var fan=Node(parent,"Table fan",V(1.316f,High,.397f),24);
            var b=new B();
            b.Turn("PlasticEdge",Vector3.zero,32,(0,0),(0,.121f),(.022f,.121f),(.035f,.11f),(.042f,.08f),(.045f,0));
            b.Turn("Plastic",Vector3.zero,28,(.037f,.085f),(.056f,.062f),(.081f,.041f),(.235f,.025f),(.259f,.032f),(.273f,.032f),(.275f,0));
            b.Hoop("PlasticEdge",V(0,.228f,0),.026f,.004f,true);

            b.Line("Rubber",.006f,V(0,.018f,.11f),V(0,.018f,.13f));
            b.Cable("Rubber",.0037f,V(0,.018f,.127f),V(.022f,.016f,.163f),V(.136f,.004f,.191f),V(.176f,.004f,.105f),V(.173f,.004f,.006f));
            Grommet(b,.173f,.006f);
            // The pedestal only touches the motor through a pivot and short saddle behind the guard.
            b.Line("Metal",.014f,V(-.043f,.268f,0),V(.043f,.268f,0));
            foreach(int side in new[]{-1,1})
            {
                b.B("PlasticEdge",side*.029f,.292f,.001f,.014f,.082f,.05f,.007f);
                b.Orb("Plastic",V(.042f*side,.268f,0),.016f,.042f,.041f);
            }
            b.At(V(0,.377f,-.154f),Q(-6),()=>{
                b.At(Vector3.zero,Q(90),()=>{
                    b.Turn("PlasticEdge",Vector3.zero,32,(.068f,0),(.068f,.047f),(.092f,.066f),(.189f,.062f),(.22f,.048f),(.22f,0));
                    b.Hoop("Metal",V(0,.19f,0),.061f,.004f,true);
                    b.Hoop("Plastic",V(0,.218f,0),.043f,.004f,true);
                });
                b.Line("Metal",.012f,V(0,0,.079f),V(0,0,-.042f));
                for(int i=0;i<12;i++)
                {
                    float a=PI*i/6;b.Line("DarkMetal",.0026f,V(Cos(a)*.019f,Sin(a)*.019f,.22f),V(Cos(a)*.037f,Sin(a)*.037f,.22f));
                }
                b.Orb("Plastic",V(0,.067f,.151f),.018f,.024f,.018f);
                b.Orb("PlasticEdge",V(0,0,-.009f),.089f,.089f,.058f);

                b.Hoop("PlasticEdge",Vector3.zero,.199f,.0055f);
                foreach(int s in new[]{-1,1})
                {
                    float Curve(float r)=>s*(.011f+.063f*(1-Pow(r/.199f,2)));
                    foreach(float r in new[]{.045f,.073f,.104f,.137f,.167f,.191f,.199f})
                        b.Hoop("Plastic",V(0,0,Curve(r)),r,.00185f,false,48);
                    for(int i=0;i<32;i++)
                    {
                        float a=2*PI*i/32;
                        b.Wire("PlasticEdge",.00155f,Enumerable.Range(0,8).Select(j=>{
                            float r=.038f+j*.023f;return V(Cos(a)*r,Sin(a)*r,Curve(r));
                        }).ToArray(),5);
                    }
                }
                b.Orb("Plastic",V(0,0,-.073f),.084f,.084f,.028f);
                b.Hoop("Gold",V(0,0,-.084f),.033f,.002f);
            });
            b.Save(fan,"Three blades and wire cage");
            var rotor=new B();
            for(int i=0;i<3;i++)rotor.At(Vector3.zero,Q(0,0,i*120+15),()=>{
                Vector3 Wing(float u,float v,float h)
                {
                    float a=.27f*u+(v-.5f)*(.58f+.32f*u);
                    float r=.024f+.153f*u-.029f*Pow(Abs(2*v-1),3)*Pow(u,4);
                    return V(Cos(a)*r,Sin(a)*r,-.002f+u*.022f*(v-.5f)+h);
                }
                foreach(int s in new[]{-1,1})
                    rotor.Grid("Plastic",10,8,(u,v)=>Wing(u,s>0?v:1-v,.003f*s));
                foreach(float t in new[]{0f,1f})rotor.Grid("PlasticEdge",10,1,(u,v)=>Wing(u,t,.006f*(v-.5f)),null,null,true);
                rotor.Grid("PlasticEdge",8,1,(u,v)=>Wing(1,u,.006f*(v-.5f)),null,null,true);
            });
            var disc=rotor.Save(fan,"Fan rotor",V(0,.377f,-.154f));
            disc.localRotation=Q(-6);
            FanPower(fan,disc);
        }
        static void Bell(Transform p)
        {
            var b=new B();
            b.Turn("Rubber",Vector3.zero,32,(0,0),(0,.084f),(.009f,.085f),(.016f,.083f),(.02f,.064f),(.02f,0));
            b.Turn("Chrome",Vector3.zero,40,(.017f,.059f),(.026f,.071f),(.031f,.069f));
            b.Grid("Chrome",40,13,(u,v)=>V(Cos(u*2*PI)*Cos(v*1.551f)*.069f,.031f+.056f*Sin(v*1.551f),-Sin(u*2*PI)*Cos(v*1.551f)*.069f));
            b.Hoop("DarkMetal",V(0,.027f,0),.069f,.003f,true);
            var bell=b.Save(p,"Call bell",V(-.53f,High,.396f));
            b=new B();
            b.Line("Metal",.007f,V(0,.071f,0),V(0,.106f,0));
            b.Orb("Chrome",V(0,.109f,0),.032f,.013f,.032f);
            var plunger=b.Save(bell,"Bell plunger");
            Solid(bell,V(0,.058f,0),V(.158f,.116f,.158f));
            bell.gameObject.AddComponent<ReceptionDeskControl>().Configure(ReceptionDeskControl.Device.Bell,plunger);
            b=new B();b.Shadow(0,.001f,0,.3f,.25f);
            b.Save(p,"Bell contact",bell.localPosition);
        }

        static void Lamp(Transform p)
        {
            var b=new B();
            b.Turn("Shade",Vector3.zero,36,(0,0),(0,.092f),(.009f,.094f),(.018f,.085f),(.027f,.039f),(.03f,0));
            b.Line("DarkMetal",.013f,V(0,.02f,0),V(0,.239f,0));b.Orb("Gold",V(0,.243f,0),.048f,.048f,.048f);
            b.Wire("Shade",.011f,Enumerable.Range(0,19).Select(i=>{
                float a=i*PI/36;return V(.131f*(1-Cos(a)),.245f+.218f*Sin(a),-.13f*(1-Cos(a)));
            }).ToArray());
            var head=V(.131f,.451f,-.13f);
            var tilt=Q(23,0,24);
            var lining=new B();
            b.At(head,tilt,()=>{
                b.Orb("DarkMetal",Vector3.zero,.057f,.07f,.057f);
                // Both skins follow the same sphere up to the neck. Use radial normals across the entire dome.
                var center=V(0,-.126f,0);
                void Dome(string material,float radius,bool inside)
                {
                    Vector3 Direction(float u,float v)
                    {
                        float a=2*PI*u, elevation=(inside?1-v:v)*Acos(.014f/radius);
                        return V(Cos(a)*Cos(elevation),Sin(elevation),-Sin(a)*Cos(elevation));
                    }
                    (inside?lining:b).Grid(material,48,20,(u,v)=>center+radius*Direction(u,v),
                        (u,v)=>inside?-Direction(u,v):Direction(u,v));
                }
                Dome("Shade",.113f,false);
                Dome("WarmLining",.108f,true);
                b.Turn("Paper",center,48,(0,.108f),(0,.113f));
                b.Hoop("Gold",center,.111f,.003f,true,48);
            });
            b.Cable("Rubber",.0034f,V(0,.014f,.08f),V(-.017f,.005f,.124f),V(.053f,.005f,.18f),V(.082f,.005f,.292f));
            b.Turn("DarkMetal",V(.082f,0,.292f),18,(0,.022f),(.004f,.02f),(.004f,0));
            b.Shadow(0,.001f,0,.369f,.295f);
            LampPower(b.Save(p,"Articulated desk lamp",V(-.538f,Work,-.19f)),head,tilt,lining);
        }
    }
}
