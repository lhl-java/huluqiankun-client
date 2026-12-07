using System;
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

        public Sprite FindRegionPlate(string regionId)
        {
            if (regionPlates == null) return null;
            for (int i = 0; i < regionPlates.Length; i++)
            {
                if (string.Equals(regionPlates[i].key, regionId, StringComparison.OrdinalIgnoreCase))
                    return regionPlates[i].sprite;
            }
            return regionPlates.Length > 0 ? regionPlates[0].sprite : null;
        }

        public Sprite FindPortrait(string speciesId)
        {
            if (characterPortraits == null) return null;
            for (int i = 0; i < characterPortraits.Length; i++)
            {
                if (string.Equals(characterPortraits[i].key, speciesId, StringComparison.OrdinalIgnoreCase))
                    return characterPortraits[i].sprite;
            }
            return null;
        }

        public Sprite FindShopIcon(string iconKey)
        {
            if (shopIcons == null || string.IsNullOrEmpty(iconKey)) return null;
            for (int i = 0; i < shopIcons.Length; i++)
            {
                if (string.Equals(shopIcons[i].key, iconKey, StringComparison.OrdinalIgnoreCase))
                    return shopIcons[i].sprite;
            }
            return null;
        }

        public Sprite[] FindActionFrames(string speciesId, string directionId, string actionId)
        {
            var key = $"{speciesId}/{directionId}/{actionId}";
            if (actionClips != null)
            {
                for (int i = 0; i < actionClips.Length; i++)
                {
                    if (string.Equals(actionClips[i].key, key, StringComparison.OrdinalIgnoreCase) && actionClips[i].frames != null && actionClips[i].frames.Length > 0)
                        return actionClips[i].frames;
                }
                var idleKey = $"{speciesId}/{directionId}/idle";
                for (int i = 0; i < actionClips.Length; i++)
                {
                    if (string.Equals(actionClips[i].key, idleKey, StringComparison.OrdinalIgnoreCase) && actionClips[i].frames != null && actionClips[i].frames.Length > 0)
                        return actionClips[i].frames;
                }
            }
            return null;
        }

        public AtlasClipEntry FindFxClip(string fxId)
        {
            if (fxClips == null || string.IsNullOrEmpty(fxId)) return default;
            for (int i = 0; i < fxClips.Length; i++)
            {
                if (string.Equals(fxClips[i].key, fxId, StringComparison.OrdinalIgnoreCase) && fxClips[i].frames != null && fxClips[i].frames.Length > 0)
                    return fxClips[i];
            }
            return default;
        }
    }
}
