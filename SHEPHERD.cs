// 
    // SHEPHERD inventory sorter. Copyright (C) 2026 Tomasz Dobrowolski. GPL-3.0-or-later, without any
    // warranty. Source and full license: github.com/chrumck/SHEPHERD
    // Setup, tags, and categories: README.md.
    // Settings live in this programmable block's Custom Data, [Settings] section (README "Settings"),
    // so a script update never resets them.
    const string E="1.0.57",F="GracefulShutDown::",G="SHEPHERD",H="Categories",I="Production",J="Recipes",L="Yields",M=
"disassembler",N="Settings";const int O=100,P=200,Q=8,R=30,S=0,U=1,W=2,X=3,Y=4,Z=5,h=6,w=7,z=8,ª=9,µ=10,º=11,À=12,Á=13,Â=14,Ã=15,Ä=16,
Å=17,Æ=18;const double Ç=100.0,È=110.0,É=2.0,Ê=10.0,Ë=60.0,Ì=180.0,Í=5.0,Î=1.0,Ï=150.0,Ð=45.0,Ñ=15.0,Ò=1.0,Ó=5.0;const
TransmissionDistance Ô=TransmissionDistance.ConnectedConstructs;static string[]Õ=(
"utcOffsetHours,reactorFillPct,gasGenFillPct,refineryFillPct,bottleSweepMinutes,"+"sortPassSeconds,priority,factionShare,dockedProduction,dockedFuel,autoUnloadShip,peakMs,parkSim,resumeSim,backoffSim,spikeMs,"
+"spikeWindowSeconds,startupSeconds,statusWrapChars").Split(',');static double[]Þ={-14,14,0,0,100,15,0,100,50,0,100,30,0,
1e6,3,0,1e6,60,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0.001,1000,Ö.Ø,0,0.99,Ö.Ù,0,1,Ö.Ú,0,1,Ö.Û,0.001,1000,Ö.Ü,0,1e6,Ö.Ý,0,1e6,Ð,0,
1000,40};List<IMyTerminalBlock>ß=new List<IMyTerminalBlock>();List<IMyTerminalBlock>à=new List<IMyTerminalBlock>();List<
IMyShipConnector>á=new List<IMyShipConnector>();â ã=new â();â ä=new â();List<MyInventoryItem>å=new List<MyInventoryItem>();List<æ>ç=new
List<æ>();List<è>é=new List<è>();List<ê>ë=new List<ê>();List<ì>í=new List<ì>();List<ì>î=new List<ì>();int ï,ð,ñ,ò,ó,ô,õ,ö,ø,
ù,ú,û,ü,ý,þ,ÿ,Ā;List<MyProductionItem>ā=new List<MyProductionItem>();Dictionary<string,float>Ă=new Dictionary<string,
float>();ă Ą=new ă();Func<string,bool>ą;Func<bool>Ć;HashSet<string>ć=new HashSet<string>();Ĉ ĉ=new Ĉ();Ċ ċ;Č č=new Č();Ď ď=
new Ď(),đ=new Ď{Đ=true};Ē ē=new Ē();Ĕ ĕ=new Ĕ();Ė ė=new Ė();Ę ę=new Ę();Ě ě=new Ě();Dictionary<string,double>Ĝ=new
Dictionary<string,double>(),ĝ=new Dictionary<string,double>();List<Ğ>ğ=new List<Ğ>();Ġ[]ġ=new Ġ[4];Func<string,bool>Ģ;ģ Ĥ,ĥ,Ħ,ħ,Ĩ;
bool ĩ,Ī,ī,Ĭ,ĭ,Į,į,İ,ı,Ĳ,ĳ,Ĵ,ĵ,Ķ,ķ;ĸ Ĺ;List<KeyValuePair<string,string>>ĺ=new List<KeyValuePair<string,string>>(),Ļ=new List
<KeyValuePair<string,string>>();bool ļ;Ľ ľ;List<Ŀ>ŀ;long Ł;double[]ł=new double[19];Ń ń=new Ń();IMyBroadcastListener Ņ;
string ņ,Ň,ň;bool ŉ;List<Ŋ>ŋ=new List<Ŋ>();List<string>Ō=new List<string>();List<List<string>>ō=new List<List<string>>();List<
Ŏ>ŏ=new List<Ŏ>();Ö Ő=new Ö();ő Œ=new ő();œ Ŕ=new œ(R);StringBuilder ŕ=new StringBuilder();Ŗ ŗ=new Ŗ();Ř ř=new Ř();List<Ś
>ś;double Ŝ=1e9;Dictionary<long,double>ŝ=new Dictionary<long,double>();Dictionary<int,long>Ş=new Dictionary<int,long>();ş
Š;string š,Ţ;double ţ=-Ë,Ť,ť,Ŧ=-Ê,ŧ,Ũ=-1e9;DateTime ũ=DateTime.UtcNow,Ū=DateTime.UtcNow,ū;Ŭ ŭ;Ŭ Ů,ů,Ű,ű,Ų,ų,Ŵ;HashSet<
string>ŵ=new HashSet<string>();Dictionary<string,string>Ŷ=new Dictionary<string,string>();List<List<string>>ŷ=new List<List<
string>>();Dictionary<string,ê>Ÿ=new Dictionary<string,ê>();Ź ź=new Ź();string Ż="";bool ż;Ž ž=new Ž();List<ſ>ƀ=new List<ſ>(),
Ɓ;List<string>Ƃ=new List<string>(),ƃ=new List<string>(),Ƅ=new List<string>();List<ƅ>Ɔ,Ƈ;List<string>ƈ=new List<string>();
List<Ɖ>Ɗ=new List<Ɖ>();IMyTerminalBlock Ƌ,ƌ,ƍ;List<IMyLightingBlock>Ǝ;List<string>Ə=new List<string>();List<ſ>Ɛ;List<Ƒ>ƒ=new
List<Ƒ>(),Ɠ=new List<Ƒ>();Ƒ Ɣ=new Ƒ("catch-all");List<ê>ƕ=new List<ê>();public
 Program
(){ŭ=new Ŭ(Ɩ);Ů=new Ŭ(Ɩ);ů=new Ŭ(Ɩ);Ű=new Ŭ(Ɩ);ű=new Ŭ(Ɩ);Ų=new Ŭ(Ɩ);ų=new Ŭ(Ɩ);Ŵ=new Ŭ(Ɩ);Ĺ=new ĸ(Ɩ);ŷ.Ɨ(ŭ.Ƙ);ŷ.Ɨ(Ĺ.ƙ);ŷ
.Ɨ(Ĺ.ƚ);ŷ.Ɨ(Ű.Ƙ);ŷ.Ɨ(ű.Ƙ);ŷ.Ɨ(Ų.Ƙ);ŷ.Ɨ(Ŵ.Ƙ);ō.Ɨ(Ō);Ģ=ƛ;ą=Ɯ;Ć=()=>Runtime.CurrentInstructionCount>Runtime.
MaxInstructionCount/2;ŗ.Ɲ=Ć;foreach(var Ơ in ƞ.Ɵ)ƒ.Ɨ(new Ƒ(Ơ));ĥ=new ģ(ơ,Ƣ.ƣ);Ħ=new ģ(Ƥ,Ƣ.ƥ);ħ=new ģ(Ʀ,Ƣ.ƥ);ċ=new Ċ(ĉ,Ą,Ÿ,O){Ɲ=Ć};Ĥ=new ģ(Ƨ
,Ƣ.ƨ);Ĩ=new ģ(Ʃ,Ƣ.ƥ);Ņ=IGC.RegisterBroadcastListener(G);ī=Ĭ=true;Runtime.UpdateFrequency=UpdateFrequency.Update1;ƪ(null);
Echo(Ň);var Ƭ=ƫ();Ɩ("v"+E+" started");Ɩ(Ƭ);}public void
 Save
(){}public void
 Main
(string ƭ,UpdateType Ʈ){var Ư=(Ʈ&(UpdateType.Update1|UpdateType.Update10|UpdateType.Update100))!=0;if(Ư){ư();õ=Runtime.
CurrentInstructionCount;return;}Œ.Ʊ(Runtime.LastRunTimeMs,Š);Š=ş.Ʋ;š=ƭ;Ţ=null;ĭ=false;if(ƭ!=null&&ƭ.StartsWith(F))Ƴ(ƭ);else if(ƭ==
"configReload")ƴ("configReload is obsolete - edits load by themselves\n"+Ƶ());else if(ƭ=="learn")ƴ(ƶ());else if(ƭ=="unloadShip")ƴ(Ʒ())
;else if(ƭ=="statsReset"){Œ.Ƹ();Ő.ƹ();ò=0;ó=0;ý=0;ƴ("run stats reset");}else if(!string.IsNullOrEmpty(ƭ))ƴ(
"unrecognized command");ũ=DateTime.UtcNow;õ=Runtime.CurrentInstructionCount;}void ư(){var ƺ=Runtime.LastRunTimeMs;var ƻ=Runtime.
TimeSinceLastRun.TotalSeconds;var Ƽ=DateTime.UtcNow;ū=Ƽ;if(!Į){Į=true;ƻ=0.0;var ƽ=(Ƽ-Ū).TotalSeconds;if(ƽ>Î)Ɩ("first run "+ƽ.ToString(
"0")+" s after compile");Ū=Ƽ;}į=(Ƽ-Ū).TotalSeconds<ł[Å];var ƾ=(Ƽ-ũ).TotalSeconds;ũ=Ƽ;if(ƻ>Í&&Ť>0.0)Ɩ("no run for "+ƻ.
ToString("0.0")+" s (wall "+ƾ.ToString("0.0")+" s)");var ƿ=Š;string ǀ=š,ǁ=Ţ;var ǂ=ĭ;š=Ţ=null;ĭ=false;Œ.Ʊ(ƺ,ƿ);var ǃ=Runtime.
UpdateFrequency;Œ.Ǆ(ƻ,(ǃ&UpdateFrequency.Update1)!=0?0:(ǃ&UpdateFrequency.Update10)!=0?1:2);Ť+=ƻ;Ŝ+=ƻ;Š=ş.ǅ;Ő.ǆ(ƺ,ƻ,ī&&!į,ƾ,į);ı=Ő.Ǉ;if
(Ő.ǈ!=Ĳ){Ĳ=Ő.ǈ;Ɩ("sim "+Ő.ǉ.ToString("0.00")+"/"+Ő.Ǌ.ToString("0.00")+(Ĳ?" - parking":" - resuming"));}var ǋ=Me.
CustomData;if(ǋ==ň)ň=ǋ;else if(Ő.Ǉ){š="reload";var ǌ=Ƶ();Ɩ("Custom Data changed - "+ǌ);ƴ(ǌ);Š=ş.Ǎ;Ő.ǎ();}if(Ǐ()&&ŉ){š="standby";
Echo(Ň);if(!ń.ǐ&&!Ő.Ǒ)ǒ();Ǔ(ǔ.Ǖ);ǖ(ƿ,ǀ,ǁ,ǂ,ƺ,Ƽ);return;}var ǘ=Ǘ();if(!ǘ&&!Ő.Ǒ&&(ņ==null||!ń.ǐ)&&(Š==ş.ǅ||į&&!İ&&Ǚ())){Echo(Ň
);if(Ť-Ũ>=(Ő.ǚ?Ó:Ò)/Ǜ()-0.001||į&&!İ){Ũ=Ť;var ǜ=þ;do{var ǝ=Runtime.CurrentInstructionCount;Ǟ();ǟ(ǝ);}while(į&&!İ&&þ!=ǜ&&Ǚ
());if(þ==ǜ&&Ɛ!=null)İ=true;}}Ǔ(Ő.Ǡ(Ĭ));ǖ(ƿ,ǀ,ǁ,ǂ,ƺ,Ƽ);}void ǖ(ş ƿ,string ǡ,string Ǣ,bool ǣ,double ƺ,DateTime Ƽ){var ǥ=Ő.
Ǥ>ò;var Ǩ=Ő.Ǧ>ó||Ő.ǧ>ô||ǥ&&Ť-ţ>=Ë;var ǩ=(Ƽ-Ū).TotalSeconds;if(Ǩ||ƺ>ł[º]&&ǩ<Ì){if(Ǣ!=null)ǡ=ǡ==null?Ǣ:ǡ+"+"+Ǣ;if(ǣ)ǡ=ǡ==
null?"beat":ǡ+"+beat";Ɩ((Ǩ?"throttling "+Ǫ()+" (":"slow (")+ǫ.Ǭ(ƿ)+" "+(ǡ??"none")+" "+ƺ.ToString("0.000")+"ms "+õ+"i sim "+
Ő.ǉ.ToString("0.00")+") +"+ǩ.ToString("0")+"s");}if(ǥ)ţ=Ť;ò=Ő.Ǥ;ó=Ő.Ǧ;ô=Ő.ǧ;}bool Ǚ()=>(DateTime.UtcNow-ū).
TotalMilliseconds<Ï&&Runtime.CurrentInstructionCount<Runtime.MaxInstructionCount/4&&Runtime.CurrentInstructionCount+2*ö<Runtime.
MaxInstructionCount;void ǟ(int ǝ){var ǭ=Runtime.CurrentInstructionCount-ǝ;if(ǭ>ö)ö=ǭ;}bool Ǘ(){try{if(ė.Ǯ&&!Ő.ǯ&&!Ő.ǚ&&!ĩ){ĳ=!ĳ;if(ĳ){š=
"probe";ǰ();return true;}}if(!Ő.Ǉ&&!(į&&ı&&Ǚ()))return false;if(Ĵ||Ī){var Ǳ=!Ĵ;Ĵ=Ī=false;var ǲ=Ķ&&!Ǳ;ǳ(Ǳ);if(ǲ)ƫ();Š=ş.Ǎ;Ő.ǎ();
if(!į||!Ǚ())return false;}if(ř.Ǵ&&Ť-ť>=É){ǵ();if(!į||!Ǚ())return false;}if(!ř.Ǵ)Ƕ();Ƣ Ƿ;bool Ǹ;do{var Ǻ=ř.Ƙ as ǹ;if(Ǻ!=
null&&!Ǻ.Đ&&ł[Z]>0.0&&Ť-ŧ>=ł[Z])Ǻ.ǻ();var ǝ=Runtime.CurrentInstructionCount;Ƿ=ř.Ǽ();ǟ(ǝ);š=ǽ(ř.Ǿ??ř.Ƙ);if(ř.Ǿ==ď)ė.ǿ();var ȁ
=ř.Ƙ is Ȁ||ř.Ǿ is Ȁ;var Ȃ=(ř.Ǿ??ř.Ƙ)as Ȁ;Ǹ=Ȃ!=null&&Ȃ.Đ;if(ȁ)ī=Ĭ=true;if(Ƿ==Ƣ.ƣ){Š=ş.ȃ;Ő.ǎ();}else if(Ƿ==Ƣ.ƥ){Š=ř.Ƙ==ħ||ř
.Ǿ==ħ?ş.Ȅ:ş.ȅ;Ő.ǎ();}else if(Ƿ==Ƣ.Ȇ){if(!ȁ){ī=true;if(++ü>=Q)Ĭ=true;}Š=ş.ȇ;Ő.ǎ();}else if(Ƿ==Ƣ.Ȉ){Š=ş.ȇ;Ő.ǎ();}else if(Ƿ
==Ƣ.ȉ&&!Ǹ){Š=ş.Ȋ;Ő.ǎ();}else if(Ƿ==Ƣ.ƨ){Š=ş.ȋ;Ő.ǎ();}else if(Ƿ==Ƣ.Ȍ&&!ȁ){ī=true;}var ȍ=ř.Ǿ as ǹ;var Ȏ=ȍ!=null&&ȍ.Đ;if(Ȏ){ŉ
=true;Ɩ("warmed up +"+(DateTime.UtcNow-Ū).TotalSeconds.ToString("0")+"s");}if(ȍ!=null)ȏ(ȍ);var Ȑ=ř.Ǿ as Ȁ;if(Ȑ!=null)ȑ(Ȑ)
;if(ř.Ǿ!=null&&!ř.Ǵ)Ȓ(Ȏ);}while(į&&ř.Ǵ&&(Ǹ||Ƿ!=Ƣ.Ȍ&&Ƿ!=Ƣ.Ȇ&&Ƿ!=Ƣ.Ȉ&&Ƿ!=Ƣ.ȉ)&&Ǚ());Ő.ȓ();}catch(Exception Ȕ){ȕ(Ȕ);}return
false;}void Ƕ(){ĥ.Ȗ();Ħ.Ȗ();ħ.Ȗ();ï=0;ř.ȗ(ĥ);ř.ȗ(Ħ);ř.ȗ(ħ);}string ƶ(){if(ņ!=null)return Ș("learn");if(ĵ)return
"already saving after one more sweep";if(ż){ĵ=true;ș();return"saving after one more sweep";}Ț();ż=true;Ɩ("learning - arrange items, run learn again to save")
;return"learning: put items where they belong,\nthen run learn again to save";}string Ș(string ț)=>"standing by - run "+ț
+" on "+ņ;string Ʒ(){if(ņ!=null)return Ș("unloadShip");ș();Ȝ(ã);var Ȟ=ã.ȝ();return Ȟ>0?"unloading "+Ȟ+" ship"+(Ȟ==1?"":
"s"):"no ship docked";}void Ȯ(ȟ Ƞ){ƀ.ȡ();Ƃ.ȡ();Ů.Ȣ();foreach(var Ȧ in Ƞ.ȣ){string Ȥ=null;var ȥ=0;foreach(var Ơ in Ȧ.ȧ){Ȥ=Ơ;
ȥ++;}if(Ȧ.Ȩ)Ů.Ɨ(Ȧ.ȩ+": not a teacher - catch-all");else if(ȥ!=1)Ů.Ɨ(Ȧ.ȩ+": not a teacher - "+ȥ+" categories");else{ƀ.Ɨ(Ȧ)
;Ƃ.Ɨ(Ȥ);}}Ů.Ȫ();Ɔ=Ƞ.ȫ;ù=0;ž.Ȣ();foreach(var Ȭ in Ÿ.Values)Ȭ.ȭ();Ĩ.Ȗ();ř.ȗ(Ĩ);}bool Ʃ(){var ȯ=ƀ.Count;if(ù<ȯ+Ɔ.Count){å.ȡ(
);if(ù<ȯ){ƀ[ù].Ȱ.GetItems(å);foreach(var ȴ in å)ž.ȱ(Ƃ[ù],Ȳ.ȳ(ȴ.Type),ȵ.ȶ(ȴ.Type.TypeId));}else{var ȷ=Ɔ[ù-ȯ];var Ȭ=ȸ(ȷ.ȹ);
ȷ.Ȱ.GetItems(å);foreach(var ȴ in å){var Ⱥ=Ȳ.ȳ(ȴ.Type);var Ȼ=(double)ȴ.Amount;ž.ȼ(ȷ.ȹ,Ⱥ,Ȼ,ȷ.Ƚ);Ȭ.Ⱦ(Ⱥ,Ȼ);}}ù++;return false
;}ž.ȿ(ź,Ÿ);foreach(var Ȭ in Ÿ.Values)Ȭ.ɀ();ŭ.Ȣ();foreach(var ɂ in ž.Ɂ)ŭ.Ɨ(ɂ);ŭ.Ȫ();if(ĵ){ž.Ƀ(ź);if(ž.Ʉ)Ķ=Ĵ=true;Ʌ(ž.Ʉ?
"learn saved "+(ž.Ɇ.Count+ž.ɇ.Count)+" categories, "+ž.Ɉ.Count+" reserve lines":"learn: nothing to save");}return true;}void Ʌ(string
ɉ){ż=ĵ=false;ŭ.Ȣ();ŭ.Ȫ();Ů.Ȣ();Ů.Ȫ();Ɩ(ɉ);ƪ(ɉ);Echo(Ň);}string ǽ(Ɋ ǡ)=>ǡ is ǹ?"sort":ǡ is Ȁ?"bottle":ǡ is Ď?"craft":ǡ is
Ċ?"ledger":ǡ==ĥ?"fetch":ǡ==Ħ?"scan":ǡ==ħ?"build":ǡ==Ĥ?"plan":ǡ==Ĩ?"learn":null;class ģ:Ɋ{Func<bool>ɋ;readonly Ƣ ǌ;bool Ɍ;
public ģ(Func<bool>ɍ,Ƣ Ɏ){ɋ=ɍ;ǌ=Ɏ;}public void Ȗ()=>Ɍ=false;public bool ɏ=>Ɍ;public Ƣ Ǽ(){if(ɋ())Ɍ=true;return ǌ;}}bool ơ(){ɐ(
);ø=ß.Count;ť=Ť;Ȝ(ã);ŗ.Ȣ(ß,ã);return true;}void Ȝ(â ɑ){á.ȡ();GridTerminalSystem.GetBlocksOfType(á);ɑ.Ȅ(á,Me.CubeGrid,Me.
OwnerId,ɒ(w),ɒ(z),ɒ(ª),ɒ(µ));}void ɓ(){if(!Ő.Ǉ)return;Ȝ(ã);Š=ş.ȃ;š="scope";Ő.ǎ();}void ǵ(){ť=Ť;à.ȡ();GridTerminalSystem.
GetBlocksOfType<IMyTerminalBlock>(à);Ȝ(ä);Š=ş.ȃ;š="scope";if(Ť-Ŧ<Ê)return;var ɖ=ɔ(ø,à.Count)?"scope shrank "+ø+" to "+à.Count:ä.ɕ!=ã.ɕ?
"docking changed":null;if(ɖ==null)return;Ŧ=Ť;Ɩ(ɖ+" - rescanning");ș();}static bool ɔ(int ɗ,int ɘ)=>ɗ-ɘ>(ɗ/20>4?ɗ/20:4);bool Ƥ()=>!ŗ.Ǽ(P);
bool Ʀ(){var Ƞ=ŗ.ə;var ɛ=Ƞ.ɚ;if(ï==0){ŏ.ȡ();foreach(var Ȧ in Ƞ.ȣ)ŏ.Ɨ(Ȧ);ğ.ȡ();for(var ɜ=0;ɜ<4;ɜ++)ġ[ɜ]=new Ġ();é.ȡ();ë.ȡ();î
.ȡ();Ş.ȡ();ð=0;}var ɝ=Math.Min(ï+P,ɛ.Count);for(;ï<ɝ&&!Ć();ï++)ɞ(ɛ[ï]);if(ï<ɛ.Count||Ć())return false;ɟ(Ƞ);return true;}
bool Ƨ(){if(!ĩ){č.ȋ(ĉ,Ą,ċ.ɠ,ė.ɡ,Ť);ĩ=true;return false;}ĩ=false;ē.ȋ(ĉ,Ą,ğ,Ģ,È);var ɦ=ě.ɢ==ɣ.ɤ||ě.ɢ==ɣ.ɥ;if(ě.ɧ&&(ɦ||ĉ.ɨ(ě.ɩ)
>=1.0)&&!ē.ɪ.Contains(ě.ɫ))ē.ɪ.Ɨ(ě.ɫ);if(ě.ɧ)ɬ(ě.ɫ);ć.ȡ();foreach(var Ⱥ in ē.ɪ)ć.Ɨ(Ⱥ);foreach(var Ⱥ in ē.ɭ)ć.Ɨ(Ⱥ);if(ě.ɧ)ć
.Ɨ(ě.ɫ);ĕ.ɮ(č.ɯ,ē.ɪ);ɰ();ɱ();Ĺ.ɲ(č,ē,ĕ,ė,ě,ę);if(ņ!=null){ĕ.Ƹ();ė.Ƹ();ě.Ƹ();ɳ();return true;}ɴ();if(ɳ())return true;ľ.ɵ()
;if(č.ƙ.Count>0){ď.Ȗ(č,č.ƙ);ř.ȗ(ď);ī=true;}ř.ȗ(new ǹ(ç,ľ,O,ú,ƈ,Ɗ){Ɲ=Ć});ŧ=Ť;return true;}bool ɳ(){if(ŉ)return false;if(++
ñ>2){ŉ=true;return false;}ľ.ɵ();Ī=true;ŋ.ȡ();foreach(var ɻ in ċ.ɠ){for(var ɜ=ɶ.ɷ;ɜ<=ɶ.ɸ;ɜ++)ŋ.Ɨ(new Ŋ{ɹ=ɜ,ɺ=ɻ.ɼ,ɽ="",ɾ=1,
ɿ=""});break;}đ.Ȗ(č,ŋ);ř.ȗ(đ);ř.ȗ(new Ȁ(ç,ʀ(ŗ.ə.ʁ),O){Đ=true,Ɲ=Ć});ř.ȗ(new ǹ(ç,ľ,O,0,new List<string>(),new List<Ɖ>()){Đ=
true,Ɲ=Ć});return true;}bool ƛ(string ʂ){if(ľ==null)return false;var ʄ=Ȳ.ʃ(ʂ);foreach(var ʇ in ľ.ʅ(ȵ.ʆ(ʂ,ź),ȵ.ʆ(ʂ)))if(ʇ.ʈ(ʄ
))return true;return false;}void ɴ(){if(č.ʉ==Ł)return;Ł=č.ʉ;Ĵ=true;}void ɰ(){if(ĕ.ʊ){if(ė.ɿ!=ĕ.ʋ.ʌ)ė.Ƹ();return;}if(!ĕ.ʍ
||ĕ.ɧ.ɹ!=ʎ.ɽ){if(ė.ɢ!=ʏ.ʐ)ė.Ƹ();return;}ė.ȋ(ĕ.ɧ.ʌ,ċ.ɠ,č.ƙ);if(ė.ɢ==ʏ.ʑ){ĕ.ʒ();ĕ.ɮ(č.ɯ,ē.ɪ);}}void ǰ(){var ǌ=ė.ǆ(í,Ą);if(ǌ
==ʓ.A)return;if(ǌ==ʓ.ʑ){ė.ʔ();ĕ.ʒ();return;}var ȴ=ė.ɿ;var ʕ=ė.ɽ;Ą.ʖ(ȴ,ʕ);ĕ.ʗ(ʎ.ɽ,ȴ);ė.Ƹ();Ɩ("learned blueprint "+ȴ+" = "+ʕ
);if(Ą.ʘ())Ĵ=true;}void ɱ(){if(!ĕ.ʍ||ĕ.ɧ.ɹ!=ʎ.ʙ){if(ě.ɧ)ě.Ƹ();return;}if(!ě.ɧ||ě.ɫ!=ĕ.ɧ.ʌ){ě.Ƹ();ě.Ȣ(ĕ.ɧ.ʌ,ē.ʚ,ğ);return;
}Ŀ ʛ;if(!ʜ(ě.ʝ,out ʛ)){ě.Ƹ();return;}ʞ(ʛ.ʟ,Ĝ);ʞ(ʛ.ʠ,ĝ);double ʡ;Ĝ.ʢ(ě.ɫ,out ʡ);var ʦ=ě.ʣ(ʛ.ʤ.IsWorking,ʥ(Ĝ),ʡ,ĝ,È,Ç,Ť);if
(!ě.ɧ){Ɩ("learn "+ě.ɫ+": aborted - refinery disturbed");ě.Ƹ();return;}foreach(var ʨ in ğ)ě.ʧ(ʨ);if(ʦ==null)return;var ʩ=ě
.ɫ;Ą.ʪ(ʩ,ʦ);ĕ.ʗ(ʎ.ʙ,ʩ);ě.Ƹ();ē.ɪ.Remove(ʩ);ɬ(ʩ);Ɩ("learned yield "+ʩ);if(Ą.ʘ())Ĵ=true;}void ɬ(string ʩ){ē.ʫ.Remove(Ē.ʬ(ʩ)
);ē.ʫ.Remove(Ē.ʭ(È,ʩ));}bool Ɯ(string Ⱥ){List<ʮ>ʯ;return Ą.ʰ(Ⱥ,out ʯ)||!ć.Contains(Ⱥ);}bool ʜ(long ʱ,out Ŀ ʲ){if(ŀ!=null)
foreach(var ʳ in ŀ)if(ʳ.ʤ.EntityId==ʱ){ʲ=ʳ;return true;}ʲ=default(Ŀ);return false;}void ʞ(IMyInventory ʴ,Dictionary<string,
double>ɑ){ɑ.ȡ();if(ʴ==null)return;å.ȡ();ʴ.GetItems(å);foreach(var ȴ in å){var Ⱥ=Ȳ.ȳ(ȴ.Type);double Ȼ;ɑ[Ⱥ]=(ɑ.ʢ(Ⱥ,out Ȼ)?Ȼ:0.0)
+(double)ȴ.Amount;}}static double ʥ(Dictionary<string,double>ʵ){var ʶ=0.0;foreach(var Ȼ in ʵ.Values)ʶ+=Ȼ;return ʶ;}void ɐ
(){ß.ȡ();GridTerminalSystem.GetBlocksOfType<IMyTerminalBlock>(ß);}void ɟ(ȟ Ƞ){if(ç.Count>ð)ç.RemoveRange(ð,ç.Count-ð);ʷ(Ƞ
);ľ=new Ľ(ŏ);var ʸ=î;î=í;í=ʸ;ę.ʹ(í,č.ʉ);ŀ=Ƞ.ɚ;if(ż)Ȯ(Ƞ);else{ċ.Ȗ(ç,é,ë,í);ķ=true;ř.ȗ(ċ);if(ņ==null||!ŉ){Ĥ.Ȗ();ř.ȗ(Ĥ);}}ü=
0;ÿ=Ƞ.ɚ.Count;Ā=Ƞ.ȣ.Count;Ɛ=Ƞ.ȣ;ʺ();Ƌ=Ƞ.ʻ;ƌ=Ƞ.ʼ;ƍ=Ƞ.ʽ;Ƈ=Ƞ.ʾ;Ɓ=Ƞ.ʿ;Ǝ=Ƞ.ˀ;ˁ(Ƞ.ʁ);}void ˁ(List<IMyGasTank>ˆ){ś=null;if(ł[Y]
<=0.0||Ŝ<ł[Y]*60.0||ˆ.Count==0)return;ś=ʀ(ˆ);if(ś.Count==0)ś=null;}List<Ś>ʀ(List<IMyGasTank>ˆ){var ˇ=new List<Ś>(ˆ.Count);
foreach(var ˈ in ˆ){var ˉ=ˈ.GetInventory(0);if(ˉ!=null)ˇ.Ɨ(new ˊ(ˈ,ˉ,å));}return ˇ;}void ȏ(ǹ ǡ){var Ȟ=ç.Count;var ˌ=ǡ.Đ?0:ǡ.ˋ;
foreach(var ˍ in Ş)if(((ˍ.Key-ǡ.ˎ+ˌ)%Ȟ+Ȟ)%Ȟ<ˌ)ŝ[ˍ.Value]=Ť;if(!ǡ.Đ)ú=ǡ.ˎ;û+=ˌ;if(û>=ç.Count||ǡ.Đ){ů.Ȣ();Ű.Ȣ();foreach(var Ơ in
ƈ)ů.Ɨ("no route for "+Ơ+" - add [SHEPHERD:"+Ơ+"]");foreach(var ˏ in Ɗ)Ű.Ɨ("can't reach "+ˏ.ː+" for "+ˏ.ȵ+
" - check conveyor/sorter");ů.Ȫ();Ű.Ȫ();ˑ();if(!ǡ.Đ){foreach(var ˡ in ã.ˠ)Ɩ("unloaded "+ˡ.CustomName);ã.ˠ.ȡ();}}if(ǡ.Đ||ś==null||ś.Count==0)return
;ř.ȗ(new Ȁ(ç,ś,O){Ɲ=Ć});ī=true;Ɩ("refilling bottles ("+ś.Count+" tank"+(ś.Count==1?"":"s")+")");}void ȑ(Ȁ ǡ){ˢ(ǡ.ˣ);ś=
null;if(!ǡ.Đ)Ŝ=0.0;}void ˢ(List<string>ɘ){ű.Ȣ();foreach(var ˤ in ɘ)ű.Ɨ("bottles stuck in "+ˤ+" - storage full/unreachable");
ű.Ȫ();}void Ȓ(bool ˬ){ý++;ī=ü>0||ż||ˬ;Ĭ=ü>=Q||ż||ˬ;}void Ƴ(string ƭ){Ő.ˮ();ș();Ǔ(Ő.Ǡ(false));Ɩ("standing down ("+ƭ+")");}
bool Ǐ(){var Ͱ=Me.CubeGrid;var Ͳ=Ń.ͱ((int)ł[h],Ͱ.IsStatic,Ͱ.GridSizeEnum==MyCubeSize.Large,Ő.ǯ);if(ã.ɕ==0)ɓ();while(Ņ.
HasPendingMessage){var ͳ=Ņ.AcceptMessage();if(ͳ.Source==IGC.Me||!(ͳ.Data is MyTuple<long,long,string>))continue;var ʹ=(MyTuple<long,long,
string>)ͳ.Data;var Ͷ=GridTerminalSystem.GetBlockWithId(ʹ.Item2);var ǝ=Ͷ==null||Ͷ.OwnerId!=Me.OwnerId?-1:ã.ͷ(Ͷ.CubeGrid);if(ǝ<0
)continue;if(ń.ͺ(ͳ.Source,ʹ.Item1,ʹ.Item3,Ť,ǝ==0)&&!Ń.ͻ(ʹ.Item1,ͳ.Source,Ͳ,IGC.Me))Ɩ(ʹ.Item3+" standing by");}if(ń.ͼ(Ť)){
ĭ=true;IGC.SendBroadcastMessage(G,new MyTuple<long,long,string>(Ͳ,Me.EntityId,Me.CustomName+" on "+Ͱ.CustomName),Ô);if(ņ
!=null&&!ř.Ǵ)ɓ();}var Ά=ń.ͽ(IGC.Me,Ͳ,Ť);if(Ά!=ņ){if(ņ==null){Ț();if(ż)Ʌ("learn cancelled - standing by");}Ɩ(Ά!=null?
"standing by - "+Ά+" leads":"resuming - no higher-priority SHEPHERD");ņ=Ά;Ō.ȡ();if(Ά!=null)Ō.Ɨ(Ά+" leads");ƪ(null);}return ņ!=null;}void
Ț(){ș();ĕ.Ƹ();ė.Ƹ();ě.Ƹ();}void ș(){var Ǻ=ř.Ƙ as ǹ;if(Ǻ!=null)ú=Ǻ.ˎ;ř.Έ();ĩ=false;ś=null;ŗ.Ƹ();ˑ();ī=Ĭ=false;if(ė.ɢ==ʏ.Ή)
ė.Ƹ();}void ˑ(){ƈ.ȡ();Ɗ.ȡ();û=0;}void Ɩ(string Ί){var ɂ=Ό.Ύ(Ώ())+" "+Ί;Ŕ.Ɨ(ɂ);}DateTime Ώ()=>DateTime.UtcNow.AddHours(ł[S
]);void ȕ(Exception Ȕ){Ț();Ő.ΐ();Ɩ("step failed: "+Ȕ.Message);}void Ǔ(ǔ Α){var ǃ=Α==ǔ.Β?UpdateFrequency.Update1:Α==ǔ.Ǖ?
UpdateFrequency.Update100:UpdateFrequency.Update10;if(Runtime.UpdateFrequency!=ǃ)Runtime.UpdateFrequency=ǃ;}string Ƶ(){if(Ĵ){Ĵ=ļ=false;
ǳ(false);}Ț();return ƫ();}string ƫ(){Ÿ.ȡ();ƕ.ȡ();Ɠ.ȡ();ź.Έ();Ą.Γ();č.ʉ=0;Ł=0;Ż="";for(var Δ=0;Δ<ł.Length;Δ++)ł[Δ]=Þ[3*Δ+2
];Ε();var ǋ=ň=Me.CustomData;if(string.IsNullOrEmpty(ǋ)||ǋ.Trim().Length==0){ļ=Ĵ=true;return
"no config (Custom Data empty)";}var Η=new Ζ();string Θ;if(!Η.Ι(ǋ,out Θ)){Ɩ("bad Custom Data: "+Θ);return"config parse failed";}var Λ=new Κ(Η,H,I,J,L);
var Μ=new List<string>();Λ.Ν(Μ);var Ξ=0;Ŵ.Ȣ();foreach(var Ρ in Μ){string Ο;if(!Π(Ρ,out Ο))continue;var Ȭ=ȸ(Ο);foreach(var Τ
in Λ.Σ(Ρ)){if(Τ.Key==ê.Υ){if(!bool.TryParse(Τ.Value,out Ȭ.Ƚ))Ɩ("bad setting '"+Τ.Key+"="+Τ.Value+"' in ["+Ρ+"]");continue;
}Φ Χ;if(Φ.Ι(Τ.Value,out Χ)){var Ⱥ=ȵ.Ψ(Τ.Key);Ȭ.Ω(Ⱥ,Χ);Ξ++;if(Χ.Ϊ){if(Ⱥ.Ϋ("Ore/"))Ŵ.Ɨ("A inert on "+Ⱥ+
" - can't produce ore");else if(Χ.ά==έ.ή&&Ⱥ.Ϋ("Ingot/"))Ŵ.Ɨ("A inert on "+Ⱥ+"L - ingots never disassemble");}}else Ɩ("bad quota '"+Τ.Key+"="+Τ
.Value+"' in ["+Ρ+"]");}}Ŵ.Ȫ();var ί=0;foreach(var Τ in Λ.Σ(H)){if(ȵ.ΰ(Τ.Key,Τ.Value)){ź.α(Τ.Key,Τ.Value);ί++;}else Ɩ(
"bad category '"+Τ.Key+"="+Τ.Value+"' in ["+H+"]");}foreach(var Τ in Λ.Σ(N)){var Δ=Array.IndexOf(Õ,Τ.Key);if(Δ<0){Ɩ("unknown setting '"+
Τ.Key+"' in ["+N+"]");continue;}var Ȟ=0;var β=false;var γ=0.0;var ε=Δ==h?int.TryParse(Τ.Value,out Ȟ):δ(Δ)?bool.TryParse(Τ
.Value,out β):double.TryParse(Τ.Value,out γ)&&γ>=Þ[3*Δ]&&γ<=Þ[3*Δ+1];if(ε)ł[Δ]=Δ==h?Ȟ:δ(Δ)?(β?1:0):γ;else Ɩ(
"bad setting '"+Τ.Key+"="+Τ.Value+"' in ["+N+"]");}if(ł[Á]<ł[À]){Ɩ("resumeSim below parkSim in ["+N+"] - both default");ł[À]=Ö.Ù;ł[Á]=Ö
.Ú;}Ε();ζ();if(Λ.η(N,Ļ))ļ=Ĵ=true;č.ʉ=0;foreach(var Τ in Λ.Σ(I)){long ʱ;if(Τ.Key==M&&long.TryParse(Τ.Value,out ʱ))č.ʉ=ʱ;}Ł
=č.ʉ;var θ=0;foreach(var Τ in Λ.Σ(J)){if(Ą.ι(Τ.Key,Τ.Value))θ++;else Ɩ("bad recipe '"+Τ.Key+"="+Τ.Value+"'");}foreach(var
Τ in Λ.Σ(L)){if(Ą.κ(Τ.Key,Τ.Value))θ++;else Ɩ("bad yield '"+Τ.Key+"="+Τ.Value+"'");}foreach(var Ȭ in Ÿ.Values)Ȭ.λ(ź);μ();
Ż=Λ.ν();return"reloaded "+Ÿ.Count+" pool"+(Ÿ.Count==1?"":"s")+", "+Ξ+" quotas, "+ί+" overrides, "+θ+" facts"+
"\npriority "+ł[h]+(ɒ(w)?", factionShare":"")+(ɒ(z)?", dockedProduction":"")+(ɒ(ª)?", dockedFuel":"")+(ɒ(µ)?", autoUnloadShip":"")+
"\npeakMs "+ł[º]+", parkSim "+ł[À]+", resumeSim "+ł[Á]+", backoffSim "+ł[Â]+"\nspikeMs "+ł[Ã]+", spikeWindowSeconds "+ł[Ä]+
", startupSeconds "+ł[Å]+"\nfill % "+ł[U]+"/"+ł[W]+"/"+ł[X]+", bottles "+ł[Y]+" min, pass "+ł[Z]+" s, UTC"+(ł[S]<0?"":"+")+ł[S]+", wrap "+ł
[Æ];}static bool δ(int ξ)=>ξ>h&&ξ<=µ;bool ɒ(int ξ)=>ł[ξ]!=0;void Ε(){Ő.ο(Œ.π=ł[º],ł[À],ł[Á],ł[Â]);Ő.ρ(ł[Ã],ł[Ä]);}void ǳ(
bool Ǳ){var Η=new Ζ();string Θ;if(!Η.Ι(Me.CustomData,out Θ)){Ɩ("can't save config: "+Θ);return;}var Λ=new Κ(Η,H,I,J,L);var ʦ
=Ķ&&!Ǳ;if(ʦ)Λ.ς(H,ź.σ);ĺ.ȡ();if(Ł!=0)ĺ.Ɨ(new KeyValuePair<string,string>(M,Ł.ToString()));Λ.ς(I,ĺ);Ą.τ(ĺ);Λ.ς(J,ĺ);Ą.υ(ĺ)
;Λ.ς(L,ĺ);if(ʦ)foreach(var ɂ in ž.Ɉ)Λ.φ(ɂ.χ,ɂ.ʌ,ɂ.ψ);if(!Ǳ)Ķ=false;ζ();var ω=(ļ||Ǳ)&&Λ.η(N,Ļ);if(!Ǳ)ļ=false;var ϊ=Λ.ν();
if(Ǳ){Λ.ϋ();return;}if(ϊ==Ż&&!ʦ&&!ω)return;Me.CustomData=Λ.ϋ();ň=Me.CustomData;Ż=ϊ;}void ζ(){Ļ.ȡ();for(var Δ=0;Δ<ł.Length;
Δ++)Ļ.Ɨ(new KeyValuePair<string,string>(Õ[Δ],δ(Δ)?(ɒ(Δ)?"true":"false"):ł[Δ].ToString()));}static bool Π(string Ρ,out
string Ȭ){Ȭ=null;if(Ρ==null||!Ρ.ό("Reserve"))return false;var ώ=Ρ.ύ("Reserve".Length);if(ώ.Length==0){Ȭ="";return true;}if(ώ[0
]==':'){Ȭ=ώ.ύ(1);return true;}return false;}ê ȸ(string ˤ){ê Ȭ;if(!Ÿ.ʢ(ˤ,out Ȭ)){Ȭ=new ê(ˤ);Ÿ[ˤ]=Ȭ;}return Ȭ;}void μ(){ƕ.ȡ
();Ɠ.ȡ();foreach(var Ȭ in Ÿ.Values){if(Ȭ.Ϗ==0)continue;ƕ.Ɨ(Ȭ);Ɠ.Ɨ(new Ƒ(ê.ϐ(Ȭ.ȩ)));}}static string[]ϑ={"status","debug",
"log","levels","stock"};int Ǜ()=>3+(Ƈ?.Count??0)+(Ɓ?.Count??0);void Ǟ(){var ϒ=3+(Ƈ?.Count??0);var ϓ=Ǜ();if(þ>=ϓ)þ=0;Ţ=ϑ[þ<3?þ
:þ<ϒ?3:4];if(þ==0)ϔ();else if(þ==1)ϕ();else if(þ==2)ϖ();else if(þ<ϒ)ϗ(Ƈ[þ-3]);else Ϙ(Ɓ[þ-ϒ]);þ=þ+1>=ϓ?0:þ+1;}void Ϙ(ſ ϙ){
if(!ċ.ɏ)return;if(ķ){ķ=false;ĉ.Ϛ(Ə);Ə.ϛ();ƃ.ȡ();foreach(var Ⱥ in Ə)ƃ.Ɨ(ȵ.ʆ(Ⱥ,ź));}ŕ.ȡ();foreach(var Ϟ in ϙ.ȧ)Ϝ.ϝ(ŕ,Ϟ,Ə,ƃ,ĉ
);if(ϙ.Ȩ)Ϝ.ϝ(ŕ,null,Ə,ƃ,ĉ);ϟ(ϙ.ʤ,ŕ.Length>0?ŕ.ToString():"name a category",true);}void ϗ(ƅ ϙ){ŕ.ȡ();ê Ȭ;if(Ÿ.ʢ(ϙ.ȹ,out Ȭ)
&&(Ȭ.Ϗ>0||Ȭ.Ϡ>0))Ϝ.ϝ(ŕ,Ȭ);else ŕ.ϡ(ê.ϐ(ϙ.ȹ)).ϡ(" · no quotas, no container");ϟ(ϙ.ʤ,ŕ.ToString(),true);}void ǒ(){þ=þ>=2?0:þ
+1;Ţ=ϑ[þ];if(þ==1){ϕ();return;}if(þ==2){ϖ();return;}Ϣ(Color.Lime);if(Ƌ==null)return;ϣ.ϝ(ŕ,E,Me.CustomName,"standing by",Ό
.Ϥ(Ώ()),null,null,ō,-1,false,(int)ł[Æ]);ϟ(Ƌ,ŕ.ToString(),true);}void ϕ(){ǫ.ϝ(ŕ,E,Me.CustomName,ϥ(),Ǫ(),ý,ÿ,Ā,Ő.Ǥ,Ő.Ϧ,Ő.ϧ,
Ő.Ϩ,Ő.ǉ,Ő.Ǌ,Œ);ϟ(ƌ,ŕ.ToString(),true);}string ϥ()=>ņ!=null?"standing by":ϩ(true);string ϩ(bool Ϫ)=>Ő.ǯ?"HALTED":ż?
"learning":Ϫ&&Ő.ǚ?"THROTTLED":ī?"working":"idle";string Ǫ(){var ǃ=Runtime.UpdateFrequency;return(ǃ&UpdateFrequency.Update100)!=0?
"U100":(ǃ&UpdateFrequency.Update10)!=0?"U10":(ǃ&UpdateFrequency.Update1)!=0?"U1":"U0";}void ϖ(){if(ƍ==null||!Ŕ.ϫ)return;Ŕ.ϝ(ŕ)
;ϟ(ƍ,ŕ.ToString(),false);Ŕ.Ϭ();}void ϔ(){Ϣ(Ő.ǯ||Ő.ϭ?Color.Red:ż||Ϯ()?Color.Yellow:Color.Lime);if(Ƌ==null)return;ϯ();ϰ();ϣ
.ϝ(ŕ,E,Me.CustomName,ϩ(false),Ό.Ϥ(Ώ()),ƒ,Ɠ,ŷ,ę.ϱ,č.ʉ!=0,(int)ł[Æ]);ϟ(Ƌ,ŕ.ToString(),true);}void Ϣ(Color ϲ){if(Ǝ!=null)
foreach(var ϳ in Ǝ)if(ϳ.Color!=ϲ)ϳ.Color=ϲ;}bool Ϯ(){foreach(var ϴ in ŷ)if(ϴ!=Ĺ.ƙ&&ϴ.Count>0)return true;return false;}void ϯ()
{foreach(var ǃ in ƒ){ǃ.ϵ=0.0;ǃ.Ϸ=0.0;ǃ.ϸ=false;}var Ϲ=0.0;var Ϻ=0.0;var ϻ=false;if(Ɛ!=null)foreach(var Ȧ in Ɛ){var ϼ=(
double)(float)Ȧ.Ȱ.CurrentVolume;var Ͻ=(double)(float)Ȧ.Ȱ.MaxVolume;foreach(var Ơ in Ȧ.ȧ){var ǃ=Ͼ(Ơ);if(ǃ==null)continue;ǃ.ϵ+=ϼ
;ǃ.Ϸ+=Ͻ;ǃ.ϸ=true;}if(Ȧ.Ȩ){Ϲ+=ϼ;Ϻ+=Ͻ;ϻ=true;}}var Ͽ=Ϻ>0.0?Ϲ/Ϻ:0.0;foreach(var ǃ in ƒ){ǃ.Ѐ=false;if(ǃ==Ɣ){ǃ.Ё=true;ǃ.Ђ=Ͽ;}
else if(ǃ.ϸ){ǃ.Ё=true;ǃ.Ђ=ǃ.Ϸ>0.0?ǃ.ϵ/ǃ.Ϸ:0.0;}else if(ϻ){ǃ.Ё=true;ǃ.Ѐ=true;ǃ.Ђ=Ͽ;}else{ǃ.Ё=false;ǃ.Ђ=0.0;}}}Ƒ Ͼ(string Ơ){
foreach(var ǃ in ƒ)if(ǃ.ȩ==Ơ)return ǃ;return null;}void ʺ(){Ƅ.ȡ();if(Ɛ!=null)foreach(var Ȧ in Ɛ)foreach(var Ơ in Ȧ.ȧ)ƞ.Ѓ(Ƅ,Ơ);
foreach(var Τ in ź.σ)ƞ.Ѓ(Ƅ,Τ.Value);Ƅ.ϛ();var Є=ƞ.Ɵ.Length;ƒ.RemoveRange(Є,ƒ.Count-Є);foreach(var Ơ in Ƅ)ƒ.Ɨ(new Ƒ(Ơ));if(Ɛ!=
null)foreach(var Ȧ in Ɛ)if(Ȧ.Ȩ){ƒ.Ɨ(Ɣ);break;}}void ϰ(){for(var Δ=0;Δ<ƕ.Count;Δ++){var ǃ=Ɠ[Δ];double Ѕ;ǃ.Ё=ƕ[Δ].І(out Ѕ);ǃ.Ђ
=Ѕ;}}static void ϟ(IMyTerminalBlock ʳ,string Ї,bool Ј){var Љ=ʳ as IMyTextSurface??(ʳ as IMyTextSurfaceProvider)?.
GetSurface(0);if(Љ==null)return;if(Љ.ContentType!=ContentType.TEXT_AND_IMAGE)Љ.ContentType=ContentType.TEXT_AND_IMAGE;if(Ј&&Љ.Font
!="Monospace")Љ.Font="Monospace";Љ.WriteText(Ї);}void ƪ(string Њ)=>Ň=("SHEPHERD v"+E+(ņ!=null?" standing by\n"+ņ+
" leads\nTo lead: a higher priority= in\nthe Settings section of Custom Data\n\n":ż?" learning\nItems stay put. Run learn again\nto save and resume sorting\n\n":
" running\nLive info on tagged LCD panels\n\n")+"Commands: learn, statsReset,\nunloadShip"+(Њ!=null?"\n\n"+Њ:"")).Replace('[','(').Replace(']',')');void ƴ(string ǌ){ƪ
(ǌ);Echo(Ň);}void ɞ(Ŀ Ћ){var Ў=Ќ.Ѝ(Ћ.ʤ);Џ(Ћ,Ў);var Ȭ=Ћ.А?ȸ(Ћ.ê):null;var В=Ќ.Б(Ћ.ʤ);var Е=Ќ.Г(Ћ.Д,В);if(ě.ɧ&&ě.ʝ==Ћ.ʤ.
EntityId)Е=ě.Ж?З.Ɵ:З.И;if(Ћ.Ƚ&&Ћ.Д==Д.Й)Е=З.И;if(Ȭ!=null)Е=Ȭ.Ϗ>0?З.К:З.И;Л(Ћ.ʟ,Е,Е==З.К?Ȭ:null,М(Ћ,Ў),Ȭ);if(Ћ.ʠ!=null){var ʱ=Ћ.ʤ
.EntityId;var Р=ė.Н(ʱ)||ě.О&&ě.ʝ==ʱ?З.И:Ќ.П(В);if(Р==З.Ɵ){double ǝ;if(ŝ.ʢ(ʱ,out ǝ)&&Ť-ǝ<Ñ)Р=З.С;else Ş[ð]=ʱ;}Л(Ћ.ʠ,Р,null
,è.Т,null);}var У=Ћ.ʤ as IMyAssembler;if(У!=null)î.Ɨ(new Ф(У,Ћ.Х,Ћ.Ц,ā,å,Ă));}void Џ(Ŀ Ћ,Ч Ў){if(Ў==Ч.A)return;var Ϟ=Ќ.Ш(
Ў);if(Ϟ==null)return;var Ъ=Щ(Ў);if(Ъ<=0.0)return;var Ы=ě.ɧ&&ě.ʝ==Ћ.ʤ.EntityId;if(!Ы&&!Ќ.Ь(Ћ.ʤ))return;if(!Ћ.Ƚ)Ќ.Э(Ћ.ʤ);
var ʇ=Ы&&(ě.ɢ==ɣ.Ю||ě.ɢ==ɣ.ɤ)?(double)(float)Ћ.ʟ.MaxVolume:Ъ/100.0*(double)(float)Ћ.ʟ.MaxVolume;var ʨ=new Я(Ћ.ʟ,Ћ.ʤ.
EntityId,Ћ.ʤ.CustomName,Ϟ,ʇ,Ў==Ч.а?ą:null,Ы?null:ġ[(int)Ў]);if(Ы)ě.ʧ(ʨ);ŏ.Ɨ(ʨ);if(Ў==Ч.а)ğ.Ɨ(ʨ);}void Л(IMyInventory ʴ,З Е,ê б,è
Ў,ê в){if(ð<ç.Count)((г)ç[ð]).д(ʴ,Е,б);else ç.Ɨ(new г(ʴ,å,Е,б,ź));ð++;é.Ɨ(Ў);ë.Ɨ(в);}void ʷ(ȟ Ƞ){Ų.Ȣ();ų.Ȣ();foreach(var
Ȭ in Ÿ.Values)Ȭ.Ϡ=0;ŵ.ȡ();foreach(var ȷ in Ƞ.ȫ){if(ȷ.е)Ų.Ɨ(ȷ.ʤ.CustomName+": reserve ignores its [SHEPHERD:] tag");var Ȭ=
ȸ(ȷ.ȹ);Ȭ.Ϡ++;if(!ȷ.Ƚ)ŵ.Ɨ(ȷ.ȹ);if(Ȭ.Ϗ>0)ŏ.Ɨ(new ж(ȷ.Ȱ,Ȭ,ȷ.ʤ.CustomName));}foreach(var Ȭ in Ÿ.Values){if(Ȭ.Ϡ>0&&Ȭ.Ϗ==0)(ŵ.
Contains(Ȭ.ȩ)?Ų:ų).Ɨ("reserve "+ê.ϐ(Ȭ.ȩ)+" has no quota section");else if(Ȭ.Ϗ>0&&Ȭ.Ϡ==0&&!Ȭ.з())(Ȭ.Ƚ?ų:Ų).Ɨ("reserve "+ê.ϐ(Ȭ.ȩ)+
" quotas unused - no container");}ê.и(Ÿ,Ŷ,Ų);Ų.Ȫ();ų.Ȫ();}double Щ(Ч Ў)=>Ў==Ч.й?ł[U]:Ў==Ч.к?ł[W]:ł[X];static è М(Ŀ Ћ,Ч Ў)=>Ў==Ч.а&&Ќ.Ь(Ћ.ʤ)?è.л:Ў!=Ч.A?
è.м:Ћ.н?è.н:è.Т;
}
enum D{A,B,C}interface ф{long о{get;}bool Ь{get;}bool п{get;set;}string ȩ{get;}int Х{get;}D Ц{get;}bool р{get;}bool с{get;}void у(
bool т,bool Ǳ);}class Ę{const int х=3;List<int>ц=new List<int>(),ч=new List<int>(),ш=new List<int>();List<string>щ=new List<
string>();StringBuilder ъ=new StringBuilder();public List<string>ы=>щ;public int ϱ;bool э(int ь)=>ь>=ц.Count||ш[ь]==0&&(ц[ь]==
1||ц[ь]==0&&ч[ь]==0);public static bool я(ф ю)=>ю.Ц==D.B||ю.Ц==D.C&&!ю.р;public void ʹ<ѐ>(List<ѐ>ё,long ђ=0)where ѐ:ф{ц.ȡ
();ч.ȡ();ш.ȡ();щ.ȡ();foreach(var ю in ё){var Α=ю.Х;while(ц.Count<=Α){ц.Ɨ(0);ч.Ɨ(0);ш.Ɨ(0);}var ѓ=ю.Ц==D.B;if(ѓ)ц[Α]++;
else if(ю.Ц==D.C&&ю.р)ч[Α]++;if(Α>0&&є(ю)){ш[Α]++;щ.Ɨ(ю.ȩ+": cooperative switch doesn't match "+(ѓ?"Main":"Coop"));}}for(var
Α=0;Α<ц.Count;Α++){if(ц[Α]>1)щ.Ɨ(ѕ(ё,Α,D.B,"assemblers: several Main - "));else if(ц[Α]==0&&ч[Α]>0)щ.Ɨ(ѕ(ё,Α,D.C,
"assemblers: no Main among Coop "));}ϱ=0;foreach(var ю in ё){if(ю.Ц!=D.A&&ю.Ь&&э(ю.Х))ϱ++;ю.п=э(ю.Х)&&я(ю);if(ю.Х==0&&э(0)&&ю.о!=ђ&&є(ю))ю.у(ю.Ц==D.C,
false);}}static bool є(ф ю)=>ю.р&&(ю.Ц==D.B?ю.с:ю.Ц==D.C&&!ю.с);string ѕ<ѐ>(List<ѐ>ё,int ь,D і,string ї)where ѐ:ф{ъ.ȡ().ϡ(ї);
var Ȟ=0;foreach(var ю in ё){if(ю.Х!=ь||ю.Ц!=і||і==D.C&&!ю.р)continue;if(Ȟ==х){ъ.ϡ('…');break;}ъ.ϡ(Ȟ++>0?", ":"").ϡ(ю.ȩ);}
return ъ.ToString();}}interface Ś{bool ј{get;}bool љ(bool Ǳ);Ŏ њ{get;}æ ћ{get;}}class Ȁ:Ɋ{const int ќ=int.MinValue;enum ɢ{ȅ,љ,
ѝ,ў,џ}List<æ>Ѡ;List<Ś>ˆ;readonly int ѡ;ɢ Ѣ;int ѣ,Ѥ=ќ,ѥ,Ѧ,ѧ;Ś Ѩ;æ ѩ,Ѫ;bool ѫ,Ѭ,ѭ,Ɍ;int Ѯ;bool ѯ;string Ѱ;public List<
string>ˣ=new List<string>();public Ȁ(List<æ>ѱ,List<Ś>Ѳ,int ѳ){Ѡ=ѱ;ˆ=Ѳ;ѡ=ѳ>0?ѳ:int.MaxValue;}public bool ɏ=>Ɍ;public bool Đ;
public Func<bool>Ɲ=()=>false;public Ƣ Ǽ(){if(ˆ==null||Ѡ==null){Ɍ=true;return Ƣ.Ѵ;}if(ѯ){ѯ=false;var Ѷ=Ѫ.Ȫ(Đ)==ѵ.Ȇ;if(ѭ&&!Ѷ){ѷ(
Ѱ);if(Ѣ==ɢ.џ)Ѹ();}return Đ?Ƣ.ѹ:Ƣ.Ȇ;}while(true){if(Ѣ==ɢ.љ){Ѣ=ɢ.ѝ;if(Ѩ.ј){ѫ=Ѩ.љ(Đ);return Ƣ.ȉ;}ѫ=false;continue;}if(Ѣ==ɢ.ѝ
){var ѻ=Ѻ(Ѩ,ѩ);Ѣ=ɢ.ў;if(ѻ)return Ƣ.Ȍ;continue;}if(Ѣ==ɢ.ў){Ѣ=ɢ.ȅ;if(!ѫ)Ѥ--;continue;}if(Ѣ==ɢ.ȅ){var Ƿ=Ѽ();if(Ƿ==Ƣ.Ȍ||Ƿ==Ƣ.
ѹ)return Ƿ;Ѣ=ɢ.џ;Ѯ=0;Ѭ=false;continue;}var Ѿ=ѽ();if(Ѿ==Ƣ.Ѵ){if(Đ){if(!ѿ())return Ƣ.ѹ;ˣ.ȡ();}Ɍ=true;return Ƣ.Ѵ;}return Ѿ;}
}Ƣ Ѽ(){var Ҁ=0;while(ѣ<Ѡ.Count){var ҁ=Ѡ[ѣ];if(ҁ==null){ѣ++;Ѥ=ќ;continue;}ҁ.Ҋ();var Ȟ=ҁ.ɕ;if(Ѥ==ќ||Ѥ>=Ȟ)Ѥ=Ȟ-1;while(Ѥ>=0){
if(Ҁ>=ѡ||Ɲ())return Ƣ.ѹ;var Δ=Ѥ;Ҁ++;if(ȵ.ҋ(ҁ.Ҍ(Δ)))foreach(var ҍ in ˆ){Ҁ++;if(ҍ==null||!ҁ.Ҏ(Δ,ҍ.њ))continue;ҁ.ҏ(Δ,ҍ.њ);Ѫ=ҁ
;ѭ=false;ѯ=true;Ѩ=ҍ;ѩ=ҁ;Ѣ=ɢ.љ;return Ƣ.Ȍ;}Ѥ--;}ѣ++;Ѥ=ќ;if(++Ҁ>=ѡ||Ɲ())return Ƣ.ѹ;}return Ƣ.Ѵ;}Ƣ ѽ(){var Ҁ=0;while(Ѯ<ˆ.
Count){if(Ҁ>=ѡ||Ɲ())return Ƣ.ѹ;var ҍ=ˆ[Ѯ];if(ҍ==null){Ѹ();Ҁ++;continue;}if(ҍ.ј&&!Ѭ){Ѭ=true;ҍ.љ(Đ);return Ƣ.ȉ;}var ҁ=ҍ.ћ;ҁ.Ҋ()
;Ҁ++;var Ȟ=ҁ.ɕ;if(Ȟ<=0){Ѹ();continue;}var Ґ=Ȟ-1;while(ѥ<Ѡ.Count){if(Ҁ>=ѡ||Ɲ())return Ƣ.ѹ;Ҁ++;var Ȧ=Ѡ[ѥ++]as Ŏ;if(Ȧ==null
||!ҁ.Ҏ(Ґ,Ȧ))continue;ѥ=0;ҁ.ҏ(Ґ,Ȧ);Ѫ=ҁ;ѭ=true;Ѱ=ҍ.њ.ȩ;ѯ=true;return Ƣ.Ȍ;}ѷ(ҍ.њ.ȩ);Ѹ();}return Ƣ.Ѵ;}bool Ѻ(Ś ҍ,æ Ȧ){var ґ=Ȧ
as Ŏ;if(ґ==null)return false;var ҁ=ҍ.ћ;ҁ.Ҋ();var Ȟ=ҁ.ɕ;if(Ȟ<=0)return false;ҁ.ҏ(Ȟ-1,ґ);Ѫ=ҁ;ѭ=true;Ѱ=ҍ.њ.ȩ;ѯ=true;return
true;}bool ѿ(){var Ҁ=0;for(;Ѧ<ˆ.Count;Ѧ++,ѧ=0){var ҍ=ˆ[Ѧ];for(;ҍ!=null&&ѧ<Ѡ.Count;ѧ++){if(Ҁ++>=ѡ||Ɲ())return false;var ҁ=Ѡ[ѧ
];if(ҁ==null)continue;ҁ.Ҋ();if(ҁ.ɕ==0)continue;ҁ.Ҏ(0,ҍ.њ);ҁ.ҏ(0,ҍ.њ);ҁ.Ȫ(true);ҍ.љ(true);if(Ѻ(ҍ,ҁ))Ѫ.Ȫ(true);ѯ=false;
break;}}return true;}void Ѹ(){Ѯ++;Ѭ=false;ѥ=0;}void ѷ(string Ғ){foreach(var ҍ in ˣ)if(ҍ==Ғ)return;ˣ.Ɨ(Ғ);}}static class ƞ{
public const string ғ="Ores",Ҕ="Ingots",ҕ="Components",Җ="Tools",җ="Ammo",Ҙ="Consumables",ҙ="Others";public static string[]Ɵ={
ғ,Ҕ,ҕ,Җ,җ,Ҙ,ҙ};public static void Ѓ(List<string>ɑ,string Ȥ){if(string.IsNullOrEmpty(Ȥ)||ɑ.Contains(Ȥ))return;foreach(var
Қ in Ɵ)if(Қ==Ȥ)return;ɑ.Ɨ(Ȥ);}}static class ȵ{public const string қ="MyObjectBuilder_";public static string Ψ(string Ҝ)=>
string.IsNullOrEmpty(Ҝ)?"":Ҝ.Ϋ(қ)?Ҝ.ύ(қ.Length):Ҝ;public static string ʌ(string Ҝ,string ҝ)=>Ψ(Ҝ)+"/"+ҝ;static Dictionary<
string,string>Є=new Dictionary<string,string>();public static string ʆ(string Ⱥ){string Ơ;if(!Є.ʢ(Ⱥ,out Ơ)){var Ҟ=Ⱥ.IndexOf(
'/');Є[Ⱥ]=Ơ=ȶ(Ҟ>=0?Ⱥ.ύ(0,Ҟ):Ⱥ);}return Ơ;}public static string ʆ(string Ⱥ,Ź ҟ){string Ơ;return ҟ!=null&&ҟ.Ҡ(Ⱥ,out Ơ)?Ơ:ʆ(Ⱥ)
;}public static string ȶ(string Ҝ){if(string.IsNullOrEmpty(Ҝ))return ƞ.ҙ;var ҍ=Ψ(Ҝ);switch(ҍ){case"Ore":return ƞ.ғ;case
"Ingot":return ƞ.Ҕ;case"Component":return ƞ.ҕ;case"PhysicalGunObject":return ƞ.Җ;case"AmmoMagazine":return ƞ.җ;case
"ConsumableItem":return ƞ.Ҙ;case"GasContainerObject":return ƞ.Җ;case"OxygenContainerObject":return ƞ.Җ;default:return ƞ.ҙ;}}public
static bool ΰ(string Ⱥ,string ҡ)=>Ⱥ!=null&&Ⱥ.IndexOf('/')>0&&!string.IsNullOrEmpty(ҡ)&&ҡ.Trim().Length>0;public static bool ҋ(
string Ҝ){var ҍ=Ψ(Ҝ);return ҍ.Ϋ("GasContainerObject")||ҍ.Ϋ("OxygenContainerObject");}}class Ź{Dictionary<string,string>Ң=new
Dictionary<string,string>();public IEnumerable<KeyValuePair<string,string>>σ=>Ң;public void α(string Ⱥ,string Ϟ)=>Ң[ȵ.Ψ(Ⱥ)]=Ϟ;
public bool ң(string Ⱥ)=>Ң.Remove(Ⱥ);public void Έ()=>Ң.ȡ();public bool Ҡ(string Ⱥ,out string Ϟ)=>Ң.ʢ(Ⱥ,out Ϟ);}static class Ό
{public static string Ϥ(DateTime ҍ)=>Ҥ(ҍ.Hour)+":"+Ҥ(ҍ.Minute)+":"+Ҥ(ҍ.Second);public static string Ύ(DateTime ҍ)=>Ҥ(ҍ.
Hour)+":"+Ҥ(ҍ.Minute)+":"+Ҥ(ҍ.Second)+"."+Ҥ(ҍ.Millisecond/10);static string Ҥ(int Ȟ)=>Ȟ<10?"0"+Ȟ:Ȟ.ToString();}enum ɶ{ɷ,ҥ,Ҧ,
ҧ,Ҩ,ҩ,ɸ}struct Ŋ{public ɶ ɹ;public ì ɺ;public string ɽ,ɿ;public double ɾ;}class Č{List<Ŋ>Ҫ=new List<Ŋ>();List<string>ҫ=
new List<string>(),Ҭ=new List<string>(),ҭ=new List<string>(),Ү=new List<string>();List<string>[]ү={new List<string>(),new
List<string>(),new List<string>(),new List<string>(),new List<string>(),new List<string>(),new List<string>(),new List<
string>()};List<int>Ұ=new List<int>(),ұ=new List<int>(),Ҳ=new List<int>();List<ì>ҳ=new List<ì>();List<double>Ҵ=new List<double
>(),ҵ=new List<double>(),Ҷ=new List<double>();const double ҷ=120.0,Ҹ=5.0;long ҹ;double Һ,һ;ì Ҽ;bool ҽ;List<Ҿ>ҿ=new List<Ҿ
>();List<Ӏ>Ӂ=new List<Ӏ>();int ӂ;class Ҿ{public long о;public string ʌ,ɽ;public double Ӄ,ӄ,Ӆ;public bool ӆ;}public long ʉ
;public List<Ŋ>ƙ=>Ҫ;public List<string>ɯ=>ҫ;public List<string>[]Ӈ=>ү;public const int ӈ=0,Ӊ=1,ӊ=2,Ӌ=3,ӌ=4;public List<
string>Ӎ=>Ҭ;public List<string>ӎ=>ҭ;public string ӏ;public void ȋ(Ĉ Ӑ,ă ӑ,List<Ӓ>ё,long ӓ,double Ӕ){Ҫ.ȡ();ҫ.ȡ();foreach(var ˏ
in ү)ˏ.ȡ();Ҭ.ȡ();ҭ.ȡ();ӕ(ё);Ӗ(Ӑ,ӑ,ё);foreach(var ɻ in ё){var ӗ=ɻ.ɼ;if(Ә(ӗ)&&ӗ.Б&&ɻ.ә&&ӗ.о!=ʉ&&ӗ.о!=ӓ)Ҫ.Ɨ(new Ŋ{ɹ=ɶ.ҧ,ɺ=ӗ})
;}var ӛ=Ӛ(ё,Ӕ);Ӑ.Ϛ(Ү);foreach(var Ⱥ in Ү){var ӝ=Ӑ.Ӝ(Ⱥ);if(ӝ>=1.0){if(Ӑ.Ӟ(Ⱥ)>0)Ҭ.Ɨ(Ⱥ);else ӟ(Ⱥ,Math.Floor(ӝ),ӑ,ё,ӓ);
continue;}var ӡ=Ӑ.Ӡ(Ⱥ);if(ӡ<1.0)continue;if(Ӑ.Ӣ(Ⱥ)>0)ҭ.Ɨ(Ⱥ);else ӣ(Ⱥ,Math.Floor(ӡ),ӑ,ё,ӛ,ӓ);}if(Ҽ!=null)ʉ=0;}static bool Ә(ф ю)
=>ю.Х==0&&ю.Ц==D.C&&ю.р;public void ӧ(ì ю,string Ⱥ,string ʕ,double Ӥ,bool Ǳ){double ӥ;var Ӧ=Ή(ю,ʕ,out ӥ);ю.ӧ(ʕ,Ӥ,ӂ,Ǳ);var
Α=Ө(ю.о,ʕ);if(Ǳ)return;if(Α==null)ҿ.Ɨ(Α=new Ҿ{о=ю.о,ʌ=Ⱥ,ɽ=ʕ,ӄ=Ӧ,Ӆ=Ӧ});else ө(Α,Ӧ);Α.Ӄ+=Ӥ;Α.Ӆ+=Ӥ;}public void Ӫ(ì ю,string
ʕ,double Ӥ,bool Ǳ){var Α=Ө(ю.о,ʕ);if(Α==null||Ǳ)return;Α.Ӄ-=Ӥ;Α.Ӆ-=Ӥ;}Ҿ Ө(long ʱ,string ʕ){foreach(var Α in ҿ)if(Α.о==ʱ&&
Α.ɽ==ʕ)return Α;return null;}static void ө(Ҿ Α,double ӫ){var Ӭ=Α.Ӆ-ӫ;if(Ӭ>0){var ӭ=Math.Min(Ӭ,Α.ӄ);Α.ӄ-=ӭ;Α.Ӄ-=Ӭ-ӭ;}Α.Ӆ=ӫ
;if(Α.Ӄ>ӫ)Α.Ӄ=ӫ;}void Ӗ(Ĉ Ӑ,ă ӑ,List<Ӓ>ё){long Ӯ=0;foreach(var ɻ in ё){if(ɻ.ɼ.о!=ʉ||!ɻ.ɼ.Б)continue;Ӯ=ɻ.ɼ.о;ɻ.ɼ.ӯ(Ӂ);
foreach(var Ȕ in Ӂ)if(Ө(Ӯ,Ȕ.ɽ)==null)ҿ.Ɨ(new Ҿ{о=Ӯ,ʌ=ӑ.Ӱ(Ȕ.ɽ),ɽ=Ȕ.ɽ});}for(var Α=ҿ.Count-1;Α>=0;Α--){var ӱ=ҿ[Α];ì ӗ=null;
foreach(var ɻ in ё)if(ɻ.ɼ.о==ӱ.о)ӗ=ɻ.ɼ;double ӥ=0;var ӫ=ӗ==null?0:Ή(ӗ,ӱ.ɽ,out ӥ);ө(ӱ,ӫ);if(ӱ.о==Ӯ)ӱ.Ӄ=ӫ;if(ӱ.Ӄ<1){ҿ.RemoveAt(Α)
;continue;}var ӳ=Ӑ.Ӳ(ӱ.ʌ,ӗ.Б);foreach(var ю in Ҫ)if(ю.ɿ==ӱ.ʌ)ӳ-=ю.ɾ;var ˍ=ӱ.ӆ;ӱ.ӆ=ӳ>=1&&(ӗ.Б||ӗ.Ь);var Ӵ=Math.Min(Math.
Floor(ӳ),Math.Min(ӱ.Ӄ,Math.Floor(ӥ)));if(ˍ&&ӱ.ӆ&&Ӵ>=1)Ҫ.Ɨ(new Ŋ{ɹ=ɶ.ɸ,ɺ=ӗ,ɽ=ӱ.ɽ,ɾ=Ӵ,ɿ=ӱ.ʌ});}}double Ή(ì ю,string ʕ,out
double ӥ){ю.ӯ(Ӂ);var ʶ=0.0;ӥ=0;ӂ=-1;for(var Δ=0;Δ<Ӂ.Count;Δ++){if(Ӂ[Δ].ɽ!=ʕ)continue;ʶ+=Ӂ[Δ].ɾ;ӥ=Ӂ[Δ].ɾ-(Δ==0?1:0);ӂ=Δ;}return
ʶ;}bool Ӛ(List<Ӓ>ё,double Ӕ){ӏ=null;Ҽ=null;if(ʉ==0){ҹ=0;return false;}foreach(var ɻ in ё){var ӗ=ɻ.ɼ;if(ӗ.о!=ʉ)continue;if
(!Ę.я(ӗ)&&!Ә(ӗ))break;if(!ӗ.Б&&Ә(ӗ)){if(!ӗ.Ь)break;if(ӗ.с)Ҫ.Ɨ(new Ŋ{ɹ=ɶ.ҩ,ɺ=ӗ});else if(ɻ.ә)Ҽ=ӗ;return false;}if(!ɻ.ә){if
(!ӗ.Б)return false;if(ҹ!=ʉ||Һ!=ɻ.ӵ){ҹ=ʉ;Һ=ɻ.ӵ;һ=Ӕ;}else if(Ӕ-һ>=ҷ){Ҫ.Ɨ(new Ŋ{ɹ=ɶ.Ҩ,ɺ=ӗ});ӏ=
"clearing stalled disassembly queue on "+ӗ.ȩ;ҹ=0;}return false;}Ҫ.Ɨ(new Ŋ{ɹ=ɶ.ҧ,ɺ=ӗ});ʉ=0;ҹ=0;return true;}ʉ=0;ҹ=0;return false;}void ӕ(List<Ӓ>ё){Ұ.ȡ();ҳ.ȡ();Ҵ.
ȡ();double Ӷ=0,ӷ=0;var ц=0;ҽ=false;foreach(var ɻ in ё){var ӗ=ɻ.ɼ;var ӹ=ӗ.Ӹ;var ͳ=0;while(ͳ<ҳ.Count&&ҳ[ͳ].Ӹ!=ӹ)ͳ++;if(ͳ==ҳ
.Count)ҳ.Ɨ(ӗ);Ұ.Ɨ(ͳ);Ҵ.Ɨ(ɻ.ӵ);if(ӗ.Ц==D.C&&ӗ.р){if(!ӗ.Ь||ӗ.Б||ӗ.о==ʉ)continue;Ӷ+=ɻ.Ӻ;ӷ+=ɻ.ӵ;}else if(ӗ.Ц==D.B&&ӗ.п){ц++;ҽ
|=ӗ.Х==0;}}ҵ.ȡ();Ҷ.ȡ();foreach(var ɻ in ё){var ӻ=ɻ.ɼ.Ц==D.B&&ɻ.ɼ.п?1.0/ц:0;ҵ.Ɨ(ɻ.Ӻ+Ӷ*ӻ);Ҷ.Ɨ(ӷ*ӻ);}}void ӟ(string Ⱥ,double
Ȼ,ă ӑ,List<Ӓ>ё,long ӓ){string Ӽ=null;var ӽ=false;Ҳ.ȡ();ұ.ȡ();foreach(var Ӿ in ҳ)ұ.Ɨ(0);for(var Δ=0;Δ<ё.Count;Δ++){var ӗ=ё
[Δ].ɼ;if(!ӗ.п||!ӗ.Ь||ӗ.Б||ӗ.о==ʉ||ӗ.о==ӓ)continue;var ͳ=Ұ[Δ];if(ұ[ͳ]==0){var ӿ=ҳ[ͳ];ұ[ͳ]=!ӑ.Ԁ(Ⱥ,ӿ.ԁ,out Ӽ)?1:ӿ.ԁ(Ӽ)?3:2;}
ӽ|=ұ[ͳ]>1;if(ұ[ͳ]==3)Ҳ.Ɨ(Δ);}if(Ҳ.Count==0){string Ԃ;var Ԅ=ԃ(ё);if(Ԅ<Ӌ||ӽ||ӑ.ԅ(Ⱥ,out Ԃ))ү[Ԅ].Ɨ(Ⱥ);else ҫ.Ɨ(Ⱥ);return;}
double Ԇ;for(;;){double ԇ=Ȼ,Ԉ=0;foreach(var Δ in Ҳ){ԇ+=Ҵ[Δ]+Ҷ[Δ];Ԉ+=ҵ[Δ];}Ԇ=ԇ/Ԉ;var Ӭ=-1;var ԉ=Ҹ;for(var Α=0;Α<Ҳ.Count&&Ҳ.
Count>1;Α++){var Δ=Ҳ[Α];var ӻ=Ԇ*ҵ[Δ]-Ҵ[Δ]-Ҷ[Δ];if(ӻ<ԉ){ԉ=ӻ;Ӭ=Α;}}if(Ӭ<0)break;Ҳ.RemoveAt(Ӭ);}double Ԋ=0,ԋ=0;for(var Α=0;Α<Ҳ.
Count;Α++){var Δ=Ҳ[Α];Ԋ+=Ԇ*ҵ[Δ]-Ҵ[Δ]-Ҷ[Δ];var Ԍ=Α==Ҳ.Count-1?Ȼ:Math.Min(Ȼ,Math.Round(Ԋ));if(Ԍ<=ԋ)continue;Ҫ.Ɨ(new Ŋ{ɹ=ɶ.ɷ,ɺ=ё
[Δ].ɼ,ɽ=Ӽ,ɾ=Ԍ-ԋ,ɿ=Ⱥ});Ҵ[Δ]+=Ԍ-ԋ;ԋ=Ԍ;}}void ӣ(string Ⱥ,double Ȼ,ă ӑ,List<Ӓ>ё,bool ӛ,long ӓ){string Ӽ;if(!ӑ.ԅ(Ⱥ,out Ӽ)){
foreach(var ɻ in ё)if(ɻ.ɼ.о!=ӓ&&ӑ.Ԁ(Ⱥ,ɻ.ɼ.ԁ,out Ӽ))break;}if(Ӽ==null){ҫ.Ɨ(Ⱥ);return;}if(ʉ!=0){foreach(var ɻ in ё){var ӗ=ɻ.ɼ;if(
ӗ.о!=ʉ||ӗ.о==ӓ)continue;if(ӗ==Ҽ&&ҽ&&ӗ.ԁ(Ӽ)){Ҫ.Ɨ(new Ŋ{ɹ=ɶ.ҥ,ɺ=ӗ,ɿ=Ⱥ});Ҽ=null;}else if(!ӗ.Б||!ӗ.Ь||!(ӗ.п&&ӗ.Х==0||Ә(ӗ)&&ҽ)
||!ӗ.ԁ(Ӽ))return;Ҫ.Ɨ(new Ŋ{ɹ=ɶ.Ҧ,ɺ=ӗ,ɽ=Ӽ,ɾ=Ȼ,ɿ=Ⱥ});return;}return;}if(ӛ)return;var ԍ=-1;for(var Δ=0;Δ<ё.Count&&ҽ;Δ++){var
ɻ=ё[Δ];var ӗ=ɻ.ɼ;if(!Ә(ӗ)||!ӗ.Ь||ӗ.Б||ӗ.о==ӓ||ԍ>=0&&ɻ.Ӻ>=ё[ԍ].Ӻ||!ӗ.ԁ(Ӽ))continue;ԍ=Δ;}if(ԍ>=0){var Ԏ=ё[ԍ];ʉ=Ԏ.ɼ.о;if(!Ԏ.
ә||Ԏ.ɼ.с){Ҫ.Ɨ(new Ŋ{ɹ=ɶ.ҩ,ɺ=Ԏ.ɼ,ɿ=Ⱥ});return;}Ҫ.Ɨ(new Ŋ{ɹ=ɶ.ҥ,ɺ=Ԏ.ɼ,ɿ=Ⱥ});Ҫ.Ɨ(new Ŋ{ɹ=ɶ.Ҧ,ɺ=Ԏ.ɼ,ɽ=Ӽ,ɾ=Ȼ,ɿ=Ⱥ});return;}for
(var Δ=0;Δ<ё.Count;Δ++){var ɻ=ё[Δ];var ӗ=ɻ.ɼ;if(!ɻ.ә||!ӗ.п||ӗ.Х>0||!ӗ.Ь||ӗ.Б||ӗ.о==ӓ||Ҵ[Δ]>0||ԍ>=0&&ɻ.Ӻ<=ё[ԍ].Ӻ||!ӗ.ԁ(Ӽ))
continue;ԍ=Δ;}if(ԍ<0){ү[ӌ+ԃ(ё)].Ɨ(Ⱥ);return;}var ԏ=ё[ԍ].ɼ;Ҫ.Ɨ(new Ŋ{ɹ=ɶ.ҥ,ɺ=ԏ,ɿ=Ⱥ});Ҫ.Ɨ(new Ŋ{ɹ=ɶ.Ҧ,ɺ=ԏ,ɽ=Ӽ,ɾ=Ȼ,ɿ=Ⱥ});ʉ=ԏ.о;}int
ԃ(List<Ӓ>ё){var Ԅ=ӈ;foreach(var ɻ in ё){var ӗ=ɻ.ɼ;if(!ӗ.п)continue;if(!ӗ.Ь){if(Ԅ<Ӊ)Ԅ=Ӊ;}else if(ӗ.Б||ӗ.о==ʉ)Ԅ=ӊ;else
return Ӌ;}return Ԅ;}}class Ď:Ɋ{List<Ŋ>Ҫ=new List<Ŋ>();Č Ԑ;int ԑ;public bool Đ;public void Ȗ(Č Ԓ,List<Ŋ>ԓ){Ԑ=Ԓ;Ҫ.ȡ();Ҫ.AddRange
(ԓ);ԑ=0;}public bool ɏ=>ԑ>=Ҫ.Count;public Ƣ Ǽ(){if(ɏ)return Ƣ.Ѵ;var ю=Ҫ[ԑ];ԑ++;if(ю.ɹ==ɶ.ɷ||ю.ɹ==ɶ.Ҧ)Ԑ.ӧ(ю.ɺ,ю.ɿ,ю.ɽ,ю.ɾ,
Đ);else if(ю.ɹ==ɶ.ɸ)Ԑ.Ӫ(ю.ɺ,ю.ɽ,ю.ɺ.ɸ(ю.ɽ,ю.ɾ,Đ),Đ);else if(ю.ɹ==ɶ.Ҩ)ю.ɺ.Ҩ(Đ);else if(ю.ɹ==ɶ.ҩ)ю.ɺ.у(false,Đ);else ю.ɺ.Ԕ(
ю.ɹ==ɶ.ҥ,Đ);return Đ?Ƣ.ѹ:Ƣ.Ȇ;}}enum Ƣ{ƣ,ƥ,Ȍ,Ȇ,Ȉ,ȉ,ѹ,ƨ,Ѵ}interface Ɋ{Ƣ Ǽ();bool ɏ{get;}}class Ř{List<Ɋ>ԕ=new List<Ɋ>();Ɋ ɘ
;public Ɋ Ƙ=>ɘ;public Ɋ Ǿ;public bool Ǵ=>ɘ!=null||ԕ.Count>0;public void ȗ(Ɋ ǡ){if(ǡ!=null)ԕ.Ɨ(ǡ);}public void Έ(){ɘ=null;
ԕ.ȡ();Ǿ=null;}public Ƣ Ǽ(){Ǿ=null;if(ɘ==null){if(ԕ.Count==0)return Ƣ.Ѵ;ɘ=ԕ[0];ԕ.RemoveAt(0);if(ɘ.ɏ){Ԗ();return Ƣ.Ѵ;}}var
Ƿ=ɘ.Ǽ();if(Ƿ==Ƣ.Ѵ||ɘ.ɏ)Ԗ();return Ƿ;}void Ԗ(){Ǿ=ɘ;ɘ=null;}}enum ʎ{ɽ,ʙ}struct Ԙ{public ʎ ɹ;public string ʌ,ԗ;}class Ĕ{Ԙ ԙ,
Ԛ;public bool ʍ=>ԙ.ʌ!=null;public Ԙ ɧ=>ԙ;public bool ʊ=>Ԛ.ʌ!=null;public Ԙ ʋ=>Ԛ;public void ɮ(List<string>ԛ,List<string>Ԝ
){if(ԙ.ʌ!=null&&!ԝ(ԙ.ɹ==ʎ.ɽ?ԛ:Ԝ,ԙ.ʌ))ԙ=default(Ԙ);if(Ԛ.ʌ!=null&&!ԝ(ԛ,Ԛ.ʌ))Ԛ=default(Ԙ);if(ԙ.ʌ!=null)return;var Ⱥ=Ԛ.ʌ==
null?Ԟ(ԛ,null):null;if(Ⱥ!=null)ԙ=new Ԙ{ɹ=ʎ.ɽ,ʌ=Ⱥ,ԗ=Ⱥ};else{Ⱥ=Ԟ(Ԝ,null);if(Ⱥ!=null)ԙ=new Ԙ{ɹ=ʎ.ʙ,ʌ=Ⱥ,ԗ=Ⱥ};}}public void ʒ(){
if(ԙ.ɹ!=ʎ.ɽ||ԙ.ʌ==null)return;Ԛ=ԙ;ԙ=default(Ԙ);}public void ʗ(ʎ Ў,string Ⱥ){if(ԙ.ɹ==Ў&&ԙ.ʌ==Ⱥ)ԙ=default(Ԙ);if(Ԛ.ɹ==Ў&&Ԛ.ʌ
==Ⱥ)Ԛ=default(Ԙ);}public void Ƹ(){ԙ=default(Ԙ);Ԛ=default(Ԙ);}public bool ԟ(string Ⱥ)=>(ԙ.ɹ==ʎ.ɽ&&ԙ.ʌ==Ⱥ)||(Ԛ.ɹ==ʎ.ɽ&&Ԛ.ʌ==
Ⱥ);static bool ԝ(List<string>Ԡ,string Ⱥ){if(Ԡ==null)return false;foreach(var ԡ in Ԡ)if(ԡ==Ⱥ)return true;return false;}
static string Ԟ(List<string>Ԡ,string Ԣ){string ǜ=null;if(Ԡ==null)return null;foreach(var Ⱥ in Ԡ)if(Ⱥ!=Ԣ&&(ǜ==null||string.
CompareOrdinal(Ⱥ,ǜ)<0))ǜ=Ⱥ;return ǜ;}}enum ʏ{ʐ,ԣ,Ή,Ԥ,ʑ}enum ʓ{A,ԥ,ʑ}class Ė{Dictionary<string,double>Ԧ=new Dictionary<string,double>()
,ԧ=new Dictionary<string,double>();List<Ӏ>ԕ=new List<Ӏ>();List<string>Ա=new List<string>();long Բ,Գ;string Դ,Ե;public ʏ ɢ
;public string ɿ;public long ɡ=>Գ!=0?Գ:Բ;public string ɽ;public bool Ǯ=>ɢ==ʏ.Ԥ||ɢ==ʏ.ʑ;public string Զ=>ɢ==ʏ.ʑ?"learn "+ɿ
+(Ե==null?": no Main assembler":Բ!=0?": watching "+Դ+" on "+Ե:": batch some on "+Ե):ɢ==ʏ.Ή||ɢ==ʏ.Ԥ?"learn "+ɿ+": probing"
:ɢ==ʏ.ԣ?"learn "+ɿ+": preparing":null;public void ȋ(string ȴ,List<Ӓ>ё,List<Ŋ>Ҫ){if(ɿ!=ȴ||ɢ==ʏ.ʐ)Ȣ(ȴ);if(ɢ!=ʏ.ԣ)return;if(
Գ==0){foreach(var Է in ё){var У=Է.ɼ;if(Ը(У))Ե=У.ȩ;if(!Է.ә||!Ը(У)||!У.Թ||У.Б||Ժ(Ҫ,У.о))continue;var ԡ=Ի(ȴ,У);if(ԡ==null)
continue;Գ=У.о;ɽ=ԡ;return;}ɢ=ʏ.ʑ;return;}var Լ=Ө(ё,Գ);if(Լ.ɼ==null||!Լ.ә||!Ը(Լ.ɼ)||!Լ.ɼ.Թ||Լ.ɼ.Б||Ժ(Ҫ,Գ)){Գ=0;ɽ=null;return;}Լ.ɼ
.Խ(Ԧ);Ҫ.Ɨ(new Ŋ{ɹ=ɶ.ɷ,ɺ=Լ.ɼ,ɽ=ɽ,ɾ=1.0,ɿ=ȴ});ɢ=ʏ.Ή;}public void ǿ(){if(ɢ==ʏ.Ή)ɢ=ʏ.Ԥ;}public ʓ ǆ(List<ì>ё,ă ӑ){if(ɢ==ʏ.Ԥ){
var У=Ө(ё,Գ);if(У==null)return ʓ.ʑ;У.Խ(ԧ);string Ծ;var ʲ=Կ(out Ծ);if(Ծ!=null)return ʓ.ʑ;if(ʲ)return ʓ.ԥ;У.ӯ(ԕ);if(Ή(ԕ,ɽ)<=0
)return ʓ.ʑ;return ʓ.A;}if(ɢ!=ʏ.ʑ)return ʓ.A;if(Բ!=0){var У=Ө(ё,Բ);if(У==null||!У.Թ){Հ();return ʓ.A;}У.Խ(ԧ);string Ծ;var
ʲ=Կ(out Ծ);if(ʲ&&Ծ==null){ɽ=Դ;return ʓ.ԥ;}if(!ʲ&&Ծ!=""&&Ծ!=null)ӑ.Ձ(Ծ,Դ);У.ӯ(ԕ);if(Ծ!=null||Ή(ԕ,Դ)<=0)Հ();return ʓ.A;}ì ѓ
=null;foreach(var ю in ё)if(Ը(ю))ѓ=ю;Ե=ѓ?.ȩ;if(ѓ==null||ѓ.Б||!ѓ.Թ)return ʓ.A;ѓ.ӯ(ԕ);string Ղ=null;Ա.ȡ();foreach(var Ȕ in
ԕ)if(ӑ.Ճ(Ȕ.ɽ))Ա.Ɨ(ӑ.Ӱ(Ȕ.ɽ));else if(Ղ==null||Ղ==Ȕ.ɽ)Ղ=Ȕ.ɽ;else return ʓ.A;if(Ղ==null)return ʓ.A;Բ=ѓ.о;Դ=Ղ;ѓ.Խ(Ԧ);return ʓ
.A;}static bool Ը(ì ю)=>ю.п&&ю.Ц==D.B&&ю.Х==0;public bool Н(long ʱ)=>ɡ!=0&&ɡ==ʱ;public void ʔ(){Գ=0;ɽ=null;ɢ=ʏ.ʑ;}public
void Ƹ(){ɿ=ɽ=Ե=null;Գ=0;ɢ=ʏ.ʐ;Ԧ.ȡ();ԧ.ȡ();Հ();}void Ȣ(string ȴ){Ƹ();ɿ=ȴ;ɢ=ʏ.ԣ;}bool Կ(out string Ծ){Ծ=null;var ʲ=false;
foreach(var Τ in ԧ){double Ӧ;Ԧ.ʢ(Τ.Key,out Ӧ);if(Τ.Value<=Ӧ)continue;if(Τ.Key==ɿ)ʲ=true;else if(!Ա.Contains(Τ.Key))Ծ=Ծ==null?Τ.
Key:"";}var Մ=Ԧ;Ԧ=ԧ;ԧ=Մ;return ʲ;}void Հ(){Բ=0;Դ=null;Ԧ.ȡ();Ա.ȡ();}static string Ի(string ȴ,ì У){var Ҟ=ȴ.IndexOf('/');var Յ
=Ҟ>=0?ȴ.ύ(Ҟ+1):ȴ;if(Յ.Ն("Item")){var Շ=Յ.ύ(0,Յ.Length-4);if(У.ԁ(Շ))return Շ;}var Ո=Յ+"Magazine";return У.ԁ(Ո)?Ո:null;}
static bool Ժ(List<Ŋ>Ҫ,long ʱ){foreach(var Չ in Ҫ)if(Չ.ɺ!=null&&Չ.ɺ.о==ʱ)return true;return false;}static double Ή(List<Ӏ>Պ,
string ʕ){var Ȼ=0.0;foreach(var Ջ in Պ)if(Ջ.ɽ==ʕ)Ȼ+=Ջ.ɾ;return Ȼ;}static Ӓ Ө(List<Ӓ>ё,long ʱ){foreach(var У in ё)if(У.ɼ.о==ʱ)
return У;return default(Ӓ);}static ì Ө(List<ì>ё,long ʱ){foreach(var У in ё)if(У.о==ʱ)return У;return null;}}enum ɣ{ʐ,Ռ,Ю,ɤ,ɥ}
class Ě{const double Ս=0.1;Վ Տ=new Վ("","",0.0);List<string>Ү=new List<string>();Վ Ր;bool Ց;double Ւ,Փ,Ք,Օ;int Ֆ;public ɣ ɢ;
public string ɫ,ɩ;public long ʝ;public bool ɧ=>ɢ!=ɣ.ʐ;public bool Ж=>ɢ==ɣ.Ռ;public bool О=>ɢ==ɣ.Ю||ɢ==ɣ.ɤ||ɢ==ɣ.ɥ;public
string Զ=>!ɧ?null:ɢ==ɣ.Ռ?"learn "+ɫ+": draining":ɢ==ɣ.Ю?"learn "+ɫ+": preparing":Ց?"learn "+ɫ+": refinery stopped":ɢ==ɣ.ɤ?
"learn "+ɫ+": feeding":"learn "+ɫ+": measuring";public bool Ȣ(string ʩ,string ՙ,List<Ğ>ա){foreach(var ʨ in ա){if(ʨ.բ||!ʨ.գ(ʩ))
continue;ɫ=ʩ;ɩ=ՙ;ʝ=ʨ.о;ɢ=ɣ.Ռ;ʨ.դ(Տ);return true;}return false;}public void ʧ(Ğ ʨ){if(!ɧ||ʨ.о!=ʝ)return;ʨ.դ(Ր??Տ);}public List<ʮ>
ʣ(bool ե,double զ,double ʡ,Dictionary<string,double>ʯ,double է,double ը,double Ӕ){if(ɢ==ɣ.Ռ){if(զ<=0.0&&ʯ.Count==0)ɢ=ɣ.Ю;
return null;}if(ɢ==ɣ.Ю){Ր=new Վ(ɫ,ɩ,է);ɢ=ɣ.ɤ;return null;}if(ɢ==ɣ.ɤ&&Ր.թ>=է)ɢ=ɣ.ɥ;var ժ=Ր.թ-ʡ;ի(ե,ժ,ʯ,Ӕ);if(ɢ!=ɣ.ɥ)return null
;if(ժ<ը||ʯ.Count==0)return null;var ʦ=new List<ʮ>();Ү.ȡ();foreach(var Ⱥ in ʯ.Keys)Ү.Ɨ(Ⱥ);Ү.ϛ();foreach(var Ⱥ in Ү)if(ʯ[Ⱥ]
>0.0)ʦ.Ɨ(new ʮ{ʠ=Ⱥ,լ=ʯ[Ⱥ]/ժ});return ʦ.Count>0?ʦ:null;}void ի(bool ե,double ժ,Dictionary<string,double>ʯ,double Ӕ){var խ=
0.0;foreach(var Ȼ in ʯ.Values)խ+=Ȼ;if(Ք>0.0){var ծ=ժ-Ւ;var կ=Ӕ-Ք;var հ=ծ<-Ս||խ<Փ-Ս||ծ>Ս&&!ե&&Ց;if(ծ>Ս&&կ>0.0){var ձ=ծ/կ;if(
Ֆ++>1&&ձ>Օ*3.0)հ=true;if(ձ>Օ)Օ=ձ;}if(հ){ɢ=ɣ.ʐ;return;}}Ց=!ե;Ւ=ժ;Փ=խ;Ք=Ӕ;}public void Ƹ(){ɢ=ɣ.ʐ;ɫ=null;ɩ=null;ʝ=0;Ր=null;Ց
=false;Ք=0.0;Օ=0.0;Ֆ=0;}}class â{List<IMyCubeGrid>ղ=new List<IMyCubeGrid>(),ճ=new List<IMyCubeGrid>(),մ=new List<
IMyCubeGrid>();long յ;bool ն,µ;public bool z,ª;public List<IMyCubeGrid>ˠ=new List<IMyCubeGrid>();public int ɕ=>ղ.Count;public void
Ȅ(List<IMyShipConnector>շ,IMyCubeGrid ո,long չ,bool պ,bool ջ,bool ռ,bool ս){ղ.ȡ();ճ.ȡ();մ.ȡ();յ=չ;ն=պ;z=ջ;ª=ռ;µ=ս;ղ.Ɨ(ո);
foreach(var Α in շ){var Ծ=Α.OtherConnector;if(Α.Status!=MyShipConnectorStatus.Connected||Ծ==null||վ.տ(Α.CustomName).ր||վ.տ(Ծ.
CustomName).ր)continue;ճ.Ɨ(Α.CubeGrid);մ.Ɨ(Ծ.CubeGrid);}var ց=true;while(ց){ց=false;for(var Δ=0;Δ<ճ.Count;Δ++){var ւ=ͷ(ճ[Δ])>=0;if
(ւ==ͷ(մ[Δ])>=0)continue;ղ.Ɨ(ւ?մ[Δ]:ճ[Δ]);ց=true;}}for(var Δ=ˠ.Count-1;Δ>=0;Δ--)if(ͷ(ˠ[Δ])<1)ˠ.RemoveAt(Δ);}public int ȝ()
{ˠ.ȡ();for(var Δ=1;Δ<ղ.Count;Δ++)if(!ղ[Δ].IsStatic)ˠ.Ɨ(ղ[Δ]);return ˠ.Count;}public bool ք(int ǝ){if(µ||ղ[ǝ].IsStatic)
return false;foreach(var փ in ˠ)if(փ.IsSameConstructAs(ղ[ǝ]))return false;return true;}public int ͷ(IMyCubeGrid Ͱ){for(var Δ=0
;Δ<ղ.Count;Δ++)if(Ͱ.IsSameConstructAs(ղ[Δ]))return Δ;return-1;}public bool օ(IMyTerminalBlock ʳ)=>ʳ.OwnerId==0||ʳ.OwnerId
==յ||ն&&ʳ.GetUserRelationToOwner(յ)==MyRelationsBetweenPlayerAndBlock.FactionShare;}class Ń{const double ֆ=2.0,և=10.0;
class ג{public long ͱ;public string ϐ;public double א;public bool ב;}Dictionary<long,ג>ד=new Dictionary<long,ג>();List<long>ה
=new List<long>();double ו=-ֆ;public bool ǐ;public static long ͱ(int ז,bool ח,bool ט,bool י=false)=>ז*4L+(ח?2:0)+(ט?1:0)-
(י?1L<<40:0);public static bool ͻ(long Ͳ,long ך,long כ,long ל)=>Ͳ>כ||Ͳ==כ&&ך<ל;public bool ͺ(long ך,long Ͳ,string ם,
double Ƽ,bool מ){ג Ӿ;var ן=!ד.ʢ(ך,out Ӿ)||Ƽ-Ӿ.א>և;if(Ӿ==null)ד[ך]=Ӿ=new ג();Ӿ.ͱ=Ͳ;Ӿ.ϐ=ם;Ӿ.א=Ƽ;Ӿ.ב=מ;return ן;}public string ͽ(
long נ,long ס,double Ƽ){ה.ȡ();string ņ=null;ǐ=false;var ע=ס;var ף=נ;foreach(var Τ in ד){var Ӿ=Τ.Value;if(Ƽ-Ӿ.א>և){ה.Ɨ(Τ.Key)
;continue;}if(!ͻ(Ӿ.ͱ,Τ.Key,ע,ף))continue;ņ=Ӿ.ϐ;ǐ=Ӿ.ב;ע=Ӿ.ͱ;ף=Τ.Key;}foreach(var ך in ה)ד.Remove(ך);return ņ;}public bool
ͼ(double Ƽ){if(Ƽ-ו<ֆ)return false;ו=Ƽ;return true;}}class г:æ,Ŏ{static string[]פ=new string[0];IMyInventory ˉ,ץ;List<
MyInventoryItem>צ;Ź ҟ;З Е;ê Ȭ;MyInventoryItem ק;Ŏ ר;MyFixedPoint?ש;bool ת;public г(IMyInventory ʴ,List<MyInventoryItem>װ,З ױ,ê ײ,Ź ź){ˉ
=ʴ;צ=װ;Е=ױ;Ȭ=ײ;ҟ=ź;}public void д(IMyInventory ʴ,З ױ,ê ײ){ˉ=ʴ;Е=ױ;Ȭ=ײ;}public void Ҋ(){צ.ȡ();ˉ.GetItems(צ);}public int ɕ
=>צ.Count;public string ء(int ؠ)=>ȵ.ʆ(Ҍ(ؠ),ҟ);public string Ҍ(int ؠ)=>Ȳ.ȳ(צ[ؠ].Type);public double آ(int ؠ)=>(double)צ[ؠ].
Amount;public bool ا(int ؠ){if(Е==З.И)return false;if(Е==З.Ɵ||Е==З.С)return true;var ʄ=צ[ؠ].Type;if(Е==З.К){if(Ȭ==null)return
true;var Ⱥ=Ȳ.ȳ(ʄ);Φ Χ;if(!Ȭ.أ(Ⱥ,out Χ))return true;return Ȭ.ؤ(Ⱥ)>0.0;}var إ=(double)(float)ˉ.MaxVolume-(double)(float)ˉ.
CurrentVolume;return Ќ.ئ(إ,ʄ.GetItemInfo().Volume,ˉ.CanItemsBeAdded(1,ʄ));}public bool ب=>Е==З.С;public bool ت(Ŏ ة)=>ة.Ȱ==ˉ;public
bool Ҏ(int ؠ,Ŏ ʇ){Φ Χ;if(!(ʇ is ж||ʇ is ˊ)&&Ȭ!=null&&Ȭ.أ(Ҍ(ؠ),out Χ)&&Χ.ά==έ.ث)return false;return ʇ.ʈ(צ[ؠ].Type);}public
void ҏ(int ؠ,Ŏ ʇ){ק=צ[ؠ];ץ=ʇ.Ȱ;ר=ʇ;var Ȼ=ʇ.ج(ק);ש=ʇ is ˊ?Ȼ:ح(ק,Ȼ);var ʨ=ʇ as Я;ת=ʨ!=null&&ʨ.բ;}MyFixedPoint?ح(
MyInventoryItem ȴ,MyFixedPoint?خ){if(Е!=З.К||Ȭ==null)return خ;var Ⱥ=Ȳ.ȳ(ȴ.Type);Φ Χ;if(!Ȭ.أ(Ⱥ,out Χ))return خ;var Ӥ=Ќ.د(Ȭ.ؤ(Ⱥ),(double)
ȴ.Amount,ȴ.Type.GetItemInfo().UsesFractions);if(خ.HasValue){var ذ=(double)خ.Value;if(ذ<Ӥ)Ӥ=ذ;}Ȭ.ر(Ⱥ,Ӥ);return Ќ.ɾ(Ӥ,ȴ);}
public ѵ Ȫ(bool Ǳ){if(ץ==null)return ѵ.ز;var Ѷ=ת?س(Ǳ):!Ǳ&&ˉ.TransferItemTo(ץ,ק,ש);var ǌ=Ѷ?ѵ.Ȇ:ش();var Ȼ=ש.HasValue?(double)ש.
Value:(double)ק.Amount;ר.ص(Ȼ,Ѷ);ר=null;return ǌ;}ѵ ش(){צ.ȡ();ˉ.GetItems(צ);foreach(var ȴ in צ)if(ȴ.ItemId==ק.ItemId)return ר.
ʈ(ק.Type)?ѵ.ض:ѵ.ط;return ѵ.ز;}bool س(bool Ǳ){צ.ȡ();ˉ.GetItems(צ);for(var Δ=0;Δ<צ.Count;Δ++)if(צ[Δ].ItemId==ק.ItemId)
return!Ǳ&&ˉ.TransferItemTo(ץ,Δ,0,false,ש);return false;}public IMyInventory Ȱ=>ˉ;public bool ʈ(MyItemType ʄ)=>ˉ.
CanItemsBeAdded(1,ʄ);public MyFixedPoint?ج(MyInventoryItem ȴ)=>null;public void ص(double Ȼ,bool Ѷ){}public IEnumerable<string>ȧ=>פ;
public bool Ȩ=>false;public int h=>0;public bool ظ=>false;public string ȩ=>"";}static class Ȳ{static Dictionary<MyItemType,
string>Ԡ=new Dictionary<MyItemType,string>();public static string ȳ(MyItemType ʄ){string Ⱥ;if(!Ԡ.ʢ(ʄ,out Ⱥ))Ԡ[ʄ]=Ⱥ=ȵ.ʌ(ʄ.
TypeId,ʄ.SubtypeId);return Ⱥ;}public static MyItemType ʃ(string Ⱥ){var Ҟ=Ⱥ.IndexOf('/');return new MyItemType(
"MyObjectBuilder_"+Ⱥ.ύ(0,Ҟ),Ⱥ.ύ(Ҟ+1));}}struct ع{public string χ,ʌ,ψ;}class Ž{Dictionary<string,List<string>>غ=new Dictionary<string,List<
string>>();HashSet<string>ػ=new HashSet<string>();Dictionary<string,Dictionary<string,double>>ؼ=new Dictionary<string,
Dictionary<string,double>>();HashSet<string>ؽ=new HashSet<string>();List<List<string>>ؾ=new List<List<string>>();List<Dictionary<
string,double>>ؿ=new List<Dictionary<string,double>>();List<string>Ԡ=new List<string>(),ـ=new List<string>(),ف=new List<string
>();public List<KeyValuePair<string,string>>Ɇ=new List<KeyValuePair<string,string>>();public List<string>ɇ=new List<
string>(),Ɂ=new List<string>();public List<ع>Ɉ=new List<ع>();public bool Ʉ=>Ɇ.Count+ɇ.Count+Ɉ.Count>0;public void Ȣ(){foreach(
var ԓ in غ.Values){ԓ.ȡ();ؾ.Ɨ(ԓ);}غ.ȡ();ػ.ȡ();foreach(var ق in ؼ.Values){ق.ȡ();ؿ.Ɨ(ق);}ؼ.ȡ();ؽ.ȡ();}public void ȱ(string Ȥ,
string Ⱥ,string Қ){if(Ȥ==Қ)ػ.Ɨ(Ⱥ);List<string>ك;if(!غ.ʢ(Ⱥ,out ك)){ك=ل(ؾ)??new List<string>();غ[Ⱥ]=ك;}if(!ك.Contains(Ȥ))ك.Ɨ(Ȥ);
}public void ȼ(string Ȭ,string Ⱥ,double Ȼ,bool م=false){if(!م)ؽ.Ɨ(Ȭ);Dictionary<string,double>ق;if(!ؼ.ʢ(Ȭ,out ق)){ق=ل(ؿ)
??new Dictionary<string,double>();ؼ[Ȭ]=ق;}double ن;ق[Ⱥ]=(ق.ʢ(Ⱥ,out ن)?ن:0.0)+Ȼ;}public void ȿ(Ź ɘ,Dictionary<string,ê>ه){Ɇ
.ȡ();ɇ.ȡ();Ɉ.ȡ();ف.ȡ();Ɂ.ȡ();string و;ى(غ.Keys,Ԡ);foreach(var Ⱥ in Ԡ){var ك=غ[Ⱥ];if(ك.Count>1){ف.Ɨ("conflict "+Ⱥ+": "+
string.Join(", ",ك));continue;}if(ػ.Contains(Ⱥ)||ɘ.Ҡ(Ⱥ,out و)&&و==ك[0])continue;Ɇ.Ɨ(new KeyValuePair<string,string>(Ⱥ,ك[0]));Ɂ
.Ɨ("learn "+Ⱥ+" -> "+ك[0]);}ى(ػ,Ԡ);foreach(var Ⱥ in Ԡ){if(غ[Ⱥ].Count>1||!ɘ.Ҡ(Ⱥ,out و))continue;ɇ.Ɨ(Ⱥ);Ɂ.Ɨ("learn "+Ⱥ+
" -> built-in");}ى(ؼ.Keys,ـ);foreach(var Ȭ in ـ){var Ρ=Ȭ.Length==0?"Reserve":"Reserve:"+Ȭ;ê Ԃ;ه.ʢ(Ȭ,out Ԃ);if(!ؽ.Contains(Ȭ)&&(Ԃ==null
||!Ԃ.Ƚ)){Ɉ.Ɨ(new ع{χ=Ρ,ʌ=ê.Υ,ψ="true"});Ɂ.Ɨ("learn "+Ρ+" "+ê.Υ+"=true");}ى(ؼ[Ȭ].Keys,Ԡ);foreach(var Ⱥ in Ԡ){var Ȼ=ؼ[Ȭ][Ⱥ];
var Χ=new Φ{ά=έ.ي,ː=-1};if(Ԃ!=null&&!Ԃ.أ(Ⱥ,out Χ))Χ=new Φ{ά=έ.ي,ː=-1};var ҡ=Χ.ٮ(Ȼ);if(ҡ==null||ҡ==Χ.ٮ(Χ.ː)||Χ.ά==έ.ث&&Ȼ>Χ.ː
||Χ.ά==έ.ή&&Ȼ<Χ.ː)continue;Ɉ.Ɨ(new ع{χ=Ρ,ʌ=Ⱥ,ψ=ҡ});Ɂ.Ɨ("learn "+Ρ+" "+Ⱥ+"="+ҡ);}}Ɂ.AddRange(ف);if(Ɂ.Count==0)Ɂ.Ɨ(
"learning - nothing to save yet");}public void Ƀ(Ź ҟ){foreach(var Τ in Ɇ)ҟ.α(Τ.Key,Τ.Value);foreach(var Ⱥ in ɇ)ҟ.ң(Ⱥ);}static ѐ ل<ѐ>(List<ѐ>ٯ)where ѐ:
class{if(ٯ.Count==0)return null;var Մ=ٯ[ٯ.Count-1];ٯ.RemoveAt(ٯ.Count-1);return Մ;}static void ى(IEnumerable<string>ٱ,List<
string>ɑ){ɑ.ȡ();ɑ.AddRange(ٱ);ɑ.ϛ();}}class Ĉ{class ٹ{public double ٲ,ٳ,Ӣ,Ӟ,м,ٴ,ٵ,ٶ;public bool ٷ,ٸ;public void Ƹ(){ٲ=ٳ=Ӣ=Ӟ=м=
ٴ=ٵ=ٶ=0;ٷ=ٸ=false;}}Dictionary<string,ٹ>ʵ=new Dictionary<string,ٹ>();Stack<ٹ>ٯ=new Stack<ٹ>();public void Ȣ(){foreach(var
Ȕ in ʵ.Values)ٯ.Push(Ȕ);ʵ.ȡ();}public void ٻ(string Ⱥ,double Ȼ)=>ٺ(Ⱥ).ٲ+=Ȼ;public void ټ(string Ⱥ,double Ȼ)=>ٺ(Ⱥ).ٳ+=Ȼ;
public void ٽ(string Ⱥ,double Ȼ)=>ٺ(Ⱥ).Ӣ+=Ȼ;public void پ(string Ⱥ,double Ȼ)=>ٺ(Ⱥ).Ӟ+=Ȼ;public void ٿ(string Ⱥ,double Ȼ)=>ٺ(Ⱥ)
.м+=Ȼ;public void ځ(ê Ȭ){foreach(var Τ in Ȭ.ڀ){var Ȕ=ٺ(Τ.Key);var Χ=Τ.Value;if(Χ.ά==έ.Ɵ){Ȕ.ٸ=true;continue;}Ȕ.ٶ+=Χ.ː;if(Χ
.ά!=έ.ή)Ȕ.ٴ+=Χ.ː;if(!Χ.Ϊ)continue;if(Χ.ά!=έ.ή)Ȕ.ٵ+=Χ.ː;if(Χ.ά!=έ.ث)Ȕ.ٷ=true;}}public double Ӝ(string Ⱥ){ٹ Ȕ;if(!ʵ.ʢ(Ⱥ,out
Ȕ)||ڂ(Ⱥ,"Ingot")||ڂ(Ⱥ,"Ore"))return 0;return ڃ(Ȕ);}public double ɨ(string Ⱥ){ٹ Ȕ;if(!ʵ.ʢ(Ⱥ,out Ȕ)||!ڂ(Ⱥ,"Ingot"))return 0
;return ڃ(Ȕ);}public double Ӡ(string Ⱥ){ٹ Ȕ;if(!ʵ.ʢ(Ⱥ,out Ȕ))return 0;var ɻ=ڄ(Ȕ,Ⱥ)-Ȕ.Ӟ;return ɻ>0?ɻ:0;}public double Ӳ(
string Ⱥ,bool څ){ٹ Ȕ;if(!ʵ.ʢ(Ⱥ,out Ȕ))return 0;var ڇ=څ?ڄ(Ȕ,Ⱥ):چ(Ȕ);return(څ?Ȕ.Ӟ:Ȕ.Ӣ)-(ڇ>0?ڇ:0);}public double ڈ(string Ⱥ){ٹ Ȕ;
if(!ʵ.ʢ(Ⱥ,out Ȕ))return 0;var ю=Ȕ.ٲ-Ȕ.м-Ȕ.ٶ;return ю>0?ю:0;}public double ٲ(string Ⱥ){ٹ Ȕ;return ʵ.ʢ(Ⱥ,out Ȕ)?Ȕ.ٲ:0;}
public double ٳ(string Ⱥ){ٹ Ȕ;return ʵ.ʢ(Ⱥ,out Ȕ)?Ȕ.ٳ:0;}public double Ӣ(string Ⱥ){ٹ Ȕ;return ʵ.ʢ(Ⱥ,out Ȕ)?Ȕ.Ӣ:0;}public
double Ӟ(string Ⱥ){ٹ Ȕ;return ʵ.ʢ(Ⱥ,out Ȕ)?Ȕ.Ӟ:0;}public void Ϛ(List<string>ɑ){ɑ.ȡ();foreach(var Ⱥ in ʵ.Keys)ɑ.Ɨ(Ⱥ);}ٹ ٺ(
string Ⱥ){ٹ Ȕ;if(ʵ.ʢ(Ⱥ,out Ȕ))return Ȕ;Ȕ=ٯ.Count>0?ٯ.Pop():new ٹ();Ȕ.Ƹ();ʵ[Ⱥ]=Ȕ;return Ȕ;}static double ڃ(ٹ Ȕ){var Ѿ=چ(Ȕ)-Ȕ.Ӣ;
return Ѿ>0?Ѿ:0;}static double چ(ٹ Ȕ)=>Math.Min(Ȕ.ٴ-(Ȕ.ٲ-Ȕ.м),Ȕ.ٵ);static double ڄ(ٹ Ȕ,string Ⱥ)=>!Ȕ.ٷ||Ȕ.ٸ||ڂ(Ⱥ,"Ingot")||ڂ(Ⱥ,
"Ore")?0:Ȕ.ٲ-Ȕ.ٶ-Ȕ.м;static bool ڂ(string Ⱥ,string ʄ)=>Ⱥ.Length>ʄ.Length&&Ⱥ[ʄ.Length]=='/'&&Ⱥ.Ϋ(ʄ);}enum è{Т,н,м,л}struct Ӏ{
public string ɽ;public double ɾ;}interface ì:ф{string Ӹ{get;}double Ӻ{get;}bool Թ{get;}bool Б{get;}void ӯ(List<Ӏ>ɑ);void Խ(
Dictionary<string,double>ɑ);bool ԁ(string ʕ);void ӧ(string ʕ,double Ȼ,int ǝ,bool Ǳ);double ɸ(string ʕ,double Ȼ,bool Ǳ);void Ԕ(bool
т,bool Ǳ);void Ҩ(bool Ǳ);}struct Ӓ{public ì ɼ;public bool ә;public double ӵ,Ӻ;}class Ċ:Ɋ{Ĉ Ӑ;ă ӑ;Dictionary<string,ê>ـ;
readonly int ѡ;public Func<bool>Ɲ=()=>false;List<Ӏ>Ӂ=new List<Ӏ>();public List<Ӓ>ɠ=new List<Ӓ>();List<æ>Ѡ;List<è>ډ;List<ê>ë;List
<ì>ё;int ڊ,ڋ,ڌ;bool Ɍ=true;public Ċ(Ĉ Ӑ,ă ӑ,Dictionary<string,ê>ـ,int ѳ){this.Ӑ=Ӑ;this.ӑ=ӑ;this.ـ=ـ;ѡ=ѳ>0?ѳ:int.MaxValue;
}public void Ȗ(List<æ>ç,List<è>ڍ,List<ê>ڎ,List<ì>í){Ѡ=ç;ډ=ڍ;ë=ڎ;ё=í;ڊ=0;ڋ=0;ڌ=0;ɠ.ȡ();Ɍ=false;Ӑ.Ȣ();foreach(var Ȭ in ـ.
Values)Ȭ.ȭ();}public bool ɏ=>Ɍ;public Ƣ Ǽ(){if(Ɍ)return Ƣ.Ѵ;var Ҁ=0;while(ڊ<Ѡ.Count){var ҁ=Ѡ[ڊ];if(ҁ==null){ڏ();continue;}ҁ.Ҋ(
);var Ў=ډ[ڊ];var Ȭ=ë[ڊ];var Ȟ=ҁ.ɕ;while(ڋ<Ȟ){if(Ҁ>=ѡ||Ɲ())return Ƣ.ѹ;Ⱦ(ҁ,ڋ,Ў);if(Ȭ!=null)Ȭ.Ⱦ(ҁ.Ҍ(ڋ),ҁ.آ(ڋ));ڋ++;Ҁ++;}ڏ();
Ҁ++;if(Ҁ>=ѡ||Ɲ())return Ƣ.ѹ;}while(ڌ<ё.Count){if(Ҁ>=ѡ||Ɲ())return Ƣ.ѹ;ڐ(ё[ڌ]);ڌ++;Ҁ++;}foreach(var Ȭ in ـ.Values){Ӑ.ځ(Ȭ);
Ȭ.ɀ();}Ɍ=true;return Ƣ.Ѵ;}void ڏ(){ڊ++;ڋ=0;}void Ⱦ(æ ҁ,int ؠ,è Ў){var Ⱥ=ҁ.Ҍ(ؠ);var Ȼ=ҁ.آ(ؠ);Ӑ.ٻ(Ⱥ,Ȼ);if(Ў==è.н)Ӑ.ټ(Ⱥ,Ȼ);
if(Ў<è.м)return;Ӑ.ٿ(Ⱥ,Ȼ);if(Ў!=è.л)return;List<ʮ>ʯ;if(!ӑ.ʰ(Ⱥ,out ʯ))return;foreach(var ڑ in ʯ)Ӑ.ٽ(ڑ.ʠ,Ȼ*ڑ.լ);}void ڐ(ì У){
У.ӯ(Ӂ);var ڒ=У.Б;var ړ=0.0;foreach(var Ջ in Ӂ){ړ+=Ջ.ɾ;var Ⱥ=ӑ.Ӱ(Ջ.ɽ);if(ڒ)Ӑ.پ(Ⱥ,Ջ.ɾ);else if(У.Ь)Ӑ.ٽ(Ⱥ,Ջ.ɾ);}ɠ.Ɨ(new Ӓ{ɼ=
У,ә=Ӂ.Count==0,ӵ=ړ,Ӻ=У.Ӻ});}}enum Д{ڔ,ڕ,Й,ږ}struct Ŀ{public IMyTerminalBlock ʤ;public Д Д;public IMyInventory ʟ,ʠ;public
string ê;public int Х;public bool н;public D Ц;public bool А=>ê!=null;public bool Ƚ=>Х>0;}enum Ч{A,й,к,а}enum З{Ɵ,ڗ,И,К,С}
static class Ќ{static З ڙ(Д ژ)=>ژ==Д.Й||ژ==Д.ږ?З.ڗ:З.Ɵ;public static З Г(Д ژ,bool ښ)=>ښ?З.Ɵ:ڙ(ژ);public static З П(bool ښ)=>ښ?
З.И:З.Ɵ;public static bool Ь(IMyTerminalBlock ʳ)=>ʳ.IsFunctional&&(ʳ as IMyFunctionalBlock)?.Enabled!=false;public static
bool Б(IMyTerminalBlock ʳ){var У=ʳ as IMyAssembler;return У!=null&&У.Mode==MyAssemblerMode.Disassembly;}public static Д ȳ(
IMyTerminalBlock ʳ){if(ʳ is IMyRefinery||ʳ is IMyAssembler)return Д.ږ;if(ʳ is IMyReactor||ʳ is IMyGasGenerator)return Д.Й;if(ʳ is
IMyShipDrill||ʳ is IMyShipGrinder||ʳ is IMyCollector)return Д.ڕ;return Д.ڔ;}public static Ч Ѝ(IMyTerminalBlock ʳ){if(ʳ is IMyReactor
)return Ч.й;if(ʳ is IMyGasGenerator)return Ч.к;if(ʳ is IMyRefinery)return Ч.а;return Ч.A;}public static string Ш(Ч Ў){if(
Ў==Ч.й)return ƞ.Ҕ;if(Ў==Ч.к||Ў==Ч.а)return ƞ.ғ;return null;}public static void Э(IMyTerminalBlock ʳ){var ڛ=ʳ as
IMyReactor;if(ڛ!=null){if(ڛ.UseConveyorSystem)ڛ.UseConveyorSystem=false;return;}var ڜ=ʳ as IMyGasGenerator;if(ڜ!=null){if(ڜ.
UseConveyorSystem)ڜ.UseConveyorSystem=false;return;}var ʛ=ʳ as IMyRefinery;if(ʛ!=null&&ʛ.UseConveyorSystem)ʛ.UseConveyorSystem=false;}
public static double ڡ(double ڝ,double ڞ,double ڟ,bool ڠ){if(ڝ<=0.0||ڞ<=0.0)return 0.0;var Ӥ=ڝ/ڞ;if(Ӥ>ڟ)Ӥ=ڟ;if(!ڠ)Ӥ=Math.Floor
(Ӥ);return Ӥ<0.0?0.0:Ӥ;}const double Ҹ=0.1;public static double ڨ(List<double>ڢ,List<double>ڣ,double ڤ,double ڥ,double ʇ)
{var Ȟ=ڢ.Count;if(Ȟ==0)return 0.0;double ڦ=0,ڧ=0,Ԇ=0;var ɜ=0;for(;;ɜ++){ڦ+=ڣ[ɜ];ڧ+=ڢ[ɜ]*ڣ[ɜ];Ԇ=(ڤ+ڧ)/ڦ;if(ɜ==Ȟ-1||Ԇ<=ڢ[ɜ+
1])break;}Ԇ=Math.Min(Ԇ,1.0);while(ɜ>0&&Ԇ-ڢ[ɜ]<Ҹ){ڦ-=ڣ[ɜ];ڧ-=ڢ[ɜ]*ڣ[ɜ];ɜ--;Ԇ=Math.Min((ڤ+ڧ)/ڦ,1.0);}return Math.Max(0.0,Ԇ-
ڥ)*ʇ;}public static double د(double ک,double ڟ,bool ڠ){var Ӥ=ک<ڟ?ک:ڟ;if(!ڠ)Ӥ=Math.Floor(Ӥ);return Ӥ<0.0?0.0:Ӥ;}const
double ڪ=0.01;static bool ګ(double Ӥ,double ڟ)=>ڟ-Ӥ<ڪ;public static MyFixedPoint ɾ(double Ӥ,MyInventoryItem ȴ)=>ګ(Ӥ,(double)ȴ.
Amount)?ȴ.Amount:(MyFixedPoint)Ӥ;public static bool ئ(double إ,double ڞ,bool ڬ)=>إ<ڞ?false:!ڬ;}class Ф:ì{const string ڭ=
"MyObjectBuilder_BlueprintDefinition/";IMyAssembler У;List<MyProductionItem>צ;List<MyInventoryItem>å;Dictionary<string,float>ڮ;public Ф(IMyAssembler ʳ,int ь,D
і,List<MyProductionItem>װ,List<MyInventoryItem>گ,Dictionary<string,float>ڰ){У=ʳ;Х=ь;Ц=і;צ=װ;å=گ;ڮ=ڰ;}public long о=>У.
EntityId;public string ȩ=>У.CustomName;public string Ӹ=>У.BlockDefinition.SubtypeName;public int Х{get;}public D Ц{get;}public
bool п{get;set;}public bool р=>!Ӹ.Contains("SurvivalKit");public bool с=>У.CooperativeMode;public void у(bool т,bool Ǳ){if(!
Ǳ)У.CooperativeMode=т;}public double Ӻ{get{ڮ.ȡ();(У as IMyUpgradableBlock)?.FillUpgradesDictionary(ڮ);float ڱ;ڮ.ʢ(
"Productivity",out ڱ);var ͳ=Ӹ;return Math.Max(0.1,ڱ+(ͳ=="SX_Wade2"?5:ͳ=="BasicAssembler"?0.7:ͳ.Contains("SurvivalKit")?0.3:1));}}
public bool Թ=>У.IsWorking;public bool Ь=>Ќ.Ь(У);public bool Б=>У.Mode==MyAssemblerMode.Disassembly;public void ӯ(List<Ӏ>ɑ){ɑ.
ȡ();צ.ȡ();У.GetQueue(צ);foreach(var ȴ in צ)ɑ.Ɨ(new Ӏ{ɽ=ȴ.BlueprintId.SubtypeName,ɾ=(double)ȴ.Amount});}public void Խ(
Dictionary<string,double>ɑ){ɑ.ȡ();å.ȡ();У.GetInventory(1).GetItems(å);foreach(var ȴ in å){var Ⱥ=Ȳ.ȳ(ȴ.Type);double Ȼ;ɑ[Ⱥ]=(ɑ.ʢ(Ⱥ,
out Ȼ)?Ȼ:0.0)+(double)ȴ.Amount;}}public bool ԁ(string ʕ){try{return У.CanUseBlueprint(MyDefinitionId.Parse(ڭ+ʕ));}catch(
Exception){return false;}}public void ӧ(string ʕ,double Ȼ,int ǝ,bool Ǳ){if(!Ǳ)У.InsertQueueItem(ǝ,MyDefinitionId.Parse(ڭ+ʕ),Ȼ);}
public void Ҩ(bool Ǳ){if(!Ǳ)У.ClearQueue();}public double ɸ(string ʕ,double Ȼ,bool Ǳ){צ.ȡ();У.GetQueue(צ);for(var Δ=צ.Count-1;
Δ>=0;Δ--){if(צ[Δ].BlueprintId.SubtypeName!=ʕ)continue;Ȼ=Math.Min(Ȼ,(double)צ[Δ].Amount-(Δ==0?1:0));if(Ȼ<1)return 0;if(!Ǳ)
У.RemoveQueueItem(Δ,Ȼ);return Ȼ;}return 0;}public void Ԕ(bool т,bool Ǳ){var Е=т?MyAssemblerMode.Disassembly:
MyAssemblerMode.Assembly;if(!Ǳ&&У.Mode!=Е)У.Mode=Е;}}class Ŭ{Action<string>ڲ;List<string>ɘ=new List<string>(),ԙ=new List<string>();
public Ŭ(Action<string>ڲ){this.ڲ=ڲ;}public List<string>Ƙ=>ɘ;public void Ȣ()=>ɘ.ȡ();public void Ɨ(string Ί){if(Ί!=null)ɘ.Ɨ(Ί);}
public void Ȫ(){foreach(var Ί in ɘ)if(!ԙ.Contains(Ί)){ԙ.Ɨ(Ί);ڲ(Ί);}for(var Δ=ԙ.Count-1;Δ>=0;Δ--)if(!ɘ.Contains(ԙ[Δ]))ԙ.
RemoveAt(Δ);}}class œ{List<string>ϴ=new List<string>();readonly int ڳ;public œ(int ڳ){this.ڳ=ڳ>0?ڳ:1;}public bool ϫ;public void
Ɨ(string ɂ){ϴ.Ɨ(ɂ??"");if(ϴ.Count>ڳ)ϴ.RemoveAt(0);ϫ=true;}public void ϝ(StringBuilder ъ){ъ.ȡ();for(var Δ=ϴ.Count-1;Δ>=0;Δ
--)ъ.ڴ(ϴ[Δ]);}public void Ϭ()=>ϫ=false;}enum ǔ{Ǖ,ʐ,Β,ڵ}class Ö{public const double Ø=1.5,Ù=0.75,Ú=0.8,Û=1.0,Ü=8.0,Ý=10.5;
const double ڶ=0.15,ڷ=0.3,ڸ=2.0,ڹ=0.02,ں=0.1,ڻ=12.0,ڼ=5.0,ڽ=30.0,ھ=2.0;double ڿ=Ø,ۀ=Ù,ہ=Ú,ۂ=Û,ۃ=Ü,ۄ=Ý,ۅ,ۆ,ۇ,ۈ,ۉ=-1e9,ۊ,ۋ,ی,ۍ=
1.0,ێ=1.0;const int ۏ=2,ې=3,ۑ=5;double ے;int ۓ,ە,ۥ;bool ۦ,ۮ,ۯ;double ۺ=1.0;public bool Ǉ;public void ο(double ۻ,double ۼ,
double ۿ,double ܐ){ڿ=ۻ;ۀ=ۼ;ہ=ۿ;ۂ=ܐ;}public void ρ(double ܒ,double ܓ){ۃ=ܒ;ۄ=ܓ;}public bool ǈ=>ۮ;public bool ϭ=>ۆ>0.0;bool ܔ=>ۥ
>=ۏ&&!ۮ;public double ǉ=>ێ;public double Ǌ=>ۺ/ۍ;public bool Ǒ=>ۇ>0.0;public int ǧ,Ǥ,Ǧ,ϧ;public double Ϩ,Ϧ;public bool ǯ=>ە
>=ۑ;public bool ǚ=>ۅ>0.0||ۆ>0.0||ۇ>0.0||ۮ||ۥ>=ۏ;public void ǆ(double ƺ,double ܕ,bool ܖ,double ܗ,bool į){if(ܔ)Ϩ+=ܕ;if(ۅ>0.0
)Ϧ+=ܕ;ے=ܘ(ے,ܕ);ۅ=ܘ(ۅ,ܕ);ۆ=ܘ(ۆ,ܕ);var ܙ=ܗ>0.0?ܗ:0.0;ۇ=ܘ(ۇ,ܙ);ۊ=ܘ(ۊ,ܕ);if(ۊ<=0.0)ۥ=0;var ܚ=0.0;var ƾ=0.0;if(ƺ>ۃ)ۯ=true;if(ܗ
<0.0||ܗ>0.0&&ܕ/ܗ<ڹ){ۋ=ی=0.0;ۯ=false;}else{ۋ+=ܕ;if((ی+=ܗ)>=ں){if(!ۯ){ܚ=ۋ;ƾ=ی;}ۋ=ی=0.0;ۯ=false;}}if(ƾ>0.0){var ܛ=ܚ/ƾ;ێ=ܛ;
var ܜ=ܚ/(ڻ+ܚ);ۺ+=(ܚ-ۺ)*ܜ;ۍ+=(ƾ-ۍ)*ܜ;if(ܛ<ۀ&&!į){if(++ۥ==ۏ&&!ۮ)ϧ++;ۊ=ڼ;if(ۮ||ۥ>=ې){if(!ۮ){ۺ=ܛ;ۍ=1.0;}ۮ=true;}}else if(Ǌ>ہ)ۮ=
false;}if(ۦ)ے=ܝ(ے,ڶ+(ƺ<ۃ?ƺ:ۃ)*ڷ);var ܞ=ێ<Ǌ?ێ:Ǌ;if(ܖ&&ƺ>ڿ*(ܞ<1.0?ܞ:1.0)&&(ۂ>=1.0||ێ<ۂ||Ǌ<ۂ))ܟ();ۈ+=ܙ;if(ƺ>ۃ*(ܞ<1.0?ܞ:1.0)){ǧ++
;if(ۈ-ۉ<ۄ)ۇ=ۉ+ۄ-ۈ;ۉ=ۈ;}ۦ=false;Ǉ=!ۮ&&ۥ<ۏ&&ے<=0.0&&ۅ<=0.0&&ۆ<=0.0&&ۇ<=0.0;}void ܟ(){if(ۅ<=0.0){Ǥ++;ۓ=0;}if(++ۓ==2)Ǧ++;ۅ=ܝ(
ۅ,ڸ);}public ǔ Ǡ(bool Ĭ){if(ǯ||ۮ)return ǔ.Ǖ;if(ۆ>0.0||ۇ>0.0)return ǔ.ڵ;if(ۅ>0.0)return ۓ>=2?ǔ.Ǖ:ǔ.ڵ;if(ۥ>=ۏ)return ǔ.ڵ;
return Ĭ?ǔ.Β:ǔ.ʐ;}public void ǎ(){ۦ=true;ے=ܝ(ے,ڶ);Ǉ=false;}public void ˮ(){ۆ=ܝ(ۆ,ڽ);Ǉ=false;}public void ΐ(){ە++;ۅ=ܝ(ۅ,ھ);Ǉ=
false;}public void ȓ()=>ە=0;public void ƹ(){Ǥ=0;Ǧ=0;ϧ=0;Ϩ=0.0;Ϧ=0.0;}static double ܘ(double ܠ,double ƻ)=>ܠ>ƻ?ܠ-ƻ:0.0;static
double ܝ(double ю,double β)=>ю>β?ю:β;}interface ܣ{bool Ι(string Ї,out string Θ);void Ν(List<string>ɑ);void ܡ(string Ρ,List<
string>ɑ);string ʢ(string Ρ,string Ⱥ);void α(string Ρ,string Ⱥ,string ҡ);void ܢ(string Ρ,string Ⱥ);string ϋ();}class Κ{ܣ Η;
HashSet<string>ɛ;List<string>ܤ=new List<string>(),Ү=new List<string>();public Κ(ܣ ܥ,params string[]ܦ){Η=ܥ;ɛ=new HashSet<string>
(ܦ);}public void Ν(List<string>ɑ)=>Η.Ν(ɑ);public List<KeyValuePair<string,string>>Σ(string Ρ){var ɑ=new List<KeyValuePair
<string,string>>();Ү.ȡ();Η.ܡ(Ρ,Ү);foreach(var Ⱥ in Ү)ɑ.Ɨ(new KeyValuePair<string,string>(Ⱥ,ψ(Ρ,Ⱥ)));return ɑ;}string ψ(
string Ρ,string Ⱥ)=>ܧ(Η.ʢ(Ρ,Ⱥ));static string ܧ(string ҡ){if(ҡ==null)return null;var ܨ=ҡ.IndexOf(';');return(ܨ>=0?ҡ.ύ(0,ܨ):ҡ).
Trim();}public void ς(string Ρ,IEnumerable<KeyValuePair<string,string>>Պ){var ܩ=new HashSet<string>();foreach(var Ȕ in Պ){Η.
α(Ρ,Ȕ.Key,Ȕ.Value);ܩ.Ɨ(Ȕ.Key);}Ү.ȡ();Η.ܡ(Ρ,Ү);foreach(var Ⱥ in Ү)if(!ܩ.Contains(Ⱥ))Η.ܢ(Ρ,Ⱥ);}public void φ(string Ρ,
string Ⱥ,string ҡ){var ܪ=ȵ.қ+Ⱥ;Η.α(Ρ,Η.ʢ(Ρ,Ⱥ)==null&&Η.ʢ(Ρ,ܪ)!=null?ܪ:Ⱥ,ҡ);}public bool η(string Ρ,List<KeyValuePair<string,
string>>Պ){Ү.ȡ();Η.ܡ(Ρ,Ү);var ܫ=false;foreach(var Ȕ in Պ)if(!ܬ(Ȕ.Key)){Η.α(Ρ,Ȕ.Key,Ȕ.Value);ܫ=true;}return ܫ;}bool ܬ(string Ⱥ)
{foreach(var ɜ in Ү)if(ɜ.ܭ(Ⱥ))return true;return false;}public string ϋ()=>Η.ϋ();public string ν(){ܤ.ȡ();Η.Ν(ܤ);var ъ=new
System.Text.StringBuilder();foreach(var Ρ in ܤ){if(!ɛ.Contains(Ρ))continue;ъ.ϡ('[').ϡ(Ρ).ϡ(']');Ү.ȡ();Η.ܡ(Ρ,Ү);Ү.ϛ();foreach(
var Ⱥ in Ү)ъ.ϡ(Ⱥ).ϡ('=').ϡ(ψ(Ρ,Ⱥ)).ϡ(';');}return ъ.ToString();}}struct ʮ{public string ʠ;public double լ;}class ă{const
string ܮ="KCanvas;0040|CMedkit;0021|CPowerkit;0022|DDatapad;0030|OOxygenBottle;0010|GHydrogenBottle;0020"+
"|PFlareGunItem;0000|AFlareClip;0000;FlareGunMagazine|AFireworksBoxBlue;0060|AFireworksBoxGreen;0061"+"|AFireworksBoxRed;0062|AFireworksBoxYellow;0063|AFireworksBoxPink;0064|AFireworksBoxRainbow;0065"+
"|PSemiAutoPistolItem;0010|PFullAutoPistolItem;0020|PElitePistolItem;0030;EliteAutoPistol"+"|PAutomaticRifleItem;0040|PRapidFireAutomaticRifleItem;0050|PPreciseAutomaticRifleItem;0060"+
"|PUltimateAutomaticRifleItem;0070|PBasicHandHeldLauncherItem;0080|PAdvancedHandHeldLauncherItem;0090"+"|PAngleGrinderItem;0010|PAngleGrinder2Item;0020|PAngleGrinder3Item;0030|PAngleGrinder4Item;0040"+
"|PHandDrillItem;0050|PHandDrill2Item;0060|PHandDrill3Item;0070|PHandDrill4Item;0080"+"|PWelderItem;0090|PWelder2Item;0100|PWelder3Item;0110|PWelder4Item;0120"+
"|ASemiAutoPistolMagazine;0010|AFullAutoPistolMagazine;0020|AElitePistolMagazine;0030"+"|AAutomaticRifleGun_Mag_20rd;0040|ARapidFireAutomaticRifleGun_Mag_50rd;0050"+
"|APreciseAutomaticRifleGun_Mag_5rd;0060|AUltimateAutomaticRifleGun_Mag_30rd;0070"+"|ANATO_25x184mm;0080;NATO_25x184mmMagazine|AAutocannonClip;0090|AMissile200mm;0100"+
"|AMediumCalibreAmmo;0110|ALargeCalibreAmmo;0120|ASmallRailgunAmmo;0130|ALargeRailgunAmmo;0140"+"|AFlareBox;0071|AAntiPersonnelTurret_Mag;0075;AntiPersonnelTurretMagazine|AMissile200mmHoming;0101"+
"|ATorpedo;0200|ATorpedo_Seeking;0210|ATorpedo_Heavy;0220|ATorpedo_Piercing;0230",ܯ="Iron;Iron:0.7|Nickel;Nickel:0.4|Cobalt;Cobalt:0.3|Silicon;Silicon:0.7|Magnesium;Magnesium:0.007"+
"|Silver;Silver:0.1|Gold;Gold:0.01|Platinum;Platinum:0.005|Uranium;Uranium:0.01|Scrap;Iron:0.8"+"|Stone;Stone:0.014,Iron:0.03,Nickel:0.0024,Silicon:0.004|Ice|Organic";Dictionary<string,string>ݍ=new Dictionary<string
,string>();Dictionary<string,string>ݎ=new Dictionary<string,string>(),ݏ=new Dictionary<string,string>();Dictionary<string
,List<ʮ>>Ԝ=new Dictionary<string,List<ʮ>>(),ݐ=new Dictionary<string,List<ʮ>>();List<string>Ү=new List<string>();bool ݑ;
public ă(){ݒ();}void ݒ(){foreach(var Ջ in ܮ.Split('|')){var ݓ=Ջ.Split(';');var Յ=ݓ[0].ύ(1);var ˤ=ݓ.Length>2?ݓ[2]:Յ.Ն("Item")?Յ
.ύ(0,Յ.Length-4):Յ;Ձ(ݔ(ݓ[0][0])+"/"+Յ,"Position"+ݓ[1]+"_"+ˤ);}foreach(var Ջ in ܯ.Split('|')){var ݓ=Ջ.Split(';');var ʯ=new
List<ʮ>();if(ݓ.Length>1)foreach(var ԧ in ݓ[1].Split(',')){var ݕ=ԧ.IndexOf(':');ʯ.Ɨ(new ʮ{ʠ="Ingot/"+ԧ.ύ(0,ݕ),լ=double.Parse(
ԧ.ύ(ݕ+1))});}Ԝ["Ore/"+ݓ[0]]=ʯ;}}public bool ԅ(string ݖ,out string ʕ)=>ݍ.ʢ(ݖ,out ʕ);public bool Ԁ(string ݖ,Func<string,
bool>ݗ,out string ʕ){if(ݍ.ʢ(ݖ,out ʕ))return true;var Ҟ=ݖ.IndexOf('/');var Յ=Ҟ>=0?ݖ.ύ(Ҟ+1):ݖ;return ݘ(ݖ,Յ,ݗ,out ʕ)||ݘ(ݖ,Յ+
"Component",ݗ,out ʕ);}public string Ӱ(string ʕ){string ݖ;if(ݎ.ʢ(ʕ,out ݖ))return ݖ;var ˤ=ʕ.Length>9&&ʕ.Ն("Component")?ʕ.ύ(0,ʕ.Length
-9):ʕ;return"Component/"+ˤ;}public bool ʰ(string ݙ,out List<ʮ>ʯ)=>Ԝ.ʢ(ݙ,out ʯ);public bool Ճ(string ʕ)=>ݎ.ContainsKey(ʕ);
public void ʖ(string ݖ,string ʕ){string ɘ;if(ݏ.ʢ(ݖ,out ɘ)&&ɘ==ʕ)return;ݚ(ݖ);Ձ(ݖ,ʕ);ݏ[ݖ]=ʕ;ݑ=true;}public void ʪ(string ݙ,List<
ʮ>ʯ){List<ʮ>ɘ;if(ݐ.ʢ(ݙ,out ɘ)&&ݛ(ɘ,ʯ))return;Ԝ[ݙ]=ʯ;ݐ[ݙ]=ʯ;ݑ=true;}public bool ι(string ݖ,string ʕ){if(!ݜ(ݖ)||string.
IsNullOrWhiteSpace(ʕ))return false;ʕ=ʕ.Trim();if(ʕ.IndexOf('/')>=0)return false;ݚ(ݖ);Ձ(ݖ,ʕ);ݏ[ݖ]=ʕ;return true;}public bool κ(string ݙ,
string ҡ){if(!ݜ(ݙ)||ҡ==null)return false;var ݝ=new List<ʮ>();foreach(var ݞ in ҡ.Split(',')){var ݕ=ݞ.LastIndexOf(':');double ݟ;
var ԧ=ݕ>0?ݞ.ύ(0,ݕ).Trim():null;if(!ݜ(ԧ)||ݕ==ݞ.Length-1||!double.TryParse(ݞ.ύ(ݕ+1).Trim(),out ݟ)||ݟ<=0.0)return false;
foreach(var ݠ in ݝ)if(ݠ.ʠ==ԧ)return false;ݝ.Ɨ(new ʮ{ʠ=ԧ,լ=ݟ});}if(ݝ.Count==0)return false;Ԝ[ݙ]=ݝ;ݐ[ݙ]=ݝ;return true;}public
void Γ(){ݍ.ȡ();ݎ.ȡ();Ԝ.ȡ();ݏ.ȡ();ݐ.ȡ();ݑ=false;ݒ();}public void τ(List<KeyValuePair<string,string>>ɑ){ɑ.ȡ();ݡ(ݏ.Keys);
foreach(var Ⱥ in Ү)ɑ.Ɨ(new KeyValuePair<string,string>(Ⱥ,ݏ[Ⱥ]));}public void υ(List<KeyValuePair<string,string>>ɑ){ɑ.ȡ();ݡ(ݐ.
Keys);foreach(var Ⱥ in Ү)ɑ.Ɨ(new KeyValuePair<string,string>(Ⱥ,ݢ(ݐ[Ⱥ])));}public bool ʘ(){var و=ݑ;ݑ=false;return و;}public
void Ձ(string ݖ,string ʕ){ݍ[ݖ]=ʕ;ݎ[ʕ]=ݖ;}void ݚ(string ݖ){string ݣ,ݤ;if(ݍ.ʢ(ݖ,out ݣ)&&ݎ.ʢ(ݣ,out ݤ)&&ݤ==ݖ)ݎ.Remove(ݣ);}void ݡ
(IEnumerable<string>Ԡ){Ү.ȡ();foreach(var Ⱥ in Ԡ)Ү.Ɨ(Ⱥ);Ү.ϛ();}static string ݢ(List<ʮ>ʯ){var Ї=new System.Text.
StringBuilder();foreach(var ԧ in ʯ){if(Ї.Length>0)Ї.ϡ(',');Ї.ϡ(ԧ.ʠ).ϡ(':').ϡ(ԧ.լ.ToString("R"));}return Ї.ToString();}static bool ݛ(
List<ʮ>ю,List<ʮ>β){if(ю==null||β==null||ю.Count!=β.Count)return false;for(var Δ=0;Δ<ю.Count;Δ++)if(ю[Δ].ʠ!=β[Δ].ʠ||ю[Δ].լ!=β
[Δ].լ)return false;return true;}static bool ݜ(string Ⱥ)=>Ⱥ!=null&&Ⱥ.IndexOf('/')>0;bool ݘ(string ݖ,string ԡ,Func<string,
bool>ݗ,out string ʕ){ʕ=null;if(ݗ==null||!ݗ(ԡ))return false;Ձ(ݖ,ԡ);ʕ=ԡ;return true;}static string ݔ(char ݥ){switch(ݥ){case'K'
:return"Component";case'P':return"PhysicalGunObject";case'A':return"AmmoMagazine";case'C':return"ConsumableItem";case'O':
return"OxygenContainerObject";case'G':return"GasContainerObject";default:return"Datapad";}}}static class ǫ{public static void
ϝ(StringBuilder ъ,string ݦ,string ݧ,string ݨ,string ݩ,int ݪ,int ɛ,int Ȧ,int ݫ,double ݬ,int ݭ,double ݮ,double ܞ,double ݯ,ő
Œ){ъ.ȡ();ъ.ϡ("SHEPHERD ").ϡ(ݦ).ϡ(" · ").ϡ(ݨ).ϡ(" · ").ڴ(ݩ);ъ.ڴ(ݧ);ъ.ϡ("cycles ").ϡ(ɕ(ݪ)).ϡ(" · uptime ").ڴ(ݰ(Œ.ݱ));ъ.ϡ(
"managed ").ϡ(ɕ(ɛ)).ϡ(" · dest ").ϡ(ɕ(Ȧ)).ڴ();ъ.ϡ("peak ").ϡ(ݲ(Œ.º)).ϡ(" ms · avg50 ").ϡ(ݲ(Œ.ݳ)).ڴ(" ms");ъ.ϡ("thr x").ϡ(ɕ(ݫ)).ϡ(
" ").ϡ(ݴ(ݬ,Œ.ݱ)).ϡ(" · wary x").ϡ(ɕ(ݭ)).ϡ(" ").ڴ(ݴ(ݮ,Œ.ݱ));ъ.ϡ("sim ").ϡ(ܞ.ToString("0.00")).ϡ("/").ϡ(ݯ.ToString("0.00")).ڴ
();ъ.ϡ("U1 ").ϡ(ݴ(Œ.ݵ(0),Œ.ݱ)).ϡ(" · U10 ").ϡ(ݴ(Œ.ݵ(1),Œ.ݱ)).ϡ(" · U100 ").ڴ(ݴ(Œ.ݵ(2),Œ.ݱ));ݶ(ъ,Œ,ş.ȃ);ݶ(ъ,Œ,ş.ȅ);ݶ(ъ,Œ,ş
.Ȅ);ݶ(ъ,Œ,ş.ȇ);ݶ(ъ,Œ,ş.Ȋ);ݶ(ъ,Œ,ş.ȋ);ݶ(ъ,Œ,ş.Ǎ);ݶ(ъ,Œ,ş.Ʋ);ݶ(ъ,Œ,ş.ǅ);}static string[]վ={"othr","scan","xfer","ftch",
"plan","save","cmd","bld","fill"};public static string Ǭ(ş Ў)=>վ[(int)Ў];static void ݶ(StringBuilder ъ,ő Œ,ş Ў)=>ъ.ϡ(Ǭ(Ў)).ϡ(
" x").ϡ(ɕ(Œ.ݷ(Ў))).ϡ(" max ").ϡ(ݲ(Œ.ݸ(Ў))).ϡ(" avg ").ϡ(ݲ(Œ.ݹ(Ў))).ϡ(" over ").ڴ(ɕ(Œ.ݺ(Ў)));static string ݲ(double ݻ)=>ݻ.
ToString("0.000");static string ݴ(double ݼ,double ݽ)=>(ݽ>0.0?(int)(ݼ*100.0/ݽ+0.5):0)+"%";static string ݰ(double ݼ){var ɻ=(int)ݼ;
return ɻ>=60?(ɻ/60)+"m"+(ɻ%60)+"s":ɻ+"s";}static string ɕ(int Ȟ){if(Ȟ<10000)return Ȟ.ToString();double γ;string ݾ;if(Ȟ<1000000
){γ=Ȟ/1000.0;ݾ="k";}else if(Ȟ<1000000000){γ=Ȟ/1000000.0;ݾ="M";}else{γ=Ȟ/1000000000.0;ݾ="G";}var ݿ=γ<10.0?"0.###":γ<100.0?
"0.##":"0.#";return γ.ToString(ݿ)+ݾ;}}class Ζ:ܣ{MyIni ހ=new MyIni();List<MyIniKey>Ү=new List<MyIniKey>();public bool Ι(string
Ї,out string Θ){Θ=null;if(string.IsNullOrEmpty(Ї)||Ї.Trim().Length==0)return true;MyIniParseResult ށ;if(ހ.TryParse(Ї,out
ށ))return true;Θ=ށ.Error;return false;}public void Ν(List<string>ɑ)=>ހ.GetSections(ɑ);public void ܡ(string Ρ,List<string>
ɑ){Ү.ȡ();ހ.GetKeys(Ρ,Ү);foreach(var Ⱥ in Ү)ɑ.Ɨ(Ⱥ.Name);}public string ʢ(string Ρ,string Ⱥ){var ҡ=ހ.Get(Ρ,Ⱥ);return ҡ.
IsEmpty?null:ҡ.ToString();}public void α(string Ρ,string Ⱥ,string ҡ)=>ހ.Set(Ρ,Ⱥ,ҡ);public void ܢ(string Ρ,string Ⱥ)=>ހ.Delete(Ρ
,Ⱥ);public string ϋ()=>ހ.ToString();}class Վ{public string ɫ,ɩ;double ܠ,ނ;public Վ(string ʩ,string ՙ,double Ȼ){ɫ=ʩ;ɩ=ՙ;ܠ=
Ȼ;}public double թ=>ނ;public bool ރ(string Ⱥ)=>ܠ>0.0&&Ⱥ==ɫ;public double ބ(double ک){var Ӥ=ک<ܠ?ک:ܠ;ܠ-=Ӥ;return Ӥ;}public
void Ԗ(double ޅ,double Ѷ){ނ+=Ѷ;ܠ+=ޅ-Ѷ;}}interface Ğ{long о{get;}string ȩ{get;}bool բ{get;}bool գ(string ݙ);void դ(Վ Ր);}
class Ē{List<Վ>ކ=new List<Վ>();List<string>އ=new List<string>(),ވ=new List<string>(),Ү=new List<string>(),މ=new List<string>(
),ފ=new List<string>(),ދ=new List<string>(),ތ=new List<string>();List<double>ލ=new List<double>(),ގ=new List<double>();
List<Ğ>ޏ=new List<Ğ>();public static string ʬ(string ݙ)=>"refine "+ݙ+": no refinery";public static string ʭ(double ސ,string
ݙ)=>"learn "+ݙ+": need "+ސ+" available";public List<Վ>ޑ=>ކ;public List<string>ɪ=>އ;public List<string>ɭ=>ތ;public List<
string>ʫ=>ވ;public string ʚ;public void ȋ(Ĉ Ӑ,ă ӑ,List<Ğ>ա,Func<string,bool>ޒ,double ě){ކ.ȡ();އ.ȡ();ވ.ȡ();ތ.ȡ();ޏ.ȡ();ʚ=null;
if(ա!=null)foreach(var ʨ in ա)if(!ʨ.բ)ޏ.Ɨ(ʨ);ޓ(Ӑ,ӑ,ޒ,ě);for(var ޔ=ޏ.Count+ފ.Count;ޔ>0;ޔ--){var ޖ=ޕ(ӑ);if(ޖ<0)break;var ʩ=ފ
[ޖ];List<ʮ>ʯ;ӑ.ʰ(ʩ,out ʯ);var Ȼ=0.0;var ޗ=0.0;string ޘ=null;foreach(var ڑ in ʯ){var Ѿ=ޙ(ڑ.ʠ);if(Ѿ<=0.0)continue;var ڇ=
Math.Ceiling(Ѿ/ڑ.լ);if(ڇ>Ȼ)Ȼ=ڇ;if(Ѿ>ޗ){ޗ=Ѿ;ޘ=ڑ.ʠ;}}if(Ȼ>ގ[ޖ])Ȼ=ގ[ޖ];var ʨ=ޚ(ʩ);if(ʨ==null){ވ.Ɨ(ʬ(ʩ));ގ[ޖ]=0.0;continue;}var
Ր=new Վ(ʩ,ޘ,Ȼ);ʨ.դ(Ր);ކ.Ɨ(Ր);ގ[ޖ]-=Ȼ;foreach(var ڑ in ʯ)ޛ(ڑ.ʠ,Ȼ*ڑ.լ);}ޜ(ě);}void ޓ(Ĉ Ӑ,ă ӑ,Func<string,bool>ޒ,double ě){މ
.ȡ();ލ.ȡ();ފ.ȡ();ގ.ȡ();ދ.ȡ();Ӑ.Ϛ(Ү);foreach(var Ⱥ in Ү){var Ѿ=Ӑ.ɨ(Ⱥ);if(Ѿ>=1.0){if(ޒ!=null&&!ޒ(Ⱥ)){ވ.Ɨ("refine "+Ⱥ+
": output has no room");continue;}މ.Ɨ(Ⱥ);ލ.Ɨ(Ѿ);continue;}if(!Ⱥ.Ϋ("Ore/"))continue;var ޝ=Ӑ.ڈ(Ⱥ);if(ޝ<=0.0)continue;List<ʮ>ʯ;if(ӑ.ʰ(Ⱥ,out ʯ)){ފ
.Ɨ(Ⱥ);ގ.Ɨ(ޝ);}else if(ޝ>=ě)ދ.Ɨ(Ⱥ);else if(ě>0.0)ތ.Ɨ(Ⱥ);}}int ޕ(ă ӑ){var ԍ=-1;var ޞ=0.0;for(var ޖ=0;ޖ<ފ.Count;ޖ++){if(ގ[ޖ]
<=0.0)continue;List<ʮ>ʯ;ӑ.ʰ(ފ[ޖ],out ʯ);var ޟ=0.0;foreach(var ڑ in ʯ){var Ѿ=ޙ(ڑ.ʠ);if(Ѿ<=0.0)continue;var ޠ=ڑ.լ*ގ[ޖ];ޟ+=ޠ<
Ѿ?ޠ:Ѿ;}if(ޟ<=0.0)continue;if(ޟ>ޞ||(ޟ==ޞ&&string.CompareOrdinal(ފ[ޖ],ފ[ԍ])<0)){ԍ=ޖ;ޞ=ޟ;}}return ԍ;}Ğ ޚ(string ݙ){for(var ǃ
=0;ǃ<ޏ.Count;ǃ++){var ʨ=ޏ[ǃ];if(!ʨ.գ(ݙ))continue;ޏ.RemoveAt(ǃ);return ʨ;}return null;}void ޜ(double ޡ){var ܠ=false;for(
var Δ=0;Δ<ލ.Count&&!ܠ;Δ++)ܠ=ލ[Δ]>=1.0;if(!ܠ){ތ.ȡ();return;}if(ޏ.Count==0)return;var ޢ=ދ.Count==0&&ތ.Count==0;for(var Δ=0;Δ<
ލ.Count;Δ++){if(ލ[Δ]<1.0)continue;if(ʚ==null)ʚ=މ[Δ];if(ޢ)ވ.Ɨ("refine "+މ[Δ]+": no ore");}foreach(var ʩ in ތ)ވ.Ɨ(ʭ(ޡ,ʩ));
foreach(var ʩ in ދ){var ޣ=false;foreach(var ʨ in ޏ)if(ʨ.գ(ʩ)){ޣ=true;break;}if(ޣ)އ.Ɨ(ʩ);else ވ.Ɨ(ʬ(ʩ));}}double ޙ(string Ⱥ){for
(var Δ=0;Δ<މ.Count;Δ++)if(މ[Δ]==Ⱥ)return ލ[Δ];return 0.0;}void ޛ(string Ⱥ,double ޤ){for(var Δ=0;Δ<މ.Count;Δ++)if(މ[Δ]==Ⱥ)
{ލ[Δ]-=ޤ;return;}}}enum έ{ي,ث,ή,Ɵ}struct Φ{public έ ά;public double ː;public bool Ϊ;public static bool Ι(string ҡ,out Φ ޥ
){ޥ=new Φ{ά=έ.ي};if(ҡ==null)return false;var ɻ=ҡ.Trim();if(ɻ.Length==0)return false;if(ɻ.ܭ("All")){ޥ=new Φ{ά=έ.Ɵ};return
true;}var ޱ=false;var Մ=ɻ[ɻ.Length-1];if(Մ=='A'||Մ=='a'){ޱ=true;ɻ=ɻ.ύ(0,ɻ.Length-1);}if(ޱ&&ɻ.ܭ("All"))return false;var Е=έ.ي
;Մ=ɻ.Length>0?ɻ[ɻ.Length-1]:' ';if(Մ=='M'||Մ=='m'){Е=έ.ث;ɻ=ɻ.ύ(0,ɻ.Length-1);}else if(Մ=='L'||Մ=='l'){Е=έ.ή;ɻ=ɻ.ύ(0,ɻ.
Length-1);}double ʇ;if(!double.TryParse(ɻ.Trim(),out ʇ))return false;if(ʇ<0)return false;ޥ=new Φ{ά=Е,ː=ʇ,Ϊ=ޱ};return true;}
public string ݢ()=>ά==έ.Ɵ?"All":ߊ(Ϝ.ɾ(ː));public string ٮ(double Ȼ)=>ά==έ.Ɵ?null:ߊ(Ȼ.ToString("0.##"));string ߊ(string Ȼ)=>Ȼ+(
ά==έ.ث?"M":ά==έ.ή?"L":"")+(Ϊ?"A":"");}class ê{public string ȩ;public const string Υ="docked";public bool Ƚ;Dictionary<
string,Φ>ߋ=new Dictionary<string,Φ>();Dictionary<string,double>ق=new Dictionary<string,double>(),ߌ=new Dictionary<string,
double>();string[]ߍ=new string[0];public ê(string ˤ){ȩ=ˤ;}public int Ϗ=>ߋ.Count;public bool أ(string Ⱥ,out Φ ޥ)=>ߋ.ʢ(Ⱥ,out ޥ);
public Dictionary<string,Φ>ڀ=>ߋ;public string[]ƞ=>ߍ;public void Ω(string Ⱥ,Φ ޥ)=>ߋ[ȵ.Ψ(Ⱥ)]=ޥ;public void λ(Ź ҟ){var ߎ=new List
<string>();foreach(var Ⱥ in ߋ.Keys){string Ơ;if(ҟ==null||!ҟ.Ҡ(Ⱥ,out Ơ))Ơ=ȵ.ʆ(Ⱥ);if(!ߎ.Contains(Ơ))ߎ.Ɨ(Ơ);}ߍ=ߎ.ToArray();}
public int Ϡ;public bool з(){foreach(var Χ in ߋ.Values)if(!Χ.Ϊ)return false;return true;}public Dictionary<string,double>ߏ=>ق;
public void ȭ()=>ߌ.ȡ();public void Ⱦ(string Ⱥ,double Ȼ){Φ Χ;double ن;if(ߋ.Count==0||ߋ.ʢ(Ⱥ,out Χ))ߌ[Ⱥ]=(ߌ.ʢ(Ⱥ,out ن)?ن:0)+Ȼ;}
public void ɀ(){var ߐ=ق;ق=ߌ;ߌ=ߐ;}public void ߑ(string Ⱥ,double Ȼ){double ن;ق[Ⱥ]=(ق.ʢ(Ⱥ,out ن)?ن:0)+Ȼ;}public void ر(string Ⱥ,
double Ȼ){double ن;var ߒ=(ق.ʢ(Ⱥ,out ن)?ن:0)-Ȼ;ق[Ⱥ]=ߒ<0?0:ߒ;}public double ڃ(string Ⱥ){Φ Χ;if(!ߋ.ʢ(Ⱥ,out Χ))return 0;if(Χ.ά==έ.
Ɵ)return double.MaxValue;var ن=ɕ(Ⱥ);return ن<Χ.ː?Χ.ː-ن:0;}public double ؤ(string Ⱥ){Φ Χ;if(!ߋ.ʢ(Ⱥ,out Χ))return 0;if(Χ.ά
==έ.Ɵ)return 0;var ن=ɕ(Ⱥ);return ن>Χ.ː?ن-Χ.ː:0;}public bool І(out double Ѕ){var ن=0.0;var ʇ=0.0;foreach(var Τ in ߋ){if(Τ.
Value.ά==έ.Ɵ)continue;ʇ+=Τ.Value.ː;ن+=ɕ(Τ.Key);}Ѕ=ʇ>0.0?ن/ʇ:0.0;return ʇ>0.0;}public double ɕ(string Ⱥ){double ن;return ق.ʢ(Ⱥ
,out ن)?ن:0;}public static string ϐ(string ˤ)=>ˤ.Length==0?"(default)":ˤ;public static void и(Dictionary<string,ê>ـ,
Dictionary<string,string>ߓ,Ŭ ɑ){ߓ.ȡ();foreach(var Ȭ in ـ.Values)foreach(var Τ in Ȭ.ߋ){if(Τ.Value.ά!=έ.Ɵ)continue;string ǜ;if(!ߓ.ʢ(
Τ.Key,out ǜ))ߓ[Τ.Key]=Ȭ.ȩ;else ɑ.Ɨ("reserves "+ϐ(ǜ)+" and "+ϐ(Ȭ.ȩ)+" both want All of "+Τ.Key+" - only one fills");}}}
interface Ŏ{IEnumerable<string>ȧ{get;}bool Ȩ{get;}int h{get;}string ȩ{get;}bool ظ{get;}IMyInventory Ȱ{get;}bool ʈ(MyItemType ʄ);
MyFixedPoint?ج(MyInventoryItem ȴ);void ص(double Ȼ,bool Ѷ);}class Ľ{Dictionary<string,List<Ŏ>>ߔ=new Dictionary<string,List<Ŏ>>();List
<Ŏ>ߕ=new List<Ŏ>();Dictionary<Ŏ,int>ߖ=new Dictionary<Ŏ,int>();Dictionary<string,Dictionary<string,List<Ŏ>>>ߗ=new
Dictionary<string,Dictionary<string,List<Ŏ>>>();ߘ ߙ;public Ľ(IEnumerable<Ŏ>ߚ){ߙ=new ߘ(ߖ);if(ߚ==null)return;var ߛ=0;foreach(var ة
in ߚ){if(ة==null)continue;if(!ߖ.ContainsKey(ة))ߖ[ة]=ߛ++;var ߜ=ة.ȧ;if(ߜ!=null){foreach(var Ơ in ߜ){if(string.IsNullOrEmpty(
Ơ))continue;List<Ŏ>ԓ;if(!ߔ.ʢ(Ơ,out ԓ)){ԓ=new List<Ŏ>();ߔ[Ơ]=ԓ;}if(!ԓ.Contains(ة))ԓ.Ɨ(ة);}}if(ة.Ȩ&&!ߕ.Contains(ة))ߕ.Ɨ(ة);}
}public List<Ŏ>ʅ(string Ϟ,string Қ=null){Dictionary<string,List<Ŏ>>ߝ;List<Ŏ>ߞ;Ϟ=Ϟ??"";Қ=Қ??"";if(!ߗ.ʢ(Ϟ,out ߝ))ߗ[Ϟ]=ߝ=new
Dictionary<string,List<Ŏ>>();if(!ߝ.ʢ(Қ,out ߞ))ߝ[Қ]=ߞ=Ȅ(Ϟ,Қ);return ߞ;}public void ɵ()=>ߗ.ȡ();List<Ŏ>Ȅ(string Ϟ,string Қ){var ߟ=new
List<Ŏ>();var ߠ=new List<Ŏ>();List<Ŏ>ߡ;if(!string.IsNullOrEmpty(Ϟ)&&ߔ.ʢ(Ϟ,out ߡ))foreach(var ю in ߡ)(ю.ظ?ߟ:ߠ).Ɨ(ю);if(Қ!=Ϟ&&
!string.IsNullOrEmpty(Қ)&&ߔ.ʢ(Қ,out ߡ))foreach(var ю in ߡ)if(ю.ظ&&!ߟ.Contains(ю))ߟ.Ɨ(ю);ߟ.Sort(ߙ);ߠ.Sort(ߙ);var ߢ=new
List<Ŏ>();foreach(var Α in ߕ)if(!ߟ.Contains(Α)&&!ߠ.Contains(Α))ߢ.Ɨ(Α);ߢ.Sort(ߙ);var ǌ=new List<Ŏ>(ߟ.Count+ߠ.Count+ߢ.Count);ǌ
.AddRange(ߟ);ǌ.AddRange(ߠ);ǌ.AddRange(ߢ);return ǌ;}public bool ߤ(Ŏ ة,string Ϟ){List<Ŏ>ߣ;return ة.Ȩ&&!(!string.
IsNullOrEmpty(Ϟ)&&ߔ.ʢ(Ϟ,out ߣ)&&ߣ.Contains(ة));}public bool ߥ(string Ϟ)=>ߕ.Count>0||!string.IsNullOrEmpty(Ϟ)&&ߔ.ContainsKey(Ϟ);class
ߘ:IComparer<Ŏ>{Dictionary<Ŏ,int>ߖ;public ߘ(Dictionary<Ŏ,int>ߖ){this.ߖ=ߖ;}public int Compare(Ŏ ߦ,Ŏ ڑ){var ߧ=ڑ.h.CompareTo(
ߦ.h);if(ߧ!=0)return ߧ;return ߖ[ߦ].CompareTo(ߖ[ڑ]);}}}enum ş{ǅ,ȅ,ȇ,ȃ,ȋ,Ǎ,Ʋ,Ȅ,Ȋ}class ő{const int ߨ=50,ߩ=9;int[]ߪ=new int[ߩ
];int[]ߴ=new int[ߩ];double[]ߵ=new double[ߩ],ߺ=new double[ߩ],ݽ=new double[ߨ];int ࠀ,ࠁ;double ࠂ;public double º,ݱ,π=Ö.Ø;
public double ݳ=>ࠀ>0?ࠂ/ࠀ:0.0;double[]ࠃ=new double[3];public double ݵ(int ձ)=>ࠃ[ձ];public void Ǆ(double ܕ,int ձ){ݱ+=ܕ;ࠃ[ձ]+=ܕ;}
public int ݷ(ş Ў)=>ߪ[(int)Ў];public double ݸ(ş Ў)=>ߵ[(int)Ў];public double ݹ(ş Ў){var Ȟ=ߪ[(int)Ў];return Ȟ>0?ߺ[(int)Ў]/Ȟ:0.0;}
public int ݺ(ş Ў)=>ߴ[(int)Ў];public void Ʊ(double ݻ,ş Ў){if(ݻ>º)º=ݻ;if(ࠀ==ߨ)ࠂ-=ݽ[ࠁ];else ࠀ++;ݽ[ࠁ]=ݻ;ࠂ+=ݻ;ࠁ=ࠁ+1==ߨ?0:ࠁ+1;var ɜ=
(int)Ў;ߪ[ɜ]++;ߺ[ɜ]+=ݻ;if(ݻ>ߵ[ɜ])ߵ[ɜ]=ݻ;if(ݻ>π)ߴ[ɜ]++;}public void Ƹ(){for(var Δ=0;Δ<ߩ;Δ++){ߪ[Δ]=0;ߴ[Δ]=0;ߵ[Δ]=0.0;ߺ[Δ]=
0.0;}for(var Δ=0;Δ<ߨ;Δ++)ݽ[Δ]=0.0;for(var Δ=0;Δ<3;Δ++)ࠃ[Δ]=0.0;ࠀ=0;ࠁ=0;ࠂ=0.0;º=0.0;ݱ=0.0;}}class ſ:Ŏ{public
IMyTerminalBlock ʤ;IMyInventory ˉ;ࠄ ࠅ;public ſ(IMyTerminalBlock ʳ,IMyInventory ʴ,ࠄ ࠅ){ʤ=ʳ;ˉ=ʴ;this.ࠅ=ࠅ;}public IEnumerable<string>ȧ=>ࠅ.ƞ
;public bool Ȩ=>ࠅ.Ȩ;public int h=>ࠅ.h;public bool ظ=>false;public string ȩ=>ʤ.CustomName;public IMyInventory Ȱ=>ˉ;public
bool ʈ(MyItemType ʄ)=>ˉ.CanItemsBeAdded(1,ʄ);public MyFixedPoint?ج(MyInventoryItem ȴ)=>null;public void ص(double Ȼ,bool Ѷ){}
}class Я:Ŏ,Ğ{const double ࠆ=0.75;IMyInventory ˉ;string ˤ;string[]ߍ;public readonly double ː;readonly long ʱ;Func<string,
bool>ࠇ;Ġ ࠈ;Վ Ր;double ࠉ;public bool ʫ;public Я(IMyInventory ࠊ,long ࠋ,string ࠌ,string ࠍ,double ࠎ,Func<string,bool>ࠏ=null,Ġ ࠐ=
null){ˉ=ࠊ;ʱ=ࠋ;ˤ=ࠌ;ߍ=new[]{ࠍ};ː=ࠎ;ࠇ=ࠏ;ࠈ=ࠐ;ࠐ?.ࠑ.Ɨ(this);}public IEnumerable<string>ȧ=>ߍ;public bool Ȩ=>false;public int h=>Ր!=
null?1:0;public bool ظ=>true;public string ȩ=>ˤ;public long о=>ʱ;public bool բ=>Ր!=null;public bool գ(string ݙ)=>ࠒ(Ȳ.ʃ(ݙ));
public void դ(Վ Ƿ){Ր=Ƿ;if(ࠈ!=null)ࠈ.ࠓ++;}public IMyInventory Ȱ=>ˉ;public bool ʈ(MyItemType ʄ)=>ࠔ(Ȳ.ȳ(ʄ),ʄ)&&(Ր!=null||ࠈ==null
||ࠈ.ࠕ(ʄ)==this);public bool ࠔ(string Ⱥ,MyItemType ʄ)=>ࠚ&&ࠤ(Ⱥ)&&ࠒ(ʄ);double ࠨ=>(double)(float)ˉ.CurrentVolume;public double
Ȋ=>ࠨ/ː;bool ࠚ=>Ր!=null||ࠨ<ࠆ*ː;bool ࠤ(string Ⱥ)=>Ր!=null?Ր.ރ(Ⱥ):ࠇ==null||ࠇ(Ⱥ);bool ࠒ(MyItemType ʄ){var ࡀ=ː-ࠨ;if(ࡀ<=0.0||!ˉ
.CanItemsBeAdded(1,ʄ))return false;var ࡁ=ʄ.GetItemInfo();return ࡁ.UsesFractions||ࡀ>=ࡁ.Volume;}public MyFixedPoint?ج(
MyInventoryItem ȴ){var ࡁ=ȴ.Type.GetItemInfo();var ࡀ=ː-ࠨ;if(Ր==null&&ࠈ!=null)ࡀ=Math.Min(ࡀ,Math.Max(ࠈ.ݴ(this,ȴ.Type,ࡁ.Volume*(double)ȴ.
Amount),ࡁ.Volume));var Ӥ=Ќ.ڡ(ࡀ,ࡁ.Volume,(double)ȴ.Amount,ࡁ.UsesFractions);if(Ր!=null){Ӥ=Ր.ބ(Ӥ);ࠉ=Ӥ;}return Ќ.ɾ(Ӥ,ȴ);}public
void ص(double Ȼ,bool Ѷ){if(ࠈ!=null){ࠈ.ࠓ++;if(!Ѷ&&Ր==null)ʫ=true;}if(Ր!=null&&ࠉ>0.0){Ր.Ԗ(ࠉ,Ѷ?Ȼ:0.0);ࠉ=0.0;}}}class Ġ{public
List<Я>ࠑ=new List<Я>();public int ࠓ;int ࡂ=-1;string ࡃ;Я ࡄ;List<double>ڢ=new List<double>(),ڣ=new List<double>();public Я ࠕ(
MyItemType ʄ){var Ⱥ=Ȳ.ȳ(ʄ);if(Ⱥ==ࡃ&&ࠓ==ࡂ&&ࡄ?.ࠔ(Ⱥ,ʄ)==true)return ࡄ;ࡃ=Ⱥ;ࡂ=ࠓ;ࡄ=null;ڢ.ȡ();ڣ.ȡ();foreach(var ͳ in ࠑ){if(ͳ.բ||ͳ.ʫ||!ͳ.
ࠔ(Ⱥ,ʄ))continue;var ǃ=ͳ.Ȋ;var ǝ=0;while(ǝ<ڢ.Count&&ڢ[ǝ]<=ǃ)ǝ++;ڢ.Insert(ǝ,ǃ);ڣ.Insert(ǝ,ͳ.ː);if(ǝ==0)ࡄ=ͳ;}return ࡄ;}
public double ݴ(Я ͳ,MyItemType ʄ,double ڤ){if(Ȳ.ȳ(ʄ)!=ࡃ)ࠕ(ʄ);return Ќ.ڨ(ڢ,ڣ,ͳ==ࡄ?ڤ:0.0,ͳ.Ȋ,ͳ.ː);}}class ж:Ŏ{IMyInventory ˉ;ê Ȭ
;string ˤ;public ж(IMyInventory ʴ,ê ײ,string ݧ){ˉ=ʴ;Ȭ=ײ;ˤ=ݧ;}public IEnumerable<string>ȧ=>Ȭ.ƞ;public bool Ȩ=>false;public
int h=>0;public bool ظ=>true;public string ȩ=>ˤ;public IMyInventory Ȱ=>ˉ;public bool ʈ(MyItemType ʄ)=>Ȭ.ڃ(Ȳ.ȳ(ʄ))>0.0&&ˉ.
CanItemsBeAdded(1,ʄ);public MyFixedPoint?ج(MyInventoryItem ȴ){var Ⱥ=Ȳ.ȳ(ȴ.Type);var Ӥ=Ќ.د(Ȭ.ڃ(Ⱥ),(double)ȴ.Amount,ȴ.Type.GetItemInfo().
UsesFractions);Ȭ.ߑ(Ⱥ,Ӥ);return Ќ.ɾ(Ӥ,ȴ);}public void ص(double Ȼ,bool Ѷ){}}class ˊ:Ŏ,Ś{static string[]פ=new string[0];IMyGasTank ˈ;
IMyInventory ˉ;г ࡅ;public ˊ(IMyGasTank ࡆ,IMyInventory ࡇ,List<MyInventoryItem>װ){ˈ=ࡆ;ˉ=ࡇ;ࡅ=new г(ˉ,װ,З.Ɵ,null,null);}public bool ј=>(
double)ˈ.FilledRatio>0.0;public bool љ(bool Ǳ){var Ӧ=(double)ˈ.FilledRatio;if(!Ǳ)ˈ.RefillBottles();return(double)ˈ.FilledRatio
<Ӧ;}public æ ћ=>ࡅ;public Ŏ њ=>this;public IEnumerable<string>ȧ=>פ;public bool Ȩ=>false;public int h=>0;public bool ظ=>
true;public string ȩ=>ˈ.CustomName;public IMyInventory Ȱ=>ˉ;public bool ʈ(MyItemType ʄ)=>ј&&ȵ.ҋ(ʄ.TypeId)&&ˉ.CanItemsBeAdded
(1,ʄ);public MyFixedPoint?ج(MyInventoryItem ȴ)=>null;public void ص(double Ȼ,bool Ѷ){}}struct ƅ{public IMyTerminalBlock ʤ;
public IMyInventory Ȱ;public string ȹ;public bool е,Ƚ;}class ȟ{public IMyTerminalBlock ʻ,ʼ,ʽ;public List<ſ>ȣ=new List<ſ>(),ʿ=
new List<ſ>();public List<Ŀ>ɚ=new List<Ŀ>();public List<ƅ>ȫ=new List<ƅ>(),ʾ=new List<ƅ>();public List<IMyLightingBlock>ˀ=
new List<IMyLightingBlock>();public List<IMyGasTank>ʁ=new List<IMyGasTank>();}class Ŗ{public Func<bool>Ɲ=()=>false;ȟ ǌ=new
ȟ();IList<IMyTerminalBlock>ࡈ;â ã;int ؠ;public ȟ ə=>ǌ;public void Ȣ(IList<IMyTerminalBlock>ࡉ,â ࡊ){ǌ=new ȟ();ࡈ=ࡉ;ã=ࡊ;ؠ=0;}
public void Ƹ(){ǌ=new ȟ();ࡈ=null;ؠ=0;}public bool Ǽ(int ࡋ){if(ࡈ==null)return false;var ȥ=ࡈ.Count;var ࡌ=0;while(ؠ<ȥ){if(ࡋ>0&&ࡌ
>=ࡋ||Ɲ())return true;ȅ.ࡍ(ࡈ[ؠ],ã,ǌ);ؠ++;ࡌ++;}return false;}}static class ȅ{public static void ࡍ(IMyTerminalBlock ʳ,â ã,ȟ ǌ)
{if(ʳ==null)return;var ǝ=ã.ͷ(ʳ.CubeGrid);if(ǝ<0||!ã.օ(ʳ))return;var ո=ǝ==0;var ࠅ=վ.տ(ʳ.CustomName);if(ո){if(ࠅ.ࡎ){var ϳ=ʳ
as IMyLightingBlock;if(ϳ!=null)ǌ.ˀ.Ɨ(ϳ);else if(ǌ.ʻ==null)ǌ.ʻ=ʳ;}if(ࠅ.ࡏ&&ǌ.ʼ==null)ǌ.ʼ=ʳ;if(ࠅ.ࡐ&&ǌ.ʽ==null)ǌ.ʽ=ʳ;}if(ࠅ.ࡑ)
return;if(!ʳ.HasInventory){if(ࠅ.А)ǌ.ʾ.Ɨ(new ƅ{ʤ=ʳ,ȹ=ࠅ.ê??"",Ƚ=!ո});else if(ࠅ.ࡒ&&ո)ǌ.ʿ.Ɨ(new ſ(ʳ,null,ࠅ));return;}var ˉ=ʳ.
GetInventory(0);if(ˉ==null)return;if(ʳ is IMyUserControllableGun||ʳ is IMyParachute||ʳ is IMyShipWelder)return;if(ʳ is IMyGasTank){
if(ո)ǌ.ʁ.Ɨ((IMyGasTank)ʳ);return;}var ژ=Ќ.ȳ(ʳ);if(!ո&&(ژ==Д.Й&&!ã.ª||ژ==Д.ږ&&!ã.z||ژ<Д.Й&&!ࠅ.А&&ã.ք(ǝ)))return;var ԧ=ژ==Д.
ږ?ʳ.GetInventory(1):null;ǌ.ɚ.Ɨ(new Ŀ{ʤ=ʳ,Д=ژ,ʟ=ˉ,ʠ=ԧ,ê=ࠅ.А?(ࠅ.ê??""):null,Х=ǝ,н=ࠅ.Ȩ&&ո&&!ࠅ.А,Ц=ࠅ.ࡓ?D.B:ࠅ.ࡔ?D.C:D.A});if(ࠅ
.А)ǌ.ȫ.Ɨ(new ƅ{ʤ=ʳ,Ȱ=ˉ,ȹ=ࠅ.ê??"",е=ࠅ.ࡒ,Ƚ=!ո});else if(ࠅ.ࡒ&&ո)ǌ.ȣ.Ɨ(new ſ(ʳ,ˉ,ࠅ));}}static class ࡘ{public static void ȡ<ѐ>
(this List<ѐ>ࡕ)=>ࡕ.Clear();public static void ȡ<ࡖ,ࡗ>(this Dictionary<ࡖ,ࡗ>Ѿ)=>Ѿ.Clear();public static void ȡ<ѐ>(this
HashSet<ѐ>ɻ)=>ɻ.Clear();public static StringBuilder ȡ(this StringBuilder β)=>β.Clear();public static bool ʢ<ࡖ,ࡗ>(this
Dictionary<ࡖ,ࡗ>Ѿ,ࡖ ɜ,out ࡗ γ)=>Ѿ.TryGetValue(ɜ,out γ);public static StringBuilder ϡ(this StringBuilder β,string ɻ)=>β.Append(ɻ);
public static StringBuilder ϡ(this StringBuilder β,char Α)=>β.Append(Α);public static StringBuilder ϡ(this StringBuilder β,int
Δ)=>β.Append(Δ);public static StringBuilder ڴ(this StringBuilder β,string ɻ=null)=>β.AppendLine(ɻ);public static bool ܭ(
this string ю,string β)=>string.Equals(ю,β,StringComparison.OrdinalIgnoreCase);public static bool Ϋ(this string ɻ,string Ӿ)
=>ɻ.StartsWith(Ӿ,StringComparison.Ordinal);public static bool ό(this string ɻ,string Ӿ)=>ɻ.StartsWith(Ӿ,StringComparison.
OrdinalIgnoreCase);public static bool Ն(this string ɻ,string Ӿ)=>ɻ.EndsWith(Ӿ,StringComparison.Ordinal);public static void ϛ(this List<
string>ࡕ)=>ࡕ.Sort(StringComparer.Ordinal);public static void Ɨ<ѐ>(this List<ѐ>ࡕ,ѐ γ)=>ࡕ.Add(γ);public static bool Ɨ<ѐ>(this
HashSet<ѐ>ࡕ,ѐ γ)=>ࡕ.Add(γ);public static string ύ(this string ɻ,int Δ)=>ɻ.Substring(Δ);public static string ύ(this string ɻ,int
Δ,int Ȟ)=>ɻ.Substring(Δ,Ȟ);}interface æ{void Ҋ();int ɕ{get;}string ء(int ؠ);string Ҍ(int ؠ);double آ(int ؠ);bool ا(int ؠ)
;bool ب{get;}bool ت(Ŏ ة);bool Ҏ(int ؠ,Ŏ ʇ);void ҏ(int ؠ,Ŏ ʇ);ѵ Ȫ(bool Ǳ);}enum ѵ{Ȇ,ز,ط,ض}struct Ɖ{public string ː,ȵ;}
class ǹ:Ɋ{const int ќ=-1;List<æ>Ѡ;Ľ ࢠ;readonly int ѡ,ࢢ;List<string>ࢣ;List<Ɖ>ࢤ;int ڊ,Ѥ=ќ,ࢥ,ࢦ,ࢧ,ࢨ;bool Ց,ѯ;string ࢩ,ࢪ;List<Ŏ>ࢫ;
public bool Đ;public Func<bool>Ɲ=()=>false;public ǹ(List<æ>Ѡ,Ľ ࢠ,int ѳ,int ࢬ,List<string>ऄ,List<Ɖ>अ){this.Ѡ=Ѡ;this.ࢠ=ࢠ;ѡ=ѳ>0?ѳ
:int.MaxValue;ࢢ=Ѡ!=null&&ࢬ>0&&ࢬ<Ѡ.Count?ࢬ:0;ࢣ=ऄ;ࢤ=अ;}public bool ɏ=>Ѡ==null||ڊ>=Ѡ.Count||Ց&&!ѯ;public void ǻ()=>Ց=true;
public int ˋ=>ڊ;public int ˎ=>Ѡ==null||ڊ>=Ѡ.Count?ࢢ:Ƙ;int Ƙ=>(ࢢ+ڊ)%Ѡ.Count;public Ƣ Ǽ(){if(ࢠ==null||Ѡ==null)return Ƣ.Ѵ;if(ѯ){ѯ
=false;var आ=Ѡ[Ƙ].Ȫ(false);if(आ==ѵ.Ȇ){if(++ࢥ<ࢦ)return Ƣ.Ȇ;ʣ();if(Ѥ<0)ڏ();return Ƣ.Ȇ;}ࢥ=0;if(आ==ѵ.ز){ࢧ=0;return Ƣ.Ȉ;}if(आ
==ѵ.ض)इ(ࢩ,ࢪ);ࢧ=ࢨ+1;return Ƣ.Ȉ;}if(Ց)return Ƣ.Ѵ;var Ҁ=0;while(ڊ<Ѡ.Count){var ҁ=Ѡ[Ƙ];if(ҁ==null){ڏ();continue;}ҁ.Ҋ();var Ȟ=ҁ
.ɕ;if(Ѥ<0||Ѥ>=Ȟ){Ѥ=Ȟ-1;ࢥ=0;ࢧ=0;}while(Ѥ>=0){if(Ҁ>=ѡ||Ɲ())return Ƣ.ѹ;var Δ=Ѥ;Ҁ++;if(!ҁ.ا(Δ)&&!Đ){ʣ();continue;}var Ơ=ҁ.ء(Δ
);var ڣ=ࢠ.ʅ(Ơ,ȵ.ʆ(ҁ.Ҍ(Δ)));if(!ࢠ.ߥ(Ơ))ई(Ơ);if(ڣ.Count==0){ʣ();continue;}var Ͳ=उ(ҁ,Δ,ڣ,ࢧ);if(Đ){var غ=ऊ(ҁ,ڣ);if(غ!=null)ࢠ.
ߤ(غ,Ơ);ѿ(ҁ,Δ,ڣ);Ҁ+=ڣ.Count;ʣ();continue;}if(Ͳ<0){ʣ();continue;}var ʇ=ڣ[Ͳ];if(ҁ.ب&&!ʇ.ظ){ʣ();continue;}var ո=ʇ.ظ?null:ऊ(ҁ,
ڣ);if(ո!=null&&(!ࢠ.ߤ(ո,Ơ)||ࢠ.ߤ(ʇ,Ơ))){ʣ();continue;}ࢦ=ڣ.Count;ࢨ=Ͳ;ࢩ=ʇ.ȩ;ࢪ=Ơ;ҁ.ҏ(Δ,ʇ);ѯ=true;return Ƣ.Ȍ;}ڏ();Ҁ++;if(Ҁ>=ѡ||
Ɲ())return Ƣ.ѹ;}return Ƣ.Ѵ;}void ѿ(æ ҁ,int ؠ,List<Ŏ>ڣ){if(ࢫ==null)ࢫ=new List<Ŏ>();foreach(var ҍ in ڣ){if(ࢫ.Contains(ҍ))
continue;ࢫ.Ɨ(ҍ);ҁ.ҏ(ؠ,ҍ);ҁ.Ȫ(true);}}void ڏ(){ڊ++;Ѥ=ќ;ࢥ=0;ࢧ=0;}void ʣ(){Ѥ--;ࢥ=0;ࢧ=0;}static int उ(æ ҁ,int ؠ,List<Ŏ>ڣ,int ٱ){for(
var ҍ=ٱ;ҍ<ڣ.Count;ҍ++)if(ҁ.Ҏ(ؠ,ڣ[ҍ]))return ҍ;return-1;}void इ(string ʇ,string Ϟ){foreach(var ˏ in ࢤ)if(ˏ.ː==ʇ&&ˏ.ȵ==Ϟ)
return;ࢤ.Ɨ(new Ɖ{ː=ʇ,ȵ=Ϟ});}void ई(string Ϟ){foreach(var Α in ࢣ)if(Α==Ϟ)return;ࢣ.Ɨ(Ϟ);}static Ŏ ऊ(æ ҁ,List<Ŏ>ڣ){foreach(var ҍ
in ڣ)if(!ҍ.ظ&&ҁ.ت(ҍ))return ҍ;return null;}}class ĸ{List<string>Ҫ=new List<string>();Ŭ ऋ;static string[]Ӈ={
": no Main assembler",": Main assembler off",": Main assembler disassembling",": no assembler"};public ĸ(Action<string>ڲ){ऋ=new Ŭ(ڲ);}public
List<string>ƙ=>Ҫ;public List<string>ƚ=>ऋ.Ƙ;public void ɲ(Č ऌ,Ē ऍ,Ĕ ĕ,Ė ӿ,Ě ސ,Ę ऎ){Ҫ.ȡ();ऋ.Ȣ();foreach(var ю in ऌ.ƙ){if(ю.ɹ==
ɶ.ɷ)Ҫ.Ɨ("crafting "+ю.ɿ+" +"+ю.ɾ);else if(ю.ɹ==ɶ.Ҧ)Ҫ.Ɨ("disassembling "+ю.ɿ+" "+ю.ɾ);}foreach(var Ƿ in ऍ.ޑ)Ҫ.Ɨ(
"refining "+Ƿ.ɫ+" for "+Ƿ.ɩ);foreach(var Ⱥ in ऌ.ɯ)if(!ĕ.ԟ(Ⱥ))ऋ.Ɨ("craft "+Ⱥ+": no blueprint");ऋ.Ɨ(ӿ.Զ);foreach(var ɂ in ऎ.ы)ऋ.Ɨ(ɂ);
for(var Ԅ=0;Ԅ<ऌ.Ӈ.Length;Ԅ++)if(ऎ.ы.Count==0||Ԅ%Č.ӌ!=Č.ӈ)foreach(var Ⱥ in ऌ.Ӈ[Ԅ])ऋ.Ɨ(Ԅ<Č.ӌ?"craft "+Ⱥ+Ӈ[Ԅ]:"disassemble "+Ⱥ
+(Ԅ==Č.ӌ+Č.Ӌ?": no free assembler":Ӈ[Ԅ-Č.ӌ]));foreach(var Ⱥ in ऌ.Ӎ)ऋ.Ɨ("craft "+Ⱥ+": disassembly queued");foreach(var Ⱥ
in ऌ.ӎ)ऋ.Ɨ("disassemble "+Ⱥ+": assembly queued");ऋ.Ɨ(ऌ.ӏ);foreach(var Ⱥ in ऍ.ɪ)if(!ސ.ɧ||ސ.ɫ!=Ⱥ)ऋ.Ɨ("refine "+Ⱥ+
": yield unknown");ऋ.Ɨ(ސ.Զ);foreach(var ɂ in ऍ.ʫ)ऋ.Ɨ(ɂ);ऋ.Ȫ();}}class Ƒ{public string ȩ;public bool Ё,ϸ,Ѐ;public double Ђ,ϵ,Ϸ;public Ƒ(
string ˤ){ȩ=ˤ;}}static class ϣ{const int ए=10,ऐ=15;const char ऑ='█',ȡ='░';public static void ϝ(StringBuilder ъ,string ݦ,string
ݧ,string ऒ,string ओ,List<Ƒ>ڢ,List<Ƒ>औ,List<List<string>>क,int ё=-1,bool ښ=false,int ख=0){ъ.ȡ();ъ.ϡ("SHEPHERD ").ϡ(ݦ).ϡ(
" · ").ڴ(ऒ);ъ.ڴ(ݧ);ъ.ڴ(ओ);if(ё>=0)ъ.ϡ(ё).ϡ(ё==1?" Assembler Controlled":" Assemblers Controlled").ڴ(ښ?", one disassembling":
"");if(ڢ!=null)foreach(var ǃ in ڢ){ъ.ϡ(ग(ǃ.ȩ));if(!ǃ.Ё){ъ.ڴ("──no route──");continue;}if(ǃ.Ѐ){ъ.ڴ("──catch-all──");
continue;}घ(ъ,ǃ.Ђ,false);ъ.ڴ();}if(औ!=null&&औ.Count>0){for(var Δ=0;Δ<ऐ+ए;Δ++)ъ.ϡ('─');ъ.ڴ();foreach(var Ƿ in औ){ъ.ϡ(ग(Ƿ.ȩ));if(!
Ƿ.Ё){ъ.ڴ("──all──");continue;}घ(ъ,Ƿ.Ђ,true);ъ.ڴ();}}for(var Δ=0;Δ<ऐ+ए;Δ++)ъ.ϡ('─');ъ.ڴ();if(क!=null)foreach(var ʳ in क)
foreach(var ɂ in ʳ)ङ(ъ,ɂ,ख);}static void ङ(StringBuilder ъ,string ɂ,int च){var छ="";while(च>2&&छ.Length+ɂ.Length>च){var ࡀ=च-छ.
Length;var ज=ɂ.LastIndexOf(' ',ࡀ);if(ज<1)ज=ࡀ;ъ.ϡ(छ).ڴ(ɂ.ύ(0,ज));ɂ=ɂ.ύ(ज).TrimStart();छ="  ";}ъ.ϡ(छ).ڴ(ɂ);}static void घ(
StringBuilder ъ,double Ѕ,bool झ){var ञ=Ѕ<0.0?0.0:Ѕ>1.0?1.0:Ѕ;var ω=(int)(ञ*ए+0.5);for(var Δ=0;Δ<ए;Δ++)ъ.ϡ(Δ<ω?ऑ:ȡ);var ट=झ?(Ѕ<0.0?0.0
:Ѕ):ञ;var Ъ=(int)(ट*100.0+0.5);ъ.ϡ(' ').ϡ(Ъ).ϡ('%');}static string ग(string ˤ){if(ˤ==null)ˤ="";return ˤ.Length>=ऐ?ˤ+" ":ˤ
.PadRight(ऐ);}}static class Ϝ{static List<string>Ԡ=new List<string>(),ϒ=new List<string>();static List<double>ठ=new List<
double>();static Dictionary<string,int>ड=new Dictionary<string,int>();static List<int>ࠈ=new List<int>(),ढ=new List<int>(),ߙ=
new List<int>();public static void ϝ(StringBuilder ъ,ê Ȭ){var ण=Ȭ.Ϗ>0;Ԡ.ȡ();if(ण)Ԡ.AddRange(Ȭ.ڀ.Keys);else Ԡ.AddRange(Ȭ.ߏ.
Keys);ठ.ȡ();foreach(var Ⱥ in Ԡ)ठ.Ɨ(Ȭ.ɕ(Ⱥ));double ڥ;ъ.ϡ(Ȭ.ȩ.Length==0?"(default)":Ȭ.ȩ).ϡ(" · ").ڴ(Ȭ.Ϡ==0?"no container":!ण?
"no quotas":Ȭ.І(out ڥ)?(int)(ڥ*100.0+0.5)+"%":"all");Ɂ(ъ,ण?Ȭ:null);}public static void ϝ(StringBuilder ъ,string Ϟ,List<string>Ə,
List<string>ߍ,Ĉ Ӑ){if(ъ.Length>0)ъ.ڴ();Ԡ.ȡ();ठ.ȡ();for(var Δ=0;Δ<Ə.Count;Δ++){if(Ϟ!=null&&ߍ[Δ]!=Ϟ)continue;var Ȼ=Ϟ==null?Ӑ.ٳ
(Ə[Δ]):Ӑ.ٲ(Ə[Δ]);if(Ȼ>0){Ԡ.Ɨ(Ə[Δ]);ठ.Ɨ(Ȼ);}}ъ.ϡ(Ϟ??"catch-all").ϡ(" · ").ڴ(Ԡ.Count==0?"empty":Ԡ.Count+" items");Ɂ(ъ,null)
;}static void Ɂ(StringBuilder ъ,ê ߋ){var च=0;var त=0;ϒ.ȡ();for(var Δ=0;Δ<Ԡ.Count;Δ++){if(ȩ(Ԡ[Δ]).Length>च)च=ȩ(Ԡ[Δ]).
Length;Φ Χ;var Ԇ=ɾ(ठ[Δ]);if(ߋ!=null&&ߋ.أ(Ԡ[Δ],out Χ))Ԇ+="/"+Χ.ݢ();ϒ.Ɨ(Ԇ);if(Ԇ.Length>त)त=Ԇ.Length;}ड.ȡ();ࠈ.ȡ();ढ.ȡ();ߙ.ȡ();
foreach(var Ⱥ in Ԡ){var ʄ=ݔ(Ⱥ);int փ;if(!ड.ʢ(ʄ,out փ)){ड[ʄ]=փ=ढ.Count;ढ.Ɨ(0);}ढ[փ]++;ࠈ.Ɨ(փ);ߙ.Ɨ(0);}for(int փ=0,ǝ=0;փ<ढ.Count;փ
++){var Α=ढ[փ];ढ[փ]=ǝ;ǝ+=Α;}for(var Δ=0;Δ<Ԡ.Count;Δ++)ߙ[ढ[ࠈ[Δ]]++]=Δ;for(var Ȟ=0;Ȟ<ߙ.Count;Ȟ++){var थ=ߙ[Ȟ];var Ⱥ=Ԡ[थ];if(Ȟ
==0||ࠈ[थ]!=ࠈ[ߙ[Ȟ-1]])ъ.ڴ(ݔ(Ⱥ));ъ.ϡ(' ').ϡ(ȩ(Ⱥ).PadRight(च)).ϡ("  ").ϡ(ϒ[थ]);Φ Χ;if(ߋ!=null&&ߋ.أ(Ⱥ,out Χ)&&Χ.ά!=έ.Ɵ&&Χ.ː>0)
ъ.Append(' ',त-ϒ[थ].Length).ϡ(((int)(ठ[थ]/Χ.ː*100.0+0.5)+"%").PadLeft(6));ъ.ڴ();}}static string ȩ(string Ⱥ)=>Ⱥ.ύ(Ⱥ.
IndexOf('/')+1);static string ݔ(string Ⱥ){var Ҟ=Ⱥ.IndexOf('/');return Ҟ<0?"":Ⱥ.ύ(0,Ҟ);}public static string ɾ(double γ)=>γ>=1e4
?(γ/1e3).ToString("0.#")+"k":γ.ToString("0.#");}class ࠄ{public bool द,ࡎ,ࡏ,ࡐ,ࡑ,ր,ࡓ,ࡔ,ࡒ,Ȩ,А;public string ê;public int h;
public List<string>ƞ=new List<string>();}static class վ{const string ध="SHEPHERD";static ࠄ A=new ࠄ();public static ࠄ տ(string
ݧ){if(string.IsNullOrEmpty(ݧ)||ݧ.IndexOf('[')<0)return A;var ࡁ=new ࠄ();var Δ=0;while(Δ<ݧ.Length){var न=ݧ.IndexOf('[',Δ);
if(न<0)break;var ऩ=ݧ.IndexOf(']',न+1);if(ऩ<0)break;Ƀ(ࡁ,ݧ.ύ(न+1,ऩ-न-1));Δ=ऩ+1;}return ࡁ.द?ࡁ:A;}static void Ƀ(ࠄ ࡁ,string प){
if(!प.ό(ध))return;var फ=प.ύ(ध.Length);if(फ.Length==0){ࡁ.द=true;ࡁ.ࡎ=true;return;}var ब=फ[0];if(ब==':'){ࡁ.द=true;ࡁ.ࡒ=true;भ(
ࡁ,फ.ύ(1));}else if(ब=='-'){var ã=फ.ύ(1);if(ã.ܭ("Off")){ࡁ.द=true;ࡁ.ࡑ=true;}else if(ã.ܭ("Split")){ࡁ.द=true;ࡁ.ր=true;}else
if(ã.ܭ("Main")){ࡁ.द=true;ࡁ.ࡓ=true;}else if(ã.ܭ("Coop")){ࡁ.द=true;ࡁ.ࡔ=true;}else if(ã.ܭ("DEBUG")){ࡁ.द=true;ࡁ.ࡏ=true;}else
if(ã.ܭ("LOG")){ࡁ.द=true;ࡁ.ࡐ=true;}else if(ã.ό("RESERVE")){var ώ=ã.ύ("RESERVE".Length);if(ώ.Length==0){ࡁ.द=true;ࡁ.А=true;ࡁ.
ê="";}else if(ώ[0]==':'){ࡁ.द=true;ࡁ.А=true;ࡁ.ê=ώ.ύ(1);}}}}static void भ(ࠄ ࡁ,string म){var य=म.LastIndexOf(':');if(य>=0){
int ז;if(र(म.ύ(य+1),out ז)){ࡁ.h=ז;म=म.ύ(0,य);}}foreach(var ऱ in म.Split(',')){var Ȥ=ऱ.Trim();if(Ȥ.Length==0)continue;if(Ȥ==
"*"){ࡁ.Ȩ=true;continue;}ࡁ.ƞ.Ɨ(Ȥ);}}static bool र(string ल,out int ҡ){ҡ=0;var ɻ=ल.Trim();if(ɻ.Length<2||ɻ[0]!='#')return
false;return int.TryParse(ɻ.ύ(1),out ҡ);}