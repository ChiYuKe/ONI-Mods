using UnityEngine;

namespace RealisticLighting
{
    /// <summary>
    /// 常驻引导组件：等 baseCamera 就绪后把 DarknessRenderer 挂上去。
    /// 重开档/切星体时相机会随场景重建，这里每帧幂等检查，掉了就补。
    /// </summary>
    internal sealed class LightingBootstrap : MonoBehaviour
    {
        public static LightingBootstrap Create()
        {
            GameObject host = new GameObject("RealisticLighting.Bootstrap");
            Object.DontDestroyOnLoad(host);
            host.hideFlags = HideFlags.HideAndDontSave;
            return host.AddComponent<LightingBootstrap>();
        }

        private void Update()
        {
            CameraController controller = CameraController.Instance;
            if (controller == null || controller.baseCamera == null || Game.Instance == null)
            {
                return;
            }

            GameObject cameraObject = controller.baseCamera.gameObject;
            if (cameraObject.GetComponent<DarknessRenderer>() == null)
            {
                cameraObject.AddComponent<DarknessRenderer>();
            }
        }
    }
}
