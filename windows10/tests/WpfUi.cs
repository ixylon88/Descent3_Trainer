// SPDX-License-Identifier: GPL-3.0-or-later
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Media3D;
using System.Windows.Threading;

namespace D3SaveEditor.Tests
{
    internal static class WpfUi
    {
        internal static T Field<T>(FrameworkElement scope, string name) where T : FrameworkElement
        {
            return scope.FindName(name) as T
                ?? Elements(scope).OfType<T>().FirstOrDefault(element => element.Name == name)
                ?? throw new InvalidOperationException($"{typeof(T).Name} '{name}' not found.");
        }

        internal static IEnumerable<DependencyObject> Elements(DependencyObject root)
        {
            var pending = new Stack<DependencyObject>();
            var visited = new HashSet<DependencyObject>();
            pending.Push(root);
            while (pending.Count > 0)
            {
                var element = pending.Pop();
                if (!visited.Add(element))
                    continue;

                yield return element;

                if (element is FrameworkElement || element is FrameworkContentElement)
                    foreach (var child in LogicalTreeHelper.GetChildren(element).OfType<DependencyObject>())
                        pending.Push(child);
                if (element is Visual || element is Visual3D)
                    for (int i = 0; i < VisualTreeHelper.GetChildrenCount(element); i++)
                        pending.Push(VisualTreeHelper.GetChild(element, i));
            }
        }

        internal static void Click(Button button) => button.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));

        internal static Task RespondToDialogs(Window window, Action<IntPtr> respond)
        {
            var owner = new WindowInteropHelper(window).Handle;
            return Task.Run(() =>
            {
                try
                {
                    respond(owner);
                }
                catch
                {
                    Win32TestUi.DismissOwnedDialog(owner);
                    throw;
                }
            });
        }

        internal static void ChangeLanguage(FrameworkElement window, string code)
        {
            var button = Field<Button>(window, "LanguageButton");
            Click(button);
            var item = button.ContextMenu.Items.Cast<MenuItem>().Single(entry => Equals(entry.Tag, code));
            item.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
        }

        internal static void Update(Window window)
        {
            window.UpdateLayout();
            window.Dispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);
        }
    }
}
