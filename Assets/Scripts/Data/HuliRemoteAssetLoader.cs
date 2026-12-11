using System;
using System.Collections.Generic;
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

        private readonly Dictionary<string, Sprite> _spriteCache = new Dictionary<string, Sprite>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, Task<Sprite>> _inFlight = new Dictionary<string, Task<Sprite>>(StringComparer.OrdinalIgnoreCase);

        private static string ResolveRegionRelativePath(string regionId)
        {
            if (string.IsNullOrEmpty(regionId)) return null;
            switch (regionId.ToLowerInvariant())
            {
                case "huliyun": return "delivery/scenes/bg-battle-huliyun.png";
                case "taoxi": return "delivery/scenes/bg-battle-peach.png";
                case "qinghuang": return "delivery/scenes/bg-battle-qinghuang.png";
                case "mozhao": return "delivery/scenes/bg-battle-inkmarsh.png";
                case "yuelian": return "delivery/scenes/bg-battle-moonlotus.png";
                case "yunfeng": return "delivery/scenes/bg-battle-yunfeng.png";
                default: return null;
            }
        }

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
            if (string.IsNullOrEmpty(relativeAssetPath)) return null;
            string cleanRel = relativeAssetPath.TrimStart('/');
            string url;
            if (!string.IsNullOrEmpty(CdnBaseUrl))
            {
                url = CdnBaseUrl.TrimEnd('/') + "/" + cleanRel;
            }
            else
            {
                // Fallback to StreamingAssets/cdn/<path> for local WebGL/dev testing when CdnBaseUrl is unset
                var localPath = Path.Combine(Application.streamingAssetsPath, "cdn", cleanRel);
#if UNITY_WEBGL && !UNITY_EDITOR
                url = localPath;
#else
                if (!File.Exists(localPath)) return null;
                url = "file://" + localPath.Replace("\\", "/");
#endif
            }
            using (var req = UnityWebRequestTexture.GetTexture(url))
            {
                var op = req.SendWebRequest();
                while (!op.isDone) await Task.Yield();
                if (req.result != UnityWebRequest.Result.Success) return null;
                return DownloadHandlerTexture.GetContent(req);
            }
        }

        public Task<Sprite> LoadSpriteAsync(string relativeAssetPath)
        {
            if (string.IsNullOrEmpty(relativeAssetPath)) return Task.FromResult<Sprite>(null);
            if (_spriteCache.TryGetValue(relativeAssetPath, out var cached) && cached != null)
                return Task.FromResult(cached);
            if (_inFlight.TryGetValue(relativeAssetPath, out var pending))
                return pending;

            var task = LoadSpriteInternalAsync(relativeAssetPath);
            _inFlight[relativeAssetPath] = task;
            return task;
        }

        public Task<Sprite> LoadRegionPlateAsync(string regionId)
        {
            var rel = ResolveRegionRelativePath(regionId);
            if (string.IsNullOrEmpty(rel))
                return Task.FromResult<Sprite>(null);
            return LoadSpriteAsync(rel);
        }

        public Task<Sprite> LoadPortraitAsync(string speciesId)
        {
            if (string.IsNullOrEmpty(speciesId)) return Task.FromResult<Sprite>(null);
            return LoadSpriteAsync($"delivery/characters/{speciesId}-master-1536.png");
        }

        private async Task<Sprite> LoadSpriteInternalAsync(string relativeAssetPath)
        {
            try
            {
                var tex = await DownloadRemoteTextureAsync(relativeAssetPath);
                if (tex == null) return null;
                var sp = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
                sp.name = "Remote_" + Path.GetFileNameWithoutExtension(relativeAssetPath);
                _spriteCache[relativeAssetPath] = sp;
                return sp;
            }
            finally
            {
                _inFlight.Remove(relativeAssetPath);
            }
        }
    }
}
