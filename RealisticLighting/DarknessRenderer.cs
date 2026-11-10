using System;
using UnityEngine;

namespace RealisticLighting
{
    /// <summary>
    /// 挂在 baseCamera 上的后处理：游戏把合成完灯光的场景写进全局纹理 _LitTex
    /// （CameraRenderTexture.resultTexture），本组件在它之后运行，直接把逐格暗度
    /// 以预乘 alpha 混合画到 _LitTex 上——输出 = 场景 × (1 - 暗度)。
    /// UI、overlay 相机在 uiCamera 阶段才合成，不会跟着变暗。
    /// </summary>
    internal sealed class DarknessRenderer : MonoBehaviour
    {
        private const string DarkenShaderName = "Sprites/Default";
        private const float OverlayFadeSpeed = 4f;

        private Camera attachedCamera;
        private CameraRenderTexture sceneTexture;
        private LuxGridTexture luxGrid;
        private Material darkenMaterial;
        private float overlayFade = 1f;
        private bool broken;
        private bool shaderMissingLogged;

        private void OnEnable()
        {
            this.attachedCamera = this.GetComponent<Camera>();
            this.sceneTexture = this.GetComponent<CameraRenderTexture>();
            this.luxGrid = new LuxGridTexture();
        }

        private void OnDisable()
        {
            this.ReleaseMaterial();
            if (this.luxGrid != null)
            {
                this.luxGrid.Destroy();
                this.luxGrid = null;
            }
        }

        private void OnRenderImage(RenderTexture source, RenderTexture destination)
        {
            if (this.broken || source == null || destination == null)
            {
                Graphics.Blit(source, destination);
                return;
            }

            try
            {
                this.RunDarkness(source, destination);
            }
            catch (Exception exception)
            {
                this.broken = true;
                Debug.LogWarning("[RealisticLighting] 暗化渲染失败，本会话内停用并回退原画面：" + exception);
                Graphics.Blit(source, destination);
            }
        }

        private void RunDarkness(RenderTexture source, RenderTexture destination)
        {
            if (!RealisticLightingSettings.Enabled ||
                Game.Instance == null ||
                this.attachedCamera == null ||
                this.sceneTexture == null ||
                !this.EnsureDarkenMaterial())
            {
                Graphics.Blit(source, destination);
                return;
            }

            RenderTexture sceneLit = this.sceneTexture.GetTexture();
            if (sceneLit == null)
            {
                Graphics.Blit(source, destination);
                return;
            }

            // overlay（温度/管道等查看模式）打开时把暗度整体淡出，方便操作。
            bool overlayOpen = SimDebugView.Instance != null &&
                SimDebugView.Instance.GetMode() != OverlayModes.None.ID;
            float targetFade = overlayOpen && RealisticLightingSettings.OverlayFullBright ? 0f : 1f;
            this.overlayFade = Mathf.MoveTowards(
                this.overlayFade,
                targetFade,
                Time.unscaledDeltaTime * OverlayFadeSpeed);
            if (this.overlayFade <= 0.001f)
            {
                Graphics.Blit(source, destination);
                return;
            }

            if (this.luxGrid == null || !this.luxGrid.EnsureGrid())
            {
                Graphics.Blit(source, destination);
                return;
            }

            float halfHeight = this.attachedCamera.orthographicSize;
            float halfWidth = halfHeight * this.attachedCamera.aspect;
            Vector3 cameraPosition = this.attachedCamera.transform.GetPosition();
            float minX = cameraPosition.x - halfWidth;
            float maxX = cameraPosition.x + halfWidth;
            float minY = cameraPosition.y - halfHeight;
            float maxY = cameraPosition.y + halfHeight;

            this.luxGrid.UpdateWorldRect(minX, minY, maxX, maxY, this.overlayFade);
            this.darkenMaterial.mainTexture = this.luxGrid.Texture;

            // 直接把暗度画进 _LitTex：混合在硬件混合阶段读取帧缓冲，无需拷贝临时纹理。
            Graphics.SetRenderTarget(sceneLit);
            GL.PushMatrix();
            GL.LoadOrtho();
            this.darkenMaterial.SetPass(0);
            GL.Begin(GL.QUADS);
            GL.Color(Color.white);
            float u0 = minX / Grid.WidthInCells;
            float u1 = maxX / Grid.WidthInCells;
            float v0 = minY / Grid.HeightInCells;
            float v1 = maxY / Grid.HeightInCells;
            GL.TexCoord2(u0, v0);
            GL.Vertex3(0f, 0f, 0f);
            GL.TexCoord2(u1, v0);
            GL.Vertex3(1f, 0f, 0f);
            GL.TexCoord2(u1, v1);
            GL.Vertex3(1f, 1f, 0f);
            GL.TexCoord2(u0, v1);
            GL.Vertex3(0f, 1f, 0f);
            GL.End();
            GL.PopMatrix();
            Graphics.SetRenderTarget(destination);

            // dest 与原版 CameraRenderTexture 一致不写内容，下游 uiCamera 直接采样 _LitTex。
        }

        private bool EnsureDarkenMaterial()
        {
            if (this.darkenMaterial != null)
            {
                return true;
            }

            Shader shader = Shader.Find(DarkenShaderName);
            if (shader == null)
            {
                if (!this.shaderMissingLogged)
                {
                    this.shaderMissingLogged = true;
                    Debug.LogWarning("[RealisticLighting] 找不到内置 shader " + DarkenShaderName + "，暗化停用。");
                }

                return false;
            }

            this.darkenMaterial = new Material(shader)
            {
                hideFlags = HideFlags.HideAndDontSave,
                name = "RealisticLighting.Darken"
            };
            return true;
        }

        private void ReleaseMaterial()
        {
            if (this.darkenMaterial != null)
            {
                Destroy(this.darkenMaterial);
                this.darkenMaterial = null;
            }
        }
    }
}
