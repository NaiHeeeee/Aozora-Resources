// SPDX-License-Identifier: GPL-3.0-or-later
using static Feed;

try
{
    switch (args)
    {
        case ["archive", var library, var output]:
            LibraryArchive.Write(library, output);
            break;
        case ["single", var source, var folder, var zip]:
            LibraryArchive.Write(source, folder, zip);
            break;
        case ["portable", var player, var destination, .. var libraries] when libraries.Length > 0:
            PortableArchive.Write(player, destination, libraries);
            break;
        case ["verify", var release, .. var previous] when previous.Length <= 1:
            ReleaseFiles.Verify(release, false, previous.FirstOrDefault());
            break;
        case ["stage-full", var v2, var destinationRoot, var history]:
            ReleaseFiles.Stage(v2, destinationRoot, null, history);
            break;
        case ["stage", var channel, var releases, .. var options] when options.Length <= 1:
            ReleaseFiles.Stage(channel, releases, options.FirstOrDefault());
            break;
        default:
            throw new ArgumentException("Expected: archive LIBRARY CHANNEL | single LIBRARY CHANNEL ZIP | stage CHANNEL RELEASES [LIBRARY] | stage-full CHANNEL RELEASES HISTORY | verify RELEASE [HISTORY] | portable PLAYER_ZIP OUTPUT_ZIP LIBRARY_ZIP [...]");
    }
    return 0;
}
catch (Exception e)
{
    Console.Error.WriteLine(e.Message);
    return 1;
}
