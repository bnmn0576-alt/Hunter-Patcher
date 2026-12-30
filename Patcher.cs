// GPL-3.0
using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;
using System.Threading.Tasks;
using System.Diagnostics;
using System.Text;
[assembly: System.Reflection.AssemblyVersion("0.5.1.0")]
class Patcher:Form {
 static readonly string root=Directory.GetParent(AppContext.BaseDirectory.TrimEnd('\\')).FullName;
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
 static void VerifyFile(string path,string expected){
  if(!File.Exists(path))throw new Exception("Missing file: "+path+". Check your installation and Windows Security protection history.");
  using(var file=File.OpenRead(path))
  using(var sha=System.Security.Cryptography.SHA256.Create())
   if(BitConverter.ToString(sha.ComputeHash(file)).Replace("-","")!=expected)
    throw new Exception("Unexpected file version or contents: "+path+". Check your installation before merging.");
 }
 static void VerifyDependencies(string game){
  var tools=Path.Combine(root,"tools");
  VerifyFile(Path.Combine(tools,"Andre.SoulsFormats.dll"),"854742628B9054E94FCE9790364BE8E13396649E73BDD6C63FB592B44C9257D3");
  VerifyFile(Path.Combine(tools,"DotNext.dll"),"331ED784DE5BDB631CE2B89AEAECC91D1CDF3EC72ED9A2F93138DF55DF474C35");
  VerifyFile(Path.Combine(tools,"DotNext.Unsafe.dll"),"0D192D85F00BE13B34578B704BE8B2F06B53B70C4A48D6EA815656CD20567933");
  VerifyFile(Path.Combine(tools,"ZstdNet.dll"),"573CFC1CBB3A71B796ADCA4865C293970EBBB8CCAA4C767C2D13A3979AF24F98");
  VerifyFile(Path.Combine(tools,"libzstd.dll"),"89BCA20B4C22C5A5300CE382451BC19E8852D52A41EC2DD8E7F0B60F729987E1");
  VerifyFile(Path.Combine(tools,"CommunityToolkit.HighPerformance.dll"),"196607C6D4D704B5EE95C80F8E3CD799595B7D8A08108701894C211B138D2839");
  VerifyFile(Path.Combine(game,"oo2core_9_win64.dll"),"01301592C8E51660BFDD8785ED1AD762FD103033C85414C925FC3DD4B8B6E999");
 }
 static int Build(string fr,string game,Action<string> report){
  if(Process.GetProcessesByName("nightreign").Length!=0)throw new Exception("Close Nightreign before merging.");
  if(string.IsNullOrWhiteSpace(fr))throw new Exception("Choose the extracted Free Reign 1.1.2 folder.");
  if(string.IsNullOrWhiteSpace(game))throw new Exception("Choose the Nightreign Game folder.");
  if(!File.Exists(Path.Combine(root,"Hunter","mod","regulation.bin")))throw new Exception("Extract the patcher beside the Hunter folder inside Hunter-1.0.0.");
  if(!File.Exists(Path.Combine(root,"Hunter","SeamlessCoop","nrsc.dll")))throw new Exception(@"Download Nightreign Seamless Co-op separately and copy SeamlessCoop into Hunter.");
  foreach(var part in new[]{@"tools\versions.txt",@"tools\expected.txt",@"tools\profile.txt"})
   if(!File.Exists(Path.Combine(root,part)))throw new Exception("Missing patcher component: "+part+". Stop and check the installation and Windows Security protection history.");
  fr=Locate(fr.Trim().Trim('"'));
  game=game.Trim().Trim('"');
  if(!File.Exists(Path.Combine(game,"nightreign.exe")))throw new Exception("Choose the Game folder containing nightreign.exe.");
  game=Path.GetFullPath(game).TrimEnd('\\');
  report("Verifying patcher dependencies and game compression library...");
  VerifyDependencies(game);
  Merge.Build(root,fr,game,report);
  return 0;
 }
 Patcher(){
  Text="Hunter  /  Free Reign  ·  Seamless Co-op  0.5.1";
  Font=new Font("Segoe UI",10); ClientSize=new Size(750,420);
  StartPosition=FormStartPosition.CenterScreen; FormBorderStyle=FormBorderStyle.FixedSingle;MaximizeBox=false;
  BackColor=Color.FromArgb(25,27,34); ForeColor=Color.WhiteSmoke;
  Controls.Add(new Label{Text="HUNTER    /    FREE REIGN     ·     SEAMLESS CO-OP",Font=new Font("Segoe UI",15,FontStyle.Bold),Left=20,Top=16,Width=710,Height=34});
  var labels=new[]{"Free Reign 1.1.2","Nightreign Game"};
  var defaults=new[]{string.Empty,Game()};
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
  var log=new TextBox{Left=22,Top=222,Width=706,Height=174,Multiline=true,ReadOnly=true,ScrollBars=ScrollBars.Vertical,Text="Choose Free Reign 1.1.2 and verify the game folder. Click Merge to begin.\r\nInstall Seamless Co-op separately in Hunter before merging."};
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
  if(args.Length!=0){Console.Error.WriteLine("Usage: Hunter-Patcher.cmd --build <Free Reign> <Game>");return 2;}
  Application.EnableVisualStyles();Application.Run(new Patcher());return 0;
 }
}



