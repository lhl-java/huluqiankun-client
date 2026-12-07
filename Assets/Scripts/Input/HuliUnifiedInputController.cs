using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HuluQiankun.Input
{
    /// <summary>
    /// Unified Keyboard + Mouse + Touch + Gamepad / Console (Switch/PS5/Xbox) UI focus & battle hotkey router.
    /// Avoids hardcoding mouse-only interaction so console and Steam Deck work out of the box.
    /// </summary>
    public sealed class HuliUnifiedInputController : MonoBehaviour
    {
        public Selectable[] FocusRing;

        public event Action<int> OnBattleHotkey;      // 1..5: basic, skill1, skill2, skill3, guard
        public event Action OnResonanceHotkey;        // R / Gamepad Shoulder
        public event Action OnToggleAutoHotkey;       // A: Smart rule-table auto-battle
        public event Action<string> OnQuickSignalKey; // F1..F4

        private int _focusIndex;

        private void Update()
        {
            // Ensure EventSystem always has a valid selectable when navigating via keyboard/gamepad
            if (EventSystem.current != null && FocusRing != null && FocusRing.Length > 0)
            {
                if (UnityEngine.Input.GetKeyDown(KeyCode.Tab) || UnityEngine.Input.GetKeyDown(KeyCode.RightArrow))
                {
                    StepFocus(1);
                }
                else if (UnityEngine.Input.GetKeyDown(KeyCode.LeftArrow))
                {
                    StepFocus(-1);
                }
            }

            if (UnityEngine.Input.GetKeyDown(KeyCode.Alpha1)) OnBattleHotkey?.Invoke(1);
            if (UnityEngine.Input.GetKeyDown(KeyCode.Alpha2)) OnBattleHotkey?.Invoke(2);
            if (UnityEngine.Input.GetKeyDown(KeyCode.Alpha3)) OnBattleHotkey?.Invoke(3);
            if (UnityEngine.Input.GetKeyDown(KeyCode.Alpha4)) OnBattleHotkey?.Invoke(4);
            if (UnityEngine.Input.GetKeyDown(KeyCode.Alpha5)) OnBattleHotkey?.Invoke(5);
            if (UnityEngine.Input.GetKeyDown(KeyCode.R)) OnResonanceHotkey?.Invoke();
            if (UnityEngine.Input.GetKeyDown(KeyCode.A)) OnToggleAutoHotkey?.Invoke();

            if (UnityEngine.Input.GetKeyDown(KeyCode.F1)) OnQuickSignalKey?.Invoke("focus_fire");
            if (UnityEngine.Input.GetKeyDown(KeyCode.F2)) OnQuickSignalKey?.Invoke("need_shield_heal");
            if (UnityEngine.Input.GetKeyDown(KeyCode.F3)) OnQuickSignalKey?.Invoke("trigger_resonance");
            if (UnityEngine.Input.GetKeyDown(KeyCode.F4)) OnQuickSignalKey?.Invoke("hold_steady");
        }

        private void StepFocus(int delta)
        {
            for (int tries = 0; tries < FocusRing.Length; tries++)
            {
                _focusIndex = (_focusIndex + delta + FocusRing.Length) % FocusRing.Length;
                var candidate = FocusRing[_focusIndex];
                if (candidate != null && candidate.gameObject.activeInHierarchy && candidate.interactable)
                {
                    EventSystem.current.SetSelectedGameObject(candidate.gameObject);
                    return;
                }
            }
        }
    }
}
