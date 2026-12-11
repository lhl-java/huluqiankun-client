using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace HuluQiankun.Input
{
    /// <summary>
    /// Unified Keyboard + Mouse + Touch + Gamepad / Console (Switch/PS5/Xbox/Steam Deck) UI focus & battle hotkey router.
    /// Supports both the Unity Input System package (Gamepad D-Pad/Stick/Shoulders/Face buttons) and legacy keyboard fallback.
    /// </summary>
    public sealed class HuliUnifiedInputController : MonoBehaviour
    {
        public Selectable[] FocusRing;

        public event Action<int> OnBattleHotkey;      // 1..5: basic, skill1, skill2, skill3, guard
        public event Action OnResonanceHotkey;        // R / Gamepad LB+RB or RightShoulder
        public event Action OnToggleAutoHotkey;       // A / Gamepad Select(LeftShoulder)
        public event Action<string> OnQuickSignalKey; // F1..F4 / Gamepad D-Pad during battle

        private int _focusIndex;
        private float _stickCooldown;

        private void Update()
        {
            if (_stickCooldown > 0f) _stickCooldown -= Time.unscaledDeltaTime;

            bool navNext = false;
            bool navPrev = false;

#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.tabKey.wasPressedThisFrame || kb.rightArrowKey.wasPressedThisFrame || kb.downArrowKey.wasPressedThisFrame) navNext = true;
                if (kb.leftArrowKey.wasPressedThisFrame || kb.upArrowKey.wasPressedThisFrame) navPrev = true;

                if (kb.digit1Key.wasPressedThisFrame) OnBattleHotkey?.Invoke(1);
                if (kb.digit2Key.wasPressedThisFrame) OnBattleHotkey?.Invoke(2);
                if (kb.digit3Key.wasPressedThisFrame) OnBattleHotkey?.Invoke(3);
                if (kb.digit4Key.wasPressedThisFrame) OnBattleHotkey?.Invoke(4);
                if (kb.digit5Key.wasPressedThisFrame) OnBattleHotkey?.Invoke(5);
                if (kb.rKey.wasPressedThisFrame) OnResonanceHotkey?.Invoke();
                if (kb.aKey.wasPressedThisFrame) OnToggleAutoHotkey?.Invoke();

                if (kb.f1Key.wasPressedThisFrame) OnQuickSignalKey?.Invoke("focus_fire");
                if (kb.f2Key.wasPressedThisFrame) OnQuickSignalKey?.Invoke("need_shield_heal");
                if (kb.f3Key.wasPressedThisFrame) OnQuickSignalKey?.Invoke("trigger_resonance");
                if (kb.f4Key.wasPressedThisFrame) OnQuickSignalKey?.Invoke("hold_steady");
            }

            var pad = Gamepad.current;
            if (pad != null)
            {
                if (pad.dpad.right.wasPressedThisFrame || pad.dpad.down.wasPressedThisFrame) navNext = true;
                if (pad.dpad.left.wasPressedThisFrame || pad.dpad.up.wasPressedThisFrame) navPrev = true;

                Vector2 stick = pad.leftStick.ReadValue();
                if (_stickCooldown <= 0f && stick.sqrMagnitude > 0.36f)
                {
                    if (stick.x > 0.55f || stick.y < -0.55f) { navNext = true; _stickCooldown = 0.22f; }
                    else if (stick.x < -0.55f || stick.y > 0.55f) { navPrev = true; _stickCooldown = 0.22f; }
                }

                if (pad.buttonWest.wasPressedThisFrame) OnBattleHotkey?.Invoke(1);
                if (pad.buttonNorth.wasPressedThisFrame) OnBattleHotkey?.Invoke(2);
                if (pad.buttonEast.wasPressedThisFrame) OnBattleHotkey?.Invoke(3);
                if (pad.rightTrigger.wasPressedThisFrame) OnBattleHotkey?.Invoke(4);
                if (pad.leftTrigger.wasPressedThisFrame) OnBattleHotkey?.Invoke(5);
                if (pad.rightShoulder.wasPressedThisFrame) OnResonanceHotkey?.Invoke();
                if (pad.leftShoulder.wasPressedThisFrame) OnToggleAutoHotkey?.Invoke();
            }
#elif ENABLE_LEGACY_INPUT_MANAGER
            if (UnityEngine.Input.GetKeyDown(KeyCode.Tab) || UnityEngine.Input.GetKeyDown(KeyCode.RightArrow) || UnityEngine.Input.GetKeyDown(KeyCode.DownArrow))
                navNext = true;
            if (UnityEngine.Input.GetKeyDown(KeyCode.LeftArrow) || UnityEngine.Input.GetKeyDown(KeyCode.UpArrow))
                navPrev = true;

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
#endif

            if (EventSystem.current != null && FocusRing != null && FocusRing.Length > 0)
            {
                if (navNext) StepFocus(1);
                else if (navPrev) StepFocus(-1);
            }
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
