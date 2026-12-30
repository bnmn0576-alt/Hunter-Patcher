// GPL-3.0
using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;
using System.Threading.Tasks;
using System.Diagnostics;
using System.Text;
class Patcher:Form {
 static readonly string root=AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\');
 static string Game(){
  return DriveInfo.GetDrives().Where(d=>d.IsReady && d.DriveType==DriveType.Fixed)
    .SelectMany(d=>new[]{@"SteamLibrary",@"Program Files (x86)\Steam"}.Select(p=>Path.Combine(d.RootDirectory.FullName,p,@"steamapps\common\ELDEN RING NIGHTREIGN\Game")))
    .FirstOrDefault(p=>File.Exists(Path.Combine(p,"nightreign.exe")))??"";
 }
 static string Locate(string input){
  if(!Directory.Exists(input))throw new Exception("Choose the extracted Free Reign folder.");
  var folders=new[]{Path.GetFullPath(input)};
  for(int depth=0;depth<=3;depth++){
   var found=folders.Where(x=>File.Exists(Path.Combine(x,"regulation.bin")) && Directory.Exists(Path.Combine(x,"event"))).ToArray();
   if(found.Length>1)throw new Exception("Choose a single Free Reign 1.1.2 folder.");
   if(found.Length==1)return found[0];
   folders=folders.SelectMany(x=>Directory.GetDirectories(x)).Where(x=>(File.GetAttributes(x)&FileAttributes.ReparsePoint)==0).ToArray();
  }
  throw new Exception("No Free Reign mod found. Select the extracted folder or its Mod subfolder.");
 }
 static int Build(string fr,string game,Action<string> report){
  if(Process.GetProcessesByName("nightreign").Length!=0)throw new Exception("Close Nightreign before merging.");
  fr=Locate(fr.Trim().Trim('"'));
  game=game.Trim().Trim('"');
  if(!File.Exists(Path.Combine(game,"nightreign.exe")))throw new Exception("Choose the Game folder containing nightreign.exe.");
  game=Path.GetFullPath(game).TrimEnd('\\');
  var ps=Path.Combine(Environment.SystemDirectory,@"WindowsPowerShell\v1.0\powershell.exe");
  if(!File.Exists(ps))throw new Exception("Windows PowerShell is unavailable.");
  var info=new ProcessStartInfo(ps);
  info.WorkingDirectory=root;
  info.UseShellExecute=false; info.CreateNoWindow=true; info.RedirectStandardOutput=true;info.RedirectStandardError=true;
  info.StandardOutputEncoding=Encoding.UTF8;info.StandardErrorEncoding=Encoding.UTF8;
  info.EnvironmentVariables["HUNTER_KIT"]=root;
  info.EnvironmentVariables["HUNTER_FR"]=fr;
  info.EnvironmentVariables["HUNTER_GAME"]=game;
  info.Arguments=@"-NoProfile -NonInteractive -Command ""$ErrorActionPreference='Stop'; [Console]::OutputEncoding=[Text.UTF8Encoding]::new($false); $worker=Join-Path $env:HUNTER_KIT 'tools\Worker.exe'; if(!(Test-Path -LiteralPath (Join-Path $env:HUNTER_KIT 'Hunter\SeamlessCoop\nrsc.dll'))){throw 'Missing bundled Seamless Co-op. Extract the entire Hunter archive.'}; & $worker $env:HUNTER_KIT $env:HUNTER_FR $env:HUNTER_GAME; exit $LASTEXITCODE""";
  using(var p=new Process{StartInfo=info}){
   p.OutputDataReceived+=(s,e)=>{if(e.Data!=null)report(e.Data);};
   p.ErrorDataReceived+=(s,e)=>{if(e.Data!=null)report(e.Data);};
   p.Start();p.BeginOutputReadLine();p.BeginErrorReadLine();p.WaitForExit();return p.ExitCode;
  }
 }
 Patcher(){
  Text="Hunter  /  Free Reign  ·  Seamless Co-op  0.5.0  /  Beach17";
  Font=new Font("Segoe UI",10); ClientSize=new Size(750,420);
  StartPosition=FormStartPosition.CenterScreen; FormBorderStyle=FormBorderStyle.FixedSingle;MaximizeBox=false;
  BackColor=Color.FromArgb(25,27,34); ForeColor=Color.WhiteSmoke;
  Controls.Add(new Label{Text="HUNTER    /    FREE REIGN     ·     SEAMLESS CO-OP",Font=new Font("Segoe UI",15,FontStyle.Bold),Left=20,Top=16,Width=710,Height=34});
  var labels=new[]{"Free Reign 1.1.2","Nightreign Game"};
  var defaults=new[]{Path.Combine(root,"FreeReign"),Game()};
  var boxes=new TextBox[2];
  for(int i=0;i<2;i++){
   int j=i,t=66+i*44;
   Controls.Add(new Label{Text=labels[i],Left=22,Top=t+2,Width=135});
   boxes[i]=new TextBox{Text=defaults[i],Left=157,Top=t,Width=480};Controls.Add(boxes[i]);
   var browse=new Button{Text="Browse",Left=646,Top=t-2,Width=82,Height=30,FlatStyle=FlatStyle.Flat};
   browse.Click+=(s,e)=>{using(var dlg=new FolderBrowserDialog{Description=labels[j],SelectedPath=boxes[j].Text}){if(dlg.ShowDialog()==DialogResult.OK)boxes[j].Text=dlg.SelectedPath;}};
   Controls.Add(browse);
  }
  var build=new Button{Text="Merge  ·  Hunter + Free Reign + Seamless Co-op",Left=22,Top=159,Width=706,Height=43,FlatStyle=FlatStyle.Flat,BackColor=Color.FromArgb(138,44,55)};
  var log=new TextBox{Left=22,Top=222,Width=706,Height=174,Multiline=true,ReadOnly=true,ScrollBars=ScrollBars.Vertical,Text="Hunter Beach17. Choose both folders above. The original files stay unchanged.\r\nUses the included Seamless Co-op. Run the generated ME3 profile after merging."};
  Controls.Add(build);Controls.Add(log);
  FormClosing+=(s,e)=>{if(!build.Enabled)e.Cancel=true;};
  build.Click+=async(s,e)=>{
   var a=boxes[0].Text;var b=boxes[1].Text;build.Enabled=false;log.Clear();
   try{
    int code=await Task.Run(()=>Build(a,b,line=>Invoke(new Action(()=>log.AppendText(line+Environment.NewLine)))));
    log.AppendText(code==0?"Ready. Open the ME3 file shown above.":"Merge failed. Check the message above.");
   }catch(Exception ex){log.AppendText(ex.Message);}finally{build.Enabled=true;}
  };
 }
 [STAThread] static int Main(string[] args){
  if(args.Length==3 && args[0]=="--build"){try{return Build(args[1],args[2],Console.WriteLine);}catch(Exception e){Console.WriteLine(e.Message);return 1;}}
  Application.EnableVisualStyles();Application.Run(new Patcher());return 0;
 }
}

