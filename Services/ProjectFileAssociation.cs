using System.IO;
using System.Diagnostics;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace LabelMaker;
public static class ProjectFileAssociation
{
    public const string ProgId="RebornReaper.LabelMaker.Project";
    public static string Command(string executable)=>"\""+executable+"\" \"%1\"";
    public static string? ProjectArgument(IEnumerable<string> arguments)=>arguments.FirstOrDefault(a=>!a.StartsWith("--")&&Path.GetExtension(a).Equals(".clproject",StringComparison.OrdinalIgnoreCase));
    const string LatestVerb = "OpenLatest";

    internal static string PreferredExecutable(string current, string? registered)
    {
        if (string.IsNullOrEmpty(registered) || !File.Exists(registered) ||
            string.Equals(current, registered, StringComparison.OrdinalIgnoreCase)) return current;
        var previous = FileVersionInfo.GetVersionInfo(registered);
        if (previous.ProductName != "Reaper's Label Maker" || previous.CompanyName != "RebornReaper") return current;
        static Version FileVersion(FileVersionInfo info) =>
            new(info.FileMajorPart, info.FileMinorPart, info.FileBuildPart, info.FilePrivatePart);
        return FileVersion(previous) > FileVersion(FileVersionInfo.GetVersionInfo(current)) ? registered : current;
    }

    static void SetOpenCommands(RegistryKey type, string executable)
    {
        using var shell = type.CreateSubKey("shell");
        using var latest = shell.CreateSubKey(LatestVerb);
        latest.SetValue("", "Open with latest Label Maker");
        using (var command = latest.CreateSubKey("command")) command.SetValue("", Command(executable));
        using (var command = shell.CreateSubKey(@"open\command")) command.SetValue("", Command(executable));
        shell.SetValue("", LatestVerb);
    }

    public static string Register()
    {
        var current = Environment.ProcessPath ?? throw new IOException("Cannot locate the maker executable.");
        using var mutex = new Mutex(false, @"Local\RebornReaper.LabelMaker.ProjectRegistration");
        try
        {
            if (!mutex.WaitOne(TimeSpan.FromSeconds(3))) throw new IOException("Project linking is busy. Try again shortly.");
        }
        catch (AbandonedMutexException) { }
        try { return RegisterCurrentUser(current); }
        finally { mutex.ReleaseMutex(); }
    }

    static string RegisterCurrentUser(string current)
    {
        using var classes=Registry.CurrentUser.CreateSubKey(@"Software\Classes");
        string executable;
        using(var type=classes.CreateSubKey(ProgId))
        {
            executable = PreferredExecutable(current, type.GetValue("LatestExecutable") as string);
            type.SetValue("","Reaper's Label Maker project");
            using(var icon=type.CreateSubKey("DefaultIcon"))icon.SetValue("","\""+executable+"\",0");
            SetOpenCommands(type, executable);
            type.SetValue("LatestExecutable", executable);
        }
        using(var extension=classes.CreateSubKey(".clproject"))
        {
            extension.SetValue("",ProgId);
            using var openWith=extension.CreateSubKey("OpenWithProgids");openWith.SetValue(ProgId,Array.Empty<byte>(),RegistryValueKind.None);
        }
        using(var application=classes.CreateSubKey(@"Applications\"+Path.GetFileName(executable)))
        {
            application.SetValue("FriendlyAppName","Reaper's Label Maker");
            using(var supported=application.CreateSubKey("SupportedTypes"))supported.SetValue(".clproject","");
            SetOpenCommands(application, executable);
        }
        SHChangeNotify(0x08000000,0,IntPtr.Zero,IntPtr.Zero);
        return executable;
    }
    public static void RefreshIfRegistered()
    {
        try
        {
            using var type=Registry.CurrentUser.OpenSubKey(@"Software\Classes\"+ProgId);
            if(type!=null)Register();
        }
        catch(UnauthorizedAccessException){}
        catch(System.Security.SecurityException){}
        catch(IOException){}
    }
    [DllImport("shell32.dll")]static extern void SHChangeNotify(uint eventId,uint flags,IntPtr item1,IntPtr item2);
}
