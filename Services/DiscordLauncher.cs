using Microsoft.Win32;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace LabelMaker;
public static class DiscordLauncher
{
    public static async Task<bool> Open()
    {
        using var handler=Registry.ClassesRoot.OpenSubKey(@"discord\shell\open\command");
        if(handler?.GetValue(null) is not string command||string.IsNullOrWhiteSpace(command))
        {
            Process.Start(new ProcessStartInfo(Exporter.DiscordUrl){UseShellExecute=true});return false;
        }
        Process.Start(new ProcessStartInfo(Exporter.DiscordAppUri){UseShellExecute=true});
        // Discord's URI handler can navigate a minimised window without restoring
        // it. Restore the existing desktop window and request foreground focus.
        for(int attempt=0;attempt<20;attempt++)
        {
            foreach(var name in new[]{"Discord","DiscordPTB","DiscordCanary"})
            foreach(var process in Process.GetProcessesByName(name))
            {
                using(process)
                {
                    IntPtr window;try{process.Refresh();window=process.MainWindowHandle;}catch{continue;}
                    if(window==IntPtr.Zero)continue;
                    if(IsIconic(window))ShowWindowAsync(window,9);
                    else if(!IsWindowVisible(window))ShowWindowAsync(window,5);
                    SetForegroundWindow(window);return true;
                }
            }
            await Task.Delay(150);
        }
        return true;
    }
    [DllImport("user32.dll")]static extern bool ShowWindowAsync(IntPtr window,int command);
    [DllImport("user32.dll")]static extern bool SetForegroundWindow(IntPtr window);
    [DllImport("user32.dll")]static extern bool IsIconic(IntPtr window);
    [DllImport("user32.dll")]static extern bool IsWindowVisible(IntPtr window);
}
