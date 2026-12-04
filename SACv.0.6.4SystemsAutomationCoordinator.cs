// SAC Systems Automation Coordinator
// -----------
// 
const string A="0.6.5.3",B="MyObjectBuilder_BlueprintDefinition/",C="MAINTENANCE",D=
"Uranium,Platinum,Cobalt,Gold,Silver,Nickel,Magnesium,Silicon,Iron,Scrap,Stone",E="[Ores]",F="[Ingots]",G="[Components]",H="[Ammo]",I="[Tools]",J="[Bottles]",K="[Seeds]",L="[Consumables]",M="[MISC]",
N="[Hidden]",O="[Locked]",P="[STOCK]",Q="[SAC STOCK]",R="[/SAC STOCK]",S="[SAC SETTINGS]",U="[/SAC SETTINGS]",V=
"[SAC RESERVE]",W="[/SAC RESERVE]",Z="[SAC UNKNOWN ITEMS]",d="[/SAC UNKNOWN ITEMS]",e="[SAC BLUEPRINTS]",f="[/SAC BLUEPRINTS]";const
int g=3,h=24;const double k=0.35,l=30.0;Dictionary<string,List<IMyInventory>>m=new Dictionary<string,List<IMyInventory>>();
List<IMyTerminalBlock>u=new List<IMyTerminalBlock>();List<IMyShipConnector>x=new List<IMyShipConnector>();List<IMyAssembler>
z=new List<IMyAssembler>();List<IMyRefinery>ª=new List<IMyRefinery>();int µ=0,º=0,À=0,Á=0,Â=-1,Ã=-1;bool Ä=false,Å=false;
string Æ="Not observed yet",Ç="none",È="none";DateTime É=DateTime.MinValue,Ê=DateTime.MinValue,Ë=DateTime.MinValue,Ì=DateTime.
MinValue;static string[]Í={"Uranium","Platinum","Cobalt","Gold","Silver","Nickel","Magnesium","Silicon","Iron","Scrap","Stone"};
List<string>Î=new List<string>(Í);class Ô{public int Ï;public long Ð,Ñ;public uint Ò;public MyItemType Ó;}Queue<Ô>Õ=new
Queue<Ô>();bool Ö=false,Ø=false,Ù=false,Ú=false;List<IMyAssembler>Û=new List<IMyAssembler>(),Ü=new List<IMyAssembler>();List<
IMyReactor>Ý=new List<IMyReactor>();int Þ=0;decimal ß=100m,à=25m,á=15m;DateTime â=DateTime.MinValue;readonly MyItemType ã=
MyItemType.MakeIngot("Uranium");class è{public MyItemType Ó;public MyFixedPoint ä,å,æ;public bool ç;}class í{public long é;public
MyDefinitionId ê;public MyItemType Ó;public MyFixedPoint ë;public bool ì;}Queue<í>î=new Queue<í>();class ò{public MyItemType Ó;public
MyDefinitionId ê;public MyFixedPoint ï;public int ð,ñ;}List<ò>ó=new List<ò>();int ô=0,õ=0,ö=0,ø=0,ù=0,ú=0,û=0,ü=0,ý=0,þ=0,ÿ=1,Ā,ā,Ă=0;
HashSet<long>ă=new HashSet<long>(),Ą=new HashSet<long>();bool ą=false,Ć=false,ć=false,Ĉ=false,ĉ=false;long Ċ=0,ċ=0;
MyDefinitionId Č,č;MyFixedPoint Ď=(MyFixedPoint)0,ď=(MyFixedPoint)0;Dictionary<MyItemType,MyFixedPoint>Đ=new Dictionary<MyItemType,
MyFixedPoint>();List<è>đ=new List<è>();Dictionary<long,MyShipConnectorStatus>Ē=new Dictionary<long,MyShipConnectorStatus>(),ē=new
Dictionary<long,MyShipConnectorStatus>();Dictionary<long,long>Ĕ=new Dictionary<long,long>(),ĕ=new Dictionary<long,long>();const
double Ė=3.0;const int ė=4,Ę=8,ę=2;DateTime Ě=DateTime.MinValue;string ě="",Ĝ="",ĝ="",Ğ="",ğ="none";Dictionary<long,int>Ġ=new
Dictionary<long,int>();Dictionary<long,string>ġ=new Dictionary<long,string>();Queue<IMyTerminalBlock>Ģ=new Queue<IMyTerminalBlock>
();List<IMyShipConnector>ģ=new List<IMyShipConnector>();int Ĥ=0;class ħ{public long Ñ;public int ĥ;public uint Ò;public
MyItemType Ó;public string Ħ;}Queue<ħ>Ĩ=new Queue<ħ>();HashSet<string>ĩ=new HashSet<string>();class Ī{public MyItemType Ó;public
MyFixedPoint å;}class Ĭ{public long ī;public MyItemType Ó;public MyFixedPoint å;}List<IMyCargoContainer>ĭ=new List<IMyCargoContainer
>();Queue<Ĭ>Į=new Queue<Ĭ>();HashSet<string>į=new HashSet<string>(),İ=new HashSet<string>(StringComparer.
OrdinalIgnoreCase),ı=new HashSet<string>(StringComparer.OrdinalIgnoreCase);Dictionary<string,MyItemType>Ĳ=new Dictionary<string,
MyItemType>();Dictionary<string,string>ĳ=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);bool Ĵ=false,ĵ=false,Ķ=
false,ķ=false;int ĸ=0,Ĺ=0,ĺ=0,Ļ=0,ļ=0;Dictionary<string,MyDefinitionId>Ľ=new Dictionary<string,MyDefinitionId>(StringComparer
.OrdinalIgnoreCase);string ľ="STARTING",Ŀ="Boot",ŀ="",Ł="";class ņ{public IMyTextSurface ł;public long Ń;public string ń;
public int Ņ;}List<ņ>Ň=new List<ņ>();bool ň;enum Ř{ŉ,Ŋ,ŋ,Ō,ō,Ŏ,ŏ,Ő,ő,Œ,œ,Ŕ,ŕ,Ŗ,ŗ}Ř ř=Ř.ŉ;int Ś=0,ś=0,Ŝ=0;bool ŝ=false;string Ş
="";string[]ş={"Ore","Ingot","Component","Ammo","Tool","Bottle","Seed","Consumable","Misc","Ignore","REMOVE ASSIGNMENT",
"CANCEL"};DateTime Š=DateTime.UtcNow;const double š=300.0;class ť{public IMyTerminalBlock Ţ;public int ĥ;public uint ţ,Ť;public
MyItemType Ó;}List<ť>Ŧ=new List<ť>();bool ŧ=false,Ũ=false,ũ=false;int Ū=0,ū=0,Ŭ=0,ŭ=0,Ů=0;class ų{public IMyInventory ů;public
string Ű,ű;public int Ų;}List<ų>Ŵ=new List<ų>();List<IMyTerminalBlock>ŵ=new List<IMyTerminalBlock>(),Ŷ=new List<
IMyTerminalBlock>();List<List<int>>ŷ=new List<List<int>>(),Ÿ=new List<List<int>>();DateTime Ź=DateTime.MinValue;bool[]ź=new bool[0];int
Ż=0,ż=0,Ž=0,ž=0,ſ=0,ƀ=0,Ɓ=-1,Ƃ=-1,ƃ=0,Ƅ=0,ƅ=-1,Ɔ=0,Ƈ=0,ƈ=0,Ɖ=-1;bool Ɗ=false,Ƌ=false,ƌ=false,ƍ=false,Ǝ=false,Ə=false,Ɛ=
false,Ƒ=false,ƒ=false,Ɠ=false,Ɣ=false;const string ƕ="[SAC CONVEYOR EXCLUSIONS]",Ɩ="[/SAC CONVEYOR EXCLUSIONS]";HashSet<
string>Ɨ=new HashSet<string>(StringComparer.Ordinal);List<string>Ƙ=new List<string>();bool ƙ=false;bool ƚ=false;decimal ƛ=0m,Ɯ
=0m,Ɲ=0m,ƞ=0m,Ɵ=0m,Ơ=0m;MyItemType ơ,Ƣ;string ƣ="",Ƥ="";Color ƥ=new Color(8,12,16);Color Ʀ=new Color(20,28,36),Ƨ=new
Color(235,240,245),ƨ=new Color(125,135,145),Ʃ=new Color(45,95,135);readonly Color ƪ=new Color(70,210,120),ƫ=new Color(240,180
,60),Ƭ=new Color(235,75,75);int ƭ;string[]Ʈ={"Classic","Terminal","Amethyst","Ember","Crimson"};static int[]Ư={0x0C1620,
0x192938,0xE4EEF7,0x96AFC2,0x27526F,0x0C1913,0x193326,0xDEF3E5,0x92B99F,0x255D3D,0x171125,0x302345,0xECE1F8,0xB49DCF,0x5B3E83,
0x281C14,0x453021,0xF4E4D0,0xBDA18A,0x774C2B,0x141416,0x292326,0xF4E8E8,0xB8A4A8,0x623039};Color Ʊ(int ư)=>new Color((ư>>16)&255
,(ư>>8)&255,ư&255);void Ƴ(){int Ʋ=Math.Max(0,Math.Min(4,ƭ))*5;ƥ=Ʊ(Ư[Ʋ]);Ʀ=Ʊ(Ư[Ʋ+1]);Ƨ=Ʊ(Ư[Ʋ+2]);ƨ=Ʊ(Ư[Ʋ+3]);Ʃ=Ʊ(Ư[Ʋ+4]);}
Program
(){Runtime.UpdateFrequency=UpdateFrequency.Update100;ƴ();Ƶ();ƶ();Ʒ();Ƹ();ƹ("startup");}void ƴ(){m.Clear();m["Ore"]=new
List<IMyInventory>();m["Ingot"]=new List<IMyInventory>();m["Component"]=new List<IMyInventory>();m["Ammo"]=new List<
IMyInventory>();m["Tool"]=new List<IMyInventory>();m["Bottle"]=new List<IMyInventory>();m["Seed"]=new List<IMyInventory>();m[
"Consumable"]=new List<IMyInventory>();m["Misc"]=new List<IMyInventory>();}void ǂ(){int ƺ=Ă;Ă++;if(Ă>=Ę)Ă=0;switch(ƺ){case 0:ğ=
"cargo";ƻ();break;case 1:ğ="STOCK";Ƽ();break;case 2:ğ="assembler output";ƽ();break;case 3:ğ="assembler input";ƾ();break;case 4:
ğ="item learning";ƿ();break;case 5:ğ="blueprint learning";ǀ();break;case 6:ğ="reserve";if(Ù)ǁ();break;case 7:ğ="refinery"
;break;}}void ǃ(){for(int Ʋ=0;Ʋ<ę;Ʋ++)ǂ();}bool Ǆ()=>ƚ||Ɣ||Ĵ||ķ||ĵ||Ķ||ƍ;void ǒ(){for(int ǅ=0;ǅ<7;ǅ++){int ƺ=ā;ā=(ā+1)%7;
switch(ƺ){case 0:if(ƍ){ǆ();ƍ=false;Ŀ="Exclusions saved";return;}break;case 1:if(ƚ){Ǉ();ƚ=false;ľ=C;Ŀ="Updated SAC settings";
return;}break;case 2:if(Ɣ){ǈ();Ɣ=false;ľ=C;Ŀ="Reserve updated";đ=ǉ(true);Ǌ(đ);ǋ();return;}break;case 3:if(Ĵ){ǌ();ľ=C;Ŀ=
"Unknown items updated";return;}break;case 4:if(ķ){Ǎ();ľ=C;Ŀ="Blueprints updated";return;}break;case 5:if(ĵ){while(ĸ<ĭ.Count){IMyCargoContainer
ǎ=ĭ[ĸ];ĸ++;if(ǎ==null||ǎ.Closed||!Ǐ(ǎ,P))continue;ǐ(ǎ);ľ=C;Ŀ="STOCK updated: "+ǎ.CustomName;return;}ĵ=false;ĸ=0;return;}
break;case 6:if(Ķ){Ǒ();Ķ=false;ľ=C;Ŀ="RESERVE updated";return;}break;}}}void
 Main
(string Ǔ,UpdateType ǔ){if(!string.IsNullOrWhiteSpace(Ǔ)){string Ǖ=Ǔ.Trim().ToLowerInvariant();if(Ǖ=="up"||Ǖ=="down"||Ǖ==
"action"){ǖ(Ǖ);}else if(Ǖ=="rescan"){ƹ("manual");þ=g-1;}}ļ=0;ć=false;if(!ƚ)Ʒ();if(!Ù)Ǘ();ǘ();if(ƚ||Ɣ){ā=ƚ?1:2;ǒ();Ǚ();return;}if
(Ģ.Count>0){ǚ();Ǜ();Ǚ();return;}if(Ĉ){if(DateTime.UtcNow>=Ě){string ǜ=ě;Ĉ=false;Ě=DateTime.MinValue;ě="";ƹ(ǜ);Ǜ();}else{ǝ
();ľ="TOPOLOGY SETTLE";Ŀ="Waiting for dock";}Ǚ();return;}Ǟ();if(Ĉ){Ǚ();return;}if(Ģ.Count>0){Ǜ();Ǚ();return;}if(á>0m&&(
DateTime.UtcNow-â).TotalMinutes>=(double)á){ƹ("periodic");Ǜ();Ǚ();return;}ǃ();if(Ä&&!ǟ())Ǡ();if(Ɗ)ǡ();ĉ=Ĩ.Count>0||Į.Count>0||î.
Count>0||ó.Count>0||Õ.Count>0||ŧ||Ǆ();if(!ĉ){þ++;if(þ<g){Ǣ();return;}þ=0;}for(int ǣ=0;ǣ<ÿ&&!ǟ();ǣ++){ć=false;if(!Ǥ())break;}Ǚ
();}bool Ǥ(){for(int ǅ=0;ǅ<14&&!ǟ();ǅ++){int ƺ=Ā;Ā=(Ā+1)%14;switch(ƺ){case 0:if(ŧ){ǥ();return true;}break;case 1:if(Į.
Count>0){Ǧ();return true;}break;case 2:if(Ĩ.Count>0){ǧ();return true;}break;case 3:if(Ö&&Ǩ()){return true;}break;case 4:if(Ø
&&ǩ()){return true;}break;case 5:if(Ä&&Õ.Count>0){Ǫ();return true;}break;case 6:if(Ú&&ǫ()){return true;}break;case 7:if(Ù
&&Ǭ()){return true;}break;case 8:if(Ù&&ǭ()){return true;}break;case 9:if(Ù&&!ą&&Ǯ()){return true;}break;case 10:if(Ù&&!ą&&
ǯ()){return true;}break;case 11:if(Ù&&!ą&&ó.Count>0){ǰ();return true;}break;case 12:if(Ù&&!ą&&î.Count>0){Ǳ();return true;
}break;case 13:if(Ǆ()){ǒ();return true;}break;}}return false;}void Ǚ()=>Ǣ();void ƹ(string ǜ){ľ="DISCOVERY";Ŀ=
"Full block scan: "+ǜ;Ğ=ǜ;â=DateTime.UtcNow;ǲ();u.Clear();x.Clear();z.Clear();ª.Clear();º=0;Õ.Clear();Û.Clear();Ü.Clear();Ý.Clear();Þ=0;Ą.
Clear();ġ.Clear();µ=0;ƴ();Ē.Clear();Ĕ.Clear();Ĩ.Clear();ĩ.Clear();ĭ.Clear();Į.Clear();į.Clear();î.Clear();ó.Clear();ô=0;õ=0;Ĳ
.Clear();Ƶ();ĺ=0;Ļ=0;ø=0;ù=0;ú=0;List<IMyTerminalBlock>ǳ=new List<IMyTerminalBlock>();GridTerminalSystem.GetBlocks(ǳ);Ǵ(ǳ
);ǵ(ǳ);Ģ.Clear();for(int Ʋ=0;Ʋ<ǳ.Count;Ʋ++){IMyTerminalBlock Ƕ=ǳ[Ʋ];if(Ƕ==null||Ƕ.Closed)continue;if(Ƕ.CubeGrid!=null){
long Ƿ=Ƕ.CubeGrid.EntityId;Ą.Add(Ƿ);if(!ġ.ContainsKey(Ƿ))ġ[Ƿ]=Ƕ.CubeGrid.CustomName;}if(Ƕ.CubeGrid!=null&&Ƕ.CubeGrid.
EntityId==Me.CubeGrid.EntityId&&Ƕ is IMyRefinery)µ++;if(Ǹ(Ƕ))Ģ.Enqueue(Ƕ);}ü=Ģ.Count;ý=0;if(ǜ=="console rescan"){ƙ=true;Ǝ=(ü==0)
;ƃ=0;Ƅ=ü;}else if(ƙ&&!Ǝ){ƙ=false;}if(ü==0){ľ="IDLE";Ŀ="No relevant blocks";}}bool Ǹ(IMyTerminalBlock ǹ){if((Ǻ(ǹ)&1)!=0)
return false;return ǹ is IMyCargoContainer||ǹ is IMyShipConnector||ǹ is IMyAssembler||ǹ is IMyRefinery||ǹ is IMyReactor;}void
Ǜ(){ľ="DISCOVERY";int ǻ=0;while(Ģ.Count>0&&ǻ<h&&!ǟ()){IMyTerminalBlock ǹ=Ģ.Dequeue();ý++;if(ƙ&&!Ǝ)ƃ=ý;if(ǹ==null||ǹ.
Closed)continue;Ǽ(ǹ);ǻ++;}if(Ģ.Count==0){if(ƙ&&!Ǝ){ƃ=ý;Ǝ=true;}ľ="IDLE";Ŀ="Discovery complete: "+Ğ+" ("+ý+" relevant blocks)";
ĵ=true;ĸ=0;Ķ=true;ǽ();ģ.Clear();ē.Clear();ĕ.Clear();Ǿ();}else{Ŀ="Scanning blocks "+ý+"/"+ü;}}void Ǵ(List<IMyTerminalBlock
>ǳ){Ġ.Clear();long ǿ=Me.CubeGrid.EntityId;for(int Ʋ=0;Ʋ<ǳ.Count;Ʋ++){IMyShipConnector Ȁ=ǳ[Ʋ]as IMyShipConnector;if(Ȁ==
null||Ȁ.Closed||Ȁ.CubeGrid.EntityId!=ǿ||Ȁ.Status!=MyShipConnectorStatus.Connected)continue;IMyShipConnector ȁ=Ȁ.
OtherConnector;if(ȁ==null||ȁ.CubeGrid==null)continue;long Ȃ=ȁ.CubeGrid.EntityId;if(Ȃ==ǿ)continue;int ȃ=(Ǐ(Ȁ,N)?1:0)|(Ǐ(Ȁ,O)?2:0);if(ȃ
==0)continue;int Ȅ;Ġ.TryGetValue(Ȃ,out Ȅ);Ġ[Ȃ]=Ȅ|ȃ;}}int Ǻ(IMyTerminalBlock ǹ){if(ǹ==null||ǹ.CubeGrid==null)return 0;int ȃ
;return Ġ.TryGetValue(ǹ.CubeGrid.EntityId,out ȃ)?ȃ:0;}void Ǽ(IMyTerminalBlock ǹ){long ȅ=ǹ.CubeGrid.EntityId;Ą.Add(ȅ);if(!
ġ.ContainsKey(ȅ))ġ[ȅ]=ǹ.CubeGrid.CustomName;IMyShipConnector Ȇ=ǹ as IMyShipConnector;if(Ȇ!=null){if(!ȇ(x,Ȇ.EntityId))x.
Add(Ȇ);if(Ȇ.InventoryCount>0&&!Ȉ(Ȇ)&&!ȉ(Ȇ)&&!ȇ(u,Ȇ.EntityId))u.Add(Ȇ);return;}IMyAssembler Ȋ=ǹ as IMyAssembler;if(Ȋ!=null){
if(!ȇ(Ü,Ȋ.EntityId))if(ȋ(Ȋ))Ü.Add(Ȋ);if(Ȋ.CubeGrid.EntityId==Me.CubeGrid.EntityId){if(Ȋ.Mode==MyAssemblerMode.Assembly){if
(!ȇ(z,Ȋ.EntityId))if(ȋ(Ȋ))z.Add(Ȋ);}else if(Ȋ.Mode==MyAssemblerMode.Disassembly){if(!ȇ(Û,Ȋ.EntityId))if(ȋ(Ȋ))Û.Add(Ȋ);}}
return;}IMyRefinery Ȍ=ǹ as IMyRefinery;if(Ȍ!=null){if(Ȍ.CubeGrid.EntityId==Me.CubeGrid.EntityId&&ȋ(Ȍ)&&!ȇ(ª,Ȍ.EntityId))ª.Add(
Ȍ);µ=ª.Count;return;}IMyReactor ȍ=ǹ as IMyReactor;if(ȍ!=null){if(!Ȉ(ȍ)&&!ȉ(ȍ)&&!ȇ(Ý,ȍ.EntityId))Ý.Add(ȍ);return;}
IMyCargoContainer Ȏ=ǹ as IMyCargoContainer;if(Ȏ==null||Ȉ(ǹ))return;if(!ȇ(u,ǹ.EntityId))u.Add(ǹ);if(Ǐ(ǹ,P)&&!ȇ(ĭ,ǹ.EntityId)){ĭ.Add(Ȏ);ǐ(Ȏ
);}if(ǹ.InventoryCount<1)return;IMyInventory ȏ=ǹ.GetInventory(0);Ȑ(ǹ,ȏ,E,"Ore");Ȑ(ǹ,ȏ,F,"Ingot");Ȑ(ǹ,ȏ,G,"Component");Ȑ(ǹ
,ȏ,H,"Ammo");Ȑ(ǹ,ȏ,I,"Tool");Ȑ(ǹ,ȏ,J,"Bottle");Ȑ(ǹ,ȏ,K,"Seed");Ȑ(ǹ,ȏ,L,"Consumable");Ȑ(ǹ,ȏ,M,"Misc");}void Ȑ(
IMyTerminalBlock ǹ,IMyInventory ȏ,string ȑ,string Ȓ){if(!Ǐ(ǹ,ȑ))return;List<IMyInventory>ȓ=m[Ȓ];if(!ȓ.Contains(ȏ))ȓ.Add(ȏ);}void ǽ(){for
(int Ʋ=0;Ʋ<x.Count;Ʋ++){IMyShipConnector Ȁ=x[Ʋ];if(Ȁ==null||Ȁ.Closed)continue;Ē[Ȁ.EntityId]=Ȁ.Status;Ĕ[Ȁ.EntityId]=Ȕ(Ȁ);}
}void ǲ(){ģ.Clear();ē.Clear();ĕ.Clear();for(int Ʋ=0;Ʋ<x.Count;Ʋ++){IMyShipConnector Ȁ=x[Ʋ];if(Ȁ==null||Ȁ.Closed)continue;
ģ.Add(Ȁ);ē[Ȁ.EntityId]=Ȁ.Status;ĕ[Ȁ.EntityId]=Ȕ(Ȁ);}}void ǚ(){for(int Ʋ=0;Ʋ<ģ.Count;Ʋ++){IMyShipConnector Ȁ=ģ[Ʋ];bool ȕ=Ȁ
==null||Ȁ.Closed;MyShipConnectorStatus Ȗ=ȕ?MyShipConnectorStatus.Unconnected:Ȁ.Status;long ȗ=ȕ?0:Ȕ(Ȁ);long Ȃ=ȕ?0:Ȁ.
EntityId;MyShipConnectorStatus Ș;long ș;if(ȕ||(ē.TryGetValue(Ȃ,out Ș)&&Ș!=Ȗ)||(ĕ.TryGetValue(Ȃ,out ș)&&ș!=ȗ)){Ĉ=true;Ě=DateTime.
UtcNow.AddSeconds(Ė);ě="dock during scan";Ŀ="Dock changed; rescan";if(!ȕ){ē[Ȃ]=Ȗ;ĕ[Ȃ]=ȗ;}break;}}}void Ȝ(string Ț,bool ț){û=0;
Ĝ="";Ĉ=true;Ě=DateTime.UtcNow.AddSeconds(Ė);ě="dock: "+Ț;ľ="TOPOLOGY SETTLE";Ŀ=(ț?"Dock reset: ":"Dock: ")+Ė.ToString(
"0.0")+"s: "+Ț;}bool Ȣ(IMyShipConnector Ȁ,out string ȝ){ȝ="";if(Ȁ==null||Ȁ.Closed){long Ȃ=Ȁ==null?0:Ȁ.EntityId;if(Ȃ!=0&&!Ē.
ContainsKey(Ȃ)&&!Ĕ.ContainsKey(Ȃ))return false;if(Ȃ!=0){Ē.Remove(Ȃ);Ĕ.Remove(Ȃ);}ȝ="<removed connector>";return true;}
MyShipConnectorStatus Ȗ=Ȁ.Status;long Ȟ=Ȕ(Ȁ);MyShipConnectorStatus Ș;bool ȟ=Ē.TryGetValue(Ȁ.EntityId,out Ș);long Ƞ;bool ȡ=Ĕ.TryGetValue(Ȁ.
EntityId,out Ƞ);if(!ȟ||!ȡ){Ē[Ȁ.EntityId]=Ȗ;Ĕ[Ȁ.EntityId]=Ȟ;return false;}if(Ȗ==Ș&&Ȟ==Ƞ)return false;Ē[Ȁ.EntityId]=Ȗ;Ĕ[Ȁ.EntityId
]=Ȟ;ȝ=Ȁ.CustomName;return true;}void ǝ(){string Ț="";for(int Ʋ=0;Ʋ<x.Count;Ʋ++){string ȝ;if(!Ȣ(x[Ʋ],out ȝ))continue;Ț=ȝ;}
if(Ț.Length>0)Ȝ(Ț,true);}void Ǟ(){string Ț="";for(int Ʋ=0;Ʋ<x.Count;Ʋ++){string ȝ;if(!Ȣ(x[Ʋ],out ȝ))continue;Ț=ȝ;break;}if
(Ț.Length>0)Ȝ(Ț,false);}void Ǿ(){string ȣ="";for(int Ʋ=0;Ʋ<x.Count;Ʋ++){IMyShipConnector Ȁ=x[Ʋ];if(Ȁ==null||Ȁ.Closed||Ȁ.
Status!=MyShipConnectorStatus.Connected)continue;IMyShipConnector ȁ=Ȁ.OtherConnector;if(ȁ==null||ȁ.CubeGrid==null){ȣ=Ȁ.
CustomName+" remote unavailable";break;}long Ȥ=ȁ.CubeGrid.EntityId;if(Ȥ!=0&&!Ą.Contains(Ȥ)){ȣ=Ȁ.CustomName+" grid absent";break;}}
if(ȣ.Length==0){û=0;Ĝ="";return;}if(û>=ė){Ĝ="Grid retry limit: "+û.ToString()+"; "+ȣ;ȥ(Ĝ);Ŀ=Ĝ;return;}û++;Ĝ="Grid retry "+
û.ToString()+"/"+ė.ToString()+": "+ȣ;Ĉ=true;Ě=DateTime.UtcNow.AddSeconds(Ė);ě=Ĝ;ľ="TOPOLOGY SETTLE";Ŀ=Ĝ;}long Ȕ(
IMyShipConnector Ȇ){if(Ȇ.Status!=MyShipConnectorStatus.Connected)return 0;IMyShipConnector ȁ=Ȇ.OtherConnector;if(ȁ==null||ȁ.CubeGrid==
null)return 0;return ȁ.CubeGrid.EntityId;}bool Ȭ(long Ȧ,int ȧ,MyInventoryItem Ȩ,string Ȓ){string Ȫ=ȩ(Ȧ,ȧ,Ȩ.ItemId);if(ĩ.
Contains(Ȫ))return false;ħ ȫ=new ħ();ȫ.Ñ=Ȧ;ȫ.ĥ=ȧ;ȫ.Ò=Ȩ.ItemId;ȫ.Ó=Ȩ.Type;ȫ.Ħ=Ȓ;Ĩ.Enqueue(ȫ);ĩ.Add(Ȫ);return true;}void ƽ(){if(Ü.
Count==0)return;if(ù>=Ü.Count)ù=0;IMyAssembler Ȋ=Ü[ù];ù++;if(Ȋ==null||Ȋ.Closed||Ȉ(Ȋ)||Ȋ.InventoryCount<2)return;int ȭ=Ȋ.Mode
==MyAssemblerMode.Disassembly?0:1;IMyInventory Ȯ=Ȋ.GetInventory(ȭ);List<MyInventoryItem>ȯ=new List<MyInventoryItem>();Ȯ.
GetItems(ȯ);for(int Ʋ=0;Ʋ<ȯ.Count&&!ǟ();Ʋ++){MyInventoryItem Ȩ=ȯ[Ʋ];string Ȓ=Ȱ(Ȩ.Type);if(Ȓ==null||!ȱ(Ȓ))continue;Ȭ(Ȋ.EntityId,ȭ
,Ȩ,Ȓ);}}const int Ȳ=50;bool ȵ(List<MyProductionItem>ȳ,MyDefinitionId ȴ){for(int Ʋ=0;Ʋ<ȳ.Count;Ʋ++)if(ȳ[Ʋ].BlueprintId==ȴ)
return true;return false;}MyFixedPoint ȷ(List<MyProductionItem>ȳ,MyDefinitionId ȴ){MyFixedPoint ȶ=(MyFixedPoint)0;for(int Ʋ=0;
Ʋ<ȳ.Count;Ʋ++)if(ȳ[Ʋ].BlueprintId==ȴ)ȶ+=ȳ[Ʋ].Amount;return ȶ;}bool Ȼ(IMyAssembler Ȋ,MyDefinitionId ȴ,MyFixedPoint ȸ,List<
MyProductionItem>Ș){if(ȸ<=(MyFixedPoint)0||Ș.Count>=Ȳ)return false;MyFixedPoint ȹ=ȷ(Ș,ȴ);try{Ȋ.InsertQueueItem(Ș.Count,ȴ,ȸ);}catch(
Exception){return false;}List<MyProductionItem>Ⱥ=new List<MyProductionItem>();Ȋ.GetQueue(Ⱥ);return ȷ(Ⱥ,ȴ)>=ȹ+ȸ;}void ƾ(){int ȼ=z.
Count+Û.Count;if(ȼ==0)return;if(ú>=ȼ)ú=0;IMyAssembler Ȋ;if(ú<z.Count)Ȋ=z[ú];else Ȋ=Û[ú-z.Count];ú++;if(Ȋ==null||Ȋ.Closed||Ȉ(Ȋ
)||Ȋ.InventoryCount<2)return;List<MyProductionItem>ȳ=new List<MyProductionItem>();Ȋ.GetQueue(ȳ);bool Ƚ=Ȋ.Mode==
MyAssemblerMode.Disassembly&&ȳ.Count>=Ȳ;if(ȳ.Count>0&&!Ƚ)return;int Ⱦ=Ȋ.Mode==MyAssemblerMode.Disassembly?1:0;IMyInventory ȿ=Ȋ.
GetInventory(Ⱦ);List<MyInventoryItem>ȯ=new List<MyInventoryItem>();ȿ.GetItems(ȯ);for(int Ʋ=0;Ʋ<ȯ.Count&&!ǟ();Ʋ++){MyInventoryItem Ȩ=
ȯ[Ʋ];if(Ƚ){MyDefinitionId ȴ;if(!ɀ(Ȩ.Type,out ȴ)||ȵ(ȳ,ȴ))continue;}string Ȓ=Ȱ(Ȩ.Type);if(Ȓ==null||!ȱ(Ȓ))continue;Ȭ(Ȋ.
EntityId,Ⱦ,Ȩ,Ȓ);}}void ƻ(){if(u.Count==0){ľ="IDLE";Ŀ="No cargo sources";return;}ľ="INSPECTING";int Ɂ=0;int ɂ=0;while(Ɂ<u.Count&&
!ǟ()){if(Ĥ>=u.Count)Ĥ=0;IMyTerminalBlock Ƀ=u[Ĥ];Ĥ++;Ɂ++;if(Ƀ==null||Ƀ.Closed||Ƀ.InventoryCount<1||Ȉ(Ƀ)||ȉ(Ƀ)||Ǐ(Ƀ,P))
continue;IMyInventory Ʉ=Ƀ.GetInventory(0);List<MyInventoryItem>ȯ=new List<MyInventoryItem>();Ʉ.GetItems(ȯ);for(int Ʋ=0;Ʋ<ȯ.Count
&&!ǟ();Ʋ++){MyInventoryItem Ȩ=ȯ[Ʋ];string Ȓ=Ȱ(Ȩ.Type);if(Ȓ==null)continue;if(Ʌ(Ƀ,Ȓ))continue;if(!ȱ(Ȓ))continue;if(Ȭ(Ƀ.
EntityId,0,Ȩ,Ȓ))ɂ++;}}if(Ĩ.Count>0){ľ="QUEUED";Ŀ="Queued "+ɂ+" new move(s); "+Ĩ.Count+" pending";}else{ľ="IDLE";Ŀ=
"Nothing to sort";}}void ǧ(){ľ="MOVING";while(Ĩ.Count>0&&!ǟ()){ħ ȫ=Ĩ.Dequeue();ĩ.Remove(ȩ(ȫ.Ñ,ȫ.ĥ,ȫ.Ò));IMyTerminalBlock Ƀ=
GridTerminalSystem.GetBlockWithId(ȫ.Ñ);if(Ƀ==null||Ƀ.Closed||Ȉ(Ƀ)||ȉ(Ƀ)||Ƀ.InventoryCount<=ȫ.ĥ){Ŀ="Stale move discarded";continue;}
IMyInventory Ʉ=Ƀ.GetInventory(ȫ.ĥ);List<MyInventoryItem>ȯ=new List<MyInventoryItem>();Ʉ.GetItems(ȯ);int Ɇ=-1;MyInventoryItem ɇ=new
MyInventoryItem();for(int Ʋ=0;Ʋ<ȯ.Count;Ʋ++){if(ȯ[Ʋ].ItemId==ȫ.Ò){Ɇ=Ʋ;ɇ=ȯ[Ʋ];break;}}if(Ɇ<0){Ŀ="Moved job discarded";continue;}if(ɇ.
Type!=ȫ.Ó){Ŀ="Changed job discarded";continue;}string Ɉ=Ȱ(ɇ.Type);if(Ɉ==null||Ʌ(Ƀ,Ɉ)){Ŀ="Resolved job discarded";continue;}
string ɉ;if(Ɋ(Ʉ,Ɇ,ɇ.Type,Ɉ,out ɉ)){ļ=1;É=DateTime.UtcNow;Ŀ="Moved whole stack "+ɇ.Type.SubtypeId+" -> ["+ɋ(Ɉ)+"]";return;}Ŀ=
"FAILED "+ɇ.Type.SubtypeId+" | "+Ƀ.CustomName+" inv "+ȫ.ĥ+" -> ["+ɋ(Ɉ)+"] | "+ɉ;Ɍ(Ŀ);return;}if(Ĩ.Count==0)ľ="IDLE";}bool Ɋ(
IMyInventory Ʉ,int ɍ,MyItemType Ɏ,string Ȓ,out string ɉ){ɉ="";List<IMyInventory>ɏ;if(!m.TryGetValue(Ȓ,out ɏ)){ɉ=
"no destination category";return false;}if(ɏ.Count==0){ɉ="0 destinations";return false;}int ɐ=0;string ɑ="";for(int Ʋ=0;Ʋ<ɏ.Count;Ʋ++){
IMyInventory ɒ=ɏ[Ʋ];if(ɒ==null||ɒ==Ʉ)continue;ɐ++;if(ɑ.Length<90){if(ɑ.Length>0)ɑ+=", ";ɑ+=ɓ(ɒ);}if(Ʉ.TransferItemTo(ɒ,ɍ,null,true))
return true;}if(ɐ==0)ɉ="no usable destination";else ɉ="TransferItemTo false x"+ɐ+" | "+ɑ;return false;}string ɓ(IMyInventory ɔ
){for(int Ʋ=0;Ʋ<u.Count;Ʋ++){IMyTerminalBlock ǹ=u[Ʋ];if(ǹ==null||ǹ.Closed)continue;for(int ɕ=0;ɕ<ǹ.InventoryCount;ɕ++)if(
ǹ.GetInventory(ɕ)==ɔ)return ǹ.CustomName;}return"<unknown>";}bool ȱ(string Ȓ){List<IMyInventory>ɏ;return m.TryGetValue(Ȓ,
out ɏ)&&ɏ.Count>0;}string ȩ(long ɖ,int ȧ,uint ɗ)=>ɖ.ToString()+":"+ȧ.ToString()+":"+ɗ.ToString();void ƿ(){if(u.Count==0)
return;int Ɂ=0;bool ɘ=false;while(Ɂ<2&&u.Count>0&&!ǟ()){if(Ļ>=u.Count)Ļ=0;IMyTerminalBlock ǹ=u[Ļ];Ļ++;Ɂ++;if(ǹ==null||ǹ.Closed
||ǹ.InventoryCount<1)continue;List<MyInventoryItem>ȯ=new List<MyInventoryItem>();ǹ.GetInventory(0).GetItems(ȯ);for(int Ʋ=0
;Ʋ<ȯ.Count;Ʋ++){MyItemType ə=ȯ[Ʋ].Type;string ɚ=Ȱ(ə);if(ɚ==null)continue;string Ȫ=ɛ(ə);if(!Ĳ.ContainsKey(Ȫ)){Ĳ[Ȫ]=ə;ɘ=
true;}}}if(ɘ){ĵ=true;ĸ=0;Ķ=true;}}void ɟ(string ɜ,string ɝ){MyItemType ɞ=new MyItemType(ɜ,ɝ);string Ȓ=Ȱ(ɞ);if(Ȓ==null)return
;Ĳ[ɛ(ɞ)]=ɞ;}void ɥ(string ɠ,char ɡ,string ɜ){string[]ɢ=ɠ.Split('|');for(int Ʋ=0;Ʋ<ɢ.Length;Ʋ++){string ɣ=ɢ[Ʋ];int ɤ=ɣ.
IndexOf('=');if(ɤ>1&&ɣ[0]==ɡ)ɟ(ɜ,ɣ.Substring(1,ɤ-1));}}void Ƶ(){string[]ɦ=new string[]{"BulletproofGlass","Canvas","Computer",
"Construction","Detector","Display","Explosives","Girder","GravityGenerator","InteriorPlate","LargeTube","Medical","MetalGrid","Motor"
,"PowerCell","RadioCommunication","Reactor","SmallTube","SolarCell","SteelPlate","Superconductor","Thrust","ZoneChip"};
for(int Ʋ=0;Ʋ<ɦ.Length;Ʋ++)ɟ("MyObjectBuilder_Component",ɦ[Ʋ]);ɥ(ɧ,'a',"MyObjectBuilder_AmmoMagazine");ɟ(
"MyObjectBuilder_OxygenContainerObject","OxygenBottle");ɟ("MyObjectBuilder_GasContainerObject","HydrogenBottle");ɥ(ɨ,'c',"MyObjectBuilder_ConsumableItem");ɥ(ɨ,
's',"MyObjectBuilder_SeedItem");string[]ɩ=new string[]{"HandDrillItem","HandDrill2Item","HandDrill3Item","HandDrill4Item",
"AngleGrinderItem","AngleGrinder2Item","AngleGrinder3Item","AngleGrinder4Item","WelderItem","Welder2Item","Welder3Item","Welder4Item",
"SemiAutoPistolItem","FullAutoPistolItem","ElitePistolItem","AutomaticRifleItem","RapidFireAutomaticRifleItem","PreciseAutomaticRifleItem",
"UltimateAutomaticRifleItem","BasicHandHeldLauncherItem","AdvancedHandHeldLauncherItem","FlareGunItem"};for(int Ʋ=0;Ʋ<ɩ.Length;Ʋ++)ɟ(
"MyObjectBuilder_PhysicalGunObject",ɩ[Ʋ]);ɟ("MyObjectBuilder_ConsumableItem","Medkit");ɟ("MyObjectBuilder_ConsumableItem","Powerkit");}void Ƽ(){if(ĭ.Count
==0)return;if(ĺ>=ĭ.Count)ĺ=0;IMyCargoContainer ǎ=ĭ[ĺ];ĺ++;if(ǎ==null||ǎ.Closed||ǎ.InventoryCount<1||!ȋ(ǎ))return;List<Ī>ɫ=
ɪ(ǎ);if(ɫ.Count==0)return;IMyInventory ȏ=ǎ.GetInventory(0);for(int Ʋ=0;Ʋ<ɫ.Count&&!ǟ();Ʋ++){Ī ɬ=ɫ[Ʋ];MyFixedPoint ɭ=ȏ.
GetItemAmount(ɬ.Ó);if(ɭ==ɬ.å)continue;string Ȫ=ǎ.EntityId.ToString()+":"+ɛ(ɬ.Ó);if(į.Contains(Ȫ))continue;Ĭ ȫ=new Ĭ();ȫ.ī=ǎ.EntityId;
ȫ.Ó=ɬ.Ó;ȫ.å=ɬ.å;Į.Enqueue(ȫ);į.Add(Ȫ);ľ="STOCK QUEUED";Ŀ=ǎ.CustomName+" needs "+ɬ.Ó.SubtypeId;}}void Ǧ(){while(Į.Count>0
&&!ǟ()){Ĭ ȫ=Į.Dequeue();į.Remove(ȫ.ī.ToString()+":"+ɛ(ȫ.Ó));IMyCargoContainer ǎ=GridTerminalSystem.GetBlockWithId(ȫ.ī)as
IMyCargoContainer;if(ǎ==null||ǎ.Closed||ǎ.InventoryCount<1||!Ǐ(ǎ,P)||!ȋ(ǎ)){Ŀ="Stale STOCK job";continue;}List<Ī>ɫ=ɪ(ǎ);MyFixedPoint ɒ=(
MyFixedPoint)(-1);bool ɮ=false;for(int Ʋ=0;Ʋ<ɫ.Count;Ʋ++){if(ɫ[Ʋ].Ó==ȫ.Ó){ɒ=ɫ[Ʋ].å;ɮ=true;break;}}if(!ɮ){Ŀ="Removed STOCK rule";
continue;}IMyInventory ɯ=ǎ.GetInventory(0);MyFixedPoint ɭ=ɯ.GetItemAmount(ȫ.Ó);if(ɭ==ɒ){Ŀ="Resolved STOCK job";continue;}if(ɭ<ɒ)
{MyFixedPoint ɰ=ɒ-ɭ;if(ɱ(ǎ,ɯ,ȫ.Ó,ɰ)){ļ=1;É=DateTime.UtcNow;ľ="STOCK FILL";Ŀ="Filled "+ǎ.CustomName+" / "+ȫ.Ó.SubtypeId;}
else{Ŀ="STOCK unavailable: "+ȫ.Ó.SubtypeId+" "+ɭ.ToString()+"/"+ɒ.ToString()+" need "+ɰ.ToString();ȥ(Ŀ);}return;}
MyFixedPoint ɲ=ɭ-ɒ;if(ɳ(ɯ,ȫ.Ó,ɲ)){ļ=1;É=DateTime.UtcNow;ľ="STOCK TRIM";Ŀ="Trimmed "+ǎ.CustomName+" / "+ȫ.Ó.SubtypeId;}else{Ŀ=
"No STOCK destination";ȥ(Ŀ);}return;}if(Į.Count==0)ľ="IDLE";}bool ɱ(IMyCargoContainer ɴ,IMyInventory ɯ,MyItemType ɞ,MyFixedPoint ɵ){for(int ɶ=
0;ɶ<u.Count;ɶ++){IMyTerminalBlock Ƀ=u[ɶ];if(Ƀ==null||Ƀ.Closed||Ƀ.EntityId==ɴ.EntityId||Ƀ.InventoryCount<1||!ȋ(Ƀ)||Ǐ(Ƀ,P))
continue;IMyInventory Ʉ=Ƀ.GetInventory(0);List<MyInventoryItem>ȯ=new List<MyInventoryItem>();Ʉ.GetItems(ȯ);for(int Ʋ=0;Ʋ<ȯ.Count
;Ʋ++){if(ȯ[Ʋ].Type!=ɞ)continue;MyFixedPoint ȸ=ȯ[Ʋ].Amount<ɵ?ȯ[Ʋ].Amount:ɵ;if(Ʉ.TransferItemTo(ɯ,Ʋ,null,true,ȸ))return
true;if(ǟ())return false;}}return false;}bool ɳ(IMyInventory ɯ,MyItemType ɞ,MyFixedPoint ɲ){string Ȓ=Ȱ(ɞ);if(Ȓ==null)return
false;List<IMyInventory>ɏ;if(!m.TryGetValue(Ȓ,out ɏ))return false;List<MyInventoryItem>ȯ=new List<MyInventoryItem>();ɯ.
GetItems(ȯ);int ɍ=-1;for(int Ʋ=0;Ʋ<ȯ.Count;Ʋ++){if(ȯ[Ʋ].Type==ɞ){ɍ=Ʋ;break;}}if(ɍ<0)return false;for(int Ʋ=0;Ʋ<ɏ.Count;Ʋ++){
IMyInventory ɒ=ɏ[Ʋ];if(ɒ==null||ɒ==ɯ)continue;if(!ɷ(ɒ))continue;if(ɯ.TransferItemTo(ɒ,ɍ,null,true,ɲ))return true;if(ǟ())return false
;}return false;}bool ɷ(IMyInventory ɒ){for(int Ʋ=0;Ʋ<u.Count;Ʋ++){IMyTerminalBlock Ƕ=u[Ʋ];if(Ƕ==null||Ƕ.Closed||!ȋ(Ƕ))
continue;for(int ɸ=0;ɸ<Ƕ.InventoryCount;ɸ++)if(Ƕ.GetInventory(ɸ)==ɒ)return true;}return false;}bool ǫ(){if(Ý.Count==0)return
false;if(Þ>=Ý.Count)Þ=0;IMyReactor ȍ=Ý[Þ];Þ++;if(Þ>=Ý.Count)Þ=0;if(ȍ==null||ȍ.Closed||Ȉ(ȍ)||ȉ(ȍ)||ȍ.InventoryCount<1)return
false;bool ɹ=ȍ.CubeGrid.EntityId==Me.CubeGrid.EntityId;if(ɹ&&ȍ.UseConveyorSystem){ȍ.UseConveyorSystem=false;Ŀ=
"REACTOR pull off: "+ȍ.CustomName;ȥ(Ŀ);ľ="REACTOR";return true;}decimal ɺ=ȍ.CubeGrid.GridSize<1.0f?à:ß;MyFixedPoint ɒ=(MyFixedPoint)ɺ;if(ɒ<=
(MyFixedPoint)0)return false;decimal ɻ=Math.Round(ɺ*0.90m,0,MidpointRounding.AwayFromZero);MyFixedPoint ɼ=(MyFixedPoint)ɻ
;IMyInventory ɽ=ȍ.GetInventory(0);MyFixedPoint ɭ=ɽ.GetItemAmount(ã);if(ɭ>=ɼ)return false;int ɾ=(int)Math.Ceiling((double)
(ɺ-(decimal)ɭ));if(ɾ<=0)return false;MyFixedPoint ɿ=(MyFixedPoint)ɾ;long ʀ=Me.CubeGrid.EntityId;for(int Ʋ=0;Ʋ<u.Count;Ʋ++
){IMyTerminalBlock Ƀ=u[Ʋ];if(Ƀ==null||Ƀ.Closed||Ƀ.CubeGrid.EntityId!=ʀ||!ȋ(Ƀ)||Ǐ(Ƀ,P)||Ƀ.InventoryCount<1)continue;
IMyInventory Ʉ=Ƀ.GetInventory(0);List<MyInventoryItem>ȯ=new List<MyInventoryItem>();Ʉ.GetItems(ȯ);for(int ɸ=0;ɸ<ȯ.Count;ɸ++){if(ȯ[ɸ]
.Type!=ã)continue;int ʁ=(int)Math.Floor((double)(decimal)ȯ[ɸ].Amount);if(ʁ<1)continue;MyFixedPoint ʂ=(MyFixedPoint)ʁ;
MyFixedPoint ȸ=ʂ<ɿ?ʂ:ɿ;if(ȸ<(MyFixedPoint)1)continue;bool ʃ=Ʉ.TransferItemTo(ɽ,ɸ,null,true,ȸ);if(ʃ){ļ++;Ŀ="REACTOR fueled "+ȸ.
ToString()+" kg uranium -> "+ȍ.CustomName;ľ="REACTOR";}else{Ŀ="REACTOR deferred: "+ȍ.CustomName;ȥ(Ŀ);ľ="REACTOR";}return true;}}
return false;}void ʉ(string ʄ,string ʅ,string ʆ,out int ʇ,out int ʈ){ʇ=ʄ.IndexOf(ʅ,StringComparison.Ordinal);ʈ=ʇ>=0?ʄ.IndexOf(
ʆ,ʇ+ʅ.Length,StringComparison.Ordinal):-1;}string ʒ(string ʊ,string Ȫ,string ʋ,bool ʌ=false){string[]ʍ=ʊ.Split('\n');bool
ʎ=false;for(int Ʋ=0;Ʋ<ʍ.Length;Ʋ++){string ʏ=ʍ[Ʋ].TrimEnd('\r');string ə=ʏ.Trim();int ʐ=ə.IndexOf('=');if(ʐ>0&&ə.
Substring(0,ʐ).Trim().Equals(Ȫ,StringComparison.OrdinalIgnoreCase)){ʍ[Ʋ]=Ȫ+"="+ʋ;ʎ=true;}else ʍ[Ʋ]=ʏ;}string ʑ=string.Join("\n",ʍ
);if(!ʎ){if(ʑ.Length>0&&!ʑ.EndsWith("\n"))ʑ+="\n";ʑ+=Ȫ+"="+ʋ+(ʌ?"\n":"");}return ʑ;}void Ǉ(){string ʓ=Me.CustomData??"";
int ʇ,ʈ;ʉ(ʓ,S,U,out ʇ,out ʈ);if(ʇ<0||ʈ<0){ƶ();ʓ=Me.CustomData??"";ʉ(ʓ,S,U,out ʇ,out ʈ);if(ʇ<0||ʈ<0)return;}int ʔ=ʇ+S.Length
;string ʊ=ʓ.Substring(ʔ,ʈ-ʔ);ʊ=ʒ(ʊ,"Production",Ù?"true":"false");ʊ=ʒ(ʊ,"Reactors",Ú?"true":"false");ʊ=ʒ(ʊ,"Refineries",Ä
?"true":"false");ʊ=ʒ(ʊ,"RefineryPriority",string.Join(",",Î));ʊ=ʒ(ʊ,"LargeGridReactorUranium",ß.ToString("0.##"));ʊ=ʒ(ʊ,
"SmallGridReactorUranium",à.ToString("0.##"));ʊ=ʒ(ʊ,"BlockRescanMinutes",á.ToString("0.##"));ʊ=ʒ(ʊ,"ActionsPerUpdate",ÿ.ToString());ʊ=ʒ(ʊ,
"LcdTheme",Ʈ[ƭ]);string ʕ=ʓ.Substring(0,ʔ)+ʊ+ʓ.Substring(ʈ);if(ʕ!=ʓ)ʖ(ʕ);}string ʗ(string ʄ){if(ʄ.Length>0&&!ʄ.EndsWith("\n"))ʄ+=
"\n";if(ʄ.Length>0)ʄ+="\n";return ʄ;}bool ʙ(string ə,int ʘ){if(ʘ==1)return ə==
"# Production: craft/disassemble. Reactors: fuel."||ə=="# Reactor kg minimum per grid size; fuel never removed."||ə==
"# BlockRescanMinutes: full discovery interval; 0=off."||ə=="# Production = RESERVE crafting/disassembly. Reactors = uranium provisioning."||ə==
"# Reactor uranium values are minimum kg by GRID size; SAC never removes reactor fuel."||ə=="# BlockRescanMinutes = periodic full block discovery; 0 disables periodic rescans.";if(ʘ==2)return ə==
"# MIN,TARGET,MAX. 0,0,0 = unmanaged."||ə=="# Below MIN craft to TARGET; above MAX disassemble to TARGET."||ə=="# MAX=0: no disassembly. 0,0,0: unmanaged."||ə
=="# RECYCLE: disassemble except claimed production."||ə=="# RECYCLE: disassemble all; never craft."||ə==
"# MIN,TARGET,MAX: below MIN craft to TARGET; above MAX disassemble to TARGET."||ə=="# MAX=0 disables disassembly. 0,0,0 disables management of that item."||ə==
"# RECYCLE disassembles all of that item and never crafts it."||ə=="# RECYCLE disassembles all except active compound-production claims.";return false;}void ʞ(){string ʓ=Me.
CustomData??"";if(ʓ.Length==0)return;string[]ʍ=ʓ.Split('\n');List<string>Ȯ=new List<string>(ʍ.Length);int ʘ=0;bool ʚ=false;bool ʛ=
false;for(int Ʋ=0;Ʋ<ʍ.Length;Ʋ++){string ʏ=ʍ[Ʋ];string ə=ʏ.Trim();if(ə==S)ʘ=1;else if(ə==U)ʘ=0;else if(ə==V){ʘ=2;ʚ=true;}else
if(ə==W){ʘ=0;ʚ=false;}else if(ə==e||ə==Z){if(ʘ==2&&ʚ){Ȯ.Add(W);ʛ=true;ʚ=false;}ʘ=0;}bool ʜ=ʙ(ə,ʘ);if(ʜ){ʛ=true;continue;}Ȯ
.Add(ʏ);}if(!ʛ)return;string ʝ=string.Join("\n",Ȯ);if(ʝ.Length<=ʓ.Length&&ʝ!=ʓ)ʖ(ʝ);}void ʡ(){string ʄ=Me.CustomData??"";
int ʇ=ʄ.LastIndexOf(Z,StringComparison.Ordinal);if(ʇ<0||ʄ.IndexOf(d,ʇ,StringComparison.Ordinal)>=0)return;string ʟ=ʄ.
Substring(ʇ+Z.Length);if(ʟ.IndexOf(S,StringComparison.Ordinal)>=0||ʟ.IndexOf(V,StringComparison.Ordinal)>=0||ʟ.IndexOf(e,
StringComparison.Ordinal)>=0||ʟ.IndexOf(ƕ,StringComparison.Ordinal)>=0)return;string ʠ=ʄ+(ʄ.EndsWith("\n")?"":"\n")+d;ʖ(ʠ);}const int ʢ=
50000,ʣ=60000;bool ʖ(string ʕ){string ʓ=Me.CustomData??"";if(ʕ==ʓ)return true;if(ʕ.Length>ʣ&&ʕ.Length>=ʓ.Length){ȥ(
"SAC Custom Data write BLOCKED: "+ʕ.Length+" chars exceeds 60000; existing data unchanged");return false;}Me.CustomData=ʕ;if(ʕ.Length>=ʢ)ȥ(
"SAC Custom Data nearing limit: "+ʕ.Length+"/60000 chars");return true;}void ƶ(){ʞ();ʡ();if((Me.CustomData??"").Length>=ʢ)ȥ(
"SAC Custom Data nearing limit: "+(Me.CustomData??"").Length+"/60000 chars");string ʓ=Me.CustomData??"";string ʕ=ʓ;if(ʕ.IndexOf(S,StringComparison.
Ordinal)<0){ʕ=ʗ(ʕ);ʕ+=S+"\n";ʕ+="Production=false\n";ʕ+="Reactors=false\n";ʕ+="Refineries=false\n";ʕ+="RefineryPriority="+D+
"\n";ʕ+="LargeGridReactorUranium=100\n";ʕ+="SmallGridReactorUranium=25\n";ʕ+="BlockRescanMinutes=15\n";ʕ+=
"ActionsPerUpdate=1\n";ʕ+="LcdTheme=Classic\n";ʕ+=U;}int ʤ,ʥ;ʉ(ʕ,S,U,out ʤ,out ʥ);if(ʤ>=0&&ʥ>=0){int ʔ=ʤ+S.Length;string ʊ=ʕ.Substring(ʔ,ʥ-ʔ);
string[]ʍ=ʊ.Split('\n');List<string>ʦ=new List<string>();for(int Ʋ=0;Ʋ<ʍ.Length;Ʋ++){string ə=ʍ[Ʋ].Trim();if(ʙ(ə,1))continue;
if(ə.Length>0)ʦ.Add(ʍ[Ʋ].TrimEnd('\r'));}string[]ʧ={"Refineries=false","RefineryPriority="+D,"LargeGridReactorUranium=100"
,"SmallGridReactorUranium=25","BlockRescanMinutes=15","ActionsPerUpdate=1","LcdTheme=Classic"};for(int Ʋ=0;Ʋ<ʧ.Length;Ʋ++
){string ʨ=ʧ[Ʋ];if(!ʩ(ʊ,ʨ.Substring(0,ʨ.IndexOf('='))))ʦ.Add(ʨ);}string ʑ="\n";for(int Ʋ=0;Ʋ<ʦ.Count;Ʋ++)ʑ+=ʦ[Ʋ]+"\n";ʕ=ʕ
.Substring(0,ʔ)+ʑ+ʕ.Substring(ʥ);}if(ʕ.IndexOf(V,StringComparison.Ordinal)<0){ʕ=ʗ(ʕ);ʕ+=V+"\n";ʕ+=W;}if(ʕ.IndexOf(e,
StringComparison.Ordinal)<0){ʕ=ʗ(ʕ);ʕ+=e+"\n";ʕ+=f;}if(ʕ.IndexOf(Z,StringComparison.Ordinal)<0){ʕ=ʗ(ʕ);ʕ+=Z+"\n";ʕ+=d;}if(ʕ!=ʓ)ʖ(ʕ);ǘ();
ʪ();Ǒ();}int ʫ(string ʨ,string Ȫ){int ʐ=ʨ.IndexOf('=');return ʐ>0&&ʨ.Substring(0,ʐ).Trim().Equals(Ȫ,StringComparison.
OrdinalIgnoreCase)?ʐ:-1;}bool ʩ(string ʊ,string Ȫ){string[]ʍ=ʊ.Split('\n');for(int Ʋ=0;Ʋ<ʍ.Length;Ʋ++){string ʨ=ʍ[Ʋ].Trim();int ʐ=ʫ(ʨ,Ȫ);
if(ʐ>0)return true;}return false;}decimal ʭ(string ʊ,string Ȫ,decimal ʬ){string[]ʍ=ʊ.Split('\n');for(int Ʋ=0;Ʋ<ʍ.Length;Ʋ
++){string ʨ=ʍ[Ʋ].Trim();int ʐ=ʫ(ʨ,Ȫ);if(ʐ<=0)continue;decimal ʋ;if(decimal.TryParse(ʨ.Substring(ʐ+1).Trim(),out ʋ)&&ʋ>=0)
return ʋ;}return ʬ;}bool ʮ(string ʊ,string Ȫ,bool ʬ){string[]ʍ=ʊ.Split('\n');for(int Ʋ=0;Ʋ<ʍ.Length;Ʋ++){string ʨ=ʍ[Ʋ].Trim();
int ʐ=ʫ(ʨ,Ȫ);if(ʐ<=0)continue;bool ʋ;if(bool.TryParse(ʨ.Substring(ʐ+1).Trim(),out ʋ))return ʋ;}return ʬ;}string ʯ(string ʊ,
string Ȫ,string ʬ){string[]ʍ=ʊ.Split('\n');for(int Ʋ=0;Ʋ<ʍ.Length;Ʋ++){string ʨ=ʍ[Ʋ].Trim();int ʐ=ʫ(ʨ,Ȫ);if(ʐ>0)return ʨ.
Substring(ʐ+1).Trim();}return ʬ;}bool ʰ(List<string>ȯ,string ʋ){for(int Ʋ=0;Ʋ<ȯ.Count;Ʋ++)if(ȯ[Ʋ].Equals(ʋ,StringComparison.
OrdinalIgnoreCase))return true;return false;}void ʵ(string ʊ){string ʏ=ʯ(ʊ,"RefineryPriority",D);string[]ʱ=ʏ.Split(',');List<string>ʲ=new
List<string>();for(int Ʋ=0;Ʋ<ʱ.Length;Ʋ++){string ʳ=ʱ[Ʋ].Trim();if(ʳ.Length==0)continue;if(!ʰ(ʲ,ʳ))ʲ.Add(ʳ);}string[]ʴ=Í;for
(int Ʋ=0;Ʋ<ʴ.Length;Ʋ++){if(!ʰ(ʲ,ʴ[Ʋ]))ʲ.Add(ʴ[Ʋ]);}Î.Clear();Î.AddRange(ʲ);}void Ʒ(){string ʄ=Me.CustomData??"";int ʇ,ʈ;
ʉ(ʄ,S,U,out ʇ,out ʈ);if(ʇ<0||ʈ<0)return;string ʊ=ʄ.Substring(ʇ+S.Length,ʈ-(ʇ+S.Length));Ù=ʮ(ʊ,"Production",false);Ú=ʮ(ʊ,
"Reactors",false);Ä=ʮ(ʊ,"Refineries",false);ʵ(ʊ);ß=Math.Max(2m,Math.Min(1000m,Math.Round(ʭ(ʊ,"LargeGridReactorUranium",100m),0,
MidpointRounding.AwayFromZero)));à=Math.Max(2m,Math.Min(1000m,Math.Round(ʭ(ʊ,"SmallGridReactorUranium",25m),0,MidpointRounding.
AwayFromZero)));á=ʭ(ʊ,"BlockRescanMinutes",15m);ÿ=(int)Math.Max(1m,Math.Min(3m,decimal.Truncate(ʭ(ʊ,"ActionsPerUpdate",1m))));ƭ=0;
string ʶ="Classic";string[]ʍ=ʊ.Split('\n');for(int Ʋ=0;Ʋ<ʍ.Length;Ʋ++){string ʨ=ʍ[Ʋ].Trim();if(ʨ.StartsWith("LcdTheme=",
StringComparison.OrdinalIgnoreCase))ʶ=ʨ.Substring(9).Trim();}for(int Ʋ=0;Ʋ<Ʈ.Length;Ʋ++)if(ʶ.Equals(Ʈ[Ʋ],StringComparison.
OrdinalIgnoreCase))ƭ=Ʋ;Ƴ();}void ǈ(){if(string.IsNullOrWhiteSpace(ƣ))return;string ʓ=Me.CustomData??"";int ʇ,ʈ;ʉ(ʓ,V,W,out ʇ,out ʈ);if(ʇ<
0||ʈ<0)return;int ʔ=ʇ+V.Length;string ʊ=ʓ.Substring(ʔ,ʈ-ʔ);string ʑ=ʒ(ʊ,ƣ,Ƥ,true);string ʕ=ʓ.Substring(0,ʔ)+ʑ+ʓ.Substring
(ʈ);if(ʕ!=ʓ)ʖ(ʕ);ƣ="";Ƥ="";}void Ǒ(){string ʓ=Me.CustomData??"";int ʇ,ʈ;ʉ(ʓ,V,W,out ʇ,out ʈ);if(ʇ<0||ʈ<0)return;int ʔ=ʇ+V
.Length;string ʊ=ʓ.Substring(ʔ,ʈ-ʔ);string[]ʍ=ʊ.Split('\n');Dictionary<string,string>ʷ=new Dictionary<string,string>(
StringComparer.OrdinalIgnoreCase);List<string>ʸ=new List<string>();for(int Ʋ=0;Ʋ<ʍ.Length;Ʋ++){string ʏ=ʍ[Ʋ].TrimEnd('\r');string ʨ=ʏ.
Trim();if(ʨ.Length==0)continue;if(ʙ(ʨ,2))continue;if(ʨ.StartsWith("#")){ʸ.Add(ʏ);continue;}int ʐ=ʨ.IndexOf('=');if(ʐ<=0){ʸ.
Add(ʏ);continue;}string Ȫ=ʨ.Substring(0,ʐ).Trim();string ʋ=ʨ.Substring(ʐ+1).Trim();MyItemType Ȩ;if(!Ĳ.TryGetValue(Ȫ,out Ȩ))
{ʸ.Add(ʏ);continue;}if(!ʷ.ContainsKey(Ȫ))ʷ[Ȫ]=ʋ;}List<string>ʹ=new List<string>();foreach(KeyValuePair<string,MyItemType>
ʻ in Ĳ){MyDefinitionId ʺ;bool ʼ=ɀ(ʻ.Value,out ʺ);if(Ȱ(ʻ.Value)=="Component"||ʼ||ʷ.ContainsKey(ʻ.Key))ʹ.Add(ʻ.Key);}ʹ.Sort
(delegate(string ʽ,string Ƕ){MyItemType ʾ=Ĳ[ʽ];MyItemType ʿ=Ĳ[Ƕ];string ˀ=Ȱ(ʾ);string ˁ=Ȱ(ʿ);int Ȁ=StringComparer.
OrdinalIgnoreCase.Compare(ˀ,ˁ);if(Ȁ!=0)return Ȁ;return StringComparer.OrdinalIgnoreCase.Compare(ʽ,Ƕ);});string ʑ="\n";string ˆ=null;for(
int Ʋ=0;Ʋ<ʹ.Count;Ʋ++){string Ȫ=ʹ[Ʋ];MyItemType Ȩ=Ĳ[Ȫ];string Ȓ=Ȱ(Ȩ);if(ˆ!=null&&!Ȓ.Equals(ˆ,StringComparison.
OrdinalIgnoreCase))ʑ+="\n";ˆ=Ȓ;string ʋ;if(!ʷ.TryGetValue(Ȫ,out ʋ))ʋ="0,0,0";ʑ+=Ȫ+"="+ʋ+"\n";}if(ʸ.Count>0){ʑ+="\n";for(int Ʋ=0;Ʋ<ʸ.Count
;Ʋ++)ʑ+=ʸ[Ʋ]+"\n";}string ʕ=ʓ.Substring(0,ʔ)+ʑ+ʓ.Substring(ʈ);if(ʕ!=ʓ)ʖ(ʕ);}List<è>ǉ(bool ˇ=false){List<è>ɫ=new List<è>()
;string ʄ=Me.CustomData??"";int ʇ,ʈ;ʉ(ʄ,V,W,out ʇ,out ʈ);if(ʇ<0||ʈ<0)return ɫ;string ʊ=ʄ.Substring(ʇ+V.Length,ʈ-(ʇ+V.
Length));string[]ʍ=ʊ.Split('\n');for(int Ʋ=0;Ʋ<ʍ.Length;Ʋ++){string ʨ=ʍ[Ʋ].Trim();if(ʨ.Length==0||ʨ.StartsWith("#"))continue;
int ʐ=ʨ.IndexOf('=');if(ʐ<=0)continue;string Ȫ=ʨ.Substring(0,ʐ).Trim();MyItemType ɞ;if(!Ĳ.TryGetValue(Ȫ,out ɞ))continue;
string ʋ=ʨ.Substring(ʐ+1).Trim();if(ʋ.Equals("RECYCLE",StringComparison.OrdinalIgnoreCase)){MyDefinitionId ˈ;if(!ɀ(ɞ,out ˈ))
continue;è ˉ=new è();ˉ.Ó=ɞ;ˉ.ä=(MyFixedPoint)0;ˉ.å=(MyFixedPoint)0;ˉ.æ=(MyFixedPoint)0;ˉ.ç=true;ɫ.Add(ˉ);continue;}string[]ˊ=ʋ.
Split(',');if(ˊ.Length!=3)continue;decimal ˋ,ɒ,ˌ;if(!decimal.TryParse(ˊ[0].Trim(),out ˋ)||!decimal.TryParse(ˊ[1].Trim(),out ɒ
)||!decimal.TryParse(ˊ[2].Trim(),out ˌ))continue;if(ˋ<0||ɒ<ˋ||ˌ<0)continue;if(ˌ!=0&&ˌ<ɒ)continue;if(!ˇ&&ˋ==0&&ɒ==0&&ˌ==0)
continue;è ˍ=new è();ˍ.Ó=ɞ;ˍ.ä=(MyFixedPoint)ˋ;ˍ.å=(MyFixedPoint)ɒ;ˍ.æ=(MyFixedPoint)ˌ;ˍ.ç=false;ɫ.Add(ˍ);}return ɫ;}bool ˎ(
MyItemType ɞ,out MyFixedPoint ȶ){if(!ć){Đ.Clear();List<MyInventoryItem>ȯ=new List<MyInventoryItem>();long ʀ=Me.CubeGrid.EntityId;
for(int Ƕ=0;Ƕ<u.Count;Ƕ++){IMyTerminalBlock ǹ=u[Ƕ];if(ǹ==null||ǹ.Closed||Ȉ(ǹ)||ǹ.CubeGrid.EntityId!=ʀ)continue;for(int ȏ=0;
ȏ<ǹ.InventoryCount;ȏ++){ȯ.Clear();ǹ.GetInventory(ȏ).GetItems(ȯ);for(int Ʋ=0;Ʋ<ȯ.Count;Ʋ++){MyFixedPoint ʓ;if(!Đ.
TryGetValue(ȯ[Ʋ].Type,out ʓ))ʓ=(MyFixedPoint)0;Đ[ȯ[Ʋ].Type]=ʓ+ȯ[Ʋ].Amount;}}}ć=true;}if(!Đ.TryGetValue(ɞ,out ȶ))ȶ=(MyFixedPoint)0;
return true;}string ː(string ˏ){if(ˏ=="Construction")return"ConstructionComponent";if(ˏ=="MetalGrid")return"MetalGrid";if(ˏ==
"InteriorPlate")return"InteriorPlate";if(ˏ=="SteelPlate")return"SteelPlate";if(ˏ=="Girder")return"GirderComponent";if(ˏ=="SmallTube")
return"SmallTube";if(ˏ=="LargeTube")return"LargeTube";if(ˏ=="Motor")return"MotorComponent";if(ˏ=="Display")return"Display";if(
ˏ=="BulletproofGlass")return"BulletproofGlass";if(ˏ=="Computer")return"ComputerComponent";if(ˏ=="Reactor")return
"ReactorComponent";if(ˏ=="Thrust")return"ThrustComponent";if(ˏ=="GravityGenerator")return"GravityGeneratorComponent";if(ˏ=="Medical")
return"MedicalComponent";if(ˏ=="RadioCommunication")return"RadioCommunicationComponent";if(ˏ=="Detector")return
"DetectorComponent";if(ˏ=="Explosives")return"ExplosivesComponent";if(ˏ=="SolarCell")return"SolarCell";if(ˏ=="PowerCell")return"PowerCell";
if(ˏ=="Superconductor")return"Superconductor";if(ˏ=="Canvas")return"Position0030_Canvas";return null;}void ʪ(){Ľ.Clear();
string ʄ=Me.CustomData??"";int ʇ,ʈ;ʉ(ʄ,e,f,out ʇ,out ʈ);if(ʇ<0||ʈ<0)return;string ʊ=ʄ.Substring(ʇ+e.Length,ʈ-(ʇ+e.Length));
string[]ʍ=ʊ.Split('\n');for(int Ʋ=0;Ʋ<ʍ.Length;Ʋ++){string ʨ=ʍ[Ʋ].Trim();if(ʨ.Length==0||ʨ.StartsWith("#"))continue;int ʐ=ʨ.
IndexOf('=');if(ʐ<=0)continue;string ˑ=ʨ.Substring(0,ʐ).Trim();string ˠ=ʨ.Substring(ʐ+1).Trim();if(ˠ.Length==0)continue;if(ˠ.
IndexOf('/')<0)ˠ=B+ˠ;MyDefinitionId ʺ;if(MyDefinitionId.TryParse(ˠ,out ʺ))Ľ[ˑ]=ʺ;}}bool ɀ(MyItemType Ȩ,out MyDefinitionId ȴ){
string Ȫ=ɛ(Ȩ);if(Ľ.TryGetValue(Ȫ,out ȴ))return true;string ˢ=ˡ(Ȫ);if(ˢ!=null){ȴ=MyDefinitionId.Parse(B+ˢ);return true;}string
ˤ=ˣ(Ȫ);if(ˤ!=null){ȴ=MyDefinitionId.Parse(B+ˤ);return true;}string ˮ=ˬ(Ȫ);if(ˮ!=null){ȴ=MyDefinitionId.Parse(B+ˮ);return
true;}if(Ȱ(Ȩ)=="Component"){string Ͱ=ː(Ȩ.SubtypeId.ToString());if(Ͱ!=null){ȴ=MyDefinitionId.Parse(B+Ͱ);return true;}}ȴ=new
MyDefinitionId();return false;}MyItemType ͱ(string ˏ)=>MyItemType.Parse("MyObjectBuilder_PhysicalGunObject/"+ˏ);bool ʹ(MyItemType Ȩ,
out MyItemType Ͳ){string ɶ=Ȩ.SubtypeId.ToString();string ͳ=null;if(ɶ=="HandDrill2Item")ͳ="HandDrillItem";else if(ɶ==
"HandDrill3Item")ͳ="HandDrill2Item";else if(ɶ=="HandDrill4Item")ͳ="HandDrill3Item";else if(ɶ=="AngleGrinder2Item")ͳ="AngleGrinderItem";
else if(ɶ=="AngleGrinder3Item")ͳ="AngleGrinder2Item";else if(ɶ=="AngleGrinder4Item")ͳ="AngleGrinder3Item";else if(ɶ==
"Welder2Item")ͳ="WelderItem";else if(ɶ=="Welder3Item")ͳ="Welder2Item";else if(ɶ=="Welder4Item")ͳ="Welder3Item";else if(ɶ==
"FullAutoPistolItem"||ɶ=="ElitePistolItem")ͳ="SemiAutoPistolItem";else if(ɶ=="RapidFireAutomaticRifleItem"||ɶ=="PreciseAutomaticRifleItem"||
ɶ=="UltimateAutomaticRifleItem")ͳ="AutomaticRifleItem";else if(ɶ=="AdvancedHandHeldLauncherItem")ͳ=
"BasicHandHeldLauncherItem";if(ͳ==null){Ͳ=new MyItemType();return false;}Ͳ=ͱ(ͳ);return true;}MyFixedPoint ͻ(MyItemType Ȩ){MyFixedPoint Ͷ;if(!ˎ(Ȩ,
out Ͷ))return(MyFixedPoint)0;MyDefinitionId ʺ;if(!ɀ(Ȩ,out ʺ))return Ͷ;return Ͷ+ͷ(ʺ,false)+ͺ(ʺ,false);}bool Ά(MyItemType ɒ,
MyItemType ͼ){MyItemType ɭ=ɒ;MyItemType Ͳ;int ͽ=0;while(ʹ(ɭ,out Ͳ)&&ͽ++<16){if(Ͳ.Equals(ͼ))return true;ɭ=Ͳ;}return false;}
MyFixedPoint Ό(MyItemType ɒ,MyFixedPoint Έ,MyItemType ͼ){if(Έ<=(MyFixedPoint)0)return(MyFixedPoint)0;MyItemType ɭ=ɒ;MyFixedPoint Ή=Έ
;MyItemType Ͳ;int ͽ=0;while(ʹ(ɭ,out Ͳ)&&ͽ++<16){if(Ͳ.Equals(ͼ))return Ή;MyFixedPoint Ί=ͻ(Ͳ);if(Ί>=Ή)return(MyFixedPoint)0
;Ή-=Ί;ɭ=Ͳ;}return(MyFixedPoint)0;}MyFixedPoint ΐ(MyItemType Ȩ){MyFixedPoint Ύ=(MyFixedPoint)0;List<è>ɫ=ǉ();for(int Ʋ=0;Ʋ<
ɫ.Count;Ʋ++){è ˍ=ɫ[Ʋ];if(ˍ.ç||!Ά(ˍ.Ó,Ȩ))continue;MyDefinitionId ʺ;if(!ɀ(ˍ.Ó,out ʺ))continue;MyFixedPoint Ͷ;if(!ˎ(ˍ.Ó,out
Ͷ))continue;MyFixedPoint Ώ=Ͷ+ͷ(ʺ,false)+ͺ(ʺ,false);MyFixedPoint Έ=ˍ.å-Ώ;if(Έ<=(MyFixedPoint)0)continue;Ύ+=Ό(ˍ.Ó,Έ,Ȩ);}
return Ύ>(MyFixedPoint)0?Ύ:(MyFixedPoint)0;}bool Ε(MyDefinitionId ȴ,MyItemType Ȩ,MyFixedPoint ȸ){MyItemType Ͳ;if(!ʹ(Ȩ,out Ͳ))
return Α(ȴ,Ȩ,ȸ,false);List<MyItemType>Β=new List<MyItemType>();Β.Add(Ȩ);MyItemType ɭ=Ȩ;int ͽ=0;while(ʹ(ɭ,out Ͳ)&&ͽ++<16){Β.Add
(Ͳ);ɭ=Ͳ;}Β.Reverse();MyFixedPoint[]ɰ=new MyFixedPoint[Β.Count];ɰ[Β.Count-1]=ȸ;for(int Ʋ=Β.Count-2;Ʋ>=0;Ʋ--){MyFixedPoint
Ί=ͻ(Β[Ʋ]);ɰ[Ʋ]=ɰ[Ʋ+1]>Ί?ɰ[Ʋ+1]-Ί:(MyFixedPoint)0;}for(int Ʋ=0;Ʋ<Β.Count;Ʋ++){if(ɰ[Ʋ]<=(MyFixedPoint)0)continue;
MyDefinitionId ʺ;if(!ɀ(Β[Ʋ],out ʺ)||!Γ(ʺ,false)){Ŀ="No assembler: "+Δ(Β[Ʋ]);ȥ(Ŀ);ľ="RESERVE BLOCKED";return false;}}for(int Ʋ=0;Ʋ<Β.
Count;Ʋ++){if(ɰ[Ʋ]<=(MyFixedPoint)0)continue;MyDefinitionId ʺ;ɀ(Β[Ʋ],out ʺ);if(!Α(ʺ,Β[Ʋ],ɰ[Ʋ],false)){Ŀ=
"RESERVE queue failed: "+Δ(Β[Ʋ]);ȥ(Ŀ);ľ="RESERVE BLOCKED";return false;}}Ŀ="RESERVE scheduled "+ȸ.ToString()+" x "+Δ(Ȩ);return true;}bool Η(
string Ͱ)=>Ζ(ɧ,Ͱ,true)!=null;bool Θ(string Ͱ)=>Ζ(ɨ,Ͱ,true)!=null;bool Γ(MyDefinitionId ȴ,bool Ι){List<IMyAssembler>Κ=Ι?Û:z;
MyAssemblerMode Λ=Ι?MyAssemblerMode.Disassembly:MyAssemblerMode.Assembly;for(int Ʋ=0;Ʋ<Κ.Count;Ʋ++){IMyAssembler ʽ=Κ[Ʋ];if(ʽ!=null&&!ʽ.
Closed&&ȋ(ʽ)&&ʽ.Enabled&&ʽ.Mode==Λ&&ʽ.CanUseBlueprint(ȴ))return true;}return false;}string Ζ(string ɠ,string Μ,bool Ν){string[
]ɢ=ɠ.Split('|');for(int Ʋ=0;Ʋ<ɢ.Length;Ʋ++){int ʐ=ɢ[Ʋ].IndexOf('=');if(ʐ<0)continue;string Ξ=ɢ[Ʋ].Substring(0,ʐ);string Ο
=ɢ[Ʋ].Substring(ʐ+1);if(Ο.StartsWith("#"))Ο="Position00"+Ο.Substring(1);string Ȓ=Ξ[0]=='t'?"Tool":Ξ[0]=='a'?"Ammo":Ξ[0]==
'c'?"Consumable":Ξ[0]=='b'?"Bottle":"Seed";Ξ=Ȓ+"/"+Ξ.Substring(1);if(Ν?Ο==Μ:Ξ==Μ)return Ν?Ξ:Ο;}return null;}const string Π="tHandDrillItem=#50_HandDrill|tHandDrill2Item=#60_HandDrill2|tHandDrill3Item=#70_HandDrill3|tHandDrill4Item=#80_HandDrill4|tAngleGrinderItem=#10_AngleGrinder|tAngleGrinder2Item=#20_AngleGrinder2|tAngleGrinder3Item=#30_AngleGrinder3|tAngleGrinder4Item=#40_AngleGrinder4|tWelderItem=#90_Welder|tWelder2Item=Position0100_Welder2|tWelder3Item=Position0110_Welder3|tWelder4Item=Position0120_Welder4|tSemiAutoPistolItem=#10_SemiAutoPistol|tFullAutoPistolItem=#20_FullAutoPistol|tElitePistolItem=#30_EliteAutoPistol|tAutomaticRifleItem=#40_AutomaticRifle|tRapidFireAutomaticRifleItem=#50_RapidFireAutomaticRifle|tPreciseAutomaticRifleItem=#60_PreciseAutomaticRifle|tUltimateAutomaticRifleItem=#70_UltimateAutomaticRifle|tBasicHandHeldLauncherItem=#80_BasicHandHeldLauncher|tAdvancedHandHeldLauncherItem=#90_AdvancedHandHeldLauncher|tFlareGunItem=Position0000_FlareGun|bOxygenBottle=#10_OxygenBottle|bHydrogenBottle=#20_HydrogenBottle|cMedkit=#21_Medkit|cPowerkit=#22_Powerkit"
;string ˬ(string Ȫ)=>Ζ(Π,Ȫ,false);const string ɧ="aNATO_5p56x45mm=NATO_5p56x45mmMagazine|aNATO_25x184mm=#80_NATO_25x184mmMagazine|aAutomaticRifleGun_Mag_20rd=#40_AutomaticRifleGun_Mag_20rd|aUltimateAutomaticRifleGun_Mag_30rd=#70_UltimateAutomaticRifleGun_Mag_30rd|aRapidFireAutomaticRifleGun_Mag_50rd=#50_RapidFireAutomaticRifleGun_Mag_50rd|aPreciseAutomaticRifleGun_Mag_5rd=#60_PreciseAutomaticRifleGun_Mag_5rd|aSemiAutoPistolMagazine=#10_SemiAutoPistolMagazine|aFullAutoPistolMagazine=#20_FullAutoPistolMagazine|aElitePistolMagazine=#30_ElitePistolMagazine|aAutocannonClip=#90_AutocannonClip|aMissile200mm=Position0100_Missile200mm|aMediumCalibreAmmo=Position0110_MediumCalibreAmmo|aLargeCalibreAmmo=Position0120_LargeCalibreAmmo|aSmallRailgunAmmo=Position0130_SmallRailgunAmmo|aLargeRailgunAmmo=Position0140_LargeRailgunAmmo"
+"|aFlareBox=#71_FlareBox|aAntiPersonnelTurret_Mag=#75_AntiPersonnelTurretMagazine"+
"|aMissile200mmHoming=Position0101_Missile200mmHoming"+"|aTorpedo=Position0200_Torpedo|aTorpedo_Seeking=Position0210_Torpedo_Seeking"+
"|aTorpedo_Heavy=Position0220_Torpedo_Heavy|aTorpedo_Piercing=Position0230_Torpedo_Piercing";string ˣ(string Ȫ)=>Ζ(ɧ,Ȫ,false);const string ɨ="cMammalMeatCooked=#10_CookMammalMeat|cInsectMeatCooked=#20_CookSpiderMeat|cMealPack_KelpCrisp=#30_MealPack_KelpCrisp|cMealPack_FruitBar=#40_MealPack_FruitBar|cMealPack_GardenSlaw=#50_MealPack_GardenSlaw|cMealPack_RedPellets=#60_MealPack_RedPellets|cMealPack_Chili=#70_MealPack_Chili|cMealPack_Flatbread=#80_MealPack_Flatbread|cMealPack_Ramen=#90_MealPack_Ramen|cMealPack_FruitPastry=Position0100_MealPack_FruitPastry|cMealPack_VeggieBurger=Position0110_MealPack_VeggieBurger|cMealPack_Curry=Position0120_MealPack_Curry|cMealPack_GreenPellets=Position0130_MealPack_GreenPellets|cMealPack_Dumplings=Position0140_MealPack_Dumplings|cMealPack_Spaghetti=Position0150_MealPack_Spaghetti|cMealPack_Lasagna=Position0160_MealPack_Lasagna|cMealPack_Burrito=Position0170_MealPack_Burrito|cMealPack_FrontierStew=Position0180_MealPack_FrontierStew|cMealPack_SearedSabiroid=Position0190_MealPack_SearedSabiroid|cMealPack_SteakDinner=Position0200_MealPack_SteakDinner|sFruit=#10_Seeds_Fruit|sGrain=#20_Seeds_Grain|sVegetables=#30_Seeds_Vegetables|sMushrooms=#40_Spores_Mushrooms"
;string ˡ(string Ȫ)=>Ζ(ɨ,Ȫ,false);bool Ρ(MyDefinitionId ȴ){foreach(KeyValuePair<string,MyDefinitionId>ʻ in Ľ)if(ʻ.Value==
ȴ)return true;string Ͱ=ȴ.SubtypeName;if(Θ(Ͱ))return true;if(Η(Ͱ))return true;if(Ζ(Π,Ͱ,true)!=null)return true;string[]ɦ=
new string[]{"ConstructionComponent","MetalGrid","InteriorPlate","SteelPlate","GirderComponent","SmallTube","LargeTube",
"MotorComponent","Display","BulletproofGlass","ComputerComponent","ReactorComponent","ThrustComponent","GravityGeneratorComponent",
"MedicalComponent","RadioCommunicationComponent","DetectorComponent","ExplosivesComponent","SolarCell","PowerCell","Superconductor",
"Position0030_Canvas"};for(int Ʋ=0;Ʋ<ɦ.Length;Ʋ++)if(Ͱ==ɦ[Ʋ])return true;return false;}void ǀ(){if(z.Count==0)return;if(Ĺ>=z.Count)Ĺ=0;
IMyAssembler ʽ=z[Ĺ];Ĺ++;if(ʽ==null||ʽ.Closed||Ȉ(ʽ))return;List<MyProductionItem>Σ=new List<MyProductionItem>();ʽ.GetQueue(Σ);int Τ=0
;for(int Ʋ=0;Ʋ<Σ.Count&&!ǟ();Ʋ++){MyDefinitionId Ȃ=Σ[Ʋ].BlueprintId;if(Ρ(Ȃ))continue;string ʺ=Ȃ.ToString();if(ı.Add(ʺ)){Τ
++;ķ=true;}}if(Τ>0)Ŀ="Learned "+Τ+" unknown blueprint(s)";}void Ǎ(){if(!ķ)return;string ʓ=Me.CustomData??"";int ʇ,ʈ;ʉ(ʓ,e,
f,out ʇ,out ʈ);if(ʇ<0||ʈ<0){ķ=false;return;}string ʊ=ʓ.Substring(ʇ+e.Length,ʈ-(ʇ+e.Length));string[]ʍ=ʊ.Split('\n');List<
string>Υ=new List<string>();HashSet<string>Φ=new HashSet<string>(StringComparer.OrdinalIgnoreCase);bool ʛ=false;for(int Ʋ=0;Ʋ<
ʍ.Length;Ʋ++){string ʏ=ʍ[Ʋ].TrimEnd('\r');string ʨ=ʏ.Trim();const string Χ="# Seen: ";if(ʨ.StartsWith(Χ,StringComparison.
OrdinalIgnoreCase)){string ˠ=ʨ.Substring(Χ.Length).Trim();MyDefinitionId ʺ;if(MyDefinitionId.TryParse(ˠ,out ʺ)&&Ρ(ʺ)){ʛ=true;continue;}Φ.
Add(ˠ);}Υ.Add(ʏ);}List<string>Ψ=new List<string>();foreach(string ʺ in ı){MyDefinitionId Ȃ;if(MyDefinitionId.TryParse(ʺ,out
Ȃ)&&Ρ(Ȃ))continue;if(!Φ.Contains(ʺ))Ψ.Add(ʺ);}Ψ.Sort(StringComparer.OrdinalIgnoreCase);if(Ψ.Count==0&&!ʛ){ķ=false;return;
}string ʑ="";for(int Ʋ=0;Ʋ<Υ.Count;Ʋ++)ʑ+=Υ[Ʋ]+"\n";for(int Ʋ=0;Ʋ<Ψ.Count;Ʋ++)ʑ+="# Seen: "+Ψ[Ʋ]+"\n";if(!ʖ(ʓ.Substring(0
,ʇ+e.Length)+ʑ+ʓ.Substring(ʈ)))return;ķ=false;}MyFixedPoint ͺ(MyDefinitionId ȴ,bool Ι){MyFixedPoint ȶ=(MyFixedPoint)0;
foreach(í ȫ in î)if(ȫ.ê==ȴ&&ȫ.ì==Ι)ȶ+=ȫ.ë;return ȶ;}MyFixedPoint Ω(MyDefinitionId ȴ){MyFixedPoint ȶ=ͺ(ȴ,true);for(int Ʋ=0;Ʋ<ó.
Count;Ʋ++)if(ó[Ʋ].ê==ȴ)ȶ+=ó[Ʋ].ï;return ȶ;}MyFixedPoint Ϊ(MyDefinitionId ȴ){if(Ć&&č==ȴ)return ď;return(MyFixedPoint)0;}
MyFixedPoint ͷ(MyDefinitionId ȴ,bool Ι){MyFixedPoint ȶ=(MyFixedPoint)0;List<MyProductionItem>ȳ=new List<MyProductionItem>();List<
IMyAssembler>Κ=Ι?Û:z;for(int ʽ=0;ʽ<Κ.Count;ʽ++){IMyAssembler Ϋ=Κ[ʽ];if(Ϋ==null||Ϋ.Closed||!ȋ(Ϋ)||!Ϋ.Enabled)continue;if(Ι&&ά(Ϋ))
continue;ȳ.Clear();Ϋ.GetQueue(ȳ);for(int Σ=0;Σ<ȳ.Count;Σ++)if(ȳ[Σ].BlueprintId==ȴ)ȶ+=ȳ[Σ].Amount;}return ȶ;}bool Α(
MyDefinitionId ȴ,MyItemType Ɏ,MyFixedPoint ȸ,bool Ι){if(ȸ<=(MyFixedPoint)0)return false;List<IMyAssembler>Κ=Ι?Û:z;List<IMyAssembler>έ=
new List<IMyAssembler>();for(int Ʋ=0;Ʋ<Κ.Count;Ʋ++){IMyAssembler Ϋ=Κ[Ʋ];if(Ϋ==null||Ϋ.Closed||!ȋ(Ϋ)||!Ϋ.Enabled)continue;
MyAssemblerMode Λ=Ι?MyAssemblerMode.Disassembly:MyAssemblerMode.Assembly;if(Ϋ.Mode!=Λ)continue;if(!Ϋ.CanUseBlueprint(ȴ))continue;έ.Add(
Ϋ);}if(έ.Count==0)return false;int ή=(int)Math.Ceiling((double)(decimal)ȸ);MyFixedPoint ί=(MyFixedPoint)0;for(int Ʋ=0;Ʋ<έ
.Count;Ʋ++){int ΰ=ή/έ.Count;int α=ή%έ.Count;int β=ΰ+(Ʋ<α?1:0);MyFixedPoint γ=(MyFixedPoint)β;if(γ<=(MyFixedPoint)0)
continue;í ȫ=new í();ȫ.é=έ[Ʋ].EntityId;ȫ.ê=ȴ;ȫ.Ó=Ɏ;ȫ.ë=γ;ȫ.ì=Ι;î.Enqueue(ȫ);ί+=γ;}Ŀ="RESERVE scheduled "+ȸ.ToString()+" x "+Δ(Ɏ)
+" across "+έ.Count+(Ι?" disassembler(s)":" assembler(s)");return ί>(MyFixedPoint)0;}void Ǘ(){bool δ=î.Count>0||ó.Count>0
;î.Clear();ó.Clear();ă.Clear();Ć=false;ċ=0;ď=(MyFixedPoint)0;ą=false;Ċ=0;Ď=(MyFixedPoint)0;ô=0;õ=0;if(δ){Ŀ=
"Production off; cancelled";ľ="IDLE";}}void ε(){for(int Ʋ=0;Ʋ<Û.Count;Ʋ++){IMyAssembler Ϋ=Û[Ʋ];if(Ϋ==null||Ϋ.Closed||!ȋ(Ϋ))continue;if(!Ϋ.Enabled)ă
.Add(Ϋ.EntityId);}}bool Ǭ(){ε();if(ă.Count==0)return false;int ζ=Û.Count;if(ζ==0)return false;for(int ǅ=0;ǅ<ζ;ǅ++){if(ö>=
ζ)ö=0;IMyAssembler Ϋ=Û[ö++];if(Ϋ==null||Ϋ.Closed||!ȋ(Ϋ)||!ă.Contains(Ϋ.EntityId))continue;List<MyProductionItem>ȳ=new
List<MyProductionItem>();Ϋ.GetQueue(ȳ);if(ȳ.Count==0){ă.Remove(Ϋ.EntityId);Ŀ="DIS recovery done: "+Ϋ.CustomName;ľ="RESERVE";
return false;}Ϋ.RemoveQueueItem(0,ȳ[0].Amount);Ŀ="DIS clearing stale: "+Ϋ.CustomName;ľ="RESERVE";return true;}return false;}
bool ά(IMyAssembler Ϋ)=>Ϋ!=null&&ă.Contains(Ϋ.EntityId);bool Ǯ(){if(!Ù)return false;for(int ʽ=0;ʽ<Û.Count;ʽ++){IMyAssembler
Ϋ=Û[ʽ];if(Ϋ==null||Ϋ.Closed||!ȋ(Ϋ)||Ϋ.CubeGrid.EntityId!=Me.CubeGrid.EntityId||!Ϋ.Enabled||ά(Ϋ)||Ϋ.Mode!=MyAssemblerMode.
Disassembly)continue;List<MyProductionItem>Σ=new List<MyProductionItem>();Ϋ.GetQueue(Σ);if(Σ.Count<3)continue;int η=Σ.Count-1;if(η
>=2&&Σ[η-1].BlueprintId==Σ[η].BlueprintId){MyDefinitionId ȴ=Σ[η].BlueprintId;MyFixedPoint θ=Σ[η-1].Amount+Σ[η].Amount;Ϋ.
RemoveQueueItem(η,Σ[η].Amount);ą=true;Ċ=Ϋ.EntityId;Č=ȴ;Ď=θ;Ŀ="DIS merge start: "+Ϋ.CustomName;ľ="RESERVE";return true;}}return false;}
bool ǭ(){if(!ą)return false;IMyAssembler Ϋ=GridTerminalSystem.GetBlockWithId(Ċ)as IMyAssembler;if(Ϋ==null||Ϋ.Closed||!ȋ(Ϋ)||
Ϋ.CubeGrid.EntityId!=Me.CubeGrid.EntityId||!Ϋ.Enabled||ά(Ϋ)||Ϋ.Mode!=MyAssemblerMode.Disassembly||!Ϋ.CanUseBlueprint(Č)){
Ŀ="Waiting for assembler";ľ="RESERVE";return false;}List<MyProductionItem>Σ=new List<MyProductionItem>();Ϋ.GetQueue(Σ);
int η=Σ.Count-1;if(η>=0&&Σ[η].BlueprintId==Č){if(Σ[η].Amount==Ď){ą=false;Ċ=0;Ď=(MyFixedPoint)0;return false;}Ϋ.
RemoveQueueItem(η,Σ[η].Amount);Ŀ="DIS merge rebuild: "+Ϋ.CustomName;ľ="RESERVE";return true;}if(η<0||Σ[η].BlueprintId!=Č){if(!Ȼ(Ϋ,Č,Ď,Σ
)){Ŀ="Disassembly merge failed";ľ="RESERVE";return false;}Ŀ="DIS merged tail: "+Ϋ.CustomName;ľ="RESERVE";ą=false;Ċ=0;Ď=(
MyFixedPoint)0;return true;}return false;}bool ǯ(){if(!Ù||Û.Count<2)return false;if(Ć){IMyAssembler ɒ=GridTerminalSystem.
GetBlockWithId(ċ)as IMyAssembler;if(ɒ!=null&&!ɒ.Closed&&ȋ(ɒ)&&ɒ.CubeGrid.EntityId==Me.CubeGrid.EntityId&&ɒ.Enabled&&!ά(ɒ)&&ɒ.Mode==
MyAssemblerMode.Disassembly&&ɒ.CanUseBlueprint(č)){List<MyProductionItem>ι=new List<MyProductionItem>();ɒ.GetQueue(ι);if(!Ȼ(ɒ,č,ď,ι)){Ŀ
="Disassembly queue full";ľ="RESERVE";return false;}Ŀ="DISASSEMBLY rescued "+ď.ToString()+" -> "+ɒ.CustomName;ľ="RESERVE"
;Ć=false;ċ=0;ď=(MyFixedPoint)0;return true;}Ŀ="DIS rescue: no target";ľ="RESERVE";return false;}List<IMyAssembler>κ=new
List<IMyAssembler>();List<List<MyProductionItem>>λ=new List<List<MyProductionItem>>();int μ=-1;for(int Ʋ=0;Ʋ<Û.Count;Ʋ++){
IMyAssembler Ϋ=Û[Ʋ];if(Ϋ==null||Ϋ.Closed||!ȋ(Ϋ)||Ϋ.CubeGrid.EntityId!=Me.CubeGrid.EntityId||!Ϋ.Enabled||ά(Ϋ)||Ϋ.Mode!=
MyAssemblerMode.Disassembly)continue;List<MyProductionItem>Σ=new List<MyProductionItem>();Ϋ.GetQueue(Σ);κ.Add(Ϋ);λ.Add(Σ);if(Σ.Count==0
&&μ<0)μ=κ.Count-1;}if(κ.Count<2||μ<0)return false;IMyAssembler ν=κ[μ];int ξ=-1;int ο=-1;MyFixedPoint π=(MyFixedPoint)0;
MyDefinitionId ȴ=default(MyDefinitionId);for(int ρ=0;ρ<κ.Count;ρ++){if(ρ==μ)continue;List<MyProductionItem>Σ=λ[ρ];for(int ɸ=1;ɸ<Σ.
Count;ɸ++){if(!ν.CanUseBlueprint(Σ[ɸ].BlueprintId))continue;if(Σ[ɸ].Amount>π){ξ=ρ;ο=ɸ;π=Σ[ɸ].Amount;ȴ=Σ[ɸ].BlueprintId;}}}if(
ξ<0||ο<0)return false;MyFixedPoint ς=(MyFixedPoint)Math.Floor((double)π/2.0);const int σ=100;if(ς<(MyFixedPoint)σ)return
false;κ[ξ].RemoveQueueItem(ο,ς);Ć=true;ċ=ν.EntityId;č=ȴ;ď=ς;Ŀ="DIS rescuing: "+ς.ToString()+" from "+κ[ξ].CustomName+" -> "+ν
.CustomName;ľ="RESERVE";return true;}void ǰ(){if(!Ù){Ǘ();return;}while(ó.Count>0&&ó[0].ï<(MyFixedPoint)1)ó.RemoveAt(0);if
(ó.Count==0||Û.Count==0)return;if(ô>=ó.Count)ô=0;ò τ=ó[ô];int υ=Û.Count;for(int ǅ=0;ǅ<υ;ǅ++){if(õ>=υ)õ=0;IMyAssembler φ=Û
[õ++];if(φ==null||φ.CubeGrid.EntityId!=Me.CubeGrid.EntityId||!φ.Enabled||ά(φ)||φ.Mode!=MyAssemblerMode.Disassembly||!φ.
CanUseBlueprint(τ.ê))continue;if(τ.ð<=0){int χ=0;for(int ρ=0;ρ<Û.Count;ρ++){IMyAssembler ψ=Û[ρ];if(ψ!=null&&ψ.CubeGrid.EntityId==Me.
CubeGrid.EntityId&&ψ.Enabled&&!ά(ψ)&&ψ.Mode==MyAssemblerMode.Disassembly&&ψ.CanUseBlueprint(τ.ê))χ++;}if(χ<1){Ŀ=
"No disassembler";ľ="RESERVE";return;}τ.ð=χ;τ.ñ=0;}int ω=τ.ð-τ.ñ;if(ω<1)ω=1;double ϊ=Math.Ceiling((double)τ.ï/ω);if(ϊ>(double)τ.ï)ϊ=Math.
Floor((double)τ.ï);if(ϊ<1)ϊ=1;List<MyProductionItem>ϋ=new List<MyProductionItem>();φ.GetQueue(ϋ);if(!Ȼ(φ,τ.ê,(MyFixedPoint)ϊ,
ϋ))continue;Ë=DateTime.UtcNow;τ.ï-=(MyFixedPoint)ϊ;τ.ñ++;Ŀ="DISASSEMBLY queued "+ϊ.ToString("0")+" x "+τ.Ó.SubtypeId+
" -> "+φ.CustomName;ľ="RESERVE";if(τ.ï<(MyFixedPoint)1)ó.RemoveAt(ô);else ô++;if(ô>=ó.Count)ô=0;return;}Ŀ=
"No disassembly capacity";ľ="RESERVE";}string Δ(MyItemType Ȩ){string Ͱ=Ȩ.SubtypeId.ToString();if(Ͱ.StartsWith("MealPack_"))return Ͱ.Substring(9).
Replace("_"," ");if(Ͱ=="NATO_25x184mm")return"Gatling Ammo";if(Ͱ=="NATO_5p56x45mm")return"5.56mm Ammo";if(Ͱ=="Missile200mm")
return"Missiles";if(Ͱ=="AutocannonClip")return"Autocannon Ammo";if(Ͱ=="MediumCalibreAmmo")return"Assault Cannon Ammo";if(Ͱ==
"LargeCalibreAmmo")return"Artillery Ammo";if(Ͱ=="SmallRailgunAmmo")return"Small Railgun Ammo";if(Ͱ=="LargeRailgunAmmo")return
"Large Railgun Ammo";if(Ͱ=="FlareBox")return"Countermeasure Flares";if(Ͱ=="AntiPersonnelTurret_Mag")return"Anti-Personnel Turret Magazine";
if(Ͱ=="Missile200mmHoming")return"Homing Missile";if(Ͱ=="Torpedo_Seeking")return"Light Torpedo";if(Ͱ=="Torpedo_Heavy")
return"Heavy Torpedo";if(Ͱ=="Torpedo_Piercing")return"Armor Piercing Torpedo";return Ͱ.Replace("_"," ");}void Ǳ(){if(!Ù){Ǘ();
return;}while(î.Count>0){í ȫ=î.Dequeue();IMyAssembler Ϋ=GridTerminalSystem.GetBlockWithId(ȫ.é)as IMyAssembler;if(Ϋ==null||Ϋ.
Closed||!ȋ(Ϋ)||!Ϋ.Enabled)continue;MyAssemblerMode Λ=ȫ.ì?MyAssemblerMode.Disassembly:MyAssemblerMode.Assembly;if(Ϋ.Mode!=Λ){Ŀ=
"RESERVE role changed: "+Ϋ.CustomName;continue;}if(!Ϋ.CanUseBlueprint(ȫ.ê))continue;int ό=(int)Math.Ceiling((double)(decimal)ȫ.ë);if(ό<=0)
continue;Ϋ.AddQueueItem(ȫ.ê,(MyFixedPoint)ό);Ê=DateTime.UtcNow;Ŀ=(ȫ.ì?"RESERVE disassemble ":"RESERVE craft ")+ό.ToString()+
" x "+Δ(ȫ.Ó)+" -> "+Ϋ.CustomName;ľ="RESERVE";return;}}void ώ(int ύ){ø++;if(ø>=ύ){ø=0;}}void Ǌ(List<è>ɫ)=>ɫ.Sort(delegate(è ʽ,
è Ƕ){string ˀ=Ȱ(ʽ.Ó)??"Other";string ˁ=Ȱ(Ƕ.Ó)??"Other";int Ȁ=StringComparer.OrdinalIgnoreCase.Compare(ˀ,ˁ);if(Ȁ!=0)return
Ȁ;return StringComparer.OrdinalIgnoreCase.Compare(Δ(ʽ.Ó),Δ(Ƕ.Ó));});void ǋ(){if(!Ɠ)return;Ɠ=false;for(int Ʋ=0;Ʋ<đ.Count;Ʋ
++){if(đ[Ʋ].Ó.Equals(Ƣ)){Ɔ=Ʋ;Ϗ();return;}}int ζ=đ.Count+1;if(Ɔ>=ζ)Ɔ=ζ-1;if(Ɔ<0)Ɔ=0;Ϗ();}void ǁ(){List<è>ɫ=ǉ();đ=ǉ(true);Ǌ(
đ);if(ɫ.Count==0||(z.Count==0&&Û.Count==0)){return;}if(ø>=ɫ.Count)ø=0;int ϐ=ø;è ɬ=ɫ[ϐ];ώ(ɫ.Count);MyDefinitionId ȴ;if(!ɀ(
ɬ.Ó,out ȴ))return;MyFixedPoint Ͷ;ˎ(ɬ.Ó,out Ͷ);MyFixedPoint ϑ=ͷ(ȴ,false);MyFixedPoint ϒ=ͺ(ȴ,false);MyFixedPoint Ώ=Ͷ+ϑ+ϒ;if
(!ɬ.ç&&Ώ<ɬ.ä){MyFixedPoint ɰ=ɬ.å-Ώ;if(Ε(ȴ,ɬ.Ó,ɰ))ľ="RESERVE";return;}if((ɬ.ç&&Ͷ>(MyFixedPoint)0)||(!ɬ.ç&&ɬ.æ>(
MyFixedPoint)0&&Ͷ>ɬ.æ)){MyFixedPoint ϓ=ͷ(ȴ,true);MyFixedPoint ϔ=Ϊ(ȴ);MyFixedPoint ϕ=ɬ.ç?ΐ(ɬ.Ó):ɬ.å;MyFixedPoint ɲ=Ͷ-ϕ-ϓ-ϔ-Ω(ȴ);if(ɲ
<=(MyFixedPoint)0)return;if(!Γ(ȴ,true)){Ŀ="No disassembler: "+Δ(ɬ.Ó);ȥ(Ŀ);ľ="RESERVE BLOCKED";return;}ò τ=new ò();τ.Ó=ɬ.Ó;
τ.ê=ȴ;τ.ï=ɲ;ó.Add(τ);Ŀ="RESERVE queued: "+ɲ.ToString()+" x "+ɬ.Ó.SubtypeId;ľ="RESERVE";}}void ǐ(IMyCargoContainer ǎ){
string ʓ=ǎ.CustomData??"";int ʇ,ʈ;ʉ(ʓ,Q,R,out ʇ,out ʈ);if(ʇ>=0&&ʈ<0){Ŀ="Bad STOCK config: "+ǎ.CustomName+" - left untouched";ȥ
(Ŀ);return;}if(ʇ<0){string ʘ=ϖ();string ʕ=ʗ(ʓ)+ʘ;if(ʕ!=ʓ)ǎ.CustomData=ʕ;return;}int ʔ=ʇ+Q.Length;string ʊ=ʓ.Substring(ʔ,ʈ
-ʔ);HashSet<string>ϗ=new HashSet<string>(StringComparer.OrdinalIgnoreCase);string[]ʍ=ʊ.Split('\n');for(int Ʋ=0;Ʋ<ʍ.Length
;Ʋ++){string ʨ=ʍ[Ʋ].Trim();if(ʨ.Length==0||ʨ.StartsWith("#"))continue;int ʐ=ʨ.IndexOf('=');if(ʐ<=0)continue;string Ȫ=ʨ.
Substring(0,ʐ).Trim();if(Ȫ.Length>0)ϗ.Add(Ȫ);}List<string>Ϙ=new List<string>();foreach(string Ȫ in Ĳ.Keys)if(!ϗ.Contains(Ȫ))Ϙ.Add
(Ȫ);if(Ϙ.Count==0)return;Ϙ.Sort(StringComparer.OrdinalIgnoreCase);string ϙ="";if(ʈ>0&&ʓ[ʈ-1]!='\n')ϙ+="\n";for(int Ʋ=0;Ʋ<
Ϙ.Count;Ʋ++)ϙ+=Ϙ[Ʋ]+"=0\n";string Ϛ=ʓ.Substring(0,ʈ)+ϙ+ʓ.Substring(ʈ);if(Ϛ!=ʓ)ǎ.CustomData=Ϛ;}string ϖ(){List<string>ʹ=
new List<string>(Ĳ.Keys);ʹ.Sort(StringComparer.OrdinalIgnoreCase);string ʘ=Q+"\n";ʘ+=
"# Exact desired quantity. 0 = do not stock.\n";for(int Ʋ=0;Ʋ<ʹ.Count;Ʋ++)ʘ+=ʹ[Ʋ]+"=0\n";ʘ+=R;return ʘ;}List<Ī>ɪ(IMyCargoContainer ǎ){List<Ī>ɫ=new List<Ī>();string ʄ=ǎ
.CustomData??"";int ʇ=ʄ.IndexOf(Q,StringComparison.Ordinal);int ʈ=ʇ>=0?ʄ.IndexOf(R,ʇ,StringComparison.Ordinal):-1;if(ʇ<0
||ʈ<=ʇ)return ɫ;string ʊ=ʄ.Substring(ʇ+Q.Length,ʈ-(ʇ+Q.Length));string[]ʍ=ʊ.Split('\n');for(int Ʋ=0;Ʋ<ʍ.Length;Ʋ++){string
ʨ=ʍ[Ʋ].Trim();if(ʨ.Length==0||ʨ.StartsWith("#"))continue;int ʐ=ʨ.IndexOf('=');if(ʐ<=0)continue;string Ȫ=ʨ.Substring(0,ʐ).
Trim();string ϛ=ʨ.Substring(ʐ+1).Trim();MyItemType ɞ;if(!Ĳ.TryGetValue(Ȫ,out ɞ))continue;decimal Ϝ;if(!decimal.TryParse(ϛ,
out Ϝ)||Ϝ<0)continue;MyFixedPoint ɒ=(MyFixedPoint)Ϝ;Ī ɬ=new Ī();ɬ.Ó=ɞ;ɬ.å=ɒ;ɫ.Add(ɬ);}return ɫ;}string ɛ(MyItemType ɞ){
string Ȓ=Ȱ(ɞ);if(Ȓ==null)Ȓ="Other";return Ȓ+"/"+ɞ.SubtypeId.ToString();}string Ϟ(string ʋ){if(ʋ==null)return null;string ϝ=ʋ.
Trim();if(ϝ.Equals("Ore",StringComparison.OrdinalIgnoreCase)||ϝ.Equals("Ores",StringComparison.OrdinalIgnoreCase))return
"Ore";if(ϝ.Equals("Ingot",StringComparison.OrdinalIgnoreCase)||ϝ.Equals("Ingots",StringComparison.OrdinalIgnoreCase))return
"Ingot";if(ϝ.Equals("Component",StringComparison.OrdinalIgnoreCase)||ϝ.Equals("Components",StringComparison.OrdinalIgnoreCase))
return"Component";if(ϝ.Equals("Ammo",StringComparison.OrdinalIgnoreCase))return"Ammo";if(ϝ.Equals("Tool",StringComparison.
OrdinalIgnoreCase)||ϝ.Equals("Tools",StringComparison.OrdinalIgnoreCase))return"Tool";if(ϝ.Equals("Bottle",StringComparison.
OrdinalIgnoreCase)||ϝ.Equals("Bottles",StringComparison.OrdinalIgnoreCase))return"Bottle";if(ϝ.Equals("Seed",StringComparison.
OrdinalIgnoreCase)||ϝ.Equals("Seeds",StringComparison.OrdinalIgnoreCase))return"Seed";if(ϝ.Equals("Consumable",StringComparison.
OrdinalIgnoreCase)||ϝ.Equals("Consumables",StringComparison.OrdinalIgnoreCase))return"Consumable";if(ϝ.Equals("Misc",StringComparison.
OrdinalIgnoreCase)||ϝ.Equals("MISC",StringComparison.OrdinalIgnoreCase))return"Misc";if(ϝ.Equals("Ignore",StringComparison.
OrdinalIgnoreCase))return"Ignore";return null;}void ǘ(){ĳ.Clear();string ʄ=Me.CustomData??"";int ʇ,ʈ;ʉ(ʄ,Z,d,out ʇ,out ʈ);if(ʇ<0||ʈ<0)
return;string ʊ=ʄ.Substring(ʇ+Z.Length,ʈ-(ʇ+Z.Length));string[]ʍ=ʊ.Split('\n');for(int Ʋ=0;Ʋ<ʍ.Length;Ʋ++){string ʨ=ʍ[Ʋ].Trim(
);if(ʨ.Length==0||ʨ.StartsWith("#"))continue;int ʐ=ʨ.IndexOf('=');if(ʐ<=0)continue;string Ȫ=ʨ.Substring(0,ʐ).Trim();
string ʋ=ʨ.Substring(ʐ+1).Trim();string Ȓ=Ϟ(ʋ);if(Ȓ!=null)ĳ[Ȫ]=Ȓ;}}string ϟ(MyItemType ɞ)=>ɞ.TypeId.ToString()+"/"+ɞ.SubtypeId
.ToString();void Ϡ(MyItemType ɞ){string Ȫ=ϟ(ɞ);if(ĳ.ContainsKey(Ȫ))return;if(İ.Add(Ȫ)){ȥ("Unknown item: "+ɞ.SubtypeId);Ĵ=
true;}}void ǌ(){if(!Ĵ||İ.Count==0)return;string ʓ=Me.CustomData??"";int ʇ,ʈ;ʉ(ʓ,Z,d,out ʇ,out ʈ);if(ʇ<0||ʈ<0)return;int ʔ=ʇ+
Z.Length;string ʊ=ʓ.Substring(ʔ,ʈ-ʔ);HashSet<string>ϡ=new HashSet<string>(StringComparer.OrdinalIgnoreCase);string[]ʍ=ʊ.
Split('\n');for(int Ʋ=0;Ʋ<ʍ.Length;Ʋ++){string ʨ=ʍ[Ʋ].Trim();if(ʨ.Length==0||ʨ.StartsWith("#"))continue;int ʐ=ʨ.IndexOf('=');
if(ʐ>0)ϡ.Add(ʨ.Substring(0,ʐ).Trim());}List<string>Ϙ=new List<string>();foreach(string Ȫ in İ)if(!ϡ.Contains(Ȫ))Ϙ.Add(Ȫ);
if(Ϙ.Count==0){Ĵ=false;return;}Ϙ.Sort(StringComparer.OrdinalIgnoreCase);string Ψ="";if(ʈ>0&&ʓ[ʈ-1]!='\n')Ψ+="\n";for(int Ʋ
=0;Ʋ<Ϙ.Count;Ʋ++)Ψ+=Ϙ[Ʋ]+"=\n";if(!ʖ(ʓ.Substring(0,ʈ)+Ψ+ʓ.Substring(ʈ)))return;Ĵ=false;ǘ();}List<string>ϣ(){List<string>ʹ
=new List<string>();if(ŝ){foreach(string Ȫ in ĳ.Keys)ʹ.Add(Ȫ);}else{foreach(string Ȫ in İ)if(!ĳ.ContainsKey(Ȫ))ʹ.Add(Ȫ);
string ʄ=Me.CustomData??"";int Ϣ=ʄ.IndexOf(Z,StringComparison.Ordinal);int ʈ=Ϣ<0?-1:ʄ.IndexOf(d,Ϣ+Z.Length,StringComparison.
Ordinal);if(ʈ>=0){string[]ʍ=ʄ.Substring(Ϣ+Z.Length,ʈ-Ϣ-Z.Length).Split('\n');for(int Ʋ=0;Ʋ<ʍ.Length;Ʋ++){string ʨ=ʍ[Ʋ].Trim();
if(ʨ.Length==0||ʨ.StartsWith("#"))continue;int ʐ=ʨ.IndexOf('=');if(ʐ<1||ʨ.Substring(ʐ+1).Trim().Length!=0)continue;string
Ȫ=ʨ.Substring(0,ʐ).Trim();if(!ĳ.ContainsKey(Ȫ)&&!ʹ.Contains(Ȫ))ʹ.Add(Ȫ);}}}ʹ.Sort(StringComparer.OrdinalIgnoreCase);
return ʹ;}string ϥ(string Ȫ){int Ϥ=Ȫ.IndexOf('/');return Ϥ>=0&&Ϥ+1<Ȫ.Length?Ȫ.Substring(Ϥ+1):Ȫ;}void ϧ(string Ȫ,string Ȓ){if(Ȫ
.Length==0)return;string ʄ=Me.CustomData??"";int ʇ=ʄ.IndexOf(Z,StringComparison.Ordinal);int ʈ=ʇ<0?-1:ʄ.IndexOf(d,ʇ+Z.
Length,StringComparison.Ordinal);if(ʈ<0){Ł="Section missing";return;}int ʔ=ʇ+Z.Length;string[]ʍ=ʄ.Substring(ʔ,ʈ-ʔ).Split('\n')
;List<string>Ȯ=new List<string>();bool ʎ=false;for(int Ʋ=0;Ʋ<ʍ.Length;Ʋ++){string ʨ=ʍ[Ʋ];int ʐ=ʨ.IndexOf('=');if(ʐ>0&&ʨ.
Substring(0,ʐ).Trim().Equals(Ȫ,StringComparison.OrdinalIgnoreCase)){if(!ʎ)Ȯ.Add(Ȫ+"="+(Ȓ??""));ʎ=true;}else Ȯ.Add(ʨ);}if(!ʎ&&Ȓ!=
null){if(Ȯ.Count>0&&Ȯ[Ȯ.Count-1].Length>0)Ȯ.Add("");Ȯ.Add(Ȫ+"="+Ȓ);}string Ϧ=string.Join("\n",Ȯ.ToArray());string ʕ=ʄ.
Substring(0,ʔ)+Ϧ+ʄ.Substring(ʈ);if(ʕ!=ʄ)ʖ(ʕ);ǘ();if(Ȓ!=null)İ.Remove(Ȫ);else İ.Add(Ȫ);Ŀ=Ȓ==null?"Classification removed":
"Classified "+ϥ(Ȫ)+" as "+Ȓ;}void Ϫ(string Ǖ){if(ř==Ř.ŗ){int ɸ=ş.Length;if(Ϩ(Ǖ,ref Ŝ,ɸ)){if(Ŝ<ɸ-1)ϧ(Ş,Ŝ==ɸ-2?null:ş[Ŝ]);ř=Ř.Ŗ;ś=0;}
return;}List<string>ʹ=ϣ();int ϩ=ʹ.Count+2;if(Ϩ(Ǖ,ref ś,ϩ)){if(ś<ʹ.Count){Ş=ʹ[ś];string ϡ;Ŝ=ĳ.TryGetValue(Ş,out ϡ)?Math.Max(0,
Array.IndexOf(ş,ϡ)):8;ř=Ř.ŗ;}else if(ś==ʹ.Count){ŝ=!ŝ;ś=0;}else{ř=Ř.Ŋ;Ś=3;}}}void ϵ(MySpriteDrawFrame ϫ,Vector2 Ϭ,Vector2 ɶ){
ϭ(ϫ,Ϭ,ɶ,ř==Ř.ŗ?"ASSIGN CATEGORY":"ITEM CLASSIFICATION");float Ξ=Ϭ.X+ɶ.X*0.08f;float Ϯ=Ϭ.Y+ɶ.Y*0.17f;float ϯ=39f;if(ř==Ř.ŗ
){ϰ(ϫ,ϱ(ϥ(Ş),32),new Vector2(Ξ,Ϯ),ƫ,0.62f,TextAlignment.LEFT);Ϯ+=37f;int ϲ=Math.Max(0,Math.Min(Ŝ-5,ş.Length-9));for(int Ʋ
=ϲ;Ʋ<Math.Min(ş.Length,ϲ+9);Ʋ++){ϳ(ϫ,Ϭ,ɶ,Ϯ,ş[Ʋ],"",Ŝ==Ʋ,Ƨ);Ϯ+=ϯ;}return;}List<string>ʹ=ϣ();ϰ(ϫ,ŝ?"ASSIGNED":
"UNCLASSIFIED",new Vector2(Ξ,Ϯ),ƫ,0.53f,TextAlignment.LEFT);Ϯ+=35f;int ȶ=ʹ.Count+2;if(ś>=ȶ)ś=ȶ-1;int ϴ=Math.Max(0,ś-7);for(int Ʋ=ϴ;Ʋ<
Math.Min(ȶ,ϴ+9);Ʋ++){string ȝ=Ʋ<ʹ.Count?ϥ(ʹ[Ʋ]):(Ʋ==ʹ.Count?(ŝ?"SHOW UNKNOWN ITEMS":"MANAGE ASSIGNED ITEMS"):"< Back");
string ʋ="";if(Ʋ<ʹ.Count&&ŝ)ĳ.TryGetValue(ʹ[Ʋ],out ʋ);ϳ(ϫ,Ϭ,ɶ,Ϯ,ϱ(ȝ,28),ʋ??"",Ʋ==ś,Ƨ);Ϯ+=ϯ;}}string Ȱ(MyItemType ɞ){string Ȫ=ϟ
(ɞ);string ί;if(ĳ.TryGetValue(Ȫ,out ί))return ί=="Ignore"?null:ί;string ɜ=ɞ.TypeId.ToString();string ˏ=ɞ.SubtypeId.
ToString();if(ɜ.EndsWith("_SeedItem")||ˏ.IndexOf("Seed",StringComparison.OrdinalIgnoreCase)>=0)return"Seed";if(ɜ.EndsWith(
"_ConsumableItem"))return"Consumable";if(ɜ.EndsWith("_PhysicalObject")&&ˏ.Equals("Grain",StringComparison.OrdinalIgnoreCase))return
"Consumable";if(ɜ.EndsWith("_Ore"))return"Ore";if(ɜ.EndsWith("_Ingot"))return"Ingot";if(ɜ.EndsWith("_Component"))return"Component";
if(ɜ.EndsWith("_AmmoMagazine"))return"Ammo";if(ɜ.EndsWith("_PhysicalGunObject"))return"Tool";if(ɜ.EndsWith(
"_OxygenContainerObject")||ɜ.EndsWith("_GasContainerObject"))return"Bottle";Ϡ(ɞ);return"Misc";}bool Ʌ(IMyTerminalBlock ǹ,string Ȓ){if(Ȓ!="Ore"&&
Ȓ!="Ingot"&&Ȓ!="Component"&&Ȓ!="Ammo"&&Ȓ!="Tool"&&Ȓ!="Bottle"&&Ȓ!="Seed"&&Ȓ!="Consumable"&&Ȓ!="Misc")return false;return
Ǐ(ǹ,"["+ɋ(Ȓ)+"]");}string ɋ(string Ȓ){if(Ȓ=="Misc")return"MISC";if(Ȓ=="Ore"||Ȓ=="Ingot"||Ȓ=="Component"||Ȓ=="Tool"||Ȓ==
"Bottle"||Ȓ=="Seed"||Ȓ=="Consumable")return Ȓ+"s";return Ȓ;}bool Ǐ(IMyTerminalBlock ǹ,string ȑ)=>ǹ.CustomName.IndexOf(ȑ,
StringComparison.OrdinalIgnoreCase)>=0;bool Ȉ(IMyTerminalBlock ǹ)=>ǹ!=null&&(Ǐ(ǹ,N)||(Ǻ(ǹ)&1)!=0);bool ȉ(IMyTerminalBlock ǹ)=>ǹ!=null&&(
Ǐ(ǹ,O)||(Ǻ(ǹ)&2)!=0);bool ȋ(IMyTerminalBlock ǹ)=>ǹ!=null&&!Ȉ(ǹ)&&!ȉ(ǹ);bool ȇ<Ϸ>(List<Ϸ>ϸ,long Ϲ)where Ϸ:class,
IMyTerminalBlock{for(int Ʋ=0;Ʋ<ϸ.Count;Ʋ++){Ϸ Ƕ=ϸ[Ʋ];if(Ƕ!=null&&Ƕ.EntityId==Ϲ)return true;}return false;}bool ǟ(){int ˌ=Runtime.
MaxInstructionCount;if(ˌ<=0)return false;return Runtime.CurrentInstructionCount>=(int)(ˌ*k);}void Ǣ(){Echo("SAC v"+A+"  "+ľ);Echo("Grids: "
+Ą.Count+"  Cargo: "+u.Count);Echo("Asm: "+z.Count+"  Ref: "+ª.Count+"  React: "+Ý.Count);Echo("Production: "+(Ù?"ON":
"OFF")+"  Reactors: "+(Ú?"ON":"OFF"));Echo("Refineries: "+(Ä?"ON":"OFF"));Echo("Jobs Xfer: "+(Ĩ.Count+Į.Count)+"  Prod: "+î.
Count);Echo("Jobs Dis: "+ó.Count+"  Ref: "+Õ.Count);Echo("Observer: "+ğ);Echo("Metadata: "+(Ǆ()?"PENDING":"CLEAR"));if(Ģ.
Count>0)Echo("Discovery: "+ý+"/"+ü);if(Ĉ)Echo("Topology refresh pending");if(û>0||!string.IsNullOrWhiteSpace(Ĝ))Echo(
"Grid retries: "+û.ToString()+"/"+ė.ToString());if(!string.IsNullOrWhiteSpace(ĝ))Echo("LCD: "+ĝ);if(!string.IsNullOrWhiteSpace(Ŀ))Echo(
"Last: "+Ŀ.Replace('\n',' ').Replace('\r',' '));if(!string.IsNullOrWhiteSpace(Ł))Echo("Warning: "+Ł.Replace('\n',' ').Replace(
'\r',' '));if(!string.IsNullOrWhiteSpace(ŀ))Echo("Fault: "+ŀ.Replace('\n',' ').Replace('\r',' '));Echo("Runtime: "+Runtime.
LastRunTimeMs.ToString("0.000")+" ms");Echo("Instructions: "+Runtime.CurrentInstructionCount+"/"+Runtime.MaxInstructionCount);Ϻ();}
void ǵ(List<IMyTerminalBlock>ǳ){Ň.Clear();long ϻ=Me.CubeGrid.EntityId;for(int Ʋ=0;Ʋ<ǳ.Count;Ʋ++){IMyTerminalBlock ǹ=ǳ[Ʋ];if(
ǹ==null||ǹ.Closed||ǹ.CubeGrid.EntityId!=ϻ)continue;int ϼ;if(!Ͻ(ǹ.CustomName,out ϼ))continue;IMyTextSurfaceProvider Ͼ=ǹ as
IMyTextSurfaceProvider;if(Ͼ==null)continue;if(ϼ<0||ϼ>=Ͼ.SurfaceCount)continue;IMyTextSurface Ͽ=Ͼ.GetSurface(ϼ);if(Ͽ==null)continue;Ͽ.
ContentType=ContentType.SCRIPT;Ͽ.Script="";Ͽ.ScriptBackgroundColor=ƥ;Ň.Add(new ņ{ł=Ͽ,Ń=ǹ.EntityId,ń=ǹ.CustomName,Ņ=ϼ});}}bool Ͻ(
string ȝ,out int ϼ){ϼ=0;if(string.IsNullOrWhiteSpace(ȝ))return false;int ͳ=ȝ.IndexOf("[SAC",StringComparison.OrdinalIgnoreCase
);while(ͳ>=0){int Ѐ=ȝ.IndexOf(']',ͳ+4);if(Ѐ<0)return false;string Ё=ȝ.Substring(ͳ+1,Ѐ-ͳ-1).Trim();if(Ё.Equals("SAC",
StringComparison.OrdinalIgnoreCase)){ϼ=0;return true;}if(Ё.StartsWith("SAC:",StringComparison.OrdinalIgnoreCase)){int ʲ;if(int.TryParse(
Ё.Substring(4).Trim(),out ʲ)&&ʲ>=0){ϼ=ʲ;return true;}}ͳ=ȝ.IndexOf("[SAC",Ѐ+1,StringComparison.OrdinalIgnoreCase);}return
false;}bool Ϩ(string Ǖ,ref int Ђ,int ζ){if(Ǖ=="up")Ђ=(Ђ+ζ-1)%ζ;else if(Ǖ=="down")Ђ=(Ђ+1)%ζ;else if(Ǖ=="action")return true;
return false;}void ǖ(string Ǖ){Š=DateTime.UtcNow;if(ř==Ř.ŉ){if(Ǖ=="action"){ř=Ř.Ŋ;Ś=0;}return;}if(ř==Ř.Ŋ){const int ζ=8;if(Ϩ(Ǖ
,ref Ś,ζ)){switch(Ś){case 0:ř=Ř.Ō;break;case 1:ř=Ř.ō;break;case 2:ř=Ř.Ő;break;case 3:ř=Ř.Ŗ;ŝ=false;ś=0;break;case 4:ř=Ř.ŋ
;break;case 5:ř=Ř.ŏ;break;case 6:ř=Ř.Ŏ;break;case 7:ř=Ř.ŉ;break;}Ś=0;}return;}if(ř==Ř.ŋ){if(Ə){int Ѓ=ƅ==5?4:6;if(Ϩ(Ǖ,ref
Ś,Ѓ)){if(ƅ==5){if(Ś<2)Є(Ś==0?1m:-1m);else if(Ś==2)Ѕ();else І();}else if(Ś==0)Є(10m);else if(Ś==1)Є(1m);else if(Ś==2)Є(-1m
);else if(Ś==3)Є(-10m);else if(Ś==4)Ѕ();else І();}return;}const int Ї=9;if(Ϩ(Ǖ,ref Ś,Ї)){if(Ś==0){Ù=!Ù;if(!Ù)Ǘ();ƚ=true;Ŀ
="Production "+(Ù?"enabled":"disabled");}else if(Ś==1){Ú=!Ú;if(Ú)Ö=false;else Ö=true;ƚ=true;Ŀ="Reactor management "+(Ú?
"enabled":"off; restoring conveyor");}else if(Ś==2){Ä=!Ä;if(Ä)Ø=false;else{Õ.Clear();Ø=true;}ƚ=true;Ŀ="Refinery management "+(Ä?
"enabled":"off; restoring conveyor");}else if(Ś>=3&&Ś<=6){Ј(Ś-1);}else if(Ś==7){ƭ=(ƭ+1)%Ʈ.Length;Ƴ();ƚ=true;Ŀ="LCD theme: "+Ʈ[ƭ];
}else{ř=Ř.Ŋ;Ś=0;}}return;}if(ř==Ř.Ŗ||ř==Ř.ŗ){Ϫ(Ǖ);return;}if(ř==Ř.Ō){Љ(Ǖ);return;}if(ř==Ř.ō){Њ(Ǖ);return;}if(ř==Ř.Ŏ){if(ũ
){const int Ћ=2;if(Ϩ(Ǖ,ref Ś,Ћ)){if(Ś==0)Ќ();ũ=false;Ś=0;}return;}const int Ѝ=6;if(Ϩ(Ǖ,ref Ś,Ѝ)){if(Ś==0){if(!ŧ){ũ=true;Ś
=1;}}else if(Ś==1){ƹ("console rescan");þ=g-1;}else if(Ś==2){Ʒ();ǘ();if(!ƍ)Ƹ();Ŀ="Config refreshed";}else if(Ś==3){ř=Ř.ő;Ś
=0;ƀ=0;}else if(Ś==4){İ.Clear();ı.Clear();Ĵ=true;ķ=true;Ŀ="Item learning reset";}else{ř=Ř.Ŋ;Ś=0;}}return;}if(ř==Ř.ő){int
ζ=(Ƌ?ŷ.Count:0)+3;if(Ϩ(Ǖ,ref Ś,ζ)){if(Ś==0)Ў();else if(Ƌ&&Ś<=ŷ.Count){ſ=Ś-1;ř=Ř.Œ;Ś=0;ƀ=0;}else if(Ś==(Ƌ?ŷ.Count:0)+1){ř=
Ř.Ŕ;Ś=0;ƀ=0;}else{ř=Ř.Ŏ;Ś=3;}}return;}if(ř==Ř.Œ){int ζ=ſ<ŷ.Count?ŷ[ſ].Count+1:1;if(Ϩ(Ǖ,ref Ś,ζ)){if(Ś==ζ-1){ř=Ř.ő;Ś=ſ+1;ƀ
=0;}else{Ɓ=ŷ[ſ][Ś];ř=Ř.œ;Ś=0;}}return;}if(ř==Ř.œ){if(Ǖ=="up"||Ǖ=="down")Ś=1-Ś;else if(Ǖ=="action"){if(Ś==0&&Ɓ>=0&&Ɓ<Ŵ.
Count)Џ(Ŵ[Ɓ].ű,true);else{ř=Ř.Œ;Ś=0;}}return;}if(ř==Ř.Ŕ){int ζ=Ƙ.Count+1;if(Ϩ(Ǖ,ref Ś,ζ)){if(Ś==ζ-1){ř=Ř.ő;Ś=(Ƌ?ŷ.Count:0)+1;
ƀ=0;}else{Ƃ=Ś;ř=Ř.ŕ;Ś=0;}}return;}if(ř==Ř.ŕ){if(Ǖ=="up"||Ǖ=="down")Ś=1-Ś;else if(Ǖ=="action"){if(Ś==0&&Ƃ>=0&&Ƃ<Ƙ.Count)Џ(
Ƙ[Ƃ],false);else{ř=Ř.Ŕ;Ś=Ƃ;}}return;}if(Ǖ=="action"){ř=Ř.Ŋ;Ś=0;}}bool Ǩ(){for(int Ʋ=0;Ʋ<Ý.Count;Ʋ++){IMyReactor ȍ=Ý[Ʋ];if
(ȍ==null||ȍ.Closed||ȍ.CubeGrid.EntityId!=Me.CubeGrid.EntityId||!ȋ(ȍ))continue;if(!ȍ.UseConveyorSystem){ȍ.
UseConveyorSystem=true;Ŀ="REACTOR auto restored: "+ȍ.CustomName;ľ="REACTOR";ļ=1;return true;}}Ö=false;Ŀ="REACTOR auto restored";return
false;}bool ǩ(){for(int Ʋ=0;Ʋ<ª.Count;Ʋ++){IMyRefinery Ȍ=ª[Ʋ];if(Ȍ==null||Ȍ.Closed||Ȍ.CubeGrid.EntityId!=Me.CubeGrid.EntityId
||!ȋ(Ȍ))continue;if(!Ȍ.UseConveyorSystem){Ȍ.UseConveyorSystem=true;Ŀ="Refinery auto on: "+Ȍ.CustomName;ľ="REFINERY";ļ=1;
return true;}}Ø=false;Ŀ="REFINERY auto restored";return false;}void Њ(string Ǖ){if(Å){int А=À;if(А<0||А>=Î.Count){Å=false;
return;}if(Ǖ=="up"&&А>0){string Б=Î[А];Î[А]=Î[А-1];Î[А-1]=Б;À--;ƚ=true;Ŀ="Refinery priority: "+Б+" -> "+(À+1);В();}else if(Ǖ==
"down"&&А<Î.Count-1){string Б=Î[А];Î[А]=Î[А+1];Î[А+1]=Б;À++;ƚ=true;Ŀ="Refinery priority: "+Б+" -> "+(À+1);В();}else if(Ǖ==
"action"){string ʃ=Î[А];Å=false;ƚ=true;Ŀ="Ref priority saved: "+ʃ+" at "+(А+1);}return;}int ζ=Î.Count+1;if(Ϩ(Ǖ,ref À,ζ)){if(À<Î.
Count){Å=true;Ŀ="Moving ref priority: "+Î[À];В();}else{ř=Ř.Ŋ;Ś=0;}}В();}void В(){const int Г=7;int ζ=Î.Count+1;if(À<0)À=0;if(
À>=ζ)À=ζ-1;if(À<Á)Á=À;if(À>=Á+Г)Á=À-Г+1;int Д=Math.Max(0,ζ-Г);if(Á>Д)Á=Д;if(Á<0)Á=0;}void Ǡ(){if(!Ä){Æ="Management OFF";
return;}if(ª.Count==0){Æ="No local refineries";return;}if(Õ.Count>0){Æ="Refinery job pending";return;}if(º>=ª.Count)º=0;
IMyRefinery Ȍ=ª[º++];if(Ȍ==null||Ȍ.Closed){Æ="Stale refinery";return;}if(!ȋ(Ȍ)){Æ="Refinery read-only";return;}if(Ȍ.CubeGrid.
EntityId!=Me.CubeGrid.EntityId){Æ="Refinery not local";return;}if(Ȍ.InventoryCount<2){Æ="Refinery lacks 2 inventories";return;}
if(Ȍ.UseConveyorSystem){Æ="Disable auto conveyor";Õ.Enqueue(new Ô{Ï=0,Ð=Ȍ.EntityId});return;}IMyInventory ȿ=Ȍ.GetInventory
(0);List<MyInventoryItem>Е=new List<MyInventoryItem>();ȿ.GetItems(Е);int З=Е.Count==0?Î.Count:Math.Min(Î.Count,Ж(Е[0].
Type.SubtypeId.ToString()));int И=int.MaxValue;IMyTerminalBlock Й=null;MyInventoryItem К=new MyInventoryItem();for(int ͳ=0;ͳ
<З;ͳ++){IMyTerminalBlock Ƀ;MyInventoryItem Л;if(!М(Ȍ,Î[ͳ])||!Н(Î[ͳ],out Ƀ,out Л))continue;И=ͳ;Й=Ƀ;К=Л;break;}È=Й==null?
"none":К.Type.SubtypeId.ToString();Ã=Й==null?-1:И;if(Е.Count>0){MyInventoryItem ɭ=Е[0];int О=Ж(ɭ.Type.SubtypeId.ToString());Ç=
ɭ.Type.SubtypeId.ToString();Â=О==int.MaxValue?-1:О;if(Й!=null&&И<О){Æ="QUEUE PREEMPT: "+Ç+" -> "+È;Õ.Enqueue(new Ô{Ï=3,Ð=
Ȍ.EntityId,Ò=ɭ.ItemId,Ó=ɭ.Type});return;}}else{Ç="none";Â=-1;}if(Е.Count==0&&Й!=null&&ȿ.CanItemsBeAdded((MyFixedPoint)
0.01m,К.Type)){Æ="QUEUE FILL: "+È;Õ.Enqueue(new Ô{Ï=2,Ð=Ȍ.EntityId,Ñ=Й.EntityId,Ò=К.ItemId,Ó=К.Type});return;}IMyInventory Ȯ=
Ȍ.GetInventory(1);List<MyInventoryItem>П=new List<MyInventoryItem>();Ȯ.GetItems(П);if(П.Count>0&&Р("Ingot")){
MyInventoryItem Ȩ=П[0];Æ="QUEUE output: "+Ȩ.Type.SubtypeId;Õ.Enqueue(new Ô{Ï=1,Ð=Ȍ.EntityId,Ò=Ȩ.ItemId,Ó=Ȩ.Type});return;}if(Е.Count>0)
{if(Й==null)Æ="No ranked ore available";else Æ="Current ore has priority";return;}Æ=Й==null?"No ranked ore available":
"EMPTY: input rejects "+È;}bool М(IMyRefinery Ȍ,string ʳ){string ˏ=Ȍ.BlockDefinition.SubtypeName;if(ˏ.IndexOf("BlastFurnace",StringComparison.
OrdinalIgnoreCase)<0&&ˏ.IndexOf("Blast Furnace",StringComparison.OrdinalIgnoreCase)<0&&ˏ.IndexOf("BasicRefinery",StringComparison.
OrdinalIgnoreCase)<0)return true;return ʳ=="Iron"||ʳ=="Nickel"||ʳ=="Cobalt"||ʳ=="Silicon"||ʳ=="Magnesium"||ʳ=="Stone"||ʳ=="Scrap";}int Ж(
string ˏ){for(int Ʋ=0;Ʋ<Î.Count;Ʋ++)if(Î[Ʋ].Equals(ˏ,StringComparison.OrdinalIgnoreCase))return Ʋ;return int.MaxValue;}bool Н(
string ˏ,out IMyTerminalBlock Ƀ,out MyInventoryItem ʎ){Ƀ=null;ʎ=new MyInventoryItem();for(int Ʋ=0;Ʋ<u.Count;Ʋ++){
IMyTerminalBlock Ƕ=u[Ʋ];if(Ƕ==null||Ƕ.Closed||Ƕ.CubeGrid.EntityId!=Me.CubeGrid.EntityId||!ȋ(Ƕ)||Ǐ(Ƕ,P)||!Ʌ(Ƕ,"Ore")||Ƕ.InventoryCount<1)
continue;IMyInventory ȏ=Ƕ.GetInventory(0);List<MyInventoryItem>ȯ=new List<MyInventoryItem>();ȏ.GetItems(ȯ);for(int ɸ=0;ɸ<ȯ.Count
;ɸ++){if(Ȱ(ȯ[ɸ].Type)=="Ore"&&ȯ[ɸ].Type.SubtypeId.ToString().Equals(ˏ,StringComparison.OrdinalIgnoreCase)&&ȯ[ɸ].Amount>(
MyFixedPoint)0){Ƀ=Ƕ;ʎ=ȯ[ɸ];return true;}}}return false;}bool Р(string Ȓ){List<IMyInventory>ɏ;if(!m.TryGetValue(Ȓ,out ɏ))return false
;for(int Ʋ=0;Ʋ<ɏ.Count;Ʋ++){IMyTerminalBlock С=ɏ[Ʋ].Owner as IMyTerminalBlock;if(С!=null&&!С.Closed&&С.CubeGrid.EntityId
==Me.CubeGrid.EntityId&&ȋ(С))return true;}return false;}MyFixedPoint Х(IMyInventory ɒ,MyItemType ɞ,MyFixedPoint Ί){if(Ί<=(
MyFixedPoint)0)return(MyFixedPoint)0;if(ɒ.CanItemsBeAdded(Ί,ɞ))return Ί;decimal Т=0m;decimal У=(decimal)Ί;for(int Ʋ=0;Ʋ<18;Ʋ++){
decimal Ф=(Т+У)/2m;if(Ф<=0m)break;if(ɒ.CanItemsBeAdded((MyFixedPoint)Ф,ɞ))Т=Ф;else У=Ф;}if(Т<0.01m)return(MyFixedPoint)0;return
(MyFixedPoint)Т;}bool Ч(IMyInventory Ʉ,IMyInventory ɒ,uint ɗ,MyItemType ɞ,bool Ц){List<MyInventoryItem>ȯ=new List<
MyInventoryItem>();Ʉ.GetItems(ȯ);for(int Ʋ=0;Ʋ<ȯ.Count;Ʋ++){if(ȯ[Ʋ].ItemId!=ɗ||ȯ[Ʋ].Type!=ɞ)continue;MyFixedPoint ȸ=Ц?Х(ɒ,ɞ,ȯ[Ʋ].Amount
):ȯ[Ʋ].Amount;if(ȸ<=(MyFixedPoint)0)return false;if(!ɒ.CanItemsBeAdded(ȸ,ɞ))ȸ=Х(ɒ,ɞ,ȯ[Ʋ].Amount);if(ȸ<=(MyFixedPoint)0)
return false;return Ʉ.TransferItemTo(ɒ,Ʋ,null,true,ȸ);}return false;}bool Ш(IMyInventory Ʉ,uint ɗ,MyItemType ɞ,string Ȓ){List<
IMyInventory>ɏ;if(!m.TryGetValue(Ȓ,out ɏ))return false;for(int Ʋ=0;Ʋ<ɏ.Count;Ʋ++){IMyInventory ɒ=ɏ[Ʋ];if(ɒ==null||ɒ==Ʉ)continue;
IMyTerminalBlock С=ɒ.Owner as IMyTerminalBlock;if(С==null||С.Closed||С.CubeGrid.EntityId!=Me.CubeGrid.EntityId||!ȋ(С))continue;if(Ч(Ʉ,ɒ,
ɗ,ɞ,true))return true;}return false;}void Ǫ(){if(Õ.Count==0)return;Ô ȫ=Õ.Dequeue();IMyRefinery Ȍ=GridTerminalSystem.
GetBlockWithId(ȫ.Ð)as IMyRefinery;if(Ȍ==null||Ȍ.Closed||!ȋ(Ȍ)||Ȍ.CubeGrid.EntityId!=Me.CubeGrid.EntityId||Ȍ.InventoryCount<2){Ŀ=
"Stale refinery job";return;}if(ȫ.Ï==0){if(Ȍ.UseConveyorSystem){Ȍ.UseConveyorSystem=false;Ì=DateTime.UtcNow;Ŀ="Refinery conveyor off: "+Ȍ.
CustomName;ľ="REFINERY";ļ=1;Ì=DateTime.UtcNow;}return;}if(ȫ.Ï==1){if(Ш(Ȍ.GetInventory(1),ȫ.Ò,ȫ.Ó,"Ingot")){Ŀ="REFINERY emptied "+ȫ
.Ó.SubtypeId+" from "+Ȍ.CustomName;ľ="REFINERY";ļ=1;Ì=DateTime.UtcNow;}else{Ł="REFINERY needs local [Ingots]";Ŀ=Ł;}return
;}if(ȫ.Ï==3){if(Ш(Ȍ.GetInventory(0),ȫ.Ò,ȫ.Ó,"Ore")){Ŀ="REFINERY preempted "+ȫ.Ó.SubtypeId+" from "+Ȍ.CustomName;ľ=
"REFINERY";ļ=1;Ì=DateTime.UtcNow;}else{Ł="REFINERY needs local [Ores]";Ŀ=Ł;}return;}IMyTerminalBlock Ƀ=GridTerminalSystem.
GetBlockWithId(ȫ.Ñ);if(Ƀ==null||Ƀ.Closed||Ƀ.InventoryCount<1||Ƀ.CubeGrid.EntityId!=Me.CubeGrid.EntityId||!ȋ(Ƀ)){Ŀ=
"Stale refinery fill";return;}if(Ч(Ƀ.GetInventory(0),Ȍ.GetInventory(0),ȫ.Ò,ȫ.Ó,true)){Ŀ="REFINERY filled "+Ȍ.CustomName+" with "+ȫ.Ó.
SubtypeId;ľ="REFINERY";ļ=1;Ì=DateTime.UtcNow;}else{Ŀ="REFINERY deferred: "+Ȍ.CustomName;}}void Љ(string Ǖ){if(ƒ){bool Щ=Ɖ==2;int
ɸ=Щ?11:10;if(Ϩ(Ǖ,ref Ś,ɸ)){if(Ś==0)Ъ(1000m);else if(Ś==1)Ъ(100m);else if(Ś==2)Ъ(10m);else if(Ś==3)Ъ(1m);else if(Ś==4)Ъ(-
1m);else if(Ś==5)Ъ(-10m);else if(Ś==6)Ъ(-100m);else if(Ś==7)Ъ(-1000m);else if(Щ&&Ś==8)Ơ=0m;else if(Ś==(Щ?9:8))Ы();else Ь()
;}return;}if(Ɛ){const int ɸ=6;if(Ϩ(Ǖ,ref ƈ,ɸ)){if(ƈ<=2)Э(ƈ);else if(ƈ==3)Ƒ=!Ƒ;else if(ƈ==4)Ю();else Я();}return;}int ζ=đ.
Count+1;if(ζ<1)ζ=1;if(Ɔ>=ζ)Ɔ=ζ-1;if(Ϩ(Ǖ,ref Ɔ,ζ)){if(Ɔ<đ.Count)а(đ[Ɔ]);else{ř=Ř.Ŋ;Ś=0;Ɔ=0;Ƈ=0;}}Ϗ();}void Ϗ(){const int б=5;
if(Ɔ<Ƈ)Ƈ=Ɔ;if(Ɔ>=Ƈ+б)Ƈ=Ɔ-б+1;if(Ƈ<0)Ƈ=0;}void а(è ɬ){Ɛ=true;ơ=ɬ.Ó;Ƒ=ɬ.ç;Ɲ=ɬ.ç?0m:(decimal)ɬ.ä;ƞ=ɬ.ç?0m:(decimal)ɬ.å;Ɵ=ɬ.ç?
0m:(decimal)ɬ.æ;ƈ=0;Ś=0;}void Э(int в){ƒ=true;Ɖ=в;Ơ=в==0?Ɲ:(в==1?ƞ:Ɵ);Ś=0;}void Ъ(decimal г){Ơ+=г;if(Ơ<0m)Ơ=0m;if(Ơ>
1000000m)Ơ=1000000m;if(Ɖ==0&&Ơ>ƞ)Ơ=ƞ;else if(Ɖ==2&&Ơ>0m&&Ơ<ƞ)Ơ=ƞ;}void Ы(){decimal ϝ=Math.Round(Ơ,0,MidpointRounding.
AwayFromZero);if(ϝ<0m)ϝ=0m;if(Ɖ==0){if(ϝ>ƞ)ϝ=ƞ;Ɲ=ϝ;}else if(Ɖ==1){ƞ=ϝ;if(Ɲ>ƞ)Ɲ=ƞ;if(Ɵ>0m&&Ɵ<ƞ)Ɵ=ƞ;}else{if(ϝ>0m&&ϝ<ƞ)ϝ=ƞ;Ɵ=ϝ;}ƒ=
false;Ɖ=-1;Ś=0;}void Ь(){ƒ=false;Ɖ=-1;Ś=0;}bool д(){if(Ƒ)return true;if(Ɲ<0m||ƞ<Ɲ||Ɵ<0m)return false;if(Ɵ!=0m&&Ɵ<ƞ)return
false;return true;}void Ю(){if(!д()){ȥ("RESERVE edit invalid: require MIN <= TARGET <= MAX (or MAX=0)");Ŀ=
"RESERVE edit rejected";return;}string Ȫ=ɛ(ơ);string ʋ=Ƒ?"RECYCLE":((long)Ɲ).ToString()+","+((long)ƞ).ToString()+","+((long)Ɵ).ToString();ƣ=Ȫ;Ƥ
=ʋ;Ƣ=ơ;Ɠ=true;Ɣ=true;Ɛ=false;ƒ=false;Ŀ="RESERVE pending: "+Δ(ơ);þ=g-1;}void Я(){Ɛ=false;ƒ=false;Ɖ=-1;Ś=0;}void Ϻ(){if(Ň.
Count==0)return;ň=!ň;if(ř!=Ř.ŉ&&(DateTime.UtcNow-Š).TotalSeconds>=š){ř=Ř.ŉ;Ś=0;}for(int Ʋ=Ň.Count-1;Ʋ>=0;Ʋ--){ņ ɒ=Ň[Ʋ];if(ɒ==
null||ɒ.ł==null){Ň.RemoveAt(Ʋ);continue;}try{е(ɒ.ł);}catch(Exception ж){string з=ɒ.ń+": "+ж.GetType().Name+": "+ж.Message;if
(!з.Equals(ĝ,StringComparison.Ordinal)){ĝ=з;Ɍ("LCD: "+з);}}}}void е(IMyTextSurface Ͽ){Vector2 и=Ͽ.SurfaceSize;Vector2 й=Ͽ
.TextureSize;Vector2 к=(й-и)*0.5f;using(MySpriteDrawFrame ϫ=Ͽ.DrawFrame()){if(ň)ϫ.Add(new MySprite());л(ϫ,к+и*0.5f,и,ƥ);
if(ř==Ř.ŉ)м(ϫ,к,и);else if(ř==Ř.Ŋ)н(ϫ,к,и);else if(ř==Ř.Ő)о(ϫ,к,и);else if(ř==Ř.ŏ)п(ϫ,к,и);else if(ř==Ř.ŋ)р(ϫ,к,и);else if
(ř==Ř.Ō)с(ϫ,к,и);else if(ř==Ř.Ŗ||ř==Ř.ŗ)ϵ(ϫ,к,и);else if(ř==Ř.ō)т(ϫ,к,и);else if(ř==Ř.Ŏ)у(ϫ,к,и);else if(ř==Ř.ő)ф(ϫ,к,и);
else if(ř==Ř.Œ)х(ϫ,к,и);else if(ř==Ř.œ)ц(ϫ,к,и,false);else if(ř==Ř.Ŕ)ч(ϫ,к,и);else if(ř==Ř.ŕ)ц(ϫ,к,и,true);else ш(ϫ,к,и);}}
bool ъ(DateTime щ)=>щ!=DateTime.MinValue&&(DateTime.UtcNow-щ).TotalSeconds<=l;void м(MySpriteDrawFrame ϫ,Vector2 Ϭ,Vector2 ɶ
){float Ξ=Ϭ.X+ɶ.X*0.06f;float Ο=Ϭ.X+ɶ.X*0.94f;float ϲ=Ϭ.Y+ɶ.Y*0.06f;float ы=Ϭ.X+ɶ.X*0.5f;ϰ(ϫ,"SAC",new Vector2(Ξ,ϲ),Ƨ,
1.42f,TextAlignment.LEFT);ϰ(ϫ,"SYSTEMS AUTOMATION COORDINATOR",new Vector2(Ο,ϲ+3f),ƨ,0.60f,TextAlignment.RIGHT);float Ϯ=ϲ+50f
;Color ь=ƪ;string э="NORMAL";if(Ģ.Count>0||Ĉ){э="DISCOVERY";ь=ƫ;}л(ϫ,new Vector2(ы,Ϯ+18f),new Vector2(ɶ.X*0.88f,40f),Ʃ);ϰ
(ϫ,"STATUS",new Vector2(Ξ+8f,Ϯ+6f),Ƨ,0.68f,TextAlignment.LEFT);ϰ(ϫ,э,new Vector2(Ο-8f,Ϯ+5f),ь,0.80f,TextAlignment.RIGHT);
Ϯ+=66f;ю(ϫ,Ξ,Ο,Ϯ,"Connected grids",Ą.Count.ToString(),Ƨ);Ϯ+=38f;ϰ(ϫ,"ACTIVITY STATUS",new Vector2(Ξ+4f,Ϯ),ƨ,0.53f,
TextAlignment.LEFT);Ϯ+=26f;ю(ϫ,Ξ,Ο,Ϯ,"Transfers",ъ(É)?"ACTIVE":"IDLE",Ƨ);Ϯ+=31f;ю(ϫ,Ξ,Ο,Ϯ,"Production",ъ(Ê)?"ACTIVE":"IDLE",Ƨ);Ϯ+=31f
;ю(ϫ,Ξ,Ο,Ϯ,"Disassembly",ъ(Ë)?"ACTIVE":"IDLE",Ƨ);Ϯ+=31f;ю(ϫ,Ξ,Ο,Ϯ,"Refinery",ъ(Ì)?"ACTIVE":"IDLE",Ƨ);Ϯ+=38f;ϰ(ϫ,
"MANAGEMENT SYSTEMS",new Vector2(Ξ+4f,Ϯ),ƨ,0.53f,TextAlignment.LEFT);Ϯ+=26f;ю(ϫ,Ξ,Ο,Ϯ,"Production",Ù?"ON":"OFF",Ù?ƪ:ƨ);Ϯ+=31f;ю(ϫ,Ξ,Ο,Ϯ,
"Reactor management",Ú?"ON":"OFF",Ú?ƪ:ƨ);Ϯ+=31f;ю(ϫ,Ξ,Ο,Ϯ,"Refinery management",Ä?"ON":"OFF",Ä?ƪ:ƨ);Ϯ+=35f;if(Ģ.Count>0&&ü>0){float я=Math.
Min(1f,Math.Max(0f,(float)ý/(float)ü));ϰ(ϫ,"Rescan",new Vector2(Ξ,Ϯ),ƫ,0.68f,TextAlignment.LEFT);ѐ(ϫ,new Vector2(Ξ,Ϯ+29f),
new Vector2(Ο-Ξ,18f),я,ƫ);ϰ(ϫ,((int)(я*100f)).ToString()+"%",new Vector2(Ο,Ϯ),Ƨ,0.68f,TextAlignment.RIGHT);}float ё=Ϭ.Y+ɶ.Y
-38f;л(ϫ,new Vector2(ы,ё+10f),new Vector2(ɶ.X*0.88f,30f),Ʀ);ϰ(ϫ,"ACTION: MENU",new Vector2(ы,ё),Ƨ,0.62f,TextAlignment.
CENTER);}void ю(MySpriteDrawFrame ϫ,float Ξ,float Ο,float Ϯ,string ђ,string ʋ,Color ѓ){л(ϫ,new Vector2((Ξ+Ο)*0.5f,Ϯ+12f),new
Vector2(Ο-Ξ,29f),Ʀ);ϰ(ϫ,ђ,new Vector2(Ξ+8f,Ϯ),Ƨ,0.68f,TextAlignment.LEFT);ϰ(ϫ,ʋ,new Vector2(Ο-8f,Ϯ),ѓ,0.72f,TextAlignment.RIGHT
);}void н(MySpriteDrawFrame ϫ,Vector2 Ϭ,Vector2 ɶ){string[]ȯ={"Production / Reserves","Refinery Management",
"Connected Grids","Item Classification","Configuration","Diagnostics","Maintenance","Exit"};ϭ(ϫ,Ϭ,ɶ,"SAC MENU");float Ξ=Ϭ.X+ɶ.X*0.08f;
float є=ɶ.X*0.84f;float Ϯ=Ϭ.Y+ɶ.Y*0.20f;float Ί=ɶ.Y*0.62f;float ϯ=Math.Min(50f,Ί/ȯ.Length);float ѕ=Math.Min(0.76f,Math.Max(
0.58f,ϯ/58f));float і=Math.Max(5f,(ϯ-22f)*0.5f);for(int Ʋ=0;Ʋ<ȯ.Length;Ʋ++){if(Ʋ==Ś)л(ϫ,new Vector2(Ξ+є*0.5f,Ϯ+ϯ*0.5f),new
Vector2(є,ϯ-6f),Ʃ);ϰ(ϫ,ȯ[Ʋ],new Vector2(Ξ+12f,Ϯ+і),Ʋ==Ś?Ƨ:ƨ,ѕ,TextAlignment.LEFT);Ϯ+=ϯ;}}void Ќ(){Ŧ.Clear();ŧ=true;Ũ=true;Ū=0;ū
=0;Ŭ=0;ŭ=0;Ů=0;ľ=C;Ŀ="Stack: building list";}void ǥ(){if(!ŧ)return;if(Ũ){while(Ū<u.Count){IMyTerminalBlock ǹ=u[Ū];if(ǹ==
null||ǹ.Closed||Ǐ(ǹ,O)||Ǐ(ǹ,N)){Ū++;ū=0;continue;}if(ū>=ǹ.InventoryCount){Ū++;ū=0;continue;}int ɕ=ū++;IMyInventory ȏ=ǹ.
GetInventory(ɕ);List<MyInventoryItem>ȯ=new List<MyInventoryItem>();ȏ.GetItems(ȯ);Dictionary<MyItemType,uint>ї=new Dictionary<
MyItemType,uint>();for(int Ʋ=0;Ʋ<ȯ.Count;Ʋ++){uint ј;if(!ї.TryGetValue(ȯ[Ʋ].Type,out ј)){ї[ȯ[Ʋ].Type]=ȯ[Ʋ].ItemId;continue;}ť Ȁ=
new ť();Ȁ.Ţ=ǹ;Ȁ.ĥ=ɕ;Ȁ.ţ=ȯ[Ʋ].ItemId;Ȁ.Ť=ј;Ȁ.Ó=ȯ[Ʋ].Type;Ŧ.Add(Ȁ);}ľ=C;Ŀ="Stack inspected "+ǹ.CustomName+" inv "+ɕ;return;}Ũ
=false;Ŭ=0;Ŀ="Stack cleanup: "+Ŧ.Count+" candidates";if(Ŧ.Count==0)љ();return;}if(Ŭ>=Ŧ.Count){љ();return;}ť ȫ=Ŧ[Ŭ++];if(ȫ
.Ţ==null||ȫ.Ţ.Closed||ȫ.ĥ<0||ȫ.ĥ>=ȫ.Ţ.InventoryCount){Ů++;Ŀ="Stack: stale inventory";return;}IMyInventory ɔ=ȫ.Ţ.
GetInventory(ȫ.ĥ);List<MyInventoryItem>ɭ=new List<MyInventoryItem>();ɔ.GetItems(ɭ);int ɍ=-1;int њ=-1;for(int Ʋ=0;Ʋ<ɭ.Count;Ʋ++){if(ɭ
[Ʋ].ItemId==ȫ.ţ)ɍ=Ʋ;if(ɭ[Ʋ].ItemId==ȫ.Ť)њ=Ʋ;}if(ɍ<0||њ<0||ɍ==њ||ɭ[ɍ].Type!=ȫ.Ó||ɭ[њ].Type!=ȫ.Ó){Ů++;Ŀ="Stack resolved";
return;}bool ћ=ɔ.TransferItemTo(ɔ,ɍ,њ,true);if(ћ){ŭ++;Ŀ="Stack merged "+ȫ.Ó.SubtypeId;}else{Ů++;Ŀ="Stack skipped "+ȫ.Ó.
SubtypeId;}if(Ŭ>=Ŧ.Count)љ();}void љ(){ŧ=false;Ũ=false;ľ="IDLE";Ŀ="Stack complete: "+ŭ+" merged, "+Ů+" skipped";}string ќ(
IMyTerminalBlock ǹ)=>ǹ.BlockDefinition.ToString();void Ƹ(){Ɨ.Clear();Ƙ.Clear();string ʄ=Me.CustomData??"";int Ϣ=ʄ.IndexOf(ƕ,
StringComparison.Ordinal);if(Ϣ<0)return;Ϣ+=ƕ.Length;int ʈ=ʄ.IndexOf(Ɩ,Ϣ,StringComparison.Ordinal);if(ʈ<0)return;string[]ʍ=ʄ.Substring(Ϣ,
ʈ-Ϣ).Split('\n');for(int Ʋ=0;Ʋ<ʍ.Length;Ʋ++){string Ȫ=ʍ[Ʋ].Trim();if(Ȫ.Length>0&&!Ȫ.StartsWith("#"))Ɨ.Add(Ȫ);}ѝ();}void ѝ
(){Ƙ=new List<string>(Ɨ);Ƙ.Sort(StringComparer.Ordinal);}void ǆ(){string ʓ=Me.CustomData??"";int ʇ=ʓ.IndexOf(ƕ,
StringComparison.Ordinal);int ʈ=ʇ<0?-1:ʓ.IndexOf(Ɩ,ʇ+ƕ.Length,StringComparison.Ordinal);List<string>ʹ=new List<string>(Ɨ);ʹ.Sort(
StringComparer.Ordinal);string ʘ=ƕ+"\n"+string.Join("\n",ʹ)+(ʹ.Count>0?"\n":"")+Ɩ;string ʕ;if(ʇ>=0&&ʈ>=0)ʕ=ʓ.Substring(0,ʇ)+ʘ+ʓ.
Substring(ʈ+Ɩ.Length);else ʕ=ʓ.TrimEnd()+"\n\n"+ʘ+"\n";if(ʕ!=ʓ)ʖ(ʕ);}void Џ(string ў,bool џ){if(string.IsNullOrEmpty(ў))return;
bool ʛ=џ?Ɨ.Add(ў):Ɨ.Remove(ў);if(!ʛ)return;ƍ=true;ѝ();Ѡ();Ŀ=(џ?"Excluded ":"Included ")+ў;ř=Ř.ő;Ś=0;ƀ=0;}void Ѡ(){ŷ.Clear();
Ŷ.Clear();for(int Ʋ=0;Ʋ<ŵ.Count;Ʋ++){IMyTerminalBlock ǹ=ŵ[Ʋ];if(ǹ!=null&&!ǹ.Closed&&Ɨ.Contains(ќ(ǹ)))Ŷ.Add(ǹ);}Ŷ.Sort((ʽ,
Ƕ)=>string.Compare(ʽ.CustomName,Ƕ.CustomName,StringComparison.OrdinalIgnoreCase));if(!Ƌ)return;for(int Ʋ=0;Ʋ<Ÿ.Count;Ʋ++)
{List<int>Г=new List<int>();List<int>Ʉ=Ÿ[Ʋ];for(int ѡ=0;ѡ<Ʉ.Count;ѡ++){int Ѣ=Ʉ[ѡ];if(!Ɨ.Contains(Ŵ[Ѣ].ű))Г.Add(Ѣ);}if(Г.
Count>0)ŷ.Add(Г);}ŷ.Sort((ʽ,Ƕ)=>Ƕ.Count.CompareTo(ʽ.Count));}string Ѥ(){if(Ź==DateTime.MinValue)return"NEVER";TimeSpan ѣ=
DateTime.UtcNow-Ź;if(ѣ.TotalSeconds<0)return"JUST NOW";if(ѣ.TotalMinutes<1)return"JUST NOW";if(ѣ.TotalHours<1)return((int)ѣ.
TotalMinutes)+"m ago";if(ѣ.TotalDays<1)return((int)ѣ.TotalHours)+"h "+ѣ.Minutes+"m ago";return((int)ѣ.TotalDays)+"d "+ѣ.Hours+
"h ago";}void Ў(){ŵ.Clear();Ŷ.Clear();Ŵ.Clear();ŷ.Clear();Ÿ.Clear();Ź=DateTime.MinValue;ź=new bool[0];Ż=0;ż=0;Ž=0;ž=0;ƌ=false;Ɗ
=true;Ƌ=false;ƀ=0;Ś=0;List<IMyTerminalBlock>ǳ=new List<IMyTerminalBlock>();GridTerminalSystem.GetBlocks(ǳ);long ѥ=Me.
CubeGrid.EntityId;for(int Ʋ=0;Ʋ<ǳ.Count;Ʋ++){IMyTerminalBlock Ƕ=ǳ[Ʋ];if(Ƕ!=null&&!Ƕ.Closed&&Ƕ.CubeGrid!=null&&Ƕ.CubeGrid.
EntityId==ѥ&&Ƕ.HasInventory){ŵ.Add(Ƕ);}}Ѡ();Ŀ="Conveyor scan started";}void ǡ(){if(!Ɗ)return;if(!ƌ){int Ѧ=8;while(Ѧ-->0&&Ž<ŵ.
Count){IMyTerminalBlock ǹ=ŵ[Ž++];if(ǹ==null||ǹ.Closed||!ǹ.HasInventory)continue;for(int ѧ=0;ѧ<ǹ.InventoryCount;ѧ++){
IMyInventory ɔ=ǹ.GetInventory(ѧ);if(ɔ==null)continue;Ŵ.Add(new ų{ů=ɔ,Ű=ǹ.CustomName,ű=ќ(ǹ),Ų=ѧ});}}if(Ž<ŵ.Count)return;ź=new bool[Ŵ.
Count];Ż=0;ż=0;ƌ=true;}int Ѩ=12;while(Ѩ>0&&Ż<Ŵ.Count){if(ŷ.Count==0||ż>=Ŵ.Count){int ѩ=-1;for(int Ʋ=0;Ʋ<ź.Length;Ʋ++){if(!ź[Ʋ
]){ѩ=Ʋ;break;}}if(ѩ<0)break;List<int>Ѫ=new List<int>();Ѫ.Add(ѩ);ŷ.Add(Ѫ);ź[ѩ]=true;Ż++;ż=0;}List<int>ɭ=ŷ[ŷ.Count-1];int ψ
=ż++;if(ź[ψ])continue;IMyInventory ѫ=Ŵ[ɭ[0]].ů;IMyInventory ȁ=Ŵ[ψ].ů;ž++;Ѩ--;if(ѫ!=null&&ȁ!=null&&ѫ.IsConnectedTo(ȁ)){ź[ψ
]=true;Ż++;ɭ.Add(ψ);}}if(Ż<Ŵ.Count)return;ŷ.Sort((ʽ,Ƕ)=>Ƕ.Count.CompareTo(ʽ.Count));for(int Ʋ=0;Ʋ<ŷ.Count;Ʋ++)ŷ[Ʋ].Sort((
ʽ,Ƕ)=>string.Compare(Ŵ[ʽ].Ű,Ŵ[Ƕ].Ű,StringComparison.OrdinalIgnoreCase));Ÿ.Clear();for(int Ʋ=0;Ʋ<ŷ.Count;Ʋ++)Ÿ.Add(new
List<int>(ŷ[Ʋ]));Ɗ=false;Ƌ=true;Ź=DateTime.UtcNow;Ѡ();Ŀ="Conveyor scan: "+ŷ.Count+" networks / "+Ŵ.Count+" inventories";}
void Ѭ(int Г){if(Ś<ƀ)ƀ=Ś;if(Ś>=ƀ+Г)ƀ=Ś-Г+1;}void ф(MySpriteDrawFrame ϫ,Vector2 Ϭ,Vector2 ɶ){ϭ(ϫ,Ϭ,ɶ,"CONVEYOR NETWORKS");
float Ξ=Ϭ.X+ɶ.X*0.08f;float Ϯ=Ϭ.Y+ɶ.Y*0.18f;string э=Ɗ?"SCANNING":(Ƌ?"COMPLETE":"NOT SCANNED");ϰ(ϫ,"Last Scan: "+Ѥ(),new
Vector2(Ξ,Ϯ),Ƨ,0.65f,TextAlignment.LEFT);Ϯ+=30f;ϰ(ϫ,э+"  "+Ŵ.Count+" inventories",new Vector2(Ξ,Ϯ),Ɗ?ƫ:ƨ,0.58f,TextAlignment.
LEFT);Ϯ+=32f;if(Ɗ){int ѭ=ƌ?Ż:Ž;int ȶ=ƌ?Ŵ.Count:ŵ.Count;ϰ(ϫ,ѭ+" / "+ȶ+(ƌ?" assigned  ("+ž+" tests)":" blocks"),new Vector2(Ξ,
Ϯ),ƨ,0.53f,TextAlignment.LEFT);Ϯ+=35f;ѐ(ϫ,new Vector2(Ξ,Ϯ),new Vector2(ɶ.X*0.84f,12f),ȶ>0?(float)ѭ/ȶ:0f,ƫ);}else if(Ƌ){ϰ(
ϫ,"Networks found: "+ŷ.Count,new Vector2(Ξ,Ϯ),ƪ,0.63f,TextAlignment.LEFT);}int Ѯ=(Ƌ?ŷ.Count:0)+3;int Г=7;Ѭ(Г);float ѯ=Ϭ.Y
+ɶ.Y*0.40f;for(int Ѱ=ƀ;Ѱ<Ѯ&&Ѱ<ƀ+Г;Ѱ++){string ȝ;string з="";if(Ѱ==0)ȝ="SCAN / RESCAN";else if(Ƌ&&Ѱ<=ŷ.Count){ȝ="NETWORK "
+Ѱ;з=ŷ[Ѱ-1].Count+" inventories";}else if(Ѱ==(Ƌ?ŷ.Count:0)+1){ȝ="EXCLUDED BLOCKS";з=Ƙ.Count+" types";}else ȝ="< Back";ѱ(ϫ
,Ϭ,ɶ,ѯ,ȝ,з,Ѱ==Ś,Ƨ);ѯ+=44f;}}void х(MySpriteDrawFrame ϫ,Vector2 Ϭ,Vector2 ɶ){ϭ(ϫ,Ϭ,ɶ,"NETWORK "+(ſ+1));if(ſ>=ŷ.Count)
return;List<int>Ѳ=ŷ[ſ];float Ξ=Ϭ.X+ɶ.X*0.08f;ϰ(ϫ,Ѳ.Count+" inventories  /  read-only",new Vector2(Ξ,Ϭ.Y+ɶ.Y*0.18f),ƨ,0.58f,
TextAlignment.LEFT);int ȶ=Ѳ.Count+1;int Г=8;Ѭ(Г);float Ϯ=Ϭ.Y+ɶ.Y*0.28f;for(int Ѱ=ƀ;Ѱ<ȶ&&Ѱ<ƀ+Г;Ѱ++){string ȝ=Ѱ==Ѳ.Count?"< Back":Ŵ[Ѳ[Ѱ
]].Ű+(Ŵ[Ѳ[Ѱ]].Ų>0?" ["+Ŵ[Ѳ[Ѱ]].Ų+"]":"");ѱ(ϫ,Ϭ,ɶ,Ϯ,ȝ,"",Ѱ==Ś,Ƨ);Ϯ+=40f;}}string Ѵ(string ў){int ѳ=ў.IndexOf('/');return ѳ
>=0?ў.Substring(ѳ+1):ў;}void ч(MySpriteDrawFrame ϫ,Vector2 Ϭ,Vector2 ɶ){ϭ(ϫ,Ϭ,ɶ,"EXCLUDED BLOCKS");float Ξ=Ϭ.X+ɶ.X*0.08f;ϰ
(ϫ,Ƙ.Count+" excluded block types",new Vector2(Ξ,Ϭ.Y+ɶ.Y*0.18f),ƨ,0.66f,TextAlignment.LEFT);int ζ=Ƙ.Count+1;const int Г=7
;Ѭ(Г);float Ϯ=Ϭ.Y+ɶ.Y*0.28f;for(int Ѱ=ƀ;Ѱ<ζ&&Ѱ<ƀ+Г;Ѱ++){string ȝ=Ѱ==Ƙ.Count?"< Back":Ѵ(Ƙ[Ѱ]);if(ȝ.Length>31)ȝ=ȝ.Substring
(0,28)+"...";ѱ(ϫ,Ϭ,ɶ,Ϯ,ȝ,"",Ѱ==Ś,Ƨ);Ϯ+=48f;}}void ц(MySpriteDrawFrame ϫ,Vector2 Ϭ,Vector2 ɶ,bool џ){ϭ(ϫ,Ϭ,ɶ,џ?
"INCLUDE BLOCK TYPE":"EXCLUDE BLOCK TYPE");string ȝ="";string ў="";if(џ&&Ƃ>=0&&Ƃ<Ƙ.Count){ў=Ƙ[Ƃ];ȝ="(Block not present)";for(int Ʋ=0;Ʋ<Ŷ.
Count;Ʋ++)if(ќ(Ŷ[Ʋ])==ў){ȝ=Ŷ[Ʋ].CustomName;break;}}else if(!џ&&Ɓ>=0&&Ɓ<Ŵ.Count){ų Ѣ=Ŵ[Ɓ];ȝ=Ѣ.Ű;ў=Ѣ.ű;}float Ξ=Ϭ.X+ɶ.X*0.08f;ϰ
(ϫ,"BLOCK NAME",new Vector2(Ξ,Ϭ.Y+ɶ.Y*0.18f),ƨ,0.63f,TextAlignment.LEFT);ϰ(ϫ,ȝ,new Vector2(Ξ,Ϭ.Y+ɶ.Y*0.25f),Ƨ,0.74f,
TextAlignment.LEFT);ϰ(ϫ,"SUBTYPE",new Vector2(Ξ,Ϭ.Y+ɶ.Y*0.36f),ƨ,0.63f,TextAlignment.LEFT);string ˏ=Ѵ(ў);for(int ʨ=0;ʨ<3&&ʨ*28<ˏ.
Length;ʨ++){int Ϣ=ʨ*28;int ѵ=Math.Min(28,ˏ.Length-Ϣ);string γ=ˏ.Substring(Ϣ,ѵ);if(ʨ==2&&Ϣ+ѵ<ˏ.Length)γ+="...";ϰ(ϫ,γ,new
Vector2(Ξ,Ϭ.Y+ɶ.Y*(0.43f+ʨ*0.065f)),Ƨ,0.72f,TextAlignment.LEFT);}ϰ(ϫ,"Applies to all matching blocks",new Vector2(Ξ,Ϭ.Y+ɶ.Y*
0.66f),ƫ,0.61f,TextAlignment.LEFT);ѱ(ϫ,Ϭ,ɶ,Ϭ.Y+ɶ.Y*0.77f,џ?"INCLUDE BLOCK TYPE":"EXCLUDE BLOCK TYPE","",Ś==0,Ƨ);ѱ(ϫ,Ϭ,ɶ,Ϭ.Y+ɶ
.Y*0.86f,"< Back","",Ś==1,Ƨ);}void у(MySpriteDrawFrame ϫ,Vector2 Ϭ,Vector2 ɶ){ϭ(ϫ,Ϭ,ɶ,C);float Ξ=Ϭ.X+ɶ.X*0.08f;float Ο=Ϭ.
X+ɶ.X*0.92f;float Ϯ=Ϭ.Y+ɶ.Y*0.18f;if(ũ){ϰ(ϫ,"CLEAN UP STACKS?",new Vector2(Ξ,Ϯ),ƫ,0.72f,TextAlignment.LEFT);Ϯ+=46f;ϰ(ϫ,
"One attempt per candidate.",new Vector2(Ξ,Ϯ),ƨ,0.54f,TextAlignment.LEFT);Ϯ+=28f;ϰ(ϫ,"Unique items skipped.",new Vector2(Ξ,Ϯ),ƨ,0.54f,TextAlignment.
LEFT);Ϯ+=54f;ѱ(ϫ,Ϭ,ɶ,Ϯ,"RUN CLEANUP","",Ś==0,Ƨ);Ϯ+=48f;ѱ(ϫ,Ϭ,ɶ,Ϯ,"CANCEL","",Ś==1,Ƨ);return;}string Ѷ=ŧ?(Ũ?"BUILDING":Ŭ.
ToString()+"/"+Ŧ.Count.ToString()):"READY";ѱ(ϫ,Ϭ,ɶ,Ϯ,"Clean Up Stacks",Ѷ,Ś==0,ŧ?ƫ:Ƨ);Ϯ+=48f;string ѷ=!ƙ?"READY":(Ǝ?"COMPLETE "+ƃ
.ToString():"SCANNING "+ƃ.ToString()+"/"+Ƅ.ToString());ѱ(ϫ,Ϭ,ɶ,Ϯ,"Rescan Blocks",ѷ,Ś==1,ƙ&&!Ǝ?ƫ:Ǝ?ƪ:Ƨ);Ϯ+=48f;ѱ(ϫ,Ϭ,ɶ,Ϯ,
"Refresh Configuration","READY",Ś==2,Ƨ);Ϯ+=48f;ѱ(ϫ,Ϭ,ɶ,Ϯ,"Scan Conveyors",Ɗ?"SCANNING":(Ƌ?"RESULTS":"READY"),Ś==3,Ɗ?ƫ:Ƨ);Ϯ+=48f;ѱ(ϫ,Ϭ,ɶ,Ϯ,
"Relearn Items","READY",Ś==4,Ƨ);Ϯ+=48f;ѱ(ϫ,Ϭ,ɶ,Ϯ,"< Back","",Ś==5,Ƨ);float Ѹ=Ϯ+58f;if(ŧ){float ѹ=Ũ?0f:(Ŧ.Count>0?(float)Ŭ/(float)Ŧ.
Count:1f);ϰ(ϫ,ŭ.ToString()+" merged / "+Ů.ToString()+" skipped",new Vector2(Ξ,Ѹ),ƨ,0.52f,TextAlignment.LEFT);ѐ(ϫ,new Vector2(
Ξ,Ѹ+27f),new Vector2(Ο-Ξ,14f),ѹ,ƪ);}else if(ƙ){float ѹ=Ƅ>0?Math.Min(1f,(float)ƃ/(float)Ƅ):1f;string Ѻ=Ǝ?
"Rescan complete  "+ƃ.ToString()+"/"+Ƅ.ToString()+" blocks":"Rescanning blocks  "+ƃ.ToString()+"/"+Ƅ.ToString();ϰ(ϫ,Ѻ,new Vector2(Ξ,Ѹ),Ǝ?ƪ:
ƨ,0.52f,TextAlignment.LEFT);ѐ(ϫ,new Vector2(Ξ,Ѹ+27f),new Vector2(Ο-Ξ,14f),ѹ,Ǝ?ƪ:ƫ);}}void ѱ(MySpriteDrawFrame ϫ,Vector2 Ϭ
,Vector2 ɶ,float Ϯ,string ђ,string ʋ,bool ѻ,Color ѓ){float Ξ=Ϭ.X+ɶ.X*0.08f;float Ο=Ϭ.X+ɶ.X*0.92f;if(ѻ)л(ϫ,new Vector2(Ϭ.X
+ɶ.X*0.5f,Ϯ+20f),new Vector2(ɶ.X*0.84f,40f),Ʃ);ϰ(ϫ,ђ,new Vector2(Ξ+(ѻ?10f:0f),Ϯ+10f),Ƨ,0.62f,TextAlignment.LEFT);if(!
string.IsNullOrWhiteSpace(ʋ))ϰ(ϫ,ʋ,new Vector2(Ο-(ѻ?10f:0f),Ϯ+10f),ѓ,0.54f,TextAlignment.RIGHT);}void т(MySpriteDrawFrame ϫ,
Vector2 Ϭ,Vector2 ɶ){ϭ(ϫ,Ϭ,ɶ,"REFINERIES");float Ξ=Ϭ.X+ɶ.X*0.08f;float Ο=Ϭ.X+ɶ.X*0.92f;float Ϯ=Ϭ.Y+ɶ.Y*0.16f;ϰ(ϫ,Å?
"UP/DOWN: MOVE   ACTION: DONE":"REFINERY MANAGEMENT: "+(Ä?"ON":"OFF"),new Vector2(Ξ,Ϯ),Å?ƫ:(Ä?ƪ:ƨ),Å?0.43f:0.50f,TextAlignment.LEFT);ϰ(ϫ,µ.ToString()+
" LOCAL",new Vector2(Ο,Ϯ),ƨ,0.48f,TextAlignment.RIGHT);Ϯ+=34f;int ȶ=Î.Count+1;const int Г=7;int Ѽ=Math.Min(ȶ,Á+Г);for(int Ѱ=Á;Ѱ<
Ѽ;Ѱ++){bool ѻ=À==Ѱ;string ђ;string ʋ="";Color ѽ=Ƨ;if(Ѱ<Î.Count){ђ=(Ѱ+1).ToString()+". "+Î[Ѱ];ʋ=Å&&ѻ?"< MOVING >":
"PRIORITY";ѽ=Å&&ѻ?ƫ:Ƨ;}else ђ="< Back";ϳ(ϫ,Ϭ,ɶ,Ϯ,ђ,ʋ,ѻ,ѽ);Ϯ+=43f;}float Ѿ=Ϭ.Y+ɶ.Y*0.84f;ϰ(ϫ,Å?"Selected ore stays visible":(Ä?
"Auto conveyor OFF  |  SAC fills inputs + empties outputs":"Enable refineries in Config"),new Vector2(Ϭ.X+ɶ.X*0.5f,Ѿ),ƨ,0.40f,TextAlignment.CENTER);}string ѿ(string Ȓ){if(Ȓ.
Equals("Component",StringComparison.OrdinalIgnoreCase))return"COMPONENTS";if(Ȓ.Equals("Tool",StringComparison.
OrdinalIgnoreCase))return"TOOLS";if(Ȓ.Equals("Bottle",StringComparison.OrdinalIgnoreCase))return"BOTTLES";if(Ȓ.Equals("Seed",
StringComparison.OrdinalIgnoreCase))return"SEEDS";if(Ȓ.Equals("Consumable",StringComparison.OrdinalIgnoreCase))return"CONSUMABLES";if(Ȓ.
Equals("Ore",StringComparison.OrdinalIgnoreCase))return"ORES";if(Ȓ.Equals("Ingot",StringComparison.OrdinalIgnoreCase))return
"INGOTS";if(Ȓ.Equals("Misc",StringComparison.OrdinalIgnoreCase))return"MISC";if(Ȓ.Equals("Ammo",StringComparison.
OrdinalIgnoreCase))return"AMMO";return Ȓ.ToUpperInvariant();}void с(MySpriteDrawFrame ϫ,Vector2 Ϭ,Vector2 ɶ){ϭ(ϫ,Ϭ,ɶ,
"PRODUCTION / RESERVES");float Ξ=Ϭ.X+ɶ.X*0.08f;float Ο=Ϭ.X+ɶ.X*0.92f;float Ϯ=Ϭ.Y+ɶ.Y*0.16f;if(ƒ){string в=Ɖ==0?"MIN":(Ɖ==1?"TARGET":"MAX");ϰ(ϫ,
Δ(ơ),new Vector2(Ξ,Ϯ),ƨ,0.58f,TextAlignment.LEFT);ϰ(ϫ,в,new Vector2(Ο,Ϯ),ƫ,0.58f,TextAlignment.RIGHT);Ϯ+=42f;ϰ(ϫ,Ơ.
ToString("0"),new Vector2(Ϭ.X+ɶ.X*0.5f,Ϯ),Ƨ,1.04f,TextAlignment.CENTER);if(Ɖ==2&&Ơ==0m)ϰ(ϫ,"DISASSEMBLY DISABLED",new Vector2(Ϭ.
X+ɶ.X*0.5f,Ϯ+32f),ƫ,0.42f,TextAlignment.CENTER);Ϯ+=(Ɖ==2&&Ơ==0m)?66f:54f;bool Щ=Ɖ==2;string[]Ҁ=Щ?new string[]{"+1000",
"+100","+10","+1","-1","-10","-100","-1000","SET 0 (DISABLE)","SAVE","CANCEL"}:new string[]{"+1000","+100","+10","+1","-1",
"-10","-100","-1000","SAVE","CANCEL"};for(int Ʋ=0;Ʋ<Ҁ.Length;Ʋ++){int ҁ=Щ?9:8;int Ҋ=Щ?10:9;bool ѻ=Ś==Ʋ;if(ѻ)л(ϫ,new Vector2(Ϭ
.X+ɶ.X*0.5f,Ϯ+14f),new Vector2(ɶ.X*0.84f,30f),Ʃ);Color Ȁ=Ʋ==ҁ?ƪ:(Ʋ==Ҋ?ƨ:(Щ&&Ʋ==8?ƫ:Ƨ));ϰ(ϫ,Ҁ[Ʋ],new Vector2(Ξ+(ѻ?10f:0f),
Ϯ+5f),ѻ?Ȁ:(Ʋ==8&&Щ?ƫ:ƨ),0.52f,TextAlignment.LEFT);Ϯ+=30f;}return;}if(Ɛ){ϰ(ϫ,ϱ(Δ(ơ),28),new Vector2(Ξ,Ϯ),Ƨ,0.66f,
TextAlignment.LEFT);ϰ(ϫ,"EDIT RULE",new Vector2(Ο,Ϯ),ƨ,0.52f,TextAlignment.RIGHT);Ϯ+=36f;if(Ƒ){ϰ(ϫ,"RECYCLE ALL STOCK",new Vector2(Ξ,
Ϯ),Ƭ,0.50f,TextAlignment.LEFT);ϰ(ϫ,"Disassembles all stock",new Vector2(Ξ,Ϯ+21f),ƫ,0.43f,TextAlignment.LEFT);Ϯ+=48f;}
string[]ҋ={"MIN","TARGET","MAX","RECYCLE","SAVE","CANCEL"};for(int Ʋ=0;Ʋ<ҋ.Length;Ʋ++){string ʋ="";Color ѽ=Ƨ;if(Ʋ==0)ʋ=Ɲ.
ToString("0");else if(Ʋ==1)ʋ=ƞ.ToString("0");else if(Ʋ==2){ʋ=Ɵ==0m?"0 - DISABLED":Ɵ.ToString("0");ѽ=Ɵ==0m?ƫ:Ƨ;}else if(Ʋ==3){ʋ=Ƒ
?"ALL":"OFF";ѽ=Ƒ?Ƭ:ƨ;}else if(Ʋ==4)ѽ=д()?ƪ:Ƭ;else ѽ=ƨ;ϳ(ϫ,Ϭ,ɶ,Ϯ,ҋ[Ʋ],ʋ,ƈ==Ʋ,ѽ);Ϯ+=Ƒ?37f:42f;}return;}ϰ(ϫ,"PRODUCTION",new
Vector2(Ξ,Ϯ),ƨ,0.58f,TextAlignment.LEFT);ϰ(ϫ,Ù?"ON":"OFF",new Vector2(Ο,Ϯ),Ù?ƪ:ƨ,0.60f,TextAlignment.RIGHT);Ϯ+=34f;ϰ(ϫ,
"RESERVE RULES",new Vector2(Ξ,Ϯ),ƨ,0.58f,TextAlignment.LEFT);ϰ(ϫ,đ.Count.ToString()+" ITEMS",new Vector2(Ο,Ϯ),Ɣ?ƫ:ƨ,0.50f,TextAlignment
.RIGHT);Ϯ+=30f;float Ҍ=Ϭ.X+ɶ.X*0.69f;float ҍ=Ϭ.X+ɶ.X*0.81f;float Ҏ=Ϭ.X+ɶ.X*0.93f;ϰ(ϫ,"MIN",new Vector2(Ҍ,Ϯ),ƨ,0.42f,
TextAlignment.RIGHT);ϰ(ϫ,"TARGET",new Vector2(ҍ,Ϯ),ƨ,0.42f,TextAlignment.RIGHT);ϰ(ϫ,"MAX",new Vector2(Ҏ,Ϯ),ƨ,0.42f,TextAlignment.
RIGHT);Ϯ+=27f;const int ҏ=7;int Ѯ=đ.Count+1;if(Ɔ>=Ѯ)Ɔ=Math.Max(0,Ѯ-1);Ϗ();int ɬ=Ƈ;int Ґ=0;while(ɬ<Ѯ&&Ґ<ҏ){bool ѻ=ɬ==Ɔ;if(ɬ<đ.
Count){è ˍ=đ[ɬ];string Ȓ=Ȱ(ˍ.Ó)??"Other";bool ґ=ɬ==0;if(!ґ&&ɬ>0){string Ғ=Ȱ(đ[ɬ-1].Ó)??"Other";ґ=!Ȓ.Equals(Ғ,StringComparison
.OrdinalIgnoreCase);}if(ґ){if(Ґ>=ҏ)break;ϰ(ϫ,ѿ(Ȓ),new Vector2(Ξ,Ϯ+7f),ƫ,0.45f,TextAlignment.LEFT);Ϯ+=28f;Ґ++;if(Ґ>=ҏ)
break;}string ȝ=ϱ(Δ(ˍ.Ó),28);if(ѻ)л(ϫ,new Vector2(Ϭ.X+ɶ.X*0.5f,Ϯ+18f),new Vector2(ɶ.X*0.84f,38f),Ʃ);ϰ(ϫ,ȝ,new Vector2(Ξ+(ѻ?
10f:0f),Ϯ+8f),ѻ?Ƨ:ƨ,0.53f,TextAlignment.LEFT);if(ˍ.ç)ϰ(ϫ,"RECYCLE",new Vector2(Ҏ-(ѻ?10f:0f),Ϯ+8f),ƫ,0.50f,TextAlignment.
RIGHT);else{ϰ(ϫ,ˍ.ä.ToString(),new Vector2(Ҍ,Ϯ+8f),Ƨ,0.49f,TextAlignment.RIGHT);ϰ(ϫ,ˍ.å.ToString(),new Vector2(ҍ,Ϯ+8f),Ƨ,
0.49f,TextAlignment.RIGHT);ϰ(ϫ,ˍ.æ.ToString(),new Vector2(Ҏ-(ѻ?10f:0f),Ϯ+8f),Ƨ,0.49f,TextAlignment.RIGHT);}Ϯ+=38f;Ґ++;ɬ++;}
else{ϳ(ϫ,Ϭ,ɶ,Ϯ,"< Back","",ѻ,Ƨ);Ϯ+=38f;Ґ++;ɬ++;}}if(đ.Count==0)ϰ(ϫ,"No reserve rules",new Vector2(Ξ,Ϯ),ƨ,0.52f,TextAlignment
.LEFT);}static string[]ғ={"+10","+1","-1","-10","SAVE","CANCEL"},Ҕ={"+1","-1","SAVE","CANCEL"},ҕ={"Production",
"Reactor management","Refinery management","Large-grid reactor uranium","Small-grid reactor uranium","Block rescan interval",
"Actions per update","LCD Theme","< Back"};void р(MySpriteDrawFrame ϫ,Vector2 Ϭ,Vector2 ɶ){ϭ(ϫ,Ϭ,ɶ,"CONFIGURATION");float Ξ=Ϭ.X+ɶ.X*0.08f;
float Ο=Ϭ.X+ɶ.X*0.92f;float Ϯ=Ϭ.Y+ɶ.Y*0.18f;if(Ə){string ђ=ƅ==2?"LARGE-GRID REACTOR URANIUM":(ƅ==3?
"SMALL-GRID REACTOR URANIUM":ƅ==5?"ACTIONS PER UPDATE":"BLOCK RESCAN INTERVAL");string Җ=ƅ==5?"":ƅ==4?" min":" kg";ϰ(ϫ,ђ,new Vector2(Ξ,Ϯ),ƨ,0.56f,
TextAlignment.LEFT);Ϯ+=40f;ϰ(ϫ,Ɯ.ToString("0.##")+Җ,new Vector2(Ϭ.X+ɶ.X*0.5f,Ϯ),Ƨ,1.02f,TextAlignment.CENTER);Ϯ+=54f;string[]Ҁ=ƅ==5?Ҕ
:ғ;for(int Ʋ=0;Ʋ<Ҁ.Length;Ʋ++){ϳ(ϫ,Ϭ,ɶ,Ϯ,Ҁ[Ʋ],"",Ś==Ʋ,Ʋ==Ҁ.Length-2?ƪ:(Ʋ==Ҁ.Length-1?ƨ:Ƨ));Ϯ+=40f;}return;}ϰ(ϫ,
"ACTIVE SETTINGS",new Vector2(Ξ,Ϯ),ƨ,0.62f,TextAlignment.LEFT);ϰ(ϫ,ƚ?"SAVE PENDING":"EDITABLE",new Vector2(Ο,Ϯ),ƚ?ƫ:ƪ,0.52f,TextAlignment
.RIGHT);Ϯ+=37f;for(int Ʋ=0;Ʋ<ҕ.Length;Ʋ++){string ʋ="";Color җ=Ƨ;switch(Ʋ){case 0:case 1:case 2:bool Ҙ=Ʋ==0?Ù:Ʋ==1?Ú:Ä;ʋ=
Ҙ?"ON":"OFF";җ=Ҙ?ƪ:ƨ;break;case 3:ʋ=ß.ToString("0.##")+" kg";break;case 4:ʋ=à.ToString("0.##")+" kg";break;case 5:ʋ=á.
ToString("0.##")+" min";break;case 6:ʋ=ÿ.ToString();break;case 7:ʋ=Ʈ[ƭ];break;}ϳ(ϫ,Ϭ,ɶ,Ϯ,ҕ[Ʋ],ʋ,Ś==Ʋ,җ);Ϯ+=37f;}}void ϳ(
MySpriteDrawFrame ϫ,Vector2 Ϭ,Vector2 ɶ,float Ϯ,string ђ,string ʋ,bool ѻ,Color ѓ){float Ξ=Ϭ.X+ɶ.X*0.08f;float Ο=Ϭ.X+ɶ.X*0.92f;if(ѻ)л(ϫ,
new Vector2(Ϭ.X+ɶ.X*0.5f,Ϯ+18f),new Vector2(ɶ.X*0.84f,38f),Ʃ);ϰ(ϫ,ђ,new Vector2(Ξ+(ѻ?10f:0f),Ϯ+8f),ѻ?Ƨ:ƨ,0.58f,
TextAlignment.LEFT);if(!string.IsNullOrWhiteSpace(ʋ))ϰ(ϫ,ʋ,new Vector2(Ο-(ѻ?10f:0f),Ϯ+8f),ѓ,0.60f,TextAlignment.RIGHT);}void Ј(int в)
{Ə=true;ƅ=в;if(в==2)Ɯ=Math.Max(2m,Math.Min(1000m,Math.Round(ß,0,MidpointRounding.AwayFromZero)));else if(в==3)Ɯ=Math.Max(
2m,Math.Min(1000m,Math.Round(à,0,MidpointRounding.AwayFromZero)));else Ɯ=в==5?ÿ:á;ƛ=Ɯ;Ś=0;}void Є(decimal г){decimal ˋ=ƅ==
5?1m:ƅ==4?5m:2m;decimal ˌ=ƅ==5?3m:ƅ==4?60m:1000m;Ɯ+=г;if(Ɯ<ˋ)Ɯ=ˋ;if(Ɯ>ˌ)Ɯ=ˌ;}void Ѕ(){if(ƅ==2||ƅ==3){decimal ʋ=Math.Max(
2m,Math.Min(1000m,Math.Round(Ɯ,0,MidpointRounding.AwayFromZero)));if(ƅ==2)ß=ʋ;else à=ʋ;}else if(ƅ==4)á=Math.Max(5m,Math.
Min(60m,Math.Round(Ɯ,0,MidpointRounding.AwayFromZero)));else if(ƅ==5)ÿ=(int)Math.Max(1m,Math.Min(3m,decimal.Truncate(Ɯ)));ƚ
=true;Ŀ="Config value changed";Ə=false;ƅ=-1;Ś=0;}void І(){Ɯ=ƛ;Ə=false;ƅ=-1;Ś=0;}void Ɍ(string ҙ){if(!string.
IsNullOrWhiteSpace(ҙ))ŀ=ҙ;}void ȥ(string ҙ){if(!string.IsNullOrWhiteSpace(ҙ))Ł=ҙ;}void п(MySpriteDrawFrame ϫ,Vector2 Ϭ,Vector2 ɶ){ϭ(ϫ,Ϭ,ɶ,
"DIAGNOSTICS");float Ξ=Ϭ.X+ɶ.X*0.08f;float Ο=Ϭ.X+ɶ.X*0.92f;float Ϯ=Ϭ.Y+ɶ.Y*0.18f;bool Қ=!string.IsNullOrWhiteSpace(ŀ);bool қ=!string.
IsNullOrWhiteSpace(Ł);bool Ҝ=Ģ.Count>0||Ĉ;bool ҝ=Ǆ();int Ҟ=(Қ?1:0)+(қ?1:0);ϰ(ϫ,Ҟ==0?"SYSTEM HEALTH":"ATTENTION",new Vector2(Ξ,Ϯ),Ҟ==0?ƪ:ƫ,
0.72f,TextAlignment.LEFT);ϰ(ϫ,Ҟ==0?"OK":Ҟ.ToString()+" ISSUE"+(Ҟ==1?"":"S"),new Vector2(Ο,Ϯ),Ҟ==0?ƪ:ƫ,0.68f,TextAlignment.
RIGHT);Ϯ+=40f;ҟ(ϫ,Ξ,Ο,Ϯ,"Last fault",ϱ(ŀ,34),Қ?Ƭ:ƪ);Ϯ+=30f;ҟ(ϫ,Ξ,Ο,Ϯ,"Last warning",ϱ(Ł,34),қ?ƫ:ƪ);Ϯ+=30f;ҟ(ϫ,Ξ,Ο,Ϯ,
"Unknown item types",İ.Count.ToString(),İ.Count>0?ƫ:ƪ);Ϯ+=30f;ҟ(ϫ,Ξ,Ο,Ϯ,"Metadata maintenance",ҝ?"PENDING":"CLEAR",ҝ?ƫ:ƪ);Ϯ+=30f;ҟ(ϫ,Ξ,Ο,Ϯ,
"Discovery",Ҝ?"ACTIVE":"IDLE",Ҝ?ƫ:ƪ);Ϯ+=30f;ҟ(ϫ,Ξ,Ο,Ϯ,"Observer",ϱ(ğ,22),Ƨ);Ϯ+=30f;ҟ(ϫ,Ξ,Ο,Ϯ,"Runtime",Runtime.LastRunTimeMs.
ToString("0.000")+" ms",Ƨ);Ϯ+=30f;float Ҡ=Runtime.MaxInstructionCount>0?(float)Runtime.CurrentInstructionCount/(float)Runtime.
MaxInstructionCount:0f;Ҡ=Math.Min(1f,Math.Max(0f,Ҡ));ϰ(ϫ,"Instruction budget",new Vector2(Ξ,Ϯ),ƨ,0.58f,TextAlignment.LEFT);ϰ(ϫ,((int)(Ҡ*
100f)).ToString()+"%",new Vector2(Ο,Ϯ),Ҡ>0.80f?ƫ:Ƨ,0.62f,TextAlignment.RIGHT);ѐ(ϫ,new Vector2(Ξ,Ϯ+27f),new Vector2(Ο-Ξ,14f),
Ҡ,Ҡ>0.80f?ƫ:ƪ);float ҡ=Math.Max(Ϭ.Y+ɶ.Y*0.84f,Ϯ+57f);Ң(ϫ,Ϭ,ɶ,ҡ);}void Ң(MySpriteDrawFrame ϫ,Vector2 Ϭ,Vector2 ɶ,float Ϯ){
л(ϫ,new Vector2(Ϭ.X+ɶ.X*0.5f,Ϯ+21f),new Vector2(ɶ.X*0.84f,42f),Ʃ);ϰ(ϫ,"< Back",new Vector2(Ϭ.X+ɶ.X*0.08f+12f,Ϯ+12f),Ƨ,
0.68f,TextAlignment.LEFT);}void ҟ(MySpriteDrawFrame ϫ,float Ξ,float Ο,float Ϯ,string ђ,string ʋ,Color ѓ){ϰ(ϫ,ђ,new Vector2(Ξ,
Ϯ),ƨ,0.58f,TextAlignment.LEFT);ϰ(ϫ,ʋ,new Vector2(Ο,Ϯ),ѓ,0.58f,TextAlignment.RIGHT);}string ϱ(string ң,int ˌ){if(string.
IsNullOrWhiteSpace(ң))return"NONE";if(ң.Length<=ˌ)return ң;return ң.Substring(0,Math.Max(1,ˌ-3))+"...";}string Ҥ(long ȅ){string ȝ;return ġ
.TryGetValue(ȅ,out ȝ)&&!string.IsNullOrWhiteSpace(ȝ)?ȝ:"Grid "+ȅ.ToString();}void о(MySpriteDrawFrame ϫ,Vector2 Ϭ,Vector2
ɶ){ϭ(ϫ,Ϭ,ɶ,"CONNECTED GRIDS");float Ξ=Ϭ.X+ɶ.X*0.08f;float Ο=Ϭ.X+ɶ.X*0.92f;float Ϯ=Ϭ.Y+ɶ.Y*0.19f;float ϯ=Math.Min(42f,ɶ.Y*
0.070f);int ҥ=0;long Ҧ=Me.CubeGrid.EntityId;if(Ą.Contains(Ҧ)){string ҧ=Ҥ(Ҧ);ϰ(ϫ,ҧ,new Vector2(Ξ,Ϯ+7f),Ƨ,0.62f,TextAlignment.
LEFT);ϰ(ϫ,"LOCAL",new Vector2(Ο,Ϯ+7f),ƪ,0.52f,TextAlignment.RIGHT);Ϯ+=ϯ;ҥ++;}foreach(long ȅ in Ą){if(ҥ>=7)break;if(ȅ==Ҧ)
continue;string ȝ=Ҥ(ȅ);ϰ(ϫ,ȝ,new Vector2(Ξ,Ϯ+7f),Ƨ,0.62f,TextAlignment.LEFT);int ȃ;Ġ.TryGetValue(ȅ,out ȃ);string Ҩ=(ȃ&1)!=0?
"HIDDEN":(ȃ&2)!=0?"LOCKED":"CONNECTED";Color ҩ=(ȃ&1)!=0?ƨ:(ȃ&2)!=0?ƫ:Ƨ;ϰ(ϫ,Ҩ,new Vector2(Ο,Ϯ+7f),ҩ,0.52f,TextAlignment.RIGHT);Ϯ
+=ϯ;ҥ++;}if(ҥ==0)ϰ(ϫ,"No cached grids",new Vector2(Ξ,Ϯ+7f),ƨ,0.62f,TextAlignment.LEFT);float Ҫ=Ϭ.Y+ɶ.Y*0.70f;ϰ(ϫ,Ą.Count.
ToString()+" grids known",new Vector2(Ξ,Ҫ),ƨ,0.58f,TextAlignment.LEFT);ϰ(ϫ,"Cached topology",new Vector2(Ο,Ҫ),ƨ,0.52f,
TextAlignment.RIGHT);float ҡ=Ϭ.Y+ɶ.Y*0.80f;Ң(ϫ,Ϭ,ɶ,ҡ);}void ш(MySpriteDrawFrame ϫ,Vector2 Ϭ,Vector2 ɶ){string Ҭ=ҫ();ϭ(ϫ,Ϭ,ɶ,Ҭ);float
ҭ=Ϭ.X+ɶ.X*0.5f;ϰ(ϫ,"RC19 LCD-CORE",new Vector2(ҭ,Ϭ.Y+ɶ.Y*0.40f),ƨ,0.72f,TextAlignment.CENTER);ϰ(ϫ,"Framework ready",new
Vector2(ҭ,Ϭ.Y+ɶ.Y*0.48f),ƪ,0.72f,TextAlignment.CENTER);л(ϫ,new Vector2(ҭ,Ϭ.Y+ɶ.Y*0.70f),new Vector2(ɶ.X*0.84f,42f),Ʃ);ϰ(ϫ,
"< Back",new Vector2(Ϭ.X+ɶ.X*0.10f,Ϭ.Y+ɶ.Y*0.70f-9f),Ƨ,0.68f,TextAlignment.LEFT);}string ҫ(){switch(ř){case Ř.ŋ:return
"CONFIGURATION";case Ř.Ō:return"PRODUCTION / RESERVES";case Ř.Ŗ:return"ITEM CLASSIFICATION";case Ř.ŗ:return"ASSIGN ITEM CATEGORY";case
Ř.ō:return"REFINERY MANAGEMENT";case Ř.Ŏ:return C;case Ř.ŏ:return"DIAGNOSTICS";case Ř.Ő:return"CONNECTED GRIDS";default:
return"SAC";}}void ϭ(MySpriteDrawFrame ϫ,Vector2 Ϭ,Vector2 ɶ,string Ҭ){float Ξ=Ϭ.X+ɶ.X*0.06f;float Ο=Ϭ.X+ɶ.X*0.94f;float ϲ=Ϭ.Y
+ɶ.Y*0.06f;ϰ(ϫ,Ҭ,new Vector2(Ξ,ϲ),Ƨ,1.00f,TextAlignment.LEFT);ϰ(ϫ,"SAC",new Vector2(Ο,ϲ+4f),ƪ,0.62f,TextAlignment.RIGHT);
л(ϫ,new Vector2(Ϭ.X+ɶ.X*0.5f,ϲ+39f),new Vector2(ɶ.X*0.88f,2f),Ʀ);}void ѐ(MySpriteDrawFrame ϫ,Vector2 Ү,Vector2 и,float ү,
Color Ұ){ү=Math.Min(1f,Math.Max(0f,ү));л(ϫ,Ү+и*0.5f,и,Ʀ);float ұ=Math.Max(0f,(и.X-4f)*ү);if(ұ>0f)л(ϫ,new Vector2(Ү.X+2f+ұ*
0.5f,Ү.Y+и.Y*0.5f),new Vector2(ұ,Math.Max(2f,и.Y-4f)),Ұ);}void л(MySpriteDrawFrame ϫ,Vector2 ы,Vector2 и,Color җ){MySprite Ҳ
=new MySprite(SpriteType.TEXTURE,"SquareSimple",ы,и,җ);ϫ.Add(Ҳ);}void ϰ(MySpriteDrawFrame ϫ,string ң,Vector2 ҳ,Color җ,
float Ҵ,TextAlignment ҵ){MySprite Ҳ=MySprite.CreateText(ң,"Debug",җ,Ҵ,ҵ);Ҳ.Position=ҳ;ϫ.Add(Ҳ);}
