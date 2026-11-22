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
    /// Deterministic Unity 6.3 LTS builder for FIRE-RIG-001.
    /// Constructs true bone-skinned SkinnedMeshRenderer rigs, normalized smooth multi-bone weights
    /// (following GameDev-Knowledge dragon-skeletal-animation.md), AnimationClips, AnimatorControllers,
    /// FireDragonAdult.prefab, FireDragonBaby.prefab, and FireDragonRigPreview.unity.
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
            public Transform MouthOpen;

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
                    Root, Pelvis, Chest, NeckBase, NeckUpper, Head, Jaw, MouthOpen,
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
            public bool ExcludeFromBodyTint;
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

            // Force re-import of all rig textures so AssetPostprocessor settings (Kaiser mipmaps + Trilinear) apply universally.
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

            Material shadowMat = CreateOrUpdateMaterial(RootDir + "/Materials/Shared/Mat_DragonShadow.mat", shader, softDiscTex, new Color(0.08f, 0.04f, 0.06f, 0.38f), 0f);
            Material smokeMat = CreateOrUpdateMaterial(RootDir + "/Materials/Shared/Mat_DragonSmoke.mat", shader, softDiscTex, new Color(0.92f, 0.87f, 0.82f, 0.85f), 0f);
            Material mouthGlowMat = CreateOrUpdateMaterial(RootDir + "/Materials/Shared/Mat_FireMouthGlow.mat", shader, fireCoreTex, new Color(1f, 0.86f, 0.35f, 0.92f), 1.35f);
            Mesh quadMesh = CreateOrUpdateQuadMesh(RootDir + "/Meshes/Shared/UnitQuad.asset");

            AnimatorController adultController = BuildAdultAnimatorController();
            AnimatorController babyController = BuildBabyAnimatorController();

            BuildAdultPrefab(shader, adultController, shadowMat, smokeMat, mouthGlowMat, quadMesh);
            BuildBabyPrefab(shader, babyController, shadowMat, smokeMat, mouthGlowMat, quadMesh);
            BuildPreviewScene(mouthGlowMat, quadMesh);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("FIRE-RIG-001 BUILD PASS: Built Adult & Baby skinned rigs, clips, controllers, prefabs and preview scene.");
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
        // ADULT PREFAB & SMOOTH SKINNING
        // =========================================================================
        static void BuildAdultPrefab(
            Shader shader,
            AnimatorController controller,
            Material shadowMat,
            Material smokeMat,
            Material mouthGlowMat,
            Mesh quadMesh)
        {
            var rootGo = new GameObject("FireDragonAdult");
            try
            {
                rootGo.transform.localScale = Vector3.one * FireDragonSpeciesContract.AdultDisplayScale;

                BoneSet b = CreateAdultBones(rootGo.transform);

                // Compact chibi Adult proportions directly matching Adult.png & Character Design Sheet:
                // Big expressive head nestled low onto plump golden-bellied chest, sturdy chibi legs,
                // socket-welded limb/wing/tail skinning, and visible open-mouth interior for Attack & Eat.
                var parts = new[]
                {
                    new PartSpec { Name = "WingFar",       TextureFile = "Adult_WingFar.png",       Center = new Vector2( 0.135f, 0.585f), Size = new Vector2(0.50f, 0.360f), GridX = 14, GridY = 10, SortingOrder = -50, ZOffset =  0.050f, InfluenceBones = new[] { b.Chest, b.WingUpperFar, b.WingForeFar, b.WingTipFar }, Sigma = 0.17f },
                    new PartSpec { Name = "HindLegFar",    TextureFile = "Adult_HindLegFar.png",    Center = new Vector2( 0.030f, 0.178f), Size = new Vector2(0.210f, 0.340f), GridX = 8,  GridY = 12, SortingOrder = -40, ZOffset =  0.040f, InfluenceBones = new[] { b.Pelvis, b.HindUpperFar, b.HindLowerFar, b.HindFootFar }, Sigma = 0.11f },
                    new PartSpec { Name = "ForeLegFar",    TextureFile = "Adult_ForeLegFar.png",    Center = new Vector2(-0.205f, 0.168f), Size = new Vector2(0.200f, 0.320f), GridX = 8,  GridY = 12, SortingOrder = -30, ZOffset =  0.030f, InfluenceBones = new[] { b.Chest, b.ForeUpperFar, b.ForeLowerFar, b.ForeFootFar }, Sigma = 0.11f },
                    new PartSpec { Name = "Tail",          TextureFile = "Adult_Tail.png",          Center = new Vector2( 0.335f, 0.315f), Size = new Vector2(0.50f, 0.352f), GridX = 16, GridY = 8,  SortingOrder = -20, ZOffset =  0.020f, InfluenceBones = new[] { b.Pelvis, b.Tail01, b.Tail02, b.Tail03, b.TailTip }, Sigma = 0.14f },
                    new PartSpec { Name = "Torso",         TextureFile = "Adult_Torso.png",         Center = new Vector2(-0.015f, 0.382f), Size = new Vector2(0.505f, 0.425f), GridX = 12, GridY = 14, SortingOrder = -10, ZOffset =  0.010f, InfluenceBones = new[] { b.Pelvis, b.Chest, b.NeckBase, b.NeckUpper }, Sigma = 0.16f },
                    new PartSpec { Name = "WingNear",      TextureFile = "Adult_WingNear.png",      Center = new Vector2( 0.195f, 0.560f), Size = new Vector2(0.545f, 0.392f), GridX = 14, GridY = 10, SortingOrder =   5, ZOffset = -0.005f, InfluenceBones = new[] { b.Chest, b.WingUpperNear, b.WingForeNear, b.WingTipNear }, Sigma = 0.17f },
                    new PartSpec { Name = "HindLegNear",   TextureFile = "Adult_HindLegNear.png",   Center = new Vector2( 0.125f, 0.180f), Size = new Vector2(0.232f, 0.358f), GridX = 8,  GridY = 12, SortingOrder =  12, ZOffset = -0.012f, InfluenceBones = new[] { b.Pelvis, b.HindUpperNear, b.HindLowerNear, b.HindFootNear }, Sigma = 0.11f },
                    new PartSpec { Name = "ForeLegNear",   TextureFile = "Adult_ForeLegNear.png",   Center = new Vector2(-0.080f, 0.165f), Size = new Vector2(0.212f, 0.326f), GridX = 8,  GridY = 12, SortingOrder =  16, ZOffset = -0.016f, InfluenceBones = new[] { b.Chest, b.ForeUpperNear, b.ForeLowerNear, b.ForeFootNear }, Sigma = 0.11f },
                    new PartSpec { Name = "JawLower",      TextureFile = "Adult_JawLower.png",      Center = new Vector2(-0.315f, 0.545f), Size = new Vector2(0.255f, 0.190f), GridX = 8,  GridY = 6,  SortingOrder =  20, ZOffset = -0.020f, InfluenceBones = new[] { b.Jaw, b.Head }, Sigma = 0.085f },
                    new PartSpec { Name = "HeadUpper",     TextureFile = "Adult_HeadUpper.png",     Center = new Vector2(-0.195f, 0.660f), Size = new Vector2(0.640f, 0.486f), GridX = 4,  GridY = 4,  SortingOrder =  30, ZOffset = -0.030f, InfluenceBones = new[] { b.Head }, RigidFirstBone = true },
                    new PartSpec { Name = "MouthInterior", TextureFile = "Adult_MouthInterior.png", Center = new Vector2(-0.335f, 0.515f), Size = new Vector2(0.245f, 0.184f), GridX = 4,  GridY = 4,  SortingOrder =  32, ZOffset = -0.032f, InfluenceBones = new[] { b.MouthOpen }, RigidFirstBone = true },
                    new PartSpec { Name = "EyelidHalf",    TextureFile = "Adult_EyelidHalf.png",    Center = new Vector2(-0.195f, 0.660f), Size = new Vector2(0.640f, 0.486f), GridX = 2,  GridY = 2,  SortingOrder =  34, ZOffset = -0.034f, InfluenceBones = new[] { b.Head }, RigidFirstBone = true, ExcludeFromBodyTint = false },
                    new PartSpec { Name = "EyelidClosed",  TextureFile = "Adult_EyelidClosed.png",  Center = new Vector2(-0.195f, 0.660f), Size = new Vector2(0.640f, 0.486f), GridX = 2,  GridY = 2,  SortingOrder =  36, ZOffset = -0.036f, InfluenceBones = new[] { b.Head }, RigidFirstBone = true, ExcludeFromBodyTint = false },
                };

                // Hidden at rest; expands cleanly during Adult_CombatAttack & Adult_Eat
                b.MouthOpen.localScale = Vector3.zero;

                var bodyRenderers = new List<Renderer>();
                Renderer eyeHalf = null, eyeClosed = null;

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
                    if (spec.Name == "EyelidHalf") { eyeHalf = r; r.enabled = false; }
                    if (spec.Name == "EyelidClosed") { eyeClosed = r; r.enabled = false; }
                }

                Renderer shadowRenderer = CreateAuxQuad("GroundShadow", b.ShadowSocket, Vector3.zero, new Vector3(0.86f, 0.22f, 1f), shadowMat, quadMesh, -60, 0.06f);
                Renderer mouthGlow = CreateAuxQuad("MouthChargeGlow", b.MouthSocket, Vector3.zero, new Vector3(0.24f, 0.24f, 1f), mouthGlowMat, quadMesh, 33, -0.033f);
                mouthGlow.enabled = false;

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
                    eyeHalf,
                    eyeClosed,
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

            b.Pelvis = CreateWorldBone(b.Root, "Pelvis", new Vector3(0.08f, 0.30f, 0f));
            b.Chest = CreateWorldBone(b.Pelvis, "Chest", new Vector3(-0.075f, 0.39f, 0f));
            b.NeckBase = CreateWorldBone(b.Chest, "NeckBase", new Vector3(-0.120f, 0.465f, 0f));
            b.NeckUpper = CreateWorldBone(b.NeckBase, "NeckUpper", new Vector3(-0.125f, 0.530f, 0f));
            b.Head = CreateWorldBone(b.NeckUpper, "Head", new Vector3(-0.125f, 0.560f, 0f));
            b.Jaw = CreateWorldBone(b.Head, "Jaw", new Vector3(-0.195f, 0.555f, 0f));
            b.MouthOpen = CreateWorldBone(b.Head, "MouthOpen", new Vector3(-0.335f, 0.515f, 0f));

            b.WingUpperNear = CreateWorldBone(b.Chest, "WingUpper_Near", new Vector3(-0.035f, 0.425f, 0f));
            b.WingForeNear = CreateWorldBone(b.WingUpperNear, "WingFore_Near", new Vector3(0.085f, 0.625f, 0f));
            b.WingTipNear = CreateWorldBone(b.WingForeNear, "WingTip_Near", new Vector3(0.365f, 0.705f, 0f));

            b.WingUpperFar = CreateWorldBone(b.Chest, "WingUpper_Far", new Vector3(-0.075f, 0.455f, 0f));
            b.WingForeFar = CreateWorldBone(b.WingUpperFar, "WingFore_Far", new Vector3(0.035f, 0.640f, 0f));
            b.WingTipFar = CreateWorldBone(b.WingForeFar, "WingTip_Far", new Vector3(0.295f, 0.710f, 0f));

            b.Tail01 = CreateWorldBone(b.Pelvis, "Tail01", new Vector3(0.145f, 0.28f, 0f));
            b.Tail02 = CreateWorldBone(b.Tail01, "Tail02", new Vector3(0.275f, 0.22f, 0f));
            b.Tail03 = CreateWorldBone(b.Tail02, "Tail03", new Vector3(0.400f, 0.28f, 0f));
            b.TailTip = CreateWorldBone(b.Tail03, "TailTip", new Vector3(0.500f, 0.44f, 0f));

            b.ForeUpperNear = CreateWorldBone(b.Chest, "ForeUpper_Near", new Vector3(-0.075f, 0.275f, 0f));
            b.ForeLowerNear = CreateWorldBone(b.ForeUpperNear, "ForeLower_Near", new Vector3(-0.085f, 0.145f, 0f));
            b.ForeFootNear = CreateWorldBone(b.ForeLowerNear, "ForeFoot_Near", new Vector3(-0.110f, 0.035f, 0f));

            b.ForeUpperFar = CreateWorldBone(b.Chest, "ForeUpper_Far", new Vector3(-0.190f, 0.275f, 0f));
            b.ForeLowerFar = CreateWorldBone(b.ForeUpperFar, "ForeLower_Far", new Vector3(-0.205f, 0.145f, 0f));
            b.ForeFootFar = CreateWorldBone(b.ForeLowerFar, "ForeFoot_Far", new Vector3(-0.230f, 0.040f, 0f));

            b.HindUpperNear = CreateWorldBone(b.Pelvis, "HindUpper_Near", new Vector3(0.130f, 0.285f, 0f));
            b.HindLowerNear = CreateWorldBone(b.HindUpperNear, "HindLower_Near", new Vector3(0.140f, 0.135f, 0f));
            b.HindFootNear = CreateWorldBone(b.HindLowerNear, "HindFoot_Near", new Vector3(0.110f, 0.035f, 0f));

            b.HindUpperFar = CreateWorldBone(b.Pelvis, "HindUpper_Far", new Vector3(0.035f, 0.280f, 0f));
            b.HindLowerFar = CreateWorldBone(b.HindUpperFar, "HindLower_Far", new Vector3(0.040f, 0.135f, 0f));
            b.HindFootFar = CreateWorldBone(b.HindLowerFar, "HindFoot_Far", new Vector3(0.010f, 0.040f, 0f));

            // Sockets
            b.MouthSocket = CreateWorldBone(b.Head, "MouthSocket", new Vector3(-0.425f, 0.525f, 0f));
            b.CenterSocket = CreateWorldBone(b.Chest, "CenterSocket", new Vector3(0.0f, 0.40f, 0f));
            b.ShadowSocket = CreateWorldBone(b.RigRoot, "ShadowSocket", new Vector3(-0.02f, 0.01f, 0f));
            b.OverheadSocket = CreateWorldBone(b.RigRoot, "OverheadSocket", new Vector3(-0.05f, 1.05f, 0f));

            b.FinalizeIndices();
            return b;
        }

        // =========================================================================
        // BABY PREFAB & SMOOTH SKINNING
        // =========================================================================
        static void BuildBabyPrefab(
            Shader shader,
            AnimatorController controller,
            Material shadowMat,
            Material smokeMat,
            Material mouthGlowMat,
            Mesh quadMesh)
        {
            var rootGo = new GameObject("FireDragonBaby");
            try
            {
                rootGo.transform.localScale = Vector3.one * FireDragonSpeciesContract.BabyDisplayScale;

                BoneSet b = CreateBabyBones(rootGo.transform);

                // Adorable chibi Baby proportions directly matching fire_dragon_baby_design_sheet.jpg:
                // Big round expressive head (~55% height) nestled directly onto chubby teardrop torso,
                // compact cute paws welded into torso, deep wing & tail roots, big happy eating mouth!
                var parts = new[]
                {
                    new PartSpec { Name = "WingFar",     TextureFile = "Baby_WingFar.png",     Center = new Vector2( 0.140f, 0.435f), Size = new Vector2(0.365f, 0.220f), GridX = 12, GridY = 8,  SortingOrder = -50, ZOffset =  0.050f, InfluenceBones = new[] { b.Chest, b.WingUpperFar, b.WingForeFar, b.WingTipFar }, Sigma = 0.14f },
                    new PartSpec { Name = "HindLegFar",  TextureFile = "Baby_HindLegFar.png",  Center = new Vector2( 0.030f, 0.135f), Size = new Vector2(0.195f, 0.258f), GridX = 8,  GridY = 10, SortingOrder = -40, ZOffset =  0.040f, InfluenceBones = new[] { b.Pelvis, b.HindUpperFar, b.HindLowerFar, b.HindFootFar }, Sigma = 0.09f },
                    new PartSpec { Name = "ForeLegFar",  TextureFile = "Baby_ForeLegFar.png",  Center = new Vector2(-0.165f, 0.118f), Size = new Vector2(0.165f, 0.218f), GridX = 8,  GridY = 10, SortingOrder = -30, ZOffset =  0.030f, InfluenceBones = new[] { b.Chest, b.ForeUpperFar, b.ForeLowerFar, b.ForeFootFar }, Sigma = 0.09f },
                    new PartSpec { Name = "Tail",        TextureFile = "Baby_Tail.png",        Center = new Vector2( 0.270f, 0.295f), Size = new Vector2(0.365f, 0.380f), GridX = 14, GridY = 8,  SortingOrder = -20, ZOffset =  0.020f, InfluenceBones = new[] { b.Pelvis, b.Tail01, b.Tail02, b.Tail03, b.TailTip }, Sigma = 0.12f },
                    new PartSpec { Name = "Torso",       TextureFile = "Baby_Torso.png",       Center = new Vector2(-0.015f, 0.318f), Size = new Vector2(0.430f, 0.395f), GridX = 10, GridY = 12, SortingOrder = -10, ZOffset =  0.010f, InfluenceBones = new[] { b.Pelvis, b.Chest, b.NeckBase, b.NeckUpper }, Sigma = 0.15f },
                    new PartSpec { Name = "WingNear",    TextureFile = "Baby_WingNear.png",    Center = new Vector2( 0.175f, 0.410f), Size = new Vector2(0.390f, 0.234f), GridX = 12, GridY = 8,  SortingOrder =   5, ZOffset = -0.005f, InfluenceBones = new[] { b.Chest, b.WingUpperNear, b.WingForeNear, b.WingTipNear }, Sigma = 0.14f },
                    new PartSpec { Name = "HindLegNear", TextureFile = "Baby_HindLegNear.png", Center = new Vector2( 0.110f, 0.136f), Size = new Vector2(0.210f, 0.268f), GridX = 8,  GridY = 10, SortingOrder =  12, ZOffset = -0.012f, InfluenceBones = new[] { b.Pelvis, b.HindUpperNear, b.HindLowerNear, b.HindFootNear }, Sigma = 0.09f },
                    new PartSpec { Name = "ForeLegNear", TextureFile = "Baby_ForeLegNear.png", Center = new Vector2(-0.075f, 0.115f), Size = new Vector2(0.170f, 0.215f), GridX = 8,  GridY = 10, SortingOrder =  16, ZOffset = -0.016f, InfluenceBones = new[] { b.Chest, b.ForeUpperNear, b.ForeLowerNear, b.ForeFootNear }, Sigma = 0.09f },
                    new PartSpec { Name = "Head",        TextureFile = "Baby_Head.png",        Center = new Vector2(-0.095f, 0.640f), Size = new Vector2(0.675f, 0.516f), GridX = 4,  GridY = 4,  SortingOrder =  30, ZOffset = -0.030f, InfluenceBones = new[] { b.Head }, RigidFirstBone = true },
                    new PartSpec { Name = "JawOpen",     TextureFile = "Baby_JawOpen.png",     Center = new Vector2(-0.235f, 0.518f), Size = new Vector2(0.215f, 0.122f), GridX = 4,  GridY = 4,  SortingOrder =  32, ZOffset = -0.032f, InfluenceBones = new[] { b.Jaw }, RigidFirstBone = true },
                    new PartSpec { Name = "EyelidHalf",  TextureFile = "Baby_EyelidHalf.png",  Center = new Vector2(-0.095f, 0.640f), Size = new Vector2(0.675f, 0.516f), GridX = 2,  GridY = 2,  SortingOrder =  34, ZOffset = -0.034f, InfluenceBones = new[] { b.Head }, RigidFirstBone = true },
                    new PartSpec { Name = "EyelidClosed",TextureFile = "Baby_EyelidClosed.png",Center = new Vector2(-0.095f, 0.640f), Size = new Vector2(0.675f, 0.516f), GridX = 2,  GridY = 2,  SortingOrder =  36, ZOffset = -0.036f, InfluenceBones = new[] { b.Head }, RigidFirstBone = true },
                };

                var bodyRenderers = new List<Renderer>();
                Renderer eyeHalf = null, eyeClosed = null;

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
                    if (spec.Name == "EyelidHalf") { eyeHalf = r; r.enabled = false; }
                    if (spec.Name == "EyelidClosed") { eyeClosed = r; r.enabled = false; }
                }

                // Default JawOpen hidden (scale 0) except during Baby_Eat.anim
                b.Jaw.localScale = Vector3.zero;

                Renderer shadowRenderer = CreateAuxQuad("GroundShadow", b.ShadowSocket, Vector3.zero, new Vector3(0.68f, 0.18f, 1f), shadowMat, quadMesh, -60, 0.06f);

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
                    eyeHalf,
                    eyeClosed,
                    null, // Baby never charges fireballs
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

            b.Pelvis = CreateWorldBone(b.Root, "Pelvis", new Vector3(0.06f, 0.24f, 0f));
            b.Chest = CreateWorldBone(b.Pelvis, "Chest", new Vector3(-0.045f, 0.32f, 0f));
            b.NeckBase = CreateWorldBone(b.Chest, "NeckBase", new Vector3(-0.065f, 0.40f, 0f));
            b.NeckUpper = CreateWorldBone(b.NeckBase, "NeckUpper", new Vector3(-0.065f, 0.46f, 0f));
            b.Head = CreateWorldBone(b.NeckUpper, "Head", new Vector3(-0.065f, 0.49f, 0f));
            b.Jaw = CreateWorldBone(b.Head, "Jaw", new Vector3(-0.235f, 0.518f, 0f));
            b.MouthOpen = CreateWorldBone(b.Head, "MouthOpen", new Vector3(-0.235f, 0.518f, 0f));

            b.WingUpperNear = CreateWorldBone(b.Chest, "WingUpper_Near", new Vector3(0.005f, 0.34f, 0f));
            b.WingForeNear = CreateWorldBone(b.WingUpperNear, "WingFore_Near", new Vector3(0.120f, 0.46f, 0f));
            b.WingTipNear = CreateWorldBone(b.WingForeNear, "WingTip_Near", new Vector3(0.310f, 0.49f, 0f));

            b.WingUpperFar = CreateWorldBone(b.Chest, "WingUpper_Far", new Vector3(-0.020f, 0.37f, 0f));
            b.WingForeFar = CreateWorldBone(b.WingUpperFar, "WingFore_Far", new Vector3(0.090f, 0.48f, 0f));
            b.WingTipFar = CreateWorldBone(b.WingForeFar, "WingTip_Far", new Vector3(0.270f, 0.51f, 0f));

            b.Tail01 = CreateWorldBone(b.Pelvis, "Tail01", new Vector3(0.13f, 0.22f, 0f));
            b.Tail02 = CreateWorldBone(b.Tail01, "Tail02", new Vector3(0.25f, 0.19f, 0f));
            b.Tail03 = CreateWorldBone(b.Tail02, "Tail03", new Vector3(0.35f, 0.28f, 0f));
            b.TailTip = CreateWorldBone(b.Tail03, "TailTip", new Vector3(0.40f, 0.44f, 0f));

            b.ForeUpperNear = CreateWorldBone(b.Chest, "ForeUpper_Near", new Vector3(-0.060f, 0.19f, 0f));
            b.ForeLowerNear = CreateWorldBone(b.ForeUpperNear, "ForeLower_Near", new Vector3(-0.080f, 0.10f, 0f));
            b.ForeFootNear = CreateWorldBone(b.ForeLowerNear, "ForeFoot_Near", new Vector3(-0.105f, 0.025f, 0f));

            b.ForeUpperFar = CreateWorldBone(b.Chest, "ForeUpper_Far", new Vector3(-0.150f, 0.19f, 0f));
            b.ForeLowerFar = CreateWorldBone(b.ForeUpperFar, "ForeLower_Far", new Vector3(-0.170f, 0.10f, 0f));
            b.ForeFootFar = CreateWorldBone(b.ForeLowerFar, "ForeFoot_Far", new Vector3(-0.195f, 0.030f, 0f));

            b.HindUpperNear = CreateWorldBone(b.Pelvis, "HindUpper_Near", new Vector3(0.110f, 0.215f, 0f));
            b.HindLowerNear = CreateWorldBone(b.HindUpperNear, "HindLower_Near", new Vector3(0.110f, 0.100f, 0f));
            b.HindFootNear = CreateWorldBone(b.HindLowerNear, "HindFoot_Near", new Vector3(0.080f, 0.025f, 0f));

            b.HindUpperFar = CreateWorldBone(b.Pelvis, "HindUpper_Far", new Vector3(0.030f, 0.215f, 0f));
            b.HindLowerFar = CreateWorldBone(b.HindUpperFar, "HindLower_Far", new Vector3(0.030f, 0.100f, 0f));
            b.HindFootFar = CreateWorldBone(b.HindLowerFar, "HindFoot_Far", new Vector3(0.005f, 0.030f, 0f));

            b.MouthSocket = CreateWorldBone(b.Head, "MouthSocket", new Vector3(-0.34f, 0.54f, 0f));
            b.CenterSocket = CreateWorldBone(b.Chest, "CenterSocket", new Vector3(-0.02f, 0.36f, 0f));
            b.ShadowSocket = CreateWorldBone(b.RigRoot, "ShadowSocket", new Vector3(-0.01f, 0.01f, 0f));
            b.OverheadSocket = CreateWorldBone(b.RigRoot, "OverheadSocket", new Vector3(-0.06f, 1.00f, 0f));

            b.FinalizeIndices();
            return b;
        }

        // =========================================================================
        // SKINNED MESH & NORMALIZED WEIGHT GENERATION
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

            // Precompute local positions of influence bones in RigRoot space (rest pose)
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
                    {
                        weights[idx] = new BoneWeight { boneIndex0 = infIdx[0], weight0 = 1f };
                    }
                    else
                    {
                        weights[idx] = ComputeSmoothBoneWeight(new Vector2(px, py), infPos, infIdx, invTwoSigmaSq);
                    }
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

            // Compute exact bindposes for every bone in AllBones relative to meshTransform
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
        /// Computes normalized C1-smooth multi-bone skin weights along anatomical bone segments
        /// so creases blend smoothly (100/0 -> 75/25 -> 50/50 -> 25/75 -> 0/100) with sum(weights) == 1.
        /// </summary>
        static BoneWeight ComputeSmoothBoneWeight(Vector2 p, Vector2[] bonePos, int[] boneIdx, float invTwoSigmaSq)
        {
            int n = bonePos.Length;
            float[] raw = new float[n];

            for (int i = 0; i < n; i++)
            {
                // Measure shortest distance to segment connecting this bone to its next child in the chain
                float distSq;
                if (i < n - 1)
                {
                    Vector2 a = bonePos[i];
                    Vector2 b = bonePos[i + 1];
                    Vector2 ab = b - a;
                    float lenSq = ab.sqrMagnitude;
                    float proj = lenSq > 1e-6f ? Mathf.Clamp01(Vector2.Dot(p - a, ab) / lenSq) : 0f;
                    // Bias weight toward start of segment so each joint owns its own anatomical segment cleanly
                    Vector2 closest = Vector2.Lerp(a, b, proj * 0.65f);
                    distSq = (p - closest).sqrMagnitude;
                }
                else
                {
                    distSq = (p - bonePos[i]).sqrMagnitude;
                }
                raw[i] = Mathf.Exp(-distSq * invTwoSigmaSq) + 1e-5f;
            }

            // Pick top 4 weights and normalize strictly to 1.0
            int[] order = new int[n];
            for (int i = 0; i < n; i++) order[i] = i;
            Array.Sort(order, (a, b) => raw[b].CompareTo(raw[a]));

            int count = Mathf.Min(4, n);
            float sum = 0f;
            for (int i = 0; i < count; i++) sum += raw[order[i]];

            var bw = new BoneWeight();
            if (count > 0) { bw.boneIndex0 = boneIdx[order[0]]; bw.weight0 = raw[order[0]] / sum; }
            if (count > 1) { bw.boneIndex1 = boneIdx[order[1]]; bw.weight1 = raw[order[1]] / sum; }
            if (count > 2) { bw.boneIndex2 = boneIdx[order[2]]; bw.weight2 = raw[order[2]] / sum; }
            if (count > 3) { bw.boneIndex3 = boneIdx[order[3]]; bw.weight3 = raw[order[3]] / sum; }

            // Re-absorb floating-point remainder into weight0 so sum == 1.0f exactly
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
            // Position bone at exact rigLocalPosition in prefab-unscaled RigRoot space
            Transform rigRoot = parent;
            while (rigRoot.parent != null && rigRoot.name != "RigRoot")
                rigRoot = rigRoot.parent;
            Vector3 worldTarget = rigRoot.TransformPoint(rigLocalPosition);
            go.transform.position = worldTarget;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = Vector3.one;
            return go.transform;
        }

        // =========================================================================
        // ANIMATION CURVE HELPERS & CLIPS (ADULT + BABY)
        // =========================================================================
        const string P_Root = "RigRoot/Root";
        const string P_Pelvis = "RigRoot/Root/Pelvis";
        const string P_Chest = "RigRoot/Root/Pelvis/Chest";
        const string P_NeckBase = "RigRoot/Root/Pelvis/Chest/NeckBase";
        const string P_NeckUpper = "RigRoot/Root/Pelvis/Chest/NeckBase/NeckUpper";
        const string P_Head = "RigRoot/Root/Pelvis/Chest/NeckBase/NeckUpper/Head";
        const string P_Jaw = "RigRoot/Root/Pelvis/Chest/NeckBase/NeckUpper/Head/Jaw";
        const string P_MouthOpen = "RigRoot/Root/Pelvis/Chest/NeckBase/NeckUpper/Head/MouthOpen";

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

        static void SetSineRotZ(AnimationClip clip, string path, float duration, float centerDeg, float ampDeg, float phaseRad = 0f, int samples = 12, float cycles = 1f)
        {
            var curve = new AnimationCurve();
            for (int i = 0; i <= samples; i++)
            {
                float u = (float)i / samples;
                float t = u * duration;
                float angle = u * Mathf.PI * 2f * cycles + phaseRad;
                float val = centerDeg + Mathf.Sin(angle) * ampDeg;
                float slope = Mathf.Cos(angle) * ampDeg * (Mathf.PI * 2f * cycles / duration);
                curve.AddKey(new Keyframe(t, val, slope, slope));
            }
            clip.SetCurve(path, typeof(Transform), "localEulerAnglesRaw.z", curve);
        }

        static void SetPosXY(AnimationClip clip, string path, float duration, Func<float, Vector2> eval, int samples = 12)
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
        }

        static void AddTailWave(AnimationClip clip, float duration, float baseAmp, float baseCenter = 0f, float cycles = 1f)
        {
            // Overlapping follow-through along tail chain (Pelvis -> Tail01 -> Tail02 -> Tail03 -> TailTip)
            SetSineRotZ(clip, P_Tail1, duration, baseCenter, baseAmp, 0.0f, 12, cycles);
            SetSineRotZ(clip, P_Tail2, duration, baseCenter * 0.5f, baseAmp * 1.25f, -0.75f, 12, cycles);
            SetSineRotZ(clip, P_Tail3, duration, 0f, baseAmp * 1.45f, -1.50f, 12, cycles);
            SetSineRotZ(clip, P_TailTip, duration, 0f, baseAmp * 1.65f, -2.25f, 12, cycles);
        }

        static void AddWingFlap(AnimationClip clip, float duration, float upperCenter, float upperAmp, float foreAmp, float tipAmp, float cycles = 1f)
        {
            // Shoulder leads, elbow lags by ~0.75 rad, wingtip trails by ~1.45 rad (organic elastic dragon wingbeat!)
            SetSineRotZ(clip, P_WingUN, duration, upperCenter, upperAmp, 0.0f, 16, cycles);
            SetSineRotZ(clip, P_WingFN, duration, 0f, foreAmp, -0.80f, 16, cycles);
            SetSineRotZ(clip, P_WingTN, duration, 0f, tipAmp, -1.55f, 16, cycles);

            // Far wing slightly offset in phase for rich 3D parallax depth
            SetSineRotZ(clip, P_WingUF, duration, upperCenter + 4f, upperAmp * 0.92f, 0.22f, 16, cycles);
            SetSineRotZ(clip, P_WingFF, duration, 0f, foreAmp * 0.90f, -0.58f, 16, cycles);
            SetSineRotZ(clip, P_WingTF, duration, 0f, tipAmp * 0.90f, -1.32f, 16, cycles);
        }

        static void AddQuadrupedWalkLegs(AnimationClip clip, float duration, float strideAmp, float kneeAmp)
        {
            // Diagonal quadruped gait: ForeNear + HindFar paired, ForeFar + HindNear paired (180 deg offset)
            SetSineRotZ(clip, P_ForeUN, duration, 0f, strideAmp, 0f, 12);
            SetSineRotZ(clip, P_ForeLN, duration, -6f, kneeAmp, -1.2f, 12);
            SetSineRotZ(clip, P_ForeFtN, duration, 4f, kneeAmp * 0.55f, -2.1f, 12);

            SetSineRotZ(clip, P_ForeUF, duration, 0f, strideAmp, Mathf.PI, 12);
            SetSineRotZ(clip, P_ForeLF, duration, -6f, kneeAmp, Mathf.PI - 1.2f, 12);
            SetSineRotZ(clip, P_ForeFtF, duration, 4f, kneeAmp * 0.55f, Mathf.PI - 2.1f, 12);

            SetSineRotZ(clip, P_HindUN, duration, 0f, strideAmp * 0.9f, Mathf.PI, 12);
            SetSineRotZ(clip, P_HindLN, duration, 6f, kneeAmp * 0.85f, Mathf.PI - 1.1f, 12);
            SetSineRotZ(clip, P_HindFtN, duration, -4f, kneeAmp * 0.5f, Mathf.PI - 2.0f, 12);

            SetSineRotZ(clip, P_HindUF, duration, 0f, strideAmp * 0.9f, 0f, 12);
            SetSineRotZ(clip, P_HindLF, duration, 6f, kneeAmp * 0.85f, -1.1f, 12);
            SetSineRotZ(clip, P_HindFtF, duration, -4f, kneeAmp * 0.5f, -2.0f, 12);
        }

        static void SetPlantedLegs(AnimationClip clip, float duration, float hipBias = 0f)
        {
            SetRotZ(clip, P_ForeUN, (0f, hipBias), (duration, hipBias));
            SetRotZ(clip, P_ForeLN, (0f, 0f), (duration, 0f));
            SetRotZ(clip, P_ForeFtN, (0f, 0f), (duration, 0f));
            SetRotZ(clip, P_ForeUF, (0f, hipBias), (duration, hipBias));
            SetRotZ(clip, P_ForeLF, (0f, 0f), (duration, 0f));
            SetRotZ(clip, P_ForeFtF, (0f, 0f), (duration, 0f));
            SetRotZ(clip, P_HindUN, (0f, -hipBias), (duration, -hipBias));
            SetRotZ(clip, P_HindLN, (0f, 0f), (duration, 0f));
            SetRotZ(clip, P_HindFtN, (0f, 0f), (duration, 0f));
            SetRotZ(clip, P_HindUF, (0f, -hipBias), (duration, -hipBias));
            SetRotZ(clip, P_HindLF, (0f, 0f), (duration, 0f));
            SetRotZ(clip, P_HindFtF, (0f, 0f), (duration, 0f));
        }

        static void SetTuckedFlyingLegs(AnimationClip clip, float duration, float amp = 4f)
        {
            // Streamlined aerial tuck backward toward tail (+Z rotates downward-hanging legs toward +X tail!)
            SetSineRotZ(clip, P_ForeUN, duration, 22f, amp, 0.3f, 12);
            SetSineRotZ(clip, P_ForeLN, duration, -18f, amp * 0.7f, -0.4f, 12);
            SetSineRotZ(clip, P_ForeFtN, duration, 12f, amp * 0.5f, -1.0f, 12);

            SetSineRotZ(clip, P_ForeUF, duration, 18f, amp, 0.6f, 12);
            SetSineRotZ(clip, P_ForeLF, duration, -15f, amp * 0.7f, -0.2f, 12);
            SetSineRotZ(clip, P_ForeFtF, duration, 10f, amp * 0.5f, -0.8f, 12);

            SetSineRotZ(clip, P_HindUN, duration, 26f, amp * 1.1f, 0.1f, 12);
            SetSineRotZ(clip, P_HindLN, duration, -16f, amp * 0.8f, -0.6f, 12);
            SetSineRotZ(clip, P_HindFtN, duration, 14f, amp * 0.6f, -1.2f, 12);

            SetSineRotZ(clip, P_HindUF, duration, 22f, amp * 1.1f, 0.4f, 12);
            SetSineRotZ(clip, P_HindLF, duration, -14f, amp * 0.8f, -0.3f, 12);
            SetSineRotZ(clip, P_HindFtF, duration, 12f, amp * 0.6f, -1.0f, 12);
        }

        // =========================================================================
        // ADULT CLIPS & CONTROLLER
        // =========================================================================
        static AnimatorController BuildAdultAnimatorController()
        {
            string dir = RootDir + "/Animations/Adult/";
            AnimationClip idle = BuildAdultIdleClip(dir + "Adult_Idle.anim");
            AnimationClip walk = BuildAdultWalkClip(dir + "Adult_Walk.anim");
            AnimationClip fly = BuildAdultFlyClip(dir + "Adult_Fly.anim");
            AnimationClip eat = BuildAdultEatClip(dir + "Adult_Eat.anim");
            AnimationClip rest = BuildAdultRestClip(dir + "Adult_Rest.anim");
            AnimationClip sleep = BuildAdultSleepClip(dir + "Adult_Sleep.anim");
            AnimationClip combatFly = BuildAdultCombatFlyClip(dir + "Adult_CombatFly.anim");
            AnimationClip combatAttack = BuildAdultCombatAttackClip(dir + "Adult_CombatAttack.anim");

            string ctrlPath = RootDir + "/Controllers/FireDragonAdult.controller";
            if (AssetDatabase.LoadAssetAtPath<AnimatorController>(ctrlPath) != null)
                AssetDatabase.DeleteAsset(ctrlPath);
            AnimatorController ctrl = AnimatorController.CreateAnimatorControllerAtPath(ctrlPath);

            ctrl.AddParameter(FireDragonSpeciesContract.ParamState, AnimatorControllerParameterType.Int);
            ctrl.AddParameter(FireDragonSpeciesContract.ParamMoveSpeed, AnimatorControllerParameterType.Float);
            ctrl.AddParameter(FireDragonSpeciesContract.ParamGrounded, AnimatorControllerParameterType.Bool);
            ctrl.AddParameter(FireDragonSpeciesContract.ParamAttackTrigger, AnimatorControllerParameterType.Trigger);
            ctrl.AddParameter(FireDragonSpeciesContract.ParamAttackCancel, AnimatorControllerParameterType.Trigger);

            AnimatorStateMachine sm = ctrl.layers[0].stateMachine;
            AnimatorState sIdle = AddState(sm, "Idle", idle, new Vector3(260, 0, 0));
            AnimatorState sWalk = AddState(sm, "Walk", walk, new Vector3(260, 70, 0));
            AnimatorState sFly = AddState(sm, "Fly", fly, new Vector3(260, 140, 0));
            AnimatorState sEat = AddState(sm, "Eat", eat, new Vector3(260, 210, 0));
            AnimatorState sRest = AddState(sm, "Rest", rest, new Vector3(260, 280, 0));
            AnimatorState sSleep = AddState(sm, "Sleep", sleep, new Vector3(260, 350, 0));
            AnimatorState sCombatFly = AddState(sm, "CombatFly", combatFly, new Vector3(540, 120, 0));
            AnimatorState sCombatAtk = AddState(sm, "CombatAttack", combatAttack, new Vector3(540, 220, 0));
            sm.defaultState = sIdle;

            AddStateIntTransition(sm, sIdle, (int)DragonVisualState.Idle, 0.16f);
            AddStateIntTransition(sm, sWalk, (int)DragonVisualState.Walk, 0.14f);
            AddStateIntTransition(sm, sFly, (int)DragonVisualState.Fly, 0.16f);
            AddStateIntTransition(sm, sEat, (int)DragonVisualState.Eat, 0.14f);
            AddStateIntTransition(sm, sRest, (int)DragonVisualState.Rest, 0.22f);
            AddStateIntTransition(sm, sSleep, (int)DragonVisualState.Sleep, 0.24f);
            AddStateIntTransition(sm, sCombatFly, (int)DragonVisualState.CombatFly, 0.14f);
            // Drive CombatAttack via State == 7 (and optional AttackTrigger) so State == 6 (CombatFly) never interrupts it!
            AddStateIntTransition(sm, sCombatAtk, (int)DragonVisualState.CombatAttack, 0.08f);

            // Expressive Attack trigger from AnyState -> CombatAttack -> CombatFly (interruptible via AttackCancel!)
            AnimatorStateTransition toAtk = sm.AddAnyStateTransition(sCombatAtk);
            toAtk.hasExitTime = false;
            toAtk.duration = 0.08f;
            toAtk.canTransitionToSelf = false;
            toAtk.interruptionSource = TransitionInterruptionSource.Destination;
            toAtk.orderedInterruption = true;
            toAtk.AddCondition(AnimatorConditionMode.If, 0f, FireDragonSpeciesContract.ParamAttackTrigger);

            // Natural completion back to CombatFly (keeps wings flying smoothly!)
            AnimatorStateTransition atkDone = sCombatAtk.AddTransition(sCombatFly);
            atkDone.hasExitTime = true;
            atkDone.exitTime = 0.94f;
            atkDone.duration = 0.10f;
            atkDone.interruptionSource = TransitionInterruptionSource.Destination;
            atkDone.orderedInterruption = true;

            // Immediate early cancel back to CombatFly (dragon-skeletal-animation.md §3 interrupt rule)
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
            const float d = 2.40f;
            AnimationClip clip = CreateClipAsset(path, true);
            SetPosXY(clip, P_Root, d, u => new Vector2(0f, Mathf.Sin(u * Mathf.PI * 2f) * 0.012f), 12);
            SetSineRotZ(clip, P_Pelvis, d, 0f, 1.4f, 0f);
            SetSineRotZ(clip, P_Chest, d, 0f, 2.8f, -0.35f);
            SetSineRotZ(clip, P_NeckBase, d, 0f, -2.0f, -0.5f);
            SetSineRotZ(clip, P_NeckUpper, d, 0f, -1.6f, -0.8f);
            // Head counter-stabilizes chest breath (dragon-skeletal-animation.md §3)
            SetSineRotZ(clip, P_Head, d, 0f, 2.2f, -1.1f);
            SetRotZ(clip, P_Jaw, (0f, 0f), (d, 0f));
            SetScaleUniform(clip, P_MouthOpen, (0f, 0f), (d, 0f));

            AddWingFlap(clip, d, upperCenter: -2f, upperAmp: 5.5f, foreAmp: 4.0f, tipAmp: 5.0f);
            AddTailWave(clip, d, baseAmp: 4.5f, baseCenter: 0f);
            SetPlantedLegs(clip, d);
            EditorUtility.SetDirty(clip);
            return clip;
        }

        static AnimationClip BuildAdultWalkClip(string path)
        {
            const float d = 0.96f;
            AnimationClip clip = CreateClipAsset(path, true);
            // Double-frequency vertical step bounce
            SetPosXY(clip, P_Root, d, u => new Vector2(0f, Mathf.Abs(Mathf.Sin(u * Mathf.PI * 2f)) * 0.032f), 16);
            SetSineRotZ(clip, P_Pelvis, d, 0f, 3.2f, 0f);
            SetSineRotZ(clip, P_Chest, d, -2f, 4.0f, -0.6f);
            SetSineRotZ(clip, P_NeckBase, d, 3f, 3.5f, -1.0f);
            SetSineRotZ(clip, P_NeckUpper, d, 2f, 2.8f, -1.4f);
            SetSineRotZ(clip, P_Head, d, -3f, 3.8f, -1.8f);
            SetRotZ(clip, P_Jaw, (0f, 0f), (d, 0f));
            SetScaleUniform(clip, P_MouthOpen, (0f, 0f), (d, 0f));

            AddWingFlap(clip, d, upperCenter: -4f, upperAmp: 7.5f, foreAmp: 5.5f, tipAmp: 6.5f, cycles: 2f);
            AddTailWave(clip, d, baseAmp: 7.0f, baseCenter: 2f);
            AddQuadrupedWalkLegs(clip, d, strideAmp: 17f, kneeAmp: 14f);
            EditorUtility.SetDirty(clip);
            return clip;
        }

        static AnimationClip BuildAdultFlyClip(string path)
        {
            const float d = 0.80f;
            AnimationClip clip = CreateClipAsset(path, true);
            // Elevated aerial flight with smooth aerodynamic hover bob lagged behind downstroke
            SetPosXY(clip, P_Root, d, u => new Vector2(0f, 0.24f + Mathf.Sin(u * Mathf.PI * 2f - 0.95f) * 0.068f), 16);
            SetSineRotZ(clip, P_Pelvis, d, 6f, 4.2f, -0.6f);
            SetSineRotZ(clip, P_Chest, d, 4f, 4.8f, -0.8f);
            SetSineRotZ(clip, P_NeckBase, d, -4f, 3.2f, -1.2f);
            SetSineRotZ(clip, P_NeckUpper, d, -2f, 2.5f, -1.5f);
            SetSineRotZ(clip, P_Head, d, -3f, 3.0f, -1.8f);
            SetRotZ(clip, P_Jaw, (0f, 0f), (d, 0f));
            SetScaleUniform(clip, P_MouthOpen, (0f, 0f), (d, 0f));

            AddWingFlap(clip, d, upperCenter: -4f, upperAmp: 28f, foreAmp: 20f, tipAmp: 22f);
            AddTailWave(clip, d, baseAmp: 8.5f, baseCenter: -4f);
            SetTuckedFlyingLegs(clip, d, amp: 5f);
            EditorUtility.SetDirty(clip);
            return clip;
        }

        static AnimationClip BuildAdultEatClip(string path)
        {
            const float d = 1.30f;
            AnimationClip clip = CreateClipAsset(path, true);
            SetPosXY(clip, P_Root, d, u => new Vector2(-Mathf.Sin(u * Mathf.PI) * 0.03f, -Mathf.Sin(u * Mathf.PI) * 0.025f), 14);
            SetRotZ(clip, P_Pelvis, (0f, 0f), (0.30f, 4f), (0.75f, 3f), (d, 0f));
            SetRotZ(clip, P_Chest, (0f, 0f), (0.28f, 10f), (0.62f, 6f), (0.92f, 8f), (d, 0f));
            SetRotZ(clip, P_NeckBase, (0f, 0f), (0.25f, 14f), (0.58f, 6f), (0.88f, 11f), (d, 0f));
            SetRotZ(clip, P_NeckUpper, (0f, 0f), (0.25f, 10f), (0.58f, 4f), (0.88f, 8f), (d, 0f));
            SetRotZ(clip, P_Head, (0f, 0f), (0.22f, 8f), (0.45f, -6f), (0.72f, 6f), (0.98f, -4f), (d, 0f));
            // Happy double chomp! (+Z opens jaw downward + expands visible open mouth interior!)
            SetRotZ(clip, P_Jaw, (0f, 0f), (0.20f, 28f), (0.38f, 2f), (0.62f, 24f), (0.84f, 1f), (1.06f, 16f), (d, 0f));
            SetScaleUniform(clip, P_MouthOpen, (0f, 0f), (0.20f, 0.95f), (0.38f, 0.05f), (0.62f, 0.85f), (0.84f, 0.05f), (1.06f, 0.60f), (d, 0f));

            AddWingFlap(clip, d, upperCenter: 2f, upperAmp: 9f, foreAmp: 7f, tipAmp: 8f, cycles: 2f);
            AddTailWave(clip, d, baseAmp: 9f, baseCenter: 4f, cycles: 2f);
            SetPlantedLegs(clip, d);
            EditorUtility.SetDirty(clip);
            return clip;
        }

        static AnimationClip BuildAdultRestClip(string path)
        {
            const float d = 2.80f;
            AnimationClip clip = CreateClipAsset(path, true);
            // Cozy crouched resting pose close to ground
            SetPosXY(clip, P_Root, d, u => new Vector2(0f, -0.115f + Mathf.Sin(u * Mathf.PI * 2f) * 0.009f), 12);
            SetSineRotZ(clip, P_Pelvis, d, -4f, 1.2f);
            SetSineRotZ(clip, P_Chest, d, 5f, 2.0f, -0.3f);
            SetSineRotZ(clip, P_NeckBase, d, 7f, 1.5f, -0.6f);
            SetSineRotZ(clip, P_NeckUpper, d, 6f, 1.2f, -0.9f);
            SetSineRotZ(clip, P_Head, d, -3f, 1.5f, -1.1f);
            SetRotZ(clip, P_Jaw, (0f, 0f), (d, 0f));
            SetScaleUniform(clip, P_MouthOpen, (0f, 0f), (d, 0f));

            // Wings folded warmly along back
            SetSineRotZ(clip, P_WingUN, d, -22f, 2.2f);
            SetSineRotZ(clip, P_WingFN, d, -14f, 1.5f, -0.6f);
            SetSineRotZ(clip, P_WingTN, d, -10f, 1.5f, -1.2f);
            SetSineRotZ(clip, P_WingUF, d, -18f, 2.0f, 0.2f);
            SetSineRotZ(clip, P_WingFF, d, -12f, 1.4f, -0.4f);
            SetSineRotZ(clip, P_WingTF, d, -8f, 1.4f, -1.0f);

            // Curled comfortable tail
            AddTailWave(clip, d, baseAmp: 2.5f, baseCenter: -12f);

            // Folded tucked legs under resting body
            SetRotZ(clip, P_ForeUN, (0f, -26f), (d, -26f));
            SetRotZ(clip, P_ForeLN, (0f, 34f), (d, 34f));
            SetRotZ(clip, P_ForeFtN, (0f, -8f), (d, -8f));
            SetRotZ(clip, P_ForeUF, (0f, -24f), (d, -24f));
            SetRotZ(clip, P_ForeLF, (0f, 30f), (d, 30f));
            SetRotZ(clip, P_ForeFtF, (0f, -6f), (d, -6f));
            SetRotZ(clip, P_HindUN, (0f, -28f), (d, -28f));
            SetRotZ(clip, P_HindLN, (0f, 36f), (d, 36f));
            SetRotZ(clip, P_HindFtN, (0f, -8f), (d, -8f));
            SetRotZ(clip, P_HindUF, (0f, -24f), (d, -24f));
            SetRotZ(clip, P_HindLF, (0f, 32f), (d, 32f));
            SetRotZ(clip, P_HindFtF, (0f, -8f), (d, -8f));
            EditorUtility.SetDirty(clip);
            return clip;
        }

        static AnimationClip BuildAdultSleepClip(string path)
        {
            const float d = 3.60f;
            AnimationClip clip = CreateClipAsset(path, true);
            SetPosXY(clip, P_Root, d, u => new Vector2(0f, -0.145f + Mathf.Sin(u * Mathf.PI * 2f) * 0.011f), 12);
            SetSineRotZ(clip, P_Pelvis, d, -6f, 1.4f);
            SetSineRotZ(clip, P_Chest, d, 7f, 2.6f, -0.3f);
            SetSineRotZ(clip, P_NeckBase, d, 10f, 1.8f, -0.7f);
            SetSineRotZ(clip, P_NeckUpper, d, 9f, 1.5f, -1.0f);
            SetSineRotZ(clip, P_Head, d, -4f, 1.8f, -1.3f);
            SetRotZ(clip, P_Jaw, (0f, 0f), (d, 0f));
            SetScaleUniform(clip, P_MouthOpen, (0f, 0f), (d, 0f));

            SetSineRotZ(clip, P_WingUN, d, -28f, 1.8f);
            SetSineRotZ(clip, P_WingFN, d, -18f, 1.2f, -0.6f);
            SetSineRotZ(clip, P_WingTN, d, -14f, 1.2f, -1.2f);
            SetSineRotZ(clip, P_WingUF, d, -24f, 1.6f, 0.2f);
            SetSineRotZ(clip, P_WingFF, d, -16f, 1.1f, -0.4f);
            SetSineRotZ(clip, P_WingTF, d, -12f, 1.1f, -1.0f);

            AddTailWave(clip, d, baseAmp: 1.8f, baseCenter: -16f);

            SetRotZ(clip, P_ForeUN, (0f, -32f), (d, -32f));
            SetRotZ(clip, P_ForeLN, (0f, 40f), (d, 40f));
            SetRotZ(clip, P_ForeFtN, (0f, -8f), (d, -8f));
            SetRotZ(clip, P_ForeUF, (0f, -28f), (d, -28f));
            SetRotZ(clip, P_ForeLF, (0f, 36f), (d, 36f));
            SetRotZ(clip, P_ForeFtF, (0f, -8f), (d, -8f));
            SetRotZ(clip, P_HindUN, (0f, -34f), (d, -34f));
            SetRotZ(clip, P_HindLN, (0f, 42f), (d, 42f));
            SetRotZ(clip, P_HindFtN, (0f, -8f), (d, -8f));
            SetRotZ(clip, P_HindUF, (0f, -30f), (d, -30f));
            SetRotZ(clip, P_HindLF, (0f, 38f), (d, 38f));
            SetRotZ(clip, P_HindFtF, (0f, -8f), (d, -8f));
            EditorUtility.SetDirty(clip);
            return clip;
        }

        static AnimationClip BuildAdultCombatFlyClip(string path)
        {
            const float d = 0.68f;
            AnimationClip clip = CreateClipAsset(path, true);
            // Energetic aerial battle hover (GDB §9.2: Fire Adult is ALWAYS flying in battle!)
            SetPosXY(clip, P_Root, d, u => new Vector2(0f, 0.30f + Mathf.Sin(u * Mathf.PI * 2f - 0.9f) * 0.072f), 16);
            SetSineRotZ(clip, P_Pelvis, d, 8f, 4.5f, -0.5f);
            SetSineRotZ(clip, P_Chest, d, 6f, 5.2f, -0.8f);
            SetSineRotZ(clip, P_NeckBase, d, -5f, 3.6f, -1.1f);
            SetSineRotZ(clip, P_NeckUpper, d, -3f, 2.8f, -1.4f);
            SetSineRotZ(clip, P_Head, d, -2f, 2.6f, -1.7f);
            SetRotZ(clip, P_Jaw, (0f, 2f), (d * 0.5f, 5f), (d, 2f));
            SetScaleUniform(clip, P_MouthOpen, (0f, 0f), (d, 0f));

            AddWingFlap(clip, d, upperCenter: -2f, upperAmp: 31f, foreAmp: 22f, tipAmp: 24f);
            AddTailWave(clip, d, baseAmp: 10.5f, baseCenter: -5f);
            SetTuckedFlyingLegs(clip, d, amp: 6f);
            EditorUtility.SetDirty(clip);
            return clip;
        }

        /// <summary>
        /// Expressive Attack 4.6c (GDB §9.5):
        /// 1. Anticipation coil back (0.00-0.22s)
        /// 2. Visual forward lunge on Root only (prefab logic position untouched!) (0.22-0.46s)
        /// 3. Head aims toward target + Jaw opens wide (+32 deg, throat sealed!) (0.24-0.52s)
        /// 4. Fireball launches from MouthSocket at t = 0.456s (0.48 normalized) with crisp recoil
        /// 5. Smooth follow-through & return to CombatFly pose while wings keep flapping continuously!
        /// </summary>
        static AnimationClip BuildAdultCombatAttackClip(string path)
        {
            const float d = FireDragonSpeciesContract.AdultAttackClipDuration; // 0.95s
            AnimationClip clip = CreateClipAsset(path, false);

            // Purely visual Root coil-back -> forward lunge -> recoil -> settle back to CombatFly height (0.30)
            SetPosXY(clip, P_Root, d, u =>
            {
                float x;
                if (u < 0.24f) x = Mathf.SmoothStep(0f, 0.085f, u / 0.24f);          // Coil back (+X away from Left target)
                else if (u < 0.48f) x = Mathf.SmoothStep(0.085f, -0.145f, (u - 0.24f) / 0.24f); // Visual forward lunge (-X)
                else if (u < 0.62f) x = Mathf.SmoothStep(-0.145f, -0.055f, (u - 0.48f) / 0.14f); // Crisp launch recoil
                else x = Mathf.SmoothStep(-0.055f, 0f, (u - 0.62f) / 0.38f);         // Smooth recovery

                float y = 0.30f + Mathf.Sin(u * Mathf.PI * 2f * 1.5f - 0.8f) * 0.055f;
                if (u < 0.24f) y += Mathf.SmoothStep(0f, 0.04f, u / 0.24f);
                else if (u < 0.48f) y += Mathf.SmoothStep(0.04f, -0.03f, (u - 0.24f) / 0.24f);
                else y += Mathf.SmoothStep(-0.03f, 0f, (u - 0.48f) / 0.52f);

                return new Vector2(x, y);
            }, 20);

            // Purely visual forward lunge on Pelvis/Chest, counter-stabilized through Neck/Head
            // so the dragon keeps its eyes & MouthSocket locked level toward the enemy target!
            SetRotZ(clip, P_Pelvis,    (0f, 5f),  (0.22f, -4f), (0.45f, 8f),  (0.58f, 6f),  (d, 5f));
            SetRotZ(clip, P_Chest,     (0f, 4f),  (0.22f, -6f), (0.45f, 9f),  (0.58f, 5f),  (d, 4f));
            SetRotZ(clip, P_NeckBase,  (0f, -3f), (0.22f, -4f), (0.45f, 1f),  (0.58f, -2f), (d, -3f));
            SetRotZ(clip, P_NeckUpper, (0f, -3f), (0.22f, 4f),  (0.45f, -7f), (0.58f, -4f), (d, -3f));
            SetRotZ(clip, P_Head,      (0f, -3f), (0.22f, 8f),  (0.45f, -11f),(0.55f, -15f),(0.74f, -5f), (d, -3f));

            // Jaw opens dramatically at peak launch (+35 deg) & reveals vivid fiery open-mouth cavity!
            SetRotZ(clip, P_Jaw,
                (0.00f, 2f),
                (0.16f, 14f),
                (0.32f, 28f),
                (0.46f, 35f), // Launch peak!
                (0.58f, 26f),
                (0.76f, 6f),
                (d,     2f));
            SetScaleUniform(clip, P_MouthOpen,
                (0.00f, 0.00f),
                (0.14f, 0.35f),
                (0.30f, 0.90f),
                (0.46f, 1.12f), // Wide open fiery roar at launch!
                (0.60f, 0.80f),
                (0.76f, 0.12f),
                (d,     0.00f));

            // GDB §9.5 MANDATORY: Both wings KEEP FLAPPING vigorously throughout the entire attack!
            AddWingFlap(clip, d, upperCenter: -2f, upperAmp: 33f, foreAmp: 23f, tipAmp: 25f, cycles: 1.5f);

            // Counter-whipping tail adds dynamic weight to the lunge & recoil
            AddTailWave(clip, d, baseAmp: 13f, baseCenter: -6f, cycles: 1.5f);
            SetTuckedFlyingLegs(clip, d, amp: 7f);

            EditorUtility.SetDirty(clip);
            return clip;
        }

        // =========================================================================
        // BABY CLIPS & CONTROLLER (STRICTLY ZERO COMBAT STATES — GDB §5.1 / §9.5 / §12.3!)
        // =========================================================================
        static AnimatorController BuildBabyAnimatorController()
        {
            string dir = RootDir + "/Animations/Baby/";
            AnimationClip idle = BuildBabyIdleClip(dir + "Baby_Idle.anim");
            AnimationClip walk = BuildBabyWalkClip(dir + "Baby_Walk.anim");
            AnimationClip fly = BuildBabyFlyClip(dir + "Baby_Fly.anim");
            AnimationClip eat = BuildBabyEatClip(dir + "Baby_Eat.anim");
            AnimationClip rest = BuildBabyRestClip(dir + "Baby_Rest.anim");
            AnimationClip sleep = BuildBabySleepClip(dir + "Baby_Sleep.anim");

            string ctrlPath = RootDir + "/Controllers/FireDragonBaby.controller";
            if (AssetDatabase.LoadAssetAtPath<AnimatorController>(ctrlPath) != null)
                AssetDatabase.DeleteAsset(ctrlPath);
            AnimatorController ctrl = AnimatorController.CreateAnimatorControllerAtPath(ctrlPath);

            ctrl.AddParameter(FireDragonSpeciesContract.ParamState, AnimatorControllerParameterType.Int);
            ctrl.AddParameter(FireDragonSpeciesContract.ParamMoveSpeed, AnimatorControllerParameterType.Float);
            ctrl.AddParameter(FireDragonSpeciesContract.ParamGrounded, AnimatorControllerParameterType.Bool);
            // Intentionally NO AttackTrigger / CombatAttack / CombatFly state on Baby!

            AnimatorStateMachine sm = ctrl.layers[0].stateMachine;
            AnimatorState sIdle = AddState(sm, "Idle", idle, new Vector3(260, 0, 0));
            AnimatorState sWalk = AddState(sm, "Walk", walk, new Vector3(260, 70, 0));
            AnimatorState sFly = AddState(sm, "Fly", fly, new Vector3(260, 140, 0));
            AnimatorState sEat = AddState(sm, "Eat", eat, new Vector3(260, 210, 0));
            AnimatorState sRest = AddState(sm, "Rest", rest, new Vector3(260, 280, 0));
            AnimatorState sSleep = AddState(sm, "Sleep", sleep, new Vector3(260, 350, 0));
            sm.defaultState = sIdle;

            AddStateIntTransition(sm, sIdle, (int)DragonVisualState.Idle, 0.16f);
            AddStateIntTransition(sm, sWalk, (int)DragonVisualState.Walk, 0.12f);
            AddStateIntTransition(sm, sFly, (int)DragonVisualState.Fly, 0.14f);
            AddStateIntTransition(sm, sEat, (int)DragonVisualState.Eat, 0.12f);
            AddStateIntTransition(sm, sRest, (int)DragonVisualState.Rest, 0.22f);
            AddStateIntTransition(sm, sSleep, (int)DragonVisualState.Sleep, 0.24f);

            EditorUtility.SetDirty(ctrl);
            return ctrl;
        }

        static AnimationClip BuildBabyIdleClip(string path)
        {
            const float d = 2.00f;
            AnimationClip clip = CreateClipAsset(path, true);
            // Bouncy cheerful baby breath + curious head tilt
            SetPosXY(clip, P_Root, d, u => new Vector2(0f, Mathf.Sin(u * Mathf.PI * 2f) * 0.015f), 12);
            SetSineRotZ(clip, P_Pelvis, d, 0f, 1.8f);
            SetSineRotZ(clip, P_Chest, d, 0f, 3.2f, -0.3f);
            SetSineRotZ(clip, P_NeckBase, d, 0f, -2.0f, -0.5f);
            SetSineRotZ(clip, P_NeckUpper, d, 0f, -1.6f, -0.8f);
            SetSineRotZ(clip, P_Head, d, 0f, 4.5f, -1.0f);
            SetScaleUniform(clip, P_Jaw, (0f, 0f), (d, 0f));

            AddWingFlap(clip, d, upperCenter: -1f, upperAmp: 7.5f, foreAmp: 5.5f, tipAmp: 6.5f);
            AddTailWave(clip, d, baseAmp: 7.5f, baseCenter: 2f, cycles: 2f);
            SetPlantedLegs(clip, d);
            EditorUtility.SetDirty(clip);
            return clip;
        }

        static AnimationClip BuildBabyWalkClip(string path)
        {
            const float d = 0.76f;
            AnimationClip clip = CreateClipAsset(path, true);
            SetPosXY(clip, P_Root, d, u => new Vector2(0f, Mathf.Abs(Mathf.Sin(u * Mathf.PI * 2f)) * 0.040f), 16);
            SetSineRotZ(clip, P_Pelvis, d, 0f, 4.2f);
            SetSineRotZ(clip, P_Chest, d, -2f, 5.0f, -0.5f);
            SetSineRotZ(clip, P_NeckBase, d, 2f, 3.5f, -0.9f);
            SetSineRotZ(clip, P_NeckUpper, d, 2f, 2.5f, -1.2f);
            SetSineRotZ(clip, P_Head, d, -2f, 6.0f, -1.5f);
            SetScaleUniform(clip, P_Jaw, (0f, 0f), (d, 0f));

            AddWingFlap(clip, d, upperCenter: 2f, upperAmp: 12f, foreAmp: 8f, tipAmp: 10f, cycles: 2f);
            AddTailWave(clip, d, baseAmp: 10f, baseCenter: 4f, cycles: 2f);
            AddQuadrupedWalkLegs(clip, d, strideAmp: 20f, kneeAmp: 15f);
            EditorUtility.SetDirty(clip);
            return clip;
        }

        static AnimationClip BuildBabyFlyClip(string path)
        {
            const float d = 0.56f;
            AnimationClip clip = CreateClipAsset(path, true);
            // Faster energetic fluttering mini-wing beat!
            SetPosXY(clip, P_Root, d, u => new Vector2(0f, 0.22f + Mathf.Sin(u * Mathf.PI * 2f - 0.85f) * 0.058f), 16);
            SetSineRotZ(clip, P_Pelvis, d, 8f, 5.0f, -0.5f);
            SetSineRotZ(clip, P_Chest, d, 5f, 5.5f, -0.8f);
            SetSineRotZ(clip, P_NeckBase, d, -3f, 3.2f, -1.1f);
            SetSineRotZ(clip, P_NeckUpper, d, -2f, 2.5f, -1.4f);
            SetSineRotZ(clip, P_Head, d, -4f, 4.2f, -1.6f);
            SetScaleUniform(clip, P_Jaw, (0f, 0f), (d, 0f));

            AddWingFlap(clip, d, upperCenter: 2f, upperAmp: 34f, foreAmp: 22f, tipAmp: 24f);
            AddTailWave(clip, d, baseAmp: 11f, baseCenter: -3f);
            SetTuckedFlyingLegs(clip, d, amp: 8f);
            EditorUtility.SetDirty(clip);
            return clip;
        }

        static AnimationClip BuildBabyEatClip(string path)
        {
            const float d = 1.15f;
            AnimationClip clip = CreateClipAsset(path, true);
            SetPosXY(clip, P_Root, d, u => new Vector2(-Mathf.Sin(u * Mathf.PI) * 0.025f, Mathf.Abs(Mathf.Sin(u * Mathf.PI * 2f)) * 0.018f), 14);
            SetRotZ(clip, P_Pelvis, (0f, 0f), (0.28f, 5f), (0.72f, 4f), (d, 0f));
            SetRotZ(clip, P_Chest, (0f, 0f), (0.25f, 9f), (0.60f, 5f), (0.86f, 8f), (d, 0f));
            SetRotZ(clip, P_NeckBase, (0f, 0f), (0.24f, 10f), (0.56f, 4f), (0.84f, 9f), (d, 0f));
            SetRotZ(clip, P_NeckUpper, (0f, 0f), (0.24f, 8f), (0.56f, 3f), (0.84f, 7f), (d, 0f));
            SetRotZ(clip, P_Head, (0f, 0f), (0.20f, 9f), (0.44f, -6f), (0.68f, 8f), (0.92f, -5f), (d, 0f));
            // Cute animated open-mouth munch overlay!
            SetScaleUniform(clip, P_Jaw,
                (0.00f, 0.0f),
                (0.18f, 1.0f),
                (0.36f, 0.15f),
                (0.58f, 0.95f),
                (0.78f, 0.10f),
                (0.96f, 0.70f),
                (d,     0.0f));

            AddWingFlap(clip, d, upperCenter: 4f, upperAmp: 14f, foreAmp: 10f, tipAmp: 12f, cycles: 2f);
            AddTailWave(clip, d, baseAmp: 12f, baseCenter: 6f, cycles: 3f);
            SetPlantedLegs(clip, d);
            EditorUtility.SetDirty(clip);
            return clip;
        }

        static AnimationClip BuildBabyRestClip(string path)
        {
            const float d = 2.60f;
            AnimationClip clip = CreateClipAsset(path, true);
            SetPosXY(clip, P_Root, d, u => new Vector2(0f, -0.095f + Mathf.Sin(u * Mathf.PI * 2f) * 0.009f), 12);
            SetSineRotZ(clip, P_Pelvis, d, -5f, 1.2f);
            SetSineRotZ(clip, P_Chest, d, 8f, 2.2f, -0.3f);
            SetSineRotZ(clip, P_NeckBase, d, 12f, 1.8f, -0.6f);
            SetSineRotZ(clip, P_NeckUpper, d, 8f, 1.4f, -0.9f);
            SetSineRotZ(clip, P_Head, d, -6f, 1.8f, -1.1f);
            SetScaleUniform(clip, P_Jaw, (0f, 0f), (d, 0f));

            SetSineRotZ(clip, P_WingUN, d, -18f, 2.0f);
            SetSineRotZ(clip, P_WingFN, d, -12f, 1.5f, -0.6f);
            SetSineRotZ(clip, P_WingTN, d, -8f, 1.5f, -1.2f);
            SetSineRotZ(clip, P_WingUF, d, -15f, 1.8f, 0.2f);
            SetSineRotZ(clip, P_WingFF, d, -10f, 1.4f, -0.4f);
            SetSineRotZ(clip, P_WingTF, d, -6f, 1.4f, -1.0f);

            AddTailWave(clip, d, baseAmp: 3.0f, baseCenter: -10f);

            SetRotZ(clip, P_ForeUN, (0f, -24f), (d, -24f));
            SetRotZ(clip, P_ForeLN, (0f, 30f), (d, 30f));
            SetRotZ(clip, P_ForeFtN, (0f, -6f), (d, -6f));
            SetRotZ(clip, P_ForeUF, (0f, -22f), (d, -22f));
            SetRotZ(clip, P_ForeLF, (0f, 28f), (d, 28f));
            SetRotZ(clip, P_ForeFtF, (0f, -6f), (d, -6f));
            SetRotZ(clip, P_HindUN, (0f, -24f), (d, -24f));
            SetRotZ(clip, P_HindLN, (0f, 30f), (d, 30f));
            SetRotZ(clip, P_HindFtN, (0f, -6f), (d, -6f));
            SetRotZ(clip, P_HindUF, (0f, -22f), (d, -22f));
            SetRotZ(clip, P_HindLF, (0f, 28f), (d, 28f));
            SetRotZ(clip, P_HindFtF, (0f, -6f), (d, -6f));
            EditorUtility.SetDirty(clip);
            return clip;
        }

        static AnimationClip BuildBabySleepClip(string path)
        {
            const float d = 3.40f;
            AnimationClip clip = CreateClipAsset(path, true);
            SetPosXY(clip, P_Root, d, u => new Vector2(0f, -0.120f + Mathf.Sin(u * Mathf.PI * 2f) * 0.011f), 12);
            SetSineRotZ(clip, P_Pelvis, d, -7f, 1.6f);
            SetSineRotZ(clip, P_Chest, d, 11f, 3.0f, -0.3f);
            SetSineRotZ(clip, P_NeckBase, d, 16f, 2.2f, -0.7f);
            SetSineRotZ(clip, P_NeckUpper, d, 12f, 1.8f, -1.0f);
            SetSineRotZ(clip, P_Head, d, -10f, 2.2f, -1.3f);
            SetScaleUniform(clip, P_Jaw, (0f, 0f), (d, 0f));

            SetSineRotZ(clip, P_WingUN, d, -24f, 1.6f);
            SetSineRotZ(clip, P_WingFN, d, -16f, 1.2f, -0.6f);
            SetSineRotZ(clip, P_WingTN, d, -12f, 1.2f, -1.2f);
            SetSineRotZ(clip, P_WingUF, d, -20f, 1.4f, 0.2f);
            SetSineRotZ(clip, P_WingFF, d, -14f, 1.1f, -0.4f);
            SetSineRotZ(clip, P_WingTF, d, -10f, 1.1f, -1.0f);

            AddTailWave(clip, d, baseAmp: 2.0f, baseCenter: -14f);

            SetRotZ(clip, P_ForeUN, (0f, -30f), (d, -30f));
            SetRotZ(clip, P_ForeLN, (0f, 36f), (d, 36f));
            SetRotZ(clip, P_ForeFtN, (0f, -6f), (d, -6f));
            SetRotZ(clip, P_ForeUF, (0f, -26f), (d, -26f));
            SetRotZ(clip, P_ForeLF, (0f, 32f), (d, 32f));
            SetRotZ(clip, P_ForeFtF, (0f, -6f), (d, -6f));
            SetRotZ(clip, P_HindUN, (0f, -30f), (d, -30f));
            SetRotZ(clip, P_HindLN, (0f, 36f), (d, 36f));
            SetRotZ(clip, P_HindFtN, (0f, -6f), (d, -6f));
            SetRotZ(clip, P_HindUF, (0f, -26f), (d, -26f));
            SetRotZ(clip, P_HindLF, (0f, 32f), (d, 32f));
            SetRotZ(clip, P_HindFtF, (0f, -6f), (d, -6f));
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

        // =========================================================================
        // PREVIEW & QA SCENE
        // =========================================================================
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
