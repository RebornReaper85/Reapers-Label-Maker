using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace LabelMaker;
public sealed record CurrencySymbol(string Code,string Name,string Symbol,bool After=false,bool Space=false)
{
    public string Display=>Code+"  ·  "+Symbol+"  ·  "+Name;
}
public sealed class SymbolPicker : NeonWindow
{
    public static readonly CurrencySymbol[] Presets=[
        new("USD","US dollar","$"),new("EUR","Euro","€"),new("GBP","Pound sterling","£"),new("JPY","Japanese yen","¥"),
        new("AMD","Armenian dram","֏"),new("UAH","Ukrainian hryvnia","₴"),new("RUB","Russian ruble","₽"),
        new("BYN","Belarusian ruble","Br",true,true),new("PLN","Polish zloty","zł",true,true),new("KZT","Kazakhstani tenge","₸"),
        new("INR","Indian rupee","₹"),new("KRW","South Korean won","₩"),new("USD cents","Cents","¢",true),new("GBP pence","Pence","p",true)
    ];
    readonly ListBox presets=new(){Height=220,DisplayMemberPath="Display"};
    readonly TextBox symbol=new(){MaxLength=12};readonly ComboBox position=new(){ItemsSource=new[]{"Before amount","After amount"},SelectedIndex=0};
    readonly CheckBox spacing=new(){Content="Space between symbol and amount"};
    readonly TextBlock preview=new(){FontFamily=new FontFamily("Arial"),FontSize=30,FontWeight=FontWeights.Bold,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,6,0,12)};
    readonly string original;
    public string Result{get;private set;}="";
    public SymbolPicker(string heading,string amount)
    {
        original=amount;Title="Currency symbol";Width=520;Height=730;ResizeMode=ResizeMode.NoResize;WindowStartupLocation=WindowStartupLocation.CenterOwner;
        var panel=new StackPanel{Margin=new Thickness(23,8,23,22)};panel.Children.Add(new TextBlock{Text="Choose a currency symbol",FontSize=24,FontWeight=FontWeights.SemiBold});
        panel.Children.Add(new TextBlock{Text="Select a preset or type/paste your own symbol below.",TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,8,0,12),Foreground=Renderer.Brush("#B8C1B4")});
        presets.ItemsSource=Presets;panel.Children.Add(presets);panel.Children.Add(new TextBlock{Text="Symbol or custom text",Margin=new Thickness(0,12,0,0)});panel.Children.Add(symbol);
        panel.Children.Add(new TextBlock{Text="Position"});panel.Children.Add(position);panel.Children.Add(spacing);panel.Children.Add(new TextBlock{Text="Denomination preview",Margin=new Thickness(0,12,0,0),Foreground=Renderer.Brush("#B8C1B4")});panel.Children.Add(preview);
        var actions=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right};actions.Children.Add(new Button{Content="Cancel",IsCancel=true});var apply=new Button{Content="Use symbol",IsDefault=true};actions.Children.Add(apply);panel.Children.Add(actions);Content=panel;
        presets.SelectionChanged+=(_,_)=>{if(presets.SelectedItem is CurrencySymbol selected){symbol.Text=selected.Symbol;position.SelectedIndex=selected.After?1:0;spacing.IsChecked=selected.Space;Update();}};
        symbol.TextChanged+=(_,_)=>Update();position.SelectionChanged+=(_,_)=>Update();spacing.Click+=(_,_)=>Update();
        apply.Click+=(_,_)=>{if(symbol.Text.Any(char.IsControl)){MessageBox.Show(this,"Use a symbol without line breaks or control characters.");return;}Result=Format(original,symbol.Text,position.SelectedIndex==1,spacing.IsChecked==true);if(Result.Length>32){MessageBox.Show(this,"The denomination text must fit within 32 characters.");return;}DialogResult=true;};
        presets.SelectedItem=Presets.FirstOrDefault(p=>p.Code.Equals(heading,StringComparison.OrdinalIgnoreCase))??Presets[0];
        Loaded+=(_,_)=>presets.ScrollIntoView(presets.SelectedItem);
    }
    void Update()=>preview.Text=Format(original,symbol.Text,position.SelectedIndex==1,spacing.IsChecked==true);
    public static string Format(string amount,string selected,bool after,bool space)
    {
        var value=amount.Trim();
        foreach(var known in Presets.Select(p=>p.Symbol).Distinct().OrderByDescending(s=>s.Length))
        {
            if(value.StartsWith(known,StringComparison.Ordinal)){value=value[known.Length..].TrimStart();break;}
            if(value.EndsWith(known,StringComparison.Ordinal)){value=value[..^known.Length].TrimEnd();break;}
        }
        if(selected.Length==0)return value;var gap=space?" ":"";
        return after?value+gap+selected:selected+gap+value;
    }
    public void Capture(string output)
    {
        try{ShowActivated=false;Opacity=0;Show();presets.SelectedItem=Presets.Single(p=>p.Code=="UAH");presets.ScrollIntoView(presets.SelectedItem);UpdateLayout();if(preview.Text!="₴1000")throw new Exception("UAH preset did not update the denomination preview.");MainWindow.Snapshot(this,Path.Combine(output,"Currency-symbol-picker.png"));symbol.Text="XYZ";position.SelectedIndex=1;spacing.IsChecked=true;Update();if(preview.Text!="1000 XYZ")throw new Exception("Custom symbol positioning failed.");}
        finally{Close();}
    }
}
