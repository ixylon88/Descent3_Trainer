// SPDX-License-Identifier: GPL-3.0-or-later
using System.Globalization;

namespace D3SaveEditor.Core
{
    public static class EditorNumber
    {
        public static string Format(float value) => value.ToString("R", CultureInfo.CurrentUICulture);

        // A single point or comma always means a decimal fraction. Keep grouping disabled.
        public static bool TryParse(string text, out float value, float maximum = float.MaxValue)
        {
            value = 0;
            if (!double.TryParse(text?.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture,
                out double number) || double.IsNaN(number) || number < 0)
                return false;

            // A round-trip spelling of Single.MaxValue can be slightly larger as a double.
            value = (float)number;
            return value <= maximum;
        }

        public static string LocalizeDraft(string text, float maximum = float.MaxValue)
        {
            if (!TryParse(text, out _, maximum)) return text;
            // Preserve typed digits, trailing zeroes and exponents through a language change.
            return CultureInfo.CurrentUICulture.NumberFormat.NumberDecimalSeparator == ","
                ? text.Replace('.', ',') : text.Replace(',', '.');
        }
    }
}
