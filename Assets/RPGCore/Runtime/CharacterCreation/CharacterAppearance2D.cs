using UnityEngine;
using UnityEngine.UI;

namespace RPGCore
{
    /// <summary>
    /// Applies 8-channel AppearanceColors to SpriteRenderer(s) via MaterialPropertyBlock
    /// (zero material instancing leaks) and optionally to a Canvas UI Graphic preview.
    /// </summary>
    public class CharacterAppearance2D : MonoBehaviour
    {
        public static readonly int PropUseColorMask = Shader.PropertyToID("_UseColorMask");
        public static readonly int PropColorMaskTex = Shader.PropertyToID("_ColorMaskTex");
        public static readonly int PropColorRed = Shader.PropertyToID("_ColorRed");
        public static readonly int PropColorGreen = Shader.PropertyToID("_ColorGreen");
        public static readonly int PropColorBlue = Shader.PropertyToID("_ColorBlue");
        public static readonly int PropColorCyan = Shader.PropertyToID("_ColorCyan");
        public static readonly int PropColorMagenta = Shader.PropertyToID("_ColorMagenta");
        public static readonly int PropColorYellow = Shader.PropertyToID("_ColorYellow");
        public static readonly int PropColorBlack = Shader.PropertyToID("_ColorBlack");
        public static readonly int PropColorWhite = Shader.PropertyToID("_ColorWhite");

        [Header("Targets")]
        public SpriteRenderer[] TargetRenderers;
        public Graphic TargetUIGraphic;

        [Header("Optional Runtime Color Mask Texture Override")]
        public Texture2D OverrideColorMaskTexture;

        [Header("Active 8-Channel Palette")]
        public AppearanceColors Colors = AppearanceColors.CreateDefault();
        public bool EnableColorMask = true;

        private MaterialPropertyBlock _mpb;

        private void Awake()
        {
            if (TargetRenderers == null || TargetRenderers.Length == 0)
            {
                SpriteRenderer sr = GetComponentInChildren<SpriteRenderer>();
                if (sr != null)
                {
                    TargetRenderers = new SpriteRenderer[] { sr };
                }
            }
            ApplyColors();
        }

        public void SetColors(AppearanceColors colors)
        {
            Colors = colors;
            ApplyColors();
        }

        public void SetChannelColor(ColorChannel channel, Color color)
        {
            Colors.SetChannel(channel, color);
            ApplyColors();
        }

        public void ApplyColors()
        {
            if (_mpb == null)
            {
                _mpb = new MaterialPropertyBlock();
            }

            if (TargetRenderers != null)
            {
                for (int i = 0; i < TargetRenderers.Length; i++)
                {
                    SpriteRenderer sr = TargetRenderers[i];
                    if (sr == null)
                    {
                        continue;
                    }

                    sr.GetPropertyBlock(_mpb);
                    _mpb.SetFloat(PropUseColorMask, EnableColorMask ? 1f : 0f);
                    if (OverrideColorMaskTexture != null)
                    {
                        _mpb.SetTexture(PropColorMaskTex, OverrideColorMaskTexture);
                    }
                    _mpb.SetColor(PropColorRed, Colors.Red);
                    _mpb.SetColor(PropColorGreen, Colors.Green);
                    _mpb.SetColor(PropColorBlue, Colors.Blue);
                    _mpb.SetColor(PropColorCyan, Colors.Cyan);
                    _mpb.SetColor(PropColorMagenta, Colors.Magenta);
                    _mpb.SetColor(PropColorYellow, Colors.Yellow);
                    _mpb.SetColor(PropColorBlack, Colors.Black);
                    _mpb.SetColor(PropColorWhite, Colors.White);
                    sr.SetPropertyBlock(_mpb);
                }
            }

            if (TargetUIGraphic != null && TargetUIGraphic.materialForRendering != null)
            {
                Material mat = TargetUIGraphic.materialForRendering;
                mat.SetFloat(PropUseColorMask, EnableColorMask ? 1f : 0f);
                if (OverrideColorMaskTexture != null)
                {
                    mat.SetTexture(PropColorMaskTex, OverrideColorMaskTexture);
                }
                mat.SetColor(PropColorRed, Colors.Red);
                mat.SetColor(PropColorGreen, Colors.Green);
                mat.SetColor(PropColorBlue, Colors.Blue);
                mat.SetColor(PropColorCyan, Colors.Cyan);
                mat.SetColor(PropColorMagenta, Colors.Magenta);
                mat.SetColor(PropColorYellow, Colors.Yellow);
                mat.SetColor(PropColorBlack, Colors.Black);
                mat.SetColor(PropColorWhite, Colors.White);
            }
        }
    }
}
