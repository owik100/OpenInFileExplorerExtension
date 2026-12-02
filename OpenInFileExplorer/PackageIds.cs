using System;

namespace OpenInFileExplorer
{
    internal static class PackageIds
    {
        public const string PackageGuidString = "58959610-67b2-440b-a9d4-db1c7c2c218d";
        public const string CommandSetGuidString = "4727439b-36b1-426a-b165-ecd26fbd8be5";

        public static readonly Guid CommandSet = new Guid(CommandSetGuidString);

        public const int OpenInFileExplorerCommandId = 0x0100;
        public const int OpenInFileExplorerSolutionExplorerCommandId = 0x0101;
        public const int OpenInFileExplorerGitChangesCommandId = 0x0102;
    }
}
