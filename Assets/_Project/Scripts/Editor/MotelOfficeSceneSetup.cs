using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;
using static Motel.Editor.MotelOfficeArt;

namespace Motel.Editor
{
    public static class MotelOfficeSceneSetup
    {
        public static readonly Vector3 Origin=new Vector3(3.6f,0,1.68f);
        public static Vector3 World(float x,float y,float z)=>Origin+Quaternion.Euler(0,-90,0)*new Vector3(x,y,z);

        [MenuItem("Motel/Update Manager Office")]
        public static void UpdateCurrent()
        {
            var scene=SceneManager.GetActiveScene();
            if(EditorApplication.isPlayingOrWillChangePlaymode||scene.isDirty||scene.path!=MotelBlockoutSceneCreator.ScenePath)
                throw new InvalidOperationException("Open saved MotelBlockout outside Play Mode.");
            var root=scene.GetRootGameObjects().Single(g=>g.name=="Motel Blockout").transform;
            // Touch only the office's segment of the external wall and its new opening.
            foreach(var b in MotelBlockoutPlan.Create().Boxes.Where(b=>b.Name.StartsWith("Service West Upper")||b.Name.StartsWith("Office Outer")||b.Name.StartsWith("Office Window")||b.Name.StartsWith("Office Exterior Window")))
            {
                var group=root.Find(b.Group);var t=group.Find(b.Name);
                if(t==null){t=GameObject.CreatePrimitive(PrimitiveType.Cube).transform;t.name=b.Name;t.SetParent(group,false);t.GetComponent<Renderer>().sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/BlockoutMaterials/"+b.Material+".mat");if(!b.Solid)Object.DestroyImmediate(t.GetComponent<Collider>());}
                t.localPosition=new Vector3(b.X,b.Y,b.Z);t.localScale=new Vector3(b.Width,b.Height,b.Depth);
            }
            var old=root.Find("Furniture/Office Desk");
            if(old!=null){if(old.GetComponentsInChildren<MonoBehaviour>(true).Length>0)throw new Exception("Unknown interactive on old desk; retained.");Object.DestroyImmediate(old.gameObject);}
            var room=root.Find("Manager Office");if(room!=null)Object.DestroyImmediate(room.gameObject);
            Create(root);MotelServiceBlockUpdater.RefreshAccidentLights(root);Physics.SyncTransforms();
            EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
            Directory.CreateDirectory("Logs/OfficeRoom");File.WriteAllText("Logs/OfficeRoom/Update.txt","SAVED office, 6.08 x 6.88 m; exterior aperture; existing door/references retained.\n");
        }
        public static void Create(Transform root)
        {
            if(root.Find("Manager Office")!=null)throw new InvalidOperationException("Office already exists.");
            Prepare();var room=Node(root,"Manager Office");room.position=Origin;room.rotation=Quaternion.Euler(0,-90,0);
            Box(room,"Wood Pattern Linoleum",new Vector3(3.12f,.013f,3.52f),new Vector3(6.07f,.024f,6.87f),"Linoleum",0);
            Box(room,"Left Fine Plaster",new Vector3(.09f,1.40f,3.52f),new Vector3(.018f,2.78f,6.87f),"Plaster",0);
            Box(room,"Right Fine Plaster",new Vector3(6.15f,1.40f,3.52f),new Vector3(.018f,2.78f,6.87f),"Plaster",0);
            Back(room,.08f,2.07f,0,2.79f);Back(room,4.17f,6.16f,0,2.79f);Back(room,2.07f,4.17f,0,1.16f);Back(room,2.07f,4.17f,2.42f,2.79f);
            // Entry finish is split around the existing 1.5 m door; no false collider behind it.
            foreach(float x in new[]{1.22f,5.02f})Box(room,"Entry Plaster",new Vector3(x,1.4f,.09f),new Vector3(2.28f,2.78f,.015f),"Plaster",0);
            foreach(float x in new[]{.125f,6.115f})Box(room,"Wood Skirting",new Vector3(x,.067f,3.52f),new Vector3(.045f,.11f,6.86f),"Wood");
            Box(room,"Back Skirting",new Vector3(3.12f,.067f,6.916f),new Vector3(6.07f,.11f,.045f),"Wood");
            var soffit=root.Find("Ceilings/Office Soffit");if(soffit!=null)Object.DestroyImmediate(soffit.gameObject);
            soffit=Node(root.Find("Ceilings"),"Office Soffit");soffit.position=Origin;soffit.rotation=room.rotation;
            Box(soffit,"Fine Ceiling",new Vector3(3.12f,2.782f,3.52f),new Vector3(6.08f,.025f,6.88f),"Plaster",0);
            foreach(Transform t in root.Find("Windows"))if(t.name.StartsWith("Office Exterior Window"))t.GetComponent<Renderer>().sharedMaterial=Material(t.name.EndsWith("Glass")?"OfficeGlass":"Metal");
            Window(room);Desk(room);ManagerChair(room);VisitorChair(room);Bookcase(room);FilingAndNotices(room);Couch(room);KettleTable(room);SideCabinets(room);Plant(room);Wastebasket(room);
            var oldLight=root.Find("Lighting/L04 Light");if(oldLight!=null)oldLight.gameObject.SetActive(false);
            var fixture=Node(room,"Office Fluorescent Fixture",new Vector3(3.12f,2.70f,3.65f));
            Box(fixture,"Housing",Vector3.zero,new Vector3(1.55f,.075f,.25f),"Plastic");
            foreach(float z in new[]{-.06f,.06f})Rod(fixture,"Tube",new Vector3(-.69f,-.055f,z),new Vector3(.69f,-.055f,z),.022f,"Tube");
            AddLight(fixture,"Ceiling Light",new Vector3(0,-.15f,0),2.6f,8);
            AssetDatabase.SaveAssets();
        }
        private static void Back(Transform p,float a,float b,float low,float high)=>Box(p,"Outer Fine Plaster",new Vector3((a+b)/2,(low+high)/2,6.95f),new Vector3(b-a,high-low,.018f),"Plaster",0);
        private static void AddLight(Transform p,string name,Vector3 at,float intensity,float range)
        {var light=Node(p,name,at).gameObject.AddComponent<Light>();light.type=LightType.Point;light.color=new Color(1,.93f,.79f);light.intensity=intensity;light.range=range;light.shadows=LightShadows.Soft;light.shadowResolution=UnityEngine.Rendering.LightShadowResolution.Low;light.gameObject.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalLightData>();}
        private static void Window(Transform p)
        {
            var w=Node(p,"Window Blinds and Radiator");
            Box(w,"Deep Window Sill",new Vector3(3.12f,1.14f,6.87f),new Vector3(2.25f,.055f,.30f),"Radiator");
            Box(w,"Window Centre Mullion",new Vector3(3.12f,1.79f,7.04f),new Vector3(.04f,1.23f,.055f),"Metal");
            Box(w,"Blind Head Rail",new Vector3(3.12f,2.45f,6.83f),new Vector3(2.24f,.07f,.10f),"Metal");
            for(int i=0;i<23;i++)Box(w,"Horizontal Blind Slat "+i,new Vector3(3.12f,2.38f-i*.042f,6.82f),new Vector3(2.18f,.012f,.064f),"Metal").localRotation=Quaternion.Euler(18,0,0);
            foreach(float x in new[]{2.37f,3.87f})Rod(w,"Blind Ladder Cord",new Vector3(x,1.43f,6.78f),new Vector3(x,2.4f,6.78f),.003f,"Paper");
            Cord(w,"Blind Pull",new[]{new Vector3(4.25f,2.40f,6.81f),new Vector3(4.25f,1.18f,6.81f)},.003f,"Paper");
            for(int i=0;i<14;i++)
            {
                float x=2.47f+i*.10f;
                Box(w,"Radiator Section "+i,new Vector3(x,.49f,6.73f),new Vector3(.065f,.58f,.15f),"Radiator",.027f);
            }
            foreach(float y in new[]{.26f,.71f})Rod(w,"Radiator Manifold",new Vector3(2.40f,y,6.76f),new Vector3(3.86f,y,6.76f),.026f,"Radiator");
            Cord(w,"Heating Pipe",new[]{new Vector3(3.84f,.71f,6.76f),new Vector3(4.02f,.71f,6.76f),new Vector3(4.02f,.12f,6.76f),new Vector3(4.02f,.12f,6.97f)},.018f,"Radiator");
        }
        private static void Desk(Transform p)
        {
            var desk=Node(p,"Manager Desk",new Vector3(3.12f,0,4.10f));
            Box(desk,"Thick Bevelled Tabletop",new Vector3(0,.79f,0),new Vector3(2.40f,.075f,.95f),"Wood",.018f);
            Box(desk,"Worn Front Edge",new Vector3(0,.783f,-.472f),new Vector3(2.35f,.022f,.014f),"WoodEdge");
            foreach(float z in new[]{-.35f,.35f})Box(desk,"Left Support",new Vector3(-1.08f,.391f,z),new Vector3(.065f,.74f,.065f),"Wood");
            Box(desk,"Modesty Panel",new Vector3(-.17f,.50f,-.32f),new Vector3(1.70f,.40f,.04f),"Wood");
            Solid(desk,new Vector3(0,.79f,0),new Vector3(2.40f,.075f,.95f));
            foreach(float z in new[]{-.35f,.35f})Solid(desk,new Vector3(-1.08f,.39f,z),new Vector3(.065f,.74f,.065f));
            var pedestal=Node(desk,"Drawer Pedestal",new Vector3(.82f,0,0));Box(pedestal,"Cabinet",new Vector3(0,.39f,0),new Vector3(.56f,.72f,.79f),"Wood");Solid(pedestal,new Vector3(0,.39f,0),new Vector3(.56f,.72f,.79f));
            for(int i=0;i<3;i++){Box(pedestal,"Separate Drawer "+i,new Vector3(0,.19f+i*.23f,-.410f),new Vector3(.52f,.212f,.035f),"Wood");Handle(pedestal,new Vector3(0,.23f+i*.23f,-.442f),.16f);}
            var tower=Node(desk,"PC Tower",new Vector3(-.86f,.266f,0));Box(tower,"Yellowed Case",Vector3.zero,new Vector3(.23f,.48f,.46f),"Plastic",.012f);Solid(tower,Vector3.zero,new Vector3(.23f,.48f,.46f));
            for(int i=0;i<3;i++)Box(tower,"Drive Bay",new Vector3(0,.12f-i*.05f,-.233f),new Vector3(.19f,.035f,.006f),"Metal");
            for(int i=0;i<9;i++)Box(tower,"Air Slot",new Vector3(0,-.10f+i*.012f,-.234f),new Vector3(.15f,.004f,.003f),"Rubber");
            Ball(tower,"Power Switch",new Vector3(.07f,-.18f,-.24f),Vector3.one*.018f,"Metal");
            // Front of CRT is +Z: the arriving guest sees its bulky rear, as in the reference.
            var crt=Node(desk,"Beige CRT Monitor",new Vector3(-.63f,.833f,-.02f));
            Box(crt,"Foot",new Vector3(0,.025f,0),new Vector3(.33f,.045f,.28f),"Plastic",.012f);Rod(crt,"Tilt Base",new Vector3(0,.04f,0),new Vector3(0,.12f,0),.095f,"Plastic");
            Box(crt,"Deep CRT Shell",new Vector3(0,.29f,-.06f),new Vector3(.43f,.36f,.36f),"Plastic",.035f);
            Box(crt,"Screen Bezel",new Vector3(0,.29f,.128f),new Vector3(.46f,.37f,.045f),"Plastic",.020f);
            Box(crt,"Dark Glass Screen",new Vector3(0,.30f,.153f),new Vector3(.365f,.265f,.012f),"Screen",.013f);
            for(int i=0;i<8;i++)Box(crt,"Rear Cooling Slot",new Vector3(-.13f+i*.036f,.32f,-.242f),new Vector3(.012f,.16f,.004f),"DarkMetal");
            Box(crt,"Rear Product Label",new Vector3(0,.19f,-.244f),new Vector3(.15f,.045f,.002f),"Paper",0);
            for(int i=0;i<3;i++)Ball(crt,"Bezel Button",new Vector3(.11f+i*.022f,.139f,.159f),Vector3.one*.012f,"Metal");
            var kb=Node(desk,"Keyboard",new Vector3(-.49f,.844f,.32f));Box(kb,"Keyboard Case",Vector3.zero,new Vector3(.48f,.026f,.15f),"Plastic",.007f);
            for(int row=0;row<4;row++)for(int col=0;col<14;col++)Box(kb,"Key",new Vector3(-.214f+col*.032f,.018f,-.052f+row*.032f),new Vector3(.027f,.012f,.026f),"Paper",.003f);
            Ball(desk,"Wired Mouse",new Vector3(-.10f,.85f,.33f),new Vector3(.065f,.035f,.10f),"Plastic");
            Cord(desk,"Back Desk Wiring",new[]{new Vector3(-.12f,.84f,.36f),new Vector3(-.18f,.83f,.45f),new Vector3(-.80f,.80f,.45f),new Vector3(-.99f,.64f,.43f),new Vector3(-.99f,.10f,.38f),new Vector3(-.87f,.10f,.19f)},.006f,"Rubber");
            DeskLamp(desk);Phone(desk);Mug(desk,new Vector3(.08f,.831f,.16f),"MugCream",60);
            var papers=Node(desk,"Working Folders",new Vector3(.34f,.84f,-.07f));papers.localRotation=Quaternion.Euler(0,-9,0);
            for(int i=0;i<3;i++){Box(papers,"Folder",new Vector3(i*.012f,i*.021f,0),new Vector3(.26f,.012f,.34f),i==2?"RedBinder":"GreenBinder");Box(papers,"Paper Stack",new Vector3(i*.012f,i*.021f+.008f,0),new Vector3(.245f,.009f,.32f),"Paper");}
            Rod(desk,"Pen Cup",new Vector3(.50f,.834f,.21f),new Vector3(.50f,.92f,.21f),.036f,"DarkMetal");
            for(int i=0;i<5;i++)Rod(desk,"Pen",new Vector3(.48f+i*.009f,.88f,.21f),new Vector3(.46f+i*.018f,1.04f-(i%2)*.02f,.21f+(i%3)*.006f),.003f,i%2==0?"WoodEdge":"BlueBinder");
        }
        private static void DeskLamp(Transform p)
        {
            var lamp=Node(p,"Desk Lamp",new Vector3(.80f,.835f,.26f));Box(lamp,"Lamp Base",new Vector3(0,.015f,0),new Vector3(.17f,.025f,.14f),"DarkMetal",.015f);
            Cord(lamp,"Bent Metal Neck",new[]{new Vector3(0,.03f,0),new Vector3(.02f,.29f,0),new Vector3(-.02f,.39f,-.04f),new Vector3(-.12f,.40f,-.08f)},.013f,"DarkMetal");
            Ball(lamp,"Metal Shade",new Vector3(-.13f,.365f,-.08f),new Vector3(.18f,.105f,.16f),"DarkMetal");
            Ball(lamp,"Warm Bulb",new Vector3(-.13f,.322f,-.08f),new Vector3(.12f,.012f,.105f),"Tube");AddLight(lamp,"Desk Pool Light",new Vector3(-.13f,.30f,-.08f),.35f,1.35f);
        }
        private static void Phone(Transform p)
        {
            var phone=Node(p,"Corded Telephone",new Vector3(.88f,.858f,-.23f));phone.localRotation=Quaternion.Euler(0,-12,0);
            Box(phone,"Base",Vector3.zero,new Vector3(.27f,.055f,.20f),"Plastic",.013f);
            for(int r=0;r<4;r++)for(int c=0;c<3;c++)Box(phone,"Dial Key",new Vector3(.018f+c*.023f,.035f,-.048f+r*.027f),new Vector3(.018f,.008f,.019f),"Paper",.002f);
            Box(phone,"Receiver Bridge",new Vector3(-.065f,.064f,0),new Vector3(.045f,.045f,.19f),"Plastic",.016f);
            foreach(float z in new[]{-.08f,.08f})Box(phone,"Receiver Earpiece",new Vector3(-.065f,.062f,z),new Vector3(.07f,.054f,.057f),"Plastic",.015f);
            var points=new Vector3[35];for(int i=0;i<points.Length;i++){float t=i/(float)(points.Length-1);points[i]=new Vector3(-.16f+Mathf.Sin(t*12*Mathf.PI)*.014f,.015f+Mathf.Cos(t*12*Mathf.PI)*.010f,-.07f+t*.20f);}Cord(phone,"Coiled Handset Cable",points,.003f,"Rubber");
        }
        private static void ManagerChair(Transform p)
        {
            var c=Node(p,"Manager Office Chair",new Vector3(3.12f,0,5.25f));
            Box(c,"Padded Seat",new Vector3(0,.48f,0),new Vector3(.55f,.12f,.51f),"BlackFabric",.055f);
            Box(c,"High Padded Back",new Vector3(0,.88f,.235f),new Vector3(.55f,.68f,.12f),"BlackFabric",.05f).localRotation=Quaternion.Euler(7,0,0);
            for(int i=0;i<3;i++)Box(c,"Back Stitch",new Vector3(0,.69f+i*.18f,.167f),new Vector3(.48f,.006f,.004f),"DarkMetal",0);
            Rod(c,"Gas Column",new Vector3(0,.11f,0),new Vector3(0,.43f,0),.038f,"Metal");
            foreach(float x in new[]{-.33f,.33f}){Rod(c,"Arm Support",new Vector3(x,.43f,.14f),new Vector3(x,.68f,.12f),.018f,"DarkMetal");Box(c,"Armrest",new Vector3(x,.69f,-.015f),new Vector3(.07f,.055f,.36f),"Rubber",.022f);}
            for(int i=0;i<5;i++){float a=i*Mathf.PI*2/5;Vector3 tip=new Vector3(Mathf.Cos(a)*.32f,.09f,Mathf.Sin(a)*.32f);Rod(c,"Star Base",new Vector3(0,.16f,0),tip,.021f,"DarkMetal");Ball(c,"Caster",tip-new Vector3(0,.03f,0),new Vector3(.07f,.065f,.06f),"Rubber");}
            Solid(c,new Vector3(0,.60f,.025f),new Vector3(.69f,1.20f,.61f));
        }
        private static void VisitorChair(Transform p)
        {
            var c=Node(p,"Visitor Chair",new Vector3(3.12f,0,2.92f));
            Box(c,"Padded Seat",new Vector3(0,.47f,0),new Vector3(.48f,.075f,.46f),"ChairFabric",.028f);
            Box(c,"Padded Back",new Vector3(0,.74f,-.21f),new Vector3(.47f,.38f,.06f),"ChairFabric",.023f).localRotation=Quaternion.Euler(7,0,0);
            foreach(float x in new[]{-.20f,.20f})foreach(float z in new[]{-.18f,.18f})Rod(c,"Steel Leg",new Vector3(x,.04f,z+Mathf.Sign(z)*.03f),new Vector3(x,.47f,z),.014f,"DarkMetal");
            foreach(float x in new[]{-.20f,.20f})Rod(c,"Back Upright",new Vector3(x,.43f,-.19f),new Vector3(x,.91f,-.25f),.013f,"DarkMetal");
            Solid(c,new Vector3(0,.48f,-.025f),new Vector3(.50f,.94f,.55f));
        }
        private static void Bookcase(Transform p)
        {
            var b=Node(p,"Tall Binder Bookcase",new Vector3(.42f,0,2.25f));b.localRotation=Quaternion.Euler(0,-90,0);
            Box(b,"Back",new Vector3(0,1.13f,.24f),new Vector3(1.55f,2.20f,.04f),"Wood");
            foreach(float x in new[]{-.755f,.755f})Box(b,"Side",new Vector3(x,1.13f,0),new Vector3(.045f,2.22f,.52f),"Wood");
            foreach(float y in new[]{.08f,.69f,1.20f,1.71f,2.23f})Box(b,"Thick Shelf",new Vector3(0,y,0),new Vector3(1.55f,.04f,.53f),"Wood");
            Box(b,"Plinth",new Vector3(0,.045f,0),new Vector3(1.49f,.07f,.47f),"Wood");
            foreach(float x in new[]{-.37f,.37f}){Box(b,"Lower Door",new Vector3(x,.39f,-.272f),new Vector3(.72f,.55f,.025f),"Wood");Handle(b,new Vector3(x*.25f,.43f,-.30f),.09f);}
            for(int level=0;level<3;level++)
            {
                float y=.72f+level*.51f;
                for(int i=0;i<10;i++)
                {
                    float width=.058f+(i%3)*.012f,x=-.65f+i*.112f;
                    var binder=Node(b,"Labelled Ring Binder",new Vector3(x,y+.18f,0));
                    Box(binder,"Spine",new Vector3(0,0,-.19f),new Vector3(width,.35f,.026f),i%3==0?"GreenBinder":"BlueBinder");
                    foreach(float side in new[]{-1f,1f})Box(binder,"Cover",new Vector3(side*width/2,0,-.015f),new Vector3(.006f,.35f,.36f),i%3==0?"GreenBinder":"BlueBinder");
                    Box(binder,"Paper Label",new Vector3(0,.045f,-.205f),new Vector3(width*.65f,.17f,.003f),"Paper",0);
                    Ring(binder,"Finger Hole",new Vector3(0,-.12f,-.208f),.012f,.002f,"Metal",Quaternion.identity);
                }
                for(int i=0;i<5;i++)Box(b,"Paper Bundle",new Vector3(.58f,y+.012f+i*.022f,.005f),new Vector3(.24f,.02f,.32f),"Paper",.001f);
            }
            Solid(b,new Vector3(0,1.14f,0),new Vector3(1.55f,2.24f,.54f));
        }
        private static void FilingAndNotices(Transform p)
        {
            var c=Node(p,"Metal Filing Cabinet",new Vector3(.45f,0,3.92f));c.localRotation=Quaternion.Euler(0,-90,0);
            Box(c,"Metal Shell",new Vector3(0,.55f,0),new Vector3(.62f,1.07f,.67f),"Metal",.009f);Solid(c,new Vector3(0,.55f,0),new Vector3(.62f,1.07f,.67f));
            for(int i=0;i<3;i++){float y=.22f+i*.31f;Box(c,"Drawer Front",new Vector3(0,y,-.344f),new Vector3(.57f,.285f,.025f),"Metal");Handle(c,new Vector3(0,y+.035f,-.37f),.15f);Box(c,"Index Label",new Vector3(0,y-.055f,-.36f),new Vector3(.15f,.04f,.005f),"Paper");}
            var printer=Node(c,"Small Desktop Printer",new Vector3(0,1.11f,0));Box(printer,"Printer Body",new Vector3(0,.105f,0),new Vector3(.48f,.20f,.36f),"Plastic",.016f);
            Box(printer,"Scanner Lid",new Vector3(0,.213f,0),new Vector3(.47f,.018f,.34f),"Plastic");Box(printer,"Output Slot",new Vector3(0,.08f,-.185f),new Vector3(.30f,.035f,.006f),"Rubber");Box(printer,"Paper Tray",new Vector3(0,.065f,-.22f),new Vector3(.31f,.014f,.14f),"Plastic");
            var notices=Node(p,"Calendar and Work Board",new Vector3(.128f,1.80f,4.15f));notices.localRotation=Quaternion.Euler(0,-90,0);
            Box(notices,"Calendar Sheet",new Vector3(-.57f,0,0),new Vector3(.30f,.44f,.01f),"Paper",0);Box(notices,"Calendar Picture",new Vector3(-.57f,.12f,-.009f),new Vector3(.27f,.12f,.004f),"GreenBinder",0);
            for(int row=0;row<5;row++)for(int col=0;col<7;col++)Box(notices,"Calendar Day",new Vector3(-.69f+col*.039f,-.02f-row*.036f,-.008f),new Vector3(.012f,.012f,.002f),"Ink",0);
            Box(notices,"Cork Board",new Vector3(.10f,0,0),new Vector3(.78f,.65f,.035f),"Cork");
            foreach(float x in new[]{-.30f,.50f})Box(notices,"Notice Frame",new Vector3(x,0,-.025f),new Vector3(.025f,.68f,.035f),"WoodEdge");foreach(float y in new[]{-.33f,.33f})Box(notices,"Notice Frame",new Vector3(.10f,y,-.025f),new Vector3(.82f,.025f,.035f),"WoodEdge");
            for(int j=0;j<3;j++){float x=-.15f+j*.24f,y=j%2==0?.06f:-.07f;Box(notices,"Pinned Sheet",new Vector3(x,y,-.025f),new Vector3(.18f,.26f,.003f),"Paper",0);Ball(notices,"Pin",new Vector3(x,y+.115f,-.031f),Vector3.one*.012f,"DarkMetal");for(int i=0;i<6;i++)Box(notices,"Unwritten Work Lines",new Vector3(x,y+.06f-i*.025f,-.029f),new Vector3(.12f,.002f,.001f),"Metal",0);}
        }
        private static void Couch(Transform p)
        {
            var c=Node(p,"Worn Two Seat Sofa",new Vector3(5.65f,0,1.95f));c.localRotation=Quaternion.Euler(0,90,0);
            Box(c,"Upholstered Base",new Vector3(0,.24f,0),new Vector3(1.82f,.31f,.80f),"Leather",.055f);
            foreach(float x in new[]{-.41f,.41f})
            {
                Box(c,"Seat Cushion",new Vector3(x,.435f,-.055f),new Vector3(.79f,.15f,.62f),"Leather",.045f);
                Box(c,"Back Cushion",new Vector3(x,.73f,.275f),new Vector3(.80f,.53f,.20f),"Leather",.052f).localRotation=Quaternion.Euler(-8,0,0);
                for(int i=0;i<3;i++)Box(c,"Subtle Upholstery Seam",new Vector3(x,.465f,-.26f+i*.17f),new Vector3(.72f,.004f,.005f),"WoodEdge",.001f);
            }
            foreach(float x in new[]{-.86f,.86f})Box(c,"Padded Arm",new Vector3(x,.55f,0),new Vector3(.17f,.50f,.84f),"Leather",.048f);
            foreach(float x in new[]{-.75f,.75f})foreach(float z in new[]{-.27f,.27f})Box(c,"Short Foot",new Vector3(x,.065f,z),new Vector3(.08f,.085f,.08f),"Wood");
            Solid(c,new Vector3(0,.52f,0),new Vector3(1.99f,.96f,.86f));
        }
        private static void KettleTable(Transform p)
        {
            var t=Node(p,"Tea Side Table",new Vector3(5.55f,0,.58f));Box(t,"Small Tabletop",new Vector3(0,.60f,0),new Vector3(.64f,.045f,.60f),"Wood",.014f);
            foreach(float x in new[]{-.25f,.25f})foreach(float z in new[]{-.23f,.23f})Box(t,"Table Leg",new Vector3(x,.30f,z),new Vector3(.045f,.57f,.045f),"Wood");Solid(t,new Vector3(0,.32f,0),new Vector3(.64f,.60f,.60f));
            var k=Node(t,"Electric Kettle",new Vector3(.12f,.627f,.11f));Rod(k,"Electrical Base",new Vector3(0,0,0),new Vector3(0,.02f,0),.10f,"DarkMetal");Ball(k,"Yellowed Kettle Body",new Vector3(0,.14f,0),new Vector3(.18f,.25f,.18f),"Plastic");
            Rod(k,"Lid",new Vector3(0,.25f,0),new Vector3(0,.268f,0),.073f,"DarkMetal");Ring(k,"Kettle Handle",new Vector3(.105f,.14f,0),.078f,.014f,"DarkMetal",Quaternion.identity);
            Rod(k,"Spout",new Vector3(-.06f,.18f,0),new Vector3(-.13f,.235f,0),.027f,"Plastic");
            Cord(k,"Kettle Power Cord",new[]{new Vector3(0,.01f,.07f),new Vector3(.12f,.005f,.18f),new Vector3(.25f,-.15f,.18f),new Vector3(.25f,-.46f,.18f)},.004f,"Rubber");
            Mug(t,new Vector3(-.17f,.627f,-.11f),"MugCream",-20);Mug(t,new Vector3(.04f,.627f,-.14f),"MugGreen",120);
        }
        private static void SideCabinets(Transform p)
        {
            var c=Node(p,"Compact Wooden Cupboard",new Vector3(5.85f,0,3.90f));c.localRotation=Quaternion.Euler(0,90,0);
            Box(c,"Cupboard Body",new Vector3(0,.72f,0),new Vector3(.98f,1.38f,.50f),"Wood");Box(c,"Plinth",new Vector3(0,.045f,0),new Vector3(.92f,.07f,.44f),"Wood");
            foreach(float x in new[]{-.235f,.235f}){Box(c,"Door",new Vector3(x,.75f,-.265f),new Vector3(.45f,1.25f,.035f),"Wood");Handle(c,new Vector3(x*.20f,.76f,-.297f),.065f);}
            Solid(c,new Vector3(0,.72f,0),new Vector3(.98f,1.40f,.55f));
            var s=Node(p,"Closed Metal Safe",new Vector3(5.78f,0,5.15f));s.localRotation=Quaternion.Euler(0,90,0);
            Box(s,"Safe Shell",new Vector3(0,.43f,0),new Vector3(.61f,.82f,.56f),"Metal",.012f);Box(s,"Closed Thick Door",new Vector3(0,.43f,-.294f),new Vector3(.53f,.71f,.035f),"DarkMetal");Box(s,"Door Inset",new Vector3(0,.43f,-.315f),new Vector3(.49f,.67f,.012f),"Metal");
            Ring(s,"Safe Dial",new Vector3(-.11f,.50f,-.331f),.045f,.009f,"DarkMetal",Quaternion.identity);Handle(s,new Vector3(.12f,.43f,-.34f),.10f);Solid(s,new Vector3(0,.43f,0),new Vector3(.61f,.82f,.61f));
        }
        private static void Plant(Transform p)
        {
            var plant=Node(p,"Window Potted Plant",new Vector3(5.10f,0,6.25f));
            var pot=Part(plant,"Tapered Terracotta Pot",Vector3.zero,Store("PlantPot",()=>
            {
                const int n=24;var v=new Vector3[n*2];var tr=new int[n*6];
                for(int i=0;i<n;i++){float a=i*Mathf.PI*2/n;v[i]=new Vector3(Mathf.Cos(a)*.17f,.04f,Mathf.Sin(a)*.17f);v[n+i]=new Vector3(Mathf.Cos(a)*.235f,.39f,Mathf.Sin(a)*.235f);int j=(i+1)%n;int k=i*6;tr[k]=i;tr[k+1]=n+i;tr[k+2]=n+j;tr[k+3]=i;tr[k+4]=n+j;tr[k+5]=j;}var m=new Mesh{vertices=v,triangles=tr};m.RecalculateNormals();m.RecalculateBounds();return m;
            }),"Pot");
            Ring(plant,"Pot Rim",new Vector3(0,.39f,0),.235f,.018f,"Pot",Quaternion.Euler(90,0,0));Rod(plant,"Soil",new Vector3(0,.36f,0),new Vector3(0,.37f,0),.215f,"Wood");
            Cord(plant,"Main Stem",new[]{new Vector3(0,.35f,0),new Vector3(.02f,.85f,0),new Vector3(-.05f,1.40f,.03f),new Vector3(.02f,1.78f,0)},.012f,"Wood");
            var leafMesh=Store("FoldedOvalLeaf",()=>{var m=new Mesh{vertices=new[]{Vector3.zero,new Vector3(-.065f,.015f,.08f),new Vector3(-.085f,.025f,.17f),new Vector3(-.045f,.015f,.27f),new Vector3(0,-.01f,.34f),new Vector3(.045f,.015f,.27f),new Vector3(.085f,.025f,.17f),new Vector3(.065f,.015f,.08f),new Vector3(0,.045f,.16f)},triangles=new[]{0,1,8,1,2,8,2,3,8,3,4,8,4,5,8,5,6,8,6,7,8,7,0,8}};m.RecalculateNormals();return m;});
            for(int i=0;i<29;i++){float a=i*2.40f,h=.68f+(i%8)*.14f;Vector3 tip=new Vector3(Mathf.Cos(a)*.22f,h,Mathf.Sin(a)*.22f);Rod(plant,"Branch",new Vector3(0,h-.10f,0),tip,.006f,"Wood");Part(plant,"Low Poly Oval Leaf",tip,leafMesh,"Leaf").localRotation=Quaternion.Euler(10+(i%3)*12,i*137,0);}
            Solid(plant,new Vector3(0,.21f,0),new Vector3(.47f,.39f,.47f));
        }
        private static void Wastebasket(Transform p)
        {
            var b=Node(p,"Wastepaper Basket",new Vector3(4.51f,0,4.15f));
            Ring(b,"Top Rim",new Vector3(0,.35f,0),.14f,.008f,"DarkMetal",Quaternion.Euler(90,0,0));Ring(b,"Bottom Rim",new Vector3(0,.04f,0),.105f,.007f,"DarkMetal",Quaternion.Euler(90,0,0));
            for(int i=0;i<16;i++){float a=i*Mathf.PI*2/16;Rod(b,"Wire Rib",new Vector3(Mathf.Cos(a)*.105f,.04f,Mathf.Sin(a)*.105f),new Vector3(Mathf.Cos(a)*.14f,.35f,Mathf.Sin(a)*.14f),.003f,"DarkMetal");}
            for(int i=0;i<3;i++)Ball(b,"Crumpled Paper",new Vector3(-.05f+i*.05f,.12f+i*.025f,0),new Vector3(.09f,.10f,.08f),"Paper");Solid(b,new Vector3(0,.19f,0),new Vector3(.28f,.34f,.28f));
        }
    }
}
