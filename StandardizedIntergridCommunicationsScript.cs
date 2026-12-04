// Standardized Intergrid Communications script v7 
// by Velenka 
// updated 7/11/2017 
 
//to change who can receive messages, change target to one of the following 
//use MyTransmitTarget.Owner 
//use MyTransmitTarget.Ally 
//use MyTransmitTarget.Neutral 
//use MyTransmitTarget.Enemy 
//use MyTransmitTarget.Default for Owned or Allied 
//use MyTransmitTarget.Everyone for everyone 
 
MyTransmitTarget target=MyTransmitTarget.Default; 
string myID="-"; // Changing myID here is the most robust way to store the ID 
string debugName="adfsdsbf"; // or leave it if you don't want to see debug messages. 
 
 
 
// useful tool for making a new cipher 
//http://textmechanic.com/text-tools/randomization-tools/string-randomizer/ 
// if you do use it, be sure to remove the backslash before '"' and '\' before using it.  
// After randomizing the chars, add \\ to somewhere random in 'cipher'. Replace the backslash before '"' 
string chars="`1234567890-=~!@#$%^&*()_+qwertyuiopQWERTYUIOP[]{}|asdfghjklASDFGHJKL;':zxcvbnmZXCVBNM,./<>? \"\\"; 
string cipher="p7.}w0;-/PmnXGE3@? iz=>Jdl&6oOTjY$r)#bxy~N|^UQD!C9Bv(t1uVS'Kcg{FLM%R\":s2[f8_a5`A<q4Wh]keZ+,H\\*I"; 
Dictionary<char,char> forwardMatrix=new Dictionary<char,char>(); 
Dictionary<char,char> reverseMatrix=new Dictionary<char,char>(); 
 
// More Info: 
/* 
Use this script as a platform for all intergrid communication, instead of having a unique pb, antenna and script for every application. 
 
        <-----------------------Grid 1------------------>                            <------------------Grid 2---------------------->                  
Your PB or timer (Master/TX) -> SIGC PB (TX) -> Antenna TX  |  Antenna RX -> SIGC PB (RX) -> Your PB or timer (Slave/RX)  
  
 
Setup: 
On both grids, build a PB and a timer block right next to it. Attach each PB to an antenna. Set each timer block to trigger now its PB. 
Paste/workshop the code into the PBs. 
You must give each PB an ID before it will work. You can do this one of three ways: 
1. Rename the PB as "PB [<insert ID here>]" (no arrows, but leave the square brackets) 
2. Run the PB with its ID as an argument 
3. Edit the code at the top. Change myID. 
 
A suitable id comes in the form of a series of alphanumeric strings of any length separated by dashes "-" 
asdf-1234 is valid 
aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa is valid 
a is valid 
1-1-1-1-1-1-1 is valid 
!!SecretID73!! is not valid. No special characters or symbols. Use only a-z, A-Z, 0-9. There can be any number of alphanumeric string groups in the ID. 
Using multiple groups of alphanumeric strings can be helpful in certain situations, an example of which is below. 
Sending a message with a full or partial ID match will cause the grid's PB to attempt to run. Partial here means an entire alphanumeric group between dashes, instead of the full ID, containing multiple groups. An ID of "SHIP2" will not cause "SHIP24" to activate. 
 
Format:  
the group logical statement +"_#!4!#_"+the list of PB names followed by "_#!4!#_" then its argument 
eg "ID1234_#!4!#_PB1_#!4!#_arg1_#!4!#_PB2_#!4!#_arg2_#!4!#_PB3_#!4!#_arg3" 
 
How to use: 
I will demonstrate usage with an example 
Fleet Logistics consisting of one mothership and several drones. 
The mothership has a PB called Drone Control PB which will issue commands to SIGC. 
The drones have PBs called Navigation PB and Weapons PB which will receive commands via SIGC. 
Mothership ID is master-123456789 
Drone IDs are: 
fleet1-fighter-ID1 
fleet1-fighter-ID2 
fleet1-fighter-ID3 
fleet1-corvette-ID1 
fleet1-corvette-ID2 
fleet1-corvette-ID3 
fleet1-frigate-ID1 
fleet1-frigate-ID2 
fleet1-frigate-ID3 
 
You can send messages to the entire fleet: 
SIGC_PB.TryRun("fleet1_#!4!#_Navigation PB_#!4!#_stop"); 
 
You can send messages to a squadron: 
SIGC_PB.TryRun("fleet1-fighter_#!4!#_Navigation PB_#!4!#_stop"); 
 
You can send messages to a single ship: 
SIGC_PB.TryRun("fleet1-fighter-ID1_#!4!#_Navigation PB_#!4!#_stop"); 
 
Messages can contain multiple commands for multiple PBs on the other grid: 
SIGC_PB.TryRun("fleet1-fighter-ID1_#!4!#_Navigation PB_#!4!#_stop_#!4!#_Weapons PB_#!4!#_target_coords 12,34,56"); 
 
Communication is bi-directional. Drones can send messages back: 
SIGC_PB.TryRun("master-123456789_#!4!#_Drone Control PB_#!4!#_in position,ready to fire"); 
 
You could cross categorize our fleet here: 
Suppose fighter 3, corvette 3, and frigate 3 were elite versions that you wish to send elsewhere. 
Append a group to their IDs: 
fleet1-fighter-ID3-elite1 
fleet1-corvette-ID3-elite1 
fleet1-frigate-ID3-elite1 
Then send the message: 
SIGC_PB.TryRun("elite1_#!4!#_Navigation PB_#!4!#_go to 12,34,56"); 
 
If you have multiple fleets ("fleet1", "fleet2",etc...) and want to send only fleet1's elite1 squadron, you can combine groups if they do not appear together in the full ID string: 
SIGC_PB.TryRun("fleet1&&elite1_#!4!#_Navigation PB_#!4!#_go to 12,34,56"); 
The comma separates group strings. Only ships with both "fleet1" and "elite1" strings will react 
 
Suppose that you wish to send the rest of the fleet to another location without the elite1 squadron: 
SIGC_PB.TryRun("fleet1&&!elite1_#!4!#_Navigation PB_#!4!#_go to 65,43,21"); 
the exclamation point causes the message to be run by all grids which have a fleet1 group AND do NOT have an "elite1" group 
 
You can combine programming logic elements (!,&&,||,parentheses) to maintain a high degree of control over multiple grids simultaneously.  
 
Notes: 
Broadcast security can be changed at the top of the script. 
To see debug messages on an LCD screen, place one down and ensure that its name is the same as in the top of the script. 
It is HIGHLY recommended that you place a radio antenna on every grid, even if its broadcast range is 1m. A radio antenna connected to a grid which is connected to another grid by laser antennas will still pick up broadcasts like this. 
 
UPDATE: 
v8 is here. 
It corrects a few bugs and makes communcation more robust. XMIT prefix is no longer needed. 
 
v7 is here. 
It adds three new features: ability to encrypt and decrypt messages, ability to trigger, start, or turn on and off timers, and the ability to relay through a laser antenna only subnetwork. I have also reworked the target string logic system so that programming style logic can be used. Reformat your target strings using parentheses, OR (||), AND (&&), and NOT (!). 
ie instead of SIGC_PB.TryRun("fleet1,elite1_#!4!#_Navigation PB_#!4!#_go to 12,34,56"); 
use SIGC_PB.TryRun("fleet1&&elite1_#!4!#_Navigation PB_#!4!#_go to 12,34,56"); 
or SIGC_PB.TryRun("fleet1&&!elite1_#!4!#_Navigation PB_#!4!#_go to 12,34,56"); 
or SIGC_PB.TryRun("fleet1&&(frigate||fighter)_#!4!#_Navigation PB_#!4!#_go to 12,34,56"); 
 
To use the encryption: I have included a simple substitution cipher code in the functions Encryption and Decryption. If you want something more, or to change the cipher, just edit these. Be sure that you know what you are doing, though. 
 
To utilize timers, simply use the timer block name and use one of the following as an argument (start,trigger,on,off). To run from a timer, create your message string as normal then have the timer run the SIGC PB with the message string as an argument. 
 
Previously, only messages relayed through an antenna network could be delivered. Now, the script is fully functional, allowing a network of any configuration to be able to receive messages. 
*/ 
 
 
 
 
//do not edit below 
 
bool useDebugLCD=false; 
 
IMyTerminalBlock timer; 
IMyTextPanel lcd; 
long ticks=0; 
IMyGridTerminalSystem gts; 
bool ready=false; 
bool trigT=false; 
DateTime start=new DateTime(); 
bool useTSDBG=false; 
 
Program() 
{ 
     
    gts=GridTerminalSystem; 
    lcd=gts.GetBlockWithName(debugName)as IMyTextPanel; 
    if(lcd!=null) 
    { 
        useDebugLCD=true; 
        lcd.WritePublicText("",false); 
        lcd.ShowPublicTextOnScreen(); 
    } 
    if(!InitSys()) 
        return; 
     
    reverseMatrix.Clear(); 
    forwardMatrix.Clear(); 
     
    for(int i=0;i<chars.Length;i++) 
    { 
        forwardMatrix.Add(chars[i],cipher[i]); 
    } 
    for(int i=0;i<chars.Length;i++) 
    { 
        reverseMatrix.Add(cipher[i],chars[i]); 
    } 
     
    var lasers=new List<IMyLaserAntenna>(); 
    gts.GetBlocksOfType(lasers,a=>a.CubeGrid==Me.CubeGrid); 
    var radios=new List<IMyRadioAntenna>(); 
    gts.GetBlocksOfType(radios,a=>a.CubeGrid==Me.CubeGrid); 
    string app=""; 
    if(CheckRadios(radios)) 
        app="R"; 
    for(int i=0;i<lasers.Count;i++) 
    { 
        lasers[i].CustomName=("LA "+(i+1)+" ["+myID+"]"+app); 
    } 
     
    ready=true; 
    Print("Ready for use"); 
     
} 
 
bool InitSys() 
{ 
    if(!VerifyID(myID)) 
    { 
        if(!GetID()) 
        { 
            Print("Cannot start until I have a valid ID"); 
            Me.CustomName="SIGC PB"; 
            return false; 
        } 
        else 
            Print("Got ID from name"); 
    } 
     
    Me.CustomName="SIGC PB ["+myID+"]"; 
     
    timer=gts.GetBlockWithName("Timer Block ["+myID+"]"); 
    if(timer==null) 
    { 
        double d=Double.MaxValue; 
        var timers=new List<IMyTerminalBlock>(); 
        gts.GetBlocksOfType<IMyTimerBlock>(timers,a=> 
        { 
            var dist=Vector3D.Distance(a.GetPosition(),Me.GetPosition()); 
            if(dist<d) 
            { 
                d=dist; 
                return true; 
            } 
            return false; 
             
        }); 
        if(timers.Count==0) 
        { 
            Print("No timers exist. Set up a new timer next to this PB."); 
            return false; 
        } 
        timer=timers[timers.Count-1]; 
        timer.CustomName=("Timer Block ["+myID+"]"); 
        Print("Check that timer is set to trigger SIGC PB"); 
    } 
         
     
    var lasers=new List<IMyLaserAntenna>(); 
    gts.GetBlocksOfType(lasers,a=>a.CubeGrid==Me.CubeGrid); 
     
    // storage stores message queue for RA and for each LA to transmit and a list of recent message IDs 
    // stored like so: 
    // RA messages, then LA names and messages, then message ids separated by _#!1!#_ 
    // RA messages are separated by _#!2!#_ 
    // LA names and its messages are separated by _#!2!#_ 
    // message ids are separated by _#!2!#_ 
    // LA messages are further separated by _#!3!#_ 
    // message info is separated by _#!4!#_ 
    // example: 
    // msg1_#!2!#_msg2_#!2!#_msg3   _#!1!#_   LA name 1 _#!2!#_msg1_#!3!#_msg2_#!3!#_msg3 _#!2!#_ LA name 2_#!2!#_msg1_#!3!#_msg2_#!3!#_msg3   _#!1!#_   msgid1_#!2!#_msgid2_#!2!#_msgid3 
     
    var laserMsgs=new List<string>(); 
    var lists=new List<string>(Storage.Split(new string[]{"_#!1!#_"},System.StringSplitOptions.None)); 
 
    if(lists.Count>2) 
        laserMsgs=new List<string>(lists[1].Split(new string[]{"_#!2!#_"},System.StringSplitOptions.None)); 
 
     
    if(Storage==""||lists.Count!=3||laserMsgs.Count%2==1) 
    { 
        var laserQs=new Dictionary<string,List<string>>(); 
        foreach(var l in lasers) 
            laserQs.Add(l.CustomName,new List<string>()); 
        SaveQueues(lasers,new List<string>(),laserQs,new List<string>()); 
    } 
    return true; 
} 
 
void Main(string argument) 
{ 
    if(ticks==0) 
        start=DateTime.Now; 
     
    if(useTSDBG) Print("SRT: "+(double)(DateTime.Now.Ticks-start.Ticks)/10000.0); 
     
    trigT=false; 
    gts=GridTerminalSystem; 
     
    if(VerifyID(argument)) 
    { 
        Print("New ID accepted: "+argument); 
        myID=argument; 
        Storage=""; 
        InitSys(); 
        return; 
    } 
     
    if(!ready) 
        return; 
     
    var lasers=new List<IMyLaserAntenna>(); 
    gts.GetBlocksOfType(lasers,a=>a.CubeGrid==Me.CubeGrid); 
    var radios=new List<IMyRadioAntenna>(); 
    gts.GetBlocksOfType(radios,a=>a.CubeGrid==Me.CubeGrid); 
    string app=""; 
    if(CheckRadios(radios)) 
        app="R"; 
    for(int i=0;i<lasers.Count;i++) 
    { 
        lasers[i].CustomName=("LA "+(i+1)+" ["+myID+"]"+app); 
    } 
     
     
    Print("Tick: "+ticks); 
     
    if(argument!="") 
    { 
        Print("Argument:"); 
        Print(argument); 
    } 
     
    var iQ=Me.CustomData; 
    if(iQ!="") 
    { 
        var iQList=new List<string>(iQ.Split(new string[]{"\n"},System.StringSplitOptions.RemoveEmptyEntries)); 
        Print("Adding stored messages to transmit queue"); 
        var ts=DateTime.Now.Ticks; 
        int i=0; 
        foreach(var arg in iQList) 
        { 
            RELAY(arg,(ts+i)+","+myID,myID,""); 
            i++; 
        } 
        Me.CustomData=""; 
    } 
     
    if(useTSDBG) Print("RECV: "+(double)(DateTime.Now.Ticks-start.Ticks)/10000.0); 
     
    if(argument.StartsWith("RECV")) 
    { 
        Print("Receiving"); 
        RECV(argument); 
    } 
    else if(argument!="") 
    { 
        Print("Adding message to queue"); 
        RELAY(argument,DateTime.Now.Ticks.ToString()+","+myID,myID,""); 
    } 
     
    if(useTSDBG) Print("XMIT: "+(double)(DateTime.Now.Ticks-start.Ticks)/10000.0); 
    Print("Relieving message queue"); 
    XMIT(); 
     
     
    Print("Done"); 
     
    //if(ticks%30==0 && useDebugLCD) 
        //lcd.WritePublicText("",false); 
     
    //Print("T elapsed: "+(DateTime.Now-start).Seconds+"."+(DateTime.Now-start).Milliseconds); 
     
    if(trigT) 
    { 
        Print("If this message does not update, check Timer Block setup."); 
        timer.ApplyAction("TriggerNow"); 
    } 
     
    if(useTSDBG) Print("END: "+(double)(DateTime.Now.Ticks-start.Ticks)/10000.0); 
     
    ticks++; 
    Print("\n\n"); 
} 
 
bool VerifyID(string s) 
{ 
     
    if(s.StartsWith("!")) 
    { 
        var sb=new StringBuilder(s); 
        sb.Remove(0,1); 
        s=sb.ToString(); 
    } 
    var r=new System.Text.RegularExpressions.Regex("^([a-zA-Z0-9_]+-)*[a-zA-Z0-9_]+$"); 
    return r.IsMatch(s); 
} 
 
void RECV(string argument) 
{ 
    argument=Decryption(argument); 
         
    Print("Decrypted Argument:"); 
    Print(argument); 
     
    var pbs=new List<string>(); 
    var args=new List<string>(); 
     
     
    var msgLines=new List<string>(argument.Split(new string[]{"_#!4!#_"},System.StringSplitOptions.None)); 
    msgLines.RemoveAt(0);//remove RECV 
     
    string type=msgLines[0]; 
    msgLines.RemoveAt(0);//remove R or L 
     
    string msgID=msgLines[0]; 
    msgLines.RemoveAt(0);// remove msgID 
     
    string sender=msgLines[0]; 
    msgLines.RemoveAt(0);//remove immediate sender 
     
    string target=msgLines[0]; 
    argument=String.Join("_#!4!#_",msgLines); 
    //all that's left is the target and list of PBS and commands 
     
    var lasers=new List<IMyLaserAntenna>(); 
    gts.GetBlocksOfType(lasers,a=>a.CubeGrid==Me.CubeGrid); 
    var radioMsgQ=new List<string>(); 
    var laserMsgQs=new Dictionary<string,List<string>>(); 
    var msgIDs=new List<string>(); 
     
    GetQueues(lasers,ref radioMsgQ,ref laserMsgQs,ref msgIDs); 
     
    foreach(var mID in msgIDs) 
    { 
        if(msgID==mID) 
        { 
            Print("Repeat message, exiting."); 
            return; 
        } 
    } 
    msgIDs.Add(msgID); 
    while(msgIDs.Count>600) 
        msgIDs.RemoveAt(0); 
     
    SaveQueues(lasers, radioMsgQ, laserMsgQs, msgIDs); 
     
    if(!isForMe(target)) 
    { 
        Print("Message not for me"); 
    } 
    else 
    { 
        Print("Message is for me"); 
        if(ParseCommands(argument,ref pbs,ref args)) 
        { 
            for(int i=0;i<pbs.Count;i++) 
            { 
                var pb=gts.GetBlockWithName(pbs[i]); 
                string a=args[i]; 
                if(pb!=null) 
                { 
                    if(pb is IMyProgrammableBlock) 
                    { 
                        Print(pb.CustomName+" to run argument ["+a+"]"); 
                        (pb as IMyProgrammableBlock).TryRun(a); 
                    } 
                    else if(pb is IMyTimerBlock) 
                    { 
                        Print(pb.CustomName+" to do ["+args[i]+"]"); 
                        List<string> actions=new List<string>(){"TriggerNow","Start","OnOff_On","OnOff_Off"}; 
                        bool success=false; 
                        for(int j=0;j<actions.Count;j++) 
                        { 
                             
                            if(j==2||j==3) 
                                a=a+"$"; 
                            if(System.Text.RegularExpressions.Regex.IsMatch(actions[j],a,System.Text.RegularExpressions.RegexOptions.IgnoreCase)) 
                            { 
                                pb.ApplyAction(actions[j]); 
                                success=true; 
                                break; 
                            } 
                        } 
                        if(!success) 
                        { 
                            Print("Incorrect timer action "+a); 
                            Print("Use [trigger],[start],[on],or [off] without brackets"); 
                        } 
                         
                    } 
                    else 
                        Print(pb.CustomName+" not a timer or programmable block"); 
                } 
                else 
                    Print("No block with name "+pbs[i]+" exists."); 
            } 
        } 
        else 
        { 
            Print("Failed to parse message"); 
            return; 
        } 
    } 
     
    RELAY(argument,msgID,sender,type); 
         
} 
 
void XMIT() 
{ 
    var radios=new List<IMyRadioAntenna>(); 
    gts.GetBlocksOfType(radios,a=>a.CubeGrid==Me.CubeGrid); 
         
    var lasers=new List<IMyLaserAntenna>(); 
    gts.GetBlocksOfType(lasers,a=>a.CubeGrid==Me.CubeGrid); 
     
    var radioMsgQ=new List<string>(); 
    var laserMsgQs=new Dictionary<string,List<string>>(); 
    var msgIDs=new List<string>(); 
     
    GetQueues(lasers,ref radioMsgQ,ref laserMsgQs,ref msgIDs); 
     
     
    bool brokenrall=true; 
    bool radioSuccess=false; 
     
    if(useTSDBG) Print("RAD: "+(double)(DateTime.Now.Ticks-start.Ticks)/10000.0); 
    Print("\nRadio comms:"); 
    if(radioMsgQ.Count>0) 
    { 
        if(radios.Count>0) 
        { 
            string encMsgR="_#!4!#_R_#!4!#_"+radioMsgQ[0]; 
            encMsgR="RECV"+Encryption(encMsgR); 
             
            foreach(var r in radios) 
            { 
                if((r as IMyRadioAntenna).TransmitMessage(encMsgR,target)) 
                { 
                    Print("Message:"); 
                    Print(radioMsgQ[0]); 
                    Print(r.CustomName+" has successful send"); 
                    radioMsgQ.RemoveAt(0); 
                    brokenrall=false; 
                    radioSuccess=true; 
                    break; 
                } 
                else if(!r.GetValueBool("OnOff")||!r.IsFunctional||!r.IsBroadcasting) 
                { 
                    Print(r.CustomName+" is broken"); 
                    radioMsgQ.RemoveAt(0); 
                } 
                else 
                { 
                    Print(r.CustomName+" failed to send"); 
                    brokenrall=false; 
                } 
            } 
             
            if(!radioSuccess&&brokenrall) 
                Print("Radio antennas are all broken"); 
            //else 
                //Print("Radio: Successful send"); 
        } 
        else 
        { 
            Print("There are no radio antennas to use"); 
            radioMsgQ.Clear(); 
        } 
     
    } 
    else 
        Print("Radio comms has empty queue"); 
     
    if(useTSDBG) Print("LAS: "+(double)(DateTime.Now.Ticks-start.Ticks)/10000.0); 
    Print("\nLaser comms:"); 
    bool brokenlall=true; 
     
    if(lasers.Count>0) 
    { 
        foreach(var l in lasers) 
        { 
            if(laserMsgQs[l.CustomName].Count>0) 
            { 
                string receivedID=laserMsgQs[l.CustomName][0].Split(new string[]{"_#!4!#_"},System.StringSplitOptions.None)[1]; 
                var status=(l as IMyLaserAntenna).Status.ToString(); 
                 
                string encMsgL="_#!4!#_L_#!4!#_"+laserMsgQs[l.CustomName][0]; 
                encMsgL="RECV"+Encryption(encMsgL); 
                 
                if((l as IMyLaserAntenna).TransmitMessage(encMsgL)) 
                { 
                    Print("Message:"); 
                    Print(laserMsgQs[l.CustomName][0]); 
                    Print(l.CustomName+" has successful send"); 
                    laserMsgQs[l.CustomName].RemoveAt(0); 
                    brokenlall=false; 
                } 
                else if(!l.GetValueBool("OnOff")||status!="Connected"||!l.IsFunctional) 
                { 
                    Print(l.CustomName+" is broken"); 
                    laserMsgQs[l.CustomName].RemoveAt(0); 
                } 
                else 
                { 
                    Print(l.CustomName +" failed to send, remaining in queue"); 
                    brokenlall=false; 
                } 
            } 
            else 
                Print(l.CustomName+" has empty queue"); 
        } 
         
    } 
    else 
    { 
        Print("There are no laser antennas to use"); 
        laserMsgQs.Clear(); 
    } 
    SaveQueues(lasers,radioMsgQ,laserMsgQs,msgIDs); 
    Print(""); 
     
    if(useTSDBG) Print("EBC: "+(double)(DateTime.Now.Ticks-start.Ticks)/10000.0); 
    if(brokenrall&&brokenlall) 
    { 
        Print("All antennas are either off, damaged, or not connected"); 
    } 
     
    int lQ=0; 
    int rQ=radioMsgQ.Count; 
    foreach(var q in laserMsgQs) 
    { 
        if(q.Value.Count>lQ) 
        { 
            lQ=q.Value.Count; 
        } 
    } 
         
    Print("RQ: "+rQ+"     LQ: "+lQ); 
    if(radioMsgQ.Count>0||lQ>0) 
    { 
        trigT=true; 
    } 
    else 
    { 
        Print("Queue is empty, ending transmission"); 
    } 
    Print(""); 
} 
 
void RELAY(string message, string messageID,string sender, string type) 
{ 
    var lasers=new List<IMyLaserAntenna>(); 
    gts.GetBlocksOfType(lasers,a=>a.CubeGrid==Me.CubeGrid); 
    var radios=new List<IMyRadioAntenna>(); 
    gts.GetBlocksOfType(radios,a=>a.CubeGrid==Me.CubeGrid); 
     
    var radioMsgQ=new List<string>(); 
    var laserMsgQs=new Dictionary<string,List<string>>(); 
    var msgIDs=new List<string>(); 
     
    GetQueues(lasers,ref radioMsgQ,ref laserMsgQs,ref msgIDs); 
    string msgIDL=messageID+",L"; 
    string msgIDR=messageID+",R"; 
     
     
    if(type==""&&CheckRadios(radios)) 
    { 
        radioMsgQ.Add(msgIDR+"_#!4!#_"+myID+"_#!4!#_"+message); 
    } 
    else if(CheckRadios(radios)&&type=="L"&&messageID.EndsWith("L")) 
    { 
        radioMsgQ.Add(messageID+"_#!4!#_"+myID+"_#!4!#_"+message); 
    } 
    if(lasers.Count>0) 
    { 
        foreach(var l in lasers) 
        { 
            if(!l.GetValueBool("OnOff")||l.Status.ToString()!="Connected"||!l.IsFunctional) 
                continue; 
            if(l.DetailedInfo.EndsWith("["+sender+"]")||l.DetailedInfo.EndsWith("["+sender+"]R")) 
                continue; 
            if(CheckRadios(radios)&&l.DetailedInfo.EndsWith("R")) 
                continue; 
            if(type=="") 
            { 
                laserMsgQs[l.CustomName].Add(msgIDL+"_#!4!#_"+myID+"_#!4!#_"+message); 
                continue; 
            } 
            if(l.DetailedInfo.EndsWith("R")&&messageID.EndsWith("R")) 
                continue; 
            if(type=="R"&&l.DetailedInfo.EndsWith("R")) 
                continue; 
             
            laserMsgQs[l.CustomName].Add(messageID+"_#!4!#_"+myID+"_#!4!#_"+message); 
        } 
    } 
    msgIDs.Add(messageID); 
    while(msgIDs.Count>600) 
        msgIDs.RemoveAt(0); 
     
    SaveQueues(lasers,radioMsgQ,laserMsgQs,msgIDs); 
     
} 
 
bool ParseCommands(string list,ref List<string> a,ref List<string> b) 
{ 
    var arglist=new List<string>(list.Split(new string[]{"_#!4!#_"},System.StringSplitOptions.None)); 
    if(arglist.Count<3) 
    { 
        Print("Did not get enough arguments in message."); 
        return false; 
    } 
     
     
     
    if(arglist.Count%2==0) 
    { 
        Print("Did not get equal number of PB names as number of arguments"); 
        return false; 
    } 
     
    for(int i=1;i<arglist.Count;i+=2) 
    { 
        a.Add(arglist[i]); 
        b.Add(arglist[i+1]); 
    } 
     
    return true; 
} 
 
void Print<T>(T msg) 
{ 
    if(useDebugLCD) 
        lcd.WritePublicText(msg.ToString()+"\n",true); 
    Echo(msg.ToString()); 
} 
 
bool isForMe(string s) 
{ 
    s=s.Replace(" ",""); 
    int open=(s.Split('(').Length); 
    int close=(s.Split(')').Length); 
    if(open!=close) 
    { 
        Print("Improperly formatted target string"); 
        Print("Check parentheses"); 
        return false; 
    } 
     
     
    if(s.StartsWith("&&")||s.StartsWith("||")||s.EndsWith("&&")||s.EndsWith("||")) 
    { 
        Print("Improperly formatted target string"); 
        Print("Check first and last operators"); 
        return false; 
    } 
     
     
    var or=System.Text.RegularExpressions.Regex.Escape("|"); 
    var op=System.Text.RegularExpressions.Regex.Escape("("); 
    var cp=System.Text.RegularExpressions.Regex.Escape(")"); 
     
    var r1=new System.Text.RegularExpressions.Regex(op+"&&"); 
    var r2=new System.Text.RegularExpressions.Regex(op+or+or); 
    var r3=new System.Text.RegularExpressions.Regex("&&"+cp); 
    var r4=new System.Text.RegularExpressions.Regex(or+or+cp); 
    var r5=new System.Text.RegularExpressions.Regex(op+cp); 
    var r6=new System.Text.RegularExpressions.Regex(cp+op); 
    var r7=new System.Text.RegularExpressions.Regex(cp+"[a-zA-Z0-9-!]+"); 
    var r8=new System.Text.RegularExpressions.Regex("[a-zA-Z0-9-!]+"+op); 
    var r9=new System.Text.RegularExpressions.Regex("["+or+"|&]{4,}"); 
     
    if(r1.IsMatch(s)||r2.IsMatch(s)||r3.IsMatch(s)||r4.IsMatch(s)||r5.IsMatch(s)||r6.IsMatch(s)||r7.IsMatch(s)||r8.IsMatch(s)||r9.IsMatch(s)) 
    { 
        Print("Improperly formatted target string"); 
        Print("Check parentheses or OR or AND operators next to each other"); 
        Print("Check tags next to parentheses illegally"); 
        return false; 
    } 
     
    if(!myReplace(ref s)) 
    { 
        Print("Improperly formatted target string"); 
        return false; 
    } 
     
    while(s!="True"&&s!="False") 
    { 
        var ra=new System.Text.RegularExpressions.Regex("(True|False)(&&|"+or+or+")(True|False)"); 
        var match=ra.Match(s); 
        while(match.Success) 
        { 
            bool br=true; 
            var ma=match.Captures[0].ToString(); 
            bool b1=false; 
            bool b2=false; 
            if(ma.StartsWith("True")) 
                b1=true; 
            if(ma.EndsWith("True")) 
                b2=true; 
             
            if(ma.Contains("&&")) 
                br=b1&&b2; 
            else 
                br=b1||b2; 
            var sList=new List<string>(s.Split(new string[]{ma},2,System.StringSplitOptions.None)); 
            s=String.Join(br.ToString(),sList); 
            match=ra.Match(s); 
        } 
        s=s.Replace("(True)","True"); 
        s=s.Replace("(False)","False"); 
    } 
     
    bool val=true; 
    Boolean.TryParse(s,out val); 
    return val; 
     
} 
 
bool idContains(string g) 
{ 
    var r1=new System.Text.RegularExpressions.Regex("^"+g+"$"); 
    var r2=new System.Text.RegularExpressions.Regex("-"+g+"-"); 
    var r3=new System.Text.RegularExpressions.Regex("^"+g+"-"); 
    var r4=new System.Text.RegularExpressions.Regex("-"+g+"$"); 
     
    return r1.IsMatch(myID)||r2.IsMatch(myID)||r3.IsMatch(myID)||r4.IsMatch(myID); 
} 
 
string Encryption(string s) 
{ 
    string newS=""; 
     
    for(int i=0;i<s.Length;i++) 
        newS=newS+forwardMatrix[s[i]]; 
         
    return newS; 
} 
 
string Decryption(string s) 
{ 
    string newS=""; 
     
    for(int i=0;i<s.Length;i++) 
        newS=newS+reverseMatrix[s[i]]; 
         
    return newS; 
} 
 
void GetQueues(List<IMyLaserAntenna> lasers,ref List<string> msgs,ref Dictionary<string,List<string>> laserMsgs,ref List<string>msgIds) 
{ 
    msgs=new List<string>(Storage.Split(new string[]{"_#!1!#_"},System.StringSplitOptions.None)[0].Split(new string[]{"_#!2!#_"},System.StringSplitOptions.RemoveEmptyEntries)); 
    msgIds=new List<string>(Storage.Split(new string[]{"_#!1!#_"},System.StringSplitOptions.None)[2].Split(new string[]{"_#!2!#_"},System.StringSplitOptions.RemoveEmptyEntries)); 
     
    laserMsgs=new Dictionary<string,List<string>>(); 
         
    var list=new List<string>(Storage.Split(new string[]{"_#!1!#_"},System.StringSplitOptions.None)[1].Split(new string[]{"_#!2!#_"},System.StringSplitOptions.None)); 
    foreach(var l in lasers) 
    { 
        var name=l.CustomName; 
        bool found=false; 
        for(int i=0;i<list.Count;i++) 
        { 
            if(list[i]==name) 
            { 
                laserMsgs.Add(name,new List<string>(list[i+1].Split(new string[]{"_#!3!#_"},System.StringSplitOptions.RemoveEmptyEntries))); 
                list.RemoveAt(i); 
                list.RemoveAt(i); 
                found=true; 
                break; 
            } 
             
        } 
        if(!found) 
        { 
            laserMsgs.Add(name,new List<string>()); 
        } 
         
    } 
} 
 
void SaveQueues(List<IMyLaserAntenna> lasers,List<string> msgs,Dictionary<string,List<string>> laserMsgs,List<string>msgIds) 
{ 
    if(lasers.Count==0) 
        Storage=String.Join("_#!2!#_",msgs)+"_#!1!#_"; 
    else 
    { 
        Storage=String.Join("_#!2!#_",msgs)+"_#!1!#_"+lasers[0].CustomName+"_#!2!#_"+String.Join("_#!3!#_",laserMsgs[lasers[0].CustomName]); 
        for(int i=1;i<lasers.Count;i++) 
        { 
            Storage=Storage+"_#!2!#_"+lasers[i].CustomName+"_#!2!#_"+String.Join("_#!3!#_",laserMsgs[lasers[i].CustomName]); 
        } 
    } 
    Storage=Storage+"_#!1!#_"+String.Join("_#!2!#_",msgIds); 
} 
 
bool GetID() 
{ 
    if(!Me.CustomName.Contains("[")) 
        return false; 
    var ID=Me.CustomName.Split('[')[1].Split(']')[0]; 
    if(!VerifyID(ID)) 
        return false; 
    myID=ID; 
    return true; 
} 
 
bool myReplace( ref string s) 
{ 
    var everything=new List<List<List<List<string>>>>(); 
    var listop=new List<string>(s.Split(new string[]{"("},System.StringSplitOptions.None)); 
    for(int i=0;i<listop.Count;i++) 
    { 
        everything.Add(new List<List<List<string>>>()); 
        var stringop=listop[i]; 
        var listcp=new List<string>(stringop.Split(new string[]{")"},System.StringSplitOptions.None)); 
        for(int j=0;j<listcp.Count;j++) 
        { 
            everything[i].Add(new List<List<string>>()); 
            var stringand=listcp[j]; 
            var listand=new List<string>(stringand.Split(new string[]{"&&"},System.StringSplitOptions.None)); 
            for(int k=0;k<listand.Count;k++) 
            { 
                everything[i][j].Add(new List<string>()); 
                var stringor=listand[k]; 
                var listor=new List<string>(stringor.Split(new string[]{"||"},System.StringSplitOptions.None)); 
                for(int l=0;l<listor.Count;l++) 
                { 
                    if(listor[l]=="") 
                        continue; 
					 
                    if(VerifyID(listor[l])) 
                    { 
                        bool a=idContains(listor[l]); 
                        if(listor[l].StartsWith("!")) 
                            a=!a; 
                        listor[l]=a.ToString(); 
                        everything[i][j][k].Add(listor[l]); 
                    } 
                    else 
                    { 
                        Print("Check group tag "+listor[l]+" for validity"); 
                        return false; 
                    } 
                } 
            } 
        } 
    } 
     
    var newlista=new List<List<List<string>>>(); 
    for(int i=0;i<everything.Count;i++) 
    { 
        var newlistaa=new List<List<string>>(); 
        for(int j=0;j<everything[i].Count;j++) 
        { 
            var newlistaaa=new List<string>(); 
            for(int k=0;k<everything[i][j].Count;k++) 
            { 
                newlistaaa.Add(String.Join("||",everything[i][j][k])); 
            } 
            newlistaa.Add(newlistaaa); 
        } 
        newlista.Add(newlistaa); 
    } 
    var newlistb=new List<List<string>>(); 
    for(int i=0;i<newlista.Count;i++) 
    { 
        var newlistbb=new List<string>(); 
        for(int j=0;j<newlista[i].Count;j++) 
        { 
            newlistbb.Add(String.Join("&&",newlista[i][j])); 
        } 
        newlistb.Add(newlistbb); 
    } 
    var newlistc=new List<string>(); 
    for(int i=0;i<newlistb.Count;i++) 
    { 
        newlistc.Add(String.Join(")",newlistb[i])); 
    } 
    s=String.Join("(",newlistc); 
     
    return true; 
} 
 
bool CheckRadios(List<IMyRadioAntenna> radios) 
{ 
    foreach(var r in radios) 
    { 
        if(!(!r.GetValueBool("OnOff")||!r.IsFunctional||!r.IsBroadcasting)) 
            return true; 
    } 
    return false; 
} 
