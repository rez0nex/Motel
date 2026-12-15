using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;
using static UnityEngine.Mathf;
using static Motel.Editor.MotelReceptionArt;
using static Motel.Editor.MotelBlockoutPlan;

namespace Motel.Editor
{
    public static partial class MotelReceptionSceneSetup
    {
        public static readonly Vector3 DeskPosition=V(DeskX,0,-13.6f);
        public static readonly Quaternion DeskRotation=Q(0,90);
        const float West=HallWest+.1f, South=HallSouth+.1f, East=5.90f, North=-10.90f;
        const float Work=.76f, High=1.09f;
        static Vector3 Desk(float x,float y,float z)=>DeskPosition+DeskRotation*V(x,y,z);
        static void Remove(Transform t){if(t!=null)Object.DestroyImmediate(t.gameObject);}
        static void Clear(Transform t){foreach(var child in t.Cast<Transform>().ToArray()) Remove(child);}
        static void Place(Transform t,Vector3 p,float yaw){t.SetPositionAndRotation(p,Q(0,yaw));t.localScale=Vector3.one;}
        static BoxCollider Hit(Transform t,Vector3 at,Vector3 size)
        {
            if(!t.TryGetComponent(out BoxCollider c))c=t.gameObject.AddComponent<BoxCollider>();
            c.center=at;c.size=size;return c;
        }

        [MenuItem("Motel/Update Reception Hall")]
        public static void UpdateCurrent()
        {
            var scene=SceneManager.GetActiveScene();
            if(EditorApplication.isPlayingOrWillChangePlaymode||scene.isDirty||scene.path!=MotelBlockoutSceneCreator.ScenePath)
                throw new Exception("Open saved MotelBlockout outside Play Mode.");
            var root=scene.GetRootGameObjects().Single(g=>g.name=="Motel Blockout").transform;
            var plan=MotelBlockoutPlan.Create();
            Prepare();
            foreach(var b in plan.Boxes.Where(b=>b.Name.StartsWith("Reception")||b.Name=="Service East Segment 0"||b.Name=="Service East Segment 1"))
            {
                var group=root.Find(b.Group);var t=group.Find(b.Name);
                if(t==null)
                {
                    t=GameObject.CreatePrimitive(PrimitiveType.Cube).transform;t.name=b.Name;t.SetParent(group,false);
                    t.GetComponent<Renderer>().sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/BlockoutMaterials/"+b.Material+".mat");
                    if(!b.Solid)Object.DestroyImmediate(t.GetComponent<Collider>());
                }
                t.localPosition=V(b.X,b.Y,b.Z);t.localScale=V(b.Width,b.Height,b.Depth);
            }
            var player=scene.GetRootGameObjects().Single(o=>o.GetComponent<FirstPersonController>()!=null);
            player.transform.position=V(plan.SpawnX,.05f,plan.SpawnZ);
            var v=new SerializedObject(root.GetComponentInChildren<VadimEvacuee>());
            var route=v.FindProperty("arrivalRoute");
            route.GetArrayElementAtIndex(route.arraySize-1).vector3Value=MotelVadimSceneSetup.Counter;
            v.FindProperty("checkInRoute").GetArrayElementAtIndex(0).vector3Value=MotelVadimSceneSetup.Counter;
            ((Transform)v.FindProperty("receptionPoint").objectReferenceValue).position=MotelVadimSceneSetup.Counter;
            v.ApplyModifiedPropertiesWithoutUndo();
            var entrance=plan.Doors.Single(d=>d.Name=="Main Entrance");
            MotelServiceDoorGeometry.Configure(root.Find("Doors/Main Entrance"),entrance);
            var savedKeys=root.GetComponentInChildren<RoomKeysPickup>(true);
            savedKeys.transform.SetParent(root.Find("Family Episode"),true);
            Remove(root.Find("Reception Hall"));
            Assemble(root);
            MotelServiceBlockUpdater.RefreshAccidentLights(root);
            Physics.SyncTransforms();
            EditorSceneManager.MarkSceneDirty(scene);
            if(!EditorSceneManager.SaveScene(scene))throw new IOException("Could not save MotelBlockout");
            AssetDatabase.SaveAssets();
        }

        public static void Create(Transform root){Prepare();Assemble(root);}
        static void Assemble(Transform root)
        {
            if(root.Find("Reception Hall")!=null)throw new Exception("Duplicate reception");
            var room=Node(root,"Reception Hall");
            var player=root.gameObject.scene.GetRootGameObjects().Single(o=>o.GetComponent<FirstPersonController>()!=null);
            player.GetComponentInChildren<Camera>().fieldOfView=62;
            // The capsule's rounded foot adds to the step offset. Keep sills passable without mounting furniture.
            player.GetComponent<CharacterController>().stepOffset=.065f;
            Remove(root.Find("Signs/Sign Main Entrance"));
            Shell(room,root);Entrance(room,root);Waiting(room);WaterCorner(room);WindowScenery(room);
            DeskFurniture(room,root,out var ledger,out var crt);
            BackWall(room,root,ledger,crt);
            foreach(var light in root.Find("Lighting").GetComponentsInChildren<Light>(true))
                if(light.type!=LightType.Directional && light.transform.position.z< -10.8f &&
                    light.transform.position.x>=HallWest && light.transform.position.x<=6 && light.transform.position.z>HallSouth)
                    light.gameObject.SetActive(false);
            Lamps(room,root);
            AssetDatabase.SaveAssets();
        }
        static void Frame(Batch b,float w,float h,float depth=.046f,float border=.042f,string wood="Wood")
        {
            foreach(int i in new[]{-1,1})
            {
                b.B(wood,i*(w+border)/2,0,0,border,h+border*2,depth,.008f);
                b.B(wood,0,i*(h+border)/2,0,w,border,depth,.008f);
                b.B("WoodEdge",i*(w+.006f)/2,0,-depth/2,.01f,h+.01f,.009f);
                b.B("WoodEdge",0,i*(h+.006f)/2,-depth/2,w,.01f,.009f);
            }
        }
        static void Shell(Transform room,Transform root)
        {
            var b=new Batch();float w=East-West,d=North-South,xc=(East+West)/2,zc=(North+South)/2;
            b.B("Tiles",xc,-.003f,zc,w,.014f,d,0);
            b.B("Plaster",West-.01f,1.4f,zc,.02f,2.8f,d,0);
            b.B("Plaster",(West+3.6f)/2,1.4f,North+.01f,3.6f-West,2.8f,.02f,0);
            void Left(float a,float c,float h1=0,float h2=2.8f)=>b.B("Plaster",(a+c)/2,(h1+h2)/2,South-.01f,c-a,h2-h1,.02f,0);
            Left(West,3.35f);Left(4.95f,East);Left(3.35f,4.95f,0,1.1f);Left(3.35f,4.95f,2.2f);
            void Front(float a,float c,float h1=0,float h2=2.8f)=>b.B("Plaster",East+.01f,(h1+h2)/2,(a+c)/2,.02f,h2-h1,c-a,0);
            Front(South,-16.05f);Front(-14.95f,-14.35f);Front(-12.85f,-12.25f);Front(-11.15f,North);
            Front(-14.35f,-12.85f,2.3f);
            foreach(float z in new[]{-15.5f,-11.7f}){Front(z-.55f,z+.55f,0,1.1f);Front(z-.55f,z+.55f,2.3f);}
            foreach(float h in new[]{.065f,.132f})
            {
                float a=h>.1f?.019f:.121f;
                b.B("DarkOak",xc,h,South+.02f,w,a,.04f);
                b.B("DarkOak",(West+3.6f)/2,h,North-.02f,3.6f-West,a,.04f);
                b.B("DarkOak",West+.02f,h,zc,.04f,a,d);
                b.B("DarkOak",East-.02f,h,(South-14.35f)/2,.04f,a,-14.35f-South);
                b.B("DarkOak",East-.02f,h,-11.875f,.04f,a,1.95f);
            }
            // Keep the edge falloff on the room side of the skirting.
            void Skirting(Vector3 end,Vector3 along,Vector3 inward)
            {
                b.Grid("Contact",1,1,(u,v)=>end+along*u+inward*v+Vector3.up*.005f,
                    (u,v)=>Vector3.up,(u,v)=>new Vector2(.64f+.36f*v,.5f),true);
            }
            Skirting(V(West,0,South),V(0,0,d),V(.42f,0,0));
            Skirting(V(East,0,North),V(0,0,-1.95f),V(-.34f,0,0));
            Skirting(V(East,0,South),V(0,0,4.15f),V(-.34f,0,0));
            Skirting(V(West,0,South),V(w,0,0),V(0,0,.4f));
            Skirting(V(West,0,North),V(3.6f-West,0,0),V(0,0,-.4f));
            b.B("DarkOak",3.55f,1.4f,North-.023f,.115f,2.8f,.096f);
            b.B("DarkOak",5.856f,1.4f,North-.023f,.103f,2.8f,.096f);
            b.B("Wood",4.76f,2.688f,North-.023f,2.28f,.213f,.096f);
            b.Save(room,"Warm lobby shell");
            Remove(root.Find("Ceilings/Reception Soffit"));
            var top=new Batch(); top.B("Plaster",xc,2.792f,zc,w,.016f,d,0);
            top.Save(root.Find("Ceilings"),"Reception Soffit");
            foreach(var opening in MotelBlockoutPlan.Create().Windows.Where(a=>a.Name.StartsWith("Reception")))
            {
                var glass=root.Find("Windows/"+opening.Name+" Glass");
                glass.GetComponent<Renderer>().sharedMaterial=Material("Rain");
                glass.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;
                // Keep the solid frame colliders. Cover the old proxy with rebated wood on both sides.
                foreach(Transform segment in glass.parent)
                    if(segment.name.StartsWith(opening.Name+" ")&&segment!=glass)segment.GetComponent<Renderer>().enabled=false;
                Window(room,glass.position,opening.AlongZ?90:180,opening.Width,opening.TopHeight-opening.SillHeight,
                    !opening.AlongZ?"Lounge":opening.Z< -13?"South":"North");
            }
        }

        static void Window(Transform room,Vector3 pos,float yaw,float w,float h,string id)
        {
            var b=new Batch();
            Frame(b,w-.12f,h-.12f,.189f,.066f,"Wood");
            b.B("Wood",0,0,0,.063f,h-.114f,.126f);
            b.B("WoodEdge",0,-h/2-.022f,-.114f,w+.19f,.048f,.255f,.011f);
            for(int side=-1;side<=1;side+=2)
            {
                float cw=w*.5f-.098f, cx=side*(w*.25f-.014f);
                b.At(V(cx,0,0),Quaternion.identity,()=>Frame(b,cw-.054f,h-.182f,.107f,.029f,"Wood"));
                foreach(int face in new[]{-1,1})
                {
                    float z=face*.014f;
                    b.B("Rubber",cx,h/2-.093f,z,cw-.053f,.009f,.014f);
                    b.B("Rubber",cx,-h/2+.093f,z,cw-.053f,.009f,.014f);
                    foreach(int edge in new[]{-1,1})
                        b.B("Rubber",cx+edge*(cw-.062f)*.5f,0,z,.009f,h-.18f,.014f);
                }
                // Visible sash pins and a small closing lever on the opening light.
                if(side>0)
                {
                    float x=w*.5f-.067f;
                    foreach(float y in new[]{h*.31f,-h*.31f})
                    {
                        b.Line("DarkMetal",.008f,V(x,y-.04f,-.063f),V(x,y+.04f,-.063f));
                        b.Hoop("BrassPlate",V(x,y,-.063f),.008f,.002f,true);
                    }
                    b.B("DarkMetal",.054f,0,-.061f,.029f,.083f,.017f);
                    b.Cable("Metal",.009f,V(.054f,.015f,-.065f),V(.054f,.015f,-.111f),V(.054f,-.085f,-.113f));
                }
            }
            b.Save(room,id+" rainy window",pos,yaw);
        }
        static void Picture(Transform room,int id,Vector3 at,float yaw,float width)
        {
            float height=width*.66f;
            var b=new Batch();Frame(b,width,height,.042f,.032f,"DarkOak");
            b.B("Paper",0,0,0,width,height,.019f);
            b.Print("Landscape"+id,0,0,-.010f,width-.034f,height-.034f);
            b.Save(room,"Landscape "+id,at,yaw);
        }
        static void Entrance(Transform room,Transform root)
        {
            var hinge=root.Find("Doors/Main Entrance");
            Remove(hinge.Find("Entrance leaf detail"));
            var panel=hinge.GetComponentInChildren<BoxCollider>().transform;
            panel.GetComponent<Renderer>().sharedMaterial=Material("DarkOak");
            foreach(string n in new[]{"Door Handle","Inside Handle"})if(hinge.Find(n)!=null)hinge.Find(n).gameObject.SetActive(false);
            var b=new Batch();
            foreach(int i in new[]{-1,1})
            {
                b.At(V(panel.localPosition.x,1.14f,panel.localPosition.z+i*(panel.localScale.z/2+.002f)),Q(0,i<0?0:180),()=>{
                    b.B("Wood",0,0,0,1.374f,2.207f,.01f);
                    Frame(b,1.26f,2.08f,.021f,.043f,"DarkOak");
                    float x=i<0?.524f:-.524f;
                    b.B("Metal",x,-.152f,-.018f,.068f,.226f,.034f,.012f);
                    b.Orb("Ink",V(x,-.207f,-.036f),.018f,.031f,.008f);
                    b.Line("Metal",.015f,V(x,-.105f,-.028f),V(x,-.105f,-.091f),V(x+i*.15f,-.105f,-.091f));
                    b.Orb("Gold",V(0,.35f,-.01f),.032f,.032f,.015f);
                });
            }
            // The moving half of each butt hinge is attached to the exterior face of the leaf.
            var jamb=new Batch();
            float pinZ=hinge.localPosition.x-6, pinX=-panel.localPosition.x;
            foreach(float h in new[]{.33f,1.14f,1.96f})
            {
                b.B("Metal",.023f,h,-.0027f,.038f,.129f,.004f,.001f);
                jamb.B("Metal",pinX-.021f,h,pinZ-.0027f,.035f,.129f,.004f,.001f);
                for(int knuckle=-2;knuckle<=2;knuckle++)
                {
                    bool moving=knuckle%2!=0;
                    var half=moving?b:jamb;
                    float y=h+knuckle*.026f;
                    var axis=V(moving?0:pinX,y,moving?0:pinZ);
                    half.Turn("Metal",axis,18,(-.0126f,0),(-.0126f,.0095f),(.0126f,.0095f),(.0126f,0));
                }
                jamb.Line("DarkMetal",.0059f,V(pinX,h-.066f,pinZ),V(pinX,h+.066f,pinZ));
                foreach(float dy in new[]{-.047f,0,.047f})
                {
                    b.Orb("DarkMetal",V(.03f,h+dy,-.0006f),.006f,.006f,.003f);
                    jamb.Orb("DarkMetal",V(pinX-.026f,h+dy,pinZ-.0006f),.006f,.006f,.003f);
                }
            }
            b.Save(hinge,"Entrance leaf detail");
            b=jamb;
            foreach(int i in new[]{-1,1})
            {
                b.B("DarkOak",i*.730f,1.14f,-.010f,.040f,2.28f,.192f,.0015f);
                b.B("Wood",i*.761f,1.16f,-.126f,.091f,2.32f,.048f,.009f);
                // Rebate hides the light leak when shut. The outside edge stops short of the hinge axis.
                b.B("Wood",i*.700f,1.14f,-.016f,.020f,2.28f,.033f,.001f);
                b.B("Rubber",i*.7f,1.14f,.002f,.011f,2.28f,.003f,0);
            }
            b.B("DarkOak",0,2.281f,0,1.55f,.038f,.21f);
            b.B("Wood",0,2.311f,-.126f,1.61f,.083f,.048f);
            b.B("Wood",0,2.253f,-.016f,1.383f,.02f,.033f);
            b.B("Metal",0,.008f,0,1.45f,.016f,.18f);
            Solid(Node(room,"Entry threshold",V(6,.008f,-13.6f),90),Vector3.zero,V(1.45f,.016f,.18f));
            Runner(room);
            b.B("Rubber",0,.008f,-.84f,1.59f,.008f,1.13f,.003f);
            b.B("Seam",0,.013f,-.84f,1.557f,.007f,1.097f,.003f);
            b.B("Mat",0,.0165f,-.84f,1.522f,.011f,1.06f,.005f);
            for(int j=0;j<2;j++)
            {
                float x=.766f+.007f*j,z=.535f+.007f*j;
                b.Line("Bag",.002f,V(x,.017f,-.84f-z),V(-x,.017f,-.84f-z),V(-x,.017f,-.84f+z),V(x,.017f,-.84f+z),V(x,.017f,-.84f-z));
            }
            const float sw=-1.071f;
            b.B("Plastic",sw,1.121f,-.112f,.096f,.12f,.026f,.009f);
            b.B("Ink",sw,1.121f,-.126f,.068f,.087f,.006f);
            b.At(V(sw,1.121f,-.133f),Q(-6),()=>b.B("Ivory",0,0,0,.061f,.079f,.012f));
            b.Save(room,"Entry casing and threshold",V(6,0,-13.6f),90);
            b=new Batch();Frame(b,.565f,.758f);
            b.Print("HouseRules",0,0,-.009f,.565f,.758f);
            b.Save(room,"House rules",V(East-.033f,1.56f,-16.75f),90);
            b=new Batch();
            b.B("DarkOak",0,0,0,.96f,.177f,.047f,.012f);
            for(int i=0;i<5;i++)
            {
                float x=(i-2)*.185f;
                b.B("Metal",x,0,-.032f,.04f,.092f,.022f);
                b.Line("DarkMetal",.011f,V(x,.11f,-.099f),V(x,.08f,-.09f),V(x,.04f,-.036f),V(x,-.059f,-.045f),V(x,-.076f,-.096f),V(x,-.04f,-.112f));
                b.Orb("Gold",V(x,.113f,-.099f),.029f,.029f,.029f);
            }
            b.Save(room,"Five coat hooks",V(1.09f,1.68f,South+.026f),180);
            b=new Batch();
            for(int i=-5;i<=5;i++)
            {
                b.B("Radiator",.084f*i,0,0,.062f,.63f,.126f,.024f);
                b.B("Radiator",.084f*i,0,-.074f,.046f,.592f,.028f,.013f);
            }
            foreach(int i in new[]{-1,1})b.Line("Metal",.023f,V(-.54f,.24f*i,.18f),V(-.54f,.24f*i,0),V(.54f,.24f*i,0),V(.54f,.24f*i,.18f));
            var radiator=b.Save(room,"Section radiator",V(East-.147f,.538f,-11.7f),90);
            var sideRadiator=Object.Instantiate(radiator,room,false);
            sideRadiator.name="Waiting room radiator";
            Place(sideRadiator,V(1.11f,.493f,South+.147f),180);
            foreach(var r in new[]{radiator,sideRadiator})Solid(r,V(0,0,0),V(.975f,.63f,.18f));
            Picture(room,0,V(2.36f,1.69f,South+.031f),180,.78f);
            Picture(room,1,V(West+.03f,1.94f,-12.27f),-90,.77f);
            Picture(room,2,V(West+.03f,1.34f,-12.25f),-90,.52f);
            Picture(room,3,V(1.88f,1.65f,North-.033f),0,.86f);
            Picture(room,4,V(East-.033f,1.68f,-17.84f),90,.65f);
            b=new Batch();
            foreach(float x in new[]{-.055f,.055f})
            {
                b.B("Plastic",x,0,0,.1f,.10f,.025f);
                foreach(int i in new[]{-1,1})b.Orb("Ink",V(x+.012f*i,0,-.013f),.008f,.008f,.006f);
            }
            b.Save(room,"Wall sockets",V(.21f,.31f,South+.016f),180);
        }

        static void BackWall(Transform room,Transform root,Renderer ledger,Renderer crt)
        {
            Credenza(room);
            BuildPaper(root);
            var board=Node(room,"Key rack",V(West+.062f,1.564f,-13.74f),-90);
            var b=new Batch();
            Frame(b,1.67f,.99f,.115f,.047f,"DarkOak");
            b.B("DarkOak",0,0,.014f,1.67f,.99f,.03f);
            b.B("Wood",0,0,-.05f,1.662f,.026f,.106f);
            foreach(float y in new[]{-.487f,.487f})b.B("Wood",0,y,-.051f,1.682f,.024f,.111f);
            for(int i=-2;i<=2;i++)b.B("Wood",i*.412f,0,-.044f,.022f,.963f,.093f);
            b.At(V(0,.633f,0),Quaternion.identity,()=> {
                b.B("Wood",0,0,.023f,.507f,.158f,.071f,.01f);
                b.Print("OfficeSign",0,0,-.015f,.469f,.132f);
                foreach(int end in new[]{-1,1})b.Orb("Metal",V(end*.217f,0,-.017f),.01f,.01f,.007f);
            });
            var keys=new GameObject[8];Transform master=null;
            var book=root.GetComponentInChildren<GuestRegister>(true);
            ReceptionKey pickup=null;
            for(int i=0;i<8;i++)
            {
                float x=(i%4-1.5f)*.412f, y=i<4?.259f:-.234f;
                b.B("Wood",x,y-.007f,-.01f,.386f,.452f,.018f);
                b.B("BrassPlate",x,y+.145f,-.026f,.154f,.111f,.013f,.006f);
                foreach(int side in new[]{-1,1})b.Orb("Metal",V(x+side*.062f,y+.145f,-.033f),.01f,.01f,.006f);
                b.Orb("BrassPlate",V(x,y+.027f,-.021f),.046f,.046f,.016f);
                b.Cable("Gold",.006f,V(x,y+.027f,-.021f),V(x,y+.019f,-.072f),V(x,y+.019f,-.093f),V(x,y+.047f,-.098f));
                var number=Node(board,"Hook "+(i+1),V(x,y+.145f,-.035f));
                MotelLoopSceneSetup.Text(number,"Enamel number",(i+1).ToString(),.088f,.081f,new Color(.11f,.07f,.04f));
                var slot=Node(board,"Room "+(i+1),V(x,y-.017f,-.074f));
                if(i==1)pickup=slot.gameObject.AddComponent<ReceptionKey>();
                if(master==null)
                {
                    var k=new Batch();KeyModel(k);
                    master=k.Save(slot,"Brass room key");
                    keys[i]=master.gameObject;
                }
                else keys[i]=Object.Instantiate(master.gameObject,slot,false);
                keys[i].name="Key "+(i+1);
            }
            b.Save(board,"Hooks and cabinet");
            var hit=Solid(pickup.transform,V(0,-.048f,0),V(.179f,.28f,.082f));
            pickup.Configure(root.GetComponentInChildren<VadimEvacuee>(true),book,keys,hit,
                ledger,Material("Ledger1"),crt,Material("Terminal1"));
            SpareKeys(room,root);
            EditorUtility.SetDirty(book);
            EditorUtility.SetDirty(root.GetComponentInChildren<VadimEvacuee>(true));
        }
        static void KeyModel(Batch b)
        {
            b.Hoop("Gold",Vector3.zero,.041f,.0036f);
            b.At(V(0,-.065f,0),Q(0,27,-4),()=>{
                b.Hoop("Gold",Vector3.zero,.028f,.009f);
                b.B("Gold",0,-.072f,0,.018f,.099f,.012f);
                b.B("Gold",0,-.044f,0,.042f,.013f,.016f);
                b.B("Worn",-.003f,-.081f,-.006f,.003f,.075f,.002f,0);
                for(int j=0;j<4;j++)b.B("Gold",.012f,-.114f+j*.011f,0,j%2==0?.026f:.017f,.009f,.009f,.001f);
            });
        }

        static Light Bulb(Transform parent,Vector3 at,float intensity,float range,Color tint,bool shadow)
        {
            var t=Node(parent,"Warm pool",at);
            var l=t.gameObject.AddComponent<Light>();l.type=LightType.Point;l.color=tint;
            l.intensity=intensity;l.range=range;l.shadowStrength=.65f;l.shadowBias=.028f;l.shadowNormalBias=.21f;
            l.shadows=shadow?LightShadows.Soft:LightShadows.None;
            l.shadowResolution=LightShadowResolution.Medium;
            t.gameObject.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalLightData>();
            return l;
        }
        static void Lamps(Transform room,Transform root)
        {
            var ceiling=root.Find("Ceilings/Reception Soffit");
            var b=new Batch();b.Turn("DarkMetal",Vector3.zero,40,(-.095f,0),(-.095f,.177f),(-.077f,.198f),(-.06f,.2f),(-.055f,.17f),(-.035f,.17f),(-.028f,.228f),(0,.228f),(0,0));
            b.Turn("Tube",Vector3.zero,40,(-.184f,0),(-.179f,.06f),(-.153f,.131f),(-.125f,.162f),(-.094f,.177f));
            b.Hoop("Gold",V(0,-.085f,0),.194f,.006f,true);
            b.Orb("DarkMetal",V(0,-.181f,0),.055f,.024f,.055f);
            var master=b.Save(ceiling,"Frosted ceiling bowl");
            int idx=0;
            // Each bowl is centred on its quarter of the finished hall.
            foreach(float u in new[]{.25f,.75f})foreach(float v in new[]{.25f,.75f})
            {
                Vector3 p=V(Lerp(West,East,u),2.781f,Lerp(South,North,v));
                var fixture=idx==0?master:Object.Instantiate(master,ceiling,false);
                fixture.localPosition=p;
                var light=Bulb(room,p+V(0,-.254f,0),2.75f,6.35f,new Color(1,.80f,.58f),true);
                light.name="Ceiling light "+(++idx);
                light.type=LightType.Spot;
                light.spotAngle=150;light.innerSpotAngle=104;
                light.transform.localRotation=Q(90);
                light.shadowStrength=.53f;
                var spill=Bulb(room,p+V(0,-.705f,0),.46f,3.8f,light.color,false);
                spill.name="Ceiling bounce "+idx;
            }
            b=new Batch();b.Orb("DarkMetal",Vector3.zero,.056f,.262f,.256f);
            b.Orb("Tube",V(-.065f,0,0),.208f,.173f,.238f);
            b.Hoop("Gold",V(-.068f,.005f,0),.122f,.012f,true);
            b.Save(room,"Glass wall light",V(East-.018f,2.22f,-16.75f));
            Bulb(room,V(East-.38f,2.21f,-16.75f),.48f,2.45f,new Color(1,.74f,.51f),false);
        }
    }
}
