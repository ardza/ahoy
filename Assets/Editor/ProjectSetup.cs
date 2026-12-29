using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace Ahoy.EditorTools
{
    /// <summary>
    /// Gets a fresh checkout ready to play: pipeline, quality levels, colour space, the one scene.
    /// Runs by itself the first time the project opens; run it again any time from Ahoy > Set up project.
    /// </summary>
    [InitializeOnLoad]
    static class ProjectSetup
    {
        const string Folder = "Assets/Settings", PipelinePath = Folder + "/Ahoy URP.asset", FullPath = Folder + "/Ahoy Renderer.asset", LitePath = Folder + "/Ahoy Renderer Lite.asset";
        public const string ScenePath = "Assets/Scenes/Ship.unity";
        const int Version = 1;
        static readonly string[] Levels = { "Low", "Medium", "High", "Ultra" };

        static ProjectSetup() => EditorApplication.delayCall += FirstOpen;

        static void FirstOpen()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (EditorApplication.isCompiling || EditorApplication.isUpdating) { EditorApplication.delayCall += FirstOpen; return; }
            if (IsReady()) return;
            Run();
        }

        static bool IsReady()
        {
            var a = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PipelinePath);
            return a != null && GraphicsSettings.defaultRenderPipeline == a && File.Exists(ScenePath) && AssetImporter.GetAtPath(PipelinePath).userData == "v" + Version;
        }

        [MenuItem("Ahoy/Set up project", priority = 0)]
        static void Run()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogWarning("Ahoy: stop playing before setting up the project."); return; }
            Directory.CreateDirectory(Folder);
            Directory.CreateDirectory("Assets/Scenes");
            AssetDatabase.Refresh();

            var full = Renderer(FullPath, true);
            var lite = Renderer(LitePath, false);
            var pipeline = Pipeline(full, lite);
            GraphicsSettings.defaultRenderPipeline = pipeline;
            QualityLevels(pipeline);
            Player();
            AssetDatabase.SaveAssets();
            Scene();
            var importer = AssetImporter.GetAtPath(PipelinePath);
            importer.userData = "v" + Version;
            importer.SaveAndReimport();
            Debug.Log("Ahoy: project is set up. Press Play.");
        }

        static UniversalRendererData Renderer(string path, bool occlusion)
        {
            var r = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(path);
            if (r == null)
            {
                r = ScriptableObject.CreateInstance<UniversalRendererData>();
                AssetDatabase.CreateAsset(r, path);
                ResourceReloader.ReloadAllNullIn(r, UniversalRenderPipelineAsset.packagePath);
            }
            r.renderingMode = RenderingMode.ForwardPlus;          // many small lamps, no per-object limit
            r.depthPrimingMode = DepthPrimingMode.Disabled;
            r.copyDepthMode = CopyDepthMode.AfterOpaques;         // the sea reads what is behind it
            r.intermediateTextureMode = IntermediateTextureMode.Always;
            r.shadowTransparentReceive = true;                    // the sea takes the ship's shadow
            if (r.postProcessData == null) r.postProcessData = AssetDatabase.LoadAssetAtPath<PostProcessData>(UniversalRenderPipelineAsset.packagePath + "/Runtime/Data/PostProcessData.asset");
            if (occlusion) AddOcclusion(r, path);
            r.SetDirty();
            EditorUtility.SetDirty(r);
            return r;
        }

        static void AddOcclusion(UniversalRendererData r, string path)
        {
            ScreenSpaceAmbientOcclusion f = null;
            foreach (var each in r.rendererFeatures) if (each is ScreenSpaceAmbientOcclusion s) f = s;
            if (f == null)
            {
                f = ScriptableObject.CreateInstance<ScreenSpaceAmbientOcclusion>();
                f.name = "Contact shading";
                AssetDatabase.AddObjectToAsset(f, path);
                r.rendererFeatures.Add(f);
                AssetDatabase.TryGetGUIDAndLocalFileIdentifier(f, out string _, out long id);
                var map = new SerializedObject(r);
                var list = map.FindProperty("m_RendererFeatureMap");
                if (list != null)
                {
                    list.arraySize = r.rendererFeatures.Count;
                    list.GetArrayElementAtIndex(list.arraySize - 1).longValue = id;
                    map.ApplyModifiedPropertiesWithoutUndo();
                }
            }
            var so = new SerializedObject(f);
            Set(so, "m_Settings.AOMethod", 0);                    // blue noise
            Set(so, "m_Settings.Downsample", true);
            Set(so, "m_Settings.AfterOpaque", false);
            Set(so, "m_Settings.Source", 1);                      // depth and normals
            Set(so, "m_Settings.Intensity", 1.5f);
            Set(so, "m_Settings.DirectLightingStrength", 0.2f);
            Set(so, "m_Settings.Radius", 0.32f);
            Set(so, "m_Settings.Samples", 1);                     // medium
            Set(so, "m_Settings.BlurQuality", 0);                 // high
            Set(so, "m_Settings.Falloff", 90f);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(f);
        }

        static UniversalRenderPipelineAsset Pipeline(UniversalRendererData full, UniversalRendererData lite)
        {
            var a = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PipelinePath);
            if (a == null)
            {
                a = UniversalRenderPipelineAsset.Create(full);
                AssetDatabase.CreateAsset(a, PipelinePath);
            }
            // LookSettings scales several of these at run time; the values here are the High level.
            a.supportsHDR = true;
            a.hdrColorBufferPrecision = HDRColorBufferPrecision._64Bits;
            a.msaaSampleCount = 4;
            a.renderScale = 1f;
            a.supportsCameraDepthTexture = true;
            a.supportsCameraOpaqueTexture = true;
            a.colorGradingMode = ColorGradingMode.HighDynamicRange;
            a.colorGradingLutSize = 32;
            a.mainLightShadowmapResolution = 2048;
            a.additionalLightsShadowmapResolution = 2048;
            a.shadowDistance = 50f;
            a.shadowCascadeCount = 4;
            a.cascade4Split = new Vector3(0.10f, 0.24f, 0.5f);
            a.cascadeBorder = 0.15f;
            a.shadowDepthBias = 0.8f;
            a.shadowNormalBias = 0.6f;
            a.maxAdditionalLightsCount = 8;
            a.useSRPBatcher = true;

            var so = new SerializedObject(a);
            var list = so.FindProperty("m_RendererDataList");
            list.arraySize = 2;
            list.GetArrayElementAtIndex(0).objectReferenceValue = full;
            list.GetArrayElementAtIndex(1).objectReferenceValue = lite;
            Set(so, "m_DefaultRendererIndex", 0);
            Set(so, "m_MainLightRenderingMode", (int)LightRenderingMode.PerPixel);
            Set(so, "m_MainLightShadowsSupported", true);
            Set(so, "m_AdditionalLightsRenderingMode", (int)LightRenderingMode.PerPixel);
            Set(so, "m_AdditionalLightShadowsSupported", true);
            Set(so, "m_AdditionalLightsShadowResolutionTierLow", 256);
            Set(so, "m_AdditionalLightsShadowResolutionTierMedium", 512);
            Set(so, "m_AdditionalLightsShadowResolutionTierHigh", 1024);
            Set(so, "m_SoftShadowsSupported", true);
            Set(so, "m_SoftShadowQuality", (int)SoftShadowQuality.Medium);
            Set(so, "m_OpaqueDownsampling", (int)Downsampling._2xBilinear);
            Set(so, "m_SupportsLightCookies", false);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(a);
            return a;
        }

        static SerializedProperty Find(SerializedObject so, string name)
        {
            var p = so.FindProperty(name);
            if (p == null) Debug.LogWarning("Ahoy: setting " + name + " was not found on " + so.targetObject.name + "; this version of Unity may have renamed it.");
            return p;
        }
        static void Set(SerializedObject so, string name, bool v) { var p = Find(so, name); if (p != null) p.boolValue = v; }
        static void Set(SerializedObject so, string name, int v) { var p = Find(so, name); if (p != null) p.intValue = v; }
        static void Set(SerializedObject so, string name, float v) { var p = Find(so, name); if (p != null) p.floatValue = v; }

        /// Four levels with plain names, which the pause menu lists and LookSettings reads. All use the one pipeline asset.
        static void QualityLevels(RenderPipelineAsset pipeline)
        {
            var all = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/QualitySettings.asset");
            if (all.Length > 0)
            {
                var so = new SerializedObject(all[0]);
                var list = so.FindProperty("m_QualitySettings");
                list.arraySize = Levels.Length;
                for (int i = 0; i < Levels.Length; i++)
                {
                    var q = list.GetArrayElementAtIndex(i);
                    q.FindPropertyRelative("name").stringValue = Levels[i];
                    Relative(q, "customRenderPipeline", p => p.objectReferenceValue = pipeline);
                    Relative(q, "vSyncCount", p => p.intValue = 1);
                    Relative(q, "anisotropicTextures", p => p.intValue = (int)AnisotropicFiltering.Enable);
                    Relative(q, "skinWeights", p => p.intValue = (int)SkinWeights.FourBones);
                    Relative(q, "lodBias", p => p.floatValue = 2f);
                    Relative(q, "globalTextureMipmapLimit", p => p.intValue = i == 0 ? 1 : 0);
                    Relative(q, "excludedTargetPlatforms", p => p.arraySize = 0);
                }
                so.FindProperty("m_CurrentQuality").intValue = 2;
                // Each platform remembers a starting level by number; the old numbers may point past our four.
                var starts = so.FindProperty("m_PerPlatformDefaultQuality");
                if (starts != null && starts.isArray)
                    for (int i = 0; i < starts.arraySize; i++) Relative(starts.GetArrayElementAtIndex(i), "second", p => p.intValue = 2);
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            QualitySettings.SetQualityLevel(2, true);
        }

        static void Relative(SerializedProperty q, string name, System.Action<SerializedProperty> set)
        {
            var p = q.FindPropertyRelative(name);
            if (p != null) set(p);
        }

        static void Player()
        {
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.gpuSkinning = true;
            PlayerSettings.runInBackground = true;
        }

        static void Scene()
        {
            if (!File.Exists(ScenePath))
            {
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
                var made = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                new GameObject("Ahoy");
                EditorSceneManager.SaveScene(made, ScenePath);
            }
            else if (SceneManager.GetActiveScene().path != ScenePath && EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                EditorSceneManager.OpenScene(ScenePath);

            var scenes = new List<EditorBuildSettingsScene> { new EditorBuildSettingsScene(ScenePath, true) };
            foreach (var s in EditorBuildSettings.scenes) if (s.path != ScenePath && File.Exists(s.path)) scenes.Add(s);
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        public static void Ensure() { if (!IsReady()) Run(); }
    }
}
