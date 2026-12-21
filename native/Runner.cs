using System;
using System.IO;
using System.Diagnostics;
namespace Synapse {
public sealed class Runner:IDisposable {
 Process proc;
 public bool Running {get{return proc!=null&&!proc.HasExited;}}
 static string Locate(string command){
  foreach(var item in (Environment.GetEnvironmentVariable("PATH")??"").Split(';')){
   var root=item.Trim().Trim('"');
   if(root.Length<3||!Path.IsPathRooted(root))continue;
   var path=Path.Combine(root,command+".exe");if(File.Exists(path))return path;
  }
  throw new Exception("Instale "+command+" e inclua no PATH.");
 }
 public void Start(string program,string file,string extra,Action<string> log){
  if(Running)throw new Exception("Interrompa o processo atual primeiro.");
  if(!File.Exists(file))throw new Exception("Arquivo ausente: "+file);
  Dispose();
  string args="\""+file+"\""+(extra==null?"":" \""+extra.Replace('\\','/')+"\"");
  var info=new ProcessStartInfo(Locate(program),args){UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true,WorkingDirectory=Path.GetDirectoryName(file)};
  var p=new Process{StartInfo=info,EnableRaisingEvents=true};
  p.OutputDataReceived+=(s,e)=>{if(e.Data!=null)log(e.Data);};
  p.ErrorDataReceived+=(s,e)=>{if(e.Data!=null)log(e.Data);};
  p.Exited+=(s,e)=>log("Processo encerrado.");
  p.Start();proc=p;p.BeginOutputReadLine();p.BeginErrorReadLine();
 }
 public void Dispose(){if(proc!=null){try{if(!proc.HasExited){proc.Kill();proc.WaitForExit(1200);}}catch(InvalidOperationException){}finally{proc.Dispose();proc=null;}}}
}
}
