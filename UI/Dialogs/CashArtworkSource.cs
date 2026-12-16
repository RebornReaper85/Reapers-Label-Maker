using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace LabelMaker;
public sealed class CashArtworkSource : NeonWindow
{
    public Note? SelectedNote {get;private set;}
    public string Action {get;private set;}="";
    readonly ComboBox blockArtwork=new();
    public string BlockArtwork=>blockArtwork.SelectedIndex==1?"Wrapped":"Native";
    public CashArtworkSource(IEnumerable<Note> notes,bool block=false,string artwork="Native")
    {
        Title="Choose a banknote source";Width=760;Height=600;MinWidth=640;MinHeight=480;WindowStartupLocation=WindowStartupLocation.CenterOwner;
        var panel=new Grid{Margin=new Thickness(22)};
        panel.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});panel.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});panel.RowDefinitions.Add(new RowDefinition());panel.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});
        panel.Children.Add(new TextBlock{Text="Choose a banknote",FontSize=25,FontWeight=FontWeights.Bold});
        var details=new StackPanel();
        details.Children.Add(new TextBlock{Text="Use a note already in this project, import a currency ZIP, or choose an original banknote image. Finished label PNGs belong in Replace artwork.",TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,10,0,12)});
        if(block)
        {
            details.Children.Add(new TextBlock{Text="Block artwork",FontWeight=FontWeights.SemiBold});
            blockArtwork.Items.Add("Loose");blockArtwork.Items.Add("Fine stretch film");blockArtwork.SelectedIndex=artwork=="Wrapped"?1:0;
            blockArtwork.Margin=new Thickness(0,6,0,12);details.Children.Add(blockArtwork);
        }
        Grid.SetRow(details,1);panel.Children.Add(details);
        var list=new ListBox{ItemsSource=notes.ToList(),DisplayMemberPath="Display",SelectedIndex=0};Grid.SetRow(list,2);panel.Children.Add(list);
        var row=new WrapPanel{Margin=new Thickness(0,14,0,0)};
        var use=new Button{Content="Use selected note",IsDefault=true,IsEnabled=list.SelectedItem!=null};list.SelectionChanged+=(_,_)=>use.IsEnabled=list.SelectedItem!=null;use.Click+=(_,_)=>{SelectedNote=list.SelectedItem as Note;Action="note";DialogResult=true;};row.Children.Add(use);
        var import=new Button{Content="Import currency ZIP…"};import.Click+=(_,_)=>{Action="import";DialogResult=true;};row.Children.Add(import);
        var file=new Button{Content="Choose banknote image…"};file.Click+=(_,_)=>{Action="image";DialogResult=true;};row.Children.Add(file);
        row.Children.Add(new Button{Content="Cancel",IsCancel=true});Grid.SetRow(row,3);panel.Children.Add(row);Content=panel;
    }
}
