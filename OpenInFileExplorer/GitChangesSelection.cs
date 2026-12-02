using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using Microsoft.VisualStudio;
using Microsoft.VisualStudio.Shell;
using Microsoft.VisualStudio.Shell.Interop;

namespace OpenInFileExplorer
{
    /// <remarks>
    /// The Git Changes window does not publish its selection to Visual Studio (unlike Solution Explorer),
    /// so this finds the window's internal view models by type name and reads their properties by reflection.
    /// If a future Visual Studio version changes them, this returns null and the command stays hidden.
    /// </remarks>
    internal static class GitChangesSelection
    {
        private const string ChangesViewModelTypeName = "Microsoft.TeamFoundation.Git.Controls.PendingChanges.ChangesSectionViewModel";
        private const BindingFlags InstanceMembers = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        public static string GetSelectedPath(IVsMonitorSelection monitorSelection)
        {
            ThreadHelper.ThrowIfNotOnUIThread();

            try
            {
                if (!(GetActiveToolWindowContent(monitorSelection) is DependencyObject content))
                {
                    return null;
                }

                IList selectedItems = GetSelectedItems(content);
                if (selectedItems == null || selectedItems.Count != 1)
                {
                    return null;
                }

                // For a file this is its full path. For a folder in tree view it is the folder's full path,
                // built from the tree nodes above it.
                return GetPropertyValue(selectedItems[0], "ItemPath") as string;
            }
            catch (Exception)
            {
                return null;
            }
        }

        private static object GetActiveToolWindowContent(IVsMonitorSelection monitorSelection)
        {
            ThreadHelper.ThrowIfNotOnUIThread();

            if (ErrorHandler.Failed(monitorSelection.GetCurrentElementValue((uint)VSConstants.VSSELELEMID.SEID_WindowFrame, out object frameObj))
                || !(frameObj is IVsWindowFrame frame)
                || ErrorHandler.Failed(frame.GetProperty((int)__VSFPROPID.VSFPROPID_DocView, out object docView)))
            {
                return null;
            }

            return (docView as ToolWindowPane)?.Content;
        }

        private static IList GetSelectedItems(DependencyObject content)
        {
            object focusedViewModel = FindViewModelAround(FocusManager.GetFocusedElement(FocusManager.GetFocusScope(content)) as DependencyObject, content);
            if (focusedViewModel != null)
            {
                return GetPropertyValue(focusedViewModel, "SelectedItems") as IList;
            }

            IList result = null;
            foreach (object viewModel in FindViewModels(content))
            {
                if (GetPropertyValue(viewModel, "SelectedItems") is IList items && items.Count > 0)
                {
                    if (result != null)
                    {
                        return null;
                    }

                    result = items;
                }
            }

            return result;
        }

        private static object FindViewModelAround(DependencyObject element, DependencyObject content)
        {
            object viewModel = null;
            for (DependencyObject current = element; current != null; current = GetParent(current))
            {
                if (viewModel == null && current is FrameworkElement fe && IsChangesViewModel(fe.DataContext))
                {
                    viewModel = fe.DataContext;
                }

                if (current == content)
                {
                    return viewModel;
                }
            }

            return null;
        }

        private static IEnumerable<object> FindViewModels(DependencyObject root)
        {
            var found = new HashSet<object>();
            var pending = new Stack<DependencyObject>();
            pending.Push(root);

            while (pending.Count > 0)
            {
                DependencyObject current = pending.Pop();

                if (current is FrameworkElement fe && IsChangesViewModel(fe.DataContext) && found.Add(fe.DataContext))
                {
                    yield return fe.DataContext;
                }

                if (current is Visual || current is System.Windows.Media.Media3D.Visual3D)
                {
                    int count = VisualTreeHelper.GetChildrenCount(current);
                    for (int i = 0; i < count; i++)
                    {
                        pending.Push(VisualTreeHelper.GetChild(current, i));
                    }
                }
            }
        }

        private static DependencyObject GetParent(DependencyObject element)
        {
            if (element is Visual || element is System.Windows.Media.Media3D.Visual3D)
            {
                return VisualTreeHelper.GetParent(element) ?? LogicalTreeHelper.GetParent(element);
            }

            return LogicalTreeHelper.GetParent(element);
        }

        private static bool IsChangesViewModel(object obj)
        {
            for (Type type = obj?.GetType(); type != null; type = type.BaseType)
            {
                if (type.FullName == ChangesViewModelTypeName)
                {
                    return true;
                }
            }

            return false;
        }

        private static object GetPropertyValue(object obj, string name)
        {
            return obj?.GetType().GetProperty(name, InstanceMembers)?.GetValue(obj);
        }
    }
}
