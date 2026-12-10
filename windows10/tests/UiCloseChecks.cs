// SPDX-License-Identifier: GPL-3.0-or-later
using System;
using System.IO;
using System.Windows.Controls;
using D3SaveEditor.Gui;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using static D3SaveEditor.Tests.WpfUi;

namespace D3SaveEditor.Tests
{
    internal static class UiCloseChecks
    {
        internal static void Run(string folder)
        {
            const string draftEnergy = "129";
            const string nextEnergy = "130";
            string path = Path.Combine(folder, "fixture32");
            byte[] original = File.ReadAllBytes(path);
            var view = new MainView(folder, Path.Combine(folder, "profile"));
            bool closed = false;
            view.Closed += (sender, args) => closed = true;

            try
            {
                view.Show();
                Assert.IsTrue(view.OpenPath(path));
                Update(view);
                var energy = Field<TextBox>(view, "EnergyInput");
                energy.SetCurrentValue(TextBox.TextProperty, draftEnergy);
                string dirtyTitle = view.Title;
                Assert.IsTrue(dirtyTitle.StartsWith("*", StringComparison.Ordinal));

                var confirmation = RespondToDialogs(view,
                    owner => Win32TestUi.AnswerConfirmation(owner, Win32TestUi.No));
                view.Close();
                confirmation.GetAwaiter().GetResult();

                Assert.IsFalse(closed);
                Assert.IsTrue(view.IsVisible);
                Assert.AreEqual(dirtyTitle, view.Title);
                Assert.AreEqual(draftEnergy, energy.Text);
                Assert.IsTrue(energy.IsVisible && energy.IsEnabled && !energy.IsReadOnly);
                energy.SetCurrentValue(TextBox.TextProperty, nextEnergy);
                Assert.AreEqual(nextEnergy, energy.Text);
                CollectionAssert.AreEqual(original, File.ReadAllBytes(path));
            }
            finally
            {
                if (!closed)
                {
                    var reset = Field<Button>(view, "ResetButton");
                    if (reset.IsEnabled)
                        Click(reset);
                    view.Close();
                }
            }
        }
    }
}
