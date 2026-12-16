using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace LabelMaker;
public sealed class TemplateGallery : NeonWindow
{
    readonly WrapPanel cards=new();readonly TextBox search=new();string category="All";
    public string? SelectedTemplate{get;private set;}
    public int VisibleCount=>cards.Children.Count;
    public TemplateGallery()
    {
        Title="Choose a Cleaner Labels template";Width=1100;Height=850;MinWidth=820;MinHeight=650;WindowStartupLocation=WindowStartupLocation.CenterOwner;
        var root=new Grid{Margin=new Thickness(24,8,24,24)};root.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});root.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});root.RowDefinitions.Add(new RowDefinition());
        var header=new StackPanel();header.Children.Add(new TextBlock{Text="Choose your label",FontSize=28,FontWeight=FontWeights.Bold});header.Children.Add(new TextBlock{Text="16 official templates. Select one, then replace its artwork and edit the text and colours.",Margin=new Thickness(0,6,0,12),TextWrapping=TextWrapping.Wrap});root.Children.Add(header);
        var filters=new DockPanel{Margin=new Thickness(0,0,0,14)};
        search.Width=230;search.ToolTip="Search templates";search.TextChanged+=(_,_)=>Filter();var searchPanel=new StackPanel();searchPanel.Children.Add(new TextBlock{Text="Search templates",FontSize=11,Foreground=Renderer.Brush("#B8C1B4")});searchPanel.Children.Add(search);DockPanel.SetDock(searchPanel,Dock.Right);filters.Children.Add(searchPanel);
        var categories=new StackPanel{Orientation=Orientation.Horizontal};foreach(var group in new[]{"All","Cash","Coins","Marked"}){var button=new Button{Content=group+ (group=="All"?" · 16":group=="Cash"?" · 8":group=="Coins"?" · 7":" · 1")};button.Click+=(_,_)=>{category=group;Filter();};categories.Children.Add(button);}filters.Children.Add(categories);Grid.SetRow(filters,1);root.Children.Add(filters);
        var scroll=new ScrollViewer{VerticalScrollBarVisibility=ScrollBarVisibility.Auto,Content=cards};Grid.SetRow(scroll,2);root.Children.Add(scroll);Content=root;Filter();
    }
    void Filter()
    {
        cards.Children.Clear();foreach(var template in TemplateCatalog.All.Where(t=>(category=="All"||t.Category==category)&&(t.Name+" "+t.Description).Contains(search.Text,StringComparison.OrdinalIgnoreCase)))
        {
            var body=new StackPanel();body.Children.Add(new Image{Source=template.Thumbnail,Width=135,Height=135});
            body.Children.Add(new TextBlock{Text=template.Name,FontWeight=FontWeights.SemiBold,FontSize=15,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,8,0,4)});
            body.Children.Add(new TextBlock{Text=template.Description,FontSize=12,TextWrapping=TextWrapping.Wrap,Foreground=Renderer.Brush("#B8C1B4")});
            var card=new Button{Content=body,Width=230,Height=249,Margin=new Thickness(5),Padding=new Thickness(13),Background=Renderer.Brush("#262C32"),ToolTip="Use "+template.Name};
            card.Click+=(_,_)=>{SelectedTemplate=template.Key;DialogResult=true;};cards.Children.Add(card);
        }
    }
    public void Capture(string output)
    {
        try{ShowActivated=false;Opacity=0;Show();UpdateLayout();if(VisibleCount!=16)throw new Exception("Gallery is missing templates.");MainWindow.Snapshot(this,Path.Combine(output,"Template-gallery.png"));category="Coins";Filter();if(VisibleCount!=7)throw new Exception("Coin category is incomplete.");category="Marked";Filter();if(VisibleCount!=1)throw new Exception("Marked category is incomplete.");}
        finally{Close();}
    }
}
