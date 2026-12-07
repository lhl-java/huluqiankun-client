using System;
using System.IO;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;

namespace HuluQiankun.Data
{
    [Serializable]
    public class CdnPackEntry
    {
        public string packId;
        public string category;
        public int fileCount;
        public long totalBytes;
        public bool inInitialMiniGameBundle;
        public string[] files;
    }

    [Serializable]
    public class CdnManifestDto
    {
        public string projectId;
        public string generatedAtUtc;
        public long initialBundleBytes;
        public long initialBundleLimitBytes;
        public bool initialBundleUnder4MiB;
        public long remotePacksTotalBytes;
        public CdnPackEntry[] packs;
    }

    /// <summary>
    /// Loads StreamingAssets/cdn_manifest.json and fetches remote CDN / Addressables asset packs on demand
    /// so WeChat / Douyin / Kuaishou / WebGL initial bundles remain strictly under 4 MiB.
    /// </summary>
    public sealed class HuliRemoteAssetLoader : MonoBehaviour
    {
        public string CdnBaseUrl = "";
        public CdnManifestDto Manifest { get; private set; }
        public bool IsReady { get; private set; }

        public async Task<CdnManifestDto> LoadManifestAsync()
        {
            var path = Path.Combine(Application.streamingAssetsPath, "cdn_manifest.json");
            string json = null;
#if UNITY_WEBGL && !UNITY_EDITOR
            using (var req = UnityWebRequest.Get(path))
            {
                var op = req.SendWebRequest();
                while (!op.isDone) await Task.Yield();
                if (req.result == UnityWebRequest.Result.Success)
                    json = req.downloadHandler.text;
            }
#else
            if (File.Exists(path))
            {
                json = File.ReadAllText(path);
            }
#endif
            if (!string.IsNullOrEmpty(json))
            {
                Manifest = JsonUtility.FromJson<CdnManifestDto>(json);
                IsReady = Manifest != null;
            }
            await Task.Yield();
            return Manifest;
        }

        public async Task<Texture2D> DownloadRemoteTextureAsync(string relativeAssetPath)
        {
            if (string.IsNullOrEmpty(CdnBaseUrl)) return null;
            var url = CdnBaseUrl.TrimEnd('/') + "/" + relativeAssetPath.TrimStart('/');
            using (var req = UnityWebRequestTexture.GetTexture(url))
            {
                var op = req.SendWebRequest();
                while (!op.isDone) await Task.Yield();
                if (req.result != UnityWebRequest.Result.Success) return null;
                return DownloadHandlerTexture.GetContent(req);
            }
        }
    }
}
