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
            Guard();Validate();Directory.CreateDirectory("Logs/ReceptionHall");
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
            var player=Object.FindAnyObjectByType<FirstPersonController>();Require(Vector3.Distance(player.transform.position,new Vector3(1.55f,.05f,-13.6f))<.001f&&Quaternion.Angle(player.transform.rotation,Quaternion.Euler(0,90,0))<.01f,"Start changed");
            var door=root.Find("Doors/Main Entrance").GetComponent<PrototypeDoor>();Require(new SerializedObject(door).FindProperty("openAngle").floatValue==-95,"Main door angle changed");
            var desk=root.Find("Reception Hall/Reception Desk");Require(desk!=null&&Quaternion.Angle(desk.rotation,Quaternion.Euler(0,90,0))<.01f&&Mathf.Abs(desk.position.z+13.6f)<.001f,"Counter not facing entrance");
            var plan=MotelBlockoutPlan.Create();foreach(var b in plan.Boxes.Where(b=>b.Name.StartsWith("Reception")||b.Name=="Service East Segment 0"||b.Name=="Service East Segment 1"))
            {var t=root.Find(b.Group+"/"+b.Name);Require(t!=null&&Vector3.Distance(t.localPosition,new Vector3(b.X,b.Y,b.Z))<.001f&&Vector3.Distance(t.localScale,new Vector3(b.Width,b.Height,b.Depth))<.001f,"Reception structure differs from generator "+b.Name);}
            Physics.SyncTransforms();foreach(var w in plan.Windows.Where(w=>w.Name.StartsWith("Reception")))
            {
                Vector3 center=new Vector3(w.X,(w.SillHeight+w.TopHeight)/2,w.Z)+(w.AlongZ?Vector3.forward:Vector3.right)*(w.Width*.20f);
                Vector3 from=center+(w.AlongZ?Vector3.left:Vector3.forward)*.6f;
                Require(Physics.Raycast(from,(center-from).normalized,out var hit,1f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)&&hit.collider.name==w.Name+" Glass","Window probe misses glazing "+w.Name+" hit="+(hit.collider==null?"none":hit.collider.name));
            }
            var v=new SerializedObject(root.GetComponentInChildren<VadimEvacuee>(true));
            Require(Vector3.Distance(((Transform)v.FindProperty("receptionPoint").objectReferenceValue).position,MotelVadimSceneSetup.Counter)<.001f,"Vadim reception point moved");
            foreach(var renderer in root.Find("Reception Hall").GetComponentsInChildren<Renderer>())Require(renderer.sharedMaterial!=null&&renderer.sharedMaterial.shader.isSupported,"Missing material "+renderer.name);
            File.WriteAllText("Logs/ReceptionHall/Static.txt","PASS: saved reception shell matches generator; 3 open glazed apertures; one clock/register/plan/key pickup; original start, arrival point and 95-degree main door retained; no legacy counter collider.\n");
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
                if(loop.IsPaused)typeof(MotelLoopController).GetMethod("SetPaused",Private).Invoke(loop,new object[]{false});
                Require(EditorApplication.timeSinceStartup<deadline,"Overall timeout");
                if(index==steps.Count){Require(UserHash()==SessionState.GetString(Key+"Save",""),"User observations changed");Finish(true,"Local reception passed: original spawn, register/plan/keys first-hit and handlers, exit behind desk, service corridor, Vadim arrival/check-in and clear hall departure, 95-degree main door/physical entrance, furniture collision. No rescue/regression/reset/build run.");return;}
                Require(EditorApplication.timeSinceStartup-stepTime<22,"Timed out "+steps[index].Name+" P="+body.transform.position);
                if(steps[index].Run()){File.AppendAllText(Report,"t="+loop.Elapsed.ToString("F2")+" "+steps[index].Name+"\n");index++;stepTime=EditorApplication.timeSinceStartup;}
            }catch(Exception e){Finish(false,"step="+index+" "+e);}
        }
        private static void Build()
        {
            steps.Clear();stepTime=EditorApplication.timeSinceStartup;
            var register=Object.FindAnyObjectByType<GuestRegister>();var map=Object.FindAnyObjectByType<MotelFloorPlan>();var keys=Object.FindAnyObjectByType<RoomKeysPickup>();var family=Object.FindAnyObjectByType<FamilyEpisode>();var vadim=Object.FindAnyObjectByType<VadimEvacuee>();
            Act("two current reference views",RenderViews);
            Act("existing register from original start",()=>{Ray(register);register.Interact();Require(dialogue.IsOpen&&dialogue.Participant==register&&register.EntryCount==2,"Register interaction/data");dialogue.Close();});
            Act("actual duplicate keys reachable",()=>{Ray(keys);keys.Interact();Require(family.HasKeys,"Actual key pickup stopped working");});
            Walk(1.15f,-13.6f);Walk(1.4f,-15.57f);
            Act("existing factual 7-8 plan",()=>{Ray(map);map.Interact();Require(dialogue.IsOpen&&dialogue.Participant==map,"Plan interaction");var line=(string)typeof(DialogueController).GetField("line",Private).GetValue(dialogue);Require(line.Contains("Со стороны №7")&&line.Contains("Подсобка"),"Plan content changed");dialogue.Close();});
            Walk(1.15f,-13.6f);Walk(1.15f,-11.55f);Walk(4.8f,-11.55f);Walk(4.8f,-10.25f);Walk(4.8f,-11.55f);
            Wait("Vadim reaches unchanged counter",()=>vadim.CurrentStage==VadimEvacuee.Stage.AtReception);
            Walk(1.15f,-11.55f);Walk(1.15f,-13.6f);Walk(1.90f,-13.6f);
            Act("check booking and issue room 2 key once",()=>{Ray(vadim,true);vadim.Interact();Require(dialogue.IsOpen&&dialogue.Participant==vadim,"Vadim not reachable across counter");dialogue.Choose(0);Require(vadim.BookingChecked&&register.EntryCount==2,"Booking action lost");dialogue.Choose(0);Require(vadim.CheckedIn&&register.EntryCount==3,"Check-in failed");dialogue.Choose(0);});
            Wait("Vadim leaves reception into service corridor",()=>vadim.transform.position.z> -10.2f);
            Walk(1.15f,-13.6f);Walk(1.15f,-11.55f);Walk(4.8f,-11.55f);Walk(4.8f,-13.6f);
            var door=GameObject.Find("Motel Blockout/Doors/Main Entrance").GetComponent<PrototypeDoor>();Quaternion closed=Quaternion.Euler(0,90,0);
            Wait("main entrance is fully open at 95 degrees",()=>door.IsFullyOpen&&Quaternion.Angle(door.transform.rotation,closed)>94.85f);
            Walk(6.8f,-13.6f);Walk(4.8f,-13.6f);Act("main entrance closes",()=>{Ray(door);door.Toggle();});Wait("main entrance returned to frame",()=>Quaternion.Angle(door.transform.rotation,closed)<.05f);
            Walk(4.2f,-13.6f);Push("guest counter blocks capsule",new Vector3(3,0,-13.6f));Walk(4.8f,-13.6f);Walk(4.8f,-15.65f);
            Walk(3.5f,-15.65f);Push("coffee table blocks capsule",new Vector3(2.8f,0,-16.34f));Walk(4.0f,-15.65f);Walk(4.0f,-16.3f);Push("sofa blocks capsule",new Vector3(3.3f,0,-17.4f));
        }
        private static void Act(string name,Action action)=>steps.Add(new Step{Name=name,Run=()=>{action();return true;}});
        private static void Wait(string name,Func<bool> action)=>steps.Add(new Step{Name=name,Run=action});
        private static void Walk(float x,float z)=>Wait("walk "+x+","+z,()=>{Vector3 d=new Vector3(x,body.transform.position.y,z)-body.transform.position;if(d.magnitude<.055f)return true;body.Move(d.normalized*Mathf.Min(3*Time.deltaTime,d.magnitude));return false;});
        private static void Push(string name,Vector3 to)
        {float start=-1;Wait(name,()=>{if(start<0)start=Time.time;var d=new Vector3(to.x,body.transform.position.y,to.z)-body.transform.position;body.Move(d.normalized*3*Time.deltaTime);if(Time.time-start<.65f)return false;Require(d.magnitude>.40f,"Reached blocked furniture interior");return true;});}
        private static void Ray(Component target,bool head=false)
        {
            Physics.SyncTransforms();var c=target.GetComponentsInChildren<Collider>().First(c=>c.enabled&&c.gameObject.activeInHierarchy);var from=player.GetComponentInChildren<Camera>().transform.position;Vector3 d=c.bounds.center+(head?Vector3.up*.55f:Vector3.zero)-from;
            Require(Physics.Raycast(from,d.normalized,out var hit,2.5f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)&&hit.collider.transform.IsChildOf(target.transform),"First-solid ray misses "+target.name+" from "+from+" hit="+(hit.collider==null?"none":hit.collider.name));
        }
        [MenuItem("Motel/Render Reception Hall Views")]
        public static void RenderViews()
        {
            var player=Object.FindAnyObjectByType<FirstPersonController>();if(player==null||SceneManager.GetActiveScene().path!=MotelBlockoutSceneCreator.ScenePath)throw new Exception("Open MotelBlockout.");
            Directory.CreateDirectory("Logs/ReceptionHall");var g=new GameObject("Temporary Reception Photo Camera");var c=g.AddComponent<Camera>();c.CopyFrom(player.GetComponentInChildren<Camera>());c.enabled=false;c.fieldOfView=79;
            try
            {
                c.transform.position=new Vector3(5.8f,1.70f,-14.10f);c.transform.LookAt(new Vector3(.6f,1.25f,-13.95f));Capture(c,"Reception-Entrance.png");
                c.fieldOfView=73;c.transform.position=new Vector3(1.55f,1.70f,-13.6f);c.transform.LookAt(new Vector3(6,1.40f,-13.6f));Capture(c,"Reception-Administrator.png");
            }finally{Object.DestroyImmediate(g);}
            File.WriteAllText("Logs/ReceptionHall/Photos.txt","Two camera renders in current Unity scene, no HUD. Camera placements are not navigation tests.\n");
        }
        private static void Capture(Camera c,string filename)
        {
            const int w=1700,h=1120;var rt=new RenderTexture(w,h,24);rt.Create();var pixels=new Texture2D(w,h,TextureFormat.RGB24,false);var before=RenderTexture.active;var target=c.targetTexture;float aspect=c.aspect;
            try{c.targetTexture=rt;c.aspect=w/(float)h;c.Render();RenderTexture.active=rt;pixels.ReadPixels(new Rect(0,0,w,h),0,0);pixels.Apply();File.WriteAllBytes("Logs/ReceptionHall/"+filename,pixels.EncodeToPNG());}
            finally{c.targetTexture=target;c.aspect=aspect;RenderTexture.active=before;rt.Release();Object.DestroyImmediate(rt);Object.DestroyImmediate(pixels);}
        }
        private static string UserHash(){var p=Path.Combine(Application.persistentDataPath,"observations-v1.json");if(!File.Exists(p))return "absent";using var sha=SHA256.Create();return Convert.ToBase64String(sha.ComputeHash(File.ReadAllBytes(p)));}
        private static void Require(bool value,string text){if(!value)throw new Exception(text);}
        private static void Finish(bool pass,string text){SessionState.SetBool(Key,false);File.AppendAllText(Report,(pass?"PASS ":"FAIL ")+text+"\n");if(!pass)Debug.LogError(text);EditorApplication.isPlaying=false;}
    }
}
