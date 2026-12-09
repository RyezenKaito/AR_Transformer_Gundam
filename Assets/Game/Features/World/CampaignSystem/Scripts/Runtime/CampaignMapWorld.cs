using System;
using System.Collections.Generic;
using UnityEngine;

namespace GundamCampaign
{
    // Deterministic miniature scenery. Editor installer persists the generated resources.
    public static class CampaignMapWorld
    {
        static System.Random rng;
        static Dictionary<string,Material> materials;
        static Transform parent;
        static float R(float a,float b)=>(float)(a+rng.NextDouble()*(b-a));
        public static float Height(float x,float z)
        {
            float edge=1-(x*x/(54*54)+z*z/(39*39));
            if(x< -20 && z>3)edge-=Mathf.InverseLerp(-20,-48,x)*1.3f*Mathf.InverseLerp(3,25,z);
            if(z>22 && x>0)edge-=Mathf.InverseLerp(22,29,z)*1.1f;
            float island=1-Vector2.Distance(new Vector2(x,z),new Vector2(16,31))/12;
            float coast=Mathf.Max(edge,island);
            if(coast<.06f)return -1.3f;
            return Mathf.SmoothStep(-.6f,1.3f,Mathf.Clamp01(coast*4))+Mathf.PerlinNoise(x*.055f+25,z*.055f+25)*1.2f;
        }
        public static void Build(Transform root,CampaignDefinition definition)
        {
            rng=new System.Random(31941);materials=new Dictionary<string,Material>();
            parent=new GameObject("Ground Diorama").transform;parent.SetParent(root,false);
            Ground();Settlements();Nature();Harbor();Volcano();
            var orbital=new GameObject("Orbital Diorama").transform;orbital.SetParent(root,false);orbital.localPosition=new Vector3(250,0,0);parent=orbital;
            Orbit(definition);orbital.gameObject.SetActive(false);
        }
        static Material Mat(string name,Color color,bool glow=false)
        {
            if(materials.TryGetValue(name,out var m))return m;
            m=new Material(Shader.Find("Universal Render Pipeline/Lit")){name="Campaign · "+name,color=color};
            m.SetFloat("_Smoothness",.22f);
            if(glow){m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",color*1.8f);}
            materials.Add(name,m);return m;
        }
        static GameObject Shape(string name,PrimitiveType primitive,Vector3 p,Vector3 scale,Material material,Vector3 euler=default)
        {
            var go=GameObject.CreatePrimitive(primitive);go.name=name;go.transform.SetParent(parent,false);go.transform.localPosition=p;go.transform.localScale=scale;go.transform.localEulerAngles=euler;
            go.GetComponent<Renderer>().sharedMaterial=material;
            var collider=go.GetComponent<Collider>();if(Application.isPlaying)UnityEngine.Object.Destroy(collider);else UnityEngine.Object.DestroyImmediate(collider);
            return go;
        }
        static GameObject MeshObject(string name,Mesh mesh,Material mat)
        {
            var go=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));go.transform.SetParent(parent,false);go.GetComponent<MeshFilter>().sharedMesh=mesh;go.GetComponent<MeshRenderer>().sharedMaterial=mat;return go;
        }
        static void Ground()
        {
            int n=128;var vertices=new List<Vector3>();var colors=new List<Color>();var tris=new List<int>();
            for(int z=0;z<=n;z++)for(int x=0;x<=n;x++)
            {
                float wx=(x/(float)n-.5f)*122,wz=(z/(float)n-.5f)*94;float h=Height(wx,wz);vertices.Add(new Vector3(wx,h,wz));
                float noise=Mathf.PerlinNoise(wx*.13f+50,wz*.13f+50);
                Color c=Color.Lerp(new Color(.33f,.43f,.23f),new Color(.58f,.65f,.35f),noise);
                if(wx>15 && wz<20)c=Color.Lerp(new Color(.66f,.40f,.20f),new Color(.87f,.70f,.39f),noise);
                if(Vector2.Distance(new Vector2(wx,wz),new Vector2(16,31))<12)c=Color.Lerp(new Color(.16f,.18f,.19f),new Color(.33f,.28f,.24f),noise);
                if(h<1.2f)c=Color.Lerp(new Color(.77f,.71f,.49f),c,Mathf.InverseLerp(0,1.2f,h));colors.Add(c);
            }
            for(int z=0;z<n;z++)for(int x=0;x<n;x++){int i=z*(n+1)+x;tris.AddRange(new[]{i,i+n+1,i+1,i+1,i+n+1,i+n+2});}
            var mesh=new Mesh{name="Campaign Continent"};mesh.SetVertices(vertices);mesh.SetTriangles(tris,0);mesh.SetColors(colors);mesh.RecalculateNormals();mesh.RecalculateBounds();
            var material=new Material(Shader.Find("Campaign/Cartographic Terrain")){name="Campaign Terrain"};MeshObject("Continent · five biomes",mesh,material);
            int grid=65;vertices.Clear();colors.Clear();tris.Clear();
            for(int z=0;z<=grid;z++)for(int x=0;x<=grid;x++)
            {
                float wx=(x/(float)grid-.5f)*190,wz=(z/(float)grid-.5f)*150;vertices.Add(new Vector3(wx,-.05f,wz));
                float depth=Height(wx,wz)>-1?1:.1f;colors.Add(Color.Lerp(new Color(.045f,.22f,.29f),new Color(.16f,.51f,.52f),depth));
            }
            for(int z=0;z<grid;z++)for(int x=0;x<grid;x++){int i=z*(grid+1)+x;tris.AddRange(new[]{i,i+grid+1,i+1,i+1,i+grid+1,i+grid+2});}
            mesh=new Mesh{name="Campaign Ocean"};mesh.SetVertices(vertices);mesh.SetTriangles(tris,0);mesh.SetColors(colors);mesh.RecalculateNormals();
            var water=new Material(material){name="Campaign Animated Ocean"};water.SetFloat("_Water",1);MeshObject("Ocean · shoals and currents",mesh,water);
            Path("City arterial",new[]{new Vector3(-33,0,-29),new Vector3(-24,0,-21),new Vector3(-12,0,-14),new Vector3(3,0,-17),new Vector3(17,0,-8),new Vector3(30,0,2)},Mat("Sand road",new Color(.75f,.66f,.43f)),.9f,true);
            Path("River",new[]{new Vector3(-6,0,32),new Vector3(-14,0,21),new Vector3(-8,0,11),new Vector3(-16,0,1),new Vector3(-9,0,-9),new Vector3(-6,0,-28)},Mat("River turquoise",new Color(.15f,.53f,.58f)),1.1f,true);
        }
        static void Settlements()
        {
            var concrete=Mat("City limestone",new Color(.59f,.67f,.64f));var roof=Mat("Blue metal roofs",new Color(.17f,.29f,.34f));
            var asphalt=Mat("Asphalt",new Color(.21f,.27f,.28f));var window=Mat("Windows",new Color(.50f,.87f,.82f));
            Shape("City foundation",PrimitiveType.Cube,new Vector3(-24,1.2f,-20),new Vector3(24,.35f,17),Mat("Plaza",new Color(.62f,.61f,.50f)));
            Shape("Main avenue",PrimitiveType.Cube,new Vector3(-24,1.45f,-20),new Vector3(25,.08f,2),asphalt);
            Shape("Cross avenue",PrimitiveType.Cube,new Vector3(-22,1.45f,-20),new Vector3(2,.08f,18),asphalt);
            for(int i=0;i<20;i++)
            {
                float x=-34+(i%5)*5.2f,z=-26+(i/5)*4.2f;if(Mathf.Abs(x+22)<2||Mathf.Abs(z+20)<1.6f)continue;
                float h=R(2.2f,7.8f);Shape("City block "+i,PrimitiveType.Cube,new Vector3(x,1.4f+h/2,z),new Vector3(3.4f,h,2.8f),concrete);
                Shape("Rooftop "+i,PrimitiveType.Cube,new Vector3(x,1.5f+h,z),new Vector3(3.7f,.25f,3.1f),roof);
                for(int k=0;k<3;k++)Shape("Window band",PrimitiveType.Cube,new Vector3(x,2.1f+k*(h/3),z-1.42f),new Vector3(2.8f,.15f,.04f),window);
            }
            var steel=Mat("Industrial steel",new Color(.32f,.40f,.43f));var rust=Mat("Container rust",new Color(.61f,.32f,.19f));
            for(int i=0;i<4;i++)
            {
                var p=new Vector3(-3+i*6,2.4f,-29);Shape("Warehouse "+i,PrimitiveType.Cube,p,new Vector3(4.8f,3,6),steel);
                Shape("Sawtooth roof",PrimitiveType.Cube,p+Vector3.up*1.65f,new Vector3(5.2f,.35f,6.4f),roof,new Vector3(0,0,7));
            }
            for(int i=0;i<18;i++){var p=new Vector3(-3+(i%6)*3.2f,1.9f,-21+(i/6)*2.5f);Shape("Cargo container "+i,PrimitiveType.Cube,p,new Vector3(2.6f,1.5f,1.6f),i%3==0?steel:rust);}
            for(int i=0;i<3;i++)Shape("Storage tank "+i,PrimitiveType.Cylinder,new Vector3(19,3,-26+i*4),new Vector3(2.5f,2.1f,2.5f),concrete);
            Shape("Spaceport pad",PrimitiveType.Cylinder,new Vector3(8,1.4f,-10),new Vector3(7,.2f,7),roof);
            Shape("Launch beacon",PrimitiveType.Cylinder,new Vector3(8,3.2f,-10),new Vector3(.4f,1.6f,.4f),Mat("Launch cyan",CampaignUI.Cyan,true));
            var adobe=Mat("Desert adobe",new Color(.72f,.54f,.34f));
            for(int i=0;i<11;i++)
            {
                float x=25+(i%4)*3.9f,z=-6+(i/4)*5;float h=R(1.5f,2.8f);
                Shape("Desert settlement "+i,PrimitiveType.Cube,new Vector3(x,Height(x,z)+h/2,z),new Vector3(2.8f,h,2.4f),adobe);
                Shape("Desert roof",PrimitiveType.Cube,new Vector3(x,Height(x,z)+h,z),new Vector3(3.1f,.23f,2.7f),rust);
            }
            Shape("Watchtower legs",PrimitiveType.Cube,new Vector3(38,3.5f,11),new Vector3(.8f,5,.8f),rust);
            Shape("Watchtower deck",PrimitiveType.Cube,new Vector3(38,6,11),new Vector3(3,.5f,3),roof);
        }
        static void Nature()
        {
            var trunk=Mat("Tree bark",new Color(.29f,.24f,.14f));var leaf=Mat("Forest pine",new Color(.14f,.31f,.23f));var leaf2=Mat("Forest olive",new Color(.31f,.43f,.20f));
            for(int i=0;i<190;i++)
            {
                float x=R(-45,15),z=R(-8,34);float h=Height(x,z);if(h<1.2f||Mathf.Abs(x+z*.15f+9)<4)continue;
                float size=R(.7f,1.6f);Shape("Pine trunk",PrimitiveType.Cylinder,new Vector3(x,h+size*.4f,z),new Vector3(.15f,size*.4f,.15f),trunk);
                Rock("Pine crown",new Vector3(x,h+size*.5f,z),size*.8f,size*2.3f,i%4==0?leaf2:leaf,7,2,true);
            }
            var sandstone=Mat("Sandstone",new Color(.60f,.37f,.21f));var granite=Mat("Mountain granite",new Color(.48f,.51f,.43f));
            foreach(var p in new[]{new Vector3(-36,0,28),new Vector3(-20,0,31),new Vector3(-4,0,29),new Vector3(42,0,15),new Vector3(41,0,-3),new Vector3(25,0,18)})
                Rock("Canyon / mountain",new Vector3(p.x,Height(p.x,p.z),p.z),R(4,7),R(7,14),p.x>20?sandstone:granite,17,8,false);
            var cactus=Mat("Desert sage",new Color(.33f,.43f,.23f));var grass=Mat("Dry golden grass",new Color(.61f,.55f,.29f));
            for(int i=0;i<80;i++)
            {
                float x=R(20,46),z=R(-15,18);float y=Height(x,z);if(y<1)continue;
                if(i%4==0)
                {
                    Shape("Saguaro",PrimitiveType.Capsule,new Vector3(x,y+1.05f,z),new Vector3(.4f,1.05f,.4f),cactus);
                    Shape("Cactus arm",PrimitiveType.Capsule,new Vector3(x+.4f,y+.9f,z),new Vector3(.25f,.55f,.25f),cactus,new Vector3(0,0,65));
                }
                else Rock("Dry scrub",new Vector3(x,y,z),.45f,.6f,grass,5,2,true);
            }
        }
        static void Harbor()
        {
            var dock=Mat("Harbor stone",new Color(.39f,.47f,.46f));var submerged=Mat("Submerged ruins",new Color(.17f,.40f,.41f));
            foreach(var p in new[]{new Vector3(-39,0,12),new Vector3(-30,0,27)})Rock("Coastal islet",p,4,6,dock,13,5,false);
            for(int i=0;i<4;i++)Shape("Broken pier",PrimitiveType.Cube,new Vector3(-36+i*3.5f,.4f,8),new Vector3(2.5f,.6f,2.8f),dock,new Vector3(0,i*3,0));
            for(int i=0;i<9;i++)Shape("Drowned cargo silhouette",PrimitiveType.Cube,new Vector3(-43+(i%3)*5,-.15f,14+(i/3)*4),new Vector3(3,.5f,2),submerged,new Vector3(0,R(-30,30),0));
            Shape("Harbor crane mast",PrimitiveType.Cube,new Vector3(-23,3,12),new Vector3(.6f,6,.6f),dock);
            Shape("Harbor crane boom",PrimitiveType.Cube,new Vector3(-27,6,12),new Vector3(8,.5f,.5f),dock,new Vector3(0,0,8));
        }
        static void Volcano()
        {
            var rock=Mat("Volcanic basalt",new Color(.20f,.19f,.21f));var lava=Mat("Lava orange",new Color(1,.23f,.035f),true);
            Rock("Caldera mountain",new Vector3(16,1.7f,31),7,11,rock,27,11,false,true);
            Shape("Molten crater",PrimitiveType.Cylinder,new Vector3(16,11.5f,31),new Vector3(3.2f,.14f,3.2f),lava);
            for(int i=0;i<4;i++)
            {
                float angle=i*1.55f;var points=new Vector3[6];
                for(int j=0;j<6;j++){float r=1.3f+j*1.2f;points[j]=new Vector3(16+Mathf.Cos(angle+j*.12f)*r,11.8f-j*1.8f,31+Mathf.Sin(angle+j*.12f)*r);}
                Path("Lava tributary",points,lava,.22f,false);
            }
            var smoke=Mat("Ash smoke",new Color(.29f,.28f,.29f));
            for(int i=0;i<7;i++)Shape("Smoke plume",PrimitiveType.Sphere,new Vector3(16+i*.35f,14+i*1.8f,31+i*.12f),Vector3.one*(2+i*.45f),smoke);
        }
        static void Orbit(CampaignDefinition definition)
        {
            var earth=Shape("Earth · rotating",PrimitiveType.Sphere,new Vector3(-15,8,6),Vector3.one*26,definition.earthMaterial?definition.earthMaterial:Mat("Earth fallback",new Color(.08f,.32f,.55f)));
            earth.AddComponent<CampaignSceneryMotion>().degreesPerSecond=1.2f;
            Shape("Moon",PrimitiveType.Sphere,new Vector3(6,6,22),Vector3.one*4,Mat("Moon",new Color(.56f,.59f,.57f)));
            var gold=Mat("Starlight",new Color(.74f,.81f,.88f),true);
            for(int i=0;i<170;i++)Shape("Star",PrimitiveType.Quad,new Vector3(R(-90,90),R(-5,70),R(38,65)),Vector3.one*R(.05f,.18f),gold,new Vector3(35,0,0));
            if(definition.shipPrefab)
            {
                var go=UnityEngine.Object.Instantiate(definition.shipPrefab,parent);go.name="Flagship · existing asset";go.transform.localPosition=new Vector3(28,3,11);Normalize(go,19);go.transform.localRotation=Quaternion.Euler(0,-25,0);DisableExtras(go);
            }
            for(int i=0;i<18;i++)
            {
                var p=new Vector3(R(4,35),R(1,5),R(-20,15));
                if(definition.asteroidPrefab){var go=UnityEngine.Object.Instantiate(definition.asteroidPrefab,parent);go.transform.localPosition=p;Normalize(go,R(.7f,2));go.transform.localRotation=Quaternion.Euler(R(0,180),R(0,180),R(0,180));DisableExtras(go);}
                else Rock("Asteroid",p,1,1.3f,Mat("Asteroid stone",new Color(.36f,.34f,.31f)),8,4,false);
            }
            for(int i=0;i<3;i++)
            {
                var ship=Shape("Escort",PrimitiveType.Cube,new Vector3(3+i*4,3,-6+i*2),new Vector3(1,.4f,3),Mat("Ship hull",new Color(.37f,.44f,.48f)),new Vector3(0,-25,0));
                Shape("Escort wing",PrimitiveType.Cube,ship.transform.localPosition,new Vector3(3,.15f,1),Mat("Ship hull",new Color(.37f,.44f,.48f)),new Vector3(0,-25,0));
            }
            for(int i=0;i<3;i++)
            {
                var go=new GameObject("Warm meteor "+i);go.transform.SetParent(parent,false);var motion=go.AddComponent<CampaignSceneryMotion>();motion.meteor=true;motion.phase=i*2.8f;
                var line=go.AddComponent<LineRenderer>();line.useWorldSpace=false;line.positionCount=2;line.SetPosition(0,Vector3.zero);line.SetPosition(1,new Vector3(-3,0,1));line.startWidth=.09f;line.endWidth=0;line.sharedMaterial=Mat("Meteor ember",new Color(1,.26f,.03f),true);line.startColor=new Color(1,.85f,.3f);line.endColor=new Color(.9f,.06f,.01f,0);
            }
        }
        static void Normalize(GameObject go,float extent)
        {
            var renderers=go.GetComponentsInChildren<Renderer>();if(renderers.Length==0)return;
            var bounds=renderers[0].bounds;foreach(var r in renderers)bounds.Encapsulate(r.bounds);
            go.transform.localScale*=extent/Mathf.Max(.001f,Mathf.Max(bounds.size.x,Mathf.Max(bounds.size.y,bounds.size.z)));
        }
        static void DisableExtras(GameObject go)
        {
            foreach(var c in go.GetComponentsInChildren<Collider>())c.enabled=false;
            foreach(var b in go.GetComponentsInChildren<MonoBehaviour>())b.enabled=false;
            foreach(var l in go.GetComponentsInChildren<Light>())l.enabled=false;
        }
        static void Rock(string name,Vector3 position,float radius,float height,Material mat,int sides,int rings,bool pointed,bool crater=false)
        {
            var verts=new List<Vector3>();var tris=new List<int>();
            var irregular=new float[sides];for(int i=0;i<sides;i++)irregular[i]=R(.82f,1.15f);
            for(int j=0;j<=rings;j++)for(int i=0;i<sides;i++)
            {
                float t=j/(float)rings;float r=pointed?radius*(1-t)+.015f:radius*(1-.78f*t)*(1+.12f*Mathf.Sin(t*25));
                if(crater && j==rings)r=radius*.24f;
                float a=i*Mathf.PI*2/sides;verts.Add(new Vector3(Mathf.Cos(a)*r*irregular[i],height*t+((j==0||pointed)?0:Mathf.Sin(a*3+1)*.13f),Mathf.Sin(a)*r*irregular[i]));
                if(j<rings){int a0=j*sides+i,b0=j*sides+(i+1)%sides;tris.AddRange(new[]{a0,a0+sides,b0,b0,a0+sides,b0+sides});}
            }
            if(!crater)for(int i=1;i<sides-1;i++)tris.AddRange(new[]{rings*sides,rings*sides+i+1,rings*sides+i});
            var mesh=new Mesh{name=name};mesh.SetVertices(verts);mesh.SetTriangles(tris,0);mesh.RecalculateNormals();mesh.RecalculateBounds();var go=MeshObject(name,mesh,mat);go.transform.localPosition=position;
        }
        public static void Path(string name,Vector3[] points,Material material,float width,bool surface,Transform owner=null)
        {
            var go=new GameObject(name);go.transform.SetParent(owner?owner:parent,false);var line=go.AddComponent<LineRenderer>();line.useWorldSpace=false;line.positionCount=points.Length;line.startWidth=line.endWidth=width;line.sharedMaterial=material;line.numCornerVertices=4;
            for(int i=0;i<points.Length;i++){var p=points[i];if(surface)p.y=Height(p.x,p.z)+.08f;line.SetPosition(i,p);}
        }
    }
}
