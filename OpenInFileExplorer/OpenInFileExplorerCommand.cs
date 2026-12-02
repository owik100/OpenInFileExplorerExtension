using System;
using System.ComponentModel.Design;
using System.Diagnostics;
using System.IO;
using Microsoft.VisualStudio;
using Microsoft.VisualStudio.Shell;
using Microsoft.VisualStudio.Shell.Interop;
using Microsoft;
using Task = System.Threading.Tasks.Task;

namespace OpenInFileExplorer
{
    internal sealed class OpenInFileExplorerCommand
    {
        private readonly AsyncPackage _package;
        private readonly IVsMonitorSelection _monitorSelection;

        private OpenInFileExplorerCommand(AsyncPackage package, OleMenuCommandService commandService, IVsMonitorSelection monitorSelection)
        {
            _package = package;
            _monitorSelection = monitorSelection;

            var command = new OleMenuCommand(Execute, new CommandID(PackageIds.CommandSet, PackageIds.OpenInFileExplorerCommandId));
            command.BeforeQueryStatus += OnBeforeQueryStatus;
            commandService.AddCommand(command);
        }

        public static async Task InitializeAsync(AsyncPackage package)
        {
            await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync(package.DisposalToken);

            var commandService = await package.GetServiceAsync(typeof(IMenuCommandService)) as OleMenuCommandService;
            var monitorSelection = await package.GetServiceAsync(typeof(SVsShellMonitorSelection)) as IVsMonitorSelection;
            Assumes.Present(commandService);
            Assumes.Present(monitorSelection);

            _ = new OpenInFileExplorerCommand(package, commandService, monitorSelection);
        }

        private void OnBeforeQueryStatus(object sender, EventArgs e)
        {
            ThreadHelper.ThrowIfNotOnUIThread();

            if (sender is OleMenuCommand command)
            {
                bool available = GetActiveDocumentPath() != null;
                command.Visible = available;
                command.Enabled = available;
            }
        }

        private void Execute(object sender, EventArgs e)
        {
            ThreadHelper.ThrowIfNotOnUIThread();

            string path = GetActiveDocumentPath();
            if (path == null)
            {
                return;
            }

            if (!File.Exists(path))
            {
                ShowWarning("The file does not exist on disk:\n" + path);
                return;
            }

            try
            {
                using (Process.Start(new ProcessStartInfo
                {
                    FileName = "explorer.exe",
                    Arguments = "/select,\"" + path + "\"",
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

            if (ErrorHandler.Failed(frame.GetProperty((int)__VSFPROPID.VSFPROPID_pszMkDocument, out object mkDocument))
                || !(mkDocument is string path)
                || string.IsNullOrWhiteSpace(path))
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
