using System;
using System.IO;
using System.Linq;
using System.Web;
using System.Collections.Generic;
using System.Text;
namespace Synapse {
public class Exporter {
 static void CopyDirectory(string src,string dest){
  Directory.CreateDirectory(dest);
  foreach(var f in Directory.GetFiles(src))File.Copy(f,Path.Combine(dest,Path.GetFileName(f)));
  foreach(var d in Directory.GetDirectories(src))CopyDirectory(d,Path.Combine(dest,Path.GetFileName(d)));
 }
 public static void Write(Project p,int target,string folder,string root){
  new Engine(p).Check();
  if(Directory.Exists(folder)&&Directory.EnumerateFileSystemEntries(folder).Any())throw new Exception("A pasta de destino deve estar vazia.");
  if(target==2){
   foreach(var i in p.items){
    if(!new[]{"title","text","field","button","out"}.Contains(i.kind))throw new Exception("Android não suporta "+i.kind);
    if(i.kind=="button"&&(i.@event=="input"||!string.IsNullOrEmpty(i.hotkey)||i.graph.Any(n=>!" from to plus minus times divide if join cf fc count trim upper lower repeat ".Contains(" "+n.key+" "))))throw new Exception("Android: use botões de clique e operações simples de texto, conta e condição.");
   }
  }
  Directory.CreateDirectory(folder);
  string data=p.Save();
  if(target==0){
   File.Copy(Path.Combine(root,"SynapsePlayer.exe"),Path.Combine(folder,"Aplicativo.exe"));
   File.WriteAllText(Path.Combine(folder,"app.synapse"),data);return;
  }
  if(target==1){
   var json=Project.Json();
   var project=json.Deserialize<Dictionary<string,object>>(data);
   foreach(Dictionary<string,object> item in (System.Collections.IEnumerable)project["items"]){
    if((string)item["kind"]=="button")item["steps"]=item["graph"];
   }
   var content=File.ReadAllText(Path.Combine(root,"Site.template"));
   int pos=content.IndexOf("/*PROJECT_DATA*/",StringComparison.Ordinal);
   if(pos<0)throw new Exception("Modelo de site incompatível.");
   string payload=json.Serialize(project).Replace("<","\\u003c").Replace("\u2028","\\u2028").Replace("\u2029","\\u2029");
   File.WriteAllText(Path.Combine(folder,"index.html"),content.Remove(pos,16).Insert(pos,payload));return;
  }
  CopyDirectory(Path.Combine(root,"Android"),folder);
  var assets=Path.Combine(folder,"app","src","main","assets");Directory.CreateDirectory(assets);
  File.WriteAllText(Path.Combine(assets,"project.json"),data);
 }
}
public partial class Studio {
 void Export(int target){
  var dir=Folder();if(dir==null)return;
  string name=new[]{"Windows","Site","Android"}[target];string dest=Path.Combine(dir,"Synapse-"+name+"-"+DateTime.Now.ToString("yyyyMMdd-HHmmss"));
  Exporter.Write(P,target,dest,Root);Log(name+" exportado · "+dest);System.Windows.MessageBox.Show("Exportado em\n"+dest+(target==0?"\nMantenha o EXE e o projeto juntos.":target==2?"\nAbra o projeto no Android Studio.":""),"Synapse");
 }
}
}