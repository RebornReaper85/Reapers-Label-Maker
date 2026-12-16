using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace LabelMaker;

internal sealed class WikiHelp : NeonWindow
{
    internal const string Root="https://github.com/RebornReaper85/Reapers-Label-Maker/wiki";
    internal readonly List<Button> Links=[];
    internal readonly string Suggested;

    internal WikiHelp(NeonWindow source)
    {
        Title="Reaper's Label Maker · Help";
        Width=730;Height=546;MaxWidth=SystemParameters.WorkArea.Width;MaxHeight=SystemParameters.WorkArea.Height;
        WindowStartupLocation=WindowStartupLocation.CenterOwner;ResizeMode=ResizeMode.NoResize;
        Suggested=source switch
        {
            MainWindow main when main.CustomTab.IsSelected=>"Custom-Labels",
            MainWindow main when main.LabelSetsTab.IsSelected=>"Projects-and-Label-Sets",
            CashArtworkBuilder or CashArtworkSource=>"Cash-Artwork",
            TemplateGallery or ArtworkImport or ColourPicker or SymbolPicker=>"Templates-and-Artwork",
            ProjectFolders=>"Projects-and-Label-Sets",
            _=>"Make-Your-First-Label"
        };
        var muted=Renderer.Brush("#BBC9C1");
        var accent=Renderer.Brush("#96FF43");
        var body=new StackPanel{Margin=new Thickness(23,4,23,20)};
        Content=new ScrollViewer{Content=body,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
        var header=new DockPanel();
        body.Children.Add(header);
        var home=new Button{Content="Wiki home ↗",Padding=new Thickness(12,6,12,6)};
        DockPanel.SetDock(home,Dock.Right);header.Children.Add(home);
        header.Children.Add(new TextBlock{Text="Label Maker help",FontSize=25,FontWeight=FontWeights.Bold});
        body.Children.Add(new TextBlock{Text="Choose a guide to open it in your browser. Press Esc to return to the editor.",Foreground=muted,Margin=new Thickness(0,5,0,12),TextWrapping=TextWrapping.Wrap});
        void Link(Button button,string page)
        {
            var url=page==""?Root:Root+"/"+page;
            button.Tag=url;button.ToolTip=url;Links.Add(button);
            button.Click+=(_,_)=>OpenPage(url);
        }
        Link(home,"");
        void Group(string title,params (string Page,string Name,string Hint)[] entries)
        {
            body.Children.Add(new TextBlock{Text=title,FontWeight=FontWeights.SemiBold,Foreground=accent,Margin=new Thickness(3,5,0,4)});
            var row=new System.Windows.Controls.Primitives.UniformGrid{Columns=2};
            body.Children.Add(row);
            foreach(var (page,name,hint) in entries)
            {
                var text=new StackPanel{Width=278};
                text.Children.Add(new TextBlock{Text=name+"  ↗",FontWeight=FontWeights.SemiBold});
                text.Children.Add(new TextBlock{Text=hint,FontSize=12,Foreground=muted,Margin=new Thickness(0,3,0,0),TextWrapping=TextWrapping.Wrap});
                var button=new Button{Content=text,Padding=new Thickness(10,7,10,7),Background=Renderer.Brush("#272F36"),BorderBrush=Renderer.Brush("#46544F")};
                if(page==Suggested)
                {
                    button.BorderBrush=accent;
                    button.Background=Renderer.Brush("#324531");
                    FocusManager.SetFocusedElement(this,button);
                }
                Link(button,page);row.Children.Add(button);
            }
        }
        Group("Start here",
            ("Getting-Started","Getting started","Install the editor and set project folders"),
            ("Make-Your-First-Label","Make your first label","Follow a design from template to game"));
        Group("Design labels",
            ("Templates-and-Artwork","Templates and artwork","Crop images, set colours and add symbols"),
            ("Custom-Labels","Custom labels","Arrange text, shapes and transparent artwork"),
            ("Cash-Artwork","Cash artwork","Build bundles, edit bands and wrap blocks"),
            ("Currency-Packs","Currency packs","Import notes and set mod requirements"));
        Group("Manage and share packs",
            ("Projects-and-Label-Sets","Projects and label sets","Organise designs and update existing packs"),
            ("Exporting-and-Sharing","Exporting and sharing","Choose a file type and test your ZIP"),
            ("Installing-a-Label-Pack","Installing a label pack","Install a ZIP and find it in Label Gun V2"),
            ("Troubleshooting","Troubleshooting","Fix missing labels and outdated artwork"));
    }

    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        if(e.Key==Key.Escape){e.Handled=true;Close();return;}
        base.OnPreviewKeyDown(e);
    }

    void OpenPage(string url)
    {
        try
        {
            Process.Start(new ProcessStartInfo(url){UseShellExecute=true});
            Close();
        }
        catch(Exception ex)
        {
            MessageBox.Show(this,"Could not open your browser. Open this link manually:\n\n"+url+"\n\n"+ex.Message,Title,MessageBoxButton.OK,MessageBoxImage.Information);
        }
    }
}
