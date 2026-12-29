using UnityEngine;

/// <summary>
/// Xác định chế độ điều khiển theo nền tảng build:
/// - Build PC (Windows/macOS/Linux): IsDesktop = true, IsMobile = false -> chỉ dùng bàn phím & chuột, tắt điều khiển cảm ứng Mobile.
/// - Build Mobile (Android/iOS): IsMobile = true, IsDesktop = false -> chỉ dùng cảm ứng (Joystick + 3 nút Panda Paw + nút Pause), tắt phím bàn phím & ESC.
/// - Trong Unity Editor: tự nhận diện Device Simulator (Application.isMobilePlatform) hoặc bật SimulateMobileInEditor để test nhanh.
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
}
