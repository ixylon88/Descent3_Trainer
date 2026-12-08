// SPDX-License-Identifier: GPL-3.0-or-later
using System;
using System.IO;
using System.Linq;
using System.Windows.Controls;
using D3SaveEditor.Core;
using D3SaveEditor.Gui;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using static D3SaveEditor.Tests.WpfUi;

namespace D3SaveEditor.Tests
{
    internal static class UiRejectedSaveChecks
    {
        internal static void Run(string folder)
        {
            const string draftEnergy = "137";
            string validPath = Path.Combine(folder, "saveg000");
            string damagedPath = Path.Combine(folder, "saveg-damaged");
            File.Copy(Path.Combine(folder, "fixture32"), validPath);
            byte[] original = File.ReadAllBytes(validPath);
            byte[] damaged = original.Take(64).ToArray();
            File.WriteAllBytes(damagedPath, damaged);

            var view = new MainView(folder, Path.Combine(folder, "profile"));
            try
            {
                view.Show();
                Assert.IsTrue(view.OpenPath(validPath));
                Update(view);
                var energy = Field<TextBox>(view, "EnergyInput");
                var tabs = Field<TabControl>(view, "EditorTabs");
                var inventory = Field<TabItem>(view, "InventoryTab");
                var save = Field<Button>(view, "SaveButton");
                var loadedName = Field<TextBlock>(view, "SaveTitle").Text;
                energy.SetCurrentValue(TextBox.TextProperty, draftEnergy);
                tabs.SelectedItem = inventory;
                Update(view);
                string dirtyTitle = view.Title;
                Assert.IsTrue(dirtyTitle.StartsWith("*", StringComparison.Ordinal));

                var dialogs = RespondToDialogs(view, owner =>
                {
                    Win32TestUi.AnswerConfirmation(owner, Win32TestUi.Yes);
                    Win32TestUi.AcknowledgeMessageBox(owner);
                });

                bool opened = view.OpenPath(damagedPath);
                try
                {
                    dialogs.GetAwaiter().GetResult();
                }
                catch (TimeoutException ex)
                {
                    throw new InvalidOperationException(
                        $"Opening the damaged save reported '{Field<TextBlock>(view, "Status").Text}'.", ex);
                }
                Update(view);
                Assert.IsFalse(opened);
                Assert.AreSame(inventory, tabs.SelectedItem);
                Assert.AreEqual(loadedName, Field<TextBlock>(view, "SaveTitle").Text);
                Assert.AreEqual(dirtyTitle, view.Title);
                Assert.AreEqual(draftEnergy, energy.Text);
                Assert.IsTrue(save.IsEnabled);
                CollectionAssert.AreEqual(original, File.ReadAllBytes(validPath));
                CollectionAssert.AreEqual(damaged, File.ReadAllBytes(damagedPath));

                Click(save);
                Assert.AreEqual(137f, SaveFiles.Open(validPath).Energy);
                string backup = Directory.GetFiles(folder, "saveg000.bak-*").Single();
                CollectionAssert.AreEqual(original, File.ReadAllBytes(backup));
                CollectionAssert.AreEqual(damaged, File.ReadAllBytes(damagedPath));
            }
            finally
            {
                var reset = Field<Button>(view, "ResetButton");
                if (reset.IsEnabled)
                    Click(reset);
                view.Close();
            }
        }
    }
}
