using UnityEditor;
using UnityEngine;

namespace FicctModulo236.Editor
{
    [InitializeOnLoad]
    public static class McpPackageResolver
    {
        static McpPackageResolver()
        {
            EditorApplication.delayCall += TriggerResolve;
        }

        private static void TriggerResolve()
        {
            Debug.Log("[MCP-Resolver] Requesting PackageManager Client.Resolve()...");
            UnityEditor.PackageManager.Client.Resolve();
        }
    }
}
