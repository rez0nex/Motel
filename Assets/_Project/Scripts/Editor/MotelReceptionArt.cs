using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Motel.Editor
{
    // Reception-only resources; metre UVs, independent of the existing office and preview prefabs.
    public static class MotelReceptionArt
    {
        public const string Folder = "Assets/_Project/Art/ReceptionHall";
        private static readonly Dictionary<string, Material> materials = new Dictionary<string, Material>();
        private static readonly Dictionary<string, Mesh> meshes = new Dictionary<string, Mesh>();
        public static void Prepare()
        {
            foreach (string d in new[] { "Materials", "Textures", "Meshes" }) Directory.CreateDirectory(Folder + "/" + d);
            materials.Clear(); meshes.Clear();
            Mat("Plaster", new Color(.75f,.72f,.65f), "plaster");
            Mat("Tiles", new Color(.57f,.49f,.38f), "tiles");
            Mat("Wood", new Color(.27f,.135f,.06f), "wood");
            Mat("WoodEdge", new Color(.40f,.27f,.14f), "wood");
            Mat("Leather", new Color(.25f,.12f,.065f), "leather");
            Mat("BlackFabric", new Color(.085f,.079f,.067f), "cloth");
            Mat("ChairFabric", new Color(.27f,.22f,.16f), "cloth");
            Mat("Plastic", new Color(.68f,.62f,.47f), "grain");
            Mat("Metal", new Color(.42f,.43f,.40f), "grain");
            Mat("DarkMetal", new Color(.14f,.15f,.14f));
            Mat("Rubber", new Color(.045f,.043f,.035f));
            Mat("Paper", new Color(.83f,.80f,.69f));
            Mat("Cork", new Color(.42f,.27f,.13f), "grain");
            Mat("BlueBinder", new Color(.16f,.23f,.27f));
            Mat("GreenBinder", new Color(.25f,.28f,.22f));
            Mat("RedBinder", new Color(.32f,.13f,.085f));
            Mat("Screen", new Color(.10f,.15f,.14f));
            Mat("Ink", new Color(.14f,.13f,.11f)); Mat("Gold", new Color(.46f,.34f,.15f)); Mat("Mat",new Color(.12f,.105f,.085f),"cloth");
            Mat("Radiator", new Color(.64f,.62f,.53f), "grain");
            Mat("Pot", new Color(.37f,.19f,.095f), "grain");
            Mat("Leaf", new Color(.27f,.37f,.16f));
            Mat("MugCream", new Color(.73f,.71f,.60f)); Mat("MugGreen", new Color(.24f,.29f,.17f));
            Mat("Tube", new Color(.9f,.87f,.75f)); Mat("OfficeGlass", new Color(.63f,.76f,.79f,.24f));
            var glass=materials["OfficeGlass"];glass.SetFloat("_Surface",1);glass.SetFloat("_ZWrite",0);glass.SetFloat("_SrcBlend",5);glass.SetFloat("_DstBlend",10);glass.SetFloat("_Cull",0);
            glass.SetOverrideTag("RenderType","Transparent");glass.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");glass.renderQueue=3000;
            materials["Tube"].EnableKeyword("_EMISSION"); materials["Tube"].SetColor("_EmissionColor",new Color(1.3f,1.25f,1.05f));
            materials["Leaf"].SetFloat("_Cull",0);
            AssetDatabase.SaveAssets();
        }
        public static Material Material(string name) => materials[name];
        private static void Mat(string name, Color tint, string kind=null)
        {
            string path=Folder+"/Materials/"+name+".mat";
            var m=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(m==null){m=new Material(Shader.Find("Universal Render Pipeline/Lit")){name=name};AssetDatabase.CreateAsset(m,path);}
            m.SetColor("_BaseColor",kind==null?tint:Color.white);m.SetFloat("_Smoothness",name=="Screen"?.22f:.12f);m.SetFloat("_Metallic",0);m.enableInstancing=true;
            if(kind!=null)
            {
                string tp=Folder+"/Textures/"+(kind=="floor"?"LinoleumParquet":name)+".png";
                if(!File.Exists(tp))
                {
                    const int n=512; var t=new Texture2D(n,n,TextureFormat.RGB24,false);var data=new Color[n*n];var rng=new System.Random(907+name.Length*31);
                    // One texture repeat per metre, deliberately no broad cloudy stains.
                    for(int y=0;y<n;y++)for(int x=0;x<n;x++)
                    {
                        float grain=((float)rng.NextDouble()-.5f)*.045f;
                        float fine=(Mathf.PerlinNoise(x*.36f,y*.36f)-.5f)*.028f;
                        float value=1+grain+fine;
                        if(kind=="wood"||kind=="floor")
                        {
                            value+=Mathf.Sin(x*.65f+Mathf.Sin(y*.027f)*2.0f)*.024f;
                            value+=(Mathf.PerlinNoise(x*.09f,y*.009f)-.5f)*.18f;
                            if(kind=="floor")
                            {
                                int tileX=x/128,tileY=y/128;
                                int u=(tileX+tileY)%2==0?x:y, v=(tileX+tileY)%2==0?y:x;
                                value=1+grain+fine+(Mathf.PerlinNoise(u*.09f,v*.012f)-.5f)*.16f;
                                value+=Mathf.Sin(u*.38f+Mathf.Sin(v*.025f)*1.2f)*.021f;
                                value+=Mathf.Sin((u/32)*4.3f+(v/128)*1.7f)*.045f;
                                if(u%32==0||v%128==0)value*=.88f;
                            }
                        }
                        if(kind=="cloth"||kind=="leather")value+=(x%3==0||y%3==0?-.02f:.006f);
                        if(kind=="tiles")
                        {
                            int cell=256;value+=Mathf.Sin((x/cell)*7.1f+(y/cell)*3.7f)*.035f;
                            if(x%cell<2||y%cell<2)value*=.66f;
                        }
                        data[y*n+x]=tint*value;
                    }
                    t.SetPixels(data);t.Apply();File.WriteAllBytes(tp,t.EncodeToPNG());Object.DestroyImmediate(t);
                }
                AssetDatabase.ImportAsset(tp,ImportAssetOptions.ForceSynchronousImport);
                var importer=(TextureImporter)AssetImporter.GetAtPath(tp);
                if(importer.wrapMode!=TextureWrapMode.Repeat||importer.anisoLevel!=4){importer.wrapMode=TextureWrapMode.Repeat;importer.anisoLevel=4;importer.SaveAndReimport();}
                m.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(tp));m.SetTextureScale("_BaseMap",Vector2.one);
            }
            EditorUtility.SetDirty(m);materials[name]=m;
        }
        public static Transform Node(Transform p,string name,Vector3 at=default)
        {var t=new GameObject(name).transform;t.SetParent(p,false);t.localPosition=at;return t;}
        public static Transform Part(Transform p,string name,Vector3 at,Mesh mesh,string mat)
        {var t=Node(p,name,at);t.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;t.gameObject.AddComponent<MeshRenderer>().sharedMaterial=materials[mat];return t;}
        public static Transform Box(Transform p,string name,Vector3 at,Vector3 size,string mat,float bevel=.004f)
            =>Part(p,name,at,Rounded(size,Mathf.Min(bevel,Mathf.Min(size.x,Mathf.Min(size.y,size.z))*.45f)),mat);
        public static void Solid(Transform p,Vector3 center,Vector3 size){var c=p.gameObject.AddComponent<BoxCollider>();c.center=center;c.size=size;}
        public static void Rod(Transform p,string name,Vector3 a,Vector3 b,float r,string mat)
        {var g=GameObject.CreatePrimitive(PrimitiveType.Cylinder);g.name=name;g.transform.SetParent(p,false);g.transform.localPosition=(a+b)/2;g.transform.localRotation=Quaternion.FromToRotation(Vector3.up,(b-a).normalized);g.transform.localScale=new Vector3(r*2,(b-a).magnitude/2,r*2);g.GetComponent<Renderer>().sharedMaterial=materials[mat];Object.DestroyImmediate(g.GetComponent<Collider>());}
        public static void Ball(Transform p,string name,Vector3 at,Vector3 size,string mat)
        {var g=GameObject.CreatePrimitive(PrimitiveType.Sphere);g.name=name;g.transform.SetParent(p,false);g.transform.localPosition=at;g.transform.localScale=size;g.GetComponent<Renderer>().sharedMaterial=materials[mat];Object.DestroyImmediate(g.GetComponent<Collider>());}
        public static void Cord(Transform p,string name,Vector3[] points,float r,string mat)
        {var t=Node(p,name);for(int i=1;i<points.Length;i++)Rod(t,"Segment",points[i-1],points[i],r,mat);foreach(var point in points)Ball(t,"Bend",point,Vector3.one*r*2,mat);}
        public static void Ring(Transform p,string name,Vector3 at,float radius,float tube,string mat,Quaternion rotation)
        {
            string key="Ring_"+radius.ToString("F4",CultureInfo.InvariantCulture)+"_"+tube.ToString("F4",CultureInfo.InvariantCulture);
            var mesh=Store(key,()=>
            {
                const int n=32,k=8;var v=new List<Vector3>();var tr=new List<int>();var uv=new List<Vector2>();
                for(int i=0;i<=n;i++)for(int j=0;j<=k;j++){float a=i*2*Mathf.PI/n,b=j*2*Mathf.PI/k;v.Add(new Vector3(Mathf.Cos(a)*(radius+Mathf.Cos(b)*tube),Mathf.Sin(a)*(radius+Mathf.Cos(b)*tube),Mathf.Sin(b)*tube));uv.Add(new Vector2(i/(float)n,j/(float)k));}
                for(int i=0;i<n;i++)for(int j=0;j<k;j++){int a=i*(k+1)+j;tr.AddRange(new[]{a,a+k+1,a+k+2,a,a+k+2,a+1});}
                var m=new Mesh();m.SetVertices(v);m.SetUVs(0,uv);m.SetTriangles(tr,0);m.RecalculateNormals();m.RecalculateBounds();return m;
            });Part(p,name,at,mesh,mat).localRotation=rotation;
        }
        public static Mesh Store(string name,Func<Mesh> build)
        {
            if(meshes.TryGetValue(name,out var mesh))return mesh;string path=Folder+"/Meshes/"+name+".asset";
            mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);if(mesh==null){mesh=build();mesh.name=name;AssetDatabase.CreateAsset(mesh,path);}meshes[name]=mesh;return mesh;
        }
        private static Mesh Rounded(Vector3 size,float radius)
        {
            string key="Box_"+Hash128.Compute(string.Format(CultureInfo.InvariantCulture,"{0:F4}_{1:F4}_{2:F4}_{3:F4}",size.x,size.y,size.z,radius));
            return Store(key,()=>
            {
                const int n=4;var vertices=new List<Vector3>();var normals=new List<Vector3>();var uv=new List<Vector2>();var triangles=new List<int>();
                foreach(var axis in new[]{Vector3.right,Vector3.left,Vector3.up,Vector3.down,Vector3.forward,Vector3.back})
                {
                    Vector3 u=Mathf.Abs(axis.y)>.5f?Vector3.right:Vector3.Cross(Vector3.up,axis),w=Vector3.Cross(axis,u);int start=vertices.Count;
                    for(int y=0;y<=n;y++)for(int x=0;x<=n;x++)
                    {
                        Vector3 q=Vector3.Scale(axis*.5f+u*(x/(float)n-.5f)+w*(y/(float)n-.5f),size);
                        Vector3 core=Vector3.Min(Vector3.Max(q,-size*.5f+Vector3.one*radius),size*.5f-Vector3.one*radius),normal=(q-core).normalized;
                        vertices.Add(radius>0?core+normal*radius:q);normals.Add(radius>0?normal:axis);uv.Add(new Vector2(Vector3.Dot(q,u),Vector3.Dot(q,w)));
                    }
                    for(int y=0;y<n;y++)for(int x=0;x<n;x++){int a=start+y*(n+1)+x;triangles.AddRange(new[]{a,a+1,a+n+2,a,a+n+2,a+n+1});}
                }
                var m=new Mesh();m.SetVertices(vertices);m.SetNormals(normals);m.SetUVs(0,uv);m.SetTriangles(triangles,0);m.RecalculateBounds();return m;
            });
        }
        public static void Handle(Transform p,Vector3 at,float width=.12f)
        {Rod(p,"Handle Mount",at+new Vector3(-width/2,0,.016f),at+new Vector3(-width/2,0,-.016f),.007f,"Metal");Rod(p,"Handle Mount",at+new Vector3(width/2,0,.016f),at+new Vector3(width/2,0,-.016f),.007f,"Metal");Rod(p,"Pull",at+new Vector3(-width/2,0,-.018f),at+new Vector3(width/2,0,-.018f),.009f,"Metal");}
        public static void Mug(Transform p,Vector3 at,string mat,float yaw=0)
        {
            var mug=Node(p,"Ceramic Mug",at);mug.localRotation=Quaternion.Euler(0,yaw,0);
            Rod(mug,"Cup",new Vector3(0,.006f,0),new Vector3(0,.102f,0),.041f,mat);Ring(mug,"Lip",new Vector3(0,.104f,0),.038f,.004f,mat,Quaternion.Euler(90,0,0));
            Rod(mug,"Tea",new Vector3(0,.105f,0),new Vector3(0,.106f,0),.034f,"Wood");Ring(mug,"Handle",new Vector3(.048f,.055f,0),.024f,.006f,mat,Quaternion.identity);
        }
    }
}
