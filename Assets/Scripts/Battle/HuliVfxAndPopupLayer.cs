using System.Collections.Generic;
using HuluQiankun.Data;
using UnityEngine;
using UnityEngine.UI;

namespace HuluQiankun.Battle
{
    /// <summary>
    /// Plays real multi-frame VFX sprite clips (22 formal effects), floating damage/heal/shield popups,
    /// quick-signal speech bubbles, team-shared Spring Fortune festive loops, and subtle crit stage shake.
    /// </summary>
    public sealed class HuliVfxAndPopupLayer : MonoBehaviour
    {
        private sealed class ActiveVfx
        {
            public Image Image;
            public Sprite[] Frames;
            public float Fps;
            public float Elapsed;
            public bool Loop;
        }

        private sealed class ActivePopup
        {
            public Text Label;
            public RectTransform Rect;
            public float Elapsed;
            public float Duration;
            public Vector2 StartOffset;
            public float RisePx;
            public Color BaseColor;
        }

        private RectTransform _layerRoot;
        private RectTransform _shakeTarget;
        private HuliArtSpriteRegistry _registry;
        private Font _font;

        private readonly List<ActiveVfx> _activeVfx = new List<ActiveVfx>();
        private readonly List<ActivePopup> _activePopups = new List<ActivePopup>();
        private readonly List<ActiveVfx> _ambientLoops = new List<ActiveVfx>();
        private bool _springThemeVisible;
        private float _shakeRemaining;
        private float _shakeIntensity;

        public void Initialize(RectTransform layerRoot, RectTransform shakeTarget, HuliArtSpriteRegistry registry, Font font)
        {
            _layerRoot = layerRoot;
            _shakeTarget = shakeTarget;
            _registry = registry;
            _font = font;
        }

        public void SpawnOneShotFx(string fxId, float normX, float normY, float sizePx = 280f)
        {
            if (_layerRoot == null || _registry == null || string.IsNullOrEmpty(fxId)) return;
            var clip = _registry.FindFxClip(fxId);
            if (clip.frames == null || clip.frames.Length == 0) return;

            var go = new GameObject("VFX_" + fxId, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(_layerRoot, false);
            var img = go.GetComponent<Image>();
            img.raycastTarget = false;
            img.preserveAspect = true;
            img.sprite = clip.frames[0];

            var rt = img.rectTransform;
            rt.anchorMin = new Vector2(Mathf.Clamp01(normX), Mathf.Clamp01(1f - normY));
            rt.anchorMax = rt.anchorMin;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(sizePx, sizePx);
            rt.anchoredPosition = Vector2.zero;

            _activeVfx.Add(new ActiveVfx
            {
                Image = img,
                Frames = clip.frames,
                Fps = clip.fps > 1f ? clip.fps : 14f,
                Elapsed = 0f,
                Loop = false
            });
        }

        public void SpawnFloatingText(string text, float normX, float normY, Color color, int fontSize = 30, float risePx = 76f, float duration = 1.05f)
        {
            if (_layerRoot == null || string.IsNullOrEmpty(text)) return;
            var go = new GameObject("Popup", typeof(RectTransform), typeof(Text), typeof(Outline));
            go.transform.SetParent(_layerRoot, false);
            var lbl = go.GetComponent<Text>();
            lbl.raycastTarget = false;
            lbl.font = _font;
            lbl.fontSize = fontSize;
            lbl.fontStyle = FontStyle.Bold;
            lbl.alignment = TextAnchor.MiddleCenter;
            lbl.color = color;
            lbl.text = text;
            lbl.horizontalOverflow = HorizontalWrapMode.Overflow;
            lbl.verticalOverflow = VerticalWrapMode.Overflow;

            var outline = go.GetComponent<Outline>();
            outline.effectColor = new Color(0.05f, 0.08f, 0.07f, 0.92f);
            outline.effectDistance = new Vector2(2f, -2f);

            var rt = lbl.rectTransform;
            rt.anchorMin = new Vector2(Mathf.Clamp01(normX), Mathf.Clamp01(1f - normY));
            rt.anchorMax = rt.anchorMin;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(360f, 52f);
            var startOffset = new Vector2(Random.Range(-18f, 18f), 72f);
            rt.anchoredPosition = startOffset;

            _activePopups.Add(new ActivePopup
            {
                Label = lbl,
                Rect = rt,
                Elapsed = 0f,
                Duration = duration,
                StartOffset = startOffset,
                RisePx = risePx,
                BaseColor = color
            });
        }

        public void TriggerShake(float intensityPx = 9f, float durationSec = 0.22f)
        {
            _shakeIntensity = Mathf.Max(_shakeIntensity, intensityPx);
            _shakeRemaining = Mathf.Max(_shakeRemaining, durationSec);
        }

        /// <summary>
        /// Displays festive Spring Fortune ambient loops (red lanterns + cloud mist) for all teammates
        /// when sharedVisualTheme is active (pure cosmetic, 0 combat bonus).
        /// </summary>
        public void SetSpringSharedThemeActive(bool active)
        {
            if (_springThemeVisible == active) return;
            _springThemeVisible = active;
            for (int i = 0; i < _ambientLoops.Count; i++)
            {
                if (_ambientLoops[i].Image != null) Destroy(_ambientLoops[i].Image.gameObject);
            }
            _ambientLoops.Clear();

            if (!active || _layerRoot == null || _registry == null) return;
            SpawnAmbientLoop("spring-red-lantern-tassel-loop", 0.07f, 0.20f, new Vector2(130f, 240f), 12f);
            SpawnAmbientLoop("spring-red-lantern-tassel-loop", 0.93f, 0.20f, new Vector2(130f, 240f), 12f);
            SpawnAmbientLoop("huliyun-mist-loop", 0.50f, 0.30f, new Vector2(680f, 240f), 10f);
        }

        private void SpawnAmbientLoop(string fxId, float normX, float normY, Vector2 sizePx, float fps)
        {
            var clip = _registry.FindFxClip(fxId);
            if (clip.frames == null || clip.frames.Length == 0) return;

            var go = new GameObject("Ambient_" + fxId, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(_layerRoot, false);
            go.transform.SetAsFirstSibling();
            var img = go.GetComponent<Image>();
            img.raycastTarget = false;
            img.preserveAspect = true;
            img.sprite = clip.frames[0];
            img.color = new Color(1f, 1f, 1f, 0.88f);

            var rt = img.rectTransform;
            rt.anchorMin = new Vector2(normX, 1f - normY);
            rt.anchorMax = rt.anchorMin;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = sizePx;
            rt.anchoredPosition = Vector2.zero;

            _ambientLoops.Add(new ActiveVfx
            {
                Image = img,
                Frames = clip.frames,
                Fps = fps,
                Elapsed = 0f,
                Loop = true
            });
        }

        private void Update()
        {
            float dt = Time.deltaTime;

            for (int i = _activeVfx.Count - 1; i >= 0; i--)
            {
                var v = _activeVfx[i];
                if (v.Image == null) { _activeVfx.RemoveAt(i); continue; }
                v.Elapsed += dt;
                int frame = Mathf.FloorToInt(v.Elapsed * v.Fps);
                if (frame >= v.Frames.Length)
                {
                    Destroy(v.Image.gameObject);
                    _activeVfx.RemoveAt(i);
                }
                else
                {
                    v.Image.sprite = v.Frames[frame];
                }
            }

            for (int i = 0; i < _ambientLoops.Count; i++)
            {
                var v = _ambientLoops[i];
                if (v.Image == null || v.Frames == null || v.Frames.Length == 0) continue;
                v.Elapsed += dt;
                int frame = Mathf.FloorToInt(v.Elapsed * v.Fps) % v.Frames.Length;
                v.Image.sprite = v.Frames[frame];
            }

            for (int i = _activePopups.Count - 1; i >= 0; i--)
            {
                var p = _activePopups[i];
                if (p.Label == null) { _activePopups.RemoveAt(i); continue; }
                p.Elapsed += dt;
                float t = Mathf.Clamp01(p.Elapsed / p.Duration);
                p.Rect.anchoredPosition = p.StartOffset + new Vector2(0f, p.RisePx * t);
                var c = p.BaseColor;
                c.a = t < 0.65f ? 1f : Mathf.Lerp(1f, 0f, (t - 0.65f) / 0.35f);
                p.Label.color = c;
                if (p.Elapsed >= p.Duration)
                {
                    Destroy(p.Label.gameObject);
                    _activePopups.RemoveAt(i);
                }
            }

            if (_shakeTarget != null)
            {
                if (_shakeRemaining > 0f)
                {
                    _shakeRemaining -= dt;
                    _shakeTarget.anchoredPosition = new Vector2(
                        Random.Range(-_shakeIntensity, _shakeIntensity),
                        Random.Range(-_shakeIntensity, _shakeIntensity));
                    if (_shakeRemaining <= 0f)
                    {
                        _shakeTarget.anchoredPosition = Vector2.zero;
                        _shakeIntensity = 0f;
                    }
                }
            }
        }
    }
}
