using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
namespace Synapse {
public partial class Studio {
 Runner server=new Runner(),script=new Runner();
 public static string Folder(){
  using(var d=new System.Windows.Forms.FolderBrowserDialog{Description="Escolha uma pasta dedicada."})return d.ShowDialog()==System.Windows.Forms.DialogResult.OK?d.SelectedPath:null;
 }
 static string FilePick(string filter){var d=new OpenFileDialog{Filter=filter};return d.ShowDialog()==true?d.FileName:null;}
 void Services(){
  var panel=new StackPanel{Margin=new Thickness(20),MaxWidth=960};
  viewport.Content=panel;
  var title=new[]{"EZhost  /  Servidor local","SQLite  /  Banco de dados","EZvoice  /  Estúdio WAV","EZbot  /  Scripts"}[page-3];
  panel.Children.Add(UI.T(title,24,UI.Ink,true));Head(left,"FERRAMENTAS");
  foreach(var l in new[]{"Servidor","Banco","Áudio","Scripts"})left.Children.Add(UI.B(l,()=>{page=Array.IndexOf(new[]{"Servidor","Banco","Áudio","Scripts"},l)+3;Redraw();}));
  Head(right,"SESSÃO");right.Children.Add(UI.T(server.Running?"Servidor em execução":"Servidor parado",13,UI.Muted));right.Children.Add(UI.T(script.Running?"Script em execução":"Script parado",13,UI.Muted));
  right.Children.Add(UI.B("Parar servidor",()=>{server.Dispose();Redraw();}));right.Children.Add(UI.B("Parar script",()=>{script.Dispose();Redraw();}));
  if(page==3){
   panel.Children.Add(UI.T("Somente neste computador   ·   http://127.0.0.1:8788   ·   requer Node.js",13,UI.Muted));
   panel.Children.Add(UI.T("Escolha uma pasta com index.html e sem arquivos privados."));
   panel.Children.Add(UI.B("Escolher site e iniciar",()=>{
    var dir=Folder();if(dir==null)return;
    if(!File.Exists(Path.Combine(dir,"index.html")))throw new Exception("Falta index.html.");
    server.Start("node",Path.Combine(Root,"host.cjs"),dir,Log);Redraw();
   },true));
  }else if(page==4){
   var path=UI.Input(databasePath??"");path.IsReadOnly=true;
   panel.Children.Add(UI.Row(UI.B("Novo banco",()=>{
    var d=new SaveFileDialog{Filter="SQLite|*.sqlite",FileName="dados.sqlite"};
    if(d.ShowDialog()==true){if(File.Exists(d.FileName))throw new Exception("Escolha um nome novo.");using(var db=new Database(d.FileName)){db.Query("PRAGMA user_version=1");}path.Text=databasePath=d.FileName;}
   }),UI.B("Abrir SQLite",()=>{var f=FilePick("SQLite|*.sqlite;*.db;*.sqlite3");if(f!=null)path.Text=databasePath=f;})));
   panel.Children.Add(path);
   var query=UI.Input("SELECT name, type FROM sqlite_master ORDER BY name");query.AcceptsReturn=true;query.Height=98;
   var output=UI.Input("");output.IsReadOnly=true;output.Height=205;output.FontFamily=new System.Windows.Media.FontFamily("Consolas");output.VerticalScrollBarVisibility=ScrollBarVisibility.Auto;output.HorizontalScrollBarVisibility=ScrollBarVisibility.Auto;
   panel.Children.Add(query);
   var run=UI.B("Executar uma instrução",()=>{},true);
   run.Click+=async(s,e)=>{
    if(string.IsNullOrEmpty(databasePath))return;
    var f=databasePath;var sql=query.Text;
    if(MessageBox.Show("Executar no banco "+f+"?\n"+sql,"SQL · alterações podem ser permanentes",MessageBoxButton.YesNo)!=MessageBoxResult.Yes)return;
    run.IsEnabled=false;try{output.Text=await Task.Run(()=>{using(var db=new Database(f))return db.Query(sql);});}catch(Exception ex){output.Text=ex.Message;}finally{run.IsEnabled=true;}
   };
   panel.Children.Add(run);panel.Children.Add(output);
  }else if(page==5){
   panel.Children.Add(UI.T("PCM 16 bits   ·   mono ou estéreo   ·   até 128 MB",13,UI.Muted));
   var db=new Slider{Minimum=-24,Maximum=24,Value=0,TickFrequency=1,IsSnapToTickEnabled=true,Margin=new Thickness(5,16,5,16)};
   var amount=UI.T("Ganho   0 dB");db.ValueChanged+=(s,e)=>amount.Text="Ganho   "+db.Value+" dB";panel.Children.Add(amount);panel.Children.Add(db);
   var high=new CheckBox{Content="Passa-altas · 85 Hz",Foreground=UI.C(UI.Ink),Margin=new Thickness(6)};
   var comp=new CheckBox{Content="Compressor estático · 4:1",Foreground=UI.C(UI.Ink),Margin=new Thickness(6)};
   panel.Children.Add(high);panel.Children.Add(comp);
   var run=UI.B("Abrir WAV e processar cópia",()=>{},true);panel.Children.Add(run);
   run.Click+=async(s,e)=>{
    var f=FilePick("Áudio WAV|*.wav");if(f==null)return;
    var dest=new SaveFileDialog{Filter="WAV|*.wav",FileName="mix.wav"};if(dest.ShowDialog()!=true)return;
    bool hp=high.IsChecked==true,cp=comp.IsChecked==true;double g=db.Value;var path=dest.FileName;
    run.IsEnabled=false;try{int peak=await Task.Run(()=>Wave.Process(f,path,g,hp,cp));Log("WAV salvo · pico "+peak+" / 32768");}catch(Exception ex){Log(ex.Message);}finally{run.IsEnabled=true;}
   };
  }else{
   panel.Children.Add(UI.T("Node.js ou Python instalado no PATH. Execute apenas código confiável.",13,UI.Muted));
   panel.Children.Add(UI.T("O script tem os mesmos acessos da sua conta. Não há isolamento."));
   panel.Children.Add(UI.B("Selecionar arquivo…",()=>{
    var f=FilePick("Script|*.py;*.js;*.mjs;*.cjs");if(f==null)return;
    string program=Path.GetExtension(f).ToLowerInvariant()==".py"?"python":"node";
    if(MessageBox.Show("Executar este arquivo com "+program+"?\n"+f,"Revisar script",MessageBoxButton.YesNo,MessageBoxImage.Warning,MessageBoxResult.No)!=MessageBoxResult.Yes)return;
    script.Start(program,f,null,Log);Redraw();
   },true));
  }
 }
 string databasePath;
}
}