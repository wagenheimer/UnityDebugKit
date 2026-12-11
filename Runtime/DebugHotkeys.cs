using UnityEngine;

namespace Wagenheimer.DebugKit
{
    /// <summary>Key presses with whichever input backend the project has enabled.</summary>
    internal static class DebugHotkeys
    {
        public static bool Pressed(KeyCode key)
        {
            if (key == KeyCode.None) return false;
#if ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetKeyDown(key);
#elif ENABLE_INPUT_SYSTEM && WAGENHEIMER_INPUTSYSTEM
            // Only function keys are mapped; they are all the kit's defaults use.
            var keyboard = UnityEngine.InputSystem.Keyboard.current;
            if (keyboard == null || key < KeyCode.F1 || key > KeyCode.F12) return false;
            return keyboard[UnityEngine.InputSystem.Key.F1 + (key - KeyCode.F1)].wasPressedThisFrame;
#else
            return false;
#endif
        }
    }
}
