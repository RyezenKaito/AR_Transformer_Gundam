#if UNITY_EDITOR
using System.IO;
using GundamGame.Challenge;
using GundamGame.CombatDemo;
using UnityEditor;
using UnityEngine;

namespace GundamGame.Story.EditorTools
{
    /// <summary>
    /// Builds the Unicorn (normal) story boss from the playable Unicorn mesh and the
    /// Full Armor Unicorn Challenge boss logic, then writes Resources/StoryCampaignRoster.asset:
    ///   Map 1 Đại lộ thành phố : RX-78-2 escorts + boss Unicorn Gundam
    ///   Map 2 Nhà kho khu 09   : Justice escorts  + boss Blue Flame
    ///   Map 3 Tiền đồn sa mạc  : Kamiki escorts   + boss Kamiki Burning
    /// Menu: Gundam/Story/Rebuild Campaign Roster
    /// </summary>
    public static class StoryCampaignRosterBuilder
    {
        const string BossRoot="Assets/Game/Features/Story/Boss/UnicornStoryBoss";
        const string RosterPath="Assets/Game/Features/Story/Resources/StoryCampaignRoster.asset";
        const string FaPrefab="Assets/Game/Features/Challenge/Prefabs/FullArmorUnicorn Challenge Boss.prefab";
        const string FaEnemy="Assets/Game/Features/Challenge/Data/FullArmorUnicorn Enemy.asset";
        const string FaBoss="Assets/Game/Features/Challenge/Data/FullArmorUnicorn Boss.asset";
        const string UnicornFbx="Assets/Game/Features/Characters/Unicorn/Art/Unicorn_Base.fbx";
        const string UnicornPortrait="Assets/Game/Features/MainMenu/Lobby/Striker/Portraits/Unicorn.png";
        const string JusticeEnemy="Assets/Game/Features/Challenge/Data/Justice Enemy.asset";
        const string BlueFlameEnemy="Assets/Game/Features/Challenge/Data/Blue Flame Enemy.asset";
        const string KamikiEnemy="Assets/Game/Features/Challenge/Data/Kamiki Enemy.asset";

        [MenuItem("Gundam/Story/Rebuild Campaign Roster")]
        public static void BuildAll()
        {
            var unicorn=BuildUnicornBoss();
            BuildRoster(unicorn);
            AssetDatabase.SaveAssets();
            Debug.Log("[StoryCampaignRoster] Unicorn boss + roster rebuilt.");
        }

        static void EnsureFolder(string path)
        {
            if(AssetDatabase.IsValidFolder(path))return;
            EnsureFolder(Path.GetDirectoryName(path).Replace('\\','/'));
            AssetDatabase.CreateFolder(Path.GetDirectoryName(path).Replace('\\','/'),Path.GetFileName(path));
        }

        static T CopyAsset<T>(string source,string target) where T:Object
        {
            if(!AssetDatabase.LoadAssetAtPath<T>(target))AssetDatabase.CopyAsset(source,target);
            return AssetDatabase.LoadAssetAtPath<T>(target);
        }

        public static EnemyProfile BuildUnicornBoss()
        {
            EnsureFolder(BossRoot);
            var definition=CopyAsset<ChallengeBossDefinition>(FaBoss,BossRoot+"/Unicorn Story Boss.asset");
            var profile=CopyAsset<EnemyProfile>(FaEnemy,BossRoot+"/Unicorn Story Boss Enemy.asset");

            // Definition: Unicorn moveset on top of the Full Armor timing data.
            definition.bossId="UnicornStory";
            definition.displayName="UNICORN GUNDAM";
            definition.planetName="CITY";
            definition.maxHP=700;definition.maxArmor=170;definition.attack=92;
            definition.defense=74;definition.speed=136;definition.breakDamage=70;
            definition.policy=null;
            string[] names={"Beam Magnum & Vulcan","Beam Magnum Full Shot","Psycho-Frame Guard","NT-D AWAKENING BURST"};
            Color[] colors={new(.30f,.95f,1f),new(1f,.38f,.42f),new(.62f,.78f,1f),new(1f,.26f,.36f)};
            for(int i=0;i<definition.skills.Length&&i<names.Length;i++)
            {
                definition.skills[i].name=names[i];
                definition.skills[i].color=colors[i];
            }
            EditorUtility.SetDirty(definition);

            // Build the prefab: FA boss logic + playable Unicorn skinned mesh.
            var source=AssetDatabase.LoadAssetAtPath<GameObject>(FaPrefab);
            var root=(GameObject)PrefabUtility.InstantiatePrefab(source);
            PrefabUtility.UnpackPrefabInstance(root,PrefabUnpackMode.Completely,InteractionMode.AutomatedAction);
            root.name="Unicorn Story Boss";
            var oldVisual=root.transform.Find("FullArmorUnicorn Articulated Visual");
            if(oldVisual)Object.DestroyImmediate(oldVisual.gameObject);

            var visual=new GameObject("Unicorn Boss Visual").transform;
            visual.SetParent(root.transform,false);
            var fbx=AssetDatabase.LoadAssetAtPath<GameObject>(UnicornFbx);
            var model=(GameObject)PrefabUtility.InstantiatePrefab(fbx,visual);
            PrefabUtility.UnpackPrefabInstance(model,PrefabUnpackMode.Completely,InteractionMode.AutomatedAction);
            model.name="Unicorn_Base";
            var animator=model.GetComponent<Animator>();
            if(animator)Object.DestroyImmediate(animator); // ChallengeBossController drives the joints procedurally.
            foreach(var skinned in model.GetComponentsInChildren<SkinnedMeshRenderer>(true))skinned.updateWhenOffscreen=true;

            var rig=model.transform.Find("Unicorn_PrototypeRig");
            Transform Bone(string path)=>rig.Find(path);
            var chest=Bone("Root/Pelvis/Chest");
            var upperR=Bone("Root/Pelvis/Chest/UpperArm.R");
            var upperL=Bone("Root/Pelvis/Chest/UpperArm.L");
            var foreR=Bone("Root/Pelvis/Chest/UpperArm.R/Forearm.R");
            var foreL=Bone("Root/Pelvis/Chest/UpperArm.L/Forearm.L");
            var handR=Bone("Root/Pelvis/Chest/UpperArm.R/Forearm.R/Hand.R");
            var handL=Bone("Root/Pelvis/Chest/UpperArm.L/Forearm.L/Hand.L");
            var thighR=Bone("Root/Pelvis/Thigh.R");
            var thighL=Bone("Root/Pelvis/Thigh.L");
            var footR=Bone("Root/Pelvis/Thigh.R/Shin.R/Foot.R");
            var footL=Bone("Root/Pelvis/Thigh.L/Shin.L/Foot.L");
            var backpack=Bone("Root/Pelvis/Chest/Backpack");
            var muzzle=Bone("RifleMount/Unicorn_Donor_Rifle/Muzzle");
            var rack=Bone("Root/Pelvis/Chest/Backpack/Magnum_Rack_Upper");
            var vulcan=Bone("Root/Pelvis/Chest/Head/Vulcan_R");

            var boss=root.GetComponent<ChallengeBossController>();
            var so=new SerializedObject(boss);
            void Set(string field,Object value){var p=so.FindProperty(field);if(p!=null)p.objectReferenceValue=value;}
            Set("definition",definition);Set("profile",profile);Set("model",visual);
            Set("rightArm",upperR);Set("leftArm",upperL);Set("torso",chest);Set("rightLeg",thighR);Set("leftLeg",thighL);
            Set("rifleMuzzle",muzzle?muzzle:handR);Set("rightHand",handR);Set("leftHand",handL);
            Set("rightElbow",foreR);Set("leftElbow",foreL);Set("clashGrip",handR);
            Set("backpack",backpack);Set("rightFoot",footR);Set("leftFoot",footL);Set("weaponBone",null);
            var heavy=so.FindProperty("heavyMuzzles");heavy.arraySize=2;
            heavy.GetArrayElementAtIndex(0).objectReferenceValue=rack?rack:muzzle;
            heavy.GetArrayElementAtIndex(1).objectReferenceValue=vulcan?vulcan:muzzle;
            so.FindProperty("shieldNodes").arraySize=0;
            so.ApplyModifiedPropertiesWithoutUndo();

            var fighter=root.GetComponent<DemoFighter>();
            var fso=new SerializedObject(fighter);
            fso.FindProperty("displayName").stringValue="UNICORN GUNDAM";
            fso.FindProperty("visual").objectReferenceValue=visual;
            fso.FindProperty("rightArm").objectReferenceValue=upperR;
            fso.FindProperty("leftArm").objectReferenceValue=upperL;
            fso.FindProperty("torso").objectReferenceValue=chest;
            fso.FindProperty("muzzle").objectReferenceValue=muzzle?muzzle:handR;
            fso.FindProperty("height").floatValue=2.75f;
            fso.FindProperty("maxHealth").intValue=definition.maxHP;
            fso.FindProperty("maxArmor").intValue=definition.maxArmor;
            fso.FindProperty("attack").intValue=definition.attack;
            fso.FindProperty("defense").intValue=definition.defense;
            fso.FindProperty("speed").intValue=definition.speed;
            fso.FindProperty("breakDamage").intValue=definition.breakDamage;
            fso.ApplyModifiedPropertiesWithoutUndo();

            var brain=root.GetComponent<EnemyBrain>();
            if(brain)
            {
                var bso=new SerializedObject(brain);
                bso.FindProperty("profile").objectReferenceValue=profile;
                var animated=bso.FindProperty("animatedModel");
                if(animated!=null)animated.objectReferenceValue=visual;
                bso.ApplyModifiedPropertiesWithoutUndo();
            }

            var prefab=PrefabUtility.SaveAsPrefabAsset(root,BossRoot+"/Unicorn Story Boss.prefab");
            Object.DestroyImmediate(root);

            profile.prefab=prefab;
            var portrait=AssetDatabase.LoadAssetAtPath<Sprite>(UnicornPortrait);
            if(portrait)profile.portrait=portrait;
            profile.hp=definition.maxHP;profile.armor=definition.maxArmor;profile.attack=definition.attack;
            profile.defense=definition.defense;profile.speed=definition.speed;profile.breakDamage=definition.breakDamage;
            for(int i=0;i<profile.moves.Length&&i<names.Length;i++)profile.moves[i].label=names[i];
            EditorUtility.SetDirty(profile);
            return profile;
        }

        static StoryCombatStats Stats(int hp,int armor,int attack,int defense,int speed,int breakDamage)
            => new(){hp=hp,armor=armor,attack=attack,defense=defense,speed=speed,breakDamage=breakDamage};

        public static void BuildRoster(EnemyProfile unicornBoss)
        {
            EnsureFolder(Path.GetDirectoryName(RosterPath).Replace('\\','/'));
            var roster=AssetDatabase.LoadAssetAtPath<StoryCampaignRoster>(RosterPath);
            if(!roster)
            {
                roster=ScriptableObject.CreateInstance<StoryCampaignRoster>();
                AssetDatabase.CreateAsset(roster,RosterPath);
            }
            var justice=AssetDatabase.LoadAssetAtPath<EnemyProfile>(JusticeEnemy);
            var blueFlame=AssetDatabase.LoadAssetAtPath<EnemyProfile>(BlueFlameEnemy);
            var kamiki=AssetDatabase.LoadAssetAtPath<EnemyProfile>(KamikiEnemy);
            roster.maps=new[]
            {
                new StoryMapRoster
                {
                    mapIndex=0,escort=null,
                    boss=unicornBoss,bossName="UNICORN GUNDAM",bossScale=1.08f,
                    bossStats=Stats(700,170,92,74,136,70)
                },
                new StoryMapRoster
                {
                    mapIndex=1,escort=justice,escortName="JUSTICE GUNDAM",escortScale=.86f,
                    escortStats=Stats(250,80,84,68,138,45),
                    boss=blueFlame,bossName="BLUE FLAME",bossScale=1.08f,
                    bossStats=Stats(1050,220,104,84,146,90)
                },
                new StoryMapRoster
                {
                    mapIndex=2,escort=kamiki,escortName="KAMIKI BURNING",escortScale=.9f,
                    escortStats=Stats(285,90,90,72,142,52),
                    boss=kamiki,bossName="KAMIKI BURNING",bossScale=1.15f,
                    bossStats=Stats(1400,280,118,95,150,110)
                },
            };
            EditorUtility.SetDirty(roster);
        }
    }
}
#endif
