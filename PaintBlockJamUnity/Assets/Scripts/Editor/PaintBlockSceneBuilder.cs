#if UNITY_EDITOR
using System.IO;
using PaintBlockJam.Core;
using PaintBlockJam.Data;
using PaintBlockJam.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PaintBlockJam.Editor
{
    /// <summary>
    /// Tool 1-click dựng toàn bộ Scene cho dự án Paint Block Jam (Unity 6.3 LTS):
    /// Menu: PaintBlockJam -> 1. Build Full Game Scene
    /// </summary>
    public static class PaintBlockSceneBuilder
    {
        private const string SceneFolder = "Assets/Scenes";
        private const string ScenePath = "Assets/Scenes/PaintBlockMain.unity";

        [MenuItem("PaintBlockJam/1. Build Full Game Scene", false, 1)]
        public static void BuildFullScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // 1. Main Camera (2D Orthographic, 9:16 mobile framing)
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            camGo.transform.position = new Vector3(0f, 0f, -10f);
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 6.5f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.06f, 0.10f, 0.19f, 1f);
            cam.allowHDR = false;
            cam.allowMSAA = false;
            camGo.AddComponent<AudioListener>();

            // 2. Procedural Audio Synthesizer
            var audioGo = new GameObject("PaintBlockAudio");
            audioGo.AddComponent<PaintBlockAudio>();

            // 3. Puzzle Board
            var boardGo = new GameObject("PaintBlockBoard");
            var board = boardGo.AddComponent<PaintBlockBoard>();

            // 4. Mobile 9:16 HUD Canvas (1080x1920)
            var canvasGo = new GameObject("PaintBlockHUDCanvas");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 20;

            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.matchWidthOrHeight = 0.5f;

            canvasGo.AddComponent<GraphicRaycaster>();
            var hud = canvasGo.AddComponent<PaintBlockHUD>();

            // 5. EventSystem
            var esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();
            esGo.AddComponent<StandaloneInputModule>();

            // 6. Game Manager & Wiring
            var mgrGo = new GameObject("PaintBlockManager");
            var mgr = mgrGo.AddComponent<PaintBlockManager>();
            mgr.board = board;
            mgr.hud = hud;
            mgr.mainCamera = cam;
            hud.manager = mgr;

            // 7. Save Scene & Register in Build Settings
            if (!AssetDatabase.IsValidFolder(SceneFolder))
            {
                AssetDatabase.CreateFolder("Assets", "Scenes");
            }

            EditorSceneManager.MarkSceneDirty(scene);
            bool saved = EditorSceneManager.SaveScene(scene, ScenePath);

            if (saved)
            {
                EditorBuildSettings.scenes = new[]
                {
                    new EditorBuildSettingsScene(ScenePath, true)
                };
                AssetDatabase.Refresh();
                Debug.Log("[PaintBlockJam] Đã dựng xong scene tại " + ScenePath +
                          " (12 Level đã kiểm chứng A*, 9:16 1080x1920). Bấm Play để chơi ngay!");
            }
            else
            {
                Debug.LogError("[PaintBlockJam] Không lưu được scene tại " + ScenePath);
            }
        }

        [MenuItem("PaintBlockJam/2. Reset Save Data (12 Levels)", false, 2)]
        public static void ResetSaveData()
        {
            PuzzleProgressStore.Reset();
            Debug.Log("[PaintBlockJam] Đã reset dữ liệu lưu (Xu = 150, Undo = 3, Freeze = 2, Hammer = 1, Sao = 0/36).");
        }
    }
}
#endif
