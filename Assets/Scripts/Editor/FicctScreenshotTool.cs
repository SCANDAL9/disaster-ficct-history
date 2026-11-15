using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace FicctModulo236.Editor
{
    public static class FicctScreenshotTool
    {
        private static string OutputDir => Path.GetFullPath(Path.Combine(Application.dataPath, "../Screenshots"));

        [MenuItem("FICCT/Rebuild and Capture Screenshots")]
        public static void RebuildAndCaptureAll()
        {
            FicctSceneGenerator.BuildAndSaveScene();
            CaptureAll();
        }

        [MenuItem("FICCT/Capture Reference Screenshots")]
        public static void CaptureAll()
        {
            EditorSceneManager.OpenScene(FicctSceneGenerator.ScenePath, OpenSceneMode.Single);
            Directory.CreateDirectory(OutputDir);

            // Disable player camera so only our render camera runs cleanly
            var playerCam = GameObject.Find("MainCamera");
            if (playerCam != null) playerCam.SetActive(false);

            var camObj = new GameObject("ScreenshotCam");
            var cam = camObj.AddComponent<Camera>();
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 260f;
            cam.fieldOfView = 55f;
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.backgroundColor = new Color(0.58f, 0.76f, 0.94f);

            RenderShot(cam, "01_exterior_front_right.png", new Vector3(22f, 3.2f, -15f), new Vector3(0f, 8.5f, 12f), 1280, 800);
            RenderShot(cam, "02_front_portico_balcony.png", new Vector3(0f, 2.0f, -12f), new Vector3(0f, 6.2f, 2f), 1000, 1200);
            RenderShot(cam, "03_aerial_parking.png", new Vector3(29f, 24f, -12f), new Vector3(3f, 8f, 22f), 1280, 960);
            RenderShot(cam, "04_plaza_side.png", new Vector3(-15.5f, 1.8f, 44f), new Vector3(-11.5f, 4.5f, 8f), 1000, 1100);
            RenderShot(cam, "05_elevator_lobby.png", new Vector3(1.6f, 5.3f, 10.6f), new Vector3(-2.3f, 5.1f, 6.6f), 1000, 1100);
            RenderShot(cam, "06_corridor.png", new Vector3(-0.3f, 5.3f, 11.8f), new Vector3(0.4f, 5.2f, 32f), 1000, 1100);
            RenderShot(cam, "07_computer_lab_f4.png", new Vector3(-2.4f, 16.5f, 12.6f), new Vector3(-8.5f, 15.8f, 20.5f), 1100, 900);

            Object.DestroyImmediate(camObj);
            if (playerCam != null) playerCam.SetActive(true);
            Debug.Log($"[FICCT] Captured 7 screenshots to {OutputDir}");
        }

        private static void RenderShot(Camera cam, string fileName, Vector3 pos, Vector3 lookAt, int width, int height)
        {
            cam.transform.position = pos;
            cam.transform.LookAt(lookAt);

            var rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
            cam.targetTexture = rt;
            cam.Render();

            RenderTexture.active = rt;
            var tex = new Texture2D(width, height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            tex.Apply();

            cam.targetTexture = null;
            RenderTexture.active = null;
            Object.DestroyImmediate(rt);

            File.WriteAllBytes(Path.Combine(OutputDir, fileName), tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }
    }
}
