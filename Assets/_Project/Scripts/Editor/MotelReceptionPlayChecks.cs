using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;
using Device=Motel.ReceptionDeskControl.Device;

namespace Motel.Editor
{
    [InitializeOnLoad] public static class MotelReceptionPlayChecks
    {
        private const string Key="Motel.Reception.ShortCheck",Report="Logs/ReceptionHall/Play.txt";
        private static readonly BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
        private sealed class Step{public string Name;public Func<bool> Run;}
        private static readonly List<Step> steps=new List<Step>();
        private static FirstPersonController player;private static CharacterController body;private static MotelLoopController loop;private static DialogueController dialogue;
        private static int index,frame;private static bool ready,initialized;private static double deadline,stepTime;
        static MotelReceptionPlayChecks()
        {
            EditorApplication.update+=Tick;EditorApplication.playModeStateChanged+=s=>{if(s==PlayModeStateChange.EnteredPlayMode)ready=true;if(s==PlayModeStateChange.EnteredEditMode){ready=false;if(SessionState.GetBool(Key,false))Finish(false,"Play stopped externally");}};
        }
        [MenuItem("Motel/Run Short Reception Hall Checks")]
        public static void Begin()
        {
            Guard();Directory.CreateDirectory("Logs/ReceptionHall");Validate();
            File.WriteAllText(Report,"RUNNING: local reception only; real original CharacterController, normal speed, isolated save; handlers after first-solid rays, not physical keyboard/mouse.\n");
            SessionState.SetString(Key+"Save",UserHash());SessionState.SetBool(Key,true);ready=initialized=false;index=frame=0;deadline=EditorApplication.timeSinceStartup+160;
            EditorApplication.isPaused=false;EditorApplication.isPlaying=true;EditorApplication.ExecuteMenuItem("Window/General/Game");
        }
        private static void Guard(){var s=SceneManager.GetActiveScene();if(EditorApplication.isPlayingOrWillChangePlaymode||s.isDirty||s.path!=MotelBlockoutSceneCreator.ScenePath)throw new Exception("Open saved MotelBlockout outside Play Mode.");}
        private static void Validate()
        {
            var root=GameObject.Find("Motel Blockout").transform;Require(root.Cast<Transform>().Count(t=>t.name=="Reception Hall")==1,"Duplicate reception");
            foreach(string old in new[]{"Reception Counter","Reception Countertop","Reception Front Panel","Reception Monitor"})Require(root.Find("Furniture/"+old)==null,"Old counter/collider remains "+old);
            Require(root.GetComponentsInChildren<GuestRegister>(true).Length==1&&root.GetComponentsInChildren<MotelFloorPlan>(true).Length==1&&root.GetComponentsInChildren<RoomKeysPickup>(true).Length==1,"Duplicate interactives");
            var loop=root.GetComponentInChildren<MotelLoopController>(true);var data=new SerializedObject(loop);
            Require(data.FindProperty("receptionClock").objectReferenceValue==root.Find("Time Loop/Reception Clock/Digital Time").GetComponent<TextMesh>(),"Clock reference replaced");
            var player=Object.FindAnyObjectByType<FirstPersonController>();Require(Vector3.Distance(player.transform.position,new Vector3(MotelBlockoutPlan.Create().SpawnX,.05f,-13.6f))<.001f&&Quaternion.Angle(player.transform.rotation,Quaternion.Euler(0,90,0))<.01f,"Start changed");
            var door=root.Find("Doors/Main Entrance").GetComponent<PrototypeDoor>();Require(new SerializedObject(door).FindProperty("openAngle").floatValue==-95,"Main door angle changed");
            var desk=root.Find("Reception Hall/ReceptionDesk");Require(desk!=null&&Quaternion.Angle(desk.rotation,Quaternion.Euler(0,90,0))<.01f&&Mathf.Abs(desk.position.z+13.6f)<.001f,"Counter not facing entrance");
            var panel=door.GetComponentInChildren<BoxCollider>().transform;
            Require(Mathf.Abs(panel.localPosition.x-panel.localScale.x/2-.0035f)<.0001f &&
                Mathf.Abs(panel.localPosition.z+panel.localScale.z/2+.004f)<.0001f,"Main door hinge line");
            var room=root.Find("Reception Hall");
            var seat=room.Find("Reception Office Chair").GetComponent<BoxCollider>().bounds;
            float gap=desk.GetComponentsInChildren<BoxCollider>().Min(c=>c.bounds.min.x)-seat.max.x;
            Require(gap>.82f,"Narrow operator aisle: "+gap);
            var clock=root.Find("Time Loop/Reception Clock");
            float left=Vector3.Angle(-clock.forward,-desk.forward);
            Require(left>=5&&left<=10&&Vector3.Dot(-clock.forward,desk.right)<0,"Clock should face the ledger");
            var basket=room.Find("Guest refreshment corner/Lined waste basket/Basket body").GetComponent<Collider>();
            Require(Vector3.Distance(basket.bounds.size,new Vector3(.302f,.36f,.302f))<.01f,"Oversized bin collider "+basket.bounds);
            var devices=room.GetComponentsInChildren<ReceptionDeskControl>(true);
            Require(devices.Length==4&&devices.Select(c=>c.Kind).Distinct().Count()==4,"Incomplete or duplicate desk buttons");
            Require(devices.Where(c=>c.Kind!=Device.Bell).All(c=>Vector3.Distance(c.transform.lossyScale,Vector3.one*.5f)<.001f),"Switch size");
            Require(root.GetComponentsInChildren<SevenSegmentClock>(true).Length==1,"Digital display count");
            var lights=room.GetComponentsInChildren<Light>().Where(l=>l.name.StartsWith("Ceiling light ")).ToArray();
            Require(lights.Length==4 && lights.All(l=>l.shadows==LightShadows.Soft&&l.intensity==lights[0].intensity&&
                l.color==lights[0].color&&l.range==lights[0].range),"Mismatched ceiling lights");
            foreach(float x in new[]{.35f,4.05f})foreach(float z in new[]{-16.6f,-12.8f})
                Require(lights.Any(l=>Vector3.Distance(l.transform.position,new Vector3(x,2.527f,z))<.001f),"Ceiling spacing");
            var rotor=desk.Find("Table fan/Fan rotor");
            foreach(var p in rotor.GetComponent<MeshFilter>().sharedMesh.vertices)
            {
                float r=p.x*p.x+p.y*p.y;
                Require(r<.19f*.19f&&Mathf.Abs(p.z)+.0045f<.011f+.063f*(1-r/(.199f*.199f)),"Blade touches grille");
            }
            var plan=MotelBlockoutPlan.Create();foreach(var b in plan.Boxes.Where(b=>b.Name.StartsWith("Reception")||b.Name=="Service East Segment 0"||b.Name=="Service East Segment 1"))
            {var t=root.Find(b.Group+"/"+b.Name);Require(t!=null&&Vector3.Distance(t.localPosition,new Vector3(b.X,b.Y,b.Z))<.001f&&Vector3.Distance(t.localScale,new Vector3(b.Width,b.Height,b.Depth))<.001f,"Reception structure differs from generator "+b.Name);}
            Physics.SyncTransforms();foreach(var w in plan.Windows.Where(w=>w.Name.StartsWith("Reception")))
            {
                Vector3 center=new Vector3(w.X,(w.SillHeight+w.TopHeight)/2,w.Z)+(w.AlongZ?Vector3.forward:Vector3.right)*(w.Width*.20f);
                Vector3 from=center+(w.AlongZ?Vector3.left:Vector3.forward)*.6f;
                Require(Physics.Raycast(from,(center-from).normalized,out var hit,1f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)&&hit.collider.name==w.Name+" Glass","Window probe misses glazing "+w.Name+" hit="+(hit.collider==null?"none":hit.collider.name));
            }
            var v=new SerializedObject(root.GetComponentInChildren<VadimEvacuee>(true));
            Require(v.FindProperty("roomKey").objectReferenceValue==root.GetComponentsInChildren<ReceptionKey>(true).Single(),"Key pickup link");
            Require(root.GetComponentsInChildren<Transform>(true).Count(t=>t.name=="Desk pen")==1,"Duplicate pen");
            Require(Vector3.Distance(((Transform)v.FindProperty("receptionPoint").objectReferenceValue).position,MotelVadimSceneSetup.Counter)<.001f,"Vadim reception point moved");
            var jade=desk.Find("Counter plant").GetComponent<Renderer>();
            Require(jade.bounds.size.y>=.25f&&jade.bounds.size.y<=.35f&&jade.bounds.size.x<.32f,"Jade outside desk footprint");
            var plates=room.Find("Key rack/Hooks and cabinet").GetComponent<Renderer>().sharedMaterials.Single(m=>m.name=="RoomPlates");
            Require(plates.GetTexture("_BaseMap").width>=1024&&plates.GetFloat("_Smoothness")<.2f,"Unreadable plates");
            var plant=root.Find("Reception Hall/Waiting Potted Plant");
            foreach(var filter in plant.GetComponentsInChildren<MeshFilter>())
            foreach(var vertex in filter.sharedMesh.vertices)
            {
                Vector3 p=filter.transform.TransformPoint(vertex);
                Require(p.x<5.92f&&p.z> -18.52f,"Plant outside reception");
                if(p.y>1.045f&&p.y<1.104f)
                    Require((p.x>5.05f||p.z> -18.36f)&&(p.z< -16.145f||p.x<5.75f),"Leaf at sill");
            }
            foreach(var renderer in root.Find("Reception Hall").GetComponentsInChildren<Renderer>())Require(renderer.sharedMaterial!=null&&renderer.sharedMaterial.shader.isSupported,"Missing material "+renderer.name);
            File.WriteAllText("Logs/ReceptionHall/Static.txt","PASS: saved reception shell matches generator; 3 open glazed apertures; one clock/register/plan/key pickup; aligned start, arrival point and 95-degree main door, hinge and jamb; four controls, 2x2 ceiling grid, fan sweep and digital clock. Office chair aisle "+gap.ToString("F3")+" m.\n");
        }
        private static void Tick()
        {
            if(!ready||!SessionState.GetBool(Key,false)||!EditorApplication.isPlaying||EditorApplication.isCompiling)return;
            Application.runInBackground=true;EditorApplication.QueuePlayerLoopUpdate();if(frame==Time.frameCount||Time.frameCount<5)return;frame=Time.frameCount;
            try
            {
                if(!initialized)
                {
                    player=Object.FindAnyObjectByType<FirstPersonController>();body=player.GetComponent<CharacterController>();loop=Object.FindAnyObjectByType<MotelLoopController>();dialogue=Object.FindAnyObjectByType<DialogueController>();
                    typeof(MotelLoopController).GetField("knowledge",BindingFlags.Static|BindingFlags.NonPublic).SetValue(null,new ObservationStore(Path.GetFullPath("Temp/Reception-"+Guid.NewGuid().ToString("N")+".json")));
                    Build();initialized=true;
                }
                if(loop!=null && loop.IsPaused)typeof(MotelLoopController).GetMethod("SetPaused",Private).Invoke(loop,new object[]{false});
                Require(EditorApplication.timeSinceStartup<deadline,"Overall timeout");
                if(index==steps.Count){Require(UserHash()==SessionState.GetString(Key+"Save",""),"User observations changed");Finish(true,"Local reception: register, plan, duplicates, counter, corridor, booking, outlined key 2, check-in, door, table aisle, furniture, blocked drawer, four buttons, clock and one reset. User save unchanged.");return;}
                Require(EditorApplication.timeSinceStartup-stepTime<22,"Timed out "+steps[index].Name+" P="+(body==null?"loading":body.transform.position.ToString()));
                if(steps[index].Run()){File.AppendAllText(Report,"t="+loop.Elapsed.ToString("F2")+" "+steps[index].Name+"\n");index++;stepTime=EditorApplication.timeSinceStartup;}
            }catch(Exception e){Finish(false,"step="+index+" "+e);}
        }
        private static void LookAndVerify(Component item,bool expectContour,string photo=null)
        {
            Physics.SyncTransforms();
            var camera=player.GetComponentInChildren<Camera>();
            var interactor=player.GetComponent<PrototypeInteractor>();
            var type=typeof(PrototypeInteractor);var old=camera.transform.rotation;var fov=camera.fieldOfView;
            var outlines=type.GetField("outlines",Private).GetValue(interactor);
            var list=(System.Collections.IList)outlines.GetType().GetField("draws",Private).GetValue(outlines);
            void Aim(Vector3 direction,Component target,bool visible)
            {
                var hit=type.GetMethod("Trace",Private).Invoke(interactor,new object[]{direction});
                if(target!=null)Require(hit!=null&&ReferenceEquals(hit.GetType().GetField("owner").GetValue(hit),target),"Wrong first target: "+target.name);
                type.GetField("aimed",Private).SetValue(interactor,hit);
                outlines.GetType().GetMethod("Clear").Invoke(outlines,null);
                type.GetMethod("CollectVisible",Private).Invoke(interactor,null);
                Require((list.Count>0)==visible,"Unexpected contour count "+list.Count+" for "+target);
                foreach(var draw in list)
                {
                    var r=(Renderer)draw.GetType().GetField("renderer").GetValue(draw);
                    Require(r.transform.IsChildOf(target.transform),"Unrelated mesh highlighted");
                    if(target is MotelFloorPlan p)Require(r.transform==p.Fragment,"Outline includes plan backing");
                    if(target is ReceptionCompartment)Require(r.GetComponentInParent<RoomKeysPickup>()==null,"Tray highlights keys");
                }
            }
            try
            {
                var first=item.GetComponentsInChildren<Collider>().First(c=>c.enabled);
                camera.transform.LookAt(first.bounds.center+(item is VadimEvacuee?Vector3.up*.55f:Vector3.zero));
                Aim(camera.transform.forward,item,expectContour);
                if(photo!=null)
                {
                    camera.fieldOfView=photo=="SpareKeys"?25:photo=="Paper"?42:55;
                    Capture(camera,"Reception-"+photo+".png");
                }
                Aim(Vector3.up,null,false);
            }
            finally
            {
                camera.transform.rotation=old;camera.fieldOfView=fov;
                type.GetField("aimed",Private).SetValue(interactor,null);
                outlines.GetType().GetMethod("Clear").Invoke(outlines,null);
            }
        }

        private static void SceneShot(string title,Vector3 from,Vector3 to,float fov)
        {
            var c=player.GetComponentInChildren<Camera>();var old=c.transform.rotation;
            var eye=c.transform.position;float angle=c.fieldOfView;
            try
            {
                c.fieldOfView=fov;c.transform.position=from;c.transform.LookAt(to);
                Capture(c,"Reception-"+title+".png");
            }
            finally{c.transform.SetPositionAndRotation(eye,old);c.fieldOfView=angle;}
        }

        private static void Build()
        {
            steps.Clear();stepTime=EditorApplication.timeSinceStartup;
            var register=Object.FindAnyObjectByType<GuestRegister>();var map=Object.FindAnyObjectByType<MotelFloorPlan>();var keys=Object.FindAnyObjectByType<RoomKeysPickup>();var family=Object.FindAnyObjectByType<FamilyEpisode>();var vadim=Object.FindAnyObjectByType<VadimEvacuee>();
            var key=Object.FindAnyObjectByType<ReceptionKey>();
            Act("initial rack and blocked key",()=>{Rack("12356");key.Interact();Require(!key.Available&&!vadim.CarryingKey,"Key before booking");});

            Act("existing register from original start",()=>{Ray(register);register.Interact();Require(dialogue.IsOpen&&dialogue.Participant==register&&register.EntryCount==2,"Register interaction/data");dialogue.Close();});
            var furniture=Object.FindObjectsByType<ReceptionCompartment>();
            Act("24 closed fronts, ring hidden",()=>{
                Require(furniture.Length==24&&furniture.Count(f=>f.IsDoor)==3&&furniture.All(f=>f.IsClosed),"Compartment count");
                keys.Interact();Require(!keys.Available&&!family.HasKeys,"Closed drawer gave out keys");
            });
            var devices=Object.FindObjectsByType<ReceptionDeskControl>().ToDictionary(c=>c.Kind);
            var display=Object.FindAnyObjectByType<SevenSegmentClock>();
            Act("powered lamp, terminal and advancing clock at start",()=>CheckDefaults());
            Walk(.97f,-13.6f);
            Controls(devices);
            Walk(.53f,-12.427f);
            Act("target drawer only",()=>{LookAndVerify(keys.Drawer,true,"Tray");keys.Drawer.Toggle();});
            Wait("counter opens",()=>keys.Available);
            Act("exposed key ring owns the ray",()=>{
                LookAndVerify(keys,true,"SpareKeys");keys.Interact();
                Require(family.HasKeys&&!keys.gameObject.activeSelf,"Duplicate pickup");
                keys.Drawer.Toggle();
            });
            Wait("drawer closes",()=>keys.Drawer.IsClosed);
            DrawerPressure(furniture);
            Walk(-.37f,-15.08f);
            Act("folded paper only",()=>{LookAndVerify(map,true,"Paper");map.Interact();map.Interact();});
            Wait("unfold",()=>map.Revealed);
            Act("one fact and no auto-dialogue",()=>{
                var store=(ObservationStore)typeof(MotelLoopController).GetField("knowledge",BindingFlags.Static|BindingFlags.NonPublic).GetValue(null);
                Require(!dialogue.IsOpen&&!map.Available&&MotelLoopController.KnowsPassage&&store.Facts.Count(f=>f==ObservationStore.PassageFact)==1,"Bad passage state");
                SceneShot("Unfolded",new Vector3(-.26f,1.66f,-15.49f),new Vector3(-1.44f,1.65f,-15.49f),52);
            });
            Walk(-.37f,-13.6f);
            // Step outside the arc of the hinged door after passing behind the chair.
            Walk(.004f,-13.6f);
            var cupboard=furniture.Single(f=>f.name=="Cupboard 3");
            Act("cupboard handle operable",()=>{LookAndVerify(cupboard,true);cupboard.Toggle();});
            Wait("cabinet on hinge",()=>cupboard.IsFullyOpen);
            Act("open cabinet collider",()=>{
                Require(Quaternion.Angle(cupboard.transform.localRotation,Quaternion.identity)>88,"Bad hinge");
                SceneShot("Cupboard",new Vector3(.302f,1.137f,-13.419f),new Vector3(-1.17f,.425f,-13.94f),49);
                cupboard.Toggle();
            });
            Wait("cabinet closed",()=>cupboard.IsClosed);
            Act("open all fronts",()=>{foreach(var part in furniture)part.Toggle();});
            Wait("every tray and hinge at travel limit",()=>furniture.All(f=>f.IsFullyOpen));
            Act("moving colliders independent",()=>{
                Physics.SyncTransforms();
                foreach(var p in furniture)
                {
                    foreach(var box in p.GetComponentsInChildren<BoxCollider>())
                    foreach(var other in Physics.OverlapBox(box.bounds.center,box.size*.494f,box.transform.rotation))
                    {
                        if(other.transform.IsChildOf(p.transform)||other.GetComponentInParent<ReceptionCompartment>()==null)continue;
                        throw new Exception(p.name+" hits "+other.name);
                    }
                }
                SceneShot("Storage",new Vector3(.927f,1.74f,-13.04f),new Vector3(-1.07f,.503f,-13.673f),62);
                foreach(var part in furniture)part.Toggle();
            });
            Wait("all fronts closed",()=>furniture.All(f=>f.IsClosed));
            Walk(.97f,-13.6f);Walk(.97f,-11.55f);Walk(4.8f,-11.55f);Walk(4.8f,-10.25f);Walk(4.8f,-11.55f);
            Wait("Vadim reaches the counter",()=>vadim.CurrentStage==VadimEvacuee.Stage.AtReception);
            Walk(.97f,-11.55f);Walk(.97f,-13.6f);
            Act("check booking and return to it without premature check-in",()=>{
                LookAndVerify(vadim,false);vadim.Interact();
                Require(dialogue.IsOpen&&dialogue.Participant==vadim,"Vadim not reachable across counter");
                dialogue.Choose(0);dialogue.Close();vadim.Interact();dialogue.Choose(0);
                Require(vadim.BookingChecked&&!vadim.KeyIssued&&!vadim.CarryingKey&&!dialogue.IsOpen&&register.EntryCount==2,"Booking order");
            });
            Wait("key enabled",()=>key.Available&&key.GetComponent<Collider>().enabled);
            Walk(-.34f,-13.6f);
            Act("key 2 focused silhouette",()=>CheckOutline(key));
            Act("take key 2, no automatic issuance",()=>{
                Ray(key); key.Interact(); key.Interact();
                Require(vadim.CarryingKey&&!vadim.KeyIssued&&!key.GetComponent<Collider>().enabled,"Key not held exactly once");
                Rack("1356");
            });
            Walk(.97f,-13.6f);
            var terminal=devices[Device.Computer];
            var screen=Part<Renderer>(terminal,"display");
            Act("switch terminal off before issuing key",()=>{LookAndVerify(terminal,true);terminal.Interact();});
            Act("issue key and write register",()=>{
                Ray(vadim,true);vadim.Interact();dialogue.Choose(0);
                Require(vadim.CheckedIn&&!vadim.CarryingKey&&register.EntryCount==3,"Check-in failed");
                dialogue.Choose(0);Rack("1356");
            });
            Wait("Vadim leaves reception into service corridor",()=>vadim.transform.position.z> -10.2f);
            Act("re-enable terminal with new arrival",()=>{
                Require(!screen.enabled&&screen.sharedMaterial.name=="Terminal1","Check-in changed power or lost terminal data");
                LookAndVerify(terminal,true);terminal.Interact();
                Require(screen.enabled&&screen.sharedMaterial.name=="Terminal1","Check-in screen lost");
                SceneShot("ComputerOn",new Vector3(1.26f,1.51f,-14.656f),new Vector3(2.24f,.953f,-14.752f),48);
            });
            Walk(.97f,-11.55f);Walk(4.8f,-11.55f);Walk(4.8f,-13.6f);
            var door=GameObject.Find("Motel Blockout/Doors/Main Entrance").GetComponent<PrototypeDoor>();
            Quaternion closed=Quaternion.Euler(0,90,0);
            Act("Vadim closed the entrance after crossing",()=>{
                Require(!door.IsOpenRequested&&Quaternion.Angle(door.transform.rotation,closed)<.05f,"Entrance left open after arrival");
                LookAndVerify(door,true);door.Toggle();
            });
            Wait("main entrance is fully open at 95 degrees",()=>door.IsFullyOpen&&Mathf.Abs(Quaternion.Angle(door.transform.rotation,closed)-95)<.1f);
            Act("open hinge and door edge",()=>{
                SceneShot("Hinge",new Vector3(5.52f,1.408f,-13.29f),new Vector3(6.125f,1.136f,-12.999f),60);
                SceneShot("Pin",new Vector3(6.48f,1.19f,-12.55f),new Vector3(6.09f,1.145f,-12.89f),34);
                SceneShot("DoorOpen",new Vector3(4.131f,1.56f,-14.07f),new Vector3(6,1.145f,-13.6f),73);
            });
            Walk(6.8f,-13.6f);
            double blockedAt=0;
            Act("request guest close with player in swing",()=>{blockedAt=loop.Elapsed;door.CloseBehindGuest();});
            Wait("occupied entrance stays open",()=>{
                Require(door.IsFullyOpen,"Entrance moved through player");
                return loop.Elapsed-blockedAt>.4f;
            });
            Walk(4.8f,-13.6f);
            Wait("entrance closes after player clears swing",()=>Quaternion.Angle(door.transform.rotation,closed)<.05f);
            Act("manual reopening still works",()=>{LookAndVerify(door,true);door.Toggle();});
            Wait("entrance opens for player",()=>door.IsFullyOpen);
            Act("main entrance closes",()=>{LookAndVerify(door,true);door.Toggle();});
            Wait("main entrance returned to frame",()=>Quaternion.Angle(door.transform.rotation,closed)<.05f);
            Walk(3.75f,-13.6f);Push("guest counter blocks capsule",new Vector3(2.26f,0,-13.6f));
            Walk(3.49f,-13.6f);Walk(3.49f,-15.6f);
            Push("coffee table blocks capsule",new Vector3(3.49f,0,-16.32f));
            Walk(3.49f,-15.6f);
            // Check both exits from the former trap, including the turn next to the plant.
            Walk(4.46f,-15.6f);Walk(4.46f,-17.04f);Walk(4.78f,-17.04f);
            Act("view from lounge corner",()=>{
                var eye=player.GetComponentInChildren<Camera>();
                SceneShot("TablePath",eye.transform.position,new Vector3(3.49f,.442f,-16.32f),eye.fieldOfView);
            });
            Walk(2.42f,-17.04f);Walk(2.42f,-15.6f);Walk(3.49f,-15.6f);
            Walk(2.42f,-15.6f);Walk(2.42f,-17.04f);Walk(4.78f,-17.04f);
            Walk(4.46f,-17.04f);Walk(4.46f,-15.6f);Walk(2.26f,-15.6f);Walk(2.26f,-17.8f);
            Push("sofa blocks capsule",new Vector3(3.7f,0,-17.93f));
            Walk(2.15f,-17.25f);Walk(0f,-17.25f);Walk(-.34f,-17.66f);
            Push("waste basket blocks capsule",new Vector3(-1.168f,0,-17.664f));
            Walk(-.54f,-17.66f);Walk(-.54f,-18.159f);Walk(-1.132f,-18.159f);
            Push("basket also blocks from side",new Vector3(-1.168f,0,-17.664f));
            Walk(-.50f,-18.159f);Walk(-.50f,-17.39f);
            Act("clock and monitor before reset",()=>{
                CheckTime(display);
                Require(display.DisplayedTime!="20:16:00","Time did not advance");
                foreach(var kind in new[]{Device.Lamp,Device.Computer,Device.Fan})devices[kind].Interact();
            });
            var first=loop;
            Act("leave a drawer open before reload",()=>keys.Drawer.Toggle());
            Wait("open for reload",()=>keys.Drawer.IsFullyOpen);
            Act("request one scene reload",()=>Require(loop.RequestAccident(false),"Reset refused"));
            Wait("new shift",()=>{
                var next=Object.FindAnyObjectByType<MotelLoopController>();
                if(next==null||next==first)return false;
                loop=next;player=Object.FindAnyObjectByType<FirstPersonController>();
                body=player.GetComponent<CharacterController>();return true;
            });
            Act("rack restored and no check-in from old shift",()=>{
                Rack("12356");
                CheckDefaults();
                Require(loop.Elapsed<3,"Clock did not restart");
                Require(Object.FindObjectsByType<ReceptionCompartment>().All(x=>x.IsClosed)&&
                    Object.FindAnyObjectByType<MotelFloorPlan>().Available&&MotelLoopController.KnowsPassage,"Paper or cabinet reset");
                var v=Object.FindAnyObjectByType<VadimEvacuee>();
                Require(!v.CarryingKey&&!v.BookingChecked&&!v.KeyIssued&&!Object.FindAnyObjectByType<ReceptionKey>().Available&&
                    Object.FindAnyObjectByType<GuestRegister>().EntryCount==2&&!Object.FindAnyObjectByType<FamilyEpisode>().HasKeys,"State leaked");
            });
        }
        private static void CheckTime(SevenSegmentClock clock)
        {
            string actual=TimeSpan.FromSeconds(20*3600+16*60+(int)loop.Elapsed).ToString(@"hh\:mm\:ss");
            Require(clock.DisplayedTime==actual&&clock.GetComponent<TextMesh>().text==actual,"Clock mismatch "+clock.DisplayedTime+" / "+actual);
            var slots=(MeshFilter[])typeof(SevenSegmentClock).GetField("slots",Private).GetValue(clock);
            for(int i=0;i<6;i++)Require(slots[i].sharedMesh.name.EndsWith(" "+actual[i+i/2]),"Digit "+i+" "+slots[i].sharedMesh.name);
        }

        private static void CheckDefaults()
        {
            var controls=Object.FindObjectsByType<ReceptionDeskControl>();
            Require(controls.Length==4&&controls.All(c=>c.On==(c.Kind==Device.Lamp||c.Kind==Device.Computer)&&c.Speed==0),"Device state leaked");
            CheckTime(Object.FindAnyObjectByType<SevenSegmentClock>());
        }

        private static T Part<T>(ReceptionDeskControl item,string name)=>(T)typeof(ReceptionDeskControl).GetField(name,Private).GetValue(item);

        private static void Controls(Dictionary<Device,ReceptionDeskControl> devices)
        {
            var lamp=devices[Device.Lamp];var fan=devices[Device.Fan];
            var pc=devices[Device.Computer];var bell=devices[Device.Bell];
            var crt=Part<Renderer>(pc,"display");
            var motor=fan.GetComponent<AudioSource>();var rotor=Part<Transform>(fan,"blades");
            var axis=rotor.forward;var hub=rotor.position;var cage=rotor.parent.rotation;
            var rocker=lamp.transform.localRotation;
            var light=Part<Light>(lamp,"lamp");var bulb=Part<Renderer>(lamp,"indicator");
            var lit=bulb.sharedMaterial;
            var reflector=Part<Renderer>(lamp,"secondaryIndicator");
            var warm=reflector.sharedMaterial;
            Require(light.type==LightType.Spot&&light.shadows==LightShadows.Soft&&
                    lit.IsKeywordEnabled("_EMISSION")&&warm.IsKeywordEnabled("_EMISSION"),"Missing beam, soft shadows or glow");
            var bellButton=Part<Transform>(bell,"button");var rest=bellButton.localPosition;
            var eye=new Vector3(1.09f,1.44f,-13.619f);var target=new Vector3(2.139f,.875f,-13.523f);
            Act("bell focus, stroke and spatial sound",()=>{
                LookAndVerify(bell,true);
                Require(bell.Prompt=="E – Позвонить","Bell prompt");
                bell.Interact();bell.Interact();
                var audio=bell.GetComponent<AudioSource>();
                Require(!bell.Available&&audio.clip!=null&&audio.spatialBlend==1&&audio.clip.length>1,"Bell retrigger or sound");
            });
            bool pressed=false;
            Wait("plunger returns, repeat bell",()=>{
                if(bellButton.localPosition.y<rest.y-.001f)pressed=true;
                if(!bell.Available)return false;
                Require(pressed&&Vector3.Distance(bellButton.localPosition,rest)<.0001f,"Plunger did not move or return");
                bell.Interact();return !bell.Available;
            });
            // Capturing and encoding the PNG may take longer than the entire plunger stroke.
            Act("bell close-up",()=>SceneShot("Bell",new Vector3(2.246f,1.339f,-13.11f),new Vector3(2.65f,1.14f,-13.07f),32));
            Act("lamp rocker off",()=>{
                LookAndVerify(lamp,true);SceneShot("LampOn",eye,target,56);
                SceneShot("Switch",new Vector3(1.798f,.964f,-13.144f),new Vector3(2.035f,.785f,-13.09f),36);
                lamp.Interact();
                Require(!lamp.On&&!light.enabled&&bulb.sharedMaterial!=lit&&!bulb.sharedMaterial.IsKeywordEnabled("_EMISSION")&&
                    !reflector.sharedMaterial.IsKeywordEnabled("_EMISSION")&&Quaternion.Angle(rocker,lamp.transform.localRotation)>20&&lamp.GetComponent<AudioSource>().clip,"Lamp off");
            });
            Wait("lamp dark",()=>lamp.Available);
            Act("lamp rocker on",()=>{
                SceneShot("LampOff",eye,target,56);LookAndVerify(lamp,true);lamp.Interact();
                Require(lamp.On&&light.enabled&&bulb.sharedMaterial==lit&&reflector.sharedMaterial==warm,"Lamp on");
            });
            Act("power button and CRT off",()=>{
                LookAndVerify(pc,true);pc.Interact();
                Require(!pc.On&&!crt.enabled&&Part<Renderer>(pc,"indicator").sharedMaterial==Part<Material>(pc,"dark")&&
                    Part<Renderer>(pc,"secondaryIndicator").sharedMaterial==Part<Material>(pc,"dark"),"Dark CRT and both LEDs");
            });
            Wait("computer dark",()=>pc.Available);
            Act("power button and CRT on",()=>{
                SceneShot("ComputerOff",new Vector3(1.26f,1.51f,-14.656f),new Vector3(2.24f,.953f,-14.752f),48);
                LookAndVerify(pc,true);pc.Interact();Require(pc.On&&crt.enabled&&crt.sharedMaterial!=null,"Terminal");
            });
            // Walk through the operator aisle in both directions. The return via the rear tests the credenza gap.
            Walk(1.21f,-13.6f);Walk(1.21f,-15.27f);
            Act("fan button and grille",()=>{LookAndVerify(fan,true);fan.Interact();Require(fan.On&&motor.loop&&motor.spatialBlend==1,"Fan motor");});
            bool spedUp=false,slowedDown=false;
            Wait("spin up on shaft",()=>{
                if(fan.Speed>0&&fan.Speed<1)spedUp=true;
                if(fan.Speed<1)return false;
                Require(spedUp&&motor.volume>.15f&&motor.clip&&Vector3.Distance(rotor.forward,axis)<.0001f&&rotor.position==hub&&rotor.parent.rotation==cage,"Fan shaft");
                SceneShot("FanOn",new Vector3(1.985f,1.412f,-14.43f),new Vector3(2.545f,1.37f,-14.90f),50);
                LookAndVerify(fan,true);fan.Interact();return true;
            });
            Wait("fan coasts to rest and mutes",()=>{
                if(fan.Speed>0&&fan.Speed<1)slowedDown=true;
                if(fan.Speed>0)return false;
                Require(slowedDown&&!fan.On&&motor.volume==0&&!motor.isPlaying,"Motor still playing");return true;
            });
            Walk(1.21f,-13.6f);
        }

        private static void DrawerPressure(ReceptionCompartment[] furniture)
        {
            var desk=furniture.Single(f=>f.name=="Desk drawer 3");
            var archive=furniture.Single(f=>f.name=="Archive drawer 8");
            Act("extend lowest counter tray",desk.Toggle);
            Wait("counter tray out",()=>desk.IsFullyOpen);
            Push("low desk drawer front",new Vector3(1.60f,0,-12.427f));
            Walk(.61f,-12.427f);Walk(.61f,-11.65f);Walk(1.481f,-11.65f);
            Push("low desk drawer side",new Vector3(1.481f,0,-12.427f));
            Walk(1.481f,-11.65f);Walk(-.37f,-11.65f);
            Act("release counter tray",desk.Toggle);
            Walk(-.37f,-15.692f);Walk(-.47f,-15.692f);
            float start=0;Vector3 at=default;
            Act("obstruct lowest archive tray",()=>{start=Time.time;at=body.transform.position;archive.Toggle();});
            Wait("drawer waits, capsule not displaced",()=>{
                if(Time.time-start<.61f)return false;
                Require(!archive.IsFullyOpen&&!archive.IsClosed&&Vector3.Distance(at,body.transform.position)<.03f,"Drawer obstructed: start="+at+" player="+body.transform.position+" tray="+archive.transform.position);
                return true;
            });
            Walk(.04f,-15.692f);
            Wait("archive tray resumes",()=>archive.IsFullyOpen);
            Push("low archive drawer front",new Vector3(-.84f,0,-15.692f));
            Walk(.04f,-15.692f);Walk(.04f,-16.46f);Walk(-.745f,-16.46f);
            Push("low archive drawer side",new Vector3(-.745f,0,-15.692f));
            Walk(-.745f,-16.46f);Walk(.04f,-16.46f);
            Act("release archive tray",archive.Toggle);
            Wait("both colliders back",()=>archive.IsClosed&&desk.IsClosed);
        }
        private static void Rack(string shown)
        {
            var rack=GameObject.Find("Motel Blockout/Reception Hall/Key rack").transform;
            for(int i=1;i<=8;i++)
                Require(rack.Find("Room "+i+"/Key "+i).gameObject.activeInHierarchy==shown.Contains(i.ToString()),"Unexpected hook "+i);
        }
        private static void CheckOutline(ReceptionKey key)
        {
            Ray(key);
            var c=player.GetComponentInChildren<Camera>();var use=player.GetComponent<PrototypeInteractor>();
            var type=typeof(PrototypeInteractor);var original=c.transform.rotation;var fov=c.fieldOfView;
            try
            {
                var pos=c.transform.position;
                var point=key.GetComponent<Collider>().bounds.center;
                try
                {
                    c.transform.position=point+Vector3.right*2.83f;
                    Require(type.GetMethod("Trace",Private).Invoke(use,new object[]{Vector3.left})==null,"Key targeted beyond reach");
                    c.transform.position=point-Vector3.right*.76f;
                    Require(type.GetMethod("Trace",Private).Invoke(use,new object[]{Vector3.right})==null,"Key targeted through exterior wall");
                }
                finally{c.transform.position=pos;}
                c.fieldOfView=53;
                c.transform.LookAt(point);
                var target=type.GetMethod("Trace",Private).Invoke(use,new object[]{c.transform.forward});
                Require(target!=null&&ReferenceEquals(target.GetType().GetField("owner").GetValue(target),key),"Wrong action targeted");
                var outlines=type.GetField("outlines",Private).GetValue(use);
                outlines.GetType().GetMethod("Clear").Invoke(outlines,null);
                var before=Capture(c,"Key-Base.png",true);
                type.GetField("aimed",Private).SetValue(use,target);
                type.GetMethod("CollectVisible",Private).Invoke(use,null);
                var after=Capture(c,"Reception-Outline.png",true);
                int count=0;
                for(int y=330;y<750;y++)for(int x=768;x<960;x++)
                    if(after[y*1728+x].g>before[y*1728+x].g+24)count++;
                Require(count>80&&count<11000,"Unexpected outlined area "+count);
                File.AppendAllText(Report,"Distance and west wall block key. Key ROI illuminated edge pixels: "+count+"\n");
            }
            finally{c.fieldOfView=fov;c.transform.rotation=original;}
        }
        private static void Act(string name,Action action)=>steps.Add(new Step{Name=name,Run=()=>{action();return true;}});
        private static void Wait(string name,Func<bool> action)=>steps.Add(new Step{Name=name,Run=action});
        private static void Walk(float x,float z)=>Wait("walk "+x+","+z,()=>{Vector3 d=new Vector3(x,body.transform.position.y,z)-body.transform.position;if(d.magnitude<.055f)return true;body.Move(d.normalized*Mathf.Min(3*Time.deltaTime,d.magnitude));return false;});
        private static void Push(string name,Vector3 to)
        {
            float start=-1;
            Wait(name,()=>{
                if(start<0)start=Time.time;
                var d=new Vector3(to.x,body.transform.position.y,to.z)-body.transform.position;
                body.Move(d.normalized*3*Time.deltaTime);
                Require(body.transform.position.y<.095f,"Climbed furniture: "+name+" "+body.transform.position);
                if(Time.time-start<.65f)return false;
                Require(d.magnitude>.37f,"Reached blocked furniture interior: "+name+" "+body.transform.position);
                return true;
            });
        }
        private static void Ray(Component target,bool head=false)
        {
            Physics.SyncTransforms();var c=target.GetComponentsInChildren<Collider>().First(c=>c.enabled&&c.gameObject.activeInHierarchy);var from=player.GetComponentInChildren<Camera>().transform.position;Vector3 d=c.bounds.center+(head?Vector3.up*.55f:Vector3.zero)-from;
            Require(Physics.Raycast(from,d.normalized,out var hit,2.5f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)&&hit.collider.transform.IsChildOf(target.transform),"First-solid ray misses "+target.name+" from "+from+" hit="+(hit.collider==null?"none":hit.collider.name));
        }
        private static void ScaleReference(FirstPersonController player,Action<string,Vector3,Vector3,float> shot)
        {
            var ruler=new GameObject("1.80 m comparison only"){hideFlags=HideFlags.HideAndDontSave};
            var mat=AssetDatabase.LoadAssetAtPath<Material>(MotelReceptionArt.Folder+"/Materials/Plastic.mat");
            try
            {
                ruler.transform.position=new Vector3(3.28f,.004f,-13.6f);
                void Segment(PrimitiveType shape,Vector3 center,Vector3 size)
                {
                    var item=GameObject.CreatePrimitive(shape);
                    item.transform.SetParent(ruler.transform,false);item.transform.localPosition=center;item.transform.localScale=size;
                    item.GetComponent<Renderer>().sharedMaterial=mat;
                }
                Segment(PrimitiveType.Sphere,new Vector3(0,1.68f,0),new Vector3(.224f,.24f,.183f));
                Segment(PrimitiveType.Capsule,new Vector3(0,1.22f,0),new Vector3(.31f,.392f,.432f));
                foreach(float side in new[]{-.11f,.11f})
                {
                    Segment(PrimitiveType.Capsule,new Vector3(0,.499f,side),new Vector3(.152f,.484f,.175f));
                    Segment(PrimitiveType.Sphere,new Vector3(-.051f,.058f,side),new Vector3(.265f,.116f,.126f));
                    Segment(PrimitiveType.Capsule,new Vector3(0,1.136f,side*2.35f),new Vector3(.115f,.367f,.119f));
                }
                shot("Height",new Vector3(3.883f,1.65f,-11.38f),new Vector3(2.53f,.934f,-13.66f),player.GetComponentInChildren<Camera>().fieldOfView);
            }
            finally{Object.DestroyImmediate(ruler);}
        }

        [MenuItem("Motel/Render Reception Hall Views")]
        public static void RenderViews()
        {
            var player=Object.FindAnyObjectByType<FirstPersonController>();
            if(player==null||SceneManager.GetActiveScene().path!=MotelBlockoutSceneCreator.ScenePath)throw new Exception("Open MotelBlockout.");
            Directory.CreateDirectory("Logs/ReceptionHall");
            var g=new GameObject("Temporary Reception Photo Camera");
            var c=g.AddComponent<Camera>(); c.CopyFrom(player.GetComponentInChildren<Camera>());c.enabled=false;c.nearClipPlane=.025f;
            void Shot(string title,Vector3 from,Vector3 to,float fov)
            {
                c.fieldOfView=fov;c.transform.position=from;c.transform.LookAt(to);Capture(c,"Reception-"+title+".png");
            }
            var roof=GameObject.Find("Motel Blockout").transform.Find("Ceilings");
            var visible=roof.gameObject.activeSelf;
            var hidden=new List<Renderer>();
            try
            {
                foreach(var label in Object.FindObjectsByType<WorldSign>())label.RefreshNow();
                float gameFov=player.GetComponentInChildren<Camera>().fieldOfView;
                Shot("Entrance",new Vector3(5.76f,1.65f,-13.55f),new Vector3(.3f,1.22f,-14.53f),gameFov);
                Shot("Overview",new Vector3(5.793f,1.611f,-12.918f),new Vector3(.69f,1.08f,-15.58f),73);
                Shot("Guest",new Vector3(4.97f,1.65f,-13.6f),new Vector3(.5f,1.22f,-13.6f),gameFov);
                Shot("CounterSide",new Vector3(1.1f,1.46f,-16.46f),new Vector3(2.23f,.69f,-14.31f),55);
                Shot("PhoneSide",new Vector3(1.46f,1.51f,-11.22f),new Vector3(2.26f,.774f,-12.97f),57);
                Shot("Windows",new Vector3(4.31f,1.622f,-13.017f),new Vector3(6.75f,1.442f,-12.13f),65);
                Shot("Outside",new Vector3(7.98f,1.777f,-16.127f),new Vector3(3.54f,1.40f,-14.775f),53);
                Shot("OutdoorPlant",new Vector3(3.94f,1.64f,-20.3f),new Vector3(4.56f,1.45f,-17.1f),67);
                Shot("Cooler",new Vector3(.84f,1.43f,-16.61f),new Vector3(-1.28f,.811f,-17.08f),49);
                Shot("Fold",new Vector3(-.69f,1.68f,-14.626f),new Vector3(-1.39f,1.449f,-15.095f),41);
                Shot("Plan",new Vector3(-.128f,1.61f,-15.46f),new Vector3(-1.44f,1.59f,-15.49f),54);
                Shot("Credenza",new Vector3(.92f,1.59f,-12.75f),new Vector3(-1.46f,1.24f,-14.26f),61);
                Shot("StorageWall",new Vector3(1.35f,1.524f,-13.713f),new Vector3(-1.366f,1.15f,-14.019f),63);
                Shot("Rug",new Vector3(4.82f,1.61f,-12.67f),new Vector3(5.48f,0,-13.7f),62);
                Shot("LoungeDetail",new Vector3(3.036f,1.25f,-16.733f),new Vector3(4.165f,.671f,-17.84f),54);
                Shot("Chair",new Vector3(-.18f,1.65f,-15.92f),new Vector3(1.08f,.745f,-14.14f),54);
                Shot("WorkRight",new Vector3(1.32f,1.52f,-14.972f),new Vector3(2.274f,1.063f,-14.611f),60);
                Shot("Fan",new Vector3(1.95f,1.604f,-15.79f),new Vector3(2.541f,1.36f,-14.911f),41);
                Shot("Mouse",new Vector3(1.455f,1.103f,-15.01f),new Vector3(1.875f,.787f,-14.834f),33);
                Shot("Jade",new Vector3(3.21f,1.426f,-12.63f),new Vector3(2.655f,1.24f,-12.332f),36);
                Shot("JadeCrown",new Vector3(2.917f,1.565f,-12.494f),new Vector3(2.655f,1.302f,-12.332f),29);
                Shot("JadeSoil",new Vector3(2.877f,1.296f,-12.421f),new Vector3(2.655f,1.18f,-12.332f),25);
                Shot("CornerSoil",new Vector3(5.178f,.816f,-17.439f),new Vector3(5.436f,.417f,-17.791f),43);
                Shot("DeskLight",new Vector3(1.09f,1.44f,-13.619f),new Vector3(2.139f,.875f,-13.523f),56);
                Shot("Plant",new Vector3(4.539f,1.515f,-16.76f),new Vector3(5.439f,1.116f,-17.823f),57);
                ScaleReference(player,Shot);
                Shot("Administrator",new Vector3(.40f,1.65f,-13.6f),new Vector3(3.95f,.89f,-13.6f),gameFov);
                Shot("Work",new Vector3(.807f,1.77f,-13.34f),new Vector3(2.09f,.899f,-13.625f),67);
                Shot("Keys",new Vector3(.31f,1.74f,-13.71f),new Vector3(-1.45f,1.70f,-13.74f),52);
                Shot("LoungeAisle",new Vector3(4.79f,1.65f,-17.06f),new Vector3(3.443f,.425f,-16.31f),gameFov);
                Shot("Ceiling",new Vector3(5.745f,1.399f,-11.619f),new Vector3(.902f,1.79f,-15.86f),78);
                Shot("Bin",new Vector3(-.562f,1.07f,-17.51f),new Vector3(-1.166f,.26f,-17.638f),39);
                Shot("BasketInside",new Vector3(-1.04f,.857f,-17.612f),new Vector3(-1.168f,.279f,-17.66f),42);
                Shot("RunnerDetail",new Vector3(4.643f,1.34f,-12.09f),new Vector3(3.616f,.094f,-13.21f),57);
                Shot("Runner",new Vector3(5.635f,1.65f,-12.236f),new Vector3(2.84f,.61f,-14.23f),72);
                Shot("EntryClosed",new Vector3(4.13f,1.56f,-14.07f),new Vector3(6,1.145f,-13.6f),73);
                Shot("DeskAisle",new Vector3(1.13f,1.641f,-11.765f),new Vector3(1.006f,.705f,-14.629f),56);
                Shot("LampDome",new Vector3(1.448f,1.276f,-12.762f),new Vector3(1.978f,.978f,-13.191f),45);
                Shot("TerminalSwitch",new Vector3(1.59f,1.023f,-14.743f),new Vector3(1.934f,.891f,-14.638f),35);
                Shot("FanSwitch",new Vector3(2.292f,1.29f,-14.746f),new Vector3(2.601f,1.15f,-14.895f),33);
                Shot("ClockAngle",new Vector3(1.331f,1.436f,-13.735f),new Vector3(2.094f,.804f,-14.013f),45);
                Shot("Clock",new Vector3(1.634f,1.045f,-13.915f),new Vector3(2.18f,.835f,-14.102f),32);
                Shot("Shelf",new Vector3(1.54f,1.012f,-12.69f),new Vector3(2.505f,.89f,-12.381f),31);
                Shot("RearDrawers",new Vector3(.698f,.874f,-15.984f),new Vector3(-.935f,.472f,-14.48f),39);
                Shot("SideShelf",new Vector3(1.547f,1.09f,-15.376f),new Vector3(2.542f,.91f,-14.839f),39);
                Shot("DeskButtons",new Vector3(1.26f,1.51f,-14.656f),new Vector3(2.24f,.953f,-14.752f),48);
                Shot("Waiting",new Vector3(3.22f,1.555f,-14.24f),new Vector3(4.322f,.888f,-17.29f),62);
                roof.gameObject.SetActive(false);
                // Isolate the open-topped room for the floor plan capture, restoring all neighbours afterwards.
                var hall=new Bounds(new Vector3(2.2f,1.4f,-14.70f),new Vector3(7.84f,3.0f,8.03f));
                foreach(var renderer in Object.FindObjectsByType<Renderer>())
                    if(!renderer.forceRenderingOff && renderer.name!="Warm lobby shell" &&
                        (renderer.name=="Technical Reception Divider" || !hall.Contains(renderer.bounds.center) ||
                        renderer.bounds.size.x>8.1f || renderer.bounds.size.z>8.12f))
                    {
                        hidden.Add(renderer);renderer.forceRenderingOff=true;
                    }
                c.clearFlags=CameraClearFlags.SolidColor;c.backgroundColor=new Color(.095f,.083f,.076f);
                Shot("Top",new Vector3(7.55f,11.62f,-14.70f),new Vector3(2.2f,.96f,-14.70f),47);
            }
            finally
            {
                foreach(var r in hidden)if(r!=null)r.forceRenderingOff=false;
                roof.gameObject.SetActive(visible);Object.DestroyImmediate(g);
            }
        }
        private static Color32[] Capture(Camera c,string filename,bool compare=false)
        {
            const int w=1728,h=1080;var rt=new RenderTexture(w,h,24){antiAliasing=compare?1:4};rt.Create();var pixels=new Texture2D(w,h,TextureFormat.RGB24,false);var before=RenderTexture.active;var target=c.targetTexture;float aspect=c.aspect;
            try{c.targetTexture=rt;c.aspect=w/(float)h;c.Render();RenderTexture.active=rt;pixels.ReadPixels(new Rect(0,0,w,h),0,0);pixels.Apply();File.WriteAllBytes("Logs/ReceptionHall/"+filename,pixels.EncodeToPNG());return compare?pixels.GetPixels32():null;}
            finally{c.targetTexture=target;c.aspect=aspect;RenderTexture.active=before;rt.Release();Object.DestroyImmediate(rt);Object.DestroyImmediate(pixels);}
        }
        private static string UserHash(){var p=Path.Combine(Application.persistentDataPath,"observations-v1.json");if(!File.Exists(p))return "absent";using var sha=SHA256.Create();return Convert.ToBase64String(sha.ComputeHash(File.ReadAllBytes(p)));}
        private static void Require(bool value,string text){if(!value)throw new Exception(text);}
        private static void Finish(bool pass,string text){SessionState.SetBool(Key,false);File.AppendAllText(Report,(pass?"PASS ":"FAIL ")+text+"\n");if(!pass)Debug.LogError(text);EditorApplication.isPlaying=false;}
    }
}
