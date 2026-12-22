#if UNITY_EDITOR
using SlotMachine.Game;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SlotMachine.EditorTools
{
    /// <summary>
    /// Editor convenience: "Slot Machine > Build Scene" creates/opens the
    /// main scene containing a camera and the SlotMachineController.
    /// The controller builds the full UI at runtime, so this single
    /// GameObject is the complete, working game.
    /// </summary>
    public static class SlotSceneBuilder
    {
        private const string ScenePath = "Assets/Scenes/Main.unity";

        [MenuItem("Slot Machine/Build Scene")]
        public static void BuildScene()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var cameraObject = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            cameraObject.tag = "MainCamera";
            Camera camera = cameraObject.GetComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.08f, 0.05f, 0.25f);
            camera.orthographic = true;

            var gameObject = new GameObject("SlotMachine", typeof(SlotMachineController));

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorUtility.DisplayDialog("Slot Machine",
                "Scene built at " + ScenePath + ". Press Play to spin.", "OK");
        }

        [MenuItem("Slot Machine/Build WebGL")]
        public static void BuildWebGL()
        {
            // Rebuilds the playable build into Build/WebGL from Unity.
            var options = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = "Build/WebGL",
                target = BuildTarget.WebGL,
                options = BuildOptions.None
            };
            BuildPipeline.BuildPlayer(options);
        }
    }
}
#endif
