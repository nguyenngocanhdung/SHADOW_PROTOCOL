using System;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Xác định chế độ điều khiển theo nền tảng build và cung cấp helper đọc phím bằng Input System (New),
/// không dùng UnityEngine.Input cũ để tương thích hoàn toàn khi Active Input Handling = Input System Package (New).
/// </summary>
public static class PlatformInput
{
    public static bool SimulateMobileInEditor { get; set; }

    public static bool IsMobile
    {
        get
        {
#if UNITY_EDITOR
            return SimulateMobileInEditor || Application.isMobilePlatform;
#elif UNITY_ANDROID || UNITY_IOS
            return true;
#else
            return Application.isMobilePlatform;
#endif
        }
    }

    public static bool IsDesktop => !IsMobile;

    /// <summary>Kiểm tra phím ESC vừa được bấm trong frame này (Input System mới).</summary>
    public static bool WasEscapePressedThisFrame()
    {
        Keyboard kb = Keyboard.current;
        return kb != null && kb.escapeKey.wasPressedThisFrame;
    }

    /// <summary>
    /// Kiểm tra một KeyCode (giữ nguyên tương thích Inspector) vừa được bấm trong frame này bằng Input System mới.
    /// </summary>
    public static bool WasKeyPressedThisFrame(KeyCode keyCode)
    {
        Keyboard kb = Keyboard.current;
        if (kb == null || keyCode == KeyCode.None) return false;

        Key key = KeyCodeToInputSystemKey(keyCode);
        if (key == Key.None) return false;

        return kb[key].wasPressedThisFrame;
    }

    private static Key KeyCodeToInputSystemKey(KeyCode keyCode)
    {
        switch (keyCode)
        {
            case KeyCode.E: return Key.E;
            case KeyCode.Q: return Key.Q;
            case KeyCode.F: return Key.F;
            case KeyCode.Escape: return Key.Escape;
            case KeyCode.Space: return Key.Space;
            case KeyCode.Return: return Key.Enter;
            case KeyCode.Tab: return Key.Tab;
            case KeyCode.LeftShift: return Key.LeftShift;
            case KeyCode.RightShift: return Key.RightShift;
            case KeyCode.LeftControl: return Key.LeftCtrl;
            case KeyCode.RightControl: return Key.RightCtrl;
            case KeyCode.Alpha0: return Key.Digit0;
            case KeyCode.Alpha1: return Key.Digit1;
            case KeyCode.Alpha2: return Key.Digit2;
            case KeyCode.Alpha3: return Key.Digit3;
            case KeyCode.Alpha4: return Key.Digit4;
            case KeyCode.Alpha5: return Key.Digit5;
            case KeyCode.Alpha6: return Key.Digit6;
            case KeyCode.Alpha7: return Key.Digit7;
            case KeyCode.Alpha8: return Key.Digit8;
            case KeyCode.Alpha9: return Key.Digit9;
            default:
                return Enum.TryParse(keyCode.ToString(), true, out Key parsed) ? parsed : Key.None;
        }
    }
}
