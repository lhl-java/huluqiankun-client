using HuluQiankun.Platform;
using UnityEngine;

namespace HuluQiankun.UI
{
    /// <summary>
    /// Adapts root RectTransform to mobile notches, foldables, WeChat/Douyin capsule buttons,
    /// 16:10 Steam Deck margins, and TV overscan safe areas via IPlatformService.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public sealed class HuliSafeAreaFitter : MonoBehaviour
    {
        private RectTransform _rt;
        private Vector2Int _lastScreen;

        private void Awake()
        {
            _rt = GetComponent<RectTransform>();
            Apply();
        }

        private void OnRectTransformDimensionsChange()
        {
            if (Screen.width != _lastScreen.x || Screen.height != _lastScreen.y)
            {
                Apply();
            }
        }

        public void Apply()
        {
            if (_rt == null || Screen.width <= 0 || Screen.height <= 0) return;
            _lastScreen = new Vector2Int(Screen.width, Screen.height);
            var pad = PlatformServiceLocator.Current.GetSafeAreaPadding();
            var minX = Mathf.Clamp01(pad.LeftPx / Screen.width);
            var minY = Mathf.Clamp01(pad.BottomPx / Screen.height);
            var maxX = Mathf.Clamp01(1f - pad.RightPx / Screen.width);
            var maxY = Mathf.Clamp01(1f - pad.TopPx / Screen.height);
            _rt.anchorMin = new Vector2(minX, minY);
            _rt.anchorMax = new Vector2(maxX, maxY);
            _rt.offsetMin = Vector2.zero;
            _rt.offsetMax = Vector2.zero;
        }
    }
}
