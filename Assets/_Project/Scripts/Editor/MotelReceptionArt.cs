using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

namespace Motel.Editor
{
    // Geometry is built in metres in the coordinate system of its owner.
    // Each movable item gets one mesh with a submesh per finish. No GameObject per spoke, keycap or stitching.
    public static class MotelReceptionArt
    {
        public const string Folder = "Assets/_Project/Art/ReceptionHall";
        static readonly Dictionary<string,Material> palette = new();
        public static Vector3 V(float x,float y,float z) => new Vector3(x,y,z);
        public static Quaternion Q(float x=0,float y=0,float z=0) => Quaternion.Euler(x,y,z);
        public static Transform Node(Transform p,string name,Vector3 position=default,float yaw=0)
        {
            var t=new GameObject(name).transform;
            t.SetParent(p,false); t.localPosition=position; t.localRotation=Q(0,yaw);
            return t;
        }
        public static BoxCollider Solid(Transform t,Vector3 center,Vector3 size)
        {
            var c=t.gameObject.AddComponent<BoxCollider>(); c.center=center; c.size=size; return c;
        }
        public static Material Material(string name)=>palette[name];
        static Texture2D Texture(string name,bool normal=false)
        {
            string path=Folder+"/Prints/"+name+".png";
            var importer=(TextureImporter)AssetImporter.GetAtPath(path);
            if(importer==null) throw new InvalidOperationException("Import reception artwork first: "+path);
            var mode=normal?TextureImporterType.NormalMap:TextureImporterType.Default;
            bool print=!(name.StartsWith("Walnut")||name.StartsWith("Stone")||name.StartsWith("Hide")||name.StartsWith("Pile")||name.StartsWith("Limewash"));
            var wrap=print?TextureWrapMode.Clamp:TextureWrapMode.Repeat;
            if(importer.textureType!=mode||importer.wrapMode!=wrap||importer.anisoLevel!=6)
            {
                importer.textureType=mode;importer.wrapMode=wrap;importer.anisoLevel=6;
                importer.textureCompression=print?TextureImporterCompression.Uncompressed:TextureImporterCompression.CompressedHQ;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
        static void Finish(string name,string rgb,float smooth=.27f,float metal=0,string map=null,
            float relief=0,float glow=0,bool transparent=false)
        {
            string path=Folder+"/Materials/"+name+".mat";
            var m=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(m==null){m=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(m,path);}
            if (name=="Contact")
            {
                m.shader=Shader.Find("Motel/Soft contact");
                m.SetTexture("_BaseMap",Texture(map));m.renderQueue=2990;
                EditorUtility.SetDirty(m);palette.Add(name,m);return;
            }
            ColorUtility.TryParseHtmlString("#"+rgb,out var color);
            Texture2D tex=map!=null?Texture(map):null;
            m.name=name; m.SetColor("_BaseColor",color);m.SetColor("_Color",color);
            m.SetTexture("_BaseMap",tex);m.SetTexture("_MainTex",tex);
            m.SetFloat("_Smoothness",smooth);m.SetFloat("_Metallic",metal);
            if(relief>0)
            {
                m.SetTexture("_BumpMap",Texture(map+"N",true));m.SetFloat("_BumpScale",relief);
                m.EnableKeyword("_NORMALMAP");
            }
            if(glow>0)
            {
                m.globalIlluminationFlags=MaterialGlobalIlluminationFlags.RealtimeEmissive;
                m.SetTexture("_EmissionMap",tex);m.SetColor("_EmissionColor",color.linear*glow);m.EnableKeyword("_EMISSION");
            }
            if(transparent)
            {
                m.SetShaderPassEnabled("DepthOnly",false);m.SetShaderPassEnabled("DepthNormals",false);
                m.SetFloat("_BlendModePreserveSpecular",0);m.SetFloat("_Surface",1);m.SetFloat("_SrcBlend",(int)BlendMode.SrcAlpha);m.SetFloat("_DstBlend",(int)BlendMode.OneMinusSrcAlpha);
                m.SetFloat("_ZWrite",0);m.SetFloat("_Cull",0);m.SetOverrideTag("RenderType","Transparent");
                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");m.SetShaderPassEnabled("ShadowCaster",false);m.renderQueue=3000;
            }
            if(name=="Rain")
            {
                m.SetFloat("_Cull",2); // the thin closed pane has a face on each side
                m.SetFloat("_BlendModePreserveSpecular",1);
                m.SetFloat("_SrcBlend",(int)BlendMode.One);
                m.EnableKeyword("_ALPHAPREMULTIPLY_ON");
                m.DisableKeyword("_EMISSION"); m.SetColor("_EmissionColor",Color.black);
            }
            m.enableInstancing=true;EditorUtility.SetDirty(m);palette.Add(name,m);
        }
        public static void Prepare()
        {
            palette.Clear();
            Finish("Wood","FFE3C4",.41f,.01f,"Walnut",.36f);
            Finish("WoodEdge","FFEED3",.39f,0,"Walnut",.28f);
            Finish("DarkOak","D5B798",.34f,0,"Walnut",.35f);
            Finish("Worn","B17A48",.3f);
            Finish("Tiles","DBC6AC",.54f,.056f,"Stone",.74f);
            Finish("Plaster","F9F4EB",.15f,0,"Limewash",.46f);
            Finish("Leather","FCE9D6",.39f,0,"Hide",.85f);
            Finish("Piping","925C3B",.29f);Finish("Seam","3D3126",.26f);Finish("Thread","B18A61",.23f);
            Finish("BlackFabric","656E78",.32f,0,"Hide",.79f);
            Finish("Plastic","DAC49E",.39f);Finish("PlasticEdge","B39B77",.3f);
            Finish("Rubber","211D1A");Finish("Ink","33291E");Finish("Mat","FFF0DF",.09f,0,"Pile",.93f);
            Finish("Paper","EDDCB2");Finish("Binding","573322");Finish("RedBinder","67251B");
            Finish("Metal","A79C8B",.54f,.56f);Finish("DarkMetal","3F342A",.49f,.5f);
            Finish("Gold","DEAD56",.57f,.62f);Finish("Chrome","E8E2DA",.72f,.81f);
            Finish("Shade","302721",.43f,.34f);Finish("Screen","101B15",.55f);
            Finish("Radiator","B2A387",.38f,.15f);
            Finish("Pot","95502E");Finish("Soil","FFFFFF",.08f,0,"PottingMix",.72f);
            Finish("Leaf","C4E9CA",.14f,0,"Blade",.16f,.12f);
            Finish("LeafTip","F4F2C2",.15f,0,"Blade",.16f,.12f);
            Finish("Jade","A9D4BD",.22f,0,"JadeSkin",.32f);
            Finish("JadeMint","D1F6C9",.22f,0,"JadeSkin",.32f);
            Finish("JadeBud","FFFFBB",.21f,0,"JadeSkin",.29f);
            Finish("JadeStem","847044",.18f);
            Finish("Ceramic","A4613C",.32f);Finish("Ochre","D59E63",.28f);
            Finish("RoomPlates","FFFFFF",.14f,.08f,"RoomPlates");
            Finish("OldBrass","976C39",.18f,.12f);
            // Keep the stamped enamel and fine ribs readable at grazing angles under the hall lights.
            foreach(string finish in new[]{"Leaf","LeafTip","Jade","JadeMint","JadeBud","Soil","RoomPlates","OldBrass"})
            {
                var m=Material(finish);
                // The foliage has its own reverse winding. A legacy two-sided material drew both skins.
                m.SetFloat("_Cull",(float)CullMode.Back);
                m.doubleSidedGI=false;
                m.SetFloat("_SpecularHighlights",0);m.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
                m.SetFloat("_EnvironmentReflections",0);m.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
            }
            Finish("Tube","FFD39B",.22f,0,null,0,1.8f);
            Finish("WarmLining","FFC77F",.19f,0,null,0,.68f);
            Finish("LED","9EEC66",.45f,0,null,0,1.9f);
            Finish("Carpet","EDD6BE",.10f,0,"Carpet",.84f);
            Finish("Rain","D2E2ED",.79f,0,"Rain",.78f,0,true);
            Finish("Contact","FFFFFF",0,0,"Contact",0,0,true);
            Finish("Bottle","C5EDFF54",.71f,0,null,0,0,true);
            Finish("Water","74C9EB89",.62f,0,null,0,0,true);
            foreach(string n in new[]{"Bottle","Water"})
            {
                var m=Material(n);
                m.shader=Shader.Find("Motel/Dispenser glass");
                m.SetColor("_BaseColor",n=="Bottle"?new Color(.31f,.68f,.95f,.19f):new Color(.069f,.39f,.68f,.42f));
                m.renderQueue=n=="Bottle"?3004:3003;
            }
            Finish("Pine","20393C",.14f);Finish("Needles","29434B",.13f);
            Finish("Distant","435968",.12f);
            Finish("Bark","393633",.1f);
            Finish("Cold","345984");Finish("Ivory","DED1B7",.29f);
            Finish("Liner","171719",.46f);
            Finish("Runner","FFF4DC",.12f,0,"Pile",.92f);
            Finish("RunnerWeave","997A57",.13f,0,"Limewash",.46f);
            Finish("Digit","55FA62",.22f,0,null,0,1.18f);
            Finish("UnlitLed","364032",.34f);
            Finish("Bag","554F47",.41f);Finish("File","3E5856",.18f);
            Finish("PaperBack","FFFAF1",.18f,0,"Limewash",.14f);
            Finish("BrassPlate","B89562",.39f,.39f);
            foreach(string print in new[]{"Type","Dial","Ledger0","Ledger1","Terminal0","Terminal1","HouseRules","Passage","PaperReverse","RoadGuide",
                "Floorplan","OfficeSign","Newspaper","Magazine0","Magazine1","Landscape0","Landscape1","Landscape2","Landscape3","Landscape4"})
                Finish(print,"FFFFFF",print.StartsWith("Terminal")?.40f:.19f,0,print,0,print.StartsWith("Terminal")?.72f:0);
        }

        public sealed class Batch
        {
            readonly List<Vector3> pos=new(), normals=new();
            readonly List<Vector2> uv=new();
            readonly Dictionary<string,List<int>> faces=new();
            Matrix4x4 basis=Matrix4x4.identity;
            public Vector2 UpholsteryOffset { get; set; }
            public void At(Vector3 p,Quaternion rotation,Action draw)
            {
                var old=basis;basis*=Matrix4x4.TRS(p,rotation,Vector3.one);
                draw();basis=old;
            }
            public void Grid(string mat,int w,int h,Func<float,float,Vector3> point,
                Func<float,float,Vector3> normal=null,Func<float,float,Vector2> tex=null,bool twoSided=false)
            {
                if(!faces.TryGetValue(mat,out var f))faces[mat]=f=new List<int>();
                int start=pos.Count;
                for(int y=0;y<=h;y++)for(int x=0;x<=w;x++)
                {
                    float u=x/(float)w,v=y/(float)h;
                    pos.Add(basis.MultiplyPoint3x4(point(u,v)));
                    Vector3 n=normal!=null?normal(u,v):Vector3.Cross(
                        (point(Min(1,u+.002f),v)-point(Max(0,u-.002f),v))*250,
                        (point(u,Min(1,v+.002f))-point(u,Max(0,v-.002f)))*250).normalized;
                    normals.Add(basis.MultiplyVector(n));
                    uv.Add(tex!=null?tex(u,v):new Vector2(u,v));
                }
                for(int y=0;y<h;y++)for(int x=0;x<w;x++)
                {
                    int a=start+y*(w+1)+x, b=a+w+1;
                    f.Add(a);f.Add(a+1);f.Add(b);f.Add(b);f.Add(a+1);f.Add(b+1);
                    if(twoSided){f.Add(a);f.Add(b);f.Add(a+1);f.Add(b);f.Add(b+1);f.Add(a+1);}
                }
            }
            // Sample the radius itself, instead of spreading smoothed normals across the entire board.
            public void B(string mat,float x,float y,float z,float w,float h,float d,float r=.004f,Rect? faceUV=null)
            {
                var center=V(x,y,z);var size=V(w,h,d);
                r=Min(r,Min(w,Min(h,d))*.48f);
                var core=size*.5f-Vector3.one*r;
                float Axis(float t,float span)
                {
                    if(r<=0)return (t-.5f)*span;
                    return t<.5f ? -span*.5f+2.5f*t*r : span*.5f-2.5f*(1-t)*r;
                }
                foreach(Vector3 face in new[]{Vector3.forward,Vector3.back,Vector3.left,Vector3.right,Vector3.up,Vector3.down})
                {
                    Vector3 a=Abs(face.y)>.5f?Vector3.right:Vector3.Cross(Vector3.up,face),b=Vector3.Cross(face,a);
                    float sa=Abs(Vector3.Dot(a,size)),sb=Abs(Vector3.Dot(b,size));
                    Vector3 Flat(float u,float v)=>Vector3.Scale(face,size)*.5f+a*Axis(u,sa)+b*Axis(v,sb);
                    Vector3 Normal(float u,float v)
                    {
                        if(r==0)return face;
                        var p=Flat(u,v);
                        return (p-Vector3.Min(Vector3.Max(p,-core),core)).normalized;
                    }
                    Vector3 Point(float u,float v)
                    {
                        var p=Flat(u,v);
                        return center+(r==0?p:Vector3.Min(Vector3.Max(p,-core),core)+Normal(u,v)*r);
                    }
                    Vector2 Tex(float u,float v)
                    {
                        var p=center+Flat(u,v);
                        // Sample one atlas cell on the front itself. The bevel wraps onto the plain brass border.
                        if(faceUV.HasValue)
                        {
                            var rect=faceUV.Value;
                            var local=p-center;
                            float tx=face==Vector3.back?local.x/w+.5f:0;
                            return new Vector2(rect.x+rect.width*tx,rect.y+rect.height*(local.y/h+.5f));
                        }
                        var st=new Vector2(Vector3.Dot(p,a),Vector3.Dot(p,b));
                        if(mat=="Leather"||mat=="BlackFabric")st=st*1.56f+UpholsteryOffset;
                        bool wood=mat=="Wood"||mat=="WoodEdge"||mat=="DarkOak";
                        if(wood && sb>sa)st=new Vector2(st.y,st.x);
                        return st*(mat=="Tiles"?.54f:wood?.78f:1f)+new Vector2(x*1.72f,y+z*.55f);
                    }
                    int n=r==0?1:5;
                    Grid(mat,n,n,Point,Normal,Tex);
                }
            }
            public void Legend(string mat,float x,float y,float z,float w,int id)
            {
                Grid(mat,1,1,(u,v)=>V(x+(u-.5f)*w,y,z+(v-.5f)*w),
                    (u,v)=>Vector3.up,(u,v)=>new Vector2((id%8+u)/8f,1-(id/8+1-v)/8f),true);
            }
            public void Print(string mat,float x,float y,float z,float w,float h,bool flat=false)
            {
                // -Z faces the viewer, top of a horizontal print points towards +Z.
                Grid(mat,1,1,(u,v)=>V(x+(u-.5f)*w,y+(flat?0:(v-.5f)*h),z+(flat?(v-.5f)*h:0)),
                    (u,v)=>flat?Vector3.up:Vector3.back,null,true);
            }
            public void Wire(string mat,float r,Vector3[] path,int sides=8)
            {
                var up=new Vector3[path.Length];var across=new Vector3[path.Length];
                for(int i=0;i<path.Length;i++)
                {
                    var n=(path[Min(i+1,path.Length-1)]-path[Max(i-1,0)]).normalized;
                    var cross=i>0?up[i-1]:Abs(n.y)<.9f?Vector3.up:Vector3.forward;
                    across[i]=Vector3.Cross(cross,n).normalized;up[i]=Vector3.Cross(n,across[i]);
                    if(i==path.Length-1 && (path[0]-path[i]).sqrMagnitude<.0000001f)
                    {across[i]=across[0];up[i]=up[0];}
                }
                Vector3 Dir(float u,float v)
                {
                    int i=RoundToInt(v*(path.Length-1));
                    return across[i]*Cos(2*PI*u)+up[i]*Sin(2*PI*u);
                }
                Grid(mat,sides,path.Length-1,(u,v)=>path[RoundToInt(v*(path.Length-1))]+Dir(u,v)*r,Dir);
            }
            // Rounded corners with straight tangent sections. Keeps wire runs on the desk.
            public void Cable(string mat,float radius,params Vector3[] path)
            {
                var pts=new List<Vector3>{path[0]};
                for(int i=1;i<path.Length-1;i++)
                {
                    Vector3 a=Vector3.Lerp(path[i],path[i-1],.43f), c=Vector3.Lerp(path[i],path[i+1],.43f);
                    for(int j=0;j<=8;j++)
                    {
                        float t=j/8f;
                        pts.Add(Vector3.Lerp(Vector3.Lerp(a,path[i],t),Vector3.Lerp(path[i],c,t),t));
                    }
                }
                pts.Add(path.Last());
                Wire(mat,radius,pts.ToArray(),9);
            }
            public void Line(string mat,float r,params Vector3[] path)=>Wire(mat,r,path);
            public void Hoop(string mat,Vector3 p,float radius,float tube,bool flat=false,int count=36)
            {
                Wire(mat,tube,Enumerable.Range(0,count+1).Select(i=>{
                    float a=2*PI*i/count;float t=radius*Sin(a);
                    return p+V(radius*Cos(a),flat?0:t,flat?t:0);}).ToArray(),6);
            }
            // Revolve a bottom-to-top silhouette, including the end caps where radius returns to zero.
            public void Turn(string mat,Vector3 center,int count,params (float y,float r)[] sections)
            {
                for(int i=1;i<sections.Length;i++)
                {
                    var a=sections[i-1];var b=sections[i];
                    Vector3 Radial(float u)=>V(Cos(2*PI*u),0,-Sin(2*PI*u));
                    Grid(mat,count,1,(u,v)=>center+Radial(u)*Lerp(a.r,b.r,v)+Vector3.up*Lerp(a.y,b.y,v),
                        (u,v)=>(Radial(u)*(b.y-a.y)-Vector3.up*(b.r-a.r)).normalized);
                }
            }
            public void Orb(string mat,Vector3 p,float w,float h,float d)
            {
                Vector3 Dir(float u,float v)=>V(Cos(u*2*PI)*Sin(PI*v),-Cos(PI*v),-Sin(u*2*PI)*Sin(PI*v));
                Grid(mat,18,10,(u,v)=>p+Vector3.Scale(Dir(u,v),V(w,h,d))*.5f,
                    (u,v)=>Vector3.Scale(Dir(u,v),V(1/w,1/h,1/d)).normalized);
            }
            public void Pull(float x,float y,float z,float w)
            {
                foreach(float i in new[]{x-w/2,x+w/2})B("DarkMetal",i,y,z-.012f,.02f,.026f,.027f);
                B("Metal",x,y,z-.03f,w+.018f,.016f,.016f,.006f);
            }
            public void Shadow(float x,float y,float z,float w,float d) => Print("Contact",x,y,z,w,d,true);
            public Transform Save(Transform parent,string name,Vector3 at=default,float yaw=0,string id=null)
            {
                var result=Node(parent,name,at,yaw);
                var path=Folder+"/Meshes/"+(id??name)+".asset";
                var m=AssetDatabase.LoadAssetAtPath<Mesh>(path);
                if(m==null){m=new Mesh();AssetDatabase.CreateAsset(m,path);}
                m.Clear();m.name=id??name;m.indexFormat=pos.Count>65000?IndexFormat.UInt32:IndexFormat.UInt16;
                m.SetVertices(pos);m.SetNormals(normals);m.SetUVs(0,uv);m.subMeshCount=faces.Count;
                int index=0;
                foreach(var group in faces.Values)m.SetTriangles(group,index++,false);
                m.RecalculateTangents();m.RecalculateBounds();EditorUtility.SetDirty(m);
                result.gameObject.AddComponent<MeshFilter>().sharedMesh=m;
                var render=result.gameObject.AddComponent<MeshRenderer>();
                render.sharedMaterials=faces.Keys.Select(Material).ToArray();
                if(faces.Keys.All(k=>k=="Rain"||k=="Bottle"||k=="Water"||k=="Contact"))render.shadowCastingMode=ShadowCastingMode.Off;
                return result;
            }
        }
    }
}
