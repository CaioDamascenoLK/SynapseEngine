using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Synapse {
public class Database:IDisposable {
 IntPtr db;
 const string lib="winsqlite3.dll";
 [DllImport(lib,CallingConvention=CallingConvention.Cdecl,CharSet=CharSet.Unicode)]static extern int sqlite3_open16(string file,out IntPtr db);
 [DllImport(lib,CallingConvention=CallingConvention.Cdecl)]static extern int sqlite3_close(IntPtr db);
 [DllImport(lib,CallingConvention=CallingConvention.Cdecl)]static extern IntPtr sqlite3_errmsg16(IntPtr db);
 [DllImport(lib,CallingConvention=CallingConvention.Cdecl,CharSet=CharSet.Unicode)]static extern int sqlite3_prepare16_v2(IntPtr db,string query,int size,out IntPtr stmt,IntPtr tail);
 [DllImport(lib,CallingConvention=CallingConvention.Cdecl)]static extern int sqlite3_finalize(IntPtr stmt);
 [DllImport(lib,CallingConvention=CallingConvention.Cdecl)]static extern int sqlite3_step(IntPtr stmt);
 [DllImport(lib,CallingConvention=CallingConvention.Cdecl)]static extern int sqlite3_column_count(IntPtr stmt);
 [DllImport(lib,CallingConvention=CallingConvention.Cdecl)]static extern IntPtr sqlite3_column_text16(IntPtr stmt,int col);
 [DllImport(lib,CallingConvention=CallingConvention.Cdecl)]static extern IntPtr sqlite3_column_name16(IntPtr stmt,int col);
 [DllImport(lib,CallingConvention=CallingConvention.Cdecl)]static extern int sqlite3_changes(IntPtr db);
 public Database(string path){if(sqlite3_open16(path,out db)!=0){Dispose();throw new Exception("Não foi possível abrir o banco SQLite.");}}
 Exception Error(){return new Exception(Marshal.PtrToStringUni(sqlite3_errmsg16(db)));}
 [DllImport(lib,CallingConvention=CallingConvention.Cdecl)]static extern int sqlite3_column_type(IntPtr stmt,int col);
 [DllImport(lib,CallingConvention=CallingConvention.Cdecl)]static extern int sqlite3_column_bytes(IntPtr stmt,int col);
 public class Result {
  public readonly List<string> columns=new List<string>();
  public readonly List<string[]> rows=new List<string[]>();
  public bool limited;public int changes;
  public override string ToString(){
   if(columns.Count==0)return "Concluído · "+changes+" linhas alteradas";
   var text=new StringBuilder();text.AppendLine(string.Join("\t",columns));
   foreach(var row in rows)text.AppendLine(string.Join("\t",row.Select(t=>t??"NULL")));
   if(limited)text.AppendLine("… limite da visualização");
   return text.ToString();
  }
 }
 public string Query(string sql){return Read(sql).ToString();}
 public Result Read(string sql){
  IntPtr stmt;
  if(sqlite3_prepare16_v2(db,sql,-1,out stmt,IntPtr.Zero)!=0)throw Error();
  var data=new Result();if(stmt==IntPtr.Zero)return data;
  try{
   int n=sqlite3_column_count(stmt),result;
   for(int i=0;i<n;i++)data.columns.Add(Marshal.PtrToStringUni(sqlite3_column_name16(stmt,i)));
   int used=0;
   while((result=sqlite3_step(stmt))==100){
    if(data.rows.Count>=500||used>=200000){data.limited=true;break;}
    var row=new string[n];
    for(int i=0;i<n;i++){
     int kind=sqlite3_column_type(stmt,i);
     if(kind==5)continue;
     if(kind==4)row[i]="[BLOB · "+sqlite3_column_bytes(stmt,i)+" B]";
     else if(sqlite3_column_bytes(stmt,i)>65536){row[i]="[texto longo]";data.limited=true;}
     else row[i]=Marshal.PtrToStringUni(sqlite3_column_text16(stmt,i));
     used+=(row[i]??"").Length+1;
    }
    data.rows.Add(row);
   }
   if(result!=100&&result!=101)throw Error();
   data.changes=sqlite3_changes(db);return data;
  }finally{sqlite3_finalize(stmt);}
 }
 public void Dispose(){if(db!=IntPtr.Zero){sqlite3_close(db);db=IntPtr.Zero;}}
}
public static class Wave {
 // EZvoice: clamp ±24 dB, then convert dB to linear amplitude.
 public sealed class Clip {
  public string file;public int rate,channels,peak,clipped;
  public double seconds;
  public int[] peaks=new int[1800];
  public string Decibels {get{return peak==0?"−∞ dB":(20*Math.Log10(peak/32768.0)).ToString("0.0")+" dB";}}
 }
 public static int Process(string source,string dest,double db,bool filter,bool compress){return Analyze(source,dest,db,filter,compress).peak;}
 public static Clip Analyze(string source,string dest=null,double db=0,bool filter=false,bool compress=false){
  if(new FileInfo(source).Length>134217728)throw new Exception("Limite de 128 MB.");
  byte[] b=File.ReadAllBytes(source);
  var channels=0;int hz=0,offset=0,len=0;
  if(b.Length<44||Encoding.ASCII.GetString(b,0,4)!="RIFF"||Encoding.ASCII.GetString(b,8,4)!="WAVE")throw new Exception("Escolha um WAV PCM.");
  for(int i=12;i<=b.Length-8;){
   int size=BitConverter.ToInt32(b,i+4);if(size<0||size>b.Length-i-8)throw new Exception("WAV truncado.");
   var type=Encoding.ASCII.GetString(b,i,4);i+=8;
   if(type=="fmt "&&size>=16&&BitConverter.ToInt16(b,i)==1&&BitConverter.ToInt16(b,i+14)==16){channels=BitConverter.ToInt16(b,i+2);hz=BitConverter.ToInt32(b,i+4);}
   if(type=="data"){offset=i;len=size;break;}
   i+=size+(size&1);
  }
  if(channels<1||channels>2||hz<8000||hz>384000||len==0||len%(2*channels)!=0)throw new Exception("Use WAV PCM 16 bits mono ou estéreo.");
  var clip=new Clip{file=dest??source,rate=hz,channels=channels,seconds=len/(2d*channels*hz)};
  double gain=Math.Pow(10,Math.Min(24,Math.Max(-24,db))/20),alpha=hz/(hz+2*Math.PI*85);
  var prev=new double[channels];var hp=new double[channels];int peak=0;
  for(int i=0;i<len;i+=2){
   int k=offset+i,ch=i/2%channels;double x=BitConverter.ToInt16(b,k);
   hp[ch]=alpha*(hp[ch]+x-prev[ch]);prev[ch]=x;
   x=filter?hp[ch]:x;
   if(compress&&Math.Abs(x)>12000)x=Math.Sign(x)*(12000+(Math.Abs(x)-12000)/4);
   int v=(int)Math.Round(Math.Max(-32768,Math.Min(32767,x*gain)));
   if(x*gain>32767||x*gain< -32768)clip.clipped++;
   int bin=(int)((long)i*clip.peaks.Length/len);clip.peaks[bin]=Math.Max(clip.peaks[bin],Math.Abs(v));
   peak=Math.Max(peak,Math.Abs(v));b[k]=(byte)v;b[k+1]=(byte)(v>>8);
  }
  clip.peak=peak;if(dest==null)return clip;
  if(string.Equals(Path.GetFullPath(source),Path.GetFullPath(dest),StringComparison.OrdinalIgnoreCase))throw new Exception("Use outro arquivo para a saída.");
  File.WriteAllBytes(dest,b);return clip;
 }
}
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
