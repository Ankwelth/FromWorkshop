// Terminal Cleaner v3.3
// By lBlackthorne 
// October 2017 
 
// Change Log 
// V 1.0 Prepend all blocks with {Grid Name] 
// V 1.5 Change Block header if Grid Name changes 
// V 2.0 Refactor and bug fix 
// V 3.0 Added Grid-Reset function to restore terminal to defaults - Run with argument "Reset" 
		// Auto-hiding of grouped blocks 
// V 3.1 Auto-hiding of misc. blocks
// V 3.2 Added [TC:NoHide] to prevent hiding of specific blocks
// V 3.3 Added Argument options to Rename grid and disable auto-hiding
//    Arguments:
//       DoHiding = bool
//       Reset
//       GridName = String
//  Reset preemts all other arguments and resets the names of all blocks on the grid to default. Use with caution.
 
// Prefixes the name of every terminal block with {Grid Name} 
// Updates block names if Grid Name changes 
// TODO: Auto-group Airlocks and Hangar doors 
// TODO: Auto-group thrusters by Grid and Type 
List<String> HideableBlocks = new List<String> { 
  "LargeEnergyModule", 
  "LargeEffectivenessModule", 
  "LargeProductivityModule", 
  "LargeBlockLargeContainer", 
  "LargeBlockSmallContainer", 
  "SmallBlockLargeContainer", 
  "SmallBlockSmallContainer", 
  "SmallBlockMediumContainer", 
  "MediumContainer", 
  "VirtualMassLarge", 
  "VirtualMassSmall", 
  "LargeBlockSpaceBall", 
  "SmallControlPanel", 
  "ControlPanel", 
  "LargeBlockSolarPanel", 
  "SmallBlockSolarPanel" 
}; 
bool DoHiding = true;
String ArgPattern = @"(\w+)(?:\s*=\s*([\w ]+)|\n)?";
public static System.Text.RegularExpressions.Regex ArgExpr;

public Program() {
    ArgExpr = new System.Text.RegularExpressions.Regex(ArgPattern);
}
 
public void Main(string argument) {
  System.Text.RegularExpressions.MatchCollection Matches = ArgExpr.Matches(argument);

  if(argument != "") {
    foreach(System.Text.RegularExpressions.Match match in Matches) {
      Echo(match.Groups[1].Value);
      if(match.Groups[1].Value == "Reset") {
        ResetGrid();
      } else {
        if( match.Groups[1].Value == "GridName" ) {
            Me.CubeGrid.CustomName = match.Groups[2].Value;
        }
        if(match.Groups[1].Value == "DoHiding") {
          DoHiding = Convert.ToBoolean(match.Groups[2].Value);
        }
        Rename();
        if(DoHiding) {
          HideGroupedBlocks();
          HideOtherBlocks();
        }
      }
    }
  } else {
    Rename();
      if(DoHiding) {
        HideGroupedBlocks();
        HideOtherBlocks();
      }
  }
} 
 
public void ResetGrid() { 
  List<IMyTerminalBlock> Blocks = new List<IMyTerminalBlock>(); 
 
  GridTerminalSystem.GetBlocks(Blocks); 
  foreach(IMyTerminalBlock Block in Blocks) { 
     Block.CustomName = Block.DefinitionDisplayNameText + " " + Block.NumberInGrid.ToString(); 
     Block.ShowInTerminal = true; 
     Block.ShowInToolbarConfig = true; 
  } 
} 
public void Rename() { 
  List<IMyTerminalBlock> Blocks = new List<IMyTerminalBlock>(); 
  String Pattern = @"(^((?!\{.+\}).)*)$"; 
  System.Text.RegularExpressions.Regex Expr = new System.Text.RegularExpressions.Regex(Pattern); 
  System.Text.RegularExpressions.Regex rExpr = new System.Text.RegularExpressions.Regex(@"\{.+\}"); 
  String newName = ""; 
  String Header = ""; 
 
  GridTerminalSystem.GetBlocksOfType<IMyTerminalBlock>(Blocks, B => IsDirty(B) | IsChanged(B)); 
  foreach(IMyTerminalBlock B in Blocks) { 
    Header = "{" + B.CubeGrid.CustomName + "} "; 
    Header = Header.Trim(); 
    if(Expr.Match(B.CustomName).Success == true) { 
      newName = Header +  " " + B.CustomName; 
    } 
    else { 
      newName = rExpr.Replace(B.CustomName, Header); 
    } 
    B.CustomName = newName; 
  } 
  Echo("Renamed " + Blocks.Count.ToString() + " Blocks."); 
} 
 
public void HideGroupedBlocks() { 
  List<IMyBlockGroup> Groups = new List<IMyBlockGroup>(); 
  List<IMyTerminalBlock> Blocks = new List<IMyTerminalBlock>(); 
 
  GridTerminalSystem.GetBlockGroups(Groups); 
  foreach(IMyBlockGroup Group in Groups) { 
    Group.GetBlocks(Blocks); 
    foreach(IMyTerminalBlock Block in Blocks) { 
      if(Block.ShowInTerminal) 
        Block.ShowInTerminal = false; 
      if(Block.ShowInToolbarConfig) 
        Block.ShowInToolbarConfig = false; 
    } 
    Blocks.Clear(); 
  } 
//  Echo("Hid " + Groups.Count.ToString() + " Block Groups."); 
} 
 
public void HideOtherBlocks() { 
  List<IMyTerminalBlock> Blocks = new List<IMyTerminalBlock>(); 
 
  GridTerminalSystem.GetBlocksOfType<IMyTerminalBlock>(Blocks, B => Hideable(B)); 
  foreach(IMyTerminalBlock B in Blocks) { 
    B.ShowInTerminal = false; 
    B.ShowInToolbarConfig = false; 
  } 
  Echo("Hid " + Blocks.Count.ToString() + " miscellaneous blocks."); 
} 
 
public bool Hideable(IMyTerminalBlock Block) { 
  bool T1 = Block.ShowInTerminal; 
  bool T2 = Block.ShowInToolbarConfig; 
  bool T3 = Block.CustomName.Contains("[TC:NoHide]"); 
 
  return (T1 || T2) && !T3 && 
          HideableBlocks.Contains(Block.BlockDefinition.SubtypeId); 
} 
 
public bool IsDirty(IMyTerminalBlock argument) { 
  String Pattern = @"(^((?!\{[a-zA-Z\d\s:\-]\}).)*)$"; 
  System.Text.RegularExpressions.Regex Expr = new System.Text.RegularExpressions.Regex(Pattern); 
  System.Text.RegularExpressions.Match M1 = Expr.Match(argument.CustomName); 
 
  return !M1.Success; 
} 
 
public bool IsChanged(IMyTerminalBlock argument) { 
  String Pattern = @"(^((?!(\{" + argument.CubeGrid.CustomName + @"\})).)*)$"; 
  System.Text.RegularExpressions.Regex Expr = new System.Text.RegularExpressions.Regex(Pattern); 
  System.Text.RegularExpressions.Match M = Expr.Match(argument.CustomName); 
 
  return M.Success; 
} 
