using System;
using System.Collections.Generic;
using UnityEngine;

namespace HuluQiankun.Data
{
    [Serializable]
    public struct KeyedSprite
    {
        public string key;
        public Sprite sprite;
    }

    [Serializable]
    public struct AtlasClipEntry
    {
        public string key; // e.g. char_001/front_right_3_4/idle or jade-slash
        public Sprite[] frames;
        public float fps;
    }

    /// <summary>
    /// Auto-generated registry referencing formal runtime art synced from ../art into Assets/Art/.
    /// </summary>
    [CreateAssetMenu(menuName = "HuluQiankun/Art Sprite Registry", fileName = "HuliArtSpriteRegistry")]
    public sealed class HuliArtSpriteRegistry : ScriptableObject
    {
        public Sprite panelMainBlank;
        public Sprite buttonPrimaryNormal;
        public Sprite buttonPrimaryPressed;
        public Sprite buttonPrimarySelected;
        public Sprite buttonPrimaryDisabled;
        public Sprite logoPrimary;
        public Sprite logoHorizontal;
        public Sprite courtyardBg;

        public KeyedSprite[] regionPlates;
        public KeyedSprite[] characterPortraits;
        public KeyedSprite[] shopIcons;
        public KeyedSprite[] uiIcons;
        public AtlasClipEntry[] actionClips;
        public AtlasClipEntry[] fxClips;

        [NonSerialized] private bool _cachesBuilt;
        [NonSerialized] private Dictionary<string, Sprite> _regionPlateMap;
        [NonSerialized] private Dictionary<string, Sprite> _portraitMap;
        [NonSerialized] private Dictionary<string, Sprite> _shopIconMap;
        [NonSerialized] private Dictionary<string, AtlasClipEntry> _fxClipMap;
        [NonSerialized] private Dictionary<string, Dictionary<string, Dictionary<string, Sprite[]>>> _actionClipMap;

        private void OnEnable() => _cachesBuilt = false;

        public void InvalidateCache() => _cachesBuilt = false;

        private void EnsureLookupCaches()
        {
            if (_cachesBuilt) return;
            _cachesBuilt = true;
            _regionPlateMap = BuildSpriteDict(regionPlates);
            _portraitMap = BuildSpriteDict(characterPortraits);
            _shopIconMap = BuildSpriteDict(shopIcons);

            _fxClipMap = new Dictionary<string, AtlasClipEntry>(fxClips != null ? fxClips.Length : 0, StringComparer.OrdinalIgnoreCase);
            if (fxClips != null)
            {
                for (int i = 0; i < fxClips.Length; i++)
                {
                    var clip = fxClips[i];
                    if (!string.IsNullOrEmpty(clip.key) && clip.frames != null && clip.frames.Length > 0 && !_fxClipMap.ContainsKey(clip.key))
                        _fxClipMap[clip.key] = clip;
                }
            }

            _actionClipMap = new Dictionary<string, Dictionary<string, Dictionary<string, Sprite[]>>>(StringComparer.OrdinalIgnoreCase);
            if (actionClips != null)
            {
                for (int i = 0; i < actionClips.Length; i++)
                {
                    var clip = actionClips[i];
                    if (string.IsNullOrEmpty(clip.key) || clip.frames == null || clip.frames.Length == 0) continue;
                    var parts = clip.key.Split('/');
                    if (parts.Length != 3) continue;
                    if (!_actionClipMap.TryGetValue(parts[0], out var byDir))
                    {
                        byDir = new Dictionary<string, Dictionary<string, Sprite[]>>(StringComparer.OrdinalIgnoreCase);
                        _actionClipMap[parts[0]] = byDir;
                    }
                    if (!byDir.TryGetValue(parts[1], out var byAction))
                    {
                        byAction = new Dictionary<string, Sprite[]>(StringComparer.OrdinalIgnoreCase);
                        byDir[parts[1]] = byAction;
                    }
                    if (!byAction.ContainsKey(parts[2])) byAction[parts[2]] = clip.frames;
                }
            }
        }

        private static Dictionary<string, Sprite> BuildSpriteDict(KeyedSprite[] entries)
        {
            var dict = new Dictionary<string, Sprite>(entries != null ? entries.Length : 0, StringComparer.OrdinalIgnoreCase);
            if (entries == null) return dict;
            for (int i = 0; i < entries.Length; i++)
            {
                if (!string.IsNullOrEmpty(entries[i].key) && entries[i].sprite != null && !dict.ContainsKey(entries[i].key))
                    dict[entries[i].key] = entries[i].sprite;
            }
            return dict;
        }

        public Sprite FindRegionPlate(string regionId)
        {
            EnsureLookupCaches();
            if (!string.IsNullOrEmpty(regionId) && _regionPlateMap.TryGetValue(regionId, out var found))
                return found;
            return regionPlates != null && regionPlates.Length > 0 ? regionPlates[0].sprite : null;
        }

        public Sprite FindPortrait(string speciesId)
        {
            if (string.IsNullOrEmpty(speciesId)) return null;
            EnsureLookupCaches();
            return _portraitMap.TryGetValue(speciesId, out var found) ? found : null;
        }

        public Sprite FindShopIcon(string iconKey)
        {
            if (string.IsNullOrEmpty(iconKey)) return null;
            EnsureLookupCaches();
            if (_shopIconMap.TryGetValue(iconKey, out var found)) return found;
            // Graceful runtime fallback while bespoke commerce art is pending Codex delivery
            if (iconKey.IndexOf("pet_", StringComparison.OrdinalIgnoreCase) >= 0 && _shopIconMap.TryGetValue("delivery/items/batch02/equip_bell.png", out var petFb))
                return petFb;
            if (iconKey.IndexOf("commerce/", StringComparison.OrdinalIgnoreCase) >= 0 && _shopIconMap.TryGetValue("delivery/items/item-coin-256.png", out var comFb))
                return comFb;
            return null;
        }

        public Sprite[] FindActionFrames(string speciesId, string directionId, string actionId)
        {
            if (string.IsNullOrEmpty(speciesId) || string.IsNullOrEmpty(directionId)) return null;
            EnsureLookupCaches();
            if (_actionClipMap.TryGetValue(speciesId, out var byDir) && byDir.TryGetValue(directionId, out var byAction))
            {
                if (!string.IsNullOrEmpty(actionId) && byAction.TryGetValue(actionId, out var exact))
                    return exact;
                if (byAction.TryGetValue("idle", out var idle))
                    return idle;
            }
            return null;
        }

        public AtlasClipEntry FindFxClip(string fxId)
        {
            if (string.IsNullOrEmpty(fxId)) return default;
            EnsureLookupCaches();
            return _fxClipMap.TryGetValue(fxId, out var clip) ? clip : default;
        }
    }
}
