using System.Collections.Generic;
using UnityEngine;

namespace RealisticLighting
{
    /// <summary>
    /// 逐格亮度纹理：把游戏的勒克斯数据（Grid.LightCount + Grid.exposedToSunlight）转写成
    /// 一张网格大小的 RGBA32 纹理，A 通道存“暗度”，RGB 存预乘后的黑暗颜色。
    /// 每帧只重写相机可视区域，其它区域保留上一次的值（反正看不到）。
    /// </summary>
    internal sealed class LuxGridTexture
    {
        private const int BytesPerPixel = 4;
        private const int VisiblePadding = 4;

        private Texture2D texture;
        private int width;
        private int height;
        private byte[] buffer;

        // 每帧按世界序号缓存阳光强度，避免逐格做 ClusterManager 字典查找。
        private readonly float[] sunlightByWorld = new float[256];
        private readonly bool[] sunlightResolved = new bool[256];

        public Texture2D Texture
        {
            get { return this.texture; }
        }

        /// <summary>网格尺寸变化（新开档/换星体）时重建纹理；网格未就绪返回 false。</summary>
        public bool EnsureGrid()
        {
            if (Grid.CellCount <= 0 || Grid.WidthInCells <= 0 || Grid.HeightInCells <= 0)
            {
                return false;
            }

            if (this.texture != null && this.width == Grid.WidthInCells && this.height == Grid.HeightInCells)
            {
                return true;
            }

            if (this.texture != null)
            {
                Object.Destroy(this.texture);
            }

            this.width = Grid.WidthInCells;
            this.height = Grid.HeightInCells;
            this.buffer = new byte[this.width * this.height * BytesPerPixel];
            this.texture = new Texture2D(this.width, this.height, TextureFormat.RGBA32, false, true)
            {
                name = "RealisticLighting.LuxGrid",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };
            // 新数组本身全零（黑色），只需把 alpha 置为不透明的全黑，避免首帧读到透明数据。
            for (int i = 3; i < this.buffer.Length; i += BytesPerPixel)
            {
                this.buffer[i] = 255;
            }

            this.texture.LoadRawTextureData(this.buffer);
            this.texture.Apply(false, false);
            return true;
        }

        /// <summary>
        /// 重写世界坐标矩形 [minX,maxX]×[minY,maxY] 覆盖到的格子（含 4 格边距）。
        /// darknessScale 为全局暗度系数（overlay 打开时淡向 0）。
        /// </summary>
        public void UpdateWorldRect(float minX, float minY, float maxX, float maxY, float darknessScale)
        {
            if (this.texture == null || darknessScale <= 0.001f)
            {
                return;
            }

            int x0 = Mathf.Clamp(Mathf.FloorToInt(minX) - VisiblePadding, 0, this.width);
            int y0 = Mathf.Clamp(Mathf.FloorToInt(minY) - VisiblePadding, 0, this.height);
            int x1 = Mathf.Clamp(Mathf.CeilToInt(maxX) + VisiblePadding, 0, this.width);
            int y1 = Mathf.Clamp(Mathf.CeilToInt(maxY) + VisiblePadding, 0, this.height);
            if (x1 <= x0 || y1 <= y0)
            {
                return;
            }

            System.Array.Clear(this.sunlightResolved, 0, this.sunlightResolved.Length);

            Color darknessColor = RealisticLightingSettings.DarknessColor;
            float minBrightness = RealisticLightingSettings.MinBrightness;
            float fullBrightLux = RealisticLightingSettings.FullBrightLux;
            float gamma = RealisticLightingSettings.Gamma;
            bool surfaceAlwaysBright = RealisticLightingSettings.SurfaceAlwaysBright;

            unsafe
            {
                byte* sunPtr = Grid.exposedToSunlight;

                for (int y = y0; y < y1; y++)
                {
                    int rowBase = y * this.width;
                    int bufferBase = rowBase * BytesPerPixel;
                    for (int x = x0; x < x1; x++)
                    {
                        int cell = rowBase + x;
                        float light01 = this.ComputeLight01(
                            cell,
                            sunPtr,
                            surfaceAlwaysBright,
                            fullBrightLux,
                            gamma);

                        float brightness = minBrightness + (1f - minBrightness) * light01;
                        float darkness = (1f - brightness) * darknessScale;

                        // 伪随机抖动 ±1/255，减轻暗部渐变的色带。
                        int hash = (x * 73856093) ^ (y * 19349663);
                        int alpha = Mathf.RoundToInt(darkness * 255f) + ((hash >> 4) & 3) - 1;
                        if (alpha < 0)
                        {
                            alpha = 0;
                        }
                        else if (alpha > 255)
                        {
                            alpha = 255;
                        }

                        int offset = bufferBase + x * BytesPerPixel;
                        this.buffer[offset] = (byte)(darknessColor.r * alpha);
                        this.buffer[offset + 1] = (byte)(darknessColor.g * alpha);
                        this.buffer[offset + 2] = (byte)(darknessColor.b * alpha);
                        this.buffer[offset + 3] = (byte)alpha;
                    }
                }
            }

            this.texture.LoadRawTextureData(this.buffer);
            this.texture.Apply(false, false);
        }

        private unsafe float ComputeLight01(
            int cell,
            byte* sunPtr,
            bool surfaceAlwaysBright,
            float fullBrightLux,
            float gamma)
        {
            int lamps = Grid.LightCount[cell];

            if (surfaceAlwaysBright)
            {
                // 地表策略：晒到太阳的格子永远全亮，室内仍然只认灯具。
                if (sunPtr != null && sunPtr[cell] > 0)
                {
                    return 1f;
                }
            }
            else if (sunPtr != null)
            {
                byte exposure = sunPtr[cell];
                if (exposure > 0)
                {
                    lamps += Mathf.RoundToInt(exposure / 255f * this.ResolveSunlight(cell));
                }
            }

            if (lamps <= 0)
            {
                return 0f;
            }

            // 曝光式亮度曲线：低照度平滑过渡，高照度饱和。
            float light01 = 1f - Mathf.Exp(-lamps / Mathf.Max(fullBrightLux, 1f));
            if (gamma != 1f)
            {
                light01 = Mathf.Pow(light01, gamma);
            }

            return light01;
        }

        private float ResolveSunlight(int cell)
        {
            int worldIndex = Grid.WorldIdx[cell];
            if (this.sunlightResolved[worldIndex])
            {
                return this.sunlightByWorld[worldIndex];
            }

            float intensity = Game.Instance != null ? Game.Instance.currentFallbackSunlightIntensity : 0f;
            WorldContainer world = ClusterManager.Instance != null
                ? ClusterManager.Instance.GetWorld(worldIndex)
                : null;
            if (world != null)
            {
                intensity = world.currentSunlightIntensity;
            }

            this.sunlightByWorld[worldIndex] = intensity;
            this.sunlightResolved[worldIndex] = true;
            return intensity;
        }

        public void Destroy()
        {
            if (this.texture != null)
            {
                Object.Destroy(this.texture);
                this.texture = null;
            }
        }
    }
}
