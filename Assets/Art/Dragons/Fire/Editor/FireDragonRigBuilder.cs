using System;
using System.Collections.Generic;
using System.IO;
using DragonIslandReborn.Contracts;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DragonIslandReborn.Art.FireDragon.Editor
{
    /// <summary>
    /// Deterministic Unity 6.3 LTS builder for FIRE-RIG-001 (v4 True Split-Jaw & Living Chibi Motion).
    /// Constructs true bone-skinned SkinnedMeshRenderer rigs with genuine split upper-head / hinged lower-jaw,
    /// plump chibi Adult & Baby proportions, socket-welded normalized multi-bone weights (sum == 1.0),
    /// biological asymmetric animation curves (non-puppet motion), AnimatorControllers, Prefabs & Preview Scene.
    /// </summary>
    public static class FireDragonRigBuilder
    {
        public const string RootDir = "Assets/Art/Dragons/Fire";
        public const string AdultPrefabPath = RootDir + "/Prefabs/FireDragonAdult.prefab";
        public const string BabyPrefabPath = RootDir + "/Prefabs/FireDragonBaby.prefab";
        public const string PreviewScenePath = RootDir + "/Scenes/FireDragonRigPreview.unity";

        const string ShaderPath = RootDir + "/Shaders/FireDragonRig2D.shader";

        sealed class BoneSet
        {
            public Transform RigRoot;
            public Transform Root;
            public Transform Pelvis;
            public Transform Chest;
            public Transform NeckBase;
            public Transform NeckUpper;
            public Transform Head;
            public Transform Jaw;
            public Transform MouthBack;

            public Transform WingUpperNear, WingForeNear, WingTipNear;
            public Transform WingUpperFar, WingForeFar, WingTipFar;

            public Transform Tail01, Tail02, Tail03, TailTip;

            public Transform ForeUpperNear, ForeLowerNear, ForeFootNear;
            public Transform ForeUpperFar, ForeLowerFar, ForeFootFar;

            public Transform HindUpperNear, HindLowerNear, HindFootNear;
            public Transform HindUpperFar, HindLowerFar, HindFootFar;

            public Transform MouthSocket;
            public Transform CenterSocket;
            public Transform ShadowSocket;
            public Transform OverheadSocket;

            public Transform[] AllBones;
            public Dictionary<Transform, int> IndexByTransform;

            public void FinalizeIndices()
            {
                AllBones = new[]
                {
                    Root, Pelvis, Chest, NeckBase, NeckUpper, Head, Jaw, MouthBack,
                    WingUpperNear, WingForeNear, WingTipNear,
                    WingUpperFar, WingForeFar, WingTipFar,
                    Tail01, Tail02, Tail03, TailTip,
                    ForeUpperNear, ForeLowerNear, ForeFootNear,
                    ForeUpperFar, ForeLowerFar, ForeFootFar,
                    HindUpperNear, HindLowerNear, HindFootNear,
                    HindUpperFar, HindLowerFar, HindFootFar
                };
                IndexByTransform = new Dictionary<Transform, int>(AllBones.Length);
                for (int i = 0; i < AllBones.Length; i++)
                    IndexByTransform[AllBones[i]] = i;
            }
        }

        struct PartSpec
        {
            public string Name;
            public string TextureFile;
            public Vector2 Center;
            public Vector2 Size;
            public int GridX;
            public int GridY;
            public int SortingOrder;
            public float ZOffset;
            public Transform[] InfluenceBones;
            public float Sigma;
            public bool RigidFirstBone;
        }

        [MenuItem("Dragon Island/Fire Rig/Open & Play Preview Scene")]
        public static void OpenAndPlayPreview()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(PreviewScenePath) == null)
                BuildAll();
            EditorSceneManager.OpenScene(PreviewScenePath);
            EditorApplication.EnterPlaymode();
        }

        [MenuItem("Dragon Island/Fire Rig/Build All Fire Dragon Rigs & Preview")]
        public static void BuildAll()
        {
            EnsureFolders();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { RootDir + "/Textures" }))
            {
                string texPath = AssetDatabase.GUIDToAssetPath(guid);
                if (texPath.EndsWith(".png", StringComparison.OrdinalIgnoreCase))
                    AssetDatabase.ImportAsset(texPath, ImportAssetOptions.ForceUpdate);
            }

            Shader shader = AssetDatabase.LoadAssetAtPath<Shader>(ShaderPath);
            if (shader == null)
                throw new InvalidOperationException($"Missing shader at {ShaderPath}");

            Texture2D softDiscTex = EnsureSoftRadialTexture(RootDir + "/Textures/Shared/SoftRadialDisc.png", false);
            Texture2D fireCoreTex = EnsureSoftRadialTexture(RootDir + "/Textures/Shared/FireChargeGlow.png", true);
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            Material shadowMat = CreateOrUpdateMaterial(RootDir + "/Materials/Shared/Mat_DragonShadow.mat", shader, softDiscTex, new Color(0.05f, 0.03f, 0.05f, 0.44f), 0f);
            Material smokeMat = CreateOrUpdateMaterial(RootDir + "/Materials/Shared/Mat_DragonSmoke.mat", shader, softDiscTex, new Color(0.92f, 0.87f, 0.82f, 0.85f), 0f);
            Material mouthGlowMat = CreateOrUpdateMaterial(RootDir + "/Materials/Shared/Mat_FireMouthGlow.mat", shader, fireCoreTex, new Color(1f, 0.86f, 0.35f, 0.90f), 1.15f);
            Texture2D fireballBoltTex = AssetDatabase.LoadAssetAtPath<Texture2D>(RootDir + "/Textures/Shared/FireballBolt.png") ?? fireCoreTex;
            Texture2D hungryBubbleTex = AssetDatabase.LoadAssetAtPath<Texture2D>(RootDir + "/Textures/Shared/HungryBubble.png") ?? softDiscTex;
            Material fireballBoltMat = CreateOrUpdateMaterial(RootDir + "/Materials/Shared/Mat_FireballBolt.mat", shader, fireballBoltTex, Color.white, 0.35f);
            Material hungryBubbleMat = CreateOrUpdateMaterial(RootDir + "/Materials/Shared/Mat_HungryBubble.mat", shader, hungryBubbleTex, Color.white, 0f);
            Mesh quadMesh = CreateOrUpdateQuadMesh(RootDir + "/Meshes/Shared/UnitQuad.asset");

            AnimatorController adultController = BuildAdultAnimatorController();
            AnimatorController babyController = BuildBabyAnimatorController();

            BuildAdultPrefab(shader, adultController, shadowMat, smokeMat, mouthGlowMat, hungryBubbleMat, quadMesh);
            BuildBabyPrefab(shader, babyController, shadowMat, smokeMat, hungryBubbleMat, quadMesh);
            BuildPreviewScene(fireballBoltMat, quadMesh);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("FIRE-RIG-001 BUILD PASS: Built v8 Visual Recovery Adult (9 states) & Baby (7 states) rigs, clips, controllers, prefabs and preview scene.");
        }

        public static void BuildAllBatch()
        {
            try
            {
                BuildAll();
                EditorApplication.Exit(0);
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
                EditorApplication.Exit(1);
            }
        }

        static void EnsureFolders()
        {
            string[] dirs =
            {
                RootDir + "/Materials/Adult",
                RootDir + "/Materials/Baby",
                RootDir + "/Materials/Shared",
                RootDir + "/Meshes/Adult",
                RootDir + "/Meshes/Baby",
                RootDir + "/Meshes/Shared",
                RootDir + "/Animations/Adult",
                RootDir + "/Animations/Baby",
                RootDir + "/Controllers",
                RootDir + "/Prefabs",
                RootDir + "/Scenes",
                RootDir + "/Textures/Shared",
            };
            foreach (string d in dirs)
                Directory.CreateDirectory(d);
        }

        static Texture2D EnsureSoftRadialTexture(string assetPath, bool warmFireCore)
        {
            const int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01(1f - Mathf.SmoothStep(0.15f, 1.0f, d));
                    a = a * a;
                    Color c;
                    if (warmFireCore)
                    {
                        float core = Mathf.Clamp01(1f - d * 1.45f);
                        c = Color.Lerp(new Color(1f, 0.42f, 0.06f, a), new Color(1f, 0.98f, 0.72f, Mathf.Clamp01(a * 1.4f)), core);
                    }
                    else
                    {
                        c = new Color(1f, 1f, 1f, a);
                    }
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();
            Directory.CreateDirectory(Path.GetDirectoryName(assetPath));
            File.WriteAllBytes(assetPath, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
            return AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
        }

        static Material CreateOrUpdateMaterial(string path, Shader shader, Texture2D tex, Color tint, float glow)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            else
            {
                mat.shader = shader;
            }
            mat.SetTexture("_MainTex", tex);
            mat.SetColor("_Color", tint);
            mat.SetColor("_GlowColor", new Color(1f, 0.74f, 0.22f, 1f));
            mat.SetFloat("_GlowIntensity", glow);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static Mesh CreateOrUpdateQuadMesh(string path)
        {
            Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh == null)
            {
                mesh = new Mesh { name = "UnitQuad" };
                AssetDatabase.CreateAsset(mesh, path);
            }
            mesh.Clear();
            mesh.vertices = new[]
            {
                new Vector3(-0.5f, -0.5f, 0f),
                new Vector3( 0.5f, -0.5f, 0f),
                new Vector3(-0.5f,  0.5f, 0f),
                new Vector3( 0.5f,  0.5f, 0f)
            };
            mesh.uv = new[]
            {
                new Vector2(0f, 0f),
                new Vector2(1f, 0f),
                new Vector2(0f, 1f),
                new Vector2(1f, 1f)
            };
            mesh.triangles = new[] { 0, 2, 1, 2, 3, 1 };
            mesh.RecalculateBounds();
            EditorUtility.SetDirty(mesh);
            return mesh;
        }

        // =========================================================================
        // ADULT PREFAB — v8 VISUAL RECOVERY (1:1 APPROVED PROPORTIONS, ZERO ASPECT DISTORTION)
        // =========================================================================
        static void BuildAdultPrefab(
            Shader shader,
            AnimatorController controller,
            Material shadowMat,
            Material smokeMat,
            Material mouthGlowMat,
            Material hungryBubbleMat,
            Mesh quadMesh)
        {
            var rootGo = new GameObject("FireDragonAdult");
            try
            {
                rootGo.transform.localScale = Vector3.one * FireDragonSpeciesContract.AdultDisplayScale;

                BoneSet b = CreateAdultBones(rootGo.transform);

                // v8 Visual Recovery — Gate 1 Locked Aspect-Pure Adult Fire Dragon Rig:
                // Size.x == 0f auto-computes exact texWidth/texHeight aspect ratio (Distort == 1.000 everywhere!).
                // Heroic stout chest, massive commanding head & horns, broad deep-membraned golden wings,
                // wide powerful 4-leg A-stance, compact upward-curling fierce flame tail, and Hungry expression overlay.
                var parts = new[]
                {
                    new PartSpec { Name = "WingFar",      TextureFile = "Adult_WingFar.png",      Center = new Vector2( 0.088f, 0.580f), Size = new Vector2(0f, 0.455f), GridX = 16, GridY = 12, SortingOrder = -50, ZOffset =  0.050f, InfluenceBones = new[] { b.Chest, b.WingUpperFar, b.WingForeFar, b.WingTipFar }, Sigma = 0.16f },
                    new PartSpec { Name = "HindLegFar",   TextureFile = "Adult_HindLegFar.png",   Center = new Vector2( 0.032f, 0.205f), Size = new Vector2(0f, 0.392f), GridX = 8,  GridY = 14, SortingOrder = -40, ZOffset =  0.040f, InfluenceBones = new[] { b.Pelvis, b.HindUpperFar, b.HindLowerFar, b.HindFootFar }, Sigma = 0.11f },
                    new PartSpec { Name = "ForeLegFar",   TextureFile = "Adult_ForeLegFar.png",   Center = new Vector2(-0.285f, 0.202f), Size = new Vector2(0f, 0.390f), GridX = 8,  GridY = 14, SortingOrder = -30, ZOffset =  0.030f, InfluenceBones = new[] { b.Chest, b.ForeUpperFar, b.ForeLowerFar, b.ForeFootFar }, Sigma = 0.11f },
                    new PartSpec { Name = "Tail",         TextureFile = "Adult_Tail.png",         Center = new Vector2( 0.282f, 0.355f), Size = new Vector2(0f, 0.382f), GridX = 18, GridY = 10, SortingOrder = -20, ZOffset =  0.020f, InfluenceBones = new[] { b.Pelvis, b.Tail01, b.Tail02, b.Tail03, b.TailTip }, Sigma = 0.14f },
                    new PartSpec { Name = "Torso",        TextureFile = "Adult_Torso.png",        Center = new Vector2(-0.095f, 0.432f), Size = new Vector2(0f, 0.548f), GridX = 14, GridY = 18, SortingOrder = -10, ZOffset =  0.010f, InfluenceBones = new[] { b.Pelvis, b.Chest, b.NeckBase, b.NeckUpper, b.Head }, Sigma = 0.16f },
                    new PartSpec { Name = "WingNear",     TextureFile = "Adult_WingNear.png",     Center = new Vector2( 0.212f, 0.546f), Size = new Vector2(0f, 0.512f), GridX = 16, GridY = 12, SortingOrder =   5, ZOffset = -0.005f, InfluenceBones = new[] { b.Chest, b.WingUpperNear, b.WingForeNear, b.WingTipNear }, Sigma = 0.16f },
                    new PartSpec { Name = "HindLegNear",  TextureFile = "Adult_HindLegNear.png",  Center = new Vector2( 0.145f, 0.218f), Size = new Vector2(0f, 0.440f), GridX = 8,  GridY = 14, SortingOrder =  12, ZOffset = -0.012f, InfluenceBones = new[] { b.Pelvis, b.HindUpperNear, b.HindLowerNear, b.HindFootNear }, Sigma = 0.12f },
                    new PartSpec { Name = "ForeLegNear",  TextureFile = "Adult_ForeLegNear.png",  Center = new Vector2(-0.152f, 0.208f), Size = new Vector2(0f, 0.420f), GridX = 8,  GridY = 14, SortingOrder =  16, ZOffset = -0.016f, InfluenceBones = new[] { b.Chest, b.ForeUpperNear, b.ForeLowerNear, b.ForeFootNear }, Sigma = 0.11f },
                    new PartSpec { Name = "MouthBack",    TextureFile = "Adult_MouthBack.png",    Center = new Vector2(-0.285f, 0.610f), Size = new Vector2(0f, 0.175f), GridX = 4,  GridY = 4,  SortingOrder =  22, ZOffset = -0.022f, InfluenceBones = new[] { b.MouthBack }, RigidFirstBone = true },
                    new PartSpec { Name = "JawLower",     TextureFile = "Adult_JawLower.png",     Center = new Vector2(-0.295f, 0.608f), Size = new Vector2(0f, 0.168f), GridX = 6,  GridY = 4,  SortingOrder =  26, ZOffset = -0.026f, InfluenceBones = new[] { b.Jaw }, RigidFirstBone = true },
                    new PartSpec { Name = "HeadUpper",    TextureFile = "Adult_HeadUpper.png",    Center = new Vector2(-0.172f, 0.732f), Size = new Vector2(0f, 0.495f), GridX = 4,  GridY = 4,  SortingOrder =  30, ZOffset = -0.030f, InfluenceBones = new[] { b.Head }, RigidFirstBone = true },
                    new PartSpec { Name = "HeadClosed",   TextureFile = "Adult_HeadClosed.png",   Center = new Vector2(-0.172f, 0.732f), Size = new Vector2(0f, 0.495f), GridX = 4,  GridY = 4,  SortingOrder =  31, ZOffset = -0.031f, InfluenceBones = new[] { b.Head }, RigidFirstBone = true },
                    new PartSpec { Name = "EyelidHalf",   TextureFile = "Adult_EyelidHalf.png",   Center = new Vector2(-0.172f, 0.732f), Size = new Vector2(0f, 0.495f), GridX = 2,  GridY = 2,  SortingOrder =  34, ZOffset = -0.034f, InfluenceBones = new[] { b.Head }, RigidFirstBone = true },
                    new PartSpec { Name = "EyelidHungry", TextureFile = "Adult_EyelidHungry.png", Center = new Vector2(-0.172f, 0.732f), Size = new Vector2(0f, 0.495f), GridX = 2,  GridY = 2,  SortingOrder =  35, ZOffset = -0.035f, InfluenceBones = new[] { b.Head }, RigidFirstBone = true },
                    new PartSpec { Name = "EyelidClosed", TextureFile = "Adult_EyelidClosed.png", Center = new Vector2(-0.172f, 0.732f), Size = new Vector2(0f, 0.495f), GridX = 2,  GridY = 2,  SortingOrder =  36, ZOffset = -0.036f, InfluenceBones = new[] { b.Head }, RigidFirstBone = true },
                };

                b.MouthBack.localScale = Vector3.zero;

                var bodyRenderers = new List<Renderer>();
                Renderer headClosed = null, headUpper = null, jawLower = null, mouthBack = null, eyeHalf = null, eyeClosed = null, eyeHungry = null;

                var meshesContainer = new GameObject("SkinnedParts").transform;
                meshesContainer.SetParent(b.RigRoot, false);

                foreach (PartSpec spec in parts)
                {
                    Renderer r = CreateSkinnedPart(
                        meshesContainer, b, spec,
                        RootDir + "/Textures/Adult/" + spec.TextureFile,
                        RootDir + "/Materials/Adult/Mat_Adult_" + spec.Name + ".mat",
                        RootDir + "/Meshes/Adult/Mesh_Adult_" + spec.Name + ".asset",
                        shader);
                    bodyRenderers.Add(r);
                    if (spec.Name == "HeadClosed") { headClosed = r; r.enabled = true; }
                    if (spec.Name == "HeadUpper") { headUpper = r; r.enabled = false; }
                    if (spec.Name == "JawLower") { jawLower = r; r.enabled = false; }
                    if (spec.Name == "MouthBack") { mouthBack = r; r.enabled = false; }
                    if (spec.Name == "EyelidHalf") { eyeHalf = r; r.enabled = false; }
                    if (spec.Name == "EyelidHungry") { eyeHungry = r; r.enabled = false; }
                    if (spec.Name == "EyelidClosed") { eyeClosed = r; r.enabled = false; }
                }

                Renderer shadowRenderer = CreateAuxQuad("GroundShadow", b.ShadowSocket, Vector3.zero, new Vector3(0.96f, 0.22f, 1f), shadowMat, quadMesh, -60, 0.06f);
                Renderer mouthGlow = CreateAuxQuad("MouthChargeGlow", b.MouthSocket, Vector3.zero, new Vector3(0.28f, 0.28f, 1f), mouthGlowMat, quadMesh, 28, -0.028f);
                mouthGlow.enabled = false;
                Renderer hungryBubble = CreateAuxQuad("HungryBubble", b.OverheadSocket, new Vector3(0.02f, 0.12f, 0f), new Vector3(0.28f, 0.28f, 1f), hungryBubbleMat, quadMesh, 45, -0.040f);
                hungryBubble.enabled = false;

                Transform[] smokePuffs = CreateSmokePuffs(b.CenterSocket, smokeMat, quadMesh, 50);

                var animator = rootGo.AddComponent<Animator>();
                animator.runtimeAnimatorController = controller;
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

                var presenter = rootGo.AddComponent<FireDragonRigPresenter>();
                presenter.ConfigureRigReferences(
                    DragonVisualStage.Adult,
                    animator,
                    b.RigRoot,
                    b.Head,
                    b.Jaw,
                    b.Tail01,
                    b.MouthSocket,
                    b.CenterSocket,
                    b.ShadowSocket,
                    b.OverheadSocket,
                    headClosed,
                    headUpper,
                    jawLower,
                    mouthBack,
                    eyeHalf,
                    eyeClosed,
                    eyeHungry,
                    hungryBubble,
                    mouthGlow,
                    shadowRenderer,
                    bodyRenderers.ToArray(),
                    smokePuffs);

                PrefabUtility.SaveAsPrefabAsset(rootGo, AdultPrefabPath);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(rootGo);
            }
        }

        static BoneSet CreateAdultBones(Transform prefabRoot)
        {
            var b = new BoneSet();
            b.RigRoot = CreateChild(prefabRoot, "RigRoot", Vector3.zero);
            b.Root = CreateChild(b.RigRoot, "Root", Vector3.zero);

            b.Pelvis = CreateWorldBone(b.Root, "Pelvis", new Vector3(0.060f, 0.300f, 0f));
            b.Chest = CreateWorldBone(b.Pelvis, "Chest", new Vector3(-0.110f, 0.430f, 0f));
            b.NeckBase = CreateWorldBone(b.Chest, "NeckBase", new Vector3(-0.145f, 0.520f, 0f));
            b.NeckUpper = CreateWorldBone(b.NeckBase, "NeckUpper", new Vector3(-0.145f, 0.585f, 0f));
            b.Head = CreateWorldBone(b.NeckUpper, "Head", new Vector3(-0.145f, 0.625f, 0f));
            b.Jaw = CreateWorldBone(b.Head, "Jaw", new Vector3(-0.195f, 0.625f, 0f));
            b.MouthBack = CreateWorldBone(b.Head, "MouthBack", new Vector3(-0.285f, 0.605f, 0f));

            b.WingUpperNear = CreateWorldBone(b.Chest, "WingUpper_Near", new Vector3(0.015f, 0.445f, 0f));
            b.WingForeNear = CreateWorldBone(b.WingUpperNear, "WingFore_Near", new Vector3(0.075f, 0.625f, 0f));
            b.WingTipNear = CreateWorldBone(b.WingForeNear, "WingTip_Near", new Vector3(0.415f, 0.725f, 0f));

            b.WingUpperFar = CreateWorldBone(b.Chest, "WingUpper_Far", new Vector3(-0.035f, 0.485f, 0f));
            b.WingForeFar = CreateWorldBone(b.WingUpperFar, "WingFore_Far", new Vector3(0.015f, 0.650f, 0f));
            b.WingTipFar = CreateWorldBone(b.WingForeFar, "WingTip_Far", new Vector3(0.285f, 0.740f, 0f));

            b.Tail01 = CreateWorldBone(b.Pelvis, "Tail01", new Vector3(0.145f, 0.285f, 0f));
            b.Tail02 = CreateWorldBone(b.Tail01, "Tail02", new Vector3(0.265f, 0.245f, 0f));
            b.Tail03 = CreateWorldBone(b.Tail02, "Tail03", new Vector3(0.380f, 0.315f, 0f));
            b.TailTip = CreateWorldBone(b.Tail03, "TailTip", new Vector3(0.465f, 0.470f, 0f));

            b.ForeUpperNear = CreateWorldBone(b.Chest, "ForeUpper_Near", new Vector3(-0.145f, 0.335f, 0f));
            b.ForeLowerNear = CreateWorldBone(b.ForeUpperNear, "ForeLower_Near", new Vector3(-0.155f, 0.175f, 0f));
            b.ForeFootNear = CreateWorldBone(b.ForeLowerNear, "ForeFoot_Near", new Vector3(-0.180f, 0.035f, 0f));

            b.ForeUpperFar = CreateWorldBone(b.Chest, "ForeUpper_Far", new Vector3(-0.278f, 0.325f, 0f));
            b.ForeLowerFar = CreateWorldBone(b.ForeUpperFar, "ForeLower_Far", new Vector3(-0.288f, 0.170f, 0f));
            b.ForeFootFar = CreateWorldBone(b.ForeLowerFar, "ForeFoot_Far", new Vector3(-0.310f, 0.038f, 0f));

            b.HindUpperNear = CreateWorldBone(b.Pelvis, "HindUpper_Near", new Vector3(0.145f, 0.330f, 0f));
            b.HindLowerNear = CreateWorldBone(b.HindUpperNear, "HindLower_Near", new Vector3(0.155f, 0.155f, 0f));
            b.HindFootNear = CreateWorldBone(b.HindLowerNear, "HindFoot_Near", new Vector3(0.120f, 0.035f, 0f));

            b.HindUpperFar = CreateWorldBone(b.Pelvis, "HindUpper_Far", new Vector3(0.035f, 0.320f, 0f));
            b.HindLowerFar = CreateWorldBone(b.HindUpperFar, "HindLower_Far", new Vector3(0.042f, 0.155f, 0f));
            b.HindFootFar = CreateWorldBone(b.HindLowerFar, "HindFoot_Far", new Vector3(0.010f, 0.038f, 0f));

            b.MouthSocket = CreateWorldBone(b.Head, "MouthSocket", new Vector3(-0.385f, 0.595f, 0f));
            b.CenterSocket = CreateWorldBone(b.Chest, "CenterSocket", new Vector3(-0.030f, 0.440f, 0f));
            b.ShadowSocket = CreateWorldBone(b.RigRoot, "ShadowSocket", new Vector3(-0.040f, 0.010f, 0f));
            b.OverheadSocket = CreateWorldBone(b.RigRoot, "OverheadSocket", new Vector3(-0.080f, 1.120f, 0f));

            b.FinalizeIndices();
            return b;
        }

        // =========================================================================
        // BABY PREFAB — v8 VISUAL RECOVERY (PLUMP ROUND CHUBBY APPROVED DESIGN)
        // =========================================================================
        static void BuildBabyPrefab(
            Shader shader,
            AnimatorController controller,
            Material shadowMat,
            Material smokeMat,
            Material hungryBubbleMat,
            Mesh quadMesh)
        {
            var rootGo = new GameObject("FireDragonBaby");
            try
            {
                rootGo.transform.localScale = Vector3.one * FireDragonSpeciesContract.BabyDisplayScale;

                BoneSet b = CreateBabyBones(rootGo.transform);

                // v8 Visual Recovery — Gate 1 Locked Aspect-Pure Baby Fire Dragon Rig:
                // Big adorable round forward head, plump chubby belly with upper-flank golden swirl,
                // pristine plump vertical forelegs (ZERO StraightenBabyForeLeg artifact), mid-back wings, outward lush flame tail!
                var parts = new[]
                {
                    new PartSpec { Name = "WingFar",      TextureFile = "Baby_WingFar.png",      Center = new Vector2( 0.098f, 0.445f), Size = new Vector2(0f, 0.185f), GridX = 14, GridY = 8,  SortingOrder = -50, ZOffset =  0.050f, InfluenceBones = new[] { b.Chest, b.WingUpperFar, b.WingForeFar, b.WingTipFar }, Sigma = 0.14f },
                    new PartSpec { Name = "HindLegFar",   TextureFile = "Baby_HindLegFar.png",   Center = new Vector2(-0.025f, 0.132f), Size = new Vector2(0f, 0.245f), GridX = 8,  GridY = 12, SortingOrder = -40, ZOffset =  0.040f, InfluenceBones = new[] { b.Pelvis, b.HindUpperFar, b.HindLowerFar, b.HindFootFar }, Sigma = 0.10f },
                    new PartSpec { Name = "ForeLegFar",   TextureFile = "Baby_ForeLegFar.png",   Center = new Vector2(-0.195f, 0.135f), Size = new Vector2(0f, 0.242f), GridX = 8,  GridY = 12, SortingOrder = -30, ZOffset =  0.030f, InfluenceBones = new[] { b.Chest, b.ForeUpperFar, b.ForeLowerFar, b.ForeFootFar }, Sigma = 0.10f },
                    new PartSpec { Name = "Tail",         TextureFile = "Baby_Tail.png",         Center = new Vector2( 0.205f, 0.285f), Size = new Vector2(0f, 0.298f), GridX = 16, GridY = 10, SortingOrder = -20, ZOffset =  0.020f, InfluenceBones = new[] { b.Pelvis, b.Tail01, b.Tail02, b.Tail03, b.TailTip }, Sigma = 0.12f },
                    new PartSpec { Name = "Torso",        TextureFile = "Baby_Torso.png",        Center = new Vector2(-0.088f, 0.360f), Size = new Vector2(0f, 0.480f), GridX = 12, GridY = 16, SortingOrder = -10, ZOffset =  0.010f, InfluenceBones = new[] { b.Pelvis, b.Chest, b.NeckBase, b.NeckUpper, b.Head }, Sigma = 0.15f },
                    new PartSpec { Name = "WingNear",     TextureFile = "Baby_WingNear.png",     Center = new Vector2( 0.138f, 0.432f), Size = new Vector2(0f, 0.220f), GridX = 14, GridY = 8,  SortingOrder =   5, ZOffset = -0.005f, InfluenceBones = new[] { b.Chest, b.WingUpperNear, b.WingForeNear, b.WingTipNear }, Sigma = 0.14f },
                    new PartSpec { Name = "HindLegNear",  TextureFile = "Baby_HindLegNear.png",  Center = new Vector2( 0.062f, 0.142f), Size = new Vector2(0f, 0.282f), GridX = 8,  GridY = 12, SortingOrder =  12, ZOffset = -0.012f, InfluenceBones = new[] { b.Pelvis, b.HindUpperNear, b.HindLowerNear, b.HindFootNear }, Sigma = 0.10f },
                    new PartSpec { Name = "ForeLegNear",  TextureFile = "Baby_ForeLegNear.png",  Center = new Vector2(-0.110f, 0.142f), Size = new Vector2(0f, 0.275f), GridX = 8,  GridY = 12, SortingOrder =  16, ZOffset = -0.016f, InfluenceBones = new[] { b.Chest, b.ForeUpperNear, b.ForeLowerNear, b.ForeFootNear }, Sigma = 0.10f },
                    new PartSpec { Name = "MouthBack",    TextureFile = "Baby_MouthBack.png",    Center = new Vector2(-0.245f, 0.578f), Size = new Vector2(0f, 0.135f), GridX = 4,  GridY = 4,  SortingOrder =  22, ZOffset = -0.022f, InfluenceBones = new[] { b.MouthBack }, RigidFirstBone = true },
                    new PartSpec { Name = "JawLower",     TextureFile = "Baby_JawOpen.png",      Center = new Vector2(-0.248f, 0.568f), Size = new Vector2(0f, 0.145f), GridX = 6,  GridY = 4,  SortingOrder =  26, ZOffset = -0.026f, InfluenceBones = new[] { b.Jaw }, RigidFirstBone = true },
                    new PartSpec { Name = "Head",         TextureFile = "Baby_Head.png",         Center = new Vector2(-0.168f, 0.702f), Size = new Vector2(0f, 0.532f), GridX = 4,  GridY = 4,  SortingOrder =  30, ZOffset = -0.030f, InfluenceBones = new[] { b.Head }, RigidFirstBone = true },
                    new PartSpec { Name = "HeadClosed",   TextureFile = "Baby_HeadClosed.png",   Center = new Vector2(-0.168f, 0.702f), Size = new Vector2(0f, 0.532f), GridX = 4,  GridY = 4,  SortingOrder =  31, ZOffset = -0.031f, InfluenceBones = new[] { b.Head }, RigidFirstBone = true },
                    new PartSpec { Name = "EyelidHalf",   TextureFile = "Baby_EyelidHalf.png",   Center = new Vector2(-0.168f, 0.702f), Size = new Vector2(0f, 0.532f), GridX = 2,  GridY = 2,  SortingOrder =  34, ZOffset = -0.034f, InfluenceBones = new[] { b.Head }, RigidFirstBone = true },
                    new PartSpec { Name = "EyelidHungry", TextureFile = "Baby_EyelidHungry.png", Center = new Vector2(-0.168f, 0.702f), Size = new Vector2(0f, 0.532f), GridX = 2,  GridY = 2,  SortingOrder =  35, ZOffset = -0.035f, InfluenceBones = new[] { b.Head }, RigidFirstBone = true },
                    new PartSpec { Name = "EyelidClosed", TextureFile = "Baby_EyelidClosed.png", Center = new Vector2(-0.168f, 0.702f), Size = new Vector2(0f, 0.532f), GridX = 2,  GridY = 2,  SortingOrder =  36, ZOffset = -0.036f, InfluenceBones = new[] { b.Head }, RigidFirstBone = true },
                };

                b.MouthBack.localScale = Vector3.zero;

                var bodyRenderers = new List<Renderer>();
                Renderer headClosed = null, headUpper = null, jawLower = null, mouthBack = null, eyeHalf = null, eyeClosed = null, eyeHungry = null;

                var meshesContainer = new GameObject("SkinnedParts").transform;
                meshesContainer.SetParent(b.RigRoot, false);

                foreach (PartSpec spec in parts)
                {
                    Renderer r = CreateSkinnedPart(
                        meshesContainer, b, spec,
                        RootDir + "/Textures/Baby/" + spec.TextureFile,
                        RootDir + "/Materials/Baby/Mat_Baby_" + spec.Name + ".mat",
                        RootDir + "/Meshes/Baby/Mesh_Baby_" + spec.Name + ".asset",
                        shader);
                    bodyRenderers.Add(r);
                    if (spec.Name == "HeadClosed") { headClosed = r; r.enabled = true; }
                    if (spec.Name == "Head") { headUpper = r; r.enabled = false; }
                    if (spec.Name == "JawLower") { jawLower = r; r.enabled = false; }
                    if (spec.Name == "MouthBack") { mouthBack = r; r.enabled = false; }
                    if (spec.Name == "EyelidHalf") { eyeHalf = r; r.enabled = false; }
                    if (spec.Name == "EyelidHungry") { eyeHungry = r; r.enabled = false; }
                    if (spec.Name == "EyelidClosed") { eyeClosed = r; r.enabled = false; }
                }

                Renderer shadowRenderer = CreateAuxQuad("GroundShadow", b.ShadowSocket, Vector3.zero, new Vector3(0.76f, 0.19f, 1f), shadowMat, quadMesh, -60, 0.06f);
                Renderer hungryBubble = CreateAuxQuad("HungryBubble", b.OverheadSocket, new Vector3(0.02f, 0.12f, 0f), new Vector3(0.28f, 0.28f, 1f), hungryBubbleMat, quadMesh, 45, -0.040f);
                hungryBubble.enabled = false;

                var animator = rootGo.AddComponent<Animator>();
                animator.runtimeAnimatorController = controller;
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

                var presenter = rootGo.AddComponent<FireDragonRigPresenter>();
                presenter.ConfigureRigReferences(
                    DragonVisualStage.Baby,
                    animator,
                    b.RigRoot,
                    b.Head,
                    b.Jaw,
                    b.Tail01,
                    b.MouthSocket,
                    b.CenterSocket,
                    b.ShadowSocket,
                    b.OverheadSocket,
                    headClosed,
                    headUpper,
                    jawLower,
                    mouthBack,
                    eyeHalf,
                    eyeClosed,
                    eyeHungry,
                    hungryBubble,
                    null,
                    shadowRenderer,
                    bodyRenderers.ToArray(),
                    Array.Empty<Transform>());

                PrefabUtility.SaveAsPrefabAsset(rootGo, BabyPrefabPath);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(rootGo);
            }
        }

        static BoneSet CreateBabyBones(Transform prefabRoot)
        {
            var b = new BoneSet();
            b.RigRoot = CreateChild(prefabRoot, "RigRoot", Vector3.zero);
            b.Root = CreateChild(b.RigRoot, "Root", Vector3.zero);

            b.Pelvis = CreateWorldBone(b.Root, "Pelvis", new Vector3(0.025f, 0.255f, 0f));
            b.Chest = CreateWorldBone(b.Pelvis, "Chest", new Vector3(-0.095f, 0.365f, 0f));
            b.NeckBase = CreateWorldBone(b.Chest, "NeckBase", new Vector3(-0.105f, 0.455f, 0f));
            b.NeckUpper = CreateWorldBone(b.NeckBase, "NeckUpper", new Vector3(-0.115f, 0.515f, 0f));
            b.Head = CreateWorldBone(b.NeckUpper, "Head", new Vector3(-0.120f, 0.555f, 0f));
            b.Jaw = CreateWorldBone(b.Head, "Jaw", new Vector3(-0.150f, 0.595f, 0f));
            b.MouthBack = CreateWorldBone(b.Head, "MouthBack", new Vector3(-0.245f, 0.578f, 0f));

            b.WingUpperNear = CreateWorldBone(b.Chest, "WingUpper_Near", new Vector3(0.005f, 0.385f, 0f));
            b.WingForeNear = CreateWorldBone(b.WingUpperNear, "WingFore_Near", new Vector3(0.105f, 0.475f, 0f));
            b.WingTipNear = CreateWorldBone(b.WingForeNear, "WingTip_Near", new Vector3(0.305f, 0.495f, 0f));

            b.WingUpperFar = CreateWorldBone(b.Chest, "WingUpper_Far", new Vector3(-0.025f, 0.405f, 0f));
            b.WingForeFar = CreateWorldBone(b.WingUpperFar, "WingFore_Far", new Vector3(0.070f, 0.490f, 0f));
            b.WingTipFar = CreateWorldBone(b.WingForeFar, "WingTip_Far", new Vector3(0.245f, 0.505f, 0f));

            b.Tail01 = CreateWorldBone(b.Pelvis, "Tail01", new Vector3(0.095f, 0.240f, 0f));
            b.Tail02 = CreateWorldBone(b.Tail01, "Tail02", new Vector3(0.215f, 0.205f, 0f));
            b.Tail03 = CreateWorldBone(b.Tail02, "Tail03", new Vector3(0.325f, 0.265f, 0f));
            b.TailTip = CreateWorldBone(b.Tail03, "TailTip", new Vector3(0.410f, 0.385f, 0f));

            b.ForeUpperNear = CreateWorldBone(b.Chest, "ForeUpper_Near", new Vector3(-0.108f, 0.235f, 0f));
            b.ForeLowerNear = CreateWorldBone(b.ForeUpperNear, "ForeLower_Near", new Vector3(-0.115f, 0.125f, 0f));
            b.ForeFootNear = CreateWorldBone(b.ForeLowerNear, "ForeFoot_Near", new Vector3(-0.135f, 0.030f, 0f));

            b.ForeUpperFar = CreateWorldBone(b.Chest, "ForeUpper_Far", new Vector3(-0.192f, 0.230f, 0f));
            b.ForeLowerFar = CreateWorldBone(b.ForeUpperFar, "ForeLower_Far", new Vector3(-0.200f, 0.122f, 0f));
            b.ForeFootFar = CreateWorldBone(b.ForeLowerFar, "ForeFoot_Far", new Vector3(-0.218f, 0.032f, 0f));

            b.HindUpperNear = CreateWorldBone(b.Pelvis, "HindUpper_Near", new Vector3(0.065f, 0.245f, 0f));
            b.HindLowerNear = CreateWorldBone(b.HindUpperNear, "HindLower_Near", new Vector3(0.065f, 0.125f, 0f));
            b.HindFootNear = CreateWorldBone(b.HindLowerNear, "HindFoot_Near", new Vector3(0.042f, 0.030f, 0f));

            b.HindUpperFar = CreateWorldBone(b.Pelvis, "HindUpper_Far", new Vector3(-0.025f, 0.240f, 0f));
            b.HindLowerFar = CreateWorldBone(b.HindUpperFar, "HindLower_Far", new Vector3(-0.025f, 0.122f, 0f));
            b.HindFootFar = CreateWorldBone(b.HindLowerFar, "HindFoot_Far", new Vector3(-0.048f, 0.032f, 0f));

            b.MouthSocket = CreateWorldBone(b.Head, "MouthSocket", new Vector3(-0.365f, 0.620f, 0f));
            b.CenterSocket = CreateWorldBone(b.Chest, "CenterSocket", new Vector3(-0.060f, 0.380f, 0f));
            b.ShadowSocket = CreateWorldBone(b.RigRoot, "ShadowSocket", new Vector3(-0.050f, 0.010f, 0f));
            b.OverheadSocket = CreateWorldBone(b.RigRoot, "OverheadSocket", new Vector3(-0.100f, 1.060f, 0f));

            b.FinalizeIndices();
            return b;
        }

        // =========================================================================
        // SKINNED MESH & NORMALIZED WEIGHT GENERATION (ASPECT-LOCKED: ZERO DISTORTION!)
        // =========================================================================
        static SkinnedMeshRenderer CreateSkinnedPart(
            Transform container,
            BoneSet bones,
            PartSpec spec,
            string texturePath,
            string materialPath,
            string meshPath,
            Shader shader)
        {
            Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
            if (tex == null)
                throw new InvalidOperationException($"Missing Fire Dragon part texture: {texturePath}");

            // Enforce exact 1:1 texture aspect ratio whenever Size.x <= 0 -> mathematically 0% stretch/squash!
            if (spec.Size.x <= 0f && tex.height > 0)
                spec.Size.x = spec.Size.y * ((float)tex.width / tex.height);

            Material mat = CreateOrUpdateMaterial(materialPath, shader, tex, Color.white, 0f);

            var partGo = new GameObject(spec.Name);
            partGo.transform.SetParent(container, false);
            partGo.transform.localPosition = Vector3.zero;
            partGo.transform.localRotation = Quaternion.identity;
            partGo.transform.localScale = Vector3.one;

            Mesh mesh = BuildSkinnedGridMesh(meshPath, spec, bones, partGo.transform);

            var smr = partGo.AddComponent<SkinnedMeshRenderer>();
            smr.sharedMesh = mesh;
            smr.sharedMaterial = mat;
            smr.bones = bones.AllBones;
            smr.rootBone = bones.Root;
            smr.sortingOrder = spec.SortingOrder;
            smr.updateWhenOffscreen = true;
            smr.quality = SkinQuality.Bone4;
            return smr;
        }

        static Mesh BuildSkinnedGridMesh(string meshPath, PartSpec spec, BoneSet bones, Transform meshTransform)
        {
            Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
            if (mesh == null)
            {
                mesh = new Mesh { name = Path.GetFileNameWithoutExtension(meshPath) };
                AssetDatabase.CreateAsset(mesh, meshPath);
            }
            mesh.Clear();

            int gx = Mathf.Max(1, spec.GridX);
            int gy = Mathf.Max(1, spec.GridY);
            int vxCount = gx + 1;
            int vyCount = gy + 1;
            int totalVerts = vxCount * vyCount;

            var vertices = new Vector3[totalVerts];
            var uvs = new Vector2[totalVerts];
            var weights = new BoneWeight[totalVerts];

            float minX = spec.Center.x - spec.Size.x * 0.5f;
            float minY = spec.Center.y - spec.Size.y * 0.5f;

            int infCount = spec.InfluenceBones.Length;
            var infPos = new Vector2[infCount];
            var infIdx = new int[infCount];
            for (int k = 0; k < infCount; k++)
            {
                Vector3 lp = bones.RigRoot.InverseTransformPoint(spec.InfluenceBones[k].position);
                infPos[k] = new Vector2(lp.x, lp.y);
                infIdx[k] = bones.IndexByTransform[spec.InfluenceBones[k]];
            }

            float invTwoSigmaSq = 1f / (2f * Mathf.Max(0.02f, spec.Sigma) * Mathf.Max(0.02f, spec.Sigma));

            for (int iy = 0; iy <= gy; iy++)
            {
                float v = (float)iy / gy;
                float py = minY + v * spec.Size.y;
                for (int ix = 0; ix <= gx; ix++)
                {
                    float u = (float)ix / gx;
                    float px = minX + u * spec.Size.x;
                    int idx = iy * vxCount + ix;

                    vertices[idx] = new Vector3(px, py, spec.ZOffset);
                    uvs[idx] = new Vector2(u, v);

                    if (spec.RigidFirstBone || infCount == 1)
                        weights[idx] = new BoneWeight { boneIndex0 = infIdx[0], weight0 = 1f };
                    else
                        weights[idx] = ComputeSmoothBoneWeight(new Vector2(px, py), infPos, infIdx, invTwoSigmaSq);
                }
            }

            var tris = new int[gx * gy * 6];
            int t = 0;
            for (int iy = 0; iy < gy; iy++)
            {
                for (int ix = 0; ix < gx; ix++)
                {
                    int bl = iy * vxCount + ix;
                    int br = bl + 1;
                    int tl = bl + vxCount;
                    int tr = tl + 1;
                    tris[t++] = bl; tris[t++] = tl; tris[t++] = br;
                    tris[t++] = tl; tris[t++] = tr; tris[t++] = br;
                }
            }

            var bindposes = new Matrix4x4[bones.AllBones.Length];
            Matrix4x4 meshLocalToWorld = meshTransform.localToWorldMatrix;
            for (int i = 0; i < bones.AllBones.Length; i++)
                bindposes[i] = bones.AllBones[i].worldToLocalMatrix * meshLocalToWorld;

            mesh.vertices = vertices;
            mesh.uv = uvs;
            mesh.triangles = tris;
            mesh.boneWeights = weights;
            mesh.bindposes = bindposes;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            EditorUtility.SetDirty(mesh);
            return mesh;
        }

        /// <summary>
        /// Anatomical chain skinning implementing dragon-skeletal-animation.md §2.3:
        /// Smooth 100/0 -> 75/25 -> 50/50 -> 25/75 -> 0/100 weight gradient strictly along consecutive
        /// bone segments so root sockets (shoulder->Chest, hip->Pelvis, neckTop->Head, wingRoot->Chest)
        /// stay 100% locked to their parent without bleeding into distant bones or detaching at joints!
        /// </summary>
        static BoneWeight ComputeSmoothBoneWeight(Vector2 p, Vector2[] bonePos, int[] boneIdx, float invTwoSigmaSq)
        {
            int n = bonePos.Length;
            if (n <= 1)
                return new BoneWeight { boneIndex0 = boneIdx[0], weight0 = 1f };

            // Project vertex p onto piecewise bone chain B[0] -> B[1] -> ... -> B[n-1]
            int bestSeg = 0;
            float bestU = 0f;
            float bestDistSq = float.MaxValue;

            for (int i = 0; i < n - 1; i++)
            {
                Vector2 a = bonePos[i];
                Vector2 b = bonePos[i + 1];
                Vector2 ab = b - a;
                float lenSq = ab.sqrMagnitude;
                float u = lenSq > 1e-6f ? Mathf.Clamp01(Vector2.Dot(p - a, ab) / lenSq) : 0f;
                Vector2 closest = a + ab * u;
                float dSq = (p - closest).sqrMagnitude;
                if (dSq < bestDistSq)
                {
                    bestDistSq = dSq;
                    bestSeg = i;
                    bestU = u;
                }
            }

            // Continuous chain parameter s in [0 .. n-1]
            float s = bestSeg + bestU;

            // Evaluate smooth local falloff around each bone joint (width ~ 0.65 segments => 100/0->75/25->50/50->25/75->0/100)
            // Root end (s <= 0.12) stays pinned 100% to bone[0]; tip end (s >= n-1.12) stays pinned 100% to bone[n-1]!
            int i0 = Mathf.Clamp(Mathf.FloorToInt(s), 0, n - 2);
            float frac = Mathf.Clamp01(s - i0);

            // Smoothstep transition across the segment (pinning ends cleanly at joints!)
            float wNext = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((frac - 0.10f) / 0.80f));
            float wPrev = 1f - wNext;

            // Optional 3rd neighbor gentle bleed only near internal joints for extra organic curve smoothness
            float wPrev2 = 0f, wNext2 = 0f;
            if (i0 > 0 && frac < 0.25f)
            {
                wPrev2 = (1f - frac / 0.25f) * 0.18f;
                wPrev -= wPrev2;
            }
            if (i0 + 2 < n && frac > 0.75f)
            {
                wNext2 = ((frac - 0.75f) / 0.25f) * 0.18f;
                wNext -= wNext2;
            }

            var pairs = new List<(int idx, float w)>(4)
            {
                (boneIdx[i0], Mathf.Max(0f, wPrev)),
                (boneIdx[i0 + 1], Mathf.Max(0f, wNext))
            };
            if (wPrev2 > 0.001f) pairs.Add((boneIdx[i0 - 1], wPrev2));
            if (wNext2 > 0.001f) pairs.Add((boneIdx[i0 + 2], wNext2));
            pairs.Sort((a, b) => b.w.CompareTo(a.w));

            float sum = 0f;
            for (int k = 0; k < pairs.Count; k++) sum += pairs[k].w;
            if (sum < 1e-6f)
                return new BoneWeight { boneIndex0 = boneIdx[0], weight0 = 1f };

            var bw = new BoneWeight();
            if (pairs.Count > 0) { bw.boneIndex0 = pairs[0].idx; bw.weight0 = pairs[0].w / sum; }
            if (pairs.Count > 1) { bw.boneIndex1 = pairs[1].idx; bw.weight1 = pairs[1].w / sum; }
            if (pairs.Count > 2) { bw.boneIndex2 = pairs[2].idx; bw.weight2 = pairs[2].w / sum; }
            if (pairs.Count > 3) { bw.boneIndex3 = pairs[3].idx; bw.weight3 = pairs[3].w / sum; }

            float total = bw.weight0 + bw.weight1 + bw.weight2 + bw.weight3;
            bw.weight0 += (1f - total);
            return bw;
        }

        static Renderer CreateAuxQuad(string name, Transform parent, Vector3 localPos, Vector3 localScale, Material mat, Mesh quad, int sortingOrder, float zOffset)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(localPos.x, localPos.y, zOffset);
            go.transform.localScale = localScale;
            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = quad;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.sortingOrder = sortingOrder;
            return mr;
        }

        static Transform[] CreateSmokePuffs(Transform centerSocket, Material smokeMat, Mesh quad, int sortingOrder)
        {
            var container = new GameObject("DeathSmokePuffs").transform;
            container.SetParent(centerSocket, false);
            var puffs = new Transform[6];
            for (int i = 0; i < puffs.Length; i++)
            {
                Renderer r = CreateAuxQuad($"SmokePuff_{i}", container, Vector3.zero, Vector3.one * 0.35f, smokeMat, quad, sortingOrder + i, -0.05f);
                r.enabled = false;
                puffs[i] = r.transform;
            }
            return puffs;
        }

        static Transform CreateChild(Transform parent, string name, Vector3 localPos)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = Vector3.one;
            return go.transform;
        }

        static Transform CreateWorldBone(Transform parent, string name, Vector3 rigLocalPosition)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            Transform rigRoot = parent;
            while (rigRoot.parent != null && rigRoot.name != "RigRoot")
                rigRoot = rigRoot.parent;
            go.transform.position = rigRoot.TransformPoint(rigLocalPosition);
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = Vector3.one;
            return go.transform;
        }

        // =========================================================================
        // BIOLOGICAL / LIVING-CREATURE ANIMATION CURVE HELPERS (NON-PUPPET!)
        // =========================================================================
        const string P_Root = "RigRoot/Root";
        const string P_Pelvis = "RigRoot/Root/Pelvis";
        const string P_Chest = "RigRoot/Root/Pelvis/Chest";
        const string P_NeckBase = "RigRoot/Root/Pelvis/Chest/NeckBase";
        const string P_NeckUpper = "RigRoot/Root/Pelvis/Chest/NeckBase/NeckUpper";
        const string P_Head = "RigRoot/Root/Pelvis/Chest/NeckBase/NeckUpper/Head";
        const string P_Jaw = "RigRoot/Root/Pelvis/Chest/NeckBase/NeckUpper/Head/Jaw";
        const string P_MouthBack = "RigRoot/Root/Pelvis/Chest/NeckBase/NeckUpper/Head/MouthBack";

        const string P_WingUN = "RigRoot/Root/Pelvis/Chest/WingUpper_Near";
        const string P_WingFN = "RigRoot/Root/Pelvis/Chest/WingUpper_Near/WingFore_Near";
        const string P_WingTN = "RigRoot/Root/Pelvis/Chest/WingUpper_Near/WingFore_Near/WingTip_Near";
        const string P_WingUF = "RigRoot/Root/Pelvis/Chest/WingUpper_Far";
        const string P_WingFF = "RigRoot/Root/Pelvis/Chest/WingUpper_Far/WingFore_Far";
        const string P_WingTF = "RigRoot/Root/Pelvis/Chest/WingUpper_Far/WingFore_Far/WingTip_Far";

        const string P_Tail1 = "RigRoot/Root/Pelvis/Tail01";
        const string P_Tail2 = "RigRoot/Root/Pelvis/Tail01/Tail02";
        const string P_Tail3 = "RigRoot/Root/Pelvis/Tail01/Tail02/Tail03";
        const string P_TailTip = "RigRoot/Root/Pelvis/Tail01/Tail02/Tail03/TailTip";

        const string P_ForeUN = "RigRoot/Root/Pelvis/Chest/ForeUpper_Near";
        const string P_ForeLN = "RigRoot/Root/Pelvis/Chest/ForeUpper_Near/ForeLower_Near";
        const string P_ForeFtN = "RigRoot/Root/Pelvis/Chest/ForeUpper_Near/ForeLower_Near/ForeFoot_Near";
        const string P_ForeUF = "RigRoot/Root/Pelvis/Chest/ForeUpper_Far";
        const string P_ForeLF = "RigRoot/Root/Pelvis/Chest/ForeUpper_Far/ForeLower_Far";
        const string P_ForeFtF = "RigRoot/Root/Pelvis/Chest/ForeUpper_Far/ForeLower_Far/ForeFoot_Far";

        const string P_HindUN = "RigRoot/Root/Pelvis/HindUpper_Near";
        const string P_HindLN = "RigRoot/Root/Pelvis/HindUpper_Near/HindLower_Near";
        const string P_HindFtN = "RigRoot/Root/Pelvis/HindUpper_Near/HindLower_Near/HindFoot_Near";
        const string P_HindUF = "RigRoot/Root/Pelvis/HindUpper_Far";
        const string P_HindLF = "RigRoot/Root/Pelvis/HindUpper_Far/HindLower_Far";
        const string P_HindFtF = "RigRoot/Root/Pelvis/HindUpper_Far/HindLower_Far/HindFoot_Far";

        static AnimationClip CreateClipAsset(string path, bool loop)
        {
            AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if (clip == null)
            {
                clip = new AnimationClip();
                AssetDatabase.CreateAsset(clip, path);
            }
            clip.ClearCurves();
            clip.frameRate = 30f;

            var settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = loop;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            return clip;
        }

        static void SetRotZ(AnimationClip clip, string path, params (float t, float deg)[] keys)
        {
            var curve = new AnimationCurve();
            for (int i = 0; i < keys.Length; i++)
                curve.AddKey(new Keyframe(keys[i].t, keys[i].deg));
            SmoothLoopTangents(curve);
            clip.SetCurve(path, typeof(Transform), "localEulerAnglesRaw.z", curve);
        }

        static void SetSampledRotZ(AnimationClip clip, string path, float duration, Func<float, float> evalDeg, int samples = 18)
        {
            var curve = new AnimationCurve();
            for (int i = 0; i <= samples; i++)
            {
                float u = (float)i / samples;
                curve.AddKey(new Keyframe(u * duration, evalDeg(u)));
            }
            SmoothLoopTangents(curve);
            clip.SetCurve(path, typeof(Transform), "localEulerAnglesRaw.z", curve);
        }

        static void SetPosXY(AnimationClip clip, string path, float duration, Func<float, Vector2> eval, int samples = 18)
        {
            var cx = new AnimationCurve();
            var cy = new AnimationCurve();
            var cz = new AnimationCurve();
            for (int i = 0; i <= samples; i++)
            {
                float u = (float)i / samples;
                float t = u * duration;
                Vector2 p = eval(u);
                cx.AddKey(new Keyframe(t, p.x));
                cy.AddKey(new Keyframe(t, p.y));
                cz.AddKey(new Keyframe(t, 0f));
            }
            SmoothLoopTangents(cx);
            SmoothLoopTangents(cy);
            clip.SetCurve(path, typeof(Transform), "m_LocalPosition.x", cx);
            clip.SetCurve(path, typeof(Transform), "m_LocalPosition.y", cy);
            clip.SetCurve(path, typeof(Transform), "m_LocalPosition.z", cz);
        }

        static void SetScaleXY(AnimationClip clip, string path, float duration, Func<float, Vector2> eval, int samples = 16)
        {
            var cx = new AnimationCurve();
            var cy = new AnimationCurve();
            var cz = new AnimationCurve();
            for (int i = 0; i <= samples; i++)
            {
                float u = (float)i / samples;
                float t = u * duration;
                Vector2 s = eval(u);
                cx.AddKey(new Keyframe(t, s.x));
                cy.AddKey(new Keyframe(t, s.y));
                cz.AddKey(new Keyframe(t, 1f));
            }
            SmoothLoopTangents(cx);
            SmoothLoopTangents(cy);
            clip.SetCurve(path, typeof(Transform), "m_LocalScale.x", cx);
            clip.SetCurve(path, typeof(Transform), "m_LocalScale.y", cy);
            clip.SetCurve(path, typeof(Transform), "m_LocalScale.z", cz);
        }

        static void SetScaleUniform(AnimationClip clip, string path, params (float t, float s)[] keys)
        {
            var cx = new AnimationCurve();
            var cy = new AnimationCurve();
            var cz = new AnimationCurve();
            for (int i = 0; i < keys.Length; i++)
            {
                cx.AddKey(new Keyframe(keys[i].t, keys[i].s));
                cy.AddKey(new Keyframe(keys[i].t, keys[i].s));
                cz.AddKey(new Keyframe(keys[i].t, 1f));
            }
            SmoothLoopTangents(cx);
            SmoothLoopTangents(cy);
            clip.SetCurve(path, typeof(Transform), "m_LocalScale.x", cx);
            clip.SetCurve(path, typeof(Transform), "m_LocalScale.y", cy);
            clip.SetCurve(path, typeof(Transform), "m_LocalScale.z", cz);
        }

        static void SmoothLoopTangents(AnimationCurve curve)
        {
            for (int i = 0; i < curve.length; i++)
                AnimationUtility.SetKeyBroken(curve, i, false);
            for (int i = 0; i < curve.length; i++)
                curve.SmoothTangents(i, 0.25f);

            // Enforce C1 cyclic slope across loop seam (t=0 == t=duration) so loops never stutter!
            if (curve.length >= 3)
            {
                Keyframe k0 = curve[0];
                Keyframe kLast = curve[curve.length - 1];
                if (Mathf.Abs(k0.value - kLast.value) < 0.05f)
                {
                    Keyframe k1 = curve[1];
                    Keyframe kPrev = curve[curve.length - 2];
                    float dt = (k1.time - k0.time) + (kLast.time - kPrev.time);
                    if (dt > 1e-4f)
                    {
                        float slope = (k1.value - kPrev.value) / dt;
                        k0.inTangent = slope;
                        k0.outTangent = slope;
                        kLast.inTangent = slope;
                        kLast.outTangent = slope;
                        curve.MoveKey(0, k0);
                        curve.MoveKey(curve.length - 1, kLast);
                    }
                }
            }
        }

        /// <summary>
        /// Organic breathing waveform: slow gentle inhale (0..0.42), brief natural hold (0.42..0.54),
        /// relaxed exhale (0.54..0.86), calm rest pause (0.86..1.00). Zero mechanical metronome feel!
        /// </summary>
        static float BreathWave(float u)
        {
            u = Mathf.Repeat(u, 1f);
            if (u < 0.42f) return Mathf.SmoothStep(0f, 1f, u / 0.42f);
            if (u < 0.54f) return 1f;
            if (u < 0.86f) return Mathf.SmoothStep(1f, 0f, (u - 0.54f) / 0.32f);
            return 0f;
        }

        /// <summary>
        /// Asymmetric aerodynamic wingbeat waveform:
        /// Fast snappy power downstroke (0.00 -> 0.34: +1 -> -1) followed by
        /// slower graceful lifting recovery (0.34 -> 1.00: -1 -> +1).
        /// </summary>
        static float AsymmetricFlap(float u)
        {
            u = Mathf.Repeat(u, 1f);
            if (u < 0.34f)
            {
                float t = u / 0.34f;
                // Snappy power acceleration on downstroke
                float e = t * t * (3f - 2f * t);
                return Mathf.Lerp(1f, -1f, e);
            }
            else
            {
                float t = (u - 0.34f) / 0.66f;
                float e = t * t * (3f - 2f * t);
                return Mathf.Lerp(-1f, 1f, e);
            }
        }

        /// <summary>
        /// Adds true living aerodynamic wingbeats: fast downstroke, delayed elbow & wingtip whip,
        /// subtle wing-fold foreshortening on the slower upstroke, and subtle parallax offset on far wing.
        /// </summary>
        static void AddLivingWingbeat(AnimationClip clip, float duration, float upperCenter, float upperAmp, float foreAmp, float tipAmp, float cycles = 1f)
        {
            SetSampledRotZ(clip, P_WingUN, duration, u => upperCenter + AsymmetricFlap(u * cycles) * upperAmp, 20);
            SetSampledRotZ(clip, P_WingFN, duration, u => AsymmetricFlap(u * cycles - 0.12f) * foreAmp, 20);
            SetSampledRotZ(clip, P_WingTN, duration, u => AsymmetricFlap(u * cycles - 0.24f) * tipAmp, 20);

            // Subtle wing-fold foreshortening on upstroke (feels 3D & alive, not like a stiff cardboard hinge!)
            SetScaleXY(clip, P_WingUN, duration, u =>
            {
                float f = AsymmetricFlap(u * cycles - 0.05f); // +1 top, -1 bottom
                float fold = Mathf.Lerp(1.03f, 0.88f, (f + 1f) * 0.5f);
                return new Vector2(1f, fold);
            }, 16);

            SetSampledRotZ(clip, P_WingUF, duration, u => upperCenter + 4f + AsymmetricFlap(u * cycles + 0.04f) * (upperAmp * 0.92f), 20);
            SetSampledRotZ(clip, P_WingFF, duration, u => AsymmetricFlap(u * cycles - 0.08f) * (foreAmp * 0.90f), 20);
            SetSampledRotZ(clip, P_WingTF, duration, u => AsymmetricFlap(u * cycles - 0.20f) * (tipAmp * 0.90f), 20);
        }

        /// <summary>
        /// Subtle organic living tail wave (layered fundamental + gentle 2nd harmonic with segment lag).
        /// </summary>
        static void AddOrganicTailWave(AnimationClip clip, float duration, float baseAmp, float baseCenter = 0f, float cycles = 1f)
        {
            Func<float, float> wave = p =>
                Mathf.Sin(p * Mathf.PI * 2f) * 0.78f + Mathf.Sin(p * Mathf.PI * 4f + 0.6f) * 0.22f;

            SetSampledRotZ(clip, P_Tail1, duration, u => baseCenter + wave(u * cycles) * baseAmp, 18);
            SetSampledRotZ(clip, P_Tail2, duration, u => baseCenter * 0.45f + wave(u * cycles - 0.12f) * (baseAmp * 1.25f), 18);
            SetSampledRotZ(clip, P_Tail3, duration, u => wave(u * cycles - 0.24f) * (baseAmp * 1.45f), 18);
            SetSampledRotZ(clip, P_TailTip, duration, u => wave(u * cycles - 0.36f) * (baseAmp * 1.60f), 18);
        }

        /// <summary>
        /// True weighty quadruped stride: 60% planted flat ground stance + 40% knee-bent foot lift & swing.
        /// Eliminates stiff scissor-leg "marionette" walk!
        /// </summary>
        static void AddGroundedQuadrupedWalk(AnimationClip clip, float duration, float strideAmp, float liftKnee)
        {
            void AddLeg(string upper, string lower, string foot, float phaseOffset, bool isHind)
            {
                float dir = isHind ? 0.92f : 1.0f;
                SetSampledRotZ(clip, upper, duration, u =>
                {
                    float p = Mathf.Repeat(u + phaseOffset, 1f);
                    // 0.00..0.60: planted stance sweeping smoothly backward (-stride -> +stride)
                    // 0.60..1.00: forward swing (+stride -> -stride)
                    if (p < 0.60f)
                        return Mathf.Lerp(-strideAmp, strideAmp, p / 0.60f) * dir;
                    float t = (p - 0.60f) / 0.40f;
                    return Mathf.Lerp(strideAmp, -strideAmp, t * t * (3f - 2f * t)) * dir;
                }, 18);

                SetSampledRotZ(clip, lower, duration, u =>
                {
                    float p = Mathf.Repeat(u + phaseOffset, 1f);
                    // Straight weight-bearing during planted stance, crisp knee bend lifting paw during swing!
                    if (p < 0.58f)
                        return -3f * Mathf.Sin(p / 0.58f * Mathf.PI);
                    float t = (p - 0.58f) / 0.42f;
                    float bend = Mathf.Sin(t * Mathf.PI);
                    return (isHind ? -liftKnee : liftKnee) * bend;
                }, 18);

                SetSampledRotZ(clip, foot, duration, u =>
                {
                    float p = Mathf.Repeat(u + phaseOffset, 1f);
                    if (p < 0.60f)
                        return Mathf.Lerp(strideAmp * 0.55f, -strideAmp * 0.45f, p / 0.60f) * dir;
                    float t = (p - 0.60f) / 0.40f;
                    return Mathf.Sin(t * Mathf.PI) * (isHind ? 10f : -10f);
                }, 18);
            }

            // Natural diagonal quadruped gait
            AddLeg(P_ForeUN, P_ForeLN, P_ForeFtN, 0.00f, false);
            AddLeg(P_HindUF, P_HindLF, P_HindFtF, 0.06f, true);
            AddLeg(P_ForeUF, P_ForeLF, P_ForeFtF, 0.50f, false);
            AddLeg(P_HindUN, P_HindLN, P_HindFtN, 0.56f, true);
        }

        static void SetPlantedLegs(AnimationClip clip, float duration)
        {
            string[] legPaths =
            {
                P_ForeUN, P_ForeLN, P_ForeFtN, P_ForeUF, P_ForeLF, P_ForeFtF,
                P_HindUN, P_HindLN, P_HindFtN, P_HindUF, P_HindLF, P_HindFtF
            };
            foreach (string p in legPaths)
                SetRotZ(clip, p, (0f, 0f), (duration, 0f));
        }

        static void SetTuckedFlyingLegs(AnimationClip clip, float duration, float amp = 4f)
        {
            SetSampledRotZ(clip, P_ForeUN, duration, u => 20f + AsymmetricFlap(u - 0.15f) * amp, 16);
            SetSampledRotZ(clip, P_ForeLN, duration, u => -16f + AsymmetricFlap(u - 0.25f) * (amp * 0.7f), 16);
            SetSampledRotZ(clip, P_ForeFtN, duration, u => 10f + AsymmetricFlap(u - 0.35f) * (amp * 0.5f), 16);

            SetSampledRotZ(clip, P_ForeUF, duration, u => 16f + AsymmetricFlap(u - 0.10f) * amp, 16);
            SetSampledRotZ(clip, P_ForeLF, duration, u => -14f + AsymmetricFlap(u - 0.20f) * (amp * 0.7f), 16);
            SetSampledRotZ(clip, P_ForeFtF, duration, u => 8f + AsymmetricFlap(u - 0.30f) * (amp * 0.5f), 16);

            SetSampledRotZ(clip, P_HindUN, duration, u => 24f + AsymmetricFlap(u - 0.18f) * (amp * 1.1f), 16);
            SetSampledRotZ(clip, P_HindLN, duration, u => -14f + AsymmetricFlap(u - 0.28f) * (amp * 0.8f), 16);
            SetSampledRotZ(clip, P_HindFtN, duration, u => 12f + AsymmetricFlap(u - 0.38f) * (amp * 0.6f), 16);

            SetSampledRotZ(clip, P_HindUF, duration, u => 20f + AsymmetricFlap(u - 0.12f) * (amp * 1.1f), 16);
            SetSampledRotZ(clip, P_HindLF, duration, u => -12f + AsymmetricFlap(u - 0.22f) * (amp * 0.8f), 16);
            SetSampledRotZ(clip, P_HindFtF, duration, u => 10f + AsymmetricFlap(u - 0.32f) * (amp * 0.6f), 16);
        }

        static AnimatorController CreateOrResetController(string ctrlPath)
        {
            AnimatorController ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(ctrlPath);
            if (ctrl == null)
            {
                ctrl = AnimatorController.CreateAnimatorControllerAtPath(ctrlPath);
                return ctrl;
            }
            // Reuse existing AnimatorController asset in-place to preserve GUID 100%!
            while (ctrl.parameters.Length > 0)
                ctrl.RemoveParameter(0);
            while (ctrl.layers.Length > 1)
                ctrl.RemoveLayer(ctrl.layers.Length - 1);
            if (ctrl.layers.Length == 0)
                ctrl.AddLayer("Base Layer");
            AnimatorStateMachine sm = ctrl.layers[0].stateMachine;
            foreach (var tr in sm.anyStateTransitions)
                sm.RemoveAnyStateTransition(tr);
            foreach (var tr in sm.entryTransitions)
                sm.RemoveEntryTransition(tr);
            foreach (var st in sm.states)
                sm.RemoveState(st.state);
            return ctrl;
        }

        // =========================================================================
        // ADULT CLIPS & CONTROLLER (9 STATES: Idle, Walk, Fly, Hungry, Eat, Rest, Sleep, CombatFly, CombatAttack)
        // =========================================================================
        static AnimatorController BuildAdultAnimatorController()
        {
            string dir = RootDir + "/Animations/Adult/";
            AnimationClip idle = BuildAdultIdleClip(dir + "Adult_Idle.anim");
            AnimationClip walk = BuildAdultWalkClip(dir + "Adult_Walk.anim");
            AnimationClip fly = BuildAdultFlyClip(dir + "Adult_Fly.anim");
            AnimationClip hungry = BuildAdultHungryClip(dir + "Adult_Hungry.anim");
            AnimationClip eat = BuildAdultEatClip(dir + "Adult_Eat.anim");
            AnimationClip rest = BuildAdultRestClip(dir + "Adult_Rest.anim");
            AnimationClip sleep = BuildAdultSleepClip(dir + "Adult_Sleep.anim");
            AnimationClip combatFly = BuildAdultCombatFlyClip(dir + "Adult_CombatFly.anim");
            AnimationClip combatAttack = BuildAdultCombatAttackClip(dir + "Adult_CombatAttack.anim");

            string ctrlPath = RootDir + "/Controllers/FireDragonAdult.controller";
            AnimatorController ctrl = CreateOrResetController(ctrlPath);

            ctrl.AddParameter(FireDragonSpeciesContract.ParamState, AnimatorControllerParameterType.Int);
            ctrl.AddParameter(FireDragonSpeciesContract.ParamMoveSpeed, AnimatorControllerParameterType.Float);
            ctrl.AddParameter(FireDragonSpeciesContract.ParamGrounded, AnimatorControllerParameterType.Bool);
            ctrl.AddParameter(FireDragonSpeciesContract.ParamAttackTrigger, AnimatorControllerParameterType.Trigger);
            ctrl.AddParameter(FireDragonSpeciesContract.ParamAttackCancel, AnimatorControllerParameterType.Trigger);

            AnimatorStateMachine sm = ctrl.layers[0].stateMachine;
            AnimatorState sIdle = AddState(sm, "Idle", idle, new Vector3(260, 0, 0));
            AnimatorState sWalk = AddState(sm, "Walk", walk, new Vector3(260, 70, 0));
            AnimatorState sFly = AddState(sm, "Fly", fly, new Vector3(260, 140, 0));
            AnimatorState sHungry = AddState(sm, "Hungry", hungry, new Vector3(260, 210, 0));
            AnimatorState sEat = AddState(sm, "Eat", eat, new Vector3(260, 280, 0));
            AnimatorState sRest = AddState(sm, "Rest", rest, new Vector3(260, 350, 0));
            AnimatorState sSleep = AddState(sm, "Sleep", sleep, new Vector3(260, 420, 0));
            AnimatorState sCombatFly = AddState(sm, "CombatFly", combatFly, new Vector3(540, 120, 0));
            AnimatorState sCombatAtk = AddState(sm, "CombatAttack", combatAttack, new Vector3(540, 220, 0));
            sm.defaultState = sIdle;

            AddStateIntTransition(sm, sIdle, (int)DragonVisualState.Idle, 0.18f);
            AddStateIntTransition(sm, sWalk, (int)DragonVisualState.Walk, 0.14f);
            AddStateIntTransition(sm, sFly, (int)DragonVisualState.Fly, 0.16f);
            AddStateIntTransition(sm, sHungry, (int)DragonVisualState.Hungry, 0.18f);
            AddStateIntTransition(sm, sEat, (int)DragonVisualState.Eat, 0.14f);
            AddStateIntTransition(sm, sRest, (int)DragonVisualState.Rest, 0.24f);
            AddStateIntTransition(sm, sSleep, (int)DragonVisualState.Sleep, 0.28f);
            AddStateIntTransition(sm, sCombatFly, (int)DragonVisualState.CombatFly, 0.14f);
            AddStateIntTransition(sm, sCombatAtk, (int)DragonVisualState.CombatAttack, 0.08f);

            AnimatorStateTransition toAtk = sm.AddAnyStateTransition(sCombatAtk);
            toAtk.hasExitTime = false;
            toAtk.duration = 0.08f;
            toAtk.canTransitionToSelf = false;
            toAtk.interruptionSource = TransitionInterruptionSource.Destination;
            toAtk.orderedInterruption = true;
            toAtk.AddCondition(AnimatorConditionMode.If, 0f, FireDragonSpeciesContract.ParamAttackTrigger);

            AnimatorStateTransition atkDone = sCombatAtk.AddTransition(sCombatFly);
            atkDone.hasExitTime = true;
            atkDone.exitTime = 0.94f;
            atkDone.duration = 0.10f;
            atkDone.interruptionSource = TransitionInterruptionSource.Destination;
            atkDone.orderedInterruption = true;

            AnimatorStateTransition atkCancel = sCombatAtk.AddTransition(sCombatFly);
            atkCancel.hasExitTime = false;
            atkCancel.duration = 0.10f;
            atkCancel.interruptionSource = TransitionInterruptionSource.Destination;
            atkCancel.orderedInterruption = true;
            atkCancel.AddCondition(AnimatorConditionMode.If, 0f, FireDragonSpeciesContract.ParamAttackCancel);

            EditorUtility.SetDirty(ctrl);
            return ctrl;
        }

        static AnimationClip BuildAdultIdleClip(string path)
        {
            const float d = 3.20f;
            AnimationClip clip = CreateClipAsset(path, true);
            // Rock-solid feet; gentle natural breathing expansion with pause + curious proud look-around!
            SetPosXY(clip, P_Root, d, u => Vector2.zero, 8);
            SetScaleXY(clip, P_Chest, d, u =>
            {
                float b = BreathWave(u);
                return new Vector2(1f + b * 0.018f, 1f + b * 0.028f);
            }, 16);
            SetSampledRotZ(clip, P_Pelvis, d, u => BreathWave(u) * 1.1f, 16);
            SetSampledRotZ(clip, P_Chest, d, u => BreathWave(u) * 2.2f, 16);
            SetSampledRotZ(clip, P_NeckBase, d, u => -BreathWave(u) * 1.6f, 16);
            SetSampledRotZ(clip, P_NeckUpper, d, u => -BreathWave(u) * 1.2f, 16);
            // Subtle living head curiosity (gentle proud tilt around 0.45..0.78, calm hold otherwise)
            SetRotZ(clip, P_Head, (0f, 0f), (1.10f, 0.8f), (1.75f, -4.2f), (2.30f, -2.8f), (d, 0f));
            SetRotZ(clip, P_Jaw, (0f, 0f), (d, 0f));
            SetScaleUniform(clip, P_MouthBack, (0f, 0f), (d, 0f));

            // Gentle resting wing breath settle (not flapping!)
            SetSampledRotZ(clip, P_WingUN, d, u => -3f + BreathWave(u - 0.08f) * 4.5f, 16);
            SetSampledRotZ(clip, P_WingFN, d, u => BreathWave(u - 0.16f) * 3.0f, 16);
            SetSampledRotZ(clip, P_WingTN, d, u => BreathWave(u - 0.24f) * 3.5f, 16);
            SetSampledRotZ(clip, P_WingUF, d, u => 1f + BreathWave(u - 0.05f) * 4.0f, 16);
            SetSampledRotZ(clip, P_WingFF, d, u => BreathWave(u - 0.13f) * 2.6f, 16);
            SetSampledRotZ(clip, P_WingTF, d, u => BreathWave(u - 0.21f) * 3.0f, 16);

            AddOrganicTailWave(clip, d, baseAmp: 4.0f, baseCenter: 0f);
            SetPlantedLegs(clip, d);
            EditorUtility.SetDirty(clip);
            return clip;
        }

        static AnimationClip BuildAdultWalkClip(string path)
        {
            const float d = 0.92f;
            AnimationClip clip = CreateClipAsset(path, true);
            // Weighty step dip on contact (0.08, 0.58) and push-off rise (0.32, 0.82)
            SetPosXY(clip, P_Root, d, u =>
            {
                float step = Mathf.Sin((u * 2f - 0.16f) * Mathf.PI * 2f);
                return new Vector2(0f, (step * 0.5f + 0.5f) * 0.026f - 0.008f);
            }, 18);
            SetSampledRotZ(clip, P_Pelvis, d, u => Mathf.Sin(u * Mathf.PI * 2f) * 2.4f, 16);
            SetSampledRotZ(clip, P_Chest, d, u => -1.5f + Mathf.Sin(u * Mathf.PI * 4f - 0.6f) * 2.8f, 16);
            SetSampledRotZ(clip, P_NeckBase, d, u => 2.0f + Mathf.Sin(u * Mathf.PI * 4f - 1.1f) * 2.2f, 16);
            SetSampledRotZ(clip, P_NeckUpper, d, u => 1.5f + Mathf.Sin(u * Mathf.PI * 4f - 1.5f) * 1.8f, 16);
            SetSampledRotZ(clip, P_Head, d, u => -2.0f - Mathf.Sin(u * Mathf.PI * 4f - 1.7f) * 2.6f, 16);
            SetRotZ(clip, P_Jaw, (0f, 0f), (d, 0f));
            SetScaleUniform(clip, P_MouthBack, (0f, 0f), (d, 0f));

            // Natural walking wing bounce
            SetSampledRotZ(clip, P_WingUN, d, u => -6f + Mathf.Sin(u * Mathf.PI * 4f - 0.4f) * 5.5f, 16);
            SetSampledRotZ(clip, P_WingFN, d, u => Mathf.Sin(u * Mathf.PI * 4f - 1.0f) * 4.0f, 16);
            SetSampledRotZ(clip, P_WingTN, d, u => Mathf.Sin(u * Mathf.PI * 4f - 1.6f) * 4.5f, 16);
            SetSampledRotZ(clip, P_WingUF, d, u => -2f + Mathf.Sin(u * Mathf.PI * 4f - 0.2f) * 5.0f, 16);
            SetSampledRotZ(clip, P_WingFF, d, u => Mathf.Sin(u * Mathf.PI * 4f - 0.8f) * 3.6f, 16);
            SetSampledRotZ(clip, P_WingTF, d, u => Mathf.Sin(u * Mathf.PI * 4f - 1.4f) * 4.0f, 16);

            AddOrganicTailWave(clip, d, baseAmp: 5.5f, baseCenter: 2f);
            AddGroundedQuadrupedWalk(clip, d, strideAmp: 15f, liftKnee: 18f);
            EditorUtility.SetDirty(clip);
            return clip;
        }

        static AnimationClip BuildAdultFlyClip(string path)
        {
            const float d = 0.84f;
            AnimationClip clip = CreateClipAsset(path, true);
            // Aerodynamic lift surges right after fast downstroke (0.25..0.52), glides softly on upstroke
            SetPosXY(clip, P_Root, d, u =>
            {
                float lift = -AsymmetricFlap(u - 0.14f); // Peaks upward right after downstroke!
                return new Vector2(0f, 0.24f + lift * 0.068f);
            }, 20);
            SetSampledRotZ(clip, P_Pelvis, d, u => 5f + AsymmetricFlap(u - 0.10f) * 3.5f, 18);
            SetSampledRotZ(clip, P_Chest, d, u => 3f + AsymmetricFlap(u - 0.14f) * 4.0f, 18);
            SetSampledRotZ(clip, P_NeckBase, d, u => -3f - AsymmetricFlap(u - 0.18f) * 2.5f, 18);
            SetSampledRotZ(clip, P_NeckUpper, d, u => -2f - AsymmetricFlap(u - 0.22f) * 2.0f, 18);
            SetSampledRotZ(clip, P_Head, d, u => -2f - AsymmetricFlap(u - 0.26f) * 2.2f, 18);
            SetRotZ(clip, P_Jaw, (0f, 0f), (d, 0f));
            SetScaleUniform(clip, P_MouthBack, (0f, 0f), (d, 0f));

            AddLivingWingbeat(clip, d, upperCenter: -2f, upperAmp: 30f, foreAmp: 22f, tipAmp: 24f);
            AddOrganicTailWave(clip, d, baseAmp: 7.5f, baseCenter: -4f);
            SetTuckedFlyingLegs(clip, d, amp: 5f);
            EditorUtility.SetDirty(clip);
            return clip;
        }

        static AnimationClip BuildAdultHungryClip(string path)
        {
            const float d = 2.88f; // Matches Web Demo hungry timing (docs/web-timing.json)!
            AnimationClip clip = CreateClipAsset(path, true);
            // Expressive pleading hungry sigh: gentle chest slump, yearning head lift toward player, drooping wings, slow tail sway!
            SetPosXY(clip, P_Root, d, u => new Vector2(0f, -0.014f + BreathWave(u) * 0.012f), 16);
            SetScaleXY(clip, P_Chest, d, u =>
            {
                float b = BreathWave(u);
                return new Vector2(1f + b * 0.020f, 0.98f + b * 0.032f);
            }, 16);
            SetSampledRotZ(clip, P_Pelvis, d, u => -2.0f + BreathWave(u) * 1.4f, 16);
            SetSampledRotZ(clip, P_Chest, d, u => 3.5f + BreathWave(u) * 2.2f, 16);
            SetSampledRotZ(clip, P_NeckBase, d, u => 3.5f - Mathf.Sin(u * Mathf.PI * 2f) * 3.8f, 16);
            SetSampledRotZ(clip, P_NeckUpper, d, u => 2.5f - Mathf.Sin(u * Mathf.PI * 2f - 0.3f) * 3.2f, 16);
            // Pleading look-up around t=1.22..1.78 (like Web Demo hungry-3!)
            SetRotZ(clip, P_Head, (0f, 3.0f), (0.72f, 6.5f), (1.45f, -7.5f), (2.18f, 4.5f), (d, 3.0f));
            SetRotZ(clip, P_Jaw, (0f, 0f), (1.15f, 0f), (1.48f, 9.5f), (1.82f, 0f), (d, 0f));
            SetScaleUniform(clip, P_MouthBack, (0f, 0f), (1.15f, 0f), (1.48f, 0.45f), (1.82f, 0f), (d, 0f));

            // Drooping wistful wings
            SetSampledRotZ(clip, P_WingUN, d, u => -11f + BreathWave(u - 0.10f) * 3.5f, 16);
            SetSampledRotZ(clip, P_WingFN, d, u => -6f + BreathWave(u - 0.20f) * 2.4f, 16);
            SetSampledRotZ(clip, P_WingTN, d, u => -5f + BreathWave(u - 0.30f) * 2.2f, 16);
            SetSampledRotZ(clip, P_WingUF, d, u => -8f + BreathWave(u - 0.08f) * 3.0f, 16);
            SetSampledRotZ(clip, P_WingFF, d, u => -5f + BreathWave(u - 0.18f) * 2.0f, 16);
            SetSampledRotZ(clip, P_WingTF, d, u => -4f + BreathWave(u - 0.28f) * 1.8f, 16);

            AddOrganicTailWave(clip, d, baseAmp: 3.0f, baseCenter: -7f);
            SetPlantedLegs(clip, d);
            EditorUtility.SetDirty(clip);
            return clip;
        }

        static AnimationClip BuildAdultEatClip(string path)
        {
            const float d = 1.45f;
            AnimationClip clip = CreateClipAsset(path, true);
            // Living eat: lean down to grab food -> snappy bite -> joyful chewing -> happy head lift!
            SetPosXY(clip, P_Root, d, u => new Vector2(-Mathf.Sin(u * Mathf.PI) * 0.025f, -Mathf.Sin(u * Mathf.PI) * 0.018f), 16);
            SetRotZ(clip, P_Pelvis,    (0f, 0f), (0.30f, 4f), (0.85f, 2f), (d, 0f));
            SetRotZ(clip, P_Chest,     (0f, 0f), (0.28f, 9f), (0.65f, 5f), (1.05f, 3f), (d, 0f));
            SetRotZ(clip, P_NeckBase,  (0f, 0f), (0.26f, 12f),(0.62f, 4f), (1.02f, 2f), (d, 0f));
            SetRotZ(clip, P_NeckUpper, (0f, 0f), (0.26f, 8f), (0.62f, 2f), (1.02f, 1f), (d, 0f));
            SetRotZ(clip, P_Head,      (0f, 0f), (0.24f, 6f), (0.48f, -5f),(0.76f, 4f), (1.06f, -4f), (d, 0f));

            // REAL HINGED JAW opening & chewing (+Z swings Adult_JawLower genuinely downward!)
            SetRotZ(clip, P_Jaw,
                (0.00f,  0f),
                (0.22f, 26f), // Wide bite!
                (0.40f,  2f), // Chomp shut!
                (0.64f, 18f), // Chew 1
                (0.84f,  2f),
                (1.06f, 15f), // Chew 2
                (1.26f,  0f),
                (d,      0f));
            SetScaleUniform(clip, P_MouthBack,
                (0.00f, 0.00f),
                (0.22f, 0.95f),
                (0.40f, 0.08f),
                (0.64f, 0.72f),
                (0.84f, 0.08f),
                (1.06f, 0.60f),
                (1.26f, 0.00f),
                (d,     0.00f));

            AddLivingWingbeat(clip, d, upperCenter: 2f, upperAmp: 9f, foreAmp: 6f, tipAmp: 8f, cycles: 2f);
            AddOrganicTailWave(clip, d, baseAmp: 9f, baseCenter: 5f, cycles: 2f);
            SetPlantedLegs(clip, d);
            EditorUtility.SetDirty(clip);
            return clip;
        }

        static AnimationClip BuildAdultRestClip(string path)
        {
            const float d = 3.20f;
            AnimationClip clip = CreateClipAsset(path, true);
            // True lying-down belly rest matching approved sprite sheet "Nghỉ (Rest)"!
            SetPosXY(clip, P_Root, d, u => new Vector2(0f, -0.145f), 8);
            SetScaleXY(clip, P_Chest, d, u =>
            {
                float b = BreathWave(u);
                return new Vector2(1f + b * 0.025f, 0.96f + b * 0.045f);
            }, 16);
            SetSampledRotZ(clip, P_Pelvis, d, u => -8f + BreathWave(u) * 1.4f, 16);
            SetSampledRotZ(clip, P_Chest, d, u => 9f + BreathWave(u) * 2.2f, 16);
            SetSampledRotZ(clip, P_NeckBase, d, u => 9f + BreathWave(u) * 1.4f, 16);
            SetSampledRotZ(clip, P_NeckUpper, d, u => 7f + BreathWave(u) * 1.0f, 16);
            SetSampledRotZ(clip, P_Head, d, u => -9f - BreathWave(u) * 1.2f, 16);
            SetRotZ(clip, P_Jaw, (0f, 0f), (d, 0f));
            SetScaleUniform(clip, P_MouthBack, (0f, 0f), (d, 0f));

            // Wings draped low & cozy along resting back
            SetSampledRotZ(clip, P_WingUN, d, u => -26f + BreathWave(u - 0.1f) * 2.2f, 16);
            SetSampledRotZ(clip, P_WingFN, d, u => -16f + BreathWave(u - 0.2f) * 1.4f, 16);
            SetSampledRotZ(clip, P_WingTN, d, u => -12f + BreathWave(u - 0.3f) * 1.2f, 16);
            SetSampledRotZ(clip, P_WingUF, d, u => -22f + BreathWave(u - 0.08f) * 2.0f, 16);
            SetSampledRotZ(clip, P_WingFF, d, u => -14f + BreathWave(u - 0.18f) * 1.2f, 16);
            SetSampledRotZ(clip, P_WingTF, d, u => -10f + BreathWave(u - 0.28f) * 1.0f, 16);

            AddOrganicTailWave(clip, d, baseAmp: 2.2f, baseCenter: -14f);

            // Forelegs folded softly forward & hindlegs tucked gently alongside belly (zero shoulder/hip mesh pinch!)
            SetRotZ(clip, P_ForeUN,  (0f, -32f), (d, -32f));
            SetRotZ(clip, P_ForeLN,  (0f,  12f), (d,  12f));
            SetRotZ(clip, P_ForeFtN, (0f,  20f), (d,  20f));
            SetRotZ(clip, P_ForeUF,  (0f, -28f), (d, -28f));
            SetRotZ(clip, P_ForeLF,  (0f,  10f), (d,  10f));
            SetRotZ(clip, P_ForeFtF, (0f,  18f), (d,  18f));
            SetRotZ(clip, P_HindUN,  (0f, -24f), (d, -24f));
            SetRotZ(clip, P_HindLN,  (0f,  30f), (d,  30f));
            SetRotZ(clip, P_HindFtN, (0f,  -6f), (d,  -6f));
            SetRotZ(clip, P_HindUF,  (0f, -22f), (d, -22f));
            SetRotZ(clip, P_HindLF,  (0f,  28f), (d,  28f));
            SetRotZ(clip, P_HindFtF, (0f,  -6f), (d,  -6f));
            EditorUtility.SetDirty(clip);
            return clip;
        }

        static AnimationClip BuildAdultSleepClip(string path)
        {
            const float d = 4.00f;
            AnimationClip clip = CreateClipAsset(path, true);
            SetPosXY(clip, P_Root, d, u => new Vector2(0f, -0.175f), 8);
            SetScaleXY(clip, P_Chest, d, u =>
            {
                float b = BreathWave(u);
                return new Vector2(1f + b * 0.032f, 0.94f + b * 0.055f);
            }, 16);
            SetSampledRotZ(clip, P_Pelvis, d, u => -10f + BreathWave(u) * 1.6f, 16);
            SetSampledRotZ(clip, P_Chest, d, u => 12f + BreathWave(u) * 2.8f, 16);
            SetSampledRotZ(clip, P_NeckBase, d, u => 14f + BreathWave(u) * 1.6f, 16);
            SetSampledRotZ(clip, P_NeckUpper, d, u => 10f + BreathWave(u) * 1.2f, 16);
            SetSampledRotZ(clip, P_Head, d, u => -14f - BreathWave(u) * 1.4f, 16);
            SetRotZ(clip, P_Jaw, (0f, 0f), (d, 0f));
            SetScaleUniform(clip, P_MouthBack, (0f, 0f), (d, 0f));

            SetSampledRotZ(clip, P_WingUN, d, u => -32f + BreathWave(u - 0.1f) * 2.0f, 16);
            SetSampledRotZ(clip, P_WingFN, d, u => -20f + BreathWave(u - 0.2f) * 1.2f, 16);
            SetSampledRotZ(clip, P_WingTN, d, u => -16f + BreathWave(u - 0.3f) * 1.0f, 16);
            SetSampledRotZ(clip, P_WingUF, d, u => -28f + BreathWave(u - 0.08f) * 1.8f, 16);
            SetSampledRotZ(clip, P_WingFF, d, u => -18f + BreathWave(u - 0.18f) * 1.1f, 16);
            SetSampledRotZ(clip, P_WingTF, d, u => -14f + BreathWave(u - 0.28f) * 1.0f, 16);

            AddOrganicTailWave(clip, d, baseAmp: 1.5f, baseCenter: -18f);

            SetRotZ(clip, P_ForeUN,  (0f, -36f), (d, -36f));
            SetRotZ(clip, P_ForeLN,  (0f,  14f), (d,  14f));
            SetRotZ(clip, P_ForeFtN, (0f,  22f), (d,  22f));
            SetRotZ(clip, P_ForeUF,  (0f, -32f), (d, -32f));
            SetRotZ(clip, P_ForeLF,  (0f,  12f), (d,  12f));
            SetRotZ(clip, P_ForeFtF, (0f,  20f), (d,  20f));
            SetRotZ(clip, P_HindUN,  (0f, -28f), (d, -28f));
            SetRotZ(clip, P_HindLN,  (0f,  34f), (d,  34f));
            SetRotZ(clip, P_HindFtN, (0f,  -6f), (d,  -6f));
            SetRotZ(clip, P_HindUF,  (0f, -26f), (d, -26f));
            SetRotZ(clip, P_HindLF,  (0f,  32f), (d,  32f));
            SetRotZ(clip, P_HindFtF, (0f,  -6f), (d,  -6f));
            EditorUtility.SetDirty(clip);
            return clip;
        }

        static AnimationClip BuildAdultCombatFlyClip(string path)
        {
            const float d = 0.70f;
            AnimationClip clip = CreateClipAsset(path, true);
            SetPosXY(clip, P_Root, d, u => new Vector2(0f, 0.30f - AsymmetricFlap(u - 0.14f) * 0.072f), 20);
            SetSampledRotZ(clip, P_Pelvis, d, u => 7f + AsymmetricFlap(u - 0.10f) * 4.0f, 18);
            SetSampledRotZ(clip, P_Chest, d, u => 5f + AsymmetricFlap(u - 0.14f) * 4.5f, 18);
            SetSampledRotZ(clip, P_NeckBase, d, u => -4f - AsymmetricFlap(u - 0.18f) * 3.0f, 18);
            SetSampledRotZ(clip, P_NeckUpper, d, u => -3f - AsymmetricFlap(u - 0.22f) * 2.4f, 18);
            SetSampledRotZ(clip, P_Head, d, u => -2f - AsymmetricFlap(u - 0.26f) * 2.2f, 18);
            SetRotZ(clip, P_Jaw, (0f, 0f), (d, 0f));
            SetScaleUniform(clip, P_MouthBack, (0f, 0f), (d, 0f));

            AddLivingWingbeat(clip, d, upperCenter: 0f, upperAmp: 33f, foreAmp: 24f, tipAmp: 26f);
            AddOrganicTailWave(clip, d, baseAmp: 10f, baseCenter: -5f);
            SetTuckedFlyingLegs(clip, d, amp: 6f);
            EditorUtility.SetDirty(clip);
            return clip;
        }

        /// <summary>
        /// Expressive Attack 4.6c (GDB §9.5) with TRUE SPLIT-JAW roaring fire launch!
        /// </summary>
        static AnimationClip BuildAdultCombatAttackClip(string path)
        {
            const float d = FireDragonSpeciesContract.AdultAttackClipDuration; // 0.95s
            AnimationClip clip = CreateClipAsset(path, false);

            SetPosXY(clip, P_Root, d, u =>
            {
                float x;
                if (u < 0.24f) x = Mathf.SmoothStep(0f, 0.090f, u / 0.24f);
                else if (u < 0.48f) x = Mathf.SmoothStep(0.090f, -0.150f, (u - 0.24f) / 0.24f);
                else if (u < 0.62f) x = Mathf.SmoothStep(-0.150f, -0.050f, (u - 0.48f) / 0.14f);
                else x = Mathf.SmoothStep(-0.050f, 0f, (u - 0.62f) / 0.38f);

                float y = 0.30f - AsymmetricFlap(u * 1.5f - 0.14f) * 0.055f;
                if (u < 0.24f) y += Mathf.SmoothStep(0f, 0.045f, u / 0.24f);
                else if (u < 0.48f) y += Mathf.SmoothStep(0.045f, -0.030f, (u - 0.24f) / 0.24f);
                else y += Mathf.SmoothStep(-0.030f, 0f, (u - 0.48f) / 0.52f);
                return new Vector2(x, y);
            }, 22);

            SetRotZ(clip, P_Pelvis,    (0f, 5f),  (0.22f, -5f), (0.45f, 8f),  (0.58f, 6f),  (d, 5f));
            SetRotZ(clip, P_Chest,     (0f, 4f),  (0.22f, -7f), (0.45f, 9f),  (0.58f, 5f),  (d, 4f));
            SetRotZ(clip, P_NeckBase,  (0f, -3f), (0.22f, -4f), (0.45f, 1f),  (0.58f, -2f), (d, -3f));
            SetRotZ(clip, P_NeckUpper, (0f, -3f), (0.22f, 5f),  (0.45f, -7f), (0.58f, -4f), (d, -3f));
            SetRotZ(clip, P_Head,      (0f, -3f), (0.22f, 9f),  (0.45f, -11f),(0.55f, -15f),(0.74f, -5f), (d, -3f));

            // REAL LOWER JAW physically drops wide open (+36°) uncovering real sculpted tongue & fiery throat!
            SetRotZ(clip, P_Jaw,
                (0.00f,  2f),
                (0.16f, 15f),
                (0.32f, 30f),
                (0.46f, 36f),
                (0.58f, 26f),
                (0.76f,  6f),
                (d,      2f));
            SetScaleUniform(clip, P_MouthBack,
                (0.00f, 0.00f),
                (0.14f, 0.50f),
                (0.30f, 0.95f),
                (0.46f, 1.08f),
                (0.60f, 0.80f),
                (0.76f, 0.15f),
                (d,     0.00f));

            AddLivingWingbeat(clip, d, upperCenter: 0f, upperAmp: 34f, foreAmp: 24f, tipAmp: 26f, cycles: 1.5f);
            AddOrganicTailWave(clip, d, baseAmp: 13f, baseCenter: -6f, cycles: 1.5f);
            SetTuckedFlyingLegs(clip, d, amp: 7f);

            EditorUtility.SetDirty(clip);
            return clip;
        }

        // =========================================================================
        // BABY CLIPS & CONTROLLER (7 ISLAND STATES, STRICTLY ZERO COMBAT — GDB §5.1 / §9.5 / §12.3!)
        // =========================================================================
        static AnimatorController BuildBabyAnimatorController()
        {
            string dir = RootDir + "/Animations/Baby/";
            AnimationClip idle = BuildBabyIdleClip(dir + "Baby_Idle.anim");
            AnimationClip walk = BuildBabyWalkClip(dir + "Baby_Walk.anim");
            AnimationClip fly = BuildBabyFlyClip(dir + "Baby_Fly.anim");
            AnimationClip hungry = BuildBabyHungryClip(dir + "Baby_Hungry.anim");
            AnimationClip eat = BuildBabyEatClip(dir + "Baby_Eat.anim");
            AnimationClip rest = BuildBabyRestClip(dir + "Baby_Rest.anim");
            AnimationClip sleep = BuildBabySleepClip(dir + "Baby_Sleep.anim");

            string ctrlPath = RootDir + "/Controllers/FireDragonBaby.controller";
            AnimatorController ctrl = CreateOrResetController(ctrlPath);

            ctrl.AddParameter(FireDragonSpeciesContract.ParamState, AnimatorControllerParameterType.Int);
            ctrl.AddParameter(FireDragonSpeciesContract.ParamMoveSpeed, AnimatorControllerParameterType.Float);
            ctrl.AddParameter(FireDragonSpeciesContract.ParamGrounded, AnimatorControllerParameterType.Bool);

            AnimatorStateMachine sm = ctrl.layers[0].stateMachine;
            AnimatorState sIdle = AddState(sm, "Idle", idle, new Vector3(260, 0, 0));
            AnimatorState sWalk = AddState(sm, "Walk", walk, new Vector3(260, 70, 0));
            AnimatorState sFly = AddState(sm, "Fly", fly, new Vector3(260, 140, 0));
            AnimatorState sHungry = AddState(sm, "Hungry", hungry, new Vector3(260, 210, 0));
            AnimatorState sEat = AddState(sm, "Eat", eat, new Vector3(260, 280, 0));
            AnimatorState sRest = AddState(sm, "Rest", rest, new Vector3(260, 350, 0));
            AnimatorState sSleep = AddState(sm, "Sleep", sleep, new Vector3(260, 420, 0));
            sm.defaultState = sIdle;

            AddStateIntTransition(sm, sIdle, (int)DragonVisualState.Idle, 0.18f);
            AddStateIntTransition(sm, sWalk, (int)DragonVisualState.Walk, 0.12f);
            AddStateIntTransition(sm, sFly, (int)DragonVisualState.Fly, 0.14f);
            AddStateIntTransition(sm, sHungry, (int)DragonVisualState.Hungry, 0.16f);
            AddStateIntTransition(sm, sEat, (int)DragonVisualState.Eat, 0.12f);
            AddStateIntTransition(sm, sRest, (int)DragonVisualState.Rest, 0.24f);
            AddStateIntTransition(sm, sSleep, (int)DragonVisualState.Sleep, 0.28f);

            EditorUtility.SetDirty(ctrl);
            return ctrl;
        }

        static AnimationClip BuildBabyHungryClip(string path)
        {
            const float d = 2.40f;
            AnimationClip clip = CreateClipAsset(path, true);
            // Cute pleading Baby whimper: gentle belly crouch, big-eyed curious pleading head tilt, tiny wing flutter!
            SetPosXY(clip, P_Root, d, u => new Vector2(0f, -0.012f + BreathWave(u) * 0.014f), 16);
            SetScaleXY(clip, P_Chest, d, u =>
            {
                float b = BreathWave(u);
                return new Vector2(1f + b * 0.024f, 0.97f + b * 0.036f);
            }, 16);
            SetSampledRotZ(clip, P_Pelvis, d, u => -2.2f + BreathWave(u) * 1.6f, 16);
            SetSampledRotZ(clip, P_Chest, d, u => 3.5f + BreathWave(u) * 2.4f, 16);
            SetSampledRotZ(clip, P_NeckBase, d, u => 2.5f - Mathf.Sin(u * Mathf.PI * 2f) * 4.0f, 16);
            SetSampledRotZ(clip, P_NeckUpper, d, u => 2.0f - Mathf.Sin(u * Mathf.PI * 2f - 0.3f) * 3.0f, 16);
            SetRotZ(clip, P_Head, (0f, 3.5f), (0.65f, 7.0f), (1.25f, -8.0f), (1.85f, 4.5f), (d, 3.5f));
            SetRotZ(clip, P_Jaw, (0f, 0f), (0.98f, 0f), (1.25f, 8.5f), (1.55f, 0f), (d, 0f));
            SetScaleUniform(clip, P_MouthBack, (0f, 0f), (0.98f, 0f), (1.25f, 0.48f), (1.55f, 0f), (d, 0f));

            SetSampledRotZ(clip, P_WingUN, d, u => -9f + Mathf.Sin(u * Mathf.PI * 4f) * 5.0f, 16);
            SetSampledRotZ(clip, P_WingFN, d, u => -5f + Mathf.Sin(u * Mathf.PI * 4f - 0.6f) * 3.5f, 16);
            SetSampledRotZ(clip, P_WingTN, d, u => -4f + Mathf.Sin(u * Mathf.PI * 4f - 1.2f) * 3.5f, 16);
            SetSampledRotZ(clip, P_WingUF, d, u => -6f + Mathf.Sin(u * Mathf.PI * 4f + 0.2f) * 4.5f, 16);
            SetSampledRotZ(clip, P_WingFF, d, u => -4f + Mathf.Sin(u * Mathf.PI * 4f - 0.4f) * 3.0f, 16);
            SetSampledRotZ(clip, P_WingTF, d, u => -3f + Mathf.Sin(u * Mathf.PI * 4f - 1.0f) * 3.0f, 16);

            AddOrganicTailWave(clip, d, baseAmp: 5.0f, baseCenter: -5f);
            SetPlantedLegs(clip, d);
            EditorUtility.SetDirty(clip);
            return clip;
        }

        static AnimationClip BuildBabyIdleClip(string path)
        {
            const float d = 2.80f;
            AnimationClip clip = CreateClipAsset(path, true);
            SetPosXY(clip, P_Root, d, u => Vector2.zero, 8);
            SetScaleXY(clip, P_Chest, d, u =>
            {
                float b = BreathWave(u);
                return new Vector2(1f + b * 0.022f, 1f + b * 0.032f);
            }, 16);
            SetSampledRotZ(clip, P_Pelvis, d, u => BreathWave(u) * 1.4f, 16);
            SetSampledRotZ(clip, P_Chest, d, u => BreathWave(u) * 2.5f, 16);
            SetSampledRotZ(clip, P_NeckBase, d, u => -BreathWave(u) * 1.6f, 16);
            SetSampledRotZ(clip, P_NeckUpper, d, u => -BreathWave(u) * 1.2f, 16);
            // Cute curious puppy-like head tilt pause!
            SetRotZ(clip, P_Head, (0f, 0f), (0.85f, 1.2f), (1.45f, -6.5f), (2.05f, -5.0f), (d, 0f));
            SetRotZ(clip, P_Jaw, (0f, 0f), (d, 0f));
            SetScaleUniform(clip, P_MouthBack, (0f, 0f), (d, 0f));

            // Playful gentle mini-wing settle
            SetSampledRotZ(clip, P_WingUN, d, u => -2f + BreathWave(u - 0.08f) * 6.0f, 16);
            SetSampledRotZ(clip, P_WingFN, d, u => BreathWave(u - 0.16f) * 4.0f, 16);
            SetSampledRotZ(clip, P_WingTN, d, u => BreathWave(u - 0.24f) * 4.5f, 16);
            SetSampledRotZ(clip, P_WingUF, d, u => 2f + BreathWave(u - 0.05f) * 5.2f, 16);
            SetSampledRotZ(clip, P_WingFF, d, u => BreathWave(u - 0.13f) * 3.5f, 16);
            SetSampledRotZ(clip, P_WingTF, d, u => BreathWave(u - 0.21f) * 4.0f, 16);

            AddOrganicTailWave(clip, d, baseAmp: 7.0f, baseCenter: 2f, cycles: 2f);
            SetPlantedLegs(clip, d);
            EditorUtility.SetDirty(clip);
            return clip;
        }

        static AnimationClip BuildBabyWalkClip(string path)
        {
            const float d = 0.74f;
            AnimationClip clip = CreateClipAsset(path, true);
            SetPosXY(clip, P_Root, d, u =>
            {
                float step = Mathf.Sin((u * 2f - 0.14f) * Mathf.PI * 2f);
                return new Vector2(0f, (step * 0.5f + 0.5f) * 0.032f - 0.008f);
            }, 18);
            SetSampledRotZ(clip, P_Pelvis, d, u => Mathf.Sin(u * Mathf.PI * 2f) * 3.2f, 16);
            SetSampledRotZ(clip, P_Chest, d, u => -1.5f + Mathf.Sin(u * Mathf.PI * 4f - 0.5f) * 3.8f, 16);
            SetSampledRotZ(clip, P_NeckBase, d, u => 1.5f + Mathf.Sin(u * Mathf.PI * 4f - 0.9f) * 2.5f, 16);
            SetSampledRotZ(clip, P_NeckUpper, d, u => 1.2f + Mathf.Sin(u * Mathf.PI * 4f - 1.2f) * 2.0f, 16);
            SetSampledRotZ(clip, P_Head, d, u => -2.0f - Mathf.Sin(u * Mathf.PI * 4f - 1.5f) * 4.0f, 16);
            SetRotZ(clip, P_Jaw, (0f, 0f), (d, 0f));
            SetScaleUniform(clip, P_MouthBack, (0f, 0f), (d, 0f));

            SetSampledRotZ(clip, P_WingUN, d, u => 2f + Mathf.Sin(u * Mathf.PI * 4f - 0.3f) * 10f, 16);
            SetSampledRotZ(clip, P_WingFN, d, u => Mathf.Sin(u * Mathf.PI * 4f - 0.9f) * 7f, 16);
            SetSampledRotZ(clip, P_WingTN, d, u => Mathf.Sin(u * Mathf.PI * 4f - 1.5f) * 8f, 16);
            SetSampledRotZ(clip, P_WingUF, d, u => 5f + Mathf.Sin(u * Mathf.PI * 4f - 0.1f) * 9f, 16);
            SetSampledRotZ(clip, P_WingFF, d, u => Mathf.Sin(u * Mathf.PI * 4f - 0.7f) * 6f, 16);
            SetSampledRotZ(clip, P_WingTF, d, u => Mathf.Sin(u * Mathf.PI * 4f - 1.3f) * 7f, 16);

            AddOrganicTailWave(clip, d, baseAmp: 9.5f, baseCenter: 4f, cycles: 2f);
            AddGroundedQuadrupedWalk(clip, d, strideAmp: 17f, liftKnee: 19f);
            EditorUtility.SetDirty(clip);
            return clip;
        }

        static AnimationClip BuildBabyFlyClip(string path)
        {
            const float d = 0.58f;
            AnimationClip clip = CreateClipAsset(path, true);
            SetPosXY(clip, P_Root, d, u => new Vector2(0f, 0.22f - AsymmetricFlap(u - 0.14f) * 0.056f), 20);
            SetSampledRotZ(clip, P_Pelvis, d, u => 7f + AsymmetricFlap(u - 0.10f) * 4.5f, 18);
            SetSampledRotZ(clip, P_Chest, d, u => 4f + AsymmetricFlap(u - 0.14f) * 5.0f, 18);
            SetSampledRotZ(clip, P_NeckBase, d, u => -3f - AsymmetricFlap(u - 0.18f) * 2.8f, 18);
            SetSampledRotZ(clip, P_NeckUpper, d, u => -2f - AsymmetricFlap(u - 0.22f) * 2.2f, 18);
            SetSampledRotZ(clip, P_Head, d, u => -3f - AsymmetricFlap(u - 0.26f) * 3.2f, 18);
            SetRotZ(clip, P_Jaw, (0f, 0f), (d, 0f));
            SetScaleUniform(clip, P_MouthBack, (0f, 0f), (d, 0f));

            AddLivingWingbeat(clip, d, upperCenter: 2f, upperAmp: 34f, foreAmp: 22f, tipAmp: 24f);
            AddOrganicTailWave(clip, d, baseAmp: 10.5f, baseCenter: -3f);
            SetTuckedFlyingLegs(clip, d, amp: 7f);
            EditorUtility.SetDirty(clip);
            return clip;
        }

        static AnimationClip BuildBabyEatClip(string path)
        {
            const float d = 1.25f;
            AnimationClip clip = CreateClipAsset(path, true);
            SetPosXY(clip, P_Root, d, u => new Vector2(-Mathf.Sin(u * Mathf.PI) * 0.022f, Mathf.Abs(Mathf.Sin(u * Mathf.PI * 2f)) * 0.015f), 16);
            SetRotZ(clip, P_Pelvis,    (0f, 0f), (0.28f, 4f), (0.78f, 3f), (d, 0f));
            SetRotZ(clip, P_Chest,     (0f, 0f), (0.26f, 8f), (0.64f, 4f), (0.94f, 6f), (d, 0f));
            SetRotZ(clip, P_NeckBase,  (0f, 0f), (0.24f, 9f), (0.60f, 3f), (0.90f, 7f), (d, 0f));
            SetRotZ(clip, P_NeckUpper, (0f, 0f), (0.24f, 7f), (0.60f, 2f), (0.90f, 5f), (d, 0f));
            SetRotZ(clip, P_Head,      (0f, 0f), (0.22f, 7f), (0.46f, -6f),(0.74f, 6f), (1.00f, -4f), (d, 0f));

            // REAL BABY HINGED JAW opening & munching! (Compact chibi jaw angle so cheek stays 100% seamless!)
            SetRotZ(clip, P_Jaw,
                (0.00f,  0f),
                (0.20f, 16f), // Happy chibi baby bite!
                (0.38f,  2f),
                (0.62f, 13f), // Munch 1
                (0.82f,  2f),
                (1.02f, 11f), // Munch 2
                (d,      0f));
            SetScaleUniform(clip, P_MouthBack,
                (0.00f, 0.00f),
                (0.20f, 0.92f),
                (0.38f, 0.06f),
                (0.62f, 0.78f),
                (0.82f, 0.06f),
                (1.02f, 0.58f),
                (d,     0.00f));

            AddLivingWingbeat(clip, d, upperCenter: 4f, upperAmp: 14f, foreAmp: 10f, tipAmp: 12f, cycles: 2f);
            AddOrganicTailWave(clip, d, baseAmp: 12f, baseCenter: 6f, cycles: 3f);
            SetPlantedLegs(clip, d);
            EditorUtility.SetDirty(clip);
            return clip;
        }

        static AnimationClip BuildBabyRestClip(string path)
        {
            const float d = 2.90f;
            AnimationClip clip = CreateClipAsset(path, true);
            // Adorable curled baby belly loaf matching approved design sheet "Nghỉ"!
            SetPosXY(clip, P_Root, d, u => new Vector2(0f, -0.115f), 8);
            SetScaleXY(clip, P_Chest, d, u =>
            {
                float b = BreathWave(u);
                return new Vector2(1f + b * 0.028f, 0.95f + b * 0.050f);
            }, 16);
            SetSampledRotZ(clip, P_Pelvis, d, u => -8f + BreathWave(u) * 1.4f, 16);
            SetSampledRotZ(clip, P_Chest, d, u => 10f + BreathWave(u) * 2.2f, 16);
            SetSampledRotZ(clip, P_NeckBase, d, u => 9f + BreathWave(u) * 1.4f, 16);
            SetSampledRotZ(clip, P_NeckUpper, d, u => 6f + BreathWave(u) * 1.0f, 16);
            SetSampledRotZ(clip, P_Head, d, u => -8f - BreathWave(u) * 1.4f, 16);
            SetRotZ(clip, P_Jaw, (0f, 0f), (d, 0f));
            SetScaleUniform(clip, P_MouthBack, (0f, 0f), (d, 0f));

            SetSampledRotZ(clip, P_WingUN, d, u => -22f + BreathWave(u - 0.1f) * 2.0f, 16);
            SetSampledRotZ(clip, P_WingFN, d, u => -14f + BreathWave(u - 0.2f) * 1.4f, 16);
            SetSampledRotZ(clip, P_WingTN, d, u => -10f + BreathWave(u - 0.3f) * 1.2f, 16);
            SetSampledRotZ(clip, P_WingUF, d, u => -18f + BreathWave(u - 0.08f) * 1.8f, 16);
            SetSampledRotZ(clip, P_WingFF, d, u => -12f + BreathWave(u - 0.18f) * 1.2f, 16);
            SetSampledRotZ(clip, P_WingTF, d, u => -8f + BreathWave(u - 0.28f) * 1.0f, 16);

            AddOrganicTailWave(clip, d, baseAmp: 2.5f, baseCenter: -12f);

            SetRotZ(clip, P_ForeUN,  (0f, -30f), (d, -30f));
            SetRotZ(clip, P_ForeLN,  (0f,  10f), (d,  10f));
            SetRotZ(clip, P_ForeFtN, (0f,  20f), (d,  20f));
            SetRotZ(clip, P_ForeUF,  (0f, -26f), (d, -26f));
            SetRotZ(clip, P_ForeLF,  (0f,  10f), (d,  10f));
            SetRotZ(clip, P_ForeFtF, (0f,  16f), (d,  16f));
            SetRotZ(clip, P_HindUN,  (0f, -24f), (d, -24f));
            SetRotZ(clip, P_HindLN,  (0f,  30f), (d,  30f));
            SetRotZ(clip, P_HindFtN, (0f,  -6f), (d,  -6f));
            SetRotZ(clip, P_HindUF,  (0f, -22f), (d, -22f));
            SetRotZ(clip, P_HindLF,  (0f,  28f), (d,  28f));
            SetRotZ(clip, P_HindFtF, (0f,  -6f), (d,  -6f));
            EditorUtility.SetDirty(clip);
            return clip;
        }

        static AnimationClip BuildBabySleepClip(string path)
        {
            const float d = 3.80f;
            AnimationClip clip = CreateClipAsset(path, true);
            SetPosXY(clip, P_Root, d, u => new Vector2(0f, -0.140f), 8);
            SetScaleXY(clip, P_Chest, d, u =>
            {
                float b = BreathWave(u);
                return new Vector2(1f + b * 0.034f, 0.93f + b * 0.060f);
            }, 16);
            SetSampledRotZ(clip, P_Pelvis, d, u => -10f + BreathWave(u) * 1.6f, 16);
            SetSampledRotZ(clip, P_Chest, d, u => 12f + BreathWave(u) * 2.8f, 16);
            SetSampledRotZ(clip, P_NeckBase, d, u => 14f + BreathWave(u) * 1.6f, 16);
            SetSampledRotZ(clip, P_NeckUpper, d, u => 10f + BreathWave(u) * 1.2f, 16);
            SetSampledRotZ(clip, P_Head, d, u => -12f - BreathWave(u) * 1.6f, 16);
            SetRotZ(clip, P_Jaw, (0f, 0f), (d, 0f));
            SetScaleUniform(clip, P_MouthBack, (0f, 0f), (d, 0f));

            SetSampledRotZ(clip, P_WingUN, d, u => -28f + BreathWave(u - 0.1f) * 1.8f, 16);
            SetSampledRotZ(clip, P_WingFN, d, u => -18f + BreathWave(u - 0.2f) * 1.2f, 16);
            SetSampledRotZ(clip, P_WingTN, d, u => -14f + BreathWave(u - 0.3f) * 1.0f, 16);
            SetSampledRotZ(clip, P_WingUF, d, u => -24f + BreathWave(u - 0.08f) * 1.6f, 16);
            SetSampledRotZ(clip, P_WingFF, d, u => -16f + BreathWave(u - 0.18f) * 1.1f, 16);
            SetSampledRotZ(clip, P_WingTF, d, u => -12f + BreathWave(u - 0.28f) * 1.0f, 16);

            AddOrganicTailWave(clip, d, baseAmp: 1.6f, baseCenter: -16f);

            SetRotZ(clip, P_ForeUN,  (0f, -34f), (d, -34f));
            SetRotZ(clip, P_ForeLN,  (0f,  12f), (d,  12f));
            SetRotZ(clip, P_ForeFtN, (0f,  22f), (d,  22f));
            SetRotZ(clip, P_ForeUF,  (0f, -30f), (d, -30f));
            SetRotZ(clip, P_ForeLF,  (0f,  10f), (d,  10f));
            SetRotZ(clip, P_ForeFtF, (0f,  20f), (d,  20f));
            SetRotZ(clip, P_HindUN,  (0f, -28f), (d, -28f));
            SetRotZ(clip, P_HindLN,  (0f,  34f), (d,  34f));
            SetRotZ(clip, P_HindFtN, (0f,  -6f), (d,  -6f));
            SetRotZ(clip, P_HindUF,  (0f, -26f), (d, -26f));
            SetRotZ(clip, P_HindLF,  (0f,  32f), (d,  32f));
            SetRotZ(clip, P_HindFtF, (0f,  -6f), (d,  -6f));
            EditorUtility.SetDirty(clip);
            return clip;
        }

        static AnimatorState AddState(AnimatorStateMachine sm, string name, AnimationClip clip, Vector3 pos)
        {
            AnimatorState st = sm.AddState(name, pos);
            st.motion = clip;
            return st;
        }

        static void AddStateIntTransition(AnimatorStateMachine sm, AnimatorState target, int stateValue, float duration)
        {
            AnimatorStateTransition tr = sm.AddAnyStateTransition(target);
            tr.hasExitTime = false;
            tr.duration = duration;
            tr.canTransitionToSelf = false;
            tr.interruptionSource = TransitionInterruptionSource.Destination;
            tr.orderedInterruption = true;
            tr.AddCondition(AnimatorConditionMode.Equals, stateValue, FireDragonSpeciesContract.ParamState);
        }

        static void BuildPreviewScene(Material fireballMat, Mesh quadMesh)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 2.35f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.11f, 0.24f, 0.32f, 1f);
            camGo.transform.position = new Vector3(0f, 0.85f, -10f);

            GameObject adultPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(AdultPrefabPath);
            GameObject babyPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(BabyPrefabPath);

            GameObject adultInst = (GameObject)PrefabUtility.InstantiatePrefab(adultPrefab);
            adultInst.transform.position = new Vector3(-1.15f, -0.35f, 0f);

            GameObject babyInst = (GameObject)PrefabUtility.InstantiatePrefab(babyPrefab);
            babyInst.transform.position = new Vector3(1.25f, -0.35f, 0f);

            var ctrlGo = new GameObject("FireDragonRigPreviewController");
            var previewCtrl = ctrlGo.AddComponent<FireDragonRigPreviewController>();
            previewCtrl.ConfigurePreview(
                adultInst.GetComponent<FireDragonRigPresenter>(),
                babyInst.GetComponent<FireDragonRigPresenter>(),
                adultPrefab,
                babyPrefab,
                fireballMat,
                quadMesh);

            EditorSceneManager.SaveScene(scene, PreviewScenePath);
        }
    }
}
