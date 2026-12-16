namespace LabelMaker;

public static class AppInfo
{
    public static string Version=>typeof(AppInfo).Assembly.GetName().Version?.ToString(3)??"unknown";
    public static string VersionLabel=>"v"+Version;
    public static string Title=>"Reaper's Label Maker "+VersionLabel;
}
