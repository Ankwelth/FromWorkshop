// ---------------------------------------------------------------------------// 
// --- Information Section ---------------------------------------------------// 
// ---------------------------------------------------------------------------// 
// Block Name Assist 
// Version : 2017031000 
// 
//   ****THIS PROGRAM SHOULD _NOT_ BE RAN BY A TIMER**** 
// 
// General Information (algorithm) :  
//   Mass renaming for terminal blocks 
// 
// Todo : 
// 
// Author(s) : 
//   Phil Allen phil@hilands.com 
// Last Edited By: 
//   phil@hilands.com 
// 
// Copyright (C) 2016  Philip Allen 
//   This program is free software: you can redistribute it and/or modify it under the terms of the GNU Lesser General Public License as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version. 
//   This program is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without even the implied warranty of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the GNU Lesser General Public License for more details. 
//   You should have received a copy of the GNU Lesser General Public License along with this program.  If not, see <http://www.gnu.org/licenses/>. 
 
bool boolVerbose=false; 
bool boolDebug=false; 
bool boolTest=false; 
bool boolLocalGrid = true; 
bool boolRemoteGrid = true; 
int intListLimit =100; 
//============================================================================// 
// storage variables 
//============================================================================// 
List<IMyTerminalBlock> lBlocks; 
//string strVerbose = ""; //removed so warning doesn't flag. 
//string strCMD = ""; //removed so warning doesn't flag. 
string strCMDArgs = ""; 
string strTemp = ""; 
// used for indexof locations 
int intStartLoc = 0; 
int intEndLoc = 0; 
int intStrLength = 0; 
StringBuilder refSBData; 
string strBlockType=""; 
bool boolBlockType=false; 
string strBlockDefinition=""; 
bool boolBlockDefinition=false; 
string strBlockNameContains=""; 
bool boolBlockNameContains=false; 
string strBlockNameExclude=""; 
bool boolBlockNameExclude=false; 
//============================================================================// 
// Main Method 
//============================================================================// 
void Main(string argument) 
{ 
    refSBData = new StringBuilder(); 
    if(boolTest) Echo("*** In Testing Mode ***\n"); 
    if(boolDebug) Echo("*** Debug Comments are on ***\n"); 
    if(boolVerbose) Echo("*** In Verbose Mode ***\n"); 
    //========================================================================// 
    // argument handling settings! 
    //========================================================================// 
    if (boolDebug) Echo ("argument: "+argument); 
    if(!String.IsNullOrEmpty(argument)) 
    { 
        // using startswith instead of contains 
        if(argument.ToLower().Trim() == "localgridon") 
        { 
            Echo("Enable changes to local grid"); 
            boolLocalGrid=true; 
            return; 
        } 
        else if(argument.ToLower().Trim() == "localgridoff") 
        { 
            Echo("Disable changes to local grid"); 
            boolLocalGrid=false; 
            return; 
        } 
        else if(argument.ToLower().Trim() == "remotegridon") 
        { 
            Echo("Enable changes to remote grid"); 
            boolRemoteGrid=true; 
            return; 
        } 
        else if(argument.ToLower().Trim() == "remotegridoff") 
        { 
            Echo("Disable changes to remote grid"); 
            boolRemoteGrid=false; 
            return; 
        } 
        else if(argument.ToLower().Trim() == "teston") 
        { 
            Echo("Enabling Test Mode, changes are not live."); 
            boolTest=true; 
            return; 
        } 
        else if(argument.ToLower().Trim() == "testoff") 
        { 
            Echo("Disabling Test Mode, changes will be live!"); 
            boolTest=false; 
            return; 
        } 
        else if(argument.ToLower().Trim() == "verboseon") 
        { 
            Echo("Enabling Verbose Mode"); 
            boolVerbose=true; 
            return; 
        } 
        else if(argument.ToLower().Trim() == "verboseoff") 
        { 
            Echo("Disabling Verbose Mode"); 
            boolVerbose=false; 
            return; 
        } 
        else if(argument.ToLower().Trim() == "debugon") 
        { 
            Echo("Enabling Debug Mode"); 
            boolDebug=true; 
            return; 
        } 
        else if(argument.ToLower().Trim() == "debugoff") 
        { 
            Echo("Disabling Debug Mode"); 
            boolDebug=false; 
            return; 
        } 
        else if(argument.ToLower().StartsWith("setblocktype")) 
        { 
            boolBlockType=true; 
            strCMDArgs=SplitArgument(argument); 
            if(strCMDArgs.Length < 1) 
            { 
                Echo("No argument supplied for SetBlockType\n"); 
                help(); 
                return; 
            } 
            strBlockType=strCMDArgs; 
            Echo("Enabling Check Block Type Mode"); 
            return; 
        } 
        else if(argument.ToLower().Trim() == "clearblocktype") 
        { 
            strBlockType=""; 
            boolBlockType=false; 
            Echo("Disabling Check Block Type Mode"); 
            return; 
        } 
        else if(argument.ToLower().StartsWith("setblockdefinition")) 
        { 
            boolBlockDefinition=true; 
            strCMDArgs=SplitArgument(argument); 
            if(strCMDArgs.Length < 1) 
            { 
                Echo("No argument supplied for SetBlockDefinition\n"); 
                help(); 
                return; 
            } 
            strBlockDefinition=strCMDArgs; 
            Echo("Enabling Check Block Definition Mode"); 
            return; 
        } 
        else if(argument.ToLower().Trim() == "clearblockdefinition") 
        { 
            strBlockDefinition=""; 
            boolBlockDefinition=false; 
            Echo("Disabling Check Block Definition Mode"); 
            return; 
        } 
 
 
        else if(argument.ToLower().StartsWith("namecontains")) 
        { 
            boolBlockNameContains=true; 
            strCMDArgs=SplitArgument(argument); 
            if(strCMDArgs.Length < 1) 
            { 
                Echo("No argument supplied for name\n"); 
                help(); 
                return; 
            } 
            strBlockNameContains=strCMDArgs; 
            Echo("Enabling Name Contains Mode"); 
            return; 
        } 
        else if(argument.ToLower().Trim() == "clearnamecontains") 
        { 
            strBlockNameContains=""; 
            boolBlockNameContains=false; 
            Echo("Disabling Name Contains Mode"); 
            return; 
        } 
 
        else if(argument.ToLower().StartsWith("nameexclude")) 
        { 
            boolBlockNameExclude=true; 
            strCMDArgs=SplitArgument(argument); 
            if(strCMDArgs.Length < 1) 
            { 
                Echo("No argument supplied for name\n"); 
                help(); 
                return; 
            } 
            strBlockNameExclude=strCMDArgs; 
            Echo("Enabling Name Exclude Mode"); 
            return; 
        } 
        else if(argument.ToLower().Trim() == "clearnameexclude") 
        { 
            strBlockNameExclude=""; 
            boolBlockNameExclude=false; 
            Echo("Disabling Name Contains Mode"); 
            return; 
        } 
        else if(argument.ToLower().Trim() == "listcount") 
        { 
            if(!GetBlocks()) { Echo ("No Terminal Blocks Found"); return; } 
            Echo ("Blocks Count: "+lBlocks.Count); 
        } 
        else if(argument.ToLower().Trim() == "list") 
        { 
            if(!GetBlocks()) { Echo ("No Terminal Blocks Found"); return; } 
            Echo ("Blocks Count: "+lBlocks.Count); 
 
            if(lBlocks.Count > intListLimit) 
            { 
                Echo("**Limiting displayed items to "+intListLimit+"**"); 
                Echo ("Blocks in list"); 
                for (int n=0; n <intListLimit; n++) 
                { 
                    Echo (lBlocks[n].CustomName); 
                } 
            } 
            else 
            { 
                Echo ("Blocks in list"); 
                for (int n=0; n <lBlocks.Count; n++) 
                { 
                    Echo (lBlocks[n].CustomName); 
                    //Echo (lBlocks[i].CubeGrid.ToString()); 
                } 
            } 
            return; 
        } 
        else if(argument.ToLower().StartsWith("listlimit")) 
        { 
            strCMDArgs=SplitArgument(argument); 
            if(strCMDArgs.Length < 1) 
            { 
                Echo("No argument supplied for ListLimit\n"); 
                help(); 
                return; 
            } 
            if(Int32.TryParse(strCMDArgs, out intListLimit)) 
            { 
                Echo("List Limit set to: "+intListLimit.ToString()); 
                return; 
            } 
            else 
            { 
                Echo("Supplied argument for ListLimit does not appear to be an integer"); 
            } 
        } 
        else if(argument.ToLower().Trim() == "settings") 
        { 
            EchoSettings(); 
            return; 
        } 
    //========================================================================// 
    // more arguments calling methods 
    //========================================================================// 
        else if(argument.ToLower().StartsWith("repex")) 
        { 
            Echo ("Start REPEX sequence"); 
            if(!GetBlocks()) { Echo ("No Terminal Blocks Found"); return; } 
            strCMDArgs=SplitArgument(argument); 
            if(strCMDArgs.Length < 1) 
            { 
                Echo("No argument supplied for REPEX\n"); 
                help(); 
                return; 
            } 
            repex(strCMDArgs); 
        } 
        else if(argument.ToLower().StartsWith("rep")) 
        { 
            Echo ("Start REP sequence"); 
            if(!GetBlocks()) { Echo ("No Terminal Blocks Found"); return; } 
            strCMDArgs=SplitArgument(argument); 
            if(strCMDArgs.Length < 1) 
            { 
                Echo("No argument supplied for REP\n"); 
                help(); 
                return; 
            } 
            rep(strCMDArgs); 
        } 
        else if (argument.ToLower().StartsWith("trim")) 
        { 
            Echo ("Start TRIM sequence"); 
            if(!GetBlocks()) { Echo ("No Terminal Blocks Found"); return; } 
            trim(); 
        } 
        else if (argument.ToLower().StartsWith("remnumhex")) 
        { 
            Echo ("Start REMNUMHEX sequence"); 
            if(!GetBlocks()) { Echo ("No Terminal Blocks Found"); return; } 
            remnumhex(); 
        } 
        else if (argument.ToLower().StartsWith("remnum")) 
        { 
            Echo ("Start REMNUM sequence"); 
            if(!GetBlocks()) { Echo ("No Terminal Blocks Found"); return; } 
            remnum(); 
        } 
        else if (argument.ToLower().StartsWith("renumhex")) 
        { 
            Echo ("Start RENUMHEX sequence"); 
            if(!GetBlocks()) { Echo ("No Terminal Blocks Found"); return; } 
            remnumhex();// remove hex numbers first 
            renumhex(); 
        } 
        else if (argument.ToLower().StartsWith("renum")) 
        { 
            Echo ("Start RENUM sequence"); 
            if(!GetBlocks()) { Echo ("No Terminal Blocks Found"); return; } 
            remnum();// remove numbers first 
            renum(); 
        } 
        else if (argument.ToLower().StartsWith("res")) 
        { 
            Echo ("Start RES sequence"); 
            if(!GetBlocks()) { Echo ("No Terminal Blocks Found"); return; } 
            res(); 
        } 
        else if(argument.ToLower().StartsWith("rempar")) 
        { 
            Echo ("Start REMPAR sequence"); 
            if(!GetBlocks()) { Echo ("No Terminal Blocks Found"); return; } 
            rempar(); 
        } 
        else if(argument.ToLower().StartsWith("rembra")) 
        { 
            Echo ("Start REMBRA sequence"); 
            if(!GetBlocks()) { Echo ("No Terminal Blocks Found"); return; } 
            rembra(); 
        } 
        else if (argument.ToLower().StartsWith("pre")) 
        { 
            Echo ("Start PRE sequence"); 
            if(!GetBlocks()) { Echo ("No Terminal Blocks Found"); return; } 
            //pre(SplitArgument(argument)); 
            strCMDArgs=SplitArgument(argument); 
            if(strCMDArgs.Length < 1) 
            { 
                Echo("No argument supplied for PRE\n"); 
                help(); 
                return; 
            } 
            pre(strCMDArgs); 
        } 
        else if (argument.ToLower().StartsWith("app")) 
        { 
            Echo ("Start APP sequence"); 
            if(!GetBlocks()) { Echo ("No Terminal Blocks Found"); return; } 
            strCMDArgs=SplitArgument(argument); 
            if(strCMDArgs.Length < 1) 
            { 
                Echo("No argument supplied for PRE\n"); 
                help(); 
                return; 
            } 
            app(strCMDArgs); 
        } 
        // rem needs to be after rempar, rembra, etc. 
        else if(argument.ToLower().StartsWith("rem")) 
        { 
            Echo ("Start REM sequence"); 
            if(!GetBlocks()) { Echo ("No Terminal Blocks Found"); return; } 
            strCMDArgs=SplitArgument(argument); 
            if(strCMDArgs.Length < 1) 
            { 
                Echo("No argument supplied for REM\n"); 
                help(); 
                return; 
            } 
            rem(strCMDArgs); 
        } 
        else if(argument.ToLower().StartsWith("ren")) 
        { 
            Echo ("Start REN sequence"); 
            if(!GetBlocks()) { Echo ("No Terminal Blocks Found"); return; } 
            strCMDArgs=SplitArgument(argument); 
            if(strCMDArgs.Length < 1) 
            { 
                Echo("No argument supplied for REN\n"); 
                help(); 
                return; 
            } 
            ren(strCMDArgs); 
        } 
        else 
        { 
            Echo ("Valid argument not found\n"); 
            help(); 
            return; 
        } 
    } 
    else 
    { 
        if(boolDebug) Echo ("Empty argument field\n"); 
        help(); 
        return; 
    } 
    if(boolVerbose) Echo(refSBData.ToString().Trim()); 
} 
//============================================================================// 
//  
//============================================================================// 
void help() 
{ 
    string strHelp="==== Command arguments ====\n"+ 
    "REM <string> - Remove\n"+ 
    "PRE <string> - Prepend\n"+ 
    "APP <string> - Append\n"+ 
    "REP \"<string>\" \"<string>\" - Replace\n"+ 
    "REPEX \"<string>\" \"<string>\" - Exact\n"+ 
    "REN <string> - Rename\n"+ 
    "RES - Reset\n"+ 
    "TRIM - TRIM white spaces\n"+ 
    "REMPAR - Remove Parenthesis\n"+ 
    "REMBRA - Remove Brackets\n"+ 
    "REMNUM - Remove Numbers\n"+ 
    "RENUM - ReNumber\n"+ 
    "REMNUMHEX - Remove HEX\n"+ 
    "RENUMHEX - ReNumber in HEX\n"+ 
    "\n"+ 
    "==== Setting arguments ====\n"+ 
    "Settings - list settings\n"+ 
    "List - Block Names to mod\n"+ 
    "ListCount - Count of Blocks to mod\n"+ 
    "ListLimit <int> - List cmd count\n"+ 
    "\n"+ 
    "LocalGridON - Default on\n"+ 
    "LocalGridOFF\n"+ 
    "RemoteGridOn - Default on\n"+ 
    "RemoteGridOff\n"+ 
    "\n"+ 
    "NameContains \"<string>\" ... \"<string>\"\n"+ 
    "ClearNameContains\n"+ 
    "NameExclude \"<string>\" ... \"<string\"\n"+ 
    "ClearNameExclude\n"+ 
    "\n"+ 
    "SetBlockType <string>\n"+ 
    "ClearBlockType\n"+ 
    "SetBlockDefinition <string>\n"+ 
    "ClearBlockDefinition\n"+ 
    "\n"+ 
    "TestON - Default off\n"+ 
    "TestOFF\n"+ 
    "VerboseON - Default off\n"+ 
    "VerboseOFF\n"+ 
    "DebugOn - Default off\n"+ 
    "DebugOff"; 
    Echo(strHelp); 
} 
//============================================================================// 
//  
//============================================================================// 
void EchoSettings() 
{ 
    Echo("==== Current Settings ===="); 
    if(boolLocalGrid) 
        Echo("Check Local Grid: On"); 
    else 
        Echo("Check Local Grid: Off"); 
    if(boolRemoteGrid) 
        Echo("Check Remote Grid: On"); 
    else 
        Echo("Check Remote Grid: Off"); 
    Echo(""); 
    if(boolBlockNameContains) 
    { 
        Echo("Name Contains: On"); 
        Echo("Name Contains String: "+strBlockNameContains); 
    } 
    else 
        Echo("Name Contains: Off"); 
    if(boolBlockNameExclude) 
    { 
        Echo("Name Exclude: On"); 
        Echo("Name Exclude String: "+strBlockNameExclude); 
    } 
    else 
        Echo("Name Exclude: Off"); 
    Echo(""); 
    if(boolBlockType) 
    { 
        Echo("Check Block Type: On"); 
        Echo("Block Type Set to: "+strBlockType); 
    } 
    else 
        Echo("Check Block Type: Off"); 
    if(boolBlockDefinition) 
    { 
        Echo("Check Block Definition: On"); 
        Echo("Block Definition Set to: "+strBlockType); 
    } 
    else 
        Echo("Check Block Definition: Off"); 
    Echo(""); 
    Echo("List Limit: "+intListLimit.ToString()); 
    if (boolVerbose) 
        Echo("Verbose: On"); 
    else 
        Echo("Verbose: Off"); 
    if (boolTest) 
        Echo("Test: On"); 
    else 
        Echo("Test: Off"); 
    if(boolDebug) 
        Echo("Debug: On"); 
    else 
        Echo("Debug: Off"); 
    return; 
} 
//============================================================================// 
// GetBlocks 
//============================================================================// 
bool GetBlocks() 
{ 
    bool boolFoundBlocks = false; 
    lBlocks = new List<IMyTerminalBlock>(); 
    GridTerminalSystem.GetBlocksOfType<IMyTerminalBlock>(lBlocks); 
    if (lBlocks.Count > 0) 
        boolFoundBlocks = true; 
    if(!boolLocalGrid) removeLocalGridsFromList(); 
    if(!boolRemoteGrid) removeRemoteGridsFromList(); 
    if(boolBlockType) removeBlockTypesFromList(); 
    if(boolBlockDefinition) removeBlockDefinitionsFromList(); 
    if(boolBlockNameContains) blockNameContains(); 
    if(boolBlockNameExclude) blockNameExclude(); 
    return boolFoundBlocks; 
} 
//============================================================================// 
// SplitArgument 
// - returns supplied argument from PB without this programs cmd 
//============================================================================// 
// why do this, just do a remove of argument from command. works for now... 
string SplitArgument(string strArgument) 
{ 
    string[] arrArgument = strArgument.Split(' '); 
    var refStrData = new StringBuilder(); 
    for (int i=1; i < arrArgument.Length; i++) 
    { 
        refStrData.Append(arrArgument[i]+" "); 
        if (boolDebug) Echo("Split argument to: "+arrArgument[i]); 
    } 
    var strData = refStrData.ToString().Trim(); 
    if(boolDebug) Echo("argument Length: "+strData.Length.ToString()); 
    return strData; 
} 
//============================================================================// 
// REMNUM - Remove Numbers 
//============================================================================// 
void remnum() 
{ 
    int intChangeCount=0; 
    for (int i=0; i <lBlocks.Count; i++) 
    { 
        strTemp = lBlocks[i].CustomName; 
        // cycle, check if string length is larger than zero, and last char is a digit, substring to remove last char which is a digit. 
        while(strTemp.Length > 0 && char.IsDigit(strTemp[strTemp.Length - 1])) 
            strTemp = strTemp.Substring(0, strTemp.Length -1); 
        //trim whitespaces at end. 
        strTemp = strTemp.Trim(); 
        if(lBlocks[i].CustomName != strTemp) 
        { 
            if (boolVerbose) refSBData.AppendLine("Changing: \""+lBlocks[i].CustomName+"\""); 
            if (boolVerbose) refSBData.AppendLine("To: \""+strTemp+"\""); 
            if(!boolTest) 
                lBlocks[i].CustomName = strTemp; 
                //lBlocks[i].SetCustomName(strTemp); 
            intChangeCount++; 
        } 
    } 
    Echo("Changed "+intChangeCount+" blocks"); 
} 
//============================================================================// 
// REMNUMHEX - Remove Hex Numbers 
//============================================================================// 
void remnumhex() 
{ 
    int intChangeCount=0; 
    bool boolIsHex = true; 
    for (int i=0; i <lBlocks.Count; i++) 
    { 
        strTemp = lBlocks[i].CustomName; 
        // get the last two characters and check if they are hex. 
        //Echo(strTemp[strTemp.Length-2].ToString()+strTemp[strTemp.Length-1].ToString()); 
        boolIsHex = true; 
        if((strTemp[strTemp.Length-2] >= '0' && strTemp[strTemp.Length-2] <='9') || (strTemp[strTemp.Length-2] >='A' && strTemp[strTemp.Length-2] <= 'F')) 
        {}// 
        else 
            boolIsHex = false; 
//    Echo("Char 1 possibly hex"); 
        if((strTemp[strTemp.Length-1] >= '0' && strTemp[strTemp.Length-1] <='9') || (strTemp[strTemp.Length-1] >='A' && strTemp[strTemp.Length-1] <= 'F')) 
        {}// 
        else 
            boolIsHex = false; 
        if(boolIsHex) 
        { 
            strTemp = strTemp.Substring(0,strTemp.Length-2).Trim(); 
            //Echo(strTemp); 
            //Echo(lBlocks[i].CustomName); 
            if(lBlocks[i].CustomName != strTemp) 
            { 
                if (boolVerbose) refSBData.AppendLine("Changing: \""+lBlocks[i].CustomName+"\"\nTo: \""+strTemp+"\""); 
                if(!boolTest) 
                    lBlocks[i].CustomName = strTemp; 
                    //lBlocks[i].SetCustomName(strTemp); 
                intChangeCount++; 
            } 
        } 
    } 
    Echo("Changed "+intChangeCount+" blocks"); 
} 
//============================================================================// 
//  Re Number Blocks (runs remnum first) 
//============================================================================// 
void renum() 
{ 
    int intChangeCount=0; 
    Dictionary<string, int> dBlockCount = new Dictionary<string, int>(); 
    string strKey = ""; 
    int intCount = 0; 
    for (int i=0; i <lBlocks.Count; i++) 
    { 
        strKey = lBlocks[i].CustomName; 
        intCount = 0; 
        // try to get count from dictionary. 
        dBlockCount.TryGetValue(strKey, out intCount); 
        // add one to count, 0 if not found 
        intCount++; 
        // put our new count in for block name 
        dBlockCount[strKey] = intCount; 
        if (intCount > 1)// if we don't want to have the block with 1 
        { 
            if (boolVerbose) refSBData.AppendLine("Changing: \""+lBlocks[i].CustomName+"\"\nTo: \""+lBlocks[i].CustomName + " " + intCount.ToString()+"\""); 
            if(!boolTest) 
                lBlocks[i].CustomName = lBlocks[i].CustomName + " " + intCount.ToString(); 
                //lBlocks[i].SetCustomName(lBlocks[i].CustomName + " " + intCount.ToString()); 
        } 
        intChangeCount++; 
    } 
    Echo("Changed "+intChangeCount+" blocks"); 
} 
//============================================================================// 
// Re Number Blocks with Hexidecimal, run remnum first it's buggy.... 
//============================================================================// 
void renumhex() 
{ 
    int intChangeCount=0; 
    Dictionary<string, int> dBlockCount = new Dictionary<string, int>(); 
    string strKey = ""; 
    int intCount = 0; 
    for (int i=0; i <lBlocks.Count; i++) 
    { 
        strKey = lBlocks[i].CustomName; 
        intCount = 0; 
        // try to get count from dictionary. 
        dBlockCount.TryGetValue(strKey, out intCount); 
        // add one to count, 0 if not found 
        //Echo("Count: "+ intCount.ToString()); 
        intCount++; 
        // put our new count in for block name 
        dBlockCount[strKey] = intCount; 
        //if (count > 1)// if we don't want to have the block with 1 
        if (boolVerbose) refSBData.AppendLine("Changing: \""+lBlocks[i].CustomName+"\"\nTo: \""+lBlocks[i].CustomName + " " + intCount.ToString("X2")+"\""); 
        if(!boolTest) 
            lBlocks[i].CustomName = lBlocks[i].CustomName + " " + intCount.ToString("X2"); 
            //lBlocks[i].SetCustomName(lBlocks[i].CustomName + " " + intCount.ToString("X2")); 
        intChangeCount++; 
    } 
    Echo("Changed "+intChangeCount+" blocks"); 
} 
//============================================================================// 
// Remove Parenthesis 
//============================================================================// 
void rempar() 
{ 
    int intChangeCount=0; 
    for (int i=0; i <lBlocks.Count; i++) 
    { 
        intStartLoc = 0; 
        intEndLoc = 0; 
        intStartLoc = lBlocks[i].CustomName.IndexOf("("); 
        if (intStartLoc == -1) 
        { 
            if (boolDebug) Echo("No Start Parenthesis '(' found in "+lBlocks[i].CustomName); 
            continue; 
        } 
        intEndLoc = lBlocks[i].CustomName.LastIndexOf(")"); 
        if (intEndLoc == -1) 
        { 
            if (boolDebug) Echo("No End Parenthesis '(' found in "+lBlocks[i].CustomName); 
            continue; 
        } 
        // Take care of double spaces if string have space around them, this way we don't have to quote our data. 
        if(intStartLoc > 0) 
        { 
            char charPre = lBlocks[i].CustomName[intStartLoc-1]; 
            if(Char.IsWhiteSpace(charPre)) 
            { 
                intStartLoc--; 
            } 
        } 
        if (boolVerbose) refSBData.AppendLine("Changing: \""+lBlocks[i].CustomName+"\"\nTo: \""+lBlocks[i].CustomName.Remove(intStartLoc, intEndLoc + 1 - intStartLoc).Trim()+"\""); 
        intChangeCount++; 
        if(!boolTest) 
            lBlocks[i].CustomName = lBlocks[i].CustomName.Remove(intStartLoc, intEndLoc + 1 - intStartLoc).Trim(); 
            //lBlocks[i].SetCustomName(lBlocks[i].CustomName.Remove(intStartLoc, intEndLoc + 1 - intStartLoc).Trim()); 
    } 
    Echo("Changed "+intChangeCount+" blocks"); 
} 
//============================================================================// 
// Remove Brackets 
//============================================================================// 
void rembra() 
{ 
    int intChangeCount=0; 
    for (int i=0; i <lBlocks.Count; i++) 
    { 
        intStartLoc = 0; 
        intEndLoc = 0; 
 
        intStartLoc = lBlocks[i].CustomName.IndexOf("["); 
        if (intStartLoc == -1) 
        { 
            if (boolDebug) Echo("No Start Bracket '[' found in "+lBlocks[i].CustomName); 
            continue; 
        } 
        intEndLoc = lBlocks[i].CustomName.LastIndexOf("]"); 
        if (intEndLoc == -1) 
        { 
            if (boolDebug) Echo("No End Bracket ']' found in "+lBlocks[i].CustomName); 
            continue; 
        } 
        Echo("Found Brackets in \""+lBlocks[i].CustomName+"\""); 
        // Take care of double spaces if string have space around them, this way we don't have to quote our data. 
        if(intStartLoc > 0) 
        { 
            char charPre = lBlocks[i].CustomName[intStartLoc-1]; 
            if(Char.IsWhiteSpace(charPre)) 
            { 
                intStartLoc--; 
            } 
        } 
        if (boolVerbose) refSBData.AppendLine("Changing: \""+lBlocks[i].CustomName+"\"\nTo:\""+lBlocks[i].CustomName.Remove(intStartLoc, intEndLoc + 1 - intStartLoc).Trim()+"\""); 
        intChangeCount++; 
        if(!boolTest) 
            lBlocks[i].CustomName = lBlocks[i].CustomName.Remove(intStartLoc, intEndLoc + 1 - intStartLoc).Trim(); 
            //lBlocks[i].SetCustomName(lBlocks[i].CustomName.Remove(intStartLoc, intEndLoc + 1 - intStartLoc).Trim()); 
    } 
    Echo("Changed "+intChangeCount+" blocks"); 
} 
//============================================================================// 
// Trim White Spaces from ends 
//============================================================================// 
void trim() 
{ 
    int intChangeCount=0; 
    strTemp=""; 
    for (int i=0; i <lBlocks.Count; i++) 
    { 
        strTemp=lBlocks[i].CustomName.Trim(); 
        // if trim changes the block name push change 
//        if(strTemp == lBlocks[i].CustomName) 
        if(!strTemp.Equals(lBlocks[i].CustomName)) 
        { 
            intChangeCount++; 
            if (boolDebug) Echo("Trimming Block"); 
            if (boolVerbose) refSBData.AppendLine("Changing: \""+lBlocks[i].CustomName+"\"\nTo: \""+strTemp+"\""); 
            if(!boolTest) 
                lBlocks[i].CustomName = strTemp; 
                //lBlocks[i].SetCustomName(strTemp); 
        } 
    } 
    Echo("Changed "+intChangeCount+" blocks"); 
} 
//============================================================================// 
// Prepend string 
//============================================================================// 
void pre(string strArgument) 
{ 
    int intChangeCount=0; 
    if(boolVerbose) 
        refSBData.AppendLine("Prepending " + lBlocks.Count + " blocks on the grid with \""+strArgument+"\"\n"); 
    for (int i=0; i <lBlocks.Count; i++) 
    { 
        if(boolVerbose) refSBData.AppendLine("Changing: " +lBlocks[i].CustomName+"\nTo: " + strArgument + " " +lBlocks[i].CustomName); 
        if(!boolTest) 
            lBlocks[i].CustomName = strArgument + " " +lBlocks[i].CustomName; 
            //lBlocks[i].SetCustomName(strArgument + " " +lBlocks[i].CustomName); 
        intChangeCount++; 
    } 
    Echo("Changed "+intChangeCount+" blocks"); 
} 
//============================================================================// 
// Append String 
//============================================================================// 
void app(string strArgument) 
{ 
    int intChangeCount=0; 
    if(boolVerbose) refSBData.AppendLine("Appending " + lBlocks.Count + " blocks on the grid with \""+strArgument+"\"\n"); 
    for (int i=0; i <lBlocks.Count; i++) 
    { 
        if(boolVerbose) refSBData.AppendLine("Changing: " +lBlocks[i].CustomName+"\nTo: " + lBlocks[i].CustomName + " " + strArgument); 
        if(!boolTest) 
            lBlocks[i].CustomName = lBlocks[i].CustomName + " " + strArgument; 
            //lBlocks[i].SetCustomName(lBlocks[i].CustomName + " " + strArgument); 
        intChangeCount++; 
    } 
    Echo("Changed "+intChangeCount+" blocks"); 
} 
//============================================================================// 
// Replace string with string 
//============================================================================// 
void rep(string strArgument) 
{ 
    int intChangeCount=0; 
    //arrArgument[1] - first value 
    //arrArgument[3] - second value 
    string[] arrArgument = strArgument.Split('"'); 
    for (int i=0; i < arrArgument.Length; i++) 
    { 
        if (boolDebug) Echo("Split Argument to:"+arrArgument[i]); 
    } 
    // should have 5 arr elements. need to grab 2 and 4 
    if (arrArgument.Length < 4) 
    { 
        Echo("Issue with arguments for REP, did you add quotes around your find and replace strings?");  
        return; 
    } 
    if(boolDebug) Echo("Arg 1: "+arrArgument[1]); 
    if(boolDebug) Echo("Arg 2: "+arrArgument[3]); 
    for (int i=0; i <lBlocks.Count; i++) 
    { 
        // see if the name of block has what we are looking for. 
        if (lBlocks[i].CustomName.Contains(arrArgument[1])) 
        { 
            intChangeCount++; 
            // find location of string we are looking for. 
            int intReplaceLoc = lBlocks[i].CustomName.IndexOf(arrArgument[1]); 
            // make sure the string exists, which it will per the previous is statement checks for contains. 
            if (intReplaceLoc != -1) 
            { 
                if(boolVerbose) refSBData.AppendLine("Changing: " + lBlocks[i].CustomName +"\nTo: " + lBlocks[i].CustomName.Substring(0,intReplaceLoc) + arrArgument[3] + lBlocks[i].CustomName.Substring((intReplaceLoc + arrArgument[1].Length)) + "\n"); 
            if (!boolTest) // if testing do not actually change names. 
                lBlocks[i].CustomName = lBlocks[i].CustomName.Substring(0,intReplaceLoc) + arrArgument[3] + lBlocks[i].CustomName.Substring((intReplaceLoc + arrArgument[1].Length)); 
                //lBlocks[i].SetCustomName(lBlocks[i].CustomName.Substring(0,intReplaceLoc) + arrArgument[3] + lBlocks[i].CustomName.Substring((intReplaceLoc + arrArgument[1].Length))); 
            } 
        } 
    } 
    Echo("Changed "+intChangeCount+" blocks"); 
} 
//============================================================================// 
// REPEX Replace Exact, like replace but exact name and won't take partial names. 
//============================================================================// 
void repex(string strArgument) 
{ 
    int intChangeCount=0; 
    //arrArgument[1] - first value 
    //arrArgument[3] - second value 
    string[] arrArgument = strArgument.Split('"'); 
    for (int i=0; i < arrArgument.Length; i++) 
    { 
        if (boolDebug) Echo("Split Argument to:"+arrArgument[i]); 
    } 
    // should have 5 arr elements. need to grab 2 and 4 
    if (arrArgument.Length < 4) 
    { 
        Echo("Issue with arguments for REPEX, did you add quotes around your find and replace strings?");  
        return; 
    } 
    if(boolDebug) Echo("Arg 1: "+arrArgument[1]); 
    if(boolDebug) Echo("Arg 2: "+arrArgument[3]); 
    for (int i=0; i <lBlocks.Count; i++) 
    { 
        // see if the name of block has what we are looking for. 
        //if (lBlocks[i].CustomName.Contains(arrArgument[1])) 
        if (lBlocks[i].CustomName == arrArgument[1]) 
        { 
            intChangeCount++; 
            if (boolVerbose) refSBData.AppendLine("Changing: " + lBlocks[i].CustomName +"\nTo: " + arrArgument[3] + "\n"); 
            if (!boolTest) // if testing do not actually change names. 
                lBlocks[i].CustomName = arrArgument[3]; 
                //lBlocks[i].SetCustomName(arrArgument[3]); 
             
        } 
    } 
    Echo("Changed "+intChangeCount+" blocks"); 
} 
//============================================================================// 
// REN Rename, Changes the name of the blocks to argument. 
//============================================================================// 
void ren(string strArgument) 
{ 
    int intChangeCount=0; 
    for (int i=0; i <lBlocks.Count; i++) 
    { 
        if(boolVerbose) refSBData.AppendLine("Changing: \""+lBlocks[i].CustomName+"\"\nTo: \""+strArgument+"\""); 
        if (!boolTest) 
            lBlocks[i].CustomName = strArgument; 
            //lBlocks[i].SetCustomName(strArgument); 
        intChangeCount++; 
    } 
    Echo("Changed "+intChangeCount+" blocks"); 
} 
//============================================================================// 
// Remove string 
//============================================================================// 
void rem(string strArgument) 
{ 
    int intChangeCount=0; 
    for (int i=0; i < lBlocks.Count; i++) 
    { 
        intStartLoc = 0; 
        intEndLoc = 0; 
        intStrLength = strArgument.Length; 
        intStartLoc = lBlocks[i].CustomName.IndexOf(strArgument); 
        if(intStartLoc == -1) 
        { 
            if (boolDebug) Echo(strArgument+" not found in" +lBlocks[i].CustomName); 
            continue; 
        } 
        //if(boolDebug) Echo("StartLoc: "+(intStartLoc).ToString()); 
        //if(boolDebug) Echo("EndLoc: "+(strArgument.Length + 1 + intStartLoc).ToString()); 
        //if(boolDebug) Echo("BlockLength: "+lBlocks[i].CustomName.Length); 
        // Take care of double spaces if string have space around them, this way we don't have to quote our data. 
        if(intStartLoc > 0) 
        { 
            char charPre = lBlocks[i].CustomName[intStartLoc-1]; 
            if(Char.IsWhiteSpace(charPre)) 
            { 
                intStartLoc--; 
                intStrLength++; 
            } 
        } 
        intChangeCount++; 
        if(boolVerbose) refSBData.AppendLine("Changing: \""+lBlocks[i].CustomName+"\"\nTo: \""+lBlocks[i].CustomName.Remove(intStartLoc, intStrLength).Trim()+"\""); 
        if(!boolTest) 
            lBlocks[i].CustomName = lBlocks[i].CustomName.Remove(intStartLoc, intStrLength).Trim(); 
            //lBlocks[i].SetCustomName(lBlocks[i].CustomName.Remove(intStartLoc, intStrLength).Trim()); 
    } 
    Echo("Changed "+intChangeCount+" blocks"); 
} 
//============================================================================// 
// RESet 
// Rename all blocks to default name. Generates a large dictionary of 
// based on block definitions and default names. 
// Checks to see if it can parse type first from detailed information block, 
// for the rest it checks the large dictionary. 
//============================================================================// 
void res() 
{ 
    int intChangeCount=0; 
    // make dict for blockdefinition 
    Dictionary<string, string> dBlockDefinition = new Dictionary<string, string>(); 
    // small ship 
    dBlockDefinition.Add("MyObjectBuilder_ButtonPanel/ButtonPanelSmall","Button Panel"); 
    dBlockDefinition.Add("MyObjectBuilder_Cockpit/SmallBlockCockpit","Cockpit"); 
    dBlockDefinition.Add("MyObjectBuilder_ShipConnector/ConnectorMedium","Connector"); 
    dBlockDefinition.Add("MyObjectBuilder_TerminalBlock/SmallControlPanel","Control Panel"); 
    dBlockDefinition.Add("MyObjectBuilder_Cockpit/DBSmallBlockFighterCockpit","Fighter Cockpit"); 
    dBlockDefinition.Add("MyObjectBuilder_SmallGatlingGun/","Gatling Gun"); 
    dBlockDefinition.Add("MyObjectBuilder_LargeGatlingTurret/SmallGatlingTurret","Gatling Turret"); 
    dBlockDefinition.Add("MyObjectBuilder_CargoContainer/SmallBlockLargeContainer","Large Cargo Container"); 
    dBlockDefinition.Add("MyObjectBuilder_CargoContainer/SmallBlockMediumContainer","Medium Cargo Container"); 
    dBlockDefinition.Add("MyObjectBuilder_MergeBlock/SmallShipMergeBlock","Merge Block"); 
    dBlockDefinition.Add("MyObjectBuilder_OreDetector/SmallBlockOreDetector","Ore Detector"); 
    dBlockDefinition.Add("MyObjectBuilder_Cockpit/PassengerSeatSmall","Passenger Seat"); 
    dBlockDefinition.Add("MyObjectBuilder_ExtendedPistonBase/SmallPistonBase","Piston"); 
    dBlockDefinition.Add("MyObjectBuilder_MyProgrammableBlock/SmallProgrammableBlock","Programmable block"); 
    dBlockDefinition.Add("MyObjectBuilder_SmallMissileLauncher/","Rocket Launcher"); 
    dBlockDefinition.Add("MyObjectBuilder_MotorStator/SmallStator","Rotor"); 
    dBlockDefinition.Add("MyObjectBuilder_CargoContainer/SmallBlockSmallContainer","Small Cargo Container"); 
    dBlockDefinition.Add("MyObjectBuilder_ReflectorLight/SmallBlockFrontLight","Spotlight"); 
    dBlockDefinition.Add("MyObjectBuilder_SoundBlock/SmallBlockSoundBlock","Sound Block"); 
    dBlockDefinition.Add("MyObjectBuilder_TimerBlock/TimerBlockSmall","Timer Block"); 
    dBlockDefinition.Add("MyObjectBuilder_Warhead/SmallWarhead","Warhead"); 
    dBlockDefinition.Add("MyObjectBuilder_MotorSuspension/SmallSuspension1x1","Wheel Suspension 1x1"); 
    dBlockDefinition.Add("MyObjectBuilder_MotorSuspension/SmallSuspension3x3","Wheel Suspension 3x3"); 
    dBlockDefinition.Add("MyObjectBuilder_MotorSuspension/SmallSuspension5x5","Wheel Suspension 5x5"); 
    // large ship 
    dBlockDefinition.Add("MyObjectBuilder_MotorAdvancedStator/LargeAdvancedStator","Advanced Rotor"); 
    dBlockDefinition.Add("MyObjectBuilder_AirtightHangarDoor/","Airtight Hangar Door"); 
    dBlockDefinition.Add("MyObjectBuilder_ButtonPanel/ButtonPanelLarge","Button Panel"); 
    dBlockDefinition.Add("MyObjectBuilder_Cockpit/LargeBlockCockpitSeat","Cockpit"); 
    dBlockDefinition.Add("MyObjectBuilder_Collector/Collector","Collector"); 
    dBlockDefinition.Add("MyObjectBuilder_ShipConnector/Connector","Connector"); 
    dBlockDefinition.Add("MyObjectBuilder_CryoChamber/LargeBlockCryoChamber","Cryo Chamber"); 
    dBlockDefinition.Add("MyObjectBuilder_Decoy/LargeDecoy","Decoy"); 
    dBlockDefinition.Add("MyObjectBuilder_Door/","Door"); 
    dBlockDefinition.Add("MyObjectBuilder_UpgradeModule/LargeEffectivenessModule","Effectiveness Module"); 
    dBlockDefinition.Add("MyObjectBuilder_Cockpit/CockpitOpen","Flight Seat"); 
    dBlockDefinition.Add("MyObjectBuilder_LargeGatlingTurret/","Gatling Turret"); 
    dBlockDefinition.Add("MyObjectBuilder_GravityGenerator/","Gravity Generator"); 
    dBlockDefinition.Add("MyObjectBuilder_ShipGrinder/LargeShipGrinder","Grinder"); 
    dBlockDefinition.Add("MyObjectBuilder_InteriorLight/SmallLight","Interior Light"); 
    dBlockDefinition.Add("MyObjectBuilder_InteriorTurret/LargeInteriorTurret","Interior Turret"); 
    dBlockDefinition.Add("MyObjectBuilder_CargoContainer/LargeBlockLargeContainer","Large Cargo Container"); 
    dBlockDefinition.Add("MyObjectBuilder_TextPanel/LargeLCDPanel","LCD Panel"); 
    dBlockDefinition.Add("MyObjectBuilder_MedicalRoom/LargeMedicalRoom","Medical Room"); 
    dBlockDefinition.Add("MyObjectBuilder_MergeBlock/LargeShipMergeBlock","Merge Block"); 
    dBlockDefinition.Add("MyObjectBuilder_LargeMissileTurret/","Missile Turret"); 
    dBlockDefinition.Add("MyObjectBuilder_OreDetector/LargeOreDetector","Ore Detector"); 
    dBlockDefinition.Add("MyObjectBuilder_Cockpit/PassengerSeatLarge","Passenger Seat"); 
    dBlockDefinition.Add("MyObjectBuilder_ExtendedPistonBase/LargePistonBase","Piston"); 
    dBlockDefinition.Add("MyObjectBuilder_UpgradeModule/LargeEnergyModule","Power Efficiency Module"); 
    dBlockDefinition.Add("MyObjectBuilder_UpgradeModule/LargeProductivityModule","Productivity Module"); 
    dBlockDefinition.Add("MyObjectBuilder_MyProgrammableBlock/LargeProgrammableBlock","Programmable block"); 
    dBlockDefinition.Add("MyObjectBuilder_SmallMissileLauncher/LargeMissileLauncher","Rocket Launcher"); 
    dBlockDefinition.Add("MyObjectBuilder_MotorStator/LargeStator","Rotor"); 
    dBlockDefinition.Add("MyObjectBuilder_AirtightSlideDoor/LargeBlockSlideDoor","Sliding Door"); 
    dBlockDefinition.Add("MyObjectBuilder_CargoContainer/LargeBlockSmallContainer","Small Cargo Container"); 
    dBlockDefinition.Add("MyObjectBuilder_SoundBlock/LargeBlockSoundBlock","Sound Block"); 
    dBlockDefinition.Add("MyObjectBuilder_SpaceBall/SpaceBallLarge","Space Ball"); 
    dBlockDefinition.Add("MyObjectBuilder_GravityGeneratorSphere/","Spherical Gravity Generator"); 
    dBlockDefinition.Add("MyObjectBuilder_ReflectorLight/LargeBlockFrontLight","Spotlight"); 
    dBlockDefinition.Add("MyObjectBuilder_TextPanel/LargeTextPanel","Text panel"); 
    dBlockDefinition.Add("MyObjectBuilder_TimerBlock/TimerBlockLarge","Timer Block"); 
    dBlockDefinition.Add("MyObjectBuilder_Warhead/LargeWarhead","Warhead"); 
    dBlockDefinition.Add("MyObjectBuilder_ShipWelder/LargeShipWelder","Welder"); 
    dBlockDefinition.Add("MyObjectBuilder_MotorSuspension/Suspension1x1","Wheel Suspension 1x1"); 
    dBlockDefinition.Add("MyObjectBuilder_MotorSuspension/Suspension3x3","Wheel Suspension 3x3"); 
    dBlockDefinition.Add("MyObjectBuilder_MotorSuspension/Suspension5x5","Wheel Suspension 5x5"); 
    //CreateBlockDefinitionDictionary(); 
    //string strKey=""; //removed so warning doesn't flag. 
    string strValue=""; 
    for (int i=0; i < lBlocks.Count; i++) 
    { 
        string[] arrDetailedInfo = lBlocks[i].DetailedInfo.Split('\n'); 
        // first line should be similar to "Type: Beacon" 
        intStartLoc = arrDetailedInfo[0].IndexOf("Type:"); 
        if (intStartLoc != -1) 
        { 
            // should always be 6 for starting place. 4 for type 1 for : 1 for space. 
            strTemp = arrDetailedInfo[0].Substring(intStartLoc+6); 
            if(boolVerbose) refSBData.AppendLine("Changing: \""+lBlocks[i].CustomName+"\"\nTo: \""+strTemp+"\""); 
            //if(!boolTest) lBlocks[i].SetCustomName(strTemp); 
            if(!boolTest) lBlocks[i].CustomName = strTemp; 
            intChangeCount++; 
        } 
        else 
        { 
            //strKey=""; //removed so warning doesn't flag. 
            strValue=""; 
            if (dBlockDefinition.ContainsKey(lBlocks[i].BlockDefinition.ToString())) 
            { 
                // get data from dict to rename block with 
                dBlockDefinition.TryGetValue(lBlocks[i].BlockDefinition.ToString(), out strValue); 
                if(boolVerbose) refSBData.AppendLine("Dict Changing: \""+lBlocks[i].CustomName+"\"\nDict To: \""+strValue+"\""); 
                //if(!boolTest) lBlocks[i].SetCustomName(strValue); 
                if(!boolTest) lBlocks[i].CustomName = strValue; 
                intChangeCount++; 
            } 
            else 
            { 
                // type not found and we don't have it in the dict. we need to add it. pew pew reminds of me poo poo 
                Echo("Can't Fix: "+lBlocks[i].CustomName); 
            } 
        } 
    } 
    Echo("Changed "+intChangeCount+" blocks"); 
} 
/* 
    dBlockDefinition.Add(" 
"," 
"); 
*/ 
//============================================================================// 
// removeLocalGridsFromList 
//============================================================================// 
void removeLocalGridsFromList() 
{ 
    // remove my grid from list. 
    Me.CubeGrid.ToString(); 
    if(boolDebug)Echo ("Blocks Count: "+lBlocks.Count); 
    // I think we are getting strange numbers because the array keeps moving 
    //for (int i=0; i <lBlocks.Count; i++) 
    // reverse the array for removal process 
    for(int i=lBlocks.Count -1; i> -1; i--) 
    { 
        if(boolDebug)Echo (i.ToString()); 
        if(Me.CubeGrid == lBlocks[i].CubeGrid) 
        { 
            if(boolDebug) Echo ("Removing " + lBlocks[i].CustomName); 
            //lBlocks.Remove(lBlocks[i]); 
            lBlocks.RemoveAt(i); 
        } 
        else 
        { 
            if(boolDebug) Echo ("Keeping " + lBlocks[i].CustomName); 
        } 
    } 
    if(boolDebug) 
    { 
        Echo ("Blocks Count: "+lBlocks.Count); 
        Echo ("Blocks remaining in list"); 
        for (int n=0; n <lBlocks.Count; n++) 
        { 
            Echo (lBlocks[n].CustomName); 
            //Echo (lBlocks[i].CubeGrid.ToString()); 
        } 
    } 
} 
//============================================================================// 
// removeRemoteGridsFromList 
//============================================================================// 
void removeRemoteGridsFromList() 
{ 
    // remove my grid from list. 
    Me.CubeGrid.ToString(); 
    if(boolDebug)Echo ("Blocks Count: "+lBlocks.Count); 
    for(int i=lBlocks.Count -1; i> -1; i--) 
    { 
        if(boolDebug)Echo (i.ToString()); 
        if(Me.CubeGrid != lBlocks[i].CubeGrid) 
        { 
            if(boolDebug) Echo ("Removing " + lBlocks[i].CustomName); 
            //lBlocks.Remove(lBlocks[i]); 
            lBlocks.RemoveAt(i); 
        } 
        else 
        { 
            if(boolDebug) Echo ("Keeping " + lBlocks[i].CustomName); 
        } 
    } 
    if(boolDebug) 
    { 
        Echo ("Blocks Count: "+lBlocks.Count); 
        Echo ("Blocks remaining in list"); 
        for (int n=0; n <lBlocks.Count; n++) 
        { 
            Echo (lBlocks[n].CustomName); 
            //Echo (lBlocks[i].CubeGrid.ToString()); 
        } 
    } 
} 
//============================================================================// 
// removeBlockTypesFromList 
//============================================================================// 
void removeBlockTypesFromList() 
{ 
    // remove my grid from list. 
    Me.CubeGrid.ToString(); 
    if(boolDebug)Echo ("Blocks Count: "+lBlocks.Count); 
    for(int i=lBlocks.Count -1; i> -1; i--) 
    { 
        if(boolDebug)Echo (i.ToString()); 
        //if(Me.CubeGrid != lBlocks[i].CubeGrid) 
        if(strBlockType != lBlocks[i].GetType().ToString()) 
        { 
            if(boolDebug) Echo ("Removing " + lBlocks[i].CustomName); 
            //lBlocks.Remove(lBlocks[i]); 
            lBlocks.RemoveAt(i); 
        } 
        else 
        { 
            if(boolDebug) Echo ("Keeping " + lBlocks[i].CustomName); 
        } 
    } 
    if(boolDebug) 
    { 
        Echo ("Blocks Count: "+lBlocks.Count); 
        Echo ("Blocks remaining in list"); 
        for (int n=0; n <lBlocks.Count; n++) 
        { 
            Echo (lBlocks[n].CustomName); 
            //Echo (lBlocks[i].CubeGrid.ToString()); 
        } 
    } 
} 
//============================================================================// 
// removeBlockTypesDefinitionsList 
//============================================================================// 
void removeBlockDefinitionsFromList() 
{ 
    // remove my grid from list. 
    Me.CubeGrid.ToString(); 
    if(boolDebug)Echo ("Blocks Count: "+lBlocks.Count); 
    // I think we are getting strange numbers because the array keeps moving 
    //for (int i=0; i <lBlocks.Count; i++) 
    // reverse the array for removal process 
    for(int i=lBlocks.Count -1; i> -1; i--) 
    { 
        if(boolDebug)Echo (i.ToString()); 
        //if(Me.CubeGrid != lBlocks[i].CubeGrid) 
        if(strBlockDefinition != lBlocks[i].BlockDefinition.ToString()) 
        { 
            if(boolDebug) Echo ("Removing " + lBlocks[i].CustomName); 
            //lBlocks.Remove(lBlocks[i]); 
            lBlocks.RemoveAt(i); 
        } 
        else 
        { 
            if(boolDebug) Echo ("Keeping " + lBlocks[i].CustomName); 
        } 
    } 
    if(boolDebug) 
    { 
        Echo ("Blocks Count: "+lBlocks.Count); 
        Echo ("Blocks remaining in list"); 
        for (int n=0; n <lBlocks.Count; n++) 
        { 
            Echo (lBlocks[n].CustomName); 
            //Echo (lBlocks[i].CubeGrid.ToString()); 
        } 
    } 
} 
//============================================================================// 
// blockNameContains change list to only contain string 
//============================================================================// 
void blockNameContains() 
{ 
    System.Text.RegularExpressions.Regex rgxQuotes = new System.Text.RegularExpressions.Regex(@"\w+|""[\w\s]*"""); 
    System.Text.RegularExpressions.MatchCollection matches; 
    matches = rgxQuotes.Matches(strCMDArgs); 
 
    bool boolMatch=false; 
 
    if(boolDebug)Echo ("Blocks Count: "+lBlocks.Count); 
    for(int i=lBlocks.Count -1; i> -1; i--) 
    { 
        if(boolDebug)Echo (i.ToString()); 
        boolMatch=false; 
        foreach (System.Text.RegularExpressions.Match match in matches) 
        { 
            if (lBlocks[i].CustomName.Contains(match.ToString().Replace("\"", ""))) 
            { 
                boolMatch=true; 
                continue; 
            } 
        } 
        if (!boolMatch) 
        { 
            if(boolDebug) Echo ("Removing " + lBlocks[i].CustomName); 
            //lBlocks.Remove(lBlocks[i]); 
            lBlocks.RemoveAt(i); 
        } 
        else 
        { 
            if(boolDebug) Echo ("Keeping " + lBlocks[i].CustomName); 
        } 
    } 
    if(boolDebug) 
    { 
        Echo ("Blocks Count: "+lBlocks.Count); 
        Echo ("Blocks remaining in list"); 
        for (int n=0; n <lBlocks.Count; n++) 
        { 
            Echo (lBlocks[n].CustomName); 
            //Echo (lBlocks[i].CubeGrid.ToString()); 
        } 
    } 
} 
//============================================================================// 
// blockNameExclude change list to exclude contain string 
//============================================================================// 
void blockNameExclude() 
{ 
    // split quoted arguments via regex 
    System.Text.RegularExpressions.Regex rgxQuotes = new System.Text.RegularExpressions.Regex(@"\w+|""[\w\s]*"""); 
    System.Text.RegularExpressions.MatchCollection matches; 
    matches = rgxQuotes.Matches(strCMDArgs); 
    //Echo (matches.Count.ToString()); 
 
    if(boolDebug)Echo ("Blocks Count: "+lBlocks.Count); 
    for(int i=lBlocks.Count -1; i> -1; i--) 
    { 
        if(boolDebug)Echo (i.ToString()); 
        // iterate through all arguments. 
        foreach (System.Text.RegularExpressions.Match match in matches) 
        { 
            //Echo(match.ToString()); 
            //if (lBlocks[i].CustomName.Contains(strBlockNameExclude)) 
            if (lBlocks[i].CustomName.Contains(match.ToString().Replace("\"", ""))) 
            { 
                if(boolDebug) Echo ("Removing " + lBlocks[i].CustomName); 
                //lBlocks.Remove(lBlocks[i]); 
                lBlocks.RemoveAt(i); 
            } 
            else 
            { 
                if(boolDebug) Echo ("Keeping " + lBlocks[i].CustomName); 
            } 
        } 
    } 
    if(boolDebug) 
    { 
        Echo ("Blocks Count: "+lBlocks.Count); 
        Echo ("Blocks remaining in list"); 
        for (int n=0; n <lBlocks.Count; n++) 
        { 
            Echo (lBlocks[n].CustomName); 
            //Echo (lBlocks[i].CubeGrid.ToString()); 
        } 
    } 
} 
