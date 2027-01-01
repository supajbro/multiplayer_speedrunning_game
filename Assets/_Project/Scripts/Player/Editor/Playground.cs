using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

namespace Project.Player.Editor
{
    public static class Playground
    {
        const string Root = "Assets/_Project/";
        const string Folder = Root + "Prefabs/Player/";
        const string ScenePath = Root + "Scenes/PlayerMovementTest.unity";
        const string SettingsPath = Root + "Settings/Player/DefaultPlayerControllerSettings.asset";
        static Material ink, teal, white, gold, red, slab, dark, blue;
        static Font font;

        static Material Mat(string name, string hex, bool transparent = false)
        {
            var path = Folder + name + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat) return mat;
            mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            ColorUtility.TryParseHtmlString("#" + hex, out Color color);
            mat.SetColor("_BaseColor", color);
            if (transparent)
            {
                mat.SetFloat("_Surface", 1);
                mat.SetFloat("_SrcBlend", 5);
                mat.SetFloat("_DstBlend", 10);
                mat.SetFloat("_ZWrite", 0);
                mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                mat.SetOverrideTag("RenderType","Transparent");
                mat.renderQueue = 3000;
                mat.SetShaderPassEnabled("ShadowCaster", false);
            }
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        static Transform Node(string name, Transform parent, Vector3 pos)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = pos;
            return t;
        }

        static Transform Shape(string name, Vector3 pos, Vector3 size, Material mat,
            Transform parent = null, PrimitiveType kind = PrimitiveType.Cube, bool solid = true)
        {
            var obj = GameObject.CreatePrimitive(kind);
            obj.name = name;
            var t = obj.transform;
            t.SetParent(parent, false);
            t.localPosition = pos;
            t.localScale = size;
            obj.GetComponent<Renderer>().sharedMaterial = mat;
            if (parent || !solid) Object.DestroyImmediate(obj.GetComponent<Collider>());
            return t;
        }

        static Text Label(Transform parent, string content, float x, float y, float width)
        {
            var t = new GameObject("Readout", typeof(RectTransform)).AddComponent<Text>();
            t.transform.SetParent(parent, false);
            var r = t.rectTransform;
            r.anchorMin = r.anchorMax = r.pivot = Vector2.up;
            r.anchoredPosition = new Vector2(x, -y);
            r.sizeDelta = new Vector2(width, 24);
            t.font = font;
            t.fontSize = 16;
            t.color = x > 100 ? new Color(.25f,1,.85f) : Color.white;
            t.text = content;
            return t;
        }

        static GameObject Player(PlayerControllerSettings c)
        {
            // Rebuilding the test course must preserve the authored runner and its animation rig.
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(Folder + "Runner.prefab");
            if (existing) return existing;

            var root = new GameObject("Runner");
            root.layer = 2;
            var motor = root.AddComponent<PlayerMotor>();
            motor.settings = c;
            motor.balloons = root.GetComponent<BalloonState>();
            motor.capsule = root.GetComponent<CapsuleCollider>();
            motor.capsule.height = c.height;
            motor.capsule.radius = c.radius;
            motor.capsule.center = Vector3.up * (c.height / 2);
            motor.platforms = new CoursePlatform[0];
            var local = root.AddComponent<LocalPlayerInput>();
            local.motor = motor;
            var view = local.view = Node("Presentation",root.transform,Vector3.zero).gameObject.AddComponent<PlayerView>();
            view.settings = c;
            var body = view.body = Node("Suit",view.transform,Vector3.zero);
            Shape("Jacket",new Vector3(0,1.03f,0),new Vector3(.59f,.39f,.47f),teal,body,PrimitiveType.Capsule);
            Shape("Helmet",new Vector3(0,1.56f,0),new Vector3(.59f,.56f,.58f),white,body,PrimitiveType.Sphere);
            Shape("Visor",new Vector3(0,1.56f,.13f),new Vector3(.58f,.32f,.45f),ink,body,PrimitiveType.Sphere);
            Shape("Backpack",new Vector3(0,1.08f,-.24f),new Vector3(.44f,.52f,.23f),ink,body);
            Shape("Stripe",new Vector3(0,1.1f,-.365f),new Vector3(.31f,.075f,.03f),gold,body);
            view.pack = Node("Tether",body,new Vector3(0,1.3f,-.34f));
            for (int i=-1;i<=1;i+=2)
            {
                Shape("Leg",new Vector3(.16f*i,.43f,0),new Vector3(.24f,.38f,.26f),ink,body,PrimitiveType.Capsule);
                Shape("Boot",new Vector3(.16f*i,.11f,.04f),new Vector3(.26f,.21f,.39f),white,body);
                Shape("Sleeve",new Vector3(.37f*i,1.04f,0),new Vector3(.2f,.3f,.23f),white,body,PrimitiveType.Capsule);
                Shape("Glove",new Vector3(.37f*i,.79f,.04f),Vector3.one*.22f,ink,body,PrimitiveType.Sphere);
            }
            view.leftHand = Node("Left Hand",body,new Vector3(-.37f,.79f,.04f));
            view.rightHand = Node("Right Hand",body,new Vector3(.37f,.79f,.04f));
            view.weaponSocket = Node("Weapon Socket",view.rightHand,Vector3.forward*.1f);
            view.aimOrigin = Node("Aim Origin",body,new Vector3(0,1.55f,.3f));
            view.targets = new Transform[3];
            view.balloons = new Renderer[3];
            view.strings = new LineRenderer[3];
            var materials = new[]{ Mat("Mint","18E5C0",true),Mat("Sun","FFBC27",true),Mat("Cherry","FF4061",true) };
            for(int i=0;i<3;i++)
            {
                var target = view.targets[i] = Node("Target "+(i+1),view.transform,
                    new Vector3(i==2?0:i==0?-.46f:.46f,i==2?3.12f:2.62f,i==2?-.48f:-.25f));
                view.balloons[i] = Shape("Balloon",Vector3.zero,new Vector3(.69f,.84f,.69f),
                    materials[i],target,PrimitiveType.Sphere).GetComponent<Renderer>();
                var line = view.strings[i] = target.gameObject.AddComponent<LineRenderer>();
                line.sharedMaterial = materials[i];
                line.useWorldSpace = true;
                line.widthMultiplier = .017f;
                line.positionCount = 2;
                line.SetPosition(0,view.pack.position);
                line.SetPosition(1,target.position);
            }
            var camera = view.lens = Node("Orbit",root.transform,new Vector3(0,2.8f,-5.45f));
            camera.localRotation = Quaternion.Euler(c.startPitch,0,0);
            camera.tag = "MainCamera";
            var orbit = local.orbit = camera.gameObject.AddComponent<OrbitCamera>();
            orbit.settings = c;
            orbit.lens = camera.gameObject.AddComponent<Camera>();
            orbit.lens.nearClipPlane = .04f;
            orbit.lens.fieldOfView = c.baseFov;
            orbit.lens.clearFlags = CameraClearFlags.SolidColor;
            orbit.lens.backgroundColor = new Color(.55f,.76f,.93f);
            camera.gameObject.AddComponent<AudioListener>();
            var hud = local.hud = root.AddComponent<PlayerHud>();
            hud.motor = motor;
            hud.lens = orbit.lens;
            var canvas = hud.panel = new GameObject("Telemetry",typeof(RectTransform)).AddComponent<Canvas>();
            canvas.transform.SetParent(root.transform,false);
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var bg = new GameObject("Panel",typeof(RectTransform)).AddComponent<Image>();
            bg.transform.SetParent(canvas.transform,false);
            var rect = bg.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.up;
            rect.anchoredPosition = new Vector2(16,-16);
            rect.sizeDelta = new Vector2(224,264);
            bg.color = new Color(.025f,.06f,.13f,.91f);
            string[] labels = {"Planar m/s","Vertical m/s","Mode","Grounded","Slope °","Balloons","Profile","Jump","Dive","FOV °"};
            hud.values = new Text[labels.Length];
            for(int i=0;i<labels.Length;i++)
            {
                Label(rect,labels[i],14,12+i*24,130);
                hud.values[i] = Label(rect,"-",148,12+i*24,74);
            }
            hud.enabled = canvas.enabled = false;
            var prefab = PrefabUtility.SaveAsPrefabAsset(root,Folder+"Runner.prefab");
            Object.DestroyImmediate(root);
            return prefab;
        }

        static void Sign(string text,float x,float y,float z,float size = .13f)
        {
            var t = Node(text,null,new Vector3(x,y,z)).gameObject.AddComponent<TextMesh>();
            t.anchor = TextAnchor.MiddleCenter;
            t.font = font;
            t.GetComponent<Renderer>().sharedMaterial = font.material;
            t.fontSize = 64;
            t.characterSize = size;
            t.text = text;
            t.color = Color.white;
        }

        static Transform Deck(string name,float x,float y,float z,float w,float d,Material m)
        {
            return Shape(name,new Vector3(x,y-.25f,z),new Vector3(w,.5f,d),m);
        }

        static void Ramp(float x,float z,float rise,float run,float width,Material m)
        {
            var rotation = Quaternion.Euler(-Mathf.Atan2(rise,run)*Mathf.Rad2Deg,0,0);
            var pos = new Vector3(x,Mathf.Abs(rise)/2,z) - rotation*Vector3.up*.25f;
            Shape("Incline",pos,new Vector3(width,.5f,Mathf.Sqrt(run*run+rise*rise)),m).rotation = rotation;
        }

        public static void Build()
        {
            if (Application.isPlaying || System.IO.File.Exists(ScenePath)) return;
            var prior = SceneManager.GetActiveScene();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(scene);
            if (!AssetDatabase.IsValidFolder(Folder.TrimEnd('/'))) AssetDatabase.CreateFolder(Root+"Prefabs","Player");
            if (!AssetDatabase.IsValidFolder(Root+"Settings/Player")) AssetDatabase.CreateFolder(Root+"Settings","Player");
            var c = AssetDatabase.LoadAssetAtPath<PlayerControllerSettings>(SettingsPath);
            if (!c)
            {
                c = ScriptableObject.CreateInstance<PlayerControllerSettings>();
                AssetDatabase.CreateAsset(c,SettingsPath);
            }
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            ink = Mat("Midnight","172639");
            slab = Mat("Concrete","849AB1");
            dark = Mat("Track","324963");
            white = Mat("Chalk","F5FBFF");
            teal = Mat("Lagoon","06ADA3");
            gold = Mat("Amber","FFAE24");
            red = Mat("Coral","F64D55");
            blue = Mat("Azure","3373CA");
            var player = (GameObject)PrefabUtility.InstantiatePrefab(Player(c),scene);
            player.transform.position = Vector3.up*c.skin;
            var motor = player.GetComponent<PlayerMotor>();
            motor.spawn = Node("Spawn",null,player.transform.position);
            var light = Node("Sun",null,Vector3.up*18).gameObject.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.6f;
            light.shadows = LightShadows.Soft;
            light.transform.rotation = Quaternion.Euler(48,-35,0);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(.72f,.78f,.88f);
            Deck("Starting plaza",0,0,-2,62,18,slab);
            Deck("Sprint",0,0,37,8,60,dark);
            for(int i=0;i<=60;i+=5)
            {
                float z=7+i;
                foreach(int side in new[]{-1,1})
                {
                    Shape("Lane",new Vector3(side*3.76f,.008f,z-2.5f),new Vector3(.12f,.012f,5),teal,null,PrimitiveType.Cube,false);
                    Shape("Split",new Vector3(side*3.15f,.01f,z),new Vector3(1.3f,.015f,.12f),white,null,PrimitiveType.Cube,false);
                }
                if(i%10==0)
                {
                    Shape("Marker",new Vector3(-4.55f,.56f,z),new Vector3(1.3f,1.15f,.18f),ink);
                    Sign(i+"m",-4.55f,.6f,z-.1f,.09f);
                }
            }
            foreach(var lane in new[]{(-26,"LIFT"),(-17,"RAMPS"),(-9,"WALL"),(0,"SPRINT"),(10,"SLIDE"),(20,"JUMPS"),(28,"STEPS")})
            {
                Shape("Gate",new Vector3(lane.Item1,5.5f,8),new Vector3(6,1.35f,.24f),ink,null,PrimitiveType.Cube,false);
                Sign(lane.Item2,lane.Item1,5.5f,7.86f,.15f);
            }
            Deck("Chimney",-9,0,18,6,22,slab);
            foreach(int side in new[]{-1,1})
                Shape("Wall",new Vector3(-9+side*2.1f,5,18),new Vector3(.5f,10,15),blue);
            Deck("Wall exit",-9,6,28,5,4,gold);
            Ramp(-17,13,5,12,7,teal);
            Deck("Crest",-17,5,22,7,6,dark);
            Ramp(-17,29,-5,8,7,teal);
            Deck("Runout",-17,0,45,7,24,dark);
            var lift = Deck("Elevator",-26,0,11,7,8,gold).gameObject.AddComponent<CoursePlatform>();
            lift.platformId=1;
            lift.period=10;
            lift.travel=Vector3.up*18;
            Deck("Drop",-26,18,20,7,10,blue);
            Deck("Landing",-26,0,34,9,18,slab);
            Deck("Slide",10,0,22,8,30,dark);
            foreach(float z in new[]{16,28})
            {
                Shape("Tunnel",new Vector3(10,1.58f,z),new Vector3(8,.8f,4),red);
                foreach(int side in new[]{-1,1})
                    Shape("Post",new Vector3(10+side*3.7f,.6f,z),new Vector3(.6f,1.2f,4),ink);
            }
            Deck("Approach",20,0,12,8,10,dark);
            Deck("2 m",20,2,22,8,6,teal);
            Deck("2.6 m",20,4.6f,32,8,7,blue);
            Deck("3.2 m",20,7.8f,41,8,6,gold);
            for(int i=0;i<20;i++) Deck("Stair",28,.25f*(i+1),7.35f+.7f*i,5,.7f,i%2==0?slab:dark);
            Deck("Lookout",28,5,25,5,8,teal);
            var shuttle = Deck("Shuttle",10,0,42,5,5,gold).gameObject.AddComponent<CoursePlatform>();
            shuttle.platformId=2;
            shuttle.travel=new Vector3(0,0,8);
            motor.platforms=new[]{lift,shuttle};
            PrefabUtility.RecordPrefabInstancePropertyModifications(motor);
            Deck("Traverse",10,1,57,7,7,teal);
            Deck("Final hurdle",7,2,64,5,4,blue);
            Deck("Finish",0,0,71,18,8,gold);
            Shape("Finish board",new Vector3(0,2,74),new Vector3(12,3,.4f),ink);
            Sign("FINISH",0,2,73.75f,.27f);
            EditorSceneManager.SaveScene(scene,ScenePath);
            AssetDatabase.SaveAssets();
            if (!prior.isDirty && prior.path.Length>0) EditorSceneManager.CloseScene(prior,true);
            else EditorSceneManager.CloseScene(scene,true);
        }
    }
}
