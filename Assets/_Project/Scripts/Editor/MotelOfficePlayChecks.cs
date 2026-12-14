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
    [InitializeOnLoad] public static class MotelOfficePlayChecks
    {
        private const string Key="Motel.Office.Check",Report="Logs/OfficeRoom/Play.txt";
        private static readonly BindingFlags Private=BindingFlags.NonPublic|BindingFlags.Instance;
        private sealed class Step{public string Name;public Func<bool> Run;}
        private static readonly List<Step> steps=new List<Step>();
        private static FirstPersonController player;private static CharacterController body;private static MotelLoopController loop;
        private static int index,frame;private static bool ready,initialized;private static double deadline,stepTime;
        static MotelOfficePlayChecks()
        {
            EditorApplication.update+=Tick;
            EditorApplication.playModeStateChanged+=s=>{if(s==PlayModeStateChange.EnteredPlayMode)ready=true;if(s==PlayModeStateChange.EnteredEditMode){ready=false;if(SessionState.GetBool(Key,false))Finish(false,"Play stopped externally");}};
        }
        [MenuItem("Motel/Run Short Office Checks")]
        public static void Begin()
        {
            var scene=SceneManager.GetActiveScene();if(EditorApplication.isPlayingOrWillChangePlaymode||scene.isDirty||scene.path!=MotelBlockoutSceneCreator.ScenePath)throw new Exception("Saved MotelBlockout required outside Play Mode.");
            Directory.CreateDirectory("Logs/OfficeRoom");Validate();File.WriteAllText(Report,"RUNNING: short office-only capsule route, isolated observations; handlers after first-solid ray, no physical E/mouse or user acceptance.\n");
            SessionState.SetBool(Key,true);SessionState.SetString(Key+".Save",UserHash());ready=initialized=false;index=frame=0;deadline=EditorApplication.timeSinceStartup+150;EditorApplication.isPlaying=true;EditorApplication.ExecuteMenuItem("Window/General/Game");
        }
        private static void Validate()
        {
            var root=GameObject.Find("Motel Blockout").transform;Require(root.Cast<Transform>().Count(t=>t.name=="Manager Office")==1,"Duplicate office");Require(root.Find("Furniture/Office Desk")==null,"Old desk collider remains");
            var room=root.Find("Manager Office");Require(room.GetComponentsInChildren<MonoBehaviour>(true).All(m=>m is UnityEngine.Rendering.Universal.UniversalAdditionalLightData),"Unexpected new interactive");
            Require(room.GetComponentsInChildren<Collider>().All(c=>c is BoxCollider),"Unexpected detailed decor collider");
            foreach(var r in room.GetComponentsInChildren<MeshRenderer>())Require(r.sharedMaterial!=null&&r.sharedMaterial.shader.name=="Universal Render Pipeline/Lit","Missing/non-URP material");
            var door=root.Find("Doors/Office").GetComponent<PrototypeDoor>();Require(Mathf.Abs(new SerializedObject(door).FindProperty("openAngle").floatValue)==95,"Office angle");
            var plan=MotelBlockoutPlan.Create();string validation=MotelBlockoutValidation.Validate(plan);
            foreach(var b in plan.Boxes.Where(b=>b.Name.StartsWith("Service West Upper")||b.Name.StartsWith("Office Outer")||b.Name.StartsWith("Office Window")||b.Name.StartsWith("Office Exterior")))
            {var t=root.Find(b.Group+"/"+b.Name);Require(t!=null&&Vector3.Distance(t.localPosition,new Vector3(b.X,b.Y,b.Z))<.001f&&Vector3.Distance(t.localScale,new Vector3(b.Width,b.Height,b.Depth))<.001f,"Office structure != generator "+b.Name);}
            Require(root.Find("Windows/Office Exterior Window 0 Glass").GetComponent<Collider>()!=null,"Window not solid");
            Physics.SyncTransforms();
            Require(Physics.Raycast(MotelOfficeSceneSetup.World(3.12f,1.30f,6.4f),Vector3.left,out var windowHit,1f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)
                &&windowHit.collider.name=="Office Exterior Window 0 Glass","Old wall still fills the office window");
            File.WriteAllText("Logs/OfficeRoom/Static.txt",validation+"\nPASS office structure matches plan, URP resources, 95 degree existing door, one office root, no new interactives; furniture proxy colliders only.\n");
        }
        private static void Tick()
        {
            if(!ready||!SessionState.GetBool(Key,false)||!EditorApplication.isPlaying||EditorApplication.isCompiling)return;
            Application.runInBackground=true;EditorApplication.QueuePlayerLoopUpdate();if(frame==Time.frameCount||Time.frameCount<5)return;frame=Time.frameCount;
            try
            {
                if(!initialized)
                {
                    player=Object.FindAnyObjectByType<FirstPersonController>();body=player.GetComponent<CharacterController>();loop=Object.FindAnyObjectByType<MotelLoopController>();
                    typeof(MotelLoopController).GetField("knowledge",BindingFlags.Static|BindingFlags.NonPublic).SetValue(null,new ObservationStore(Path.GetFullPath("Temp/Office-"+Guid.NewGuid().ToString("N")+".json")));
                    Build();initialized=true;
                }
                if(loop.IsPaused)typeof(MotelLoopController).GetMethod("SetPaused",Private).Invoke(loop,new object[]{false});
                Require(EditorApplication.timeSinceStartup<deadline,"Overall timeout");
                if(index==steps.Count){Require(UserHash()==SessionState.GetString(Key+".Save",""),"User observations changed");Finish(true,"Office door opened 95/closed and entered/exited; both desk aisles/behind chair physically walked with original capsule; furniture blocked pushes; 3 current Unity renders. No accident/reset/rescue/build run.");return;}
                Require(EditorApplication.timeSinceStartup-stepTime<18,"Step timed out: "+steps[index].Name+" P="+body.transform.position);
                if(steps[index].Run()){File.AppendAllText(Report,"t="+loop.Elapsed.ToString("F2")+" "+steps[index].Name+"\n");index++;stepTime=EditorApplication.timeSinceStartup;}
            }catch(Exception e){Finish(false,"step="+index+" "+e);}
        }
        private static void Build()
        {
            steps.Clear();stepTime=EditorApplication.timeSinceStartup;
            WalkWorld(1.55f,-11.4f);WalkWorld(4.8f,-11.4f);WalkWorld(4.8f,MotelBlockoutPlan.OfficeCenterZ);
            var door=GameObject.Find("Motel Blockout/Doors/Office").GetComponent<PrototypeDoor>();Quaternion closed=door.transform.rotation;
            Act("door first-solid and open",()=>{Ray(door);if(!door.IsOpenRequested)door.Toggle();});Wait("door reaches 95 degrees",()=>door.IsFullyOpen&&Quaternion.Angle(closed,door.transform.rotation)>94.85f);
            Walk(3.12f,.65f);Act("threshold view",()=>Photos());Walk(3.12f,1.75f);
            Walk(4.65f,1.75f);Push("sofa blocks capsule",new Vector3(5.8f,0,1.75f),()=>GameObject.Find("Motel Blockout/Manager Office/Worn Two Seat Sofa").GetComponent<BoxCollider>());
            Walk(4.65f,2.85f);Walk(4.92f,3.30f);Walk(4.92f,4.75f);Walk(4.65f,5.85f);Walk(4.30f,6.13f);Walk(3.12f,6.13f);Walk(1.35f,6.13f);Walk(1.35f,4.10f);Walk(1.35f,2.3f);
            Push("bookcase blocks capsule",new Vector3(.30f,0,2.3f),()=>GameObject.Find("Motel Blockout/Manager Office/Tall Binder Bookcase").GetComponent<BoxCollider>());
            Walk(1.35f,3.25f);Walk(2.20f,3.25f);Push("desk blocks capsule",new Vector3(2.20f,0,4.1f),()=>GameObject.Find("Motel Blockout/Manager Office/Manager Desk").GetComponents<BoxCollider>().First());
            Walk(1.35f,3.25f);Walk(1.35f,1.8f);Walk(3.12f,1.8f);Walk(3.12f,.55f);WalkWorld(4.8f,MotelBlockoutPlan.OfficeCenterZ);
            Act("close existing office door",()=>{Ray(door);door.Toggle();});Wait("door closed in original frame",()=>Quaternion.Angle(closed,door.transform.rotation)<.05f);
        }
        private static void Act(string name,Action action)=>steps.Add(new Step{Name=name,Run=()=>{action();return true;}});
        private static void Wait(string name,Func<bool> action)=>steps.Add(new Step{Name=name,Run=action});
        private static void Walk(float x,float z){var w=MotelOfficeSceneSetup.World(x,0,z);WalkWorld(w.x,w.z);}
        private static void WalkWorld(float x,float z)=>steps.Add(new Step{Name="walk "+x+","+z,Run=()=>{Vector3 d=new Vector3(x,body.transform.position.y,z)-body.transform.position;if(d.magnitude<.055f)return true;body.Move(d.normalized*Mathf.Min(3*Time.deltaTime,d.magnitude));return false;}});
        private static void Push(string name,Vector3 target,Func<BoxCollider> collider)
        {
            float began=-1;Vector3 start=default;var world=MotelOfficeSceneSetup.World(target.x,0,target.z);
            Wait(name,()=>{if(began<0){began=Time.time;start=body.transform.position;}Vector3 direction=world-body.transform.position;direction.y=0;body.Move(direction.normalized*3*Time.deltaTime);if(Time.time-began<.7f)return false;Require(Vector3.Distance(body.transform.position,start)<1.2f,"Passed through furniture");Require(!collider().bounds.Contains(body.transform.position+Vector3.up*.8f),"Capsule entered furniture");Require(Vector3.Distance(body.transform.position,new Vector3(world.x,body.transform.position.y,world.z))>.30f,"Reached blocked target");return true;});
        }
        private static void Ray(Component actor)
        {
            Physics.SyncTransforms();var c=actor.GetComponentsInChildren<Collider>().First(c=>c.enabled);var from=player.GetComponentInChildren<Camera>().transform.position;Vector3 d=c.bounds.center-from;
            Require(Physics.Raycast(from,d.normalized,out var hit,2.5f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)&&hit.collider.transform.IsChildOf(actor.transform),"First-solid misses office door");
        }
        private static void Photos()
        {
            var cam=player.GetComponentInChildren<Camera>();Quaternion old=cam.transform.rotation;float fov=cam.fieldOfView;
            try{cam.fieldOfView=76;cam.transform.LookAt(MotelOfficeSceneSetup.World(3.12f,1.05f,4.80f));Capture(cam,"Office-Threshold.png");}finally{cam.transform.rotation=old;cam.fieldOfView=fov;}
            var temp=new GameObject("Office Temporary Photo Camera");var c=temp.AddComponent<Camera>();c.CopyFrom(cam);c.enabled=false;
            try
            {
                c.fieldOfView=56;c.transform.position=MotelOfficeSceneSetup.World(3.05f,1.55f,2.65f);c.transform.LookAt(MotelOfficeSceneSetup.World(3.15f,1.04f,4.23f));Capture(c,"Office-Desk.png");
                var ceilings=GameObject.Find("Motel Blockout/Ceilings");var fixture=GameObject.Find("Motel Blockout/Manager Office/Office Fluorescent Fixture");bool ce=ceilings.activeSelf;
                var visible=fixture.GetComponentsInChildren<Renderer>().Where(r=>r.enabled).ToArray();
                try{ceilings.SetActive(false);foreach(var r in visible)r.enabled=false;c.orthographic=true;c.orthographicSize=3.95f;c.transform.SetPositionAndRotation(MotelOfficeSceneSetup.World(3.12f,12,3.52f),Quaternion.Euler(90,-90,0));Capture(c,"Office-Top.png");}finally{ceilings.SetActive(ce);foreach(var r in visible)r.enabled=true;}
            }finally{Object.DestroyImmediate(temp);}
        }
        // Photo positions only: this does not repeat or claim physical navigation checks.
        public static void RenderOnly()
        {
            Validate();
            player=Object.FindAnyObjectByType<FirstPersonController>();
            var old=player.transform.position;var q=player.transform.rotation;var cc=player.GetComponent<CharacterController>();bool was=cc.enabled;
            try{cc.enabled=false;player.transform.position=MotelOfficeSceneSetup.World(3.12f,.06f,.35f);Photos();}
            finally{player.transform.SetPositionAndRotation(old,q);cc.enabled=was;}
            File.WriteAllText("Logs/OfficeRoom/Photos.txt","Updated renders: arranged camera positions only; physical walkthrough is recorded separately in Play.txt.\n");
        }
        private static void Capture(Camera c,string file)
        {
            var rt=new RenderTexture(1600,1200,24);rt.Create();var pixels=new Texture2D(1600,1200,TextureFormat.RGB24,false);var previous=RenderTexture.active;var target=c.targetTexture;float aspect=c.aspect;
            try{c.targetTexture=rt;c.aspect=4f/3;c.Render();RenderTexture.active=rt;pixels.ReadPixels(new Rect(0,0,1600,1200),0,0);pixels.Apply();File.WriteAllBytes("Logs/OfficeRoom/"+file,pixels.EncodeToPNG());}
            finally{c.targetTexture=target;c.aspect=aspect;RenderTexture.active=previous;rt.Release();Object.DestroyImmediate(rt);Object.DestroyImmediate(pixels);}
        }
        private static string UserHash(){string p=Path.Combine(Application.persistentDataPath,"observations-v1.json");if(!File.Exists(p))return "absent";using var sha=SHA256.Create();return Convert.ToBase64String(sha.ComputeHash(File.ReadAllBytes(p)));}
        private static void Require(bool value,string text){if(!value)throw new Exception(text);}
        private static void Finish(bool pass,string text){SessionState.SetBool(Key,false);File.AppendAllText(Report,(pass?"PASS ":"FAIL ")+text+"\n");if(!pass)Debug.LogError(text);EditorApplication.isPlaying=false;}
    }
}
