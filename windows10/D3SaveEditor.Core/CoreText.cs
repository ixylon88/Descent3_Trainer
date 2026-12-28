// SPDX-License-Identifier: GPL-3.0-or-later
using System;
using System.Globalization;
using System.Resources;

[assembly: NeutralResourcesLanguage("en")]

namespace D3SaveEditor.Core {
    public static class CoreText {
        private static readonly ResourceManager Messages = new ResourceManager(
            "D3SaveEditor.Core.Resources.Messages", typeof(CoreText).Assembly);

        internal static string Text(string key, params object[] arguments) {
            string value = Messages.GetString(key) ?? throw new InvalidOperationException($"Missing core resource: {key}");
            return FormatResource(value, arguments);
        }

        public static string FormatResource(string template, params object[] arguments) {
            var culture = CultureInfo.CurrentUICulture;
            // Apply Swiss spelling before inserting names, file paths or other save data.
            if (culture.Name == "de-CH")
                template = template.Replace("ß", "ss").Replace("ẞ", "SS").Replace('„', '«').Replace('“', '»');
            return arguments.Length == 0 ? template : string.Format(culture, template, arguments);
        }
    }
}
