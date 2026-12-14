using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;
using static Motel.Editor.MotelReceptionArt;

namespace Motel.Editor
{
    public static class MotelReceptionSceneSetup
    {
        private const string Base="Assets/_Project/ArtTests/ReceptionDesk/Prefabs/";
        public static readonly Vector3 DeskPosition=new Vector3(3,0,-13.6f);
        public static readonly Quaternion DeskRotation=Quaternion.Euler(0,90,0);
        public static Vector3 At(float x,float y,float z)=>new Vector3(x,y,z-18);
        [MenuItem("Motel/Update Reception Hall")]
        public static void UpdateCurrent()
        {
            var scene=SceneManager.GetActiveScene();
            if(EditorApplication.isPlayingOrWillChangePlaymode||scene.isDirty||scene.path!=MotelBlockoutSceneCreator.ScenePath)throw new Exception("Open saved MotelBlockout outside Play Mode.");
            var root=scene.GetRootGameObjects().Single(g=>g.name=="Motel Blockout").transform;
            foreach(var b in MotelBlockoutPlan.Create().Boxes.Where(b=>b.Name.StartsWith("Reception")||b.Name=="Service East Segment 0"||b.Name=="Service East Segment 1"))
            {
                var group=root.Find(b.Group);var t=group.Find(b.Name);
                if(t==null){t=GameObject.CreatePrimitive(PrimitiveType.Cube).transform;t.name=b.Name;t.SetParent(group,false);t.GetComponent<Renderer>().sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/BlockoutMaterials/"+b.Material+".mat");if(!b.Solid)Object.DestroyImmediate(t.GetComponent<Collider>());}
                t.localPosition=new Vector3(b.X,b.Y,b.Z);t.localScale=new Vector3(b.Width,b.Height,b.Depth);
            }
            foreach(string name in new[]{"Reception Counter","Reception Countertop","Reception Front Panel","Reception Monitor"})
            {var old=root.Find("Furniture/"+name);if(old!=null){if(old.GetComponentsInChildren<MonoBehaviour>().Length>0)throw new Exception("Unexpected interactive on "+name);Object.DestroyImmediate(old.gameObject);}}
            var previous=root.Find("Reception Hall");if(previous!=null)Object.DestroyImmediate(previous.gameObject);
            Create(root);MotelServiceBlockUpdater.RefreshAccidentLights(root);Physics.SyncTransforms();
            EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
            Directory.CreateDirectory("Logs/ReceptionHall");File.WriteAllText("Logs/ReceptionHall/Update.txt","SAVED: reception 5.84 x 7.04 m inside; south facade -18; existing start/entrance/corridor/arrival points preserved.\n");
        }
        public static void Create(Transform root)
        {
            if(root.Find("Reception Hall")!=null)throw new Exception("Reception already exists.");Prepare();
            var room=Node(root,"Reception Hall");room.position=At(0,0,0);
            ShellFinish(room,root);CreateDesk(room,root);WaitingArea(room,root);BackWall(room,root);EntryDetails(room);
            foreach(var light in root.Find("Lighting").GetComponentsInChildren<Light>(true))
                if(light.type!=LightType.Directional&&light.transform.position.x>=0&&light.transform.position.x<=6&&light.transform.position.z< -10.8f&&light.transform.position.z> -18)light.gameObject.SetActive(false);
            for(int i=0;i<2;i++)CeilingLight(room,new Vector3(1.55f+i*2.8f,2.70f,4.4f));
            WallLamp(room,new Vector3(5.86f,2.30f,1.0f));
            AssetDatabase.SaveAssets();
        }
        private static void ShellFinish(Transform p,Transform root)
        {
            Box(p,"Beige Tile Floor",new Vector3(3,.012f,3.6f),new Vector3(5.83f,.024f,7.03f),"Tiles",0);
            Box(p,"Flat Administrator Back Wall",new Vector3(.09f,1.4f,3.6f),new Vector3(.018f,2.78f,7.03f),"Plaster",0);
            // North wall stops before the existing opening into the service corridor.
            Box(p,"North Plaster",new Vector3(1.80f,1.4f,7.11f),new Vector3(3.44f,2.78f,.018f),"Plaster",0);
            void South(float a,float b,float low,float high)=>Box(p,"South Plaster",new Vector3((a+b)/2,(low+high)/2,.09f),new Vector3(b-a,high-low,.018f),"Plaster",0);
            South(.08f,3.9f,0,2.78f);South(5.5f,5.92f,0,2.78f);South(3.9f,5.5f,0,1.1f);South(3.9f,5.5f,2.2f,2.78f);
            void East(float a,float b,float low,float high)=>Box(p,"Entrance Plaster",new Vector3(5.91f,(low+high)/2,(a+b)/2),new Vector3(.018f,high-low,b-a),"Plaster",0);
            East(.08f,1.95f,0,2.78f);East(3.05f,3.65f,0,2.78f);East(5.15f,5.75f,0,2.78f);East(6.85f,7.12f,0,2.78f);
            foreach(float z in new[]{2.5f,6.3f}){East(z-.55f,z+.55f,0,1.1f);East(z-.55f,z+.55f,2.3f,2.78f);}
            East(3.65f,5.15f,2.3f,2.78f);
            Box(p,"West Wood Skirting",new Vector3(.13f,.07f,3.6f),new Vector3(.055f,.11f,7.03f),"Wood");Box(p,"South Wood Skirting",new Vector3(3,.07f,.13f),new Vector3(5.83f,.11f,.055f),"Wood");
            Box(p,"North Wood Skirting",new Vector3(1.8f,.07f,7.07f),new Vector3(3.44f,.11f,.055f),"Wood");
            foreach(var segment in new[]{new Vector2(.08f,3.65f),new Vector2(5.15f,7.12f)})Box(p,"Entrance Wood Skirting",new Vector3(5.87f,.07f,(segment.x+segment.y)/2),new Vector3(.055f,.11f,segment.y-segment.x),"Wood");
            var old=root.Find("Ceilings/Reception Soffit");if(old!=null)Object.DestroyImmediate(old.gameObject);
            var ceiling=Node(root.Find("Ceilings"),"Reception Soffit");ceiling.position=p.position;
            Box(ceiling,"Fine Plaster Ceiling",new Vector3(3,2.78f,3.6f),new Vector3(5.84f,.025f,7.04f),"Plaster",0);
            foreach(float z in new[]{2.5f,6.3f})
            {
                var frame=Node(p,"Entry Window Wood Surround",new Vector3(5.88f,1.7f,z));frame.localRotation=Quaternion.Euler(0,90,0);Frame(frame,1.19f,1.29f,"Wood");
                Box(frame,"Cross Mullion",Vector3.zero,new Vector3(1.1f,.035f,.055f),"Wood");Box(frame,"Vertical Mullion",Vector3.zero,new Vector3(.035f,1.2f,.055f),"Wood");
            }
            var south=Node(p,"Waiting Area Window Wood Surround",new Vector3(4.7f,1.65f,.12f));south.localRotation=Quaternion.Euler(0,180,0);Frame(south,1.69f,1.19f,"Wood");
            Box(south,"Window Mullion",Vector3.zero,new Vector3(.04f,1.1f,.055f),"Wood");
        }
        private static void Frame(Transform p,float width,float height,string mat)
        {foreach(float x in new[]{-width/2,width/2})Box(p,"Frame Jamb",new Vector3(x,0,0),new Vector3(.055f,height+.055f,.065f),mat);foreach(float y in new[]{-height/2,height/2})Box(p,"Frame Rail",new Vector3(0,y,0),new Vector3(width,.055f,.065f),mat);}
        private static void CreateDesk(Transform room,Transform root)
        {
            Directory.CreateDirectory(Folder+"/Prefabs");
            var template=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Base+"ReceptionDesk.prefab"));
            PrefabUtility.UnpackPrefabInstance(template,PrefabUnpackMode.Completely,InteractionMode.AutomatedAction);template.name="Reception Desk";
            GameObject deskAsset;
            try
            {
                var p=template.transform;Object.DestroyImmediate(p.Find("Guest lip").gameObject);
                Box(p,"Raised Guest Countertop",new Vector3(0,1.15f,.30f),new Vector3(2.95f,.065f,.46f),"Wood",.016f);
                Box(p,"Solid Guest Upper Fascia",new Vector3(0,1.073f,.505f),new Vector3(2.86f,.155f,.045f),"Wood",.009f);
                Box(p,"Leather Writing Pad",new Vector3(0,1.054f,-.20f),new Vector3(1.12f,.010f,.56f),"Leather",.009f);
                p.Find("Open Guest Register").localPosition=new Vector3(0,1.067f,-.20f);
                foreach(string pen in new[]{"Blue pen","Pen tip"})p.Find(pen).localPosition+=Vector3.up*.012f;
                p.Find("Beige desk fan").localPosition=new Vector3(1.04f,1.183f,.24f);
                var guard=p.Find("Beige desk fan/Fan guard");
                foreach(Transform bar in guard.Cast<Transform>().Where(t=>t.name.StartsWith("Front guard bar")).ToArray())Object.DestroyImmediate(bar.gameObject);
                foreach(float radius in new[]{.065f,.12f,.18f,.236f})Ring(guard,"Concentric Guard Wire",new Vector3(0,0,-.056f),radius,.0024f,"Metal",Quaternion.identity);
                for(int i=0;i<20;i++){float a=i*Mathf.PI*2/20;Vector3 d=new Vector3(Mathf.Cos(a),Mathf.Sin(a),0);Rod(guard,"Radial Guard Wire",d*.06f+Vector3.back*.056f,d*.236f+Vector3.back*.056f,.0024f,"Metal");}
                p.Find("Aloe in cheap pot").localPosition=new Vector3(-1.08f,1.183f,.24f);
                p.Find("Guest service bell").localPosition=new Vector3(-.47f,1.183f,.33f);
                var paper=p.Find("Crumpled guest note");if(paper!=null)paper.localPosition+=new Vector3(-.12f,.067f,.01f);
                Box(p,"Guest Toe Plinth",new Vector3(0,.055f,.45f),new Vector3(2.80f,.105f,.075f),"Wood");
                for(int i=0;i<3;i++)
                {
                    var panel=Node(p,"Decorative Guest Panel "+i,new Vector3((i-1)*.88f,.54f,.444f));
                    Box(panel,"Recessed Field",Vector3.zero,new Vector3(.80f,.73f,.025f),"Wood");
                    foreach(float x in new[]{-.40f,.40f})Box(panel,"Panel Moulding",new Vector3(x,0,.023f),new Vector3(.034f,.76f,.03f),"WoodEdge");
                    foreach(float y in new[]{-.37f,.37f})Box(panel,"Panel Moulding",new Vector3(0,y,.023f),new Vector3(.80f,.034f,.03f),"WoodEdge");
                }
                // Open shelf beneath the raised counter, leaving the original leg opening free.
                foreach(float x in new[]{-.88f,0,.88f})Box(p,"Shelf Divider",new Vector3(x,1.10f,.27f),new Vector3(.028f,.10f,.36f),"Wood");
                Phone(p);deskAsset=PrefabUtility.SaveAsPrefabAsset(template,Folder+"/Prefabs/ReceptionDesk.prefab");
            }finally{Object.DestroyImmediate(template);}
            var desk=(GameObject)PrefabUtility.InstantiatePrefab(deskAsset);desk.name="Reception Desk";desk.transform.SetParent(room,false);desk.transform.SetPositionAndRotation(DeskPosition,DeskRotation);
            var seat=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Base+"OfficeChair.prefab"));seat.name="Reception Office Chair";seat.transform.SetParent(room,false);seat.transform.SetPositionAndRotation(new Vector3(1.90f,0,-13.0f),Quaternion.Euler(0,-75,0));
            seat.transform.Find("Upholstered back").gameObject.SetActive(false);Box(seat.transform,"High Reception Chair Back",new Vector3(0,.90f,.23f),new Vector3(.52f,.70f,.12f),"BlackFabric",.045f);
            var register=root.GetComponentInChildren<GuestRegister>(true);var book=desk.transform.Find("Open Guest Register");
            foreach(Transform child in register.transform.Cast<Transform>().ToArray())Object.DestroyImmediate(child.gameObject);
            register.transform.SetPositionAndRotation(book.position,book.rotation);
            var hit=register.GetComponent<BoxCollider>();if(hit==null)hit=register.gameObject.AddComponent<BoxCollider>();hit.center=new Vector3(0,.027f,0);hit.size=new Vector3(.76f,.065f,.46f);
            var clock=root.Find("Time Loop/Reception Clock");clock.SetPositionAndRotation(DeskPosition+DeskRotation*new Vector3(-.62f,1.2275f,-.06f),DeskRotation);clock.localScale=Vector3.one*.5f;clock.Find("Clock Stand").gameObject.SetActive(true);clock.Find("Clock Housing").GetComponent<Renderer>().sharedMaterial=Material("DarkMetal");
            var keys=root.GetComponentInChildren<RoomKeysPickup>(true);foreach(Transform child in keys.transform.Cast<Transform>().ToArray())Object.DestroyImmediate(child.gameObject);
            keys.transform.SetPositionAndRotation(DeskPosition+DeskRotation*new Vector3(.76f,1.055f,-.28f),DeskRotation);
            var keyHit=keys.GetComponent<BoxCollider>();if(keyHit==null)keyHit=keys.gameObject.AddComponent<BoxCollider>();keyHit.center=new Vector3(0,.025f,0);keyHit.size=new Vector3(.27f,.065f,.17f);
            var visual=Node(keys.transform,"Actual Duplicate Key Set");Ring(visual,"Key Ring",new Vector3(-.055f,.021f,0),.032f,.004f,"Metal",Quaternion.Euler(90,0,0));
            foreach(float z in new[]{-.024f,.026f}){Rod(visual,"Real Key",new Vector3(-.02f,.02f,z),new Vector3(.09f,.02f,z),.006f,"Gold");Box(visual,"Key Teeth",new Vector3(.07f,.02f,z+.012f),new Vector3(.032f,.011f,.02f),"Gold");}
            Box(visual,"Room Tag",new Vector3(.025f,.012f,-.055f),new Vector3(.08f,.015f,.04f),"GreenBinder");
        }
        private static void Phone(Transform p)
        {
            var phone=Node(p,"Wired Reception Phone",new Vector3(.54f,1.214f,.29f));phone.localRotation=Quaternion.Euler(0,8,0);
            Box(phone,"Yellowed Telephone Base",Vector3.zero,new Vector3(.28f,.055f,.21f),"Plastic",.014f);
            for(int r=0;r<4;r++)for(int c=0;c<3;c++)Box(phone,"Dial Key",new Vector3(.02f+c*.024f,.034f,-.05f+r*.028f),new Vector3(.019f,.009f,.021f),"Paper",.003f);
            Box(phone,"Receiver Bridge",new Vector3(-.067f,.064f,0),new Vector3(.045f,.043f,.18f),"Plastic",.016f);
            foreach(float z in new[]{-.08f,.08f})Box(phone,"Receiver Earpiece",new Vector3(-.067f,.060f,z),new Vector3(.074f,.055f,.06f),"Plastic",.016f);
            var points=new Vector3[40];for(int i=0;i<points.Length;i++){float t=i/(float)(points.Length-1);points[i]=new Vector3(-.17f+Mathf.Sin(t*14*Mathf.PI)*.014f,.004f+Mathf.Cos(t*14*Mathf.PI)*.009f,-.075f+t*.20f);}Cord(phone,"Coiled Handset Cord",points,.003f,"Rubber");
        }
        private static void WaitingArea(Transform room,Transform root)
        {
            // Reuse the office's own primitive-built furniture; clone components/material references, never modify the office.
            var source=root.Find("Manager Office/Worn Two Seat Sofa");var sofa=Object.Instantiate(source.gameObject,room).transform;sofa.name="Waiting Sofa";sofa.localPosition=new Vector3(2.80f,0,.59f);sofa.localRotation=Quaternion.Euler(0,180,0);
            var table=Node(room,"Waiting Coffee Table",new Vector3(2.80f,0,1.66f));Box(table,"Thick Low Top",new Vector3(0,.46f,0),new Vector3(1.1f,.055f,.58f),"Wood",.014f);
            foreach(float x in new[]{-.45f,.45f})foreach(float z in new[]{-.20f,.20f})Box(table,"Short Wooden Leg",new Vector3(x,.24f,z),new Vector3(.055f,.43f,.055f),"Wood");Solid(table,new Vector3(0,.255f,0),new Vector3(1.10f,.49f,.58f));
            for(int i=0;i<3;i++){var magazine=Node(table,"Waiting Magazine",new Vector3(-.23f+i*.23f,.495f+i*.012f,Mathf.Sin(i)*.025f));magazine.localRotation=Quaternion.Euler(0,i*9-8,0);Box(magazine,"Paper Block",Vector3.zero,new Vector3(.24f,.014f,.31f),"Paper");Box(magazine,"Muted Cover",new Vector3(0,.009f,0),new Vector3(.245f,.003f,.315f),i%2==0?"BlueBinder":"RedBinder");Box(magazine,"Cover Photo",new Vector3(0,.011f,.045f),new Vector3(.20f,.001f,.14f),"GreenBinder",0);}
            var plant=Object.Instantiate(root.Find("Manager Office/Window Potted Plant").gameObject,room).transform;plant.name="Waiting Potted Plant";plant.localPosition=new Vector3(5.43f,0,.65f);plant.localRotation=Quaternion.Euler(0,35,0);
            var coat=Node(room,"Simple Coat Rack",new Vector3(2.55f,1.62f,.13f));coat.localRotation=Quaternion.Euler(0,180,0);Box(coat,"Wood Wall Strip",Vector3.zero,new Vector3(.86f,.16f,.035f),"Wood");
            for(int i=0;i<4;i++){float x=-.30f+i*.20f;Cord(coat,"Double Coat Hook",new[]{new Vector3(x,-.03f,-.02f),new Vector3(x,-.08f,-.08f),new Vector3(x,-.02f,-.13f),new Vector3(x,.11f,-.11f)},.009f,"DarkMetal");}
        }
        private static void BackWall(Transform room,Transform root)
        {
            var dresser=Node(room,"Low Administrator Cabinet",new Vector3(.41f,0,4.40f));dresser.localRotation=Quaternion.Euler(0,-90,0);
            Box(dresser,"Cabinet Body",new Vector3(0,.40f,0),new Vector3(2.75f,.74f,.52f),"Wood");Box(dresser,"Working Top",new Vector3(0,.80f,0),new Vector3(2.86f,.06f,.59f),"Wood",.012f);
            for(int i=0;i<3;i++){float x=(i-1)*.89f;Box(dresser,"Drawer Front",new Vector3(x,.63f,-.28f),new Vector3(.84f,.18f,.035f),"Wood");Handle(dresser,new Vector3(x,.65f,-.312f),.14f);Box(dresser,"Lower Door",new Vector3(x,.30f,-.28f),new Vector3(.84f,.44f,.035f),"Wood");Handle(dresser,new Vector3(x,.44f,-.312f),.12f);}
            Solid(dresser,new Vector3(0,.43f,0),new Vector3(2.86f,.80f,.59f));
            var sign=Node(room,"Administrator Sign",new Vector3(.14f,2.25f,4.4f));sign.localRotation=Quaternion.Euler(0,-90,0);Box(sign,"Cream Plaque",Vector3.zero,new Vector3(1.50f,.25f,.025f),"Paper");Frame(sign,1.55f,.29f,"Wood");Label(sign,"Администратор",Vector3.back*.017f,1.40f,.16f);
            var keys=Node(room,"Decorative Key Board",new Vector3(.145f,1.65f,4.4f));keys.localRotation=Quaternion.Euler(0,-90,0);Box(keys,"Wooden Back",Vector3.zero,new Vector3(1.62f,.88f,.05f),"Wood");Frame(keys,1.69f,.95f,"WoodEdge");
            for(int i=0;i<8;i++)
            {
                float x=-.60f+(i%4)*.40f,y=i<4?.21f:-.23f;
                Label(keys,(i+1).ToString(),new Vector3(x,y+.09f,-.035f),.15f,.12f,new Color(.87f,.78f,.56f));
                Cord(keys,"Fixed Hook",new[]{new Vector3(x,y,-.03f),new Vector3(x,y-.035f,-.08f),new Vector3(x,y,-.105f)},.005f,"Gold");
                if(new[]{0,2,4,5}.Contains(i)){Ring(keys,"Non-interactive Decorative Key",new Vector3(x,y-.045f,-.10f),.021f,.003f,"Gold",Quaternion.identity);Rod(keys,"Key Shaft",new Vector3(x,y-.065f,-.10f),new Vector3(x,y-.16f,-.10f),.005f,"Gold");Box(keys,"Key Bit",new Vector3(x+.012f,y-.14f,-.10f),new Vector3(.025f,.017f,.009f),"Gold");}
            }
            var map=root.GetComponentInChildren<MotelFloorPlan>(true).transform;map.SetPositionAndRotation(new Vector3(.14f,1.70f,-15.57f),Quaternion.Euler(0,-90,0));
            map.Find("Plan Board").GetComponent<Renderer>().sharedMaterial=Material("Paper");var old=map.Find("Reception Wood Frame");if(old!=null)Object.DestroyImmediate(old.gameObject);Frame(Node(map,"Reception Wood Frame"),1.23f,.88f,"Wood");
            var rules=Node(room,"Rules and Prices Sheet",new Vector3(.14f,1.75f,5.95f));rules.localRotation=Quaternion.Euler(0,-90,0);Box(rules,"Paper",Vector3.zero,new Vector3(.54f,.71f,.012f),"Paper");Label(rules,"ПРАВИЛА\nИ ЦЕНЫ",new Vector3(0,.22f,-.011f),.46f,.13f);for(int i=0;i<9;i++)Box(rules,"Unwritten Printed Rule",new Vector3(-.025f,.08f-i*.037f,-.009f),new Vector3(.37f+(i%2)*.06f,.004f,.003f),"Metal",0);
        }
        private static void EntryDetails(Transform room)
        {
            Box(room,"Dark Entrance Mat",new Vector3(5.13f,.031f,4.4f),new Vector3(1.16f,.018f,1.42f),"Mat",.006f);
            var board=Node(room,"Lobby Notice Board",new Vector3(5.86f,1.65f,1.0f));board.localRotation=Quaternion.Euler(0,90,0);Box(board,"Cork",Vector3.zero,new Vector3(.80f,.72f,.035f),"Cork");Frame(board,.85f,.77f,"Wood");
            for(int i=0;i<3;i++){float x=(i-1)*.23f,y=i%2==0?.06f:-.12f;Box(board,"Pinned Notice",new Vector3(x,y,-.024f),new Vector3(.19f,.29f,.006f),"Paper",0);Ball(board,"Pin",new Vector3(x,y+.12f,-.03f),Vector3.one*.012f,"DarkMetal");for(int line=0;line<5;line++)Box(board,"Neutral Notice Lines",new Vector3(x,y+.06f-line*.03f,-.029f),new Vector3(.13f,.003f,.001f),"Metal",0);}
            var trim=Node(room,"Main Entrance Wood Trim",new Vector3(5.87f,1.16f,4.4f));trim.localRotation=Quaternion.Euler(0,90,0);
            foreach(float x in new[]{-.77f,.77f})Box(trim,"Door Jamb",new Vector3(x,0,0),new Vector3(.065f,2.32f,.075f),"Wood");Box(trim,"Door Header",new Vector3(0,1.15f,0),new Vector3(1.60f,.065f,.075f),"Wood");
        }
        private static void Label(Transform p,string text,Vector3 at,float width,float height,Color? color=null)
        {var t=Node(p,"Plaque Text",at);MotelLoopSceneSetup.Text(t,"Text",text,width,height,color??new Color(.15f,.12f,.08f));}
        private static void CeilingLight(Transform p,Vector3 at)
        {
            var t=Node(p,"Warm Ceiling Fixture",at);Rod(t,"Metal Mount",new Vector3(0,.015f,0),new Vector3(0,.045f,0),.19f,"Metal");Ball(t,"Frosted Bowl",new Vector3(0,-.045f,0),new Vector3(.35f,.15f,.35f),"Tube");Light(t,new Vector3(0,-.18f,0),2.2f,6.5f);
        }
        private static void WallLamp(Transform p,Vector3 at)
        {
            var t=Node(p,"Warm Wall Sconce",at);Box(t,"Wall Mount",Vector3.zero,new Vector3(.04f,.20f,.13f),"Gold");Ball(t,"Frosted Shade",new Vector3(-.07f,.01f,0),new Vector3(.16f,.18f,.17f),"Tube");Light(t,new Vector3(-.18f,0,0),.55f,2.8f);
        }
        private static void Light(Transform p,Vector3 at,float intensity,float range)
        {var l=Node(p,"Warm Light",at).gameObject.AddComponent<Light>();l.type=LightType.Point;l.color=new Color(1,.84f,.66f);l.intensity=intensity;l.range=range;l.shadows=LightShadows.Soft;l.shadowResolution=UnityEngine.Rendering.LightShadowResolution.Low;l.gameObject.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalLightData>();}
    }
}
