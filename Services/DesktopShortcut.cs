using System.IO;
using System.Runtime.InteropServices;

namespace LabelMaker;
public static class DesktopShortcut
{
    public static string Create(string? directory=null)
    {
        var executable=Environment.ProcessPath??throw new IOException("Cannot locate the maker executable.");
        directory??=Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
        var path=Path.Combine(directory,"Reaper's Label Maker.lnk");
        var shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell")??throw new IOException("Windows shortcut support is unavailable."))!;
        object? link=null;
        try
        {
            dynamic host=shell;link=host.CreateShortcut(path);dynamic shortcut=link;
            shortcut.TargetPath=executable;shortcut.WorkingDirectory=Path.GetDirectoryName(executable);
            shortcut.Description="Reaper's Label Maker - By RebornReaper";shortcut.IconLocation=executable+",0";shortcut.Save();
        }
        finally{if(link!=null)Marshal.FinalReleaseComObject(link);Marshal.FinalReleaseComObject(shell);}
        return path;
    }
}
