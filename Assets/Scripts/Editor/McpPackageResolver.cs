using UnityEditor;
using UnityEngine;

namespace FicctModulo236.Editor
{
    [InitializeOnLoad]
    public static class McpPackageResolver
    {
        static McpPackageResolver()
        {
            EditorApplication.delayCall += TriggerMcpStart;
            EditorApplication.delayCall += TriggerSceneSync;
        }

        private static void TriggerMcpStart()
        {
            try
            {
                com.IvanMurzak.Unity.MCP.Editor.McpServerManager.StartServerIfNeeded();
            }
            catch (System.Exception ex)
            {
                Debug.LogWarning($"[MCP-Resolver] Note on MCP auto-start: {ex.Message}");
            }
        }

        private static void TriggerSceneSync()
        {
            try
            {
                FicctDashboardWindow.EnsureSceneOpenAndIsolate2D();
            }
            catch (System.Exception ex)
            {
                Debug.LogWarning($"[SceneSync] Auto-open scene note: {ex.Message}");
            }
        }
    }
}
