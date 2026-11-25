using System;
using System.Globalization;
using System.Text;
using UnityEngine;

namespace RPGCore
{
    /// <summary>
    /// Stores the 8 channel swatch colors used by the URP 2D Color Mask (_cm) shaders.
    /// Supports compact hex serialization for save files and multiplayer sync.
    /// </summary>
    [Serializable]
    public struct AppearanceColors
    {
        public Color Red;
        public Color Green;
        public Color Blue;
        public Color Cyan;
        public Color Magenta;
        public Color Yellow;
        public Color Black;
        public Color White;

        public static AppearanceColors CreateDefault()
        {
            AppearanceColors c = new AppearanceColors();
            c.Red = new Color(0.84f, 0.22f, 0.22f, 1f);      // Scarf / Accent
            c.Green = new Color(0.22f, 0.58f, 0.34f, 1f);    // Primary Coat / Tunic
            c.Blue = new Color(0.22f, 0.34f, 0.72f, 1f);     // Secondary / Pants / Boots
            c.Cyan = new Color(0.92f, 0.76f, 0.64f, 1f);     // Skin
            c.Magenta = new Color(0.80f, 0.38f, 0.86f, 1f);  // Weapon / Magic Trim
            c.Yellow = new Color(0.95f, 0.78f, 0.25f, 1f);   // Gold / Buckle / Fur Trim
            c.Black = new Color(0.18f, 0.13f, 0.11f, 1f);    // Hair / Dark Details
            c.White = new Color(0.95f, 0.97f, 1.00f, 1f);    // Eyes / Highlights
            return c;
        }

        public Color GetChannel(ColorChannel channel)
        {
            switch (channel)
            {
                case ColorChannel.Red: return Red;
                case ColorChannel.Green: return Green;
                case ColorChannel.Blue: return Blue;
                case ColorChannel.Cyan: return Cyan;
                case ColorChannel.Magenta: return Magenta;
                case ColorChannel.Yellow: return Yellow;
                case ColorChannel.Black: return Black;
                case ColorChannel.White: return White;
                default: return Color.white;
            }
        }

        public void SetChannel(ColorChannel channel, Color value)
        {
            value.a = 1f;
            switch (channel)
            {
                case ColorChannel.Red: Red = value; break;
                case ColorChannel.Green: Green = value; break;
                case ColorChannel.Blue: Blue = value; break;
                case ColorChannel.Cyan: Cyan = value; break;
                case ColorChannel.Magenta: Magenta = value; break;
                case ColorChannel.Yellow: Yellow = value; break;
                case ColorChannel.Black: Black = value; break;
                case ColorChannel.White: White = value; break;
            }
        }

        /// <summary>
        /// Serializes all 8 RGB channels into a compact 48-character hex string (6 hex chars x 8).
        /// </summary>
        public string ToCompactString()
        {
            StringBuilder sb = new StringBuilder(48);
            for (int i = 0; i < 8; i++)
            {
                Color c = GetChannel((ColorChannel)i);
                int r = Mathf.Clamp(Mathf.RoundToInt(c.r * 255f), 0, 255);
                int g = Mathf.Clamp(Mathf.RoundToInt(c.g * 255f), 0, 255);
                int b = Mathf.Clamp(Mathf.RoundToInt(c.b * 255f), 0, 255);
                sb.AppendFormat("{0:X2}{1:X2}{2:X2}", r, g, b);
            }
            return sb.ToString();
        }

        public static bool TryParseCompact(string compact, out AppearanceColors result)
        {
            result = CreateDefault();
            if (string.IsNullOrEmpty(compact) || compact.Length != 48)
            {
                return false;
            }

            for (int i = 0; i < 8; i++)
            {
                int offset = i * 6;
                int r, g, b;
                if (!int.TryParse(compact.Substring(offset, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out r) ||
                    !int.TryParse(compact.Substring(offset + 2, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out g) ||
                    !int.TryParse(compact.Substring(offset + 4, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out b))
                {
                    return false;
                }
                result.SetChannel((ColorChannel)i, new Color(r / 255f, g / 255f, b / 255f, 1f));
            }
            return true;
        }
    }
}
