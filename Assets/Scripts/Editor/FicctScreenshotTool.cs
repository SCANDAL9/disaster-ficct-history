using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace FicctModulo236.Editor
{
    public static class FicctScreenshotTool
    {
        private static string OutputDir => Path.GetFullPath(Path.Combine(Application.dataPath, "../Screenshots/ModelRenders"));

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

            // Disable player object and camera so only our render camera runs cleanly
            var playerCam = GameObject.Find("MainCamera");
            if (playerCam != null) playerCam.SetActive(false);
            var playerObj = GameObject.Find("Player_FirstPerson");
            if (playerObj != null) playerObj.SetActive(false);

            var camObj = new GameObject("ScreenshotCam");
            var cam = camObj.AddComponent<Camera>();
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 300f;
            cam.fieldOfView = 55f;
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.backgroundColor = new Color(0.58f, 0.76f, 0.94f);

            // 1. Facade 3/4 front-right view (corresponds to real photo 58 & 01)
            RenderShot(cam, "render_01_facade_front_right.png", new Vector3(25f, 3.8f, -14f), new Vector3(0f, 9.5f, 15f), 1280, 800);

            // 2. Front portico & entrance (corresponds to real photo 02)
            RenderShot(cam, "render_02_front_portico_balcony.png", new Vector3(0f, 2.0f, -11.5f), new Vector3(0f, 6.2f, 2f), 1000, 1200);

            // 3. Covered walkway looking down canopy towards street (corresponds to real photo 54)
            RenderShot(cam, "render_03_plaza_walkway_canopy.png", new Vector3(-20.5f, 1.7f, 32f), new Vector3(-20.5f, 1.6f, -12f), 1280, 800);

            // 4. Study tables, benches and tall palms looking at old building (corresponds to real photos 66 & 67)
            RenderShot(cam, "render_04_plaza_study_tables_palms.png", new Vector3(-10.5f, 1.7f, 10.0f), new Vector3(-22.0f, 2.8f, 25.0f), 1280, 800);

            // 5. Rear plaza towards futsal court fence & satellite dish (corresponds to real photos 68 & 70)
            RenderShot(cam, "render_05_plaza_sports_fence_rear.png", new Vector3(-11.5f, 1.7f, 22.0f), new Vector3(-26.0f, 2.0f, 38.0f), 1280, 800);

            // 6. View across road towards Building 225 (corresponds to real photo 55)
            RenderShot(cam, "render_06_plaza_building_225_view.png", new Vector3(-14.0f, 1.7f, -4.0f), new Vector3(-10.0f, 3.5f, -25.0f), 1280, 800);

            // 7. Ground floor colonnade towards handicap parking bay (corresponds to real photo 65)
            RenderShot(cam, "render_07_colonnade_handicap_bay.png", new Vector3(8.85f, 1.55f, 1.9f), new Vector3(15.0f, 0.2f, 5.5f), 1280, 800);

            Object.DestroyImmediate(camObj);
            if (playerObj != null) playerObj.SetActive(true);
            if (playerCam != null) playerCam.SetActive(true);
            Debug.Log($"[FICCT] Captured reference screenshots to {OutputDir}");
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
