using System.IO;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;

namespace LabelMaker;
public static class ProjectDirectories
{
    public static string Existing(string? path)=>!string.IsNullOrWhiteSpace(path)&&Directory.Exists(path)?path:"";
}
public sealed class ProjectFolders : NeonWindow
{
    readonly TextBox name=new();readonly TextBox textures=new();readonly TextBox exports=new();
    public ProjectFolders(Project project,bool newProject=false)
    {
        Title=newProject?"New project":"Project folders";Width=700;SizeToContent=SizeToContent.Height;ResizeMode=ResizeMode.NoResize;WindowStartupLocation=WindowStartupLocation.CenterOwner;
        name.Text=project.Name;textures.Text=project.TextureDirectory;exports.Text=project.ExportDirectory;
        var panel=new StackPanel{Margin=new Thickness(24,8,24,24)};
        panel.Children.Add(new TextBlock{Text=newProject?"Start a label project":"Project folders",FontSize=25,FontWeight=FontWeights.Bold});
        panel.Children.Add(new TextBlock{Text="Choose folders once. Artwork and export dialogs will start there.",TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,10,0,18)});
        panel.Children.Add(new TextBlock{Text="Label pack name"});panel.Children.Add(name);
        void Folder(string title,TextBox text,string hint)
        {
            panel.Children.Add(new TextBlock{Text=title,Margin=new Thickness(0,10,0,0)});var row=new DockPanel();var browse=new Button{Content="Browse…"};DockPanel.SetDock(browse,Dock.Right);row.Children.Add(browse);row.Children.Add(text);panel.Children.Add(row);
            browse.Click+=(_,_)=>{var dialog=new OpenFolderDialog{Title=title,InitialDirectory=ProjectDirectories.Existing(text.Text)};if(dialog.ShowDialog(this)==true)text.Text=dialog.FolderName;};
            panel.Children.Add(new TextBlock{Text=hint,FontSize=12,TextWrapping=TextWrapping.Wrap,Foreground=Renderer.Brush("#B8C1B4")});
        }
        Folder("Texture folder (optional)",textures,"For note artwork and band textures.");Folder("Export folder (optional)",exports,"For add-on ZIPs, label PNGs and the first project save.");
        panel.Children.Add(new TextBlock{Text="You can leave these blank or change them later. Folder choices are saved with this project.",TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,18,0,8),FontSize=12});
        var actions=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right};actions.Children.Add(new Button{Content="Cancel",IsCancel=true});var use=new Button{Content=newProject?"Create project":"Save folders",IsDefault=true};actions.Children.Add(use);panel.Children.Add(actions);
        use.Click+=(_,_)=>{if(string.IsNullOrWhiteSpace(name.Text)){MessageBox.Show(this,"Enter a label pack name.");return;}foreach(var text in new[]{textures,exports})if(text.Text.Trim().Length>0&&!Directory.Exists(text.Text.Trim())){MessageBox.Show(this,"Choose an existing folder, or leave the field blank:\n"+text.Text);return;}DialogResult=true;};Content=panel;
    }
    public void ApplyTo(Project project){project.Name=name.Text.Trim();project.TextureDirectory=textures.Text.Trim();project.ExportDirectory=exports.Text.Trim();}
}
