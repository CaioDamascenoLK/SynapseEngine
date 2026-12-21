using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Security.Cryptography;
using System.Windows.Forms;

class Synapse {
    [STAThread]
    static void Main(string[] args) {
        try {
            byte[] bytes;
            using(var stream=File.OpenRead(Assembly.GetExecutingAssembly().Location))
            using(var reader=new BinaryReader(stream)) {
                stream.Seek(-4,SeekOrigin.End);
                int size=reader.ReadInt32();
                if(size<=0 || size>stream.Length-4) throw new InvalidDataException("Pacote invalido");
                stream.Seek(-4L-size,SeekOrigin.End);
                bytes=reader.ReadBytes(size);
            }
            string key;
            using(var sha=SHA256.Create()) key=BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-","");
            var folder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Synapse","apps",key);
            Directory.CreateDirectory(folder);
            string html=Path.Combine(folder,"index.html");
            File.WriteAllBytes(html,bytes);
            if(args.Length==1 && args[0]=="--check") return;
            foreach(var root in new[]{Environment.SpecialFolder.ProgramFilesX86,Environment.SpecialFolder.ProgramFiles,Environment.SpecialFolder.LocalApplicationData})
            foreach(var name in new[]{@"Microsoft\Edge\Application\msedge.exe",@"Google\Chrome\Application\chrome.exe"}) {
                var browser=Path.Combine(Environment.GetFolderPath(root),name);
                if(!File.Exists(browser)) continue;
                Process.Start(browser,"--app=\""+new Uri(html).AbsoluteUri+"\"");
                return;
            }
            Process.Start(new ProcessStartInfo(html){UseShellExecute=true});
        } catch(Exception e) {
            Environment.ExitCode=1;
            if(args.Length==0) MessageBox.Show(e.Message,"Synapse");
        }
    }
}