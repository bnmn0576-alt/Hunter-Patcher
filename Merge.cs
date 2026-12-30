// GPL-3.0
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using SoulsFormats;
using static System.IO.Path;
class Merge {
 static readonly object gate=new object();
 static string oodlePath;
 static void ConfigureOodle(string game){
  lock(gate){
   string path=Combine(game,"oo2core_9_win64.dll");
   if(oodlePath!=null){
    Check(StringComparer.OrdinalIgnoreCase.Equals(oodlePath,path),"Reopen the patcher before switching game installations.");
    return;
   }
   System.Runtime.InteropServices.NativeLibrary.SetDllImportResolver(typeof(BND4).Assembly,
     (name,asm,flags)=>name.Contains("oo2core")?System.Runtime.InteropServices.NativeLibrary.Load(path):IntPtr.Zero);
   oodlePath=path;
  }
 }
 static void Check(bool ok,string reason){if(!ok)throw new InvalidDataException(reason);}
 static string Digest(string f){using var s=File.OpenRead(f);return Convert.ToHexString(SHA256.HashData(s));}
 static void Copy(string from,string to,string digest=null){
  Directory.CreateDirectory(GetDirectoryName(to));File.Copy(from,to,false);
  Check(Digest(to)==(digest??Digest(from)),"Copy verification failed: "+to);
 }
 static void MergeReg(string h,string f,string dst){
  var x=SFUtil.DecryptNightreignRegulation(h);
  var y=SFUtil.DecryptNightreignRegulation(f);
  foreach(string n in new[]{"MapGdRegionInfoParam","MapDefaultInfoParam","WeatherAssetReplaceParam"}){
   string suffix="\\"+n+".param";
   x.Files.Single(p=>p.Name.EndsWith(suffix)).Bytes=y.Files.Single(p=>p.Name.EndsWith(suffix)).Bytes;
  }
  // Release-pinned NPC 10000000 nameId. Both input digests and the full
  // decoded output are checked against the tested build, before publishing.
  var npc=x.Files.Single(p=>p.Name.EndsWith(@"\NpcParam.param"));
  var b=npc.Bytes.ToArray();
  Check(b.Length==2630905 && BitConverter.ToInt32(b,86900)==0,"NPC layout mismatch");
  BitConverter.GetBytes(10000000).CopyTo(b,86900);
  npc.Bytes=b;
  SFUtil.EncryptNightreignRegulation(dst,x,x.Compression);
 }
 static string JoinFiles(string key,string h,string f,string dst){
  Directory.CreateDirectory(GetDirectoryName(dst));
  if(key==@"mod\regulation.bin"){
   MergeReg(h,f,dst);
   return Convert.ToHexString(SHA256.HashData(SFUtil.DecryptNightreignRegulation(dst).Write()));
  }
  if(key.EndsWith(".emevd.dcx")){
   var a=EMEVD.Read(h);var b=EMEVD.Read(f);
   foreach(int id in new[]{10000980,10000981,10000983}){
    Check(!b.Events.Any(e=>e.ID==id),"Roundtable event already exists: "+id);
    var call=a.Events.Single(e=>e.ID==0).Instructions.Single(i=>i.Bank==2000&&i.ID==0&&BitConverter.ToInt32(i.ArgData,4)==id);
    b.Events.Single(e=>e.ID==0).Instructions.Add(call);
    b.Events.Add(a.Events.Single(e=>e.ID==id));
   }
   b.Write(dst);
  }else{
   var a=BND4.Read(h);var b=BND4.Read(f);
   if(key.EndsWith(".talkesdbnd.dcx")){
    Check(!b.Files.Any(p=>p.ID==87),"Visitor dialogue already exists.");
    b.Files.Add(a.Files.Single(p=>p.ID==87 && p.Name.EndsWith("t991189000.esd")));
   }
   else if(key.EndsWith(".msgbnd.dcx")){
    foreach(var src in a.Files){
     var dest=b.Files.Single(p=>p.ID==src.ID);
     if(src.Bytes.Span.SequenceEqual(dest.Bytes.Span))continue;
     var x=FMG.Read(src.Bytes);var y=FMG.Read(dest.Bytes);
     var ids=y.Entries.ToDictionary(e=>e.ID,e=>e.Text);
     foreach(var e in x.Entries){
      if(ids.TryGetValue(e.ID,out string val))Check(val==e.Text,"Message conflict "+e.ID);
      else y.Entries.Add(e);
     }
     if(y.Entries.Count!=ids.Count){
      var sorted=y.Entries.OrderBy(e=>e.ID).ToList();
      y.Entries.Clear();y.Entries.AddRange(sorted);dest.Bytes=y.Write();
     }
    }
   }else throw new InvalidDataException(key);
   b.Write(dst);
  }
  return Convert.ToHexString(SHA256.HashData(DCX.Decompress(dst).Span));
 }
 internal static void Build(string root,string fr,string game,Action<string> report){
  var tools=Combine(root,"tools");var hunter=Combine(root,"Hunter");
  var sc=Combine(hunter,"SeamlessCoop");

  ConfigureOodle(game);
  var previous=Directory.GetCurrentDirectory();
  try {
   Directory.SetCurrentDirectory(game);
  Check(File.Exists(Combine(game,"nightreign.exe")) && File.Exists(Combine(game,"oo2core_9_win64.dll")),"Choose the Nightreign Game directory.");
  Check(Digest(Combine(game,"regulation.bin"))== "876A3CA279A4561D0C69F81FE5E510C75C59AB9A8A201694F8CF4A42C91E0268","Requires game calibration 1.03.5.");
  var required=new List<string>{@"crashpad\crashpad_handler.exe","nrsc.dll","nrsc_settings.ini",@"locale\english.json"};
  foreach(var name in required)Check(File.Exists(Combine(sc,name)),"Missing Seamless Co-op: "+name);
  Check(Digest(Combine(game,"nightreign.exe"))=="9545E8732919BB6A63904CB73223641B3C4F9A67869BE5722612ACCA413E8B3A","Hunter requires Nightreign 1.3.3.0.");
  Check(Digest(Combine(sc,"nrsc.dll"))=="243EEC929A97B71E1E2E3B4215778B89C37D629436B8DD5403E830593D3CE24E","Unsupported nrsc.dll. Check the required Nightreign Seamless Co-op version.");
  Check(Digest(Combine(sc,required[0]))=="D799B428ECC200A47B08B27F6B33ED5FE1F1E065136F380F6A6E78088C404649","Check crashpad_handler.exe from your separate Seamless Co-op download.");
  Check(Digest(Combine(sc,required[3]))=="0B90181934E3EA4861028C5AA08529D25B8274E7C4D1F4C74C667D42E67FDE56","Check locale/english.json from your separate Seamless Co-op download.");
  Check(Digest(Combine(tools,"versions.txt"))=="4CADC95C4BD4044A7C8678B5714C8B3129F3585D4D7BFB7F75E5D8C48C2EB2C8" &&
        Digest(Combine(tools,"expected.txt"))=="60B988EFF201816CB9E68839903662DC15CB7669AF8325ABE4ACF8E6C1F1D30F" &&
        Digest(Combine(tools,"profile.txt"))=="F05CF23735EFD90C6BA3FA5C63BDBBC1EADB24FA9609EC954969B410500B70E3","Restore the 0.5.1 patcher files from the same archive.");
  report("Hunter 1.0.0 / Seamless Co-op files verified.");
  var ini=File.ReadAllText(Combine(sc,"nrsc_settings.ini"));
  var pat=new Regex(@"(?im)^([ \t]*save_file_extension[ \t]*=[ \t]*)[a-z0-9]+(?=[ \t]*(?:;[^\r\n]*)?\r?$)");
  Check(pat.Matches(ini).Count==1,"Unexpected nrsc_settings.ini");
  var inputs=new Dictionary<string,Dictionary<string,string>>(StringComparer.OrdinalIgnoreCase);
  var hashes=new Dictionary<string,string>();
  report("Verifying Hunter and Free Reign 1.1.2...");
  foreach(var line in File.ReadLines(Combine(tools,"versions.txt"))){
   var s=line.Split('|');var rel=s[1];bool left=s[0]=="H";
   Check((left||s[0]=="F")&&!IsPathRooted(rel)&&!rel.Contains("..")&&!rel.Contains(':'),"Invalid manifest");
   var file=Combine(left?hunter:fr,rel);
   var key=left?rel:Combine("mod",rel);
   Check(Digest(file)==s[2],"Unsupported file: "+file);
   hashes.Add(file,s[2]);
   if(!inputs.TryGetValue(key,out var map))inputs[key]=map=new Dictionary<string,string>();
   map.Add(s[0],file);
  }
  var expected=File.ReadLines(Combine(tools,"expected.txt")).Select(l=>l.Split('|')).ToDictionary(s=>s[0],s=>s[1]);
  Check(hashes.Count==556 && inputs.Count==536 && expected.Count==20,"Manifest mismatch");
  var output=Combine(root,"Play");
  if(Directory.Exists(output))output+="-"+DateTime.Now.ToString("yyyyMMdd-HHmmssfff");
  var stage=Combine(root,".hunter-build-"+Guid.NewGuid().ToString("N"));
  Directory.CreateDirectory(stage);
  int copies=0;
  foreach(var entry in inputs){
   var key=entry.Key;var pair=entry.Value;var dest=Combine(stage,key);
   if(pair.Count==1){
    var file=pair.Values.Single();Copy(file,dest,hashes[file]);copies++;
   }else{
    report("Merging "+key);
    Check(JoinFiles(key,pair["H"],pair["F"],dest)==expected[key],"Unexpected merge result: "+key);
    expected.Remove(key);
   }
  }
  Check(copies==516 && expected.Count==0,"Incomplete merge");
  const string outfit=@"dll\Pure Blood Knight Garb.ini";
  Copy(Combine(hunter,outfit),Combine(stage,outfit));
  var local=Combine(stage,"SeamlessCoop");
  foreach(var file in Directory.GetFiles(Combine(sc,"locale"),"*.json"))Copy(file,Combine(local,"locale",GetFileName(file)));
  foreach(var file in required.Take(2))Copy(Combine(sc,file),Combine(local,file));
  File.WriteAllText(Combine(local,"nrsc_settings.ini"),pat.Replace(ini,"$1hunterfreecoop"));
  const string launcher="Hunter-FreeReign-Seamless.me3";
  Copy(Combine(tools,"profile.txt"),Combine(stage,launcher));
  Check(pat.Match(File.ReadAllText(Combine(local,"nrsc_settings.ini"))).Value.EndsWith("hunterfreecoop"),"Seamless save extension mismatch.");
  Check(Digest(Combine(stage,"hero_relics.txt"))==Digest(Combine(stage,"mod","hero_relics.txt")),"Hunter relic lists differ.");
  Check(Digest(Combine(local,"nrsc.dll"))==Digest(Combine(sc,"nrsc.dll")),"Seamless DLL copy mismatch.");
  Directory.Move(stage,output);
  report("Verified 516 copies and 20 merges.");
  report(Combine(output,launcher));
  } finally { Directory.SetCurrentDirectory(previous); }
 }
}

