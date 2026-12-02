using System;
using System.ComponentModel.Design;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using Microsoft;
using Microsoft.VisualStudio;
using Microsoft.VisualStudio.Shell;
using Microsoft.VisualStudio.Shell.Interop;
using IOleCommandTarget = Microsoft.VisualStudio.OLE.Interop.IOleCommandTarget;
using OLECMD = Microsoft.VisualStudio.OLE.Interop.OLECMD;
using OLECMDF = Microsoft.VisualStudio.OLE.Interop.OLECMDF;
using Task = System.Threading.Tasks.Task;

namespace OpenInFileExplorer
{
    internal sealed class OpenInFileExplorerCommand
    {
        private readonly AsyncPackage _package;
        private readonly IVsMonitorSelection _monitorSelection;
        private readonly IOleCommandTarget _commandDispatcher;

        private OpenInFileExplorerCommand(AsyncPackage package, OleMenuCommandService commandService, IVsMonitorSelection monitorSelection, IOleCommandTarget commandDispatcher)
        {
            ThreadHelper.ThrowIfNotOnUIThread();

            _package = package;
            _monitorSelection = monitorSelection;
            _commandDispatcher = commandDispatcher;

            AddCommand(commandService, PackageIds.OpenInFileExplorerCommandId, GetActiveDocumentPath);
            AddCommand(commandService, PackageIds.OpenInFileExplorerSolutionExplorerCommandId, GetSelectedItemPath, IsBuiltInBrowseToFileVisible);
            AddCommand(commandService, PackageIds.OpenInFileExplorerGitChangesCommandId, GetGitChangesItemPath);
        }

        public static async Task InitializeAsync(AsyncPackage package)
        {
            await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync(package.DisposalToken);

            var commandService = await package.GetServiceAsync(typeof(IMenuCommandService)) as OleMenuCommandService;
            var monitorSelection = await package.GetServiceAsync(typeof(SVsShellMonitorSelection)) as IVsMonitorSelection;
            Assumes.Present(commandService);
            Assumes.Present(monitorSelection);

            // Optional: only used to avoid a duplicate of Visual Studio's own command. Null is handled.
            var commandDispatcher = await package.GetServiceAsync(typeof(SUIHostCommandDispatcher)) as IOleCommandTarget;

            _ = new OpenInFileExplorerCommand(package, commandService, monitorSelection, commandDispatcher);
        }

        /// <param name="isDuplicate">
        /// Optional. Returns true when Visual Studio already shows an equivalent command, so ours is hidden.
        /// </param>
        private void AddCommand(OleMenuCommandService commandService, int commandId, Func<string> getPath, Func<bool> isDuplicate = null)
        {
            var command = new OleMenuCommand(
                (sender, e) =>
                {
                    ThreadHelper.ThrowIfNotOnUIThread();
                    OpenInExplorer(getPath());
                },
                new CommandID(PackageIds.CommandSet, commandId));

            command.BeforeQueryStatus += (sender, e) =>
            {
                ThreadHelper.ThrowIfNotOnUIThread();
                bool available = getPath() != null && !(isDuplicate?.Invoke() ?? false);
                command.Visible = available;
                command.Enabled = available;
            };

            commandService.AddCommand(command);
        }

        private void OpenInExplorer(string path) 
        {
            ThreadHelper.ThrowIfNotOnUIThread();

            if (path == null)
            {
                return;
            }

            string arguments;
            if (File.Exists(path))
            {
                arguments = "/select,\"" + path + "\"";
            }
            else if (Directory.Exists(path))
            {
                arguments = "\"" + path + "\"";
            }
            else
            {
                ShowWarning("The file or folder does not exist on disk:\n" + path);
                return;
            }

            try
            {
                using (Process.Start(new ProcessStartInfo
                {
                    FileName = "explorer.exe",
                    Arguments = arguments,
                    UseShellExecute = true,
                }))
                {
                }
            }
            catch (Exception ex)
            {
                ShowWarning("Failed to open File Explorer:\n" + ex.Message);
            }
        }

        private void ShowWarning(string message)
        {
            ThreadHelper.ThrowIfNotOnUIThread();

            VsShellUtilities.ShowMessageBox(
                _package,
                message,
                "Open in File Explorer",
                OLEMSGICON.OLEMSGICON_WARNING,
                OLEMSGBUTTON.OLEMSGBUTTON_OK,
                OLEMSGDEFBUTTON.OLEMSGDEFBUTTON_FIRST);
        }

        private string GetActiveDocumentPath()
        {
            ThreadHelper.ThrowIfNotOnUIThread();

            if (ErrorHandler.Failed(_monitorSelection.GetCurrentElementValue((uint)VSConstants.VSSELELEMID.SEID_DocumentFrame, out object frameObj))
                || !(frameObj is IVsWindowFrame frame))
            {
                return null;
            }

            if (ErrorHandler.Failed(frame.GetProperty((int)__VSFPROPID.VSFPROPID_pszMkDocument, out object mkDocument)))
            {
                return null;
            }

            return ToAbsolutePath(mkDocument as string);
        }

        /// <summary>
        /// Path of the single item selected in Solution Explorer, or null.
        /// Multiple selected items are not supported.
        /// </summary>
        private string GetSelectedItemPath()
        {
            ThreadHelper.ThrowIfNotOnUIThread();

            IntPtr hierarchyPtr = IntPtr.Zero;
            IntPtr selectionContainerPtr = IntPtr.Zero;
            try
            {
                if (ErrorHandler.Failed(_monitorSelection.GetCurrentSelection(out hierarchyPtr, out uint itemId, out IVsMultiItemSelect multiSelect, out selectionContainerPtr))
                    || multiSelect != null
                    || hierarchyPtr == IntPtr.Zero
                    || itemId == (uint)VSConstants.VSITEMID.Nil
                    || itemId == (uint)VSConstants.VSITEMID.Selection)
                {
                    return null;
                }

                if (!(Marshal.GetObjectForIUnknown(hierarchyPtr) is IVsProject project)
                    || ErrorHandler.Failed(project.GetMkDocument(itemId, out string path)))
                {
                    return null;
                }

                return ToAbsolutePath(path);
            }
            finally
            {
                if (hierarchyPtr != IntPtr.Zero)
                {
                    Marshal.Release(hierarchyPtr);
                }

                if (selectionContainerPtr != IntPtr.Zero)
                {
                    Marshal.Release(selectionContainerPtr);
                }
            }
        }

        private string GetGitChangesItemPath()
        {
            ThreadHelper.ThrowIfNotOnUIThread();

            return ToAbsolutePath(GitChangesSelection.GetSelectedPath(_monitorSelection));
        }

        /// <summary>
        /// True when Visual Studio's own "Open in File Explorer" (cmdidBrowseToFileInExplorer) is shown for the
        /// current Solution Explorer selection. It sits in the same menu group as ours, and some Visual Studio
        /// versions and project types show it, so ours is hidden to avoid a duplicate.
        /// </summary>
        private bool IsBuiltInBrowseToFileVisible()
        {
            ThreadHelper.ThrowIfNotOnUIThread();

            if (_commandDispatcher == null)
            {
                return false;
            }

            Guid commandGroup = VSConstants.VSStd2K;
            var commands = new[] { new OLECMD { cmdID = PackageIds.BuiltInBrowseToFileInExplorerCommandId } };
            if (ErrorHandler.Failed(_commandDispatcher.QueryStatus(ref commandGroup, 1, commands, IntPtr.Zero)))
            {
                return false;
            }

            var flags = (OLECMDF)commands[0].cmdf;
            return flags.HasFlag(OLECMDF.OLECMDF_SUPPORTED)
                && flags.HasFlag(OLECMDF.OLECMDF_ENABLED)
                && !flags.HasFlag(OLECMDF.OLECMDF_INVISIBLE);
        }

        private static string ToAbsolutePath(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                return null;
            }

            try
            {
                return Path.IsPathRooted(path) ? Path.GetFullPath(path) : null;
            }
            catch (Exception)
            {
                return null;
            }
        }
    }
}
