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

        private const int MaxPooledWidgets = 32;

        private readonly List<ActiveVfx> _activeVfx = new List<ActiveVfx>();
        private readonly List<ActivePopup> _activePopups = new List<ActivePopup>();
        private readonly List<ActiveVfx> _ambientLoops = new List<ActiveVfx>();
        private readonly Queue<Image> _vfxPool = new Queue<Image>(16);
        private readonly Queue<Text> _popupPool = new Queue<Text>(16);
        private bool _springThemeVisible;
        private float _trauma;
        private float _shakeMaxPx;
        private float _shakeDecayRate = 4.2f;
        private float _shakePhase;
        private float _hitStopRemaining;

        public void Initialize(RectTransform layerRoot, RectTransform shakeTarget, HuliArtSpriteRegistry registry, Font font)
        {
            _layerRoot = layerRoot;
            _shakeTarget = shakeTarget;
            _registry = registry;
            _font = font;
        }

        private Image RentVfxImage(string fxId)
        {
            while (_vfxPool.Count > 0)
            {
                var pooled = _vfxPool.Dequeue();
                if (pooled != null)
                {
                    pooled.name = "VFX_" + fxId;
                    pooled.gameObject.SetActive(true);
                    return pooled;
                }
            }
            var go = new GameObject("VFX_" + fxId, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(_layerRoot, false);
            var img = go.GetComponent<Image>();
            img.raycastTarget = false;
            img.preserveAspect = true;
            return img;
        }

        private void ReturnVfxImage(Image img)
        {
            if (img == null) return;
            if (_vfxPool.Count >= MaxPooledWidgets)
            {
                Destroy(img.gameObject);
                return;
            }
            img.sprite = null;
            img.gameObject.SetActive(false);
            _vfxPool.Enqueue(img);
        }

        private Text RentPopupText()
        {
            while (_popupPool.Count > 0)
            {
                var pooled = _popupPool.Dequeue();
                if (pooled != null)
                {
                    pooled.gameObject.SetActive(true);
                    return pooled;
                }
            }
            var go = new GameObject("Popup", typeof(RectTransform), typeof(Text), typeof(Outline));
            go.transform.SetParent(_layerRoot, false);
            var lbl = go.GetComponent<Text>();
            lbl.raycastTarget = false;
            lbl.fontStyle = FontStyle.Bold;
            lbl.alignment = TextAnchor.MiddleCenter;
            lbl.horizontalOverflow = HorizontalWrapMode.Overflow;
            lbl.verticalOverflow = VerticalWrapMode.Overflow;

            var outline = go.GetComponent<Outline>();
            outline.effectColor = new Color(0.05f, 0.08f, 0.07f, 0.92f);
            outline.effectDistance = new Vector2(2f, -2f);
            return lbl;
        }

        private void ReturnPopupText(Text lbl)
        {
            if (lbl == null) return;
            if (_popupPool.Count >= MaxPooledWidgets)
            {
                Destroy(lbl.gameObject);
                return;
            }
            lbl.text = string.Empty;
            lbl.gameObject.SetActive(false);
            _popupPool.Enqueue(lbl);
        }

        public void SpawnOneShotFx(string fxId, float normX, float normY, float sizePx = 280f)
        {
            if (_layerRoot == null || _registry == null || string.IsNullOrEmpty(fxId)) return;
            var clip = _registry.FindFxClip(fxId);
            if (clip.frames == null || clip.frames.Length == 0) return;

            var img = RentVfxImage(fxId);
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
            var lbl = RentPopupText();
            lbl.font = _font;
            lbl.fontSize = fontSize;
            lbl.color = color;
            lbl.text = text;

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
            _shakeMaxPx = Mathf.Max(_shakeMaxPx, intensityPx);
            _trauma = Mathf.Clamp01(_trauma + Mathf.Clamp(intensityPx / 18f, 0.35f, 0.85f));
            if (durationSec > 0.05f)
            {
                _shakeDecayRate = Mathf.Max(1f / durationSec, 1.5f);
            }
        }

        /// <summary>
        /// Brief 30-60ms unscaled hit-stop impact freeze for heavy crits, Skill3 breaks, and Resonance bursts.
        /// Network polling uses unscaledTime so multiplayer ticks stay unaffected.
        /// </summary>
        public void TriggerHitStop(float durationSec = 0.045f)
        {
            float clamped = Mathf.Clamp(durationSec, 0.025f, 0.065f);
            _hitStopRemaining = Mathf.Max(_hitStopRemaining, clamped);
            if (Time.timeScale > 0.06f)
            {
                Time.timeScale = 0.05f;
            }
        }

        private void OnDisable()
        {
            if (_hitStopRemaining > 0f)
            {
                _hitStopRemaining = 0f;
                Time.timeScale = 1f;
            }
        }

        private void OnDestroy()
        {
            if (_hitStopRemaining > 0f)
            {
                _hitStopRemaining = 0f;
                Time.timeScale = 1f;
            }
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
            float unscaledDt = Time.unscaledDeltaTime;

            if (_hitStopRemaining > 0f)
            {
                _hitStopRemaining -= unscaledDt;
                if (_hitStopRemaining <= 0f)
                {
                    _hitStopRemaining = 0f;
                    Time.timeScale = 1f;
                }
            }

            for (int i = _activeVfx.Count - 1; i >= 0; i--)
            {
                var v = _activeVfx[i];
                if (v.Image == null) { _activeVfx.RemoveAt(i); continue; }
                v.Elapsed += dt;
                int frame = Mathf.FloorToInt(v.Elapsed * v.Fps);
                if (frame >= v.Frames.Length)
                {
                    ReturnVfxImage(v.Image);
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
                float easeOut = 1f - (1f - t) * (1f - t);
                p.Rect.anchoredPosition = p.StartOffset + new Vector2(0f, p.RisePx * easeOut);
                // Punchy pop-in bounce scale during first 140ms for crisp combat impact feel
                float popScale = p.Elapsed < 0.14f
                    ? Mathf.Lerp(1.38f, 1.0f, p.Elapsed / 0.14f)
                    : 1f;
                p.Rect.localScale = new Vector3(popScale, popScale, 1f);
                var c = p.BaseColor;
                c.a = t < 0.65f ? 1f : Mathf.Lerp(1f, 0f, (t - 0.65f) / 0.35f);
                p.Label.color = c;
                if (p.Elapsed >= p.Duration)
                {
                    p.Rect.localScale = Vector3.one;
                    ReturnPopupText(p.Label);
                    _activePopups.RemoveAt(i);
                }
            }

            if (_shakeTarget != null && _trauma > 0f)
            {
                _shakePhase += unscaledDt;
                float shake = _shakeMaxPx * (_trauma * _trauma);
                _shakeTarget.anchoredPosition = new Vector2(
                    Mathf.Sin(_shakePhase * 53.1f) * shake,
                    Mathf.Cos(_shakePhase * 47.3f) * shake);
                _trauma = Mathf.Max(0f, _trauma - _shakeDecayRate * unscaledDt);
                if (_trauma <= 0f)
                {
                    _shakeTarget.anchoredPosition = Vector2.zero;
                    _shakeMaxPx = 0f;
                }
            }
        }
    }
}
