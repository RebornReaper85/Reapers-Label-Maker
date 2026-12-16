using System.IO;
using System.Windows;

namespace LabelMaker;
public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs args)
    {
        base.OnStartup(args);
        if(args.Args.Contains("--register-projects")||args.Args.Contains("--register-projects-silent"))
        {
            bool silent=args.Args.Contains("--register-projects-silent");
            try
            {
                var linked = ProjectFileAssociation.Register();
                if (!silent) MessageBox.Show("Double-clicking a .clproject file will open it with\n" + linked, "Reaper's Label Maker");
                Shutdown(0);
            }
            catch(Exception ex){if(!silent)MessageBox.Show(ex.Message,"Reaper's Label Maker",MessageBoxButton.OK,MessageBoxImage.Error);Shutdown(1);}
            return;
        }
        if(Environment.GetCommandLineArgs().Contains("--create-shortcut"))
        {
            try{var path=DesktopShortcut.Create();MessageBox.Show("Desktop shortcut created:\n"+path,"Reaper's Label Maker");Shutdown(0);}
            catch(Exception ex){MessageBox.Show(ex.Message,"Reaper's Label Maker",MessageBoxButton.OK,MessageBoxImage.Error);Shutdown(1);}
            return;
        }
        if (Environment.GetCommandLineArgs().Contains("--self-test"))
        {
            ShutdownMode=ShutdownMode.OnExplicitShutdown;
            try { SelfTest.Run(); Environment.ExitCode = 0; }
            catch (Exception e) { File.WriteAllText(Path.Combine(AppContext.BaseDirectory,"self-test-error.txt"),e.ToString()); Environment.ExitCode = 1; }
            Shutdown(Environment.ExitCode);return;
        }
        DispatcherUnhandledException += (_,e) => { MessageBox.Show(e.Exception.Message,"Label Maker",MessageBoxButton.OK,MessageBoxImage.Error); e.Handled = true; };
        ShutdownMode=ShutdownMode.OnMainWindowClose;
        if(Environment.GetCommandLineArgs().Contains("--shutdown-test"))
        {
            MainWindow=new MainWindow{ShowActivated=false,Opacity=0};MainWindow.Show();
            _=new ArtworkImport(Renderer.Png(Renderer.Template("Art_Loose.png")),false,"Unused crop window");
            Dispatcher.BeginInvoke(new Action(()=>MainWindow.Close()));return;
        }
        ProjectFileAssociation.RefreshIfRegistered();
        var main=new MainWindow();MainWindow=main;MainWindow.Show();
        var project=ProjectFileAssociation.ProjectArgument(args.Args);if(project!=null)main.OpenProjectFile(project);
    }
}
