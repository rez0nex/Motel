using static UnityEngine.Mathf;
using UnityEngine;
using static Motel.Editor.MotelReceptionArt;
using B=Motel.Editor.MotelReceptionArt.Batch;

namespace Motel.Editor
{
    public static partial class MotelReceptionSceneSetup
    {
        static void BuildPaper(Transform root)
        {
            var plan=root.GetComponentInChildren<MotelFloorPlan>(true);
            var map=plan.transform;
            Clear(map); Place(map,V(West+.04f,1.66f,-15.49f),-90);
            if(map.TryGetComponent(out BoxCollider old)) Object.DestroyImmediate(old);
            var board=new B();
            Frame(board,1.402f,1.07f,.06f,.042f,"DarkOak");
            board.B("PaperBack",0,0,.005f,1.4f,1.064f,.035f);
            board.Print("Floorplan",0,0,-.015f,1.4f,1.064f);
            foreach(float x in new[]{-.662f,.662f})
                board.Orb("BrassPlate",V(x,.491f,-.016f),.016f,.016f,.008f);
            board.Save(map,"Glazed building plan");
            // A separate printed inset is folded against the unglazed sheet. Winding is reversed on its back.
            var b=new B();
            b.Grid("Passage",MotelFloorPlan.Columns,MotelFloorPlan.Strips,(u,v)=>MotelFloorPlan.Point(u,v,0,false),null,
                (u,v)=>new Vector2(u,1-v));
            b.Grid("PaperReverse",MotelFloorPlan.Columns,MotelFloorPlan.Strips,(u,v)=>MotelFloorPlan.Point(1-u,v,0,true),null,(u,v)=>new Vector2(1-u,v));
            for(int i=0;i<2;i++)
                b.Grid("Paper",1,MotelFloorPlan.Strips,(u,v)=>MotelFloorPlan.Point(i,v,0,u>.5f),
                    (u,v)=>i==0?Vector3.left:Vector3.right,null,true);
            b.Grid("Paper",MotelFloorPlan.Columns,1,(u,v)=>MotelFloorPlan.Point(u,1,0,v>.5f),(u,v)=>Vector3.up,null,true);
            var paper=b.Save(map,"Curled evacuation inset").GetComponent<MeshFilter>();
            if(!map.TryGetComponent(out MeshCollider hit))hit=map.gameObject.AddComponent<MeshCollider>();
            hit.sharedMesh=null;
            hit.sharedMesh=paper.sharedMesh;
            plan.BindPaper(root.GetComponentInChildren<MotelLoopController>(),paper,hit);
        }

        static void Credenza(Transform room)
        {
            var b=new B();
            b.Shadow(0,.006f,-.21f,5.55f,.81f);
            b.B("Wood",0,.875f,-.012f,4.2f,.058f,.568f,.012f);
            b.B("DarkOak",0,.045f,0,4.036f,.082f,.455f);
            b.B("Wood",0,.092f,0,4.125f,.025f,.502f);
            b.B("DarkOak",0,.477f,.244f,4.12f,.737f,.021f);
            b.B("Wood",0,.616f,0,4.126f,.019f,.49f);
            for(int i=0;i<8;i++)
                b.B("Wood",(i-3.5f)*.584f,.475f,0,.026f,.742f,.502f);
            var c=Node(room,"Back office credenza",V(West+.279f,0,-13.94f),-90);
            Solid(c,V(0,.45f,.008f),V(4.14f,.895f,.51f));
            for(int i=-3;i<=3;i++)
            {
                float x=i*.584f;
                // 584 mm centres with a 3 mm reveal between faces, including the double-height doors.
                Drawer(c,x,.7315f,-.267f,.223f,i+4,false);
                if(i%2!=0)
                {
                    for(int j=0;j<2;j++)
                        Drawer(c,x,.233f+j*.257f,-.267f,.254f,8+(i+3)+j,false);
                    continue;
                }
                b.B("Wood",x,.342f,-.003f,.557f,.018f,.46f);
                if(i==0)
                {
                    for(int j=0;j<4;j++) b.B("Paper",x-.061f,.376f+j*.05f,-.014f,.348f,.05f,.278f,.022f);
                    b.B("Ivory",x,.165f,-.034f,.318f,.121f,.214f,.013f);
                    b.B("File",x,.224f,-.034f,.157f,.004f,.035f);
                }
                else
                {
                    for(int j=0;j<5;j++)
                    {
                        float a=x+.21f-.069f*j;
                        b.B(j%3==0?"File":j%3==1?"RedBinder":"Binding",a,.217f,-.02f,.065f,.225f,.286f);
                        b.B("Paper",a,.25f,-.165f,.04f,.092f,.004f);
                        b.Orb("Metal",V(a,.153f,-.167f),.022f,.022f,.005f);
                    }
                    if(i==2) Stack(b,x+.076f,.351f,-.046f,3,2);
                }
                var d=new B();
                d.B("Wood",.2825f,0,.0155f,.581f,.511f,.026f,.002f);
                d.Pull(.46f,.113f,.0025f,.126f);
                foreach(float y in new[]{-.157f,.157f})
                {
                    d.B("BrassPlate",.028f,y,.001f,.049f,.044f,.006f);
                    d.Line("Metal",.0055f,V(0,y-.042f,0),V(0,y+.042f,0));
                }
                var leaf=d.Save(c,"Cupboard "+(i+3),V(x-.2825f,.3615f,-.2825f),0,"Credenza hinged door");
                var panel=Solid(leaf,V(.2825f,0,.0155f),V(.581f,.511f,.026f));
                Solid(leaf,V(.46f,.113f,-.0175f),V(.15f,.033f,.042f));
                leaf.gameObject.AddComponent<ReceptionCompartment>().Configure(panel,0);
            }
            b.Save(c,"Back office credenza");
        }

        static void Stack(B b,float x,float y,float z,int count,int style)
        {
            for(int i=0;i<count;i++)
            {
                float h=style==2?.048f:.023f;
                b.At(V(x,y+h*i,z),Q(0,(i-1)*3),()=>{
                    float w=.228f+i*.006f;
                    string color=(i+style)%3==0?"File":(i+style)%3==1?"Binding":"RedBinder";
                    b.B(color,0,.002f,0,w,.004f,.294f);
                    b.B("Paper",0,h/2,0,w-.012f,h-.008f,.284f);
                    b.B(color,0,h-.002f,0,w,.004f,.294f);
                    b.B(color,-w/2+.003f,h/2,0,.007f,h,.294f);
                    b.Print(style==1?"Magazine1":"Newspaper",0,h+.0005f,0,w-.02f,.274f,true);
                });
            }
        }

        static void Drawer(Transform owner,float x,float y,float z,float h,int slot,bool desk)
        {
            float depth=desk?.493f:.442f,width=desk?.553f:.581f;
            float bottom=-h*.5f+.025f;
            var b=new B();
            b.B("Wood",0,0,0,width,h,.026f,.002f);
            b.Pull(0,.009f,-.013f,.152f);
            b.B("WoodEdge",0,bottom,.013f+depth/2,.521f,.014f,depth);
            b.B("Wood",0,.002f,.004f+depth,.491f,h-.05f,.018f);
            foreach(float side in new[]{-1,1})
            {
                b.B("Wood",side*.254f,.003f,.013f+depth/2,.016f,h-.05f,depth);
                b.B("Metal",side*.264f,bottom+.036f,.019f+depth/2,.006f,.024f,depth-.037f);
                b.B("DarkMetal",side*.269f,bottom+.036f,.041f+depth/2,.004f,.013f,depth-.066f);
            }
            string id=(desk?"Counter ":"Credenza ")+(h>.24f?"deep tray":"shallow tray");
            var drawer=b.Save(owner,(desk?"Desk drawer ":"Archive drawer ")+slot,V(x,y,z),0,id);
            var panel=Solid(drawer,Vector3.zero,V(width,h,.026f));
            Solid(drawer,V(0,.009f,-.031f),V(.177f,.034f,.039f));
            Solid(drawer,V(0,bottom,.013f+depth/2),V(.526f,.017f,depth));
            foreach(float s in new[]{-1,1})Solid(drawer,V(s*.254f,.003f,.013f+depth/2),V(.016f,h-.05f,depth));
            drawer.gameObject.AddComponent<ReceptionCompartment>().Configure(panel,desk?.401f:.363f);
            if(slot%4==0||desk&&slot==1)return;
            b=new B();
            if(slot%4==1)
            {
                b.B("Ivory",-.073f,.048f,.184f,.214f,.096f,.137f,.012f);
                b.B("File",-.073f,.096f,.184f,.147f,.004f,.027f);
                b.B("Paper",-.072f,.1f,.181f,.114f,.006f,.012f);
                b.B("RedBinder",.152f,.014f,.271f,.147f,.028f,.181f);
                b.B("Paper",.159f,.029f,.266f,.114f,.003f,.153f);
                for(int i=0;i<9;i++)b.B("PlasticEdge",.159f,.031f,.216f+.012f*i,.091f,.001f,.002f,0);
                for(int i=0;i<4;i++)b.Line(i%2==0?"File":"Binding",.005f,V(.052f+i*.035f,.005f,.062f),V(.063f+i*.032f,.005f,.18f));
            }
            else Stack(b,slot%4==2?-.092f:.085f,0,.212f,2,slot%4==2?1:2);
            b.Save(drawer,"Contents",id:"Tray contents "+slot%4,at:V(0,bottom+.007f,0));
        }

        static void SpareKeys(Transform room,Transform root)
        {
            var drawer=room.Find("ReceptionDesk/Desk drawer 1").GetComponent<ReceptionCompartment>();
            var keys=root.GetComponentInChildren<RoomKeysPickup>(true);
            var spare=keys.transform;
            Clear(spare);
            spare.SetParent(drawer.transform,false);
            spare.SetLocalPositionAndRotation(V(-.033f,-.0645f,.228f),Quaternion.identity);
            spare.localScale=Vector3.one;
            Hit(spare,V(.016f,.015f,-.033f),V(.198f,.035f,.199f));
            keys.PlaceInside(drawer);
            var b=new B();
            b.Hoop("Chrome",V(0,.018f,.029f),.038f,.0028f,true);
            for(int i=-1;i<=1;i++)
            {
                float a=i*.89f;
                b.At(V(.037f*Sin(a),.013f,.029f-.037f*Cos(a)),Q(0,-i*43),()=>{
                    string metal=i==0?"Chrome":"Gold";
                    b.At(Vector3.zero,Q(0,90,25),()=>b.Hoop(metal,Vector3.zero,.011f,.0033f));
                    b.B(metal,0,-.004f,-.011f,.012f,.009f,.01f);
                    b.B(metal,0,-.006f,-.021f,.031f,.009f,.018f);
                    b.B(metal,0,-.009f,-.058f,.012f,.006f,.059f);
                    b.B("DarkMetal",0,-.0056f,-.055f,.002f,.001f,.05f,0);
                    for(int j=0;j<4;j++)b.B(metal,.008f,-.009f,-.065f-j*.006f,.005f+(j%2)*.006f,.006f,.005f,.001f);
                });
            }
            b.Save(spare,"Administrator ring");
        }
    }
}
