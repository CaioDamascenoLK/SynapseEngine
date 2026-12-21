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
 static byte[] Load(string source,out int channels,out int hz,out int offset,out int len){
  channels=hz=offset=len=0;
  if(new FileInfo(source).Length>134217728)throw new Exception("Limite de 128 MB.");
  byte[] b=File.ReadAllBytes(source);
  if(b.Length<44||Encoding.ASCII.GetString(b,0,4)!="RIFF"||Encoding.ASCII.GetString(b,8,4)!="WAVE")throw new Exception("Escolha um WAV PCM.");
  for(int i=12;i<=b.Length-8;){
   int size=BitConverter.ToInt32(b,i+4);if(size<0||size>b.Length-i-8)throw new Exception("WAV truncado.");
   var type=Encoding.ASCII.GetString(b,i,4);i+=8;
   if(type=="fmt "&&size>=16&&BitConverter.ToInt16(b,i)==1&&BitConverter.ToInt16(b,i+14)==16){channels=BitConverter.ToInt16(b,i+2);hz=BitConverter.ToInt32(b,i+4);}
   if(type=="data"){offset=i;len=size;break;}
   i+=size+(size&1);
  }
  if(channels<1||channels>2||hz<8000||hz>384000||len==0||len%(2*channels)!=0)throw new Exception("Use WAV PCM 16 bits mono ou estéreo.");
  return b;
 }
 // Áudio na memória. Cada operação devolve uma cópia, então dois ramos do fluxo não se atrapalham.
 public sealed class Sound {
  public short[] data;public int rate,channels;public string origin;
  public double Seconds{get{return data.Length/(double)(channels*rate);}}
  Sound With(short[] next,int ch){return new Sound{data=next,rate=rate,channels=ch,origin=origin};}
  static short Cut(double x){return (short)Math.Round(Math.Max(-32768,Math.Min(32767,x)));}
  Sound Map(Func<double,double> f){var d=new short[data.Length];for(int i=0;i<d.Length;i++)d[i]=Cut(f(data[i]));return With(d,channels);}
  public int Peak(){int p=0;foreach(var x in data)p=Math.Max(p,Math.Abs((int)x));return p;}
  public Sound Gain(double db){if(db< -24||db>24)throw new Exception("Use de -24 a 24 dB.");double g=Math.Pow(10,db/20);return Map(x=>x*g);}
  public Sound Normalize(double db){
   if(db>0||db< -60)throw new Exception("Use um pico de -60 a 0 dB.");
   int p=Peak();if(p==0)throw new Exception("O áudio está em silêncio.");double g=Math.Pow(10,db/20)*32767/p;return Map(x=>x*g);
  }
  public Sound Squeeze(){return Map(x=>Math.Abs(x)>12000?Math.Sign(x)*(12000+(Math.Abs(x)-12000)/4):x);}
  public Sound LowCut(){
   var d=new short[data.Length];double alpha=rate/(rate+2*Math.PI*85);
   for(int c=0;c<channels;c++){double prev=0,hp=0;for(int i=c;i<d.Length;i+=channels){hp=alpha*(hp+data[i]-prev);prev=data[i];d[i]=Cut(hp);}}
   return With(d,channels);
  }
  public Sound Mono(){
   if(channels==1)return this;
   var d=new short[data.Length/2];for(int i=0;i<d.Length;i++)d[i]=(short)((data[i*2]+data[i*2+1])/2);return With(d,1);
  }
  public Clip Measure(){
   var c=new Clip{file=origin,rate=rate,channels=channels,seconds=Seconds};
   for(int i=0;i<data.Length;i++){int v=Math.Abs((int)data[i]),bin=(int)((long)i*c.peaks.Length/data.Length);if(v>c.peaks[bin])c.peaks[bin]=v;if(v>c.peak)c.peak=v;}
   return c;
  }
  public byte[] Bytes(){
   var m=new MemoryStream(44+data.Length*2);var w=new BinaryWriter(m);int n=data.Length*2;
   w.Write(Encoding.ASCII.GetBytes("RIFF"));w.Write(36+n);w.Write(Encoding.ASCII.GetBytes("WAVEfmt "));w.Write(16);w.Write((short)1);w.Write((short)channels);
   w.Write(rate);w.Write(rate*channels*2);w.Write((short)(channels*2));w.Write((short)16);w.Write(Encoding.ASCII.GetBytes("data"));w.Write(n);
   var raw=new byte[n];Buffer.BlockCopy(data,0,raw,0,n);w.Write(raw);return m.ToArray();
  }
  public void Save(string path){File.WriteAllBytes(path,Bytes());}
  public override string ToString(){return TimeSpan.FromSeconds(Seconds).ToString(@"mm\:ss")+" · "+(rate/1000d).ToString("0.#")+" kHz · "+(channels==1?"mono":"estéreo");}
 }
 public static Sound Open(string source){
  int ch,hz,off,len;var b=Load(source,out ch,out hz,out off,out len);
  var d=new short[len/2];Buffer.BlockCopy(b,off,d,0,len);return new Sound{data=d,rate=hz,channels=ch,origin=Path.GetFullPath(source)};
 }
 public static int Process(string source,string dest,double db,bool filter,bool compress){return Analyze(source,dest,db,filter,compress).peak;}
 public static Clip Analyze(string source,string dest=null,double db=0,bool filter=false,bool compress=false){
  int channels,hz,offset,len;byte[] b=Load(source,out channels,out hz,out offset,out len);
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
}
