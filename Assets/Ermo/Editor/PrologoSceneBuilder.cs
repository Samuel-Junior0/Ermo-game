using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Ermo.Editor
{
    // Rebuilds Prologo.unity from code. The station, the bus and the road are
    // still created at runtime by PrologoWorld; the scene only carries the
    // bootstrap and the display camera the cyber-shot pipeline needs.
    public static class PrologoSceneBuilder
    {
        private const string ScenePath = "Assets/Ermo/Scenes/Prologo.unity";
        private const string SettingsPath = "Assets/Ermo/Settings/MeadowWorld.asset";
        private const string SkyShaderPath = "Assets/Ermo/Shaders/RodoviariaSky.shader";
        private const string LensShaderPath = "Assets/Ermo/Shaders/PixelLens.shader";

        [MenuItem("Ermo/Build Prologue Scene")]
        public static void Build()
        {
            var settings = AssetDatabase.LoadAssetAtPath<WorldSettings>(SettingsPath);
            var skyShader = AssetDatabase.LoadAssetAtPath<Shader>(SkyShaderPath);
            var lensShader = AssetDatabase.LoadAssetAtPath<Shader>(LensShaderPath);
            if (settings == null) throw new InvalidOperationException("Missing " + SettingsPath);
            if (skyShader == null) throw new InvalidOperationException("Missing " + SkyShaderPath);
            if (lensShader == null) throw new InvalidOperationException("Missing " + LensShaderPath);

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var root = new GameObject("Prologo");
            var bootstrap = root.AddComponent<PrologoBootstrap>();

            // PixelDisplay needs a real display camera; it reconfigures it at runtime.
            var cameraObject = new GameObject("Display 1 output");
            cameraObject.transform.SetParent(root.transform, false);
            var camera = cameraObject.AddComponent<Camera>();
            camera.cullingMask = 0;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(.72f, .77f, .78f);
            camera.depth = 1;
            camera.allowHDR = false;
            camera.allowMSAA = false;
            camera.GetUniversalAdditionalCameraData().renderPostProcessing = false;

            var serialized = new SerializedObject(bootstrap);
            serialized.FindProperty("settings").objectReferenceValue = settings;
            serialized.FindProperty("skyShader").objectReferenceValue = skyShader;
            serialized.FindProperty("lensShader").objectReferenceValue = lensShader;
            serialized.FindProperty("outputCamera").objectReferenceValue = camera;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(.60f, .60f, .57f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.fogColor = new Color(.72f, .77f, .78f);
            RenderSettings.fogDensity = .0031f;
            RenderSettings.skybox = null;

            Directory.CreateDirectory("Assets/Ermo/Scenes");
            EditorSceneManager.SaveScene(scene, ScenePath);
            AddToBuildSettings();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("ERMO PROLOGUE SCENE BUILT: " + ScenePath);
        }

        public static void BuildFromBatch()
        {
            if (!Application.isBatchMode) throw new InvalidOperationException("Use a separate batch editor.");
            Build();
        }

        private static void AddToBuildSettings()
        {
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            scenes.RemoveAll(scene => string.IsNullOrEmpty(scene.path) || !File.Exists(scene.path));
            scenes.RemoveAll(scene => scene.path == ScenePath);
            int menu = scenes.FindIndex(scene => scene.path.EndsWith("MainMenu.unity"));
            scenes.Insert(menu >= 0 ? menu + 1 : 0, new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
