// Automatic mining drone (using autopilot)                     
// BY DerLaCroix && KaTsuIChi                      
// Version 1.4 (20.12.2016)                        
                        
// This code enables a mining drone to work (mostly) autonomous.                      
//                        
// After turning on, it will attempt to reverse into the home position and dock.                       
// Once there, it will remember its orientation for the future - so make sure it's in a good position when first                      
// turned on, and not in a weird angle.            
// (When using ejectors to unload, it will simply remember the current position and orientation as home.)                
// It will fly to given #TARGET coordinates, and attempt to find an asteroid there. (Within the 50m sensor range.)                        
// It will then proceed to mine that asteroid (usually, it starts mining the edges) until it                         
// cannot detect it any more. If the cargo is less than #CARGOLIMIT (default 50%) full, it will turn around                         
// and make another pass.                       
// Once the container is full enough, it will return to home coordinates and unload, before heading out again.              
// Further commands - see below.              
// Some settings may be edited below the command list.                    
// Status messages through the antenna keep you informed.    
// Data will be saved into an LCD Panel to make it server restart proof (by KaTsuIChi).           
//               
// Configuration/Settings (You may edit this.)                         
///////////////////////////////////////////////////////////////////////////////                         
           
//rough outline of ship size, needed to determine sensor range.            
int shipDiameter = 8;         
         
//Minimal thrust per thruster needed to move the empty ship in percent. Set as low as possible. (Default 3%)         
int defaultMinimumThrust = 3;         
     
//Sensor range - edit this if you are using a sensor range mod     
int sensorRange = 50;      
               
//////////////////////////////////////////////////////////////////////////////////////                
//      DO NOT EDIT BELOW HERE!!!               
/////////////////////////////////////////////////////////////////////////////////////                      
                         
//////////////////////////////////////////////////////////////////////////////                        
// Requirements                        
//////////////////////////////////////////////////////////////////////////////                        
// Thruster Groups for FORWARD and REVERSE                        
// Please keep in mind that forward and reverse thrusters work best if they are equally sized.     
//                        
// 1 Timer block called AI_TIMER                        
// Set to 1 second, triggering the program Run (NO PARAMETERS) and Timer start     
// 1 Remote control     
// 1 Antenna     
//                        
// 1 Sensor at the front of the ship called SENSOR                        
// It will be used for asteroid detection while mining.                        
//                        
// 1 block called FRONT at the front of the ship                        
// 1 block called REAR directly in line behind the FRONT.              
//                        
// At least 1 Connector (or Ejector, for the system, they are the same object class, so I sadly can't distinguish                        
// between them). If you have multiple Connectors and don't use #THROWOUT, it will attempt to lock all of them.                         
// (Even though the program can address ejectors only as connectors, they obviously can't lock.)                        
// For throw out reasons, all available connector(or ejector) blocks will be used. (GARBAGEDUMP is also ignored.)                      
// Connector blocks named GARBAGEDUMP (e.g. a stone remover), reactors, or sorters will be ignored when                       
// cargo content is measured.                       
//                        
// Be advised that using garbage dump ejectors leads to lot of debris during the mining.     
//(And lag, which causes a whole lot of trouble, just as well.) Dumping stone from the                       
// Dumping it from the station after it was taken off the drone is much more efficient.     
// Garbage dumping is very efficient at making the most out of each mining pass, though.   
//   
// If you want the settings and coordinates saved in case of a server reboot - add a LCD Panel with the name AI_MEMORY.                
///////////////////////////////////////////////////////////////////////////////                        
                        
// Available Command Parameters (Will be read from Argument, you can use more than one.)                      
// (Make sure to turn off the timer before hitting the Run button so the timer doesn't trigger randomly.                       
// Turning the Timer on will execute the program without parsing the arguments, so you don't need to delete the                      
// commands after use.                      
                      
//e.g. #TARGET GPS:Test2:-45.78:-71.36:0.38: #SMART                      
//Home is set to HOME, initial mining place is Test2, Smart mining activated                      
///////////////////////////////////////////////////////////////////////////////                        
// #REINIT                        
//    AI will analyse the ship and reinit.      
//   (Use this after you changed the ship layout or had to repair things.)                       
//    First run of the script will always initialize the ship.                  
//    This will remove all coordinates and will trigger the initial docking sequence, so use only while at home position.                     
//                      
// #TARGET <Gps-coordinates>  (As copied from the GPS screen - Unedited!)                      
//    Sets target coordinates for mining.                        
//    Drone will move there and try to find an asteroid to mine (~50m search range)                        
//    (If #SMART Mining is active, Coordinates will be altered after first use.      
//    Drone will then use the point it stopped mining to continue. the old start point is lost)                           
//                    
// #THROWOUT                        
//    Drone will not attempt to dock at home, but rather set connector to throw out after parking at the spot it was initialized.                         
//    Make sure you have Collectors set up. Will disable DOCK.                 
//                        
// #CARGOLIMIT:<percentage>                        
//    Overwrites the default 50% cargo filled limit for returning home. (Only if <percentage> is a valid number.)            
//      This is to prevent wasteful mining passes when the cargo hold is already full.                   
//            
// #MINCHARGE:<percentage>                        
//    Overwrites the default 50% battery charge limit for returning home. (Only if <percentage> is a valid number.)                    
//                    
// #SMART                      
//    Drone will use the coordinates where it last exited the asteroid as new destination.                      
//    This prolongs the time it can still find the asteroid, and may enable it to find new ones nearby.                 
//      (TODO)Once no asteroid is detectable any more, it will attempt to find a new one on the way home.                 
//                     
// #DUMB                      
//    Turns smart mining off (default mode)                
//                 
// #GARBAGEDUMPON                   
// #GARBAGEDUMPOFF                   
//      Activates/deactivates automated garbage dumping while mining. (Default is OFF)              
//              
// #RETURN              
//      Drone will return to home at the next possible moment, and stay docked.              
//              
// #GO              
//      Cancels RETURN command.     
//    
// #GRINDER    
//    Drone will use deconstruction mode. (Grinding down non-user targets with grinders)           
////////////////////////////////////////////////////////////////////////////////                
            
              
IMyRemoteControl remoteControl;              
IMyTimerBlock timer;              
IMyTerminalBlock antenna;              
List<IMyTerminalBlock> forward= new List<IMyTerminalBlock>();              
List<IMyTerminalBlock> backwards= new List<IMyTerminalBlock>();              
List<IMyTerminalBlock> gyroList = new List<IMyTerminalBlock>();              
List<IMyTerminalBlock> connectorList = new List<IMyTerminalBlock>();              
List<IMyBatteryBlock> batteryList = new List<IMyBatteryBlock>();              
List<IMyTerminalBlock> garbageList = new List<IMyTerminalBlock>();              
List<IMyTerminalBlock> inventoryList = new List<IMyTerminalBlock>();              
                      
IMySensorBlock sensor;   
 
bool initialized = false;              
bool stopping = false;              
bool isMining = false;              
bool docking = true;              
bool searchAsteroid = false;              
bool atHome = false;              
bool headOut = false;              
bool returnTrip = false;              
bool unDocking = false;               
bool forcedReturn = false;            
bool batteryReturn = false;              
bool useSmartMining = false;              
bool useThrowout = false;              
bool dumpGarbage = false;    
bool useGrinders = false;             
bool asteroidFound = false;             
bool finalApproach = false;           
bool executedDock1 = false;           
bool executedDock2 = false;           
bool executedDock3 = false;        
bool parking = false;        
bool error = false;          
double parkingSpeed = -2;        
int minimumThrust = 0;          
float cargoLimit = 50;            
float minCharge = 50;             
int setSpeed = 0; //currently set speed              
double currentSpeed = 0;              
int testCounter = 0;               
int lockCounter = 0;              
int moveCounter = 0;     //How long should we remain on course                
               
IMyCubeBlock front; //Determines the ship front              
IMyCubeBlock rear; //Block reference to align ship axis              
              
Vector3D home;           
Vector3D alignment1;           
Vector3D alignment2;                     
Vector3D arrival;                          
Vector3D destination;                      
Vector3D asteroid;              
Vector3D lastPosition;            
                        
void Hud(String text){              
    antenna.SetCustomName(text);         
                
}              
              
void Main(String command){              
    //First, gain control of the ship              
    if(!initialized){              
        init();            
    } 
            
          
        //Look up command inputs !!! Arguments are only transferred once               
    if(command.Trim() != ""){              
        ExecuteCommands(command);             
        return;             
    }            
              
        //do not do anything while in error state           
        if(error){          
                EmergencyStop();          
                return;          
            }          
                
        if(GetBatteryCharge() <= minCharge && ! returnTrip){            
                batteryReturn = true;            
        }            
              
        currentSpeed = GetSpeed();              
              
        if(stopping){              
                if(currentSpeed == 0){              
                        stopping = false;              
               }              
        } else if (isMining){              
            MiningCycle();              
        } else if (searchAsteroid){      
                    if(batteryReturn || forcedReturn){              
                if(batteryReturn ){    
                                    Hud("Low power - returning");      
                            }                        
                            remoteControl.SetAutoPilotEnabled(false);              
                remoteControl.ClearWaypoints();     
                            searchAsteroid = false;                    
                headOut = false;            
                returnTrip = true;              
            }                      
                    if(FindAsteroid()){              
                            //If we found an asteroid   
            if(useGrinders){   
                Hud("Commencing deconstruction");   
            } else {              
                                Hud("Commencing mining");   
            }             
                            searchAsteroid = false;              
                            SensorSetupForMining();              
                            isMining = true;                             
                    }           
            } else if (atHome){              
                AtHomeCycle();              
        } else if (unDocking){            
                    Hud("Departing");              
                UnDock();              
        } else if (headOut){             
                    Hud("Heading Out");            
                        
                    if(batteryReturn || forcedReturn){              
                if(batteryReturn ){    
                                    Hud("Low power - returning");      
                            }                        
                            remoteControl.SetAutoPilotEnabled(false);              
                remoteControl.ClearWaypoints();              
                headOut = false;            
                returnTrip = true;              
            }              
                    
                if(!remoteControl.IsAutoPilotEnabled ){              
                        remoteControl.ClearWaypoints();              
                        remoteControl.AddWaypoint(destination, "target");            
                                    SwitchPrecisionMode(true);            
                                    SwitchCollisionAvoidance(true);           
            remoteControl.GetActionWithName( "Forward" ).Apply( remoteControl );            
                        remoteControl.SetAutoPilotEnabled(true);                
                }             
            
        if(GetDistance(remoteControl.GetPosition(), destination) <= 100){            
            //Need to switch collision off, or it won't go near enough            
            SwitchCollisionAvoidance(false);            
        }            
                      
                if(AreWeThereYet(destination)){              
                Hud("Arriving");             
                    remoteControl.SetAutoPilotEnabled(false);              
                        remoteControl.ClearWaypoints();              
                        headOut = false;            
                        searchAsteroid = true;              
                }              
        } else if (returnTrip){              
                    if(!remoteControl.IsAutoPilotEnabled){              
                    if(dumpGarbage){                   
                                //Definitely turn it off                   
                                DumpGarbage(false);             
                                }               
                                    remoteControl.ClearWaypoints();              
                        remoteControl.AddWaypoint(arrival, "arrival");            
                                    SwitchPrecisionMode(true);            
                                    SwitchCollisionAvoidance(true);            
            remoteControl.GetActionWithName( "Forward" ).Apply( remoteControl );           
                        remoteControl.SetAutoPilotEnabled(true);              
                }            
                        if(GetDistance(remoteControl.GetPosition(), arrival) <= 100){            
                                //Need to switch collision off, or it won't go near enough            
                                SwitchCollisionAvoidance(false);            
                        }            
                    if(AreWeThereYet(arrival)){             
                               Hud("Arriving");           
                                       
                       remoteControl.SetAutoPilotEnabled(false);           
                               EmergencyStop();           
                       remoteControl.ClearWaypoints();              
                       returnTrip = false;              
                       docking = true;              
                }              
        } else if (docking){              
            Hud("Docking");             
                //ease ship back into parking position - ship will speed up to final approach speed.              
            if(HasHome()){         
            if(parking){     
                Hud("Docking - approaching connector - " + moveCounter );        
                ParkIt();        
                if(HasLock()){              
                    docking = false;              
                    atHome = true;            
                    executedDock1 = false;            
                    executedDock2 = false;            
                    executedDock3 = false;         
                    parking = false;                      
                }            
                return;         
            }         
                        if(!remoteControl.IsAutoPilotEnabled && !executedDock1){         
                Hud("Docking - 1");          
                remoteControl.SetAutoPilotEnabled(false);           
                                EmergencyStop();           
                executedDock1 = true;       
                                    remoteControl.ClearWaypoints();           
                        remoteControl.AddWaypoint(alignment1, "alignment1");            
                                        SwitchPrecisionMode(true);             
                                        SwitchCollisionAvoidance(false);           
                remoteControl.GetActionWithName( "Backward" ).Apply( remoteControl );           
                            remoteControl.SetAutoPilotEnabled(true);           
            } else             if(!remoteControl.IsAutoPilotEnabled && executedDock1 && !executedDock2){          
                Hud("Restart docking after interruption - 1");           
                remoteControl.SetAutoPilotEnabled(false);            
                                EmergencyStop();            
                                    remoteControl.ClearWaypoints();            
                        remoteControl.AddWaypoint(alignment1, "alignment1");             
                                        SwitchPrecisionMode(true);              
                                        SwitchCollisionAvoidance(false);            
                remoteControl.GetActionWithName( "Backward" ).Apply( remoteControl );            
                            remoteControl.SetAutoPilotEnabled(true);       
            } else             if(!remoteControl.IsAutoPilotEnabled && executedDock1 && executedDock2&& !executedDock3){           
                Hud("Restart docking after interruption - 2");            
                remoteControl.SetAutoPilotEnabled(false);             
                                EmergencyStop();             
                                    remoteControl.ClearWaypoints();             
                        remoteControl.AddWaypoint(alignment2, "alignment2");              
                                        SwitchPrecisionMode(true);               
                                        SwitchCollisionAvoidance(false);             
                remoteControl.GetActionWithName( "Backward" ).Apply( remoteControl );             
                            remoteControl.SetAutoPilotEnabled(true);                
            } else             if(!remoteControl.IsAutoPilotEnabled && executedDock1        
                && executedDock2&&  executedDock3 && ! parking){            
                Hud("Restart docking after interruption - 3");             
                remoteControl.SetAutoPilotEnabled(false);              
                                EmergencyStop();              
                                    remoteControl.ClearWaypoints();              
                        remoteControl.AddWaypoint(home, "home");               
                                        SwitchPrecisionMode(true);                
                                        SwitchCollisionAvoidance(false);              
                remoteControl.GetActionWithName( "Backward" ).Apply( remoteControl );              
                            remoteControl.SetAutoPilotEnabled(true);                 
            }       
       
            if(AreWeThereYet(alignment1,2,2)&& !executedDock2){         
                Hud("Docking - 2");         
                executedDock2 = true;           
                remoteControl.SetAutoPilotEnabled(false);           
                                EmergencyStop();           
                                    remoteControl.ClearWaypoints();            
                        remoteControl.AddWaypoint(alignment2, "alignment2");             
                                        SwitchPrecisionMode(true);              
                                        SwitchCollisionAvoidance(false);            
                remoteControl.GetActionWithName( "Backward" ).Apply( remoteControl );            
                            remoteControl.SetAutoPilotEnabled(true);           
                           
            }           
           
            if(AreWeThereYet(alignment2,2,2)&& !executedDock3){          
                Hud("Docking - 3");          
                executedDock3 = true;          
                                    remoteControl.SetAutoPilotEnabled(false);           
                        EmergencyStop();           
                    remoteControl.ClearWaypoints();             
                    remoteControl.AddWaypoint(home, "home");              
                                SwitchPrecisionMode(true);               
                            SwitchCollisionAvoidance(false);             
                remoteControl.GetActionWithName( "Backward" ).Apply( remoteControl );             
                            remoteControl.SetAutoPilotEnabled(true);            
                           
            }           
            if(executedDock3&&AreWeThereYet(home,2,2)){        
                if (useThrowout){        
                    remoteControl.SetAutoPilotEnabled(false);            
                                    EmergencyStop();            
                                remoteControl.ClearWaypoints();        
                    docking = false;              
                    atHome = true;            
                    executedDock1 = false;            
                    executedDock2 = false;            
                    executedDock3 = false;         
                    parking = false;        
                    return;        
                }          
        
                Hud("Docking - final approach");        
                parking = true;        
                moveCounter = 30;          
                remoteControl.SetAutoPilotEnabled(false);           
                                EmergencyStop();           
                            remoteControl.ClearWaypoints();             
                //we need to back up to touch the connector...  
                SetLock(true);              
                ParkIt();     
                return;           
            }           
        }else{           
            //initial docking         
        
            if(useThrowout){        
                docking = false;              
                atHome = true;            
                executedDock1 = false;            
                executedDock2 = false;            
                executedDock3 = false;         
                parking = false;        
                return;        
            }        
            if(!executedDock3){         
                moveCounter = 30;         
            }         
            executedDock3 = true;         
                ParkIt();           
        }                   
                SetLock(true);             
        if(HasLock()){             
            docking = false;             
            atHome = true;           
            executedDock1 = false;           
            executedDock2 = false;           
            executedDock3 = false;        
            parking = false;                     
        }         
                    
        } else {             
        Hud("Unknown State");             
    }             
    }              
              
void init(){                      
    MemoryLoad();       
    Hud("Ship initialized");                      
}                  
              
void MiningCycle(){     
        if(useGrinders){    
                Hud("Deconstructing");    
        }else{    
            Hud("Mining");                  
    }    
    if (!sensor.IsActive){              
                //No longer inside the asteroid              
                //Stop and turn drills off              
                Hud("Mined through");            
        EmergencyStop();            
                StopMining();             
                isMining = false;             
                        if(batteryReturn || forcedReturn){              
                                if(batteryReturn){    
                                                    Hud("Low power - returning");    
                                            }    
                                if(useSmartMining){              
                        // Save last exit spot to continue mining from here              
                        destination = rear.GetPosition();   
                        MemorySave();       
                asteroidFound = false;           
                    }              
                    returnTrip = true;              
                    //resetting MinimumThrust to save levels              
                    minimumThrust = defaultMinimumThrust;                
                        }              
                if(!IsFull()){              
                                      
                        //less than determined filled cargo      
                                    if(useGrinders){    
                                            Hud("Cargo capacity not reached, we keep deconstructing");    
                                            //reaquire Target each turn    
                                            asteroidFound = false;     
                                    }else{    
                                            Hud("Cargo capacity not reached, we keep mining");    
                                    }    
                        searchAsteroid = true;            
                    minimumThrust = defaultMinimumThrust;            
                }else{              
                        Hud("Capacity reached, returning");              
                        if(useSmartMining){              
                                // Save last exit spot to continue mining from here              
                                destination = rear.GetPosition();   
                                MemorySave();       
                asteroidFound = false;             
                        }              
                        returnTrip = true;              
                        //resetting MinimumThrust to save levels              
                        minimumThrust = defaultMinimumThrust;              
                }              
                    
        }  else {            
                     StartMining();                    
            if (currentSpeed > 2){              
                   //Safety shut off, or we might hit too hard.              
                   SetForwardThrust(0);            
                            minimumThrust = defaultMinimumThrust;              
            }else if (currentSpeed <= 0){            
                            if(moveCounter == 0){            
                                    SetForwardThrust(minimumThrust++);            
                                    moveCounter = 5;            
                            }else{            
                                    moveCounter--;            
                            }            
            }else{            
                            moveCounter = 5;            
                    }            
        SensorSetupForMining();              
        }            
}              
              
void AtHomeCycle(){              
        Hud("At home");              
    if(HasLock()){            
           
        Hud("At home, locked");        
        		SetBatteryCharge(true);   
        executedDock1 = false;            
        executedDock2 = false;             
        executedDock3 = false;        
        parking = false;             
                        SwitchDampeners(true);             
                //Lock again, to be sure              
                SetLock(true);              
                EmergencyStop();              
                //We are at home - save home coordinates, just in case              
                SaveHome();   
                //check if inventory is empty              
                if(IsEmpty() && BatteriesCharged() && !forcedReturn){              
                        if(HasDestination()){     
                                								SetBatteryCharge(false);   
                                Hud("Departing");              
                                SetLock(false);              
                                atHome = false;           
                                minimumThrust = defaultMinimumThrust * 3;            
                                setSpeed = 5;              
                                moveCounter = 9;              
                                unDocking = true;           
                                remoteControl.GetActionWithName( "Forward" ).Apply( remoteControl );           
                                UnDock();              
                        }                       
                } else if(forcedReturn) {              
                        Hud("Awaiting Go Permission");              
                }              
                return;              
        } else if(useThrowout){              
                //turn throwout on              
                Hud("At home, unloading");        
        executedDock1 = false;             
        executedDock2 = false;              
        executedDock3 = false;         
        parking = false;           
            SaveHome();          
                        SwitchDampeners(true);             
                ThrowOut(true);              
                if(IsEmpty() && !forcedReturn){              
                        if(HasDestination()){              
                                Hud("Departing");              
                                ThrowOut(false);              
                                atHome = false;           
                minimumThrust = defaultMinimumThrust *3;             
                                setSpeed = 5;              
                                moveCounter = 9;              
                                unDocking = true;            
                remoteControl.GetActionWithName( "Forward" ).Apply( remoteControl );           
                                UnDock();              
                        }              
                } else if(forcedReturn) {              
                        Hud("Awaiting Go Permission");              
                }              
                return;              
        } else {              
                //We arrived, and don't want to throw out, so we need to lock              
                SetLock(true);              
                Hud("At home, locking");              
                return;              
        }              
}               
               
void UnDock(){             
    SwitchDampeners(false);            
    if (currentSpeed < 1){             
        SetForwardThrust(++minimumThrust);               
    }else if (currentSpeed < setSpeed){             
        moveCounter--;             
        SetForwardThrust(minimumThrust);                           
    }else{             
        moveCounter--;             
        SetForwardThrust(0);               
    }            
           
    if(moveCounter == 5){           
        alignment2 = remoteControl.GetPosition();   
        MemorySave();   
    }           
           
    if(moveCounter == 3){            
        alignment1 = remoteControl.GetPosition();   
        MemorySave();   
    }              
    if(moveCounter <= 0){             
        arrival = remoteControl.GetPosition();   
        MemorySave();           
        SwitchDampeners(true);           
        remoteControl.GetActionWithName( "Forward" ).Apply( remoteControl );           
        unDocking = false;               
        headOut = true;             
        minimumThrust = defaultMinimumThrust;            
        SetForwardThrust(0);            
                  
        }   
}               
               
void ParkIt(){             
    SwitchDampeners(false);             
        if (currentSpeed < parkingSpeed){               
               SetReverseThrust(0);                         
       minimumThrust = defaultMinimumThrust;             
        }else if (currentSpeed == 0) {               
                SetReverseThrust(++minimumThrust);               
        }               
        SetLock(true);            
            moveCounter--;          
            if ( moveCounter == 0){          
                    EmergencyStop();       
      
                        if (HasHome()){      
                                      //We do have a return point - something went wrong - return to arrival      
                                    Hud("Error - Docking failed. Starting new attempt.");      
                                    SetLock(false);     
                                    remoteControl.ClearWaypoints();               
                                    remoteControl.AddWaypoint(arrival, "arrival");             
                                    SwitchPrecisionMode(true);             
                                    SwitchCollisionAvoidance(false);             
                                    remoteControl.GetActionWithName( "Forward" ).Apply( remoteControl );            
                                    remoteControl.SetAutoPilotEnabled(true);                      
                                    docking = false;             
                                    returnTrip = true;           
                                    executedDock1 = false;           
                                    executedDock2 = false;           
                                    executedDock3 = false;        
                                    parking = false;      
                                    return;      
                            }      
                    Hud("Error - Docking failed/timed out. Please realign and reinit craft.");          
                    error = true;          
            }          
}               
               
void ExecuteCommands(String text){              
    String[] commands =  text.Split('#');       
    String outPut= "";           
    foreach (String com in commands) {              
        if (com.Trim() == ""){              
            //Nothing to parse              
            continue;              
                }else if (com.Trim().ToUpper() == "RETURN"){        
            if(outPut != ""){       
                outPut += "; ";       
            }       
            outPut += "Forcing return to home";              
                        //Will return at next possible moment.              
            forcedReturn = true;              
        }else if (com.Trim().ToUpper() == "GO"){        
            if(outPut != ""){        
                outPut += "; ";        
            }        
            outPut += "Ship may leave home again";              
                        //Ship is allowed to head out.              
            forcedReturn = false;              
             
        } else if (com.Trim().ToUpper() == "REINIT"){       
            if(outPut != ""){        
                outPut += "; ";        
            }        
            outPut += "Clearing all settings"; 
            var lcd = GridTerminalSystem.GetBlockWithName("AI_MEMORY") as IMyTextPanel;    
            	if(lcd != null){   
        	        	lcd.WritePublicText("");    
                		lcd.CustomData="";    
                		lcd.ShowTextureOnScreen();    
                		lcd.ShowPublicTextOnScreen();    
            	}                
            init();              
        } else if (com.Trim().ToUpper() == "THROWOUT"){              
            if(outPut != ""){        
                outPut += "; ";        
            }        
            outPut += "Throwout mode";              
            useThrowout = true;              
            //undock if currently docked              
            SetLock(false);              
        } else if (com.Trim().StartsWith("TARGET")){              
            if(outPut != ""){        
                outPut += "; ";        
            }        
            outPut += "Target set.";        
            //GPS:Test:-56.22:-55.18:-14.12:              
            String[] parse = com.Split(':');              
            destination = new Vector3D(Convert.ToDouble(parse[2]), Convert.ToDouble(parse[3]),              
                Convert.ToDouble( parse[4]));              
        } else if (com.Trim().StartsWith ( "CARGOLIMIT")){        
                          
            String[] parse = com.Split(':');              
            cargoLimit = Convert.ToSingle(parse[1]);            
                        if(cargoLimit < 0){            
                                cargoLimit = 0;            
                        } else if(cargoLimit > 100){            
                                cargoLimit = 100;            
                        }       
            if(outPut != ""){         
                outPut += "; ";         
            }         
            outPut += "Cargolimit set to " + cargoLimit;            
        } else if (com.Trim().StartsWith ( "MINCHARGE")){              
            String[] parse = com.Split(':');              
            minCharge = Convert.ToSingle(parse[1]);            
                        if(minCharge < 0){            
                minCharge = 0;            
                        } else if(minCharge > 100){            
                minCharge = 100;            
                        }        
            if(outPut != ""){         
                outPut += "; ";         
            }         
            outPut += "Minimum battery charge set to " + minCharge;           
        } else if (com.Trim().ToUpper() == "SMART"){              
            if(outPut != ""){         
                outPut += "; ";         
            }         
            outPut += "Smart mining activated";              
            useSmartMining = true;              
        }else if (com.Trim().ToUpper() == "DUMB"){              
            if(outPut != ""){         
                outPut += "; ";         
            }         
            outPut +="Smart mining deactivated";              
            useSmartMining = false;              
        } else if (com.Trim().ToUpper() == "GRINDER"){              
            if(outPut != ""){         
                outPut += "; ";         
            }         
            outPut += "Grinding mode activated";              
            useGrinders = true;              
        } else if (com.Trim().ToUpper() == "GARBAGEDUMPON"){              
            if(outPut != ""){         
                outPut += "; ";         
            }         
            outPut += "Garbage dump activated";              
            dumpGarbage = true;              
        } else if (com.Trim().ToUpper() == "GARBAGEDUMPOFF"){              
            if(outPut != ""){         
                outPut += "; ";         
            }         
            outPut += "Garbage dump deactivated";              
            dumpGarbage = false;              
        } else {              
            //unknown              
            continue;              
        }       
              
    }  
	MemorySave();  
    Hud(outPut);  
}              
               
void SwitchDampeners(bool setOn){                         
    //Switch Inertial dampener on or off                         
    if(remoteControl.DampenersOverride != setOn){                         
        remoteControl.GetActionWithName( "DampenersOverride").Apply(remoteControl);                         
    }                         
}              
             
void SwitchPrecisionMode(bool setOn){                          
    String action = "DockingMode_Off";                          
    if(setOn){             
            action = "DockingMode_On";             
    }              
              
    remoteControl.GetActionWithName( action ).Apply( remoteControl );                         
}              
             
void SwitchCollisionAvoidance(bool setOn){                           
    String action = "CollisionAvoidance_Off";                           
    if(setOn){              
            action = "CollisionAvoidance_On";             
    }             
    remoteControl.GetActionWithName( action ).Apply( remoteControl );             
}               
             
void SetForwardThrust(int thrust){                         
    List<IMyBlockGroup> groups =  new List<IMyBlockGroup>();                       
    GridTerminalSystem.GetBlockGroups(groups);                         
    for ( int groupIndex = 0; groupIndex < groups.Count; groupIndex++ ) {                         
        if ( groups[groupIndex].Name == "FORWARD" ) {                         
            List<IMyTerminalBlock> thrusters = new List<IMyTerminalBlock>();   
            groups[groupIndex].GetBlocks(thrusters);   
            for ( int thrusterIndex = 0; thrusterIndex < thrusters.Count; thrusterIndex++ ) {                         
                IMyThrust thruster = thrusters[thrusterIndex] as IMyThrust;                         
                if ( !thruster.IsWorking ) {                         
                    thruster.GetActionWithName( "OnOff_On" ).Apply( thruster );                         
                }                         
                thruster.SetValueFloat( "Override", thrust );               
            }               
        }               
    }               
}               
               
void SetReverseThrust(int thrust){               
    List<IMyBlockGroup> groups =  new List<IMyBlockGroup>();               
    GridTerminalSystem.GetBlockGroups(groups);               
    for ( int groupIndex = 0; groupIndex < groups.Count; groupIndex++ ) {               
        if ( groups[groupIndex].Name == "REVERSE" ) {               
            List<IMyTerminalBlock> thrusters = new List<IMyTerminalBlock>();   
            groups[groupIndex].GetBlocks(thrusters);   
            for ( int thrusterIndex = 0; thrusterIndex < thrusters.Count; thrusterIndex++ ) {               
                IMyThrust thruster = thrusters[thrusterIndex] as IMyThrust;               
                if ( !thruster.IsWorking ) {               
                    thruster.GetActionWithName( "OnOff_On" ).Apply( thruster );               
                }               
                thruster.SetValueFloat( "Override", thrust );               
            }               
        }               
    }               
}               
               
double GetDistance( Vector3D here, Vector3D there ){                 
        double xHere = here.GetDim( 0 );               
    double yHere = here.GetDim( 1 );               
    double zHere = here.GetDim( 2 );               
    double xThere = there.GetDim( 0 );               
    double yThere = there.GetDim( 1 );               
    double zThere = there.GetDim( 2 );               
               
        double x=0;               
        double y=0;               
        double z=0;               
               
        if(xHere>=xThere){               
                x = Math.Abs( xHere - xThere);               
        } else{               
                x = Math.Abs( xThere - xHere);               
        }               
                       
        if(yHere>=yThere){               
               y = Math.Abs( yHere - yThere);               
        } else{               
            y = Math.Abs( yThere - yHere);               
        }               
               
        if(zHere>=zThere){               
                z = Math.Abs( zHere - zThere);               
        } else{                 
                z = Math.Abs( zThere - zHere);               
        }                 
               
    return Math.Sqrt( (x * x) + (y * y) + (z * z) );               
}               
               
double GetSpeed(){               
    Vector3D  prevPosition = lastPosition;               
    lastPosition = front.GetPosition();               
    Vector3D rearPosition = rear.GetPosition();               
               
    double speed = remoteControl.GetShipSpeed();               
               
        double frontDist = GetDistance(prevPosition,lastPosition);               
        double rearDist = GetDistance(prevPosition, rearPosition);               
               
       if (frontDist < rearDist){               
            //we fly reverse               
               speed = speed * -1;               
        }   
    MemorySave();       
    return speed;               
}               
               
void StartRoll(){               
               
    for ( int i = 0; i < gyroList.Count; i++ ) {               
        IMyGyro gyro = gyroList[i] as IMyGyro;               
        gyro.SetValueFloat( "Roll", 0.05F );               
        if ( gyro.GyroOverride != true ) {               
            gyro.GetActionWithName( "Override" ).Apply( gyro );               
        }               
    }               
}               
               
void StopRoll(){               
               
    for ( int i = 0; i < gyroList.Count; i++ ) {               
        IMyGyro gyro = gyroList[i] as IMyGyro;               
        gyro.SetValueFloat( "Roll", 0.0F );               
        if ( gyro.GyroOverride != false ) {               
            gyro.GetActionWithName( "Override" ).Apply( gyro );               
        }               
    }               
}               
               
void EmergencyStop(){               
    stopping = true;               
       remoteControl.SetAutoPilotEnabled(false);               
    for ( int i = 0; i < gyroList.Count; i++ ) {               
        IMyGyro gyro = gyroList[i] as IMyGyro;               
        gyro.SetValueFloat( "Yaw", 0 );               
        gyro.SetValueFloat( "Pitch", 0 );               
        gyro.SetValueFloat( "Roll", 0 );               
        if ( gyro.GyroOverride != false ) {               
            gyro.GetActionWithName( "Override" ).Apply( gyro );               
        }               
    }               
               
    //Turn forward thrust off               
    SetForwardThrust(0);               
               
    //turn backwards thrust off               
    SetReverseThrust(0);               
               
    setSpeed = 0;               
    //Switch Inertial dampener on               
    SwitchDampeners(true);               
}               
               
bool HasLock(){               
    //Grab all connectors and look if one is locked               
    for (int i = 0; i < connectorList.Count; i++){               
        IMyShipConnector connector = connectorList[i] as IMyShipConnector;               
               
        if(connector.IsConnected){               
            return true;               
        }               
    }               
    return false;               
}               
               
bool CanLock(){               
    //Grab all connectors and look if one is locked               
    for (int i = 0; i < connectorList.Count; i++){               
        IMyShipConnector connector = connectorList[i] as IMyShipConnector;               
               
        if(connector.IsLocked){               
            return true;               
        }               
    }               
    return false;               
}               
               
void SetLock(bool onOff){                       
    for (int i = 0; i < connectorList.Count; i++){                         
        IMyShipConnector connector = connectorList[i] as IMyShipConnector;                         
        var builder = new StringBuilder();                          
        connector.GetActionWithName("SwitchLock").WriteValue(connector, builder);                       
                               
        if(onOff){                        
            connector.GetActionWithName( "OnOff_On" ).Apply( connector );                       
                                   
            if( builder.ToString() == "Ready To Lock" ){           
                if( lockCounter >10){                
                    lockCounter = 0;                    
                    connector.GetActionWithName( "SwitchLock" ).Apply( connector );           
                }           
                lockCounter++;                      
            }                
        }else {                       
            if( builder.ToString() == "Locked"){                        
                connector.GetActionWithName( "SwitchLock" ).Apply( connector );                        
            }                       
                                   
            connector.GetActionWithName( "OnOff_Off" ).Apply( connector );                       
        }                          
    }                         
}                         
               
void SaveHome(Vector3D newHome){               
    home = newHome;               
}               
              
void SaveHome(){               
    // Save home coordinates               
    home = remoteControl.GetPosition();               
    Vector3D frontRef = front.GetPosition();               
    Vector3D rearRef = rear.GetPosition();               
    //calculate terminal arrival point (2 times the distance from front to back straight away from home)               
    double x = frontRef.GetDim( 0 ) - rearRef.GetDim( 0 );               
    double y = frontRef.GetDim( 1 ) - rearRef.GetDim( 1 );               
    double z = frontRef.GetDim( 2 ) - rearRef.GetDim( 2 );               
               
    arrival = new Vector3D(home.GetDim( 0 ) + 2*x,home.GetDim( 1 ) + 2*y,home.GetDim( 2 ) +2*z);               
    //arrival = front.GetPosition();    
    MemorySave();       
}               
           
bool AreWeThereYet(Vector3D position){               
        return AreWeThereYet(position, 1, 1);              
}           
               
bool AreWeThereYet(Vector3D position, int distance, int speed){               
               
        if (GetDistance(remoteControl.GetPosition(), position) < distance && currentSpeed < speed){               
                return true;               
        }               
        return false;               
}               
               
                        
bool HasDestination(){                         
    // Destination not cleared                         
    Vector3D test = new Vector3D();                         
    return (destination != test);                         
}                        
                     
bool HasHome(){                         
    // Destination not cleared                         
    Vector3D test = new Vector3D();                         
    return (home != test);                         
}                          
                         
void SwitchTools(bool switchOn){                         
    String action = "OnOff_Off";                         
    if(switchOn){                         
            action = "OnOff_On";                         
    }                         
    List<IMyTerminalBlock> blocks = new List<IMyTerminalBlock>();    
    
        if (useGrinders){    
                GridTerminalSystem.GetBlocksOfType<IMyShipGrinder>(blocks);                           
                for (int i = 0; i < blocks.Count; i++){                         
                        IMyShipGrinder grinder = blocks[i] as IMyShipGrinder;                         
                        grinder.GetActionWithName( action ).Apply( grinder );                         
                }     
        }else{    
                GridTerminalSystem.GetBlocksOfType<IMyShipDrill>(blocks);                           
                for (int i = 0; i < blocks.Count; i++){                         
                        IMyShipDrill drill = blocks[i] as IMyShipDrill;                         
                        drill.GetActionWithName( action ).Apply( drill );                         
                }                         
        }    
}                         
                    
void DumpGarbage(bool switchOn){                         
    String action = "OnOff_Off";                         
    if(switchOn){                         
            action = "OnOff_On";                         
    }                         
                        
    for (int i = 0; i < garbageList.Count; i++){                         
        IMyShipConnector dump = garbageList[i] as IMyShipConnector;                         
        dump.GetActionWithName( action ).Apply( dump );                         
                                  
    }                         
}                      
                         
void StartMining(){                      
    //Drills on                        
    SwitchTools(true);                      
    //Switch Inertial dampener on                         
    SwitchDampeners(true);            
        //StartRoll();            
    // set FORWARD thrusters to mining thrust                      
    SetForwardThrust(minimumThrust);                   
                       
        if(dumpGarbage){                   
                DumpGarbage(true);                   
        }                  
}                      
                      
void StopMining(){                     
    //Switch Inertial dampener on                       
    SwitchDampeners(true);            
        //StopRoll();            
    // set FORWARD thrusters to zero thrust            
    minimumThrust = defaultMinimumThrust;           
    moveCounter = 0;                     
    SetForwardThrust(0);                        
    //Drills off                        
    SwitchTools(false);                        
}              
            
float GetBatteryCharge(){                        
    float batteryFilled = 0;                        
    float batteryMax = 0;              
             
    if(batteryList.Count == 0){             
        return 100F;            
    }             
            
    for (int i = 0; i < batteryList.Count; i++){                      
        batteryFilled += (float)batteryList[i].CurrentStoredPower;                        
        batteryMax += (float)batteryList[i].MaxStoredPower;                                  
    }                        
    //calculate usage                        
    float usage = 100/batteryMax*batteryFilled;            
    return usage;                        
}            
            
bool BatteriesCharged(){             
            
        if(batteryList.Count == 0){             
        return true;             
    }              
    float usage = GetBatteryCharge();                       
    Hud("Batteries: " + usage + "% filled");                       
    return usage >= 99;                        
}   
   
void SetBatteryCharge(bool onlyRecharge){   
	for (int i = 0; i < batteryList.Count; i++){               
			batteryList[i].OnlyRecharge = onlyRecharge;               
			batteryList[i].OnlyDischarge = false;               
			batteryList[i].SemiautoEnabled = false;   
    }   
}	   
               
bool IsFull(){                         
    float containerUsed = 0;                         
    float containerTotal = 0;                         
    for (int i = 0; i < inventoryList.Count; i++){                       
                               
        for (int j = 0; j < inventoryList[i].GetInventoryCount(); j++){                           
            containerUsed += (float)inventoryList[i].GetInventory(j).CurrentVolume;                         
            containerTotal += (float)inventoryList[i].GetInventory(j).MaxVolume;                         
        }                         
    }                         
    //calculate usage                         
    float usage = 100/containerTotal*containerUsed;                        
    Hud("Cargo: " + usage + "% filled");                        
    return usage >=  cargoLimit;                         
}                         
                         
bool IsEmpty(){                         
    for (int i = 0; i < inventoryList.Count; i++){                       
        if( sensor.CubeGrid != inventoryList[i].CubeGrid){                       
            //We are accessing the other ship                       
            continue;                       
        }                       
        for (int j = 0; j < inventoryList[i].GetInventoryCount(); j++){                         
            if(inventoryList[i].GetInventory(j).CurrentVolume >0){                       
                Hud("Waiting for cargo being unloaded.");                       
                return false;                         
            }                         
        }                          
    }                          
    return true;                         
}                         
                         
void ThrowOut(bool onOff){                          
                             
    for (int i = 0; i < connectorList.Count; i++){                         
        IMyShipConnector connector = connectorList[i] as IMyShipConnector;                       
        if(onOff){                         
            connector.GetActionWithName( "OnOff_On" ).Apply( connector );                        
                                   
            if(connector.ThrowOut == false ) {                        
                connector.GetActionWithName( "ThrowOut" ).Apply( connector );                        
            }                       
            if(connector.CollectAll == false ) {                        
                connector.GetActionWithName( "CollectAll" ).Apply( connector );                       
            }                       
        }else {                        
            if(connector.ThrowOut == true ) {                        
                connector.GetActionWithName( "ThrowOut" ).Apply( connector );                        
            }                        
            if(connector.CollectAll == true ) {                        
                connector.GetActionWithName( "CollectAll" ).Apply( connector );                       
            }                       
            connector.GetActionWithName( "OnOff_Off" ).Apply( connector );                        
        }                          
    }                         
}                      
               
void GrabShipControl(){ 
 
    List<IMyTerminalBlock> blocks = new List<IMyTerminalBlock> (); 
    sensor = GridTerminalSystem.GetBlockWithName("SENSOR") as IMySensorBlock;    
                 
    //grab antenna            
    GridTerminalSystem.GetBlocksOfType<IMyRadioAntenna>(blocks);                
    if ( blocks.Count == 0){                
        // No antenna, no message. 
                Hud("no antenna");      
                error = true;      
        return;                
    }                
    for (int i = 0; i < blocks.Count; i++){   
        if( sensor.CubeGrid == blocks[i].CubeGrid){                 
           antenna = blocks[i];                 
        }                 
    } 
 
    // Remote control 
    GridTerminalSystem.GetBlocksOfType<IMyRemoteControl>(blocks);               
    if ( blocks.Count ==0){               
        Hud("Error - no remote");     
                error = true;     
        return;               
    }else{ 
        for (int i = 0; i < blocks.Count; i++){   
            if( sensor.CubeGrid == blocks[i].CubeGrid){                 
                remoteControl = blocks[i] as IMyRemoteControl;                
            } 
        }                
    }            
               
    GridTerminalSystem.SearchBlocksOfName( "AI_TIMER" , blocks);               
    if ( blocks.Count == 0 ) {               
        Hud("Error - no timer");     
        error = true;     
        return;               
    }               
    timer = blocks[0] as IMyTimerBlock;               
               
    GridTerminalSystem.SearchBlocksOfName( "FRONT" , blocks);               
    if ( blocks.Count == 0 ) {               
        Hud("Error - no front");     
                error = true;     
        return;               
    }               
    front = blocks[0] ;               
               
    GridTerminalSystem.SearchBlocksOfName( "REAR" , blocks);               
    if ( blocks.Count == 0 ) {               
        Hud("Error - no rear");     
                error = true;     
        return;               
    }               
    rear = blocks[0] ;               
               
    //Get connectors               
    GridTerminalSystem.GetBlocksOfType<IMyShipConnector>(blocks);               
    for (int i = 0; i < blocks.Count; i++){               
        if(blocks[i].CustomName == "GARBAGEDUMP"){               
            garbageList.Add(blocks[i]);               
            continue;               
        } 
        if(sensor.CubeGrid != blocks[i].CubeGrid){ 
            continue; 
        }               
        connectorList.Add(blocks[i]);               
    }               
                   
    //Get batteries               
    GridTerminalSystem.GetBlocksOfType<IMyBatteryBlock>(blocks);               
    for (int i = 0; i < blocks.Count; i++){               
        if( sensor.CubeGrid == blocks[i].CubeGrid){               
                        IMyBatteryBlock battery = blocks[i] as IMyBatteryBlock;               
                        battery.OnlyRecharge = false;               
                        battery.OnlyDischarge = false;               
                        battery.SemiautoEnabled = false;               
                        batteryList.Add(battery);               
                }               
    }   
      
    //Grab inventory blocks      
    GridTerminalSystem.GetBlocksOfType<IMyTerminalBlock>(blocks);  
    for (int i = 0; i < blocks.Count; i++){ 
        if( !blocks[i].HasInventory() ){ 
            continue; 
        }     
        if( blocks[i] is IMyReactor || blocks[i] is IMyConveyorSorter || blocks[i].CustomName == "GARBAGEDUMP"){               
            //ignore reactors, sorters, and dumpers               
            continue;               
        }               
        if( sensor.CubeGrid == blocks[i].CubeGrid){               
            inventoryList.Add(blocks[i]);               
        }               
    }               
  
    // Get all gyroscopes               
               
    GridTerminalSystem.GetBlocksOfType<IMyGyro>( gyroList );               
    if ( gyroList.Count == 0 ) {               
        Hud("no gyros");     
                error = true;     
        return;               
    }               
    //initialize controls               
    EmergencyStop();               
    initialized = true;  
    	MemorySave();  
}               
               
bool FindAsteroid(){     
        
    if(!asteroidFound){    
                if(useGrinders){              
                        Hud("Scanning for targets");     
                }else{    
                        Hud("Scanning for asteroid");    
                }    
        ResetSensor();               
               
        for (int i = 0; i < sensorRange ;i++){               
            if(sensor.FrontExtend < sensorRange) {               
                sensor.GetActionWithName("IncreaseFront").Apply(sensor);               
            }               
            if(sensor.BackExtend < sensorRange) {               
                sensor.GetActionWithName("IncreaseBack").Apply(sensor);               
            }               
            if(sensor.RightExtend < sensorRange) {               
                sensor.GetActionWithName("IncreaseRight").Apply(sensor);               
            }               
            if(sensor.LeftExtend < sensorRange) {               
                sensor.GetActionWithName("IncreaseLeft").Apply(sensor);               
            }               
            if(sensor.TopExtend < sensorRange) {               
                sensor.GetActionWithName("IncreaseTop").Apply(sensor);               
            }               
            if(sensor.BottomExtend < sensorRange) {               
                sensor.GetActionWithName("IncreaseBottom").Apply(sensor);               
            }               
        }               
        if(useGrinders){    
                        if(!sensor.DetectSmallShips ){                         
                                sensor.GetActionWithName( "Detect Small Ships" ).Apply( sensor);                         
                        }                         
                        if(!sensor.DetectLargeShips){                         
                                sensor.GetActionWithName( "Detect Large Ships" ).Apply( sensor);                         
                        }                         
                        if(!sensor.DetectStations){                         
                                sensor.GetActionWithName( "Detect Stations" ).Apply( sensor);                         
                        }    
                        //DO NOT DETECT YOUR OWN SHIPS    
                        if(sensor.DetectOwner ){                         
                                sensor.GetActionWithName( "Detect Owner" ).Apply( sensor);                         
                        }                         
                } else {    
                        if(!sensor.DetectAsteroids){                           
                                sensor.GetActionWithName( "Detect Asteroids" ).Apply( sensor);                         
                        }                           
                }               
               
        if (sensor.IsActive){               
            asteroid = sensor.LastDetectedEntity.Position;               
            asteroidFound = true;     
            MemorySave();           
            SensorSetupForMining();               
            testCounter = 0;               
        } else {               
            if(testCounter<10){               
                //We try ten times;               
                testCounter++;               
            }else {               
                if (GetDistance(remoteControl.GetPosition(), destination) < 1){               
                    if(useGrinders){              
                                                Hud("No target found at destination!");     
                                        }else{    
                                                Hud("No asteroid found at destination!");      
                                        }    
                    if(useSmartMining){               
                        //we will try to find an asteroid at the way home               
                        //reference = destination;               
                        //searchPatternActive = true;               
                        returnTrip = true;               
                    } else {               
                        returnTrip = true;               
                    }               
                        destination = new Vector3D();               
                        searchAsteroid = false;               
                        return false;               
                } else {               
                    searchAsteroid = false;               
                    headOut = true;               
                    return false;               
                }               
            }               
        }               
               
    }else{               
        SensorSetupForMining();      
                if(!useGrinders){    
                        Hud("Asteroid found:"+Math.Round(asteroid.GetDim(0),2)+","+Math.Round(asteroid.GetDim(1),2)+               
            ","+Math.Round(asteroid.GetDim(2),2));      
                }else{    
                        Hud("Target located.");    
                }    
        remoteControl.ClearWaypoints();               
                remoteControl.AddWaypoint(asteroid, "TargetObject");               
                remoteControl.SetAutoPilotEnabled(true);               
        if(sensor.IsActive){               
            EmergencyStop();               
            return true;               
        }else if(currentSpeed < 1){               
            if(testCounter<10){               
                //We try ten times;                       
                testCounter++;               
                                //We haven't found an part of the asteroid aiming at the middle, shift it slightly to find it, return to starting point and find it anew.                    
                                        asteroid = new Vector3D( asteroid.GetDim(0)+0.05,asteroid.GetDim(1)+0.05,asteroid.GetDim(2)+0.05);                    
                                EmergencyStop();               
                                remoteControl.ClearWaypoints();               
                                remoteControl.AddWaypoint(asteroid, "TargetObject");               
                                remoteControl.SetAutoPilotEnabled(true);               
                                return false;               
                         }else{               
                                if(useGrinders){              
                                                        Hud("Cannot locate target.");     
                                                }else{    
                                                        Hud("Cannot locate asteroid.");      
                                                }    
                                EmergencyStop();               
                                asteroid = new Vector3D();               
                                searchAsteroid = false;               
                                returnTrip = true;               
                                return false;               
                        }               
        }               
        return false;               
    }               
               
    return false;               
}               
               
void ResetSensor(){                         
    //Reset all directions                         
                            
    for (int i = 0; i < sensorRange ;i++){                         
        if(sensor.LeftExtend > shipDiameter/2) {                         
            sensor.GetActionWithName( "DecreaseLeft" ).Apply( sensor);                         
        }                         
        if(sensor.RightExtend > shipDiameter/2) {                         
            sensor.GetActionWithName( "DecreaseRight").Apply( sensor);                         
        }                         
        if(sensor.TopExtend > shipDiameter/2) {                         
            sensor.GetActionWithName( "DecreaseTop").Apply( sensor);                         
        }                         
        if(sensor.BottomExtend > shipDiameter/2) {                         
            sensor.GetActionWithName( "DecreaseBottom" ).Apply( sensor);                         
        }                         
        if(sensor.FrontExtend > 1) {                         
            sensor.GetActionWithName( "DecreaseFront" ).Apply( sensor);                         
        }                         
        if(sensor.BackExtend > 1) {                         
            sensor.GetActionWithName( "DecreaseBack" ).Apply( sensor);                         
        }                         
    }                         
    if(sensor.DetectPlayers){                         
        sensor.GetActionWithName( "Detect Players" ).Apply( sensor);                         
    }                         
    if(sensor.DetectFloatingObjects){                         
        sensor.GetActionWithName( "Detect Floating Objects" ).Apply( sensor);                         
    }                         
    if(sensor.DetectSmallShips ){                         
        sensor.GetActionWithName( "Detect Small Ships" ).Apply( sensor);                         
    }                         
    if(sensor.DetectLargeShips){                         
        sensor.GetActionWithName( "Detect Large Ships" ).Apply( sensor);                         
    }                         
    if(sensor.DetectStations){                         
        sensor.GetActionWithName( "Detect Stations" ).Apply( sensor);                         
    }                         
    if(sensor.DetectAsteroids){                         
        sensor.GetActionWithName( "Detect Asteroids" ).Apply( sensor);                         
    }                         
                         
    if(!sensor.DetectOwner ){                         
        sensor.GetActionWithName( "Detect Owner" ).Apply( sensor);                         
    }                         
    if(!sensor.DetectFriendly){                         
        sensor.GetActionWithName( "Detect Friendly" ).Apply( sensor);                         
    }                         
    if(!sensor.DetectNeutral){                         
        sensor.GetActionWithName( "Detect Neutral" ).Apply( sensor);                         
    }                         
    if(!sensor.DetectEnemy){                         
        sensor.GetActionWithName( "Detect Enemy" ).Apply( sensor);                         
    }                       
}               
               
void SensorSetupForMining(){                         
    ResetSensor();                       
    var reach = GetDistance(front.GetPosition(),rear.GetPosition()) *2 + 5;      
             
    for (int i = 0; i < sensorRange ;i++){                          
        if(sensor.FrontExtend < sensorRange) {                         
            sensor.GetActionWithName("IncreaseFront").Apply(sensor);                          
        }                       
                               
        if(sensor.BackExtend < reach) {                             
            sensor.GetActionWithName("IncreaseBack").Apply(sensor);                              
        }                        
                            
    }        
    
        if(useGrinders){    
                if(!sensor.DetectSmallShips ){                         
                        sensor.GetActionWithName( "Detect Small Ships" ).Apply( sensor);                         
                }                         
                if(!sensor.DetectLargeShips){                         
                        sensor.GetActionWithName( "Detect Large Ships" ).Apply( sensor);                         
                }                         
                if(!sensor.DetectStations){                         
                        sensor.GetActionWithName( "Detect Stations" ).Apply( sensor);                         
                }    
                //DO NOT DETECT YOUR OWN SHIPS    
                if(sensor.DetectOwner ){                         
                        sensor.GetActionWithName( "Detect Owner" ).Apply( sensor);                         
                }      
        } else {    
                if(!sensor.DetectAsteroids){                           
                        sensor.GetActionWithName( "Detect Asteroids" ).Apply( sensor);                         
                }                           
    }     
}   
public Vector3D GPStoVector (String GPS){   
    String[] parse = GPS.Split(':');              
    Vector3D Vector = new Vector3D(Convert.ToDouble(parse[2]), Convert.ToDouble(parse[3]),Convert.ToDouble( parse[4]));   
    return Vector;   
}   
public string VectorToGPS (Vector3D Vector, String GPSname){   
    double VectorX = Vector.GetDim(0);   
    double VectorY = Vector.GetDim(1);   
    double VectorZ = Vector.GetDim(2);   
    string GPS = ( "GPS:" + GPSname + ":" + VectorX.ToString() + ":" + VectorY.ToString() + ":" + VectorZ.ToString() + ":");   
    return GPS;   
}   
void MemorySave(){   
    var lcd = GridTerminalSystem.GetBlockWithName("AI_MEMORY") as IMyTextPanel;   
    	if(lcd != null){  
        		string homeGPS = VectorToGPS(home, "Home");   
		        string align1GPS = VectorToGPS(alignment1, "Alignment1");   
        		string align2GPS = VectorToGPS(alignment2, "Alignment2");   
		        string arrivalGPS = VectorToGPS(arrival, "Arrival");   
		        string destinationGPS = VectorToGPS(destination, "Destination");   
		        string asteroidGPS = VectorToGPS(asteroid, "Asteroid");   
        		string lastposGPS = VectorToGPS(lastPosition, "Last Position");   
        		string DisplayContent =( homeGPS + "\n" + align1GPS + "\n" + align2GPS + "\n" + arrivalGPS + "\n" + destinationGPS + "\n" + asteroidGPS + "\n" + lastposGPS);   
        		string PrivateContent =(error.ToString() + "\n" + initialized.ToString() + "\n" + stopping.ToString() + "\n" + isMining.ToString() + "\n" + docking.ToString() + "\n" +    searchAsteroid.ToString() + "\n" + atHome.ToString() + "\n" + headOut.ToString() + "\n" + returnTrip.ToString() + "\n" + unDocking.ToString() + "\n" + forcedReturn.ToString() + "\n" + batteryReturn.ToString() + "\n" + useSmartMining.ToString() + "\n" + useThrowout.ToString() + "\n" + useGrinders.ToString() + "\n" + dumpGarbage.ToString() + "\n" + asteroidFound.ToString() + "\n" + finalApproach.ToString() + "\n" + executedDock1.ToString() + "\n" + executedDock2.ToString() + "\n" + executedDock3.ToString() + "\n" + parking.ToString() + "\n" + cargoLimit.ToString() + "\n" + minCharge.ToString() + "\n" + minimumThrust.ToString() + "\n" + setSpeed.ToString() + "\n" + currentSpeed.ToString() + "\n" + testCounter.ToString() + "\n" + lockCounter.ToString() + "\n" + moveCounter.ToString());   
        		lcd.WritePublicText(DisplayContent);   
        		lcd.CustomData=PrivateContent;   
        		lcd.ShowTextureOnScreen();   
        		lcd.ShowPublicTextOnScreen();   
    	}    
}  
   
void MemoryLoad(){   
    var lcd = GridTerminalSystem.GetBlockWithName("AI_MEMORY") as IMyTextPanel;   
    	string data = "";  
    	string savedsettings = "";  
    	if(lcd != null){   
    	   	 data = lcd.GetPublicText();   
        savedsettings = lcd.CustomData;   
    	}   
    if (data == ""){   
        GrabShipControl(); 
    } else{    
        GrabShipControl();    
        String[] GPSarray = data.Split('\n');    
           
        home = GPStoVector(GPSarray[0]);    
        alignment1 = GPStoVector(GPSarray[1]);    
        alignment2 = GPStoVector(GPSarray[2]);    
        arrival = GPStoVector(GPSarray[3]);    
        destination = GPStoVector(GPSarray[4]);    
        asteroid = GPStoVector(GPSarray[5]);    
        lastPosition = GPStoVector(GPSarray[6]);    
     }
     if( savedsettings == ""){
        error = false;          
        initialized = true;              
        stopping = false;              
        isMining = false;              
        docking = true;              
        searchAsteroid = false;              
        atHome = false;              
        headOut = false;              
        returnTrip = false;              
        unDocking = false;               
        forcedReturn = false;            
        batteryReturn = false;            
        useSmartMining = false;              
        useThrowout = false;    
        useGrinders = false;    
        dumpGarbage = false;              
        asteroidFound = false;             
        finalApproach = false;           
        executedDock1 = false;           
        executedDock2 = false;            
        executedDock3 = false;        
        parking = false;        
        cargoLimit = 50;            
        minCharge = 50;            
        minimumThrust = defaultMinimumThrust;              
        setSpeed = 0; //currently set speed              
        currentSpeed = 0;              
        testCounter = 0;               
        lockCounter = 0;              
        moveCounter = 0;     //How long should we remain on course   
        home = new Vector3D();   
        alignment1 = new Vector3D();   
        alignment2 = new Vector3D();   
        arrival = new Vector3D();   
        destination = new Vector3D();   
        asteroid = new Vector3D();   
        lastPosition = new Vector3D();   
        MemorySave();   
    } else{   
        String[] ShipSettings = savedsettings.Split('\n'); 
  
        error = Convert.ToBoolean(ShipSettings[0]);          
        initialized = Convert.ToBoolean(ShipSettings[1]);              
        stopping = Convert.ToBoolean(ShipSettings[2]);              
        isMining = Convert.ToBoolean(ShipSettings[3]);              
        docking = Convert.ToBoolean(ShipSettings[4]);              
        searchAsteroid = Convert.ToBoolean(ShipSettings[5]);              
        atHome = Convert.ToBoolean(ShipSettings[6]);              
        headOut = Convert.ToBoolean(ShipSettings[7]);              
        returnTrip = Convert.ToBoolean(ShipSettings[8]);              
        unDocking = Convert.ToBoolean(ShipSettings[9]);               
        forcedReturn = Convert.ToBoolean(ShipSettings[10]);            
        batteryReturn = Convert.ToBoolean(ShipSettings[11]);            
        useSmartMining = Convert.ToBoolean(ShipSettings[12]);              
        useThrowout = Convert.ToBoolean(ShipSettings[13]);    
        useGrinders = Convert.ToBoolean(ShipSettings[14]);    
        dumpGarbage = Convert.ToBoolean(ShipSettings[15]);              
        asteroidFound = Convert.ToBoolean(ShipSettings[16]);             
        finalApproach = Convert.ToBoolean(ShipSettings[17]);           
        executedDock1 = Convert.ToBoolean(ShipSettings[18]);           
        executedDock2 = Convert.ToBoolean(ShipSettings[19]);            
        executedDock3 = Convert.ToBoolean(ShipSettings[20]);        
        parking = Convert.ToBoolean(ShipSettings[21]);    
        cargoLimit = Convert.ToSingle(ShipSettings[22]);            
        minCharge = Convert.ToSingle(ShipSettings[23]);            
        minimumThrust = Convert.ToInt32(ShipSettings[24]);              
        setSpeed = Convert.ToInt32(ShipSettings[25]); //currently set speed              
        currentSpeed = Convert.ToDouble(ShipSettings[26]);              
        testCounter = Convert.ToInt32(ShipSettings[27]);               
        lockCounter = Convert.ToInt32(ShipSettings[28]);              
        moveCounter = Convert.ToInt32(ShipSettings[29]); //How long should we remain on course           
    }   
}   
   
