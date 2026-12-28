// SPDX-License-Identifier: GPL-3.0-or-later
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using D3SaveEditor.Gui;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using static D3SaveEditor.Tests.WpfUi;

namespace D3SaveEditor.Tests
{
    internal static class UiBindingChecks
    {
        internal static void Run(string folder)
        {
            var view = new MainView(AppDomain.CurrentDomain.BaseDirectory, Path.Combine(folder, "profile"));
            try
            {
                view.Show();
                Update(view);
                var tabs = Field<TabControl>(view, "EditorTabs");
                var pages = tabs.Items.Cast<TabItem>().ToArray();
                Assert.AreSame(Field<TabItem>(view, "HelpTab"), tabs.SelectedItem);
                CollectionAssert.AreEquivalent(new[] { "ReviewTab", "HelpTab", "WeaponModTab" },
                    pages.Where(page => page.IsEnabled).Select(page => page.Name).ToArray());
                VisitTabs(view, tabs, pages.Where(page => page.IsEnabled), "without a save");

                Assert.IsTrue(view.OpenPath(Path.Combine(folder, "fixture32-loadout")));
                Assert.AreSame(Field<TabItem>(view, "PlayerTab"), tabs.SelectedItem);
                Assert.IsTrue(pages.All(page => page.IsEnabled));
                VisitTabs(view, tabs, pages, "with a loaded save");

                Assert.IsTrue(view.OpenPath(Path.Combine(folder, "fixture32-guidebot")));
                VisitTabs(view, tabs, new[] { Field<TabItem>(view, "GuideBotTab") }, "with a loaded Guide-Bot");
            }
            finally
            {
                view.Close();
            }
        }

        private static void VisitTabs(MainView view, TabControl tabs, IEnumerable<TabItem> pages, string state)
        {
            foreach (string language in new[] { "de", "de-CH", "en" })
            {
                ChangeLanguage(view, language);
                foreach (var page in pages)
                {
                    tabs.SelectedItem = page;
                    Update(view);
                    Assert.AreSame(page, tabs.SelectedItem);

                    var errors = BindingPathErrors(view).Distinct().ToArray();
                    Assert.AreEqual(0, errors.Length,
                        $"{page.Name} ({language}, {state}): {string.Join(Environment.NewLine, errors)}");
                }
            }
        }

        private static IEnumerable<string> BindingPathErrors(DependencyObject root)
        {
            foreach (var element in Elements(root))
            {
                var properties = element.GetLocalValueEnumerator();
                while (properties.MoveNext())
                {
                    var property = properties.Current.Property;
                    var binding = BindingOperations.GetBindingExpressionBase(element, property);
                    if (binding?.Status == BindingStatus.PathError)
                    {
                        var expression = binding as BindingExpression;
                        yield return $"{element.GetType().Name}.{property.Name}: {expression?.ParentBinding.Path?.Path}";
                    }
                }
            }
        }
    }
}
