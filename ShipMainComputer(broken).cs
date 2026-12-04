/*
 *   R e a d m e
 *   -----------
 * Ships Main Program
 * http://steamcommunity.com/sharedfiles/filedetails/?id=423016495
 * Guide http://steamcommunity.com/sharedfiles/manageguide/?id=757765029
 * 
 * 1.186.5 fix for O2 API change
 * Version 1.185.100  hotfix for API changes
 */
// This file contains your actual script.

//Customization Options
bool runAirGenerator = true;//turn on/off Air Generator
bool runH2Generator = true;//turn on H2 Generator (temp till SE changes)
bool runShowPower = true;//shows power in LCD
bool runStopShip = true;//Turns on dampener if the ship if not piloted by pilot or remote control
bool runHangerBay2Control = false;//runs the hanger bay control with two control lights
bool runAirlocks = true;//runs the airlock control software
bool runAirPressure = true;//runs the airpressure control
bool runLandingLock = true;//runs the landing pad lock
bool runLandingLight = true;//runs the landing pad lights
bool runAutoGyro = false;//runs auto leveling in natural Gravity
bool rocketGyro = false;//false if RC bottom towards gravity, true if RC back toward gravity
bool runOrbital = false;//says ship is orbital arround natural gravity
bool runSunChaser = false;//Chase sun
bool runSolarTracking = false;//single axis solar tracking
bool runGravDrive = false;//run gravity drive in orbit.
bool runAltitude = true;//run altitude for Orbital
bool transmitStatus = true;//transmit general status
string shipStatusLCDName = "[ShipStatus]";
string shipOrbitalLCDName = "[ShipStatus]";
string timerName = "Timer Block MainComputer";
List<string> airZoneNames = new List<string> {"[HangerFloor]","[ComputerRoom]","[AftStarboard]","[MidStarLiving]","[AftMidLiving]",
"[ForeStarLiving]","[Bridge]","[DroneControlRoom]","[Bridge2]","[InnerWalk]","[MidStar]","[Top]","[Fore Under]",
"[Aft Upper]","[Aft Lower]","[Aft Under]","[Fore Lower]","[MidPort]","[Fore Upper]","[View]"};// 
List<string> airLockNames = new List<string> {"[Bridge]","[MidStar]","[Top]","[Fore Under]","[Aft Upper]","[Aft Lower]","[Aft Under]",
"[Fore Lower]","[MidPort]","[Fore Upper]"};
List<string> padNames = new List<string> {"[Lower Pad Green]","[Lower Pad Yellow]","[Lower Pad Blue]","[Lower Pad Drone]",
"[Upper Pad Green]","[Upper Pad Yellow]","[Upper Pad Blue]","[Under Drone 1]","[Under Drone 2]",
"[Under Drone 3]","[Under Drone 4]","[LargeDroneUnder]"};
List<string> solarNames = new List<string> { "[SolarArrayPort", "[SolarArrayStar]" };
List<string> whiteList = new List<string> { "MainComputer", "LCDComputer", "IndustryComputer" };
double gravityLimit = 0.3;//limit of how far down in gravity well
double targetGravity = 0.20;//target of orbit in gravity well
double altitudeLimit = -1000;//limit of how far down in gravity well
double targetAltitude = -1000;//target of orbit in gravity well
string emergencyThruster = "[EmergencyThrust]";
string gravDriveName = "[GravDrive]";
double vLimit = 90;// m/s
string orbitThruster = "[OrbitThruster]";
double heightCockpit = 100;//height of uppermost shipcontroller from landing.
string sunChaserName = "[SunChaser]";
float solarAlign = 0.04f;
float sunTurn = 0.018f;
float sunOverride = 10;

/*
update 1.182.103 WriteLCD class
update 1.172.18 Replacing obsolete code
update 1.167.04 Local grid fixes
update 1.166.07 added Lidar Range Finder
update 1.157.10 add Dictionary so program scales better on large number of zones
update 1.153.xx (added Workarround for MaxEffectiveThrust, Default altitude and landing if orbital is turn on)
update 1.149.xx 1.156.xx (Changed LCD to write twice each second. added support for orbital LCD)
update 1.149.xx 1.153.xx (added altitude based orbital systems (only works 1.153 or newer)
update 1.144.11 (completely rewrote orbital systems)
update 1.144.11 (added Orbital systems, Orbital stablity, Orbital Anti-Grav)
update 1.144.11 (add level option)
update 1.144.11 (added detection to see if world O2 is on
update 1.144.10 (Major changes, now there is 3 overall settings.  Realtime, autohardcoded and hardcoded zones)  Default autohardcoded.
update 1.144.9 (change IsPressurized() to CanPressurize) 
update 1.125.015 (fix for world start crash with solar panels)

Name Convention 
zones are defined by [name]
*/

// 
List<string> reservedNamesStatic = new List<string> { "[LCD]", "[ShipStatus]", "[EmergencyThrust]", "[SunChaser]", "[GravDrive]", "[OrbitThruster]", "" };//Names that are [name] but not airzones 
WriteLCD shipStatusLCD;
WriteLCD orbitalStatusLCD;
OutgoingMessage messageOut = new OutgoingMessage();
List<string> airZoneNamesBuild = new List<string>();
List<string> airLockNamesBuild = new List<string>();
List<string> padNamesBuild = new List<string>();
List<string> solarNamesBuild = new List<string>();
bool secondbuild = false;
int secondcount = 0;
List<IMyRadioAntenna> outRadios = new List<IMyRadioAntenna>();
int statusTime = 0;
Dictionary<string, float> solarPowerDic = new Dictionary<string, float>();
double newOrbit = 0;
double newAltitude = 0;
int solarArrayCount = 0;
Dictionary<string, List<IMyTerminalBlock>> zoneDictionary = new Dictionary<string, List<IMyTerminalBlock>>();
bool closeDoors = true;//To close doors if loss of pressure happens 
int airPressureWarning = 5;
string outsideVent = "outsideVent";
//hanger customizations 
string hangerDoorName = "Hanger";//all airlock doors touching hanger bay 
string hangerVentName = "HangerVent";//all vents to Bay 
string hangerSoundName = "Hanger";//alarm to sound 
string hangerLightsName = "Door Warning";//lights to warn that bay is depressurized or depressurizing 
string bayDoorName = "Bay Door";//Must not have in name: hanger, no zone name ie [] 
string hangerControlObject1 = "BayDepressure";// Light to say start depressurize 
string hangerControlObject2 = "BayPressure";// Light to say start pressurize 
string hangerSensorName = "Hanger";

public Program() {
    // The constructor, called only once every session and
    // always before any other method is called. Use it to
    // initialize your script. 
    //     
    // The constructor is optional and can be removed if not
    // needed.
    shipStatusLCD = new WriteLCD(this, shipStatusLCDName);
    orbitalStatusLCD = new WriteLCD(this, shipOrbitalLCDName);
    string[] cdata = Me.CustomData.Split(new char[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
    string[] parts = { "", "" };
    for (int i = 0; i < cdata.Length; ++i) {
        parts = cdata[i].Split('=');
    }
    if (Storage.Length > 0) {
        parts = Storage.Split(':');
        newOrbit = double.Parse(parts[0]);
        if (parts.Length > 1) newAltitude = double.Parse(parts[1]);
    }

    //do a first pass
    //empty old lists just in case
    GridTerminalSystem.GetBlocksOfType(outRadios, b => b.CubeGrid == Me.CubeGrid);
    ZoneConstruction();
    StartTimer(timerName);
}

public void Save() {
    // Called when the program needs to save its state. Use
    // this method to save your state to the Storage field
    // or some other means. 
    // 
    // This method is optional and can be removed if not
    // needed.
    Storage = newOrbit + ":" + newAltitude;
}

public void Main(string argument) {
    //Main Computer 
    // Arguments = "", realtime, hardcoded, autolevel, sunchaser, gravdrive, solartrack, orbit, selectorbitg

    //Initilization of variables
    // Arguments = "", realtime, hardcoded
    List<string> listAirlock;
    List<string> listAirZone;
    List<string> listPad;
    List<string> listSolar;
    if (argument == "realtime") {
        // run with reservednames and bool false
        ZoneConstruction();
        listAirlock = new List<string>(airLockNamesBuild);
        listAirZone = new List<string>(airZoneNamesBuild);
        listPad = new List<string>(padNamesBuild);
        listSolar = new List<string>(solarNamesBuild);
    } else if (argument == "hardcoded") {
        // run with hardcode and bool true
        listAirlock = new List<string>(airLockNames);
        listAirZone = new List<string>(airZoneNames);
        listPad = new List<string>(padNames);
        listSolar = new List<string>(solarNames);
    } else {
        //run with build and bool true
        if (!secondbuild && ++secondcount < 60) {
            ZoneConstruction();
            secondbuild = true;
        }
        listAirlock = new List<string>(airLockNamesBuild);
        listAirZone = new List<string>(airZoneNamesBuild);
        listPad = new List<string>(padNamesBuild);
        listSolar = new List<string>(solarNamesBuild);
    }
    //See if autolevel command given
    if (argument == "autolevel") {
        runAutoGyro = !runAutoGyro;
        return;
    }
    if (argument == "sunchaser") {
        runSunChaser = !runSunChaser;
        return;
    }
    if (argument == "orbit") {
        runOrbital = !runOrbital;
        Orbital(orbitThruster, emergencyThruster, gravDriveName, runGravDrive, 0, targetGravity, gravityLimit, vLimit, heightCockpit, false);
        return;
    }
    if (argument == "gravdrive") {
        runGravDrive = !runGravDrive;
        return;
    }
    if (argument == "orbitaltitude") {
        runAltitude = !runAltitude;
        return;
    }
    if (argument == "solartrack") {
        runSolarTracking = !runSolarTracking;
        return;
    }
    if (argument.Contains("selectorbitg")) {
        double te = 0;
        string[] pieces = argument.Split(' ');
        for (int i = 0; i < pieces.Length; ++i) {
            if (double.TryParse(pieces[i], out te)) {
                if (te < 0.5 && te >= 0) { newOrbit = te; }
            }
        }
    }
    if (argument.Contains("selectorbita")) {
        double te = 0;
        string[] pieces = argument.Split(' ');
        for (int i = 0; i < pieces.Length; ++i) {
            if (double.TryParse(pieces[i], out te)) {
                newAltitude = te;
            }
        }
    }
    //See if Oxygen or Pressurization turned off in world.
    bool worldOxygenTurnOn = WorldPressureTurnedOn();
    double normalGravity = FindGravity();
    if (!(newOrbit == 0)) { targetGravity = newOrbit; }
    if (!(newAltitude == 0)) { targetAltitude = newAltitude; }
    //Clean LCDs off 
    if (!shipStatusLCD.CleanLCD()) shipStatusLCD.LCDBuild(shipStatusLCDName);
    if (!orbitalStatusLCD.CleanLCD()) orbitalStatusLCD.LCDBuild(shipOrbitalLCDName);
    shipStatusLCD.WriteToLCD("Ship Status");
    string sameName = "Orbital Status";
    if (shipStatusLCDName == shipOrbitalLCDName) { sameName = "\n" + sameName; }
    orbitalStatusLCD.WriteToLCD(sameName);
    //WriteToLCD(Storage);
    if (!worldOxygenTurnOn) { shipStatusLCD.WriteToLCD("\nWorld O2 turned off or no vent."); }
    //Actions 
    //CheckComputers(whiteList); 
    //You got to differ Hydrogen and Oxygen tanks by their SubtypeId.
    if (runAirGenerator) { AirTank(40, 60); }//turn on at 40%, turn off at 60% 
    if (runH2Generator) { H2Tank(90, 100); }
    if (runShowPower) { ShowPowerInLCD(); }
    if (runStopShip) { StopShipIfNotPiloted(); }
    if (runAutoGyro) {
        if (rocketGyro) { GyroMain("Rocket"); } else { GyroMain(""); }
    }
    if (runHangerBay2Control && worldOxygenTurnOn) {
        HangerBayControls2(hangerDoorName, hangerVentName, hangerSoundName, hangerLightsName,
bayDoorName, hangerControlObject1, hangerControlObject2, hangerSensorName, airPressureWarning, outsideVent, true);
    }
    if (runAirlocks && worldOxygenTurnOn) { AirlockControls(listAirlock, closeDoors, airPressureWarning, outsideVent, hangerVentName); }
    if (runAirPressure && worldOxygenTurnOn) { AirPressure(listAirZone, closeDoors, airPressureWarning); }
    if (runLandingLock) { LandingPadLock(listPad); }
    if (runLandingLight) { LandingPadLights(listPad); }
    if (runOrbital && !runAltitude) { Orbital(orbitThruster, emergencyThruster, gravDriveName, runGravDrive, normalGravity, targetGravity, gravityLimit, vLimit, heightCockpit, false); }
    if (runOrbital && runAltitude) { Orbital(orbitThruster, emergencyThruster, gravDriveName, runGravDrive, normalGravity, targetAltitude, altitudeLimit, vLimit, heightCockpit, true); }
    if (runSunChaser) { SunChaser(sunChaserName, sunTurn, sunOverride); }
    if (runSolarTracking) { SolarPanelTracking(listSolar, solarAlign); }
    if (transmitStatus) {
        if (++statusTime > 300) {
            statusTime = 0;
            for (int i = 0; i < outRadios.Count; ++i) {
                if (!outRadios[i].IsFunctional) {
                    GridTerminalSystem.GetBlocksOfType(outRadios, b => b.CubeGrid == Me.CubeGrid);
                    break;
                }
            }
            string current;
            string max;
            string percent = GetPowerOutput(out current, out max);
            messageOut.LowPriority(outRadios, "anyone", Me.CubeGrid.DisplayName, "",
                $"Status: Power {percent}%, Current {current}W, Max {max}W\nStatus: O2 {GetAirTankFill()}, H2 {GetHydrogenTankFill()}",
                MyTransmitTarget.Owned, true, ';');
        }
    }
    if (!shipStatusLCD.FlushToLCD()) shipStatusLCD.LCDBuild(shipStatusLCDName);
    if (!orbitalStatusLCD.FlushToLCD()) orbitalStatusLCD.LCDBuild(shipOrbitalLCDName);
    messageOut.SendMessages();
    StartTimer(timerName);
}//main

void AirlockControls(List<string> zoneList, bool closeDoors, int airPressureWarning, string outsideVent, string hangerVent) {
    var percentFull = GetAirTankFill();
    var hangerVentsOff = HangerVentsDepressurizeOn(hangerVent);
    var hangerPressurized = HangerVentsPressurizeable(hangerVent);
    var outsidePressure = OutsideOxygenPressure(outsideVent);
    //search for first vent, control light and control light turned off 
    var lights = new List<IMyInteriorLight>();
    var doors = new List<IMyDoor>();
    var outsideDoors = new List<IMyDoor>();
    var hangerDoors = new List<IMyDoor>();
    var insideDoors = new List<IMyDoor>();
    var vents = new List<IMyAirVent>();
    var shortList = new List<IMyTerminalBlock>();
    for (int i = 0; i < zoneList.Count; ++i) {
        lights.Clear();
        doors.Clear();
        outsideDoors.Clear();
        hangerDoors.Clear();
        insideDoors.Clear();
        vents.Clear();
        bool toBreakOut = true;
        if (zoneDictionary.TryGetValue(zoneList[i], out shortList)) {
            for (int j = 0; j < shortList.Count; ++j) {
                if (shortList[j] is IMyDoor) {
                    if (shortList[j].CustomName.Contains("Outer")) outsideDoors.Add((IMyDoor)shortList[j]);
                    else if (shortList[j].CustomName.Contains("Hanger")) hangerDoors.Add((IMyDoor)shortList[j]);
                    else if (shortList[j].CustomName.Contains("Inner")) insideDoors.Add((IMyDoor)shortList[j]);
                } else if (shortList[j] is IMyAirVent) vents.Add((IMyAirVent)shortList[j]);
                else if (shortList[j] is IMyInteriorLight) lights.Add((IMyInteriorLight)shortList[j]);
            }
        }
        //now have list of lights, doors and vents 
        //if no vents go to next name(zone) (next loop iteration) 
        if (vents.Count == 0 || lights.Count == 0) { continue; }
        //at least one vent, one light exists 
        for (int k = 0; k < lights.Count; ++k) {
            if (lights[k].CustomName.Contains("Control") && !lights[k].Enabled) { toBreakOut = false; }//if 
        }
        // if there is no control light or control light is on break out to next name (next loop iteration) 
        if (toBreakOut) { continue; }
        //at this point there is a vent, a control light and that light is turned off. 
        //get tempPercentFull to find out the pressure.  be 0-100 
        float tempPercentFull = vents[0].GetOxygenLevel() * 100;
        bool depressurizeOn = vents[0].Depressurize;
        //tempPercentFull = room air, 
        //percentfull = air tanks 
        //hangerVented = hanger vents turned to depressure 
        //========================= 
        if (outsideDoors.Count > 0 && insideDoors.Count > 0 && hangerDoors.Count == 0) {
            //Inside-Outside 
            //Planetside special case 
            //vent on, Oxygen outside above airPressureWarning 
            if (!depressurizeOn && outsidePressure > airPressureWarning) {
                TurnOnDoors(insideDoors);
                TurnOnDoors(outsideDoors);
                OpenDoors(insideDoors);
                OpenDoors(outsideDoors);
                ControlLightOn(lights);
                shipStatusLCD.WriteToLCD($"\n{zoneList[i]} is opening to planetside");
                continue;
            }

            //Inside-Outside 
            //vent on, outside door off = start depressurization 
            //shares state with hanger-outside 
            if (!depressurizeOn && !outsideDoors[0].Enabled && insideDoors[0].Enabled) {
                TurnVentsDepressurize(vents);
                CloseDoors(insideDoors);
                shipStatusLCD.WriteToLCD($"\n{zoneList[i]} is starting depressurization");
                continue;
            }

            //Inside-Outside 
            //Vent off, Outside door off, Tank not full, vent 0 pressure = change doors, turn on light 
            //shares state with hanger-outside 
            if (depressurizeOn && !outsideDoors[0].Enabled && !(percentFull == 100) && tempPercentFull == 0) {
                //Inside off, outside on, outside open, light on 
                TurnOffDoors(insideDoors);
                TurnOnDoors(outsideDoors);
                OpenDoors(outsideDoors);
                ControlLightOn(lights);
                shipStatusLCD.WriteToLCD($"\n{zoneList[i]} is done depressurizing");
                continue;
            }// 

            //Inside-Outside 
            //vent off, outside door off, tank full = change doors which will dump air, turn on light 
            //shares state with hanger-outside 
            if (depressurizeOn && !outsideDoors[0].Enabled && percentFull == 100) {
                //Inside off, outside on, outside open, light on 
                TurnOffDoors(insideDoors);
                TurnOnDoors(outsideDoors);
                OpenDoors(outsideDoors);
                ControlLightOn(lights);
                shipStatusLCD.WriteToLCD($"\n{zoneList[i]} is unable to depressurize, forcing doors open");
                continue;
            }

            //Inside-Outside 
            //Vent off, inside door off = start pressurization 
            //shares state with hanger-inside 
            if (depressurizeOn && !insideDoors[0].Enabled && outsideDoors[0].Enabled) {
                TurnVentsPressurize(vents);
                CloseDoors(outsideDoors);
                shipStatusLCD.WriteToLCD($"\n{zoneList[i]} is starting pressurization");
                continue;
            }

            //Inside-Outside 
            //Vent on, inside door off, Pressure > airpressurewarning = change doors, turn on light 
            //shares state with hanger-outside 
            if (!depressurizeOn && !insideDoors[0].Enabled && tempPercentFull > airPressureWarning) {
                //outside off, inside on, inside open, light on 
                TurnOffDoors(outsideDoors);
                TurnOnDoors(insideDoors);
                OpenDoors(insideDoors);
                ControlLightOn(lights);
                shipStatusLCD.WriteToLCD($"\n{zoneList[i]} is done pressurizing");
                continue;
            }

            //Inside-Outside 
            //vent on, inside door off, tank empty (or no tanks) = change doors which may shut because of airpresure program, turn on light 
            //shares state with hanger-outside 
            if (!depressurizeOn && !insideDoors[0].Enabled && percentFull == 0) {
                TurnOffDoors(outsideDoors);
                TurnOnDoors(insideDoors);
                OpenDoors(insideDoors);
                ControlLightOn(lights);
                shipStatusLCD.WriteToLCD($"\n{zoneList[i]} is unable to pressurize.  Forcing doors open");
                continue;
            }

            //Inside-Outside 
            //vent on, state unknown = if outside closed turn it off else turn all doors on and close all doors 
            //must account for state change that is not stable yet.  ie vent on, inside door closed/off 
            if (!depressurizeOn && insideDoors[0].Enabled && outsideDoors[0].Enabled) {
                if (outsideDoors[0].Status == DoorStatus.Closed) {
                    TurnOffDoors(outsideDoors);
                    shipStatusLCD.WriteToLCD($"\n{zoneList[i]} is unknown state.  Outside door closed, turning it off");
                    continue;
                } else {
                    CloseDoors(doors);
                    shipStatusLCD.WriteToLCD($"\n{zoneList[i]} is unknown state.  Closing all doors");
                    continue;
                }
            }

            //Inside-Outside 
            //vent off, state unknown = if inside closed turn it off else turn all doors on and close all doors 
            //must account for state change that is not stable yet.  ie vent off, outside door closed/off 
            if (depressurizeOn && insideDoors[0].Enabled && outsideDoors[0].Enabled) {
                if (insideDoors[0].Status == DoorStatus.Closed) {
                    TurnOffDoors(insideDoors);
                    shipStatusLCD.WriteToLCD("\n{zoneList[i]} is unknown state.  Inside door closed, turning it off");
                    continue;
                } else {
                    CloseDoors(doors);
                    shipStatusLCD.WriteToLCD($"\n{zoneList[i]} is unknown state.  Closing all doors");
                    continue;
                }
            }

            shipStatusLCD.WriteToLCD($"\n{zoneList[i]} is in state of change");
            continue;
        }//if Inside-Outside 
         //============================= 
        if (outsideDoors.Count > 0 && insideDoors.Count == 0 && hangerDoors.Count > 0) {
            //Hanger-Outside 
            //EMERGENCY Main hanger set to depressure and both doors open 
            //Airpressure catches this 
            if (hangerVentsOff && outsideDoors[0].Status == DoorStatus.Open && hangerDoors[0].Status == DoorStatus.Open) {
                CloseDoorsEmergency(doors, true);
                shipStatusLCD.WriteToLCD($"\n{zoneList[i]} slamming doors shut");
                continue;
            }

            //Hanger-Outside 
            //Planetside special case 
            //vent on, Oxygen outside above airPressureWarning 
            if (!depressurizeOn && outsidePressure > airPressureWarning) {
                TurnOnDoors(hangerDoors);
                TurnOnDoors(outsideDoors);
                OpenDoors(hangerDoors);
                OpenDoors(outsideDoors);
                ControlLightOn(lights);
                shipStatusLCD.WriteToLCD($"\n{zoneList[i]} is opening to planetside");
                continue;
            }

            //Hanger-Outside 
            //vent on, outside door off = Start depressurization 
            if (!depressurizeOn && !outsideDoors[0].Enabled) {
                TurnVentsDepressurize(vents);
                CloseDoors(hangerDoors);
                shipStatusLCD.WriteToLCD($"\n{zoneList[i]} is starting depressurization");
                continue;
            }

            //Hanger-Outside 
            //Vent off, Outside door off, Tank not full, vent 0 pressure = change doors, turn on light 
            //shares state with inside-outside 
            if (depressurizeOn && !outsideDoors[0].Enabled && !(percentFull == 100) && tempPercentFull == 0) {
                //Inside off, outside on, outside open, light on 
                TurnOffDoors(hangerDoors);
                TurnOnDoors(outsideDoors);
                OpenDoors(outsideDoors);
                ControlLightOn(lights);
                shipStatusLCD.WriteToLCD($"\n{zoneList[i]} is done depressurizing");
                continue;
            }

            //Hanger-Outside 
            //vent off, outside door off, tank full = change doors which will dump air, turn on light 
            //shares state with inside-outside 
            if (depressurizeOn && !outsideDoors[0].Enabled && percentFull == 100) {
                //Inside off, outside on, outside open, light on 
                TurnOffDoors(hangerDoors);
                TurnOnDoors(outsideDoors);
                OpenDoors(outsideDoors);
                ControlLightOn(lights);
                shipStatusLCD.WriteToLCD($"\n{zoneList[i]} is unable to depressurize, forcing doors open");
                continue;
            }

            //Hanger-Outside 
            //Vent off, hanger door off, hanger vent on= start pressurization 
            //shares state with hanger-inside, !!warning different state  depressuring vs deppressurized 
            if (depressurizeOn && !hangerDoors[0].Enabled && !hangerVentsOff) {
                //vent on, outside door close 
                TurnVentsPressurize(vents);
                CloseDoors(outsideDoors);
                shipStatusLCD.WriteToLCD($"\n{zoneList[i]} is starting pressurization.");
                continue;
            }

            //Hanger-Outside 
            //Vent off, hanger door off, hanger depressurized = flip doors 
            //opening both sets of doors assumes hanger repressurization will close hanger facing doors 
            if (depressurizeOn && !hangerDoors[0].Enabled && !hangerPressurized) {
                CloseDoors(outsideDoors);
                TurnOnDoors(insideDoors);
                OpenDoors(insideDoors);
                ControlLightOn(lights);
                shipStatusLCD.WriteToLCD($"\n{zoneList[i]} is opening to depressurized hanger bay.");
                continue;
            }

            //Hanger-Outside 
            //Vent off, hanger door off, hanger vents off,hanger pressurized = force doors 
            //opening both sets of doors assumes hanger repressurization will close hanger facing doors 
            if (depressurizeOn && !hangerDoors[0].Enabled && hangerVentsOff && !hangerPressurized) {
                CloseDoors(outsideDoors);
                TurnOnDoors(insideDoors);
                OpenDoors(insideDoors);
                ControlLightOn(lights);
                shipStatusLCD.WriteToLCD($"\n{zoneList[i]} is opening to partly pressurized hanger bay.");
                continue;
            }

            //Hanger-Outside 
            //Vent on, hanger door off, Pressure > airpressurewarning = change doors, turn on light 
            //shares state with inside-outside 
            if (!depressurizeOn && !hangerDoors[0].Enabled && tempPercentFull > airPressureWarning) {
                //outside off, hanger on, hanger open, light on 
                TurnOffDoors(outsideDoors);
                TurnOnDoors(hangerDoors);
                OpenDoors(hangerDoors);
                ControlLightOn(lights);
                shipStatusLCD.WriteToLCD($"\n{zoneList[i]} is done pressurizing.");
                continue;
            }

            //Hanger-Outside 
            //vent on, hanger door off, tank empty (or no tanks) = change doors which may shut because of airpresure program, turn on light 
            //shares state with inside-outside 
            if (!depressurizeOn && !hangerDoors[0].Enabled && percentFull == 0) {
                //outside off, hanger on, hanger open, light on 
                TurnOffDoors(outsideDoors);
                TurnOnDoors(hangerDoors);
                OpenDoors(hangerDoors);
                ControlLightOn(lights);
                shipStatusLCD.WriteToLCD($"\n{zoneList[i]} is unable to pressurize.  Forcing doors open.");
                continue;
            }

            //Hanger-Outside 
            //vent off, hanger off, outside on, hangervent off, pressure < warning 
            if (depressurizeOn && outsideDoors[0].Enabled && !hangerDoors[0].Enabled && hangerVentsOff && tempPercentFull < airPressureWarning) {
                //hanger on, outside off, hanger open, light on 
                CloseDoors(hangerDoors);
                TurnOffDoors(outsideDoors);
                TurnOnDoors(hangerDoors);
                OpenDoors(hangerDoors);
                ControlLightOn(lights);
                shipStatusLCD.WriteToLCD($"\n{zoneList[i]} is switching doors");
                continue;
            }

            //Hanger-Outside 
            //vent on, state unknown = if outside closed turn it off else turn all doors on and close all doors 
            if (!depressurizeOn && ((hangerDoors[0].Enabled && outsideDoors[0].Enabled) ||
                         (!hangerDoors[0].Enabled && !outsideDoors[0].Enabled))) {
                if (outsideDoors[0].Status == DoorStatus.Closed) {
                    TurnOffDoors(outsideDoors);
                    shipStatusLCD.WriteToLCD($"\n{zoneList[i]} is unknown state.  Outside door closed, turning it off.");
                    continue;
                } else {
                    CloseDoorsEmergency(doors, true);
                    shipStatusLCD.WriteToLCD($"\n{zoneList[i]} is unknown state.  Closing all doors.");
                    continue;
                }
            }

            //Hanger-Outside 
            //vent off, state unknown = if inside closed turn it off else turn all doors on and close all doors 
            if (depressurizeOn && ((hangerDoors[0].Enabled && outsideDoors[0].Enabled) ||
                    (!hangerDoors[0].Enabled && !outsideDoors[0].Enabled))) {
                if (hangerDoors[0].Status == DoorStatus.Closed) {
                    TurnOffDoors(hangerDoors);
                    shipStatusLCD.WriteToLCD($"\n{zoneList[i]} is unknown state.  Hanger door closed, turning it off.");
                    continue;
                } else {
                    CloseDoorsEmergency(doors, true);
                    shipStatusLCD.WriteToLCD($"\n{zoneList[i]} is unknown state.  Closing all doors.");
                    continue;
                }
            }
            shipStatusLCD.WriteToLCD($"\n{zoneList[i]} is in a state of change.");
            continue;

        }//if Hanger-Outside 

        //=========================== 
        if (outsideDoors.Count == 0 && insideDoors.Count > 0 && hangerDoors.Count > 0) {

            //Hanger-Inside 
            //vent on, hanger vent on = special case turn on and open all doors, turn on light 
            if (!depressurizeOn && !hangerVentsOff && hangerPressurized) {
                TurnOnDoors(insideDoors);
                TurnOnDoors(hangerDoors);
                OpenDoors(insideDoors);
                OpenDoors(hangerDoors);
                ControlLightOn(lights);
                shipStatusLCD.WriteToLCD($"\n{zoneList[i]} is opening both doors to pressurized hanger bay.");
                continue;
            }

            //Hanger-Inside 
            //Planetside special case 
            //vent on, Oxygen outside above airPressureWarning 
            if (!depressurizeOn && !hangerVentsOff && outsidePressure > airPressureWarning) {
                TurnOnDoors(insideDoors);
                TurnOnDoors(hangerDoors);
                OpenDoors(insideDoors);
                OpenDoors(hangerDoors);
                ControlLightOn(lights);
                shipStatusLCD.WriteToLCD($"\n{zoneList[i]} is opening both doors to hanger bay (planetside)");
                continue;
            }


            //Hanger-Inside 
            //vent on, hanger off, hanger vent off = start depressurization 
            if (!depressurizeOn && !hangerDoors[0].Enabled && hangerVentsOff) {
                //vents off, inner door close 
                TurnVentsDepressurize(vents);
                CloseDoors(insideDoors);
                shipStatusLCD.WriteToLCD($"\n{zoneList[i]} is starting depressurization");
                continue;
            }

            //Hanger-Inside 
            //vent off, hanger off, hanger vent off, Tank not full, vent 0 pressure = change doors, turn on light 
            //shares state with Hanger-outside  !!warning different state  depressuring vs deppressurized 
            if (depressurizeOn && !hangerDoors[0].Enabled && hangerVentsOff && !(percentFull == 100) && tempPercentFull == 0) {
                TurnOffDoors(insideDoors);
                TurnOnDoors(hangerDoors);
                OpenDoors(hangerDoors);
                ControlLightOn(lights);
                shipStatusLCD.WriteToLCD($"\n{zoneList[i]} is done depressurizing");
                continue;
            }

            //Hanger-Inside 
            //vent off, hanger off, hanger vent off, tank full = change doors which will dump air, turn on light 
            if (depressurizeOn && !hangerDoors[0].Enabled && hangerVentsOff & percentFull == 100) {
                //inside off, hanger on, hanger open, light on 
                TurnOffDoors(insideDoors);
                TurnOnDoors(hangerDoors);
                OpenDoors(hangerDoors);
                ControlLightOn(lights);
                shipStatusLCD.WriteToLCD($"\n{zoneList[i]} is unable to depressurize, forcing doors open");
                continue;
            }

            //Hanger-Inside 
            //Vent off, inside door off = start pressurization 
            //shares state with inside-outside 
            if (depressurizeOn && !insideDoors[0].Enabled) {
                //vent on, hanger close 
                TurnVentsPressurize(vents);
                CloseDoors(hangerDoors);
                shipStatusLCD.WriteToLCD($"\n{zoneList[i]} is staring pressurization.");
                continue;
            }

            //Hanger-Inside 
            //Vent on, inside door off, Pressure > airpressurewarning = change doors, turn on light 
            if (!depressurizeOn && !insideDoors[0].Enabled && tempPercentFull > airPressureWarning) {
                //hanger off, inside on and open, light on 
                TurnOffDoors(hangerDoors);
                TurnOnDoors(insideDoors);
                OpenDoors(insideDoors);
                ControlLightOn(lights);
                shipStatusLCD.WriteToLCD($"\n{zoneList[i]} is done pressurizing");
                continue;
            }

            //Hanger-Inside 
            //vent on, inside door off, tank empty (or no tanks) = change doors which may shut because of airpresure program, turn on light 
            if (!depressurizeOn && !insideDoors[0].Enabled && percentFull == 0) {
                //hanger off, inside on, inside open, light on 
                TurnOffDoors(hangerDoors);
                TurnOnDoors(insideDoors);
                OpenDoors(insideDoors);
                ControlLightOn(lights);
                shipStatusLCD.WriteToLCD($"\n{zoneList[i]} is unable to pressurize.  Forcing doors open.");
                continue;
            }

            //Hanger-Inside 
            //vent on, state unknown = if outside closed turn it off else turn all doors on and close all doors 
            if (!depressurizeOn && ((hangerDoors[0].Enabled && insideDoors[0].Enabled) ||
                         (!hangerDoors[0].Enabled && !insideDoors[0].Enabled))) {
                if (hangerDoors[0].Status == DoorStatus.Closed) {
                    TurnOffDoors(hangerDoors);
                    shipStatusLCD.WriteToLCD($"\n{zoneList[i]} is unknown state.  Hanger door closed, turning it off.");
                    continue;
                } else {
                    CloseDoorsEmergency(doors, true);
                    shipStatusLCD.WriteToLCD($"\n{zoneList[i]} is unknown state.  Closing all doors.");
                    continue;
                }
            }

            //Hanger-Inside 
            //vent off, state unknown = if inside closed turn it off else turn all doors on and close all doors 
            if (!depressurizeOn && ((hangerDoors[0].Enabled && insideDoors[0].Enabled) ||
                         (!hangerDoors[0].Enabled && !insideDoors[0].Enabled))) {
                if (hangerDoors[0].Status == DoorStatus.Closed) {
                    TurnOffDoors(insideDoors);
                    shipStatusLCD.WriteToLCD($"\n{zoneList[i]} is unknown state.  Inside door closed, turning it off.");
                    continue;
                } else {
                    CloseDoorsEmergency(doors, true);
                    shipStatusLCD.WriteToLCD($"\n{zoneList[i]} is unknown state.  Closing all doors.");
                    continue;
                }
            }

        }//if hanger-inner 
        shipStatusLCD.WriteToLCD($"\n{zoneList[i]} is unknown airlock configuration.");
    }
}

void AirPressure(List<string> zoneList, bool closeDoors, int airPressureWarning) {
    //now have a list of zones 
    //Search for first airvent in ZoneList and see if pressurized 
    var lights = new List<IMyInteriorLight>();
    var doors = new List<IMyDoor>();
    var vents = new List<IMyAirVent>();
    var shortList = new List<IMyTerminalBlock>();
    float ventAir;
    for (int i = 0; i < zoneList.Count; ++i) {
        lights.Clear();
        doors.Clear();
        vents.Clear();
        //get list of vents, lights and doors with zone name 
        if (zoneDictionary.TryGetValue(zoneList[i], out shortList)) {
            for (int j = 0; j < shortList.Count; ++j) {
                if (shortList[j] is IMyInteriorLight) lights.Add((IMyInteriorLight)shortList[j]);
                else if (shortList[j] is IMyDoor) doors.Add((IMyDoor)shortList[j]);
                else if (shortList[j] is IMyAirVent) vents.Add((IMyAirVent)shortList[j]);
            }
        } else continue;
        //now have lists of vents, lights, doors of name[zonelist] 
        //if no vents go to next name (next loop iteration) 
        if (vents.Count == 0) {
            continue;
        }
        //at least one vent at this point 
        //find air % 
        ventAir = vents[0].GetOxygenLevel() * 100;
        if (ventAir != 100) {//not fully pressurized 
            shipStatusLCD.WriteToLCD($"\nZone {zoneList[i]}  {ventAir}%");
        }
        if (!vents[0].CanPressurize) {//should mean open to space 
            shipStatusLCD.WriteToLCD($"\nZone {zoneList[i]} appears open to space.");
        }
        if (ventAir > airPressureWarning) {//above warning limit 
            if (lights.Count > 0) {
                WhiteLight(lights);
            }
        } else {//below warning limit 
            if (lights.Count > 0) {
                RedLight(lights);
            }
            //autoclose doors if set in settings and vent is not set to depressurize 
            if (closeDoors && doors.Count > 0 && !vents[0].Depressurize) {
                CloseDoorsEmergency(doors, false);
                continue;
            }
            //Special Case hanger-outside airlock with vent off and both doors open 
            var shortDoorOutside = new List<IMyDoor>();
            var shortDoorHanger = new List<IMyDoor>();
            var shortDoorInside = new List<IMyDoor>();
            for (int j = 0; j < doors.Count; ++j) {
                if (doors[j].CustomName.Contains("Outer")) {
                    shortDoorOutside.Add(doors[j]);
                } else if (doors[j].CustomName.Contains("Hanger")) {
                    shortDoorHanger.Add(doors[j]);
                } else if (doors[j].CustomName.Contains("Inner")) {
                    shortDoorInside.Add(doors[j]);
                }
            }
            if (vents[0].Depressurize && shortDoorOutside.Count > 0 && shortDoorHanger.Count > 0) {
                if (shortDoorOutside[0].Status == DoorStatus.Open && shortDoorHanger[0].Status == DoorStatus.Open) {
                    //Depressurize on and both doors open  if hanger set to presurize this will cause a blowout 
                    //forcing all doors on this zone close 
                    CloseDoorsEmergency(doors, true);
                    shipStatusLCD.WriteToLCD($"\nZone {zoneList[i]} blow out possible, slamming doors.");
                }
            }
            if (vents[0].Depressurize && shortDoorOutside.Count > 0 && shortDoorInside.Count > 0) {
                if (shortDoorOutside[0].Status == DoorStatus.Open && shortDoorInside[0].Status == DoorStatus.Open) {
                    //Depressurize on and both doors open this will cause a blowout 
                    //forcing all doors on this zone close 
                    CloseDoorsEmergency(doors, true);
                    shipStatusLCD.WriteToLCD($"\nZone {zoneList[i]} blow out possible, slamming doors.");
                }
            }
        }
    }
}

void AirTank(int turnOn, int turnOff) {
    var percentFull = GetAirTankFill();
    //Get Oxygen Generators 
    var oxygenGenerators = new List<IMyGasGenerator>();
    var oxygenFarms = new List<IMyOxygenFarm>();
    GridTerminalSystem.GetBlocksOfType(oxygenGenerators);
    GridTerminalSystem.GetBlocksOfType(oxygenFarms);
    bool writtenAnything = false;
    if (percentFull >= turnOff) {
        for (int i = 0; i < oxygenGenerators.Count; ++i) {
            oxygenGenerators[i].Enabled = false;
        }
        for (int i = 0; i < oxygenFarms.Count; ++i) {
            oxygenFarms[i].ApplyAction("OnOff_Off");
        }
        writtenAnything = true;
        shipStatusLCD.WriteToLCD($"\nOxygen generators off.  Tanks at {percentFull}%");
    }
    if (percentFull <= turnOn) {
        for (int i = 0; i < oxygenGenerators.Count; ++i) {
            oxygenGenerators[i].Enabled = true;
        }
        for (int i = 0; i < oxygenFarms.Count; ++i) {
            oxygenFarms[i].ApplyAction("OnOff_On");
        }
        writtenAnything = true;
        shipStatusLCD.WriteToLCD($"\nOxygen generators on.  Tanks at {percentFull}%");
    }
    if (!writtenAnything) {
        shipStatusLCD.WriteToLCD($"\n Air Tanks at {percentFull}%");
    }
}

bool BatteryHasCapacityRemaining(IMyTerminalBlock block) {
    return ((IMyBatteryBlock)block).HasCapacityRemaining;
}

bool BatteryNotRecharging(IMyTerminalBlock block) {
    return !((IMyBatteryBlock)block).IsCharging;
}

bool BatteryRecharging(IMyTerminalBlock block) {
    return ((IMyBatteryBlock)block).IsCharging;
}

bool BlockOn(IMyTerminalBlock block) {
    var builder = new StringBuilder();
    block.GetActionWithName("OnOff_On").WriteValue(block, builder);
    return builder.ToString() == "On";
}

void CheckComputers(List<string> whiteList) {
    var computers = new List<IMyProgrammableBlock>();
    GridTerminalSystem.GetBlocksOfType(computers);
    for (int i = 0; i < computers.Count; ++i) {
        bool onList = false;
        for (int j = 0; j < whiteList.Count; ++j) {
            if (computers[i].CustomName == whiteList[j]) {
                onList = true;
                break;
            }
        }
        if (!onList) {
            computers[i].Enabled = false;
            shipStatusLCD.WriteToLCD($"\nComputer {computers[i].CustomName} was not on whitelist.");
        }
    }
}

void CloseDoors(List<IMyDoor> doors) {
    for (int i = 0; i < doors.Count; ++i) {
        doors[i].CloseDoor();
    }
}

void CloseDoorsEmergency(List<IMyDoor> doors, bool toOverride) {
    //Will turn on doors that do not have airlock in their name and then close them 
    //if override is true turn on all doors 
    for (int i = 0; i < doors.Count; ++i) {
        if (toOverride || !doors[i].CustomName.Contains("Airlock")) {
            doors[i].Enabled = true;
        }
        doors[i].CloseDoor();
    }
}

void ControlLightOn(List<IMyInteriorLight> lights) {
    for (int k = 0; k < lights.Count; ++k) {
        if (lights[k].CustomName.Contains("Control")) {
            lights[k].Enabled = true;
        }
    }
}

string DisplayLargeNumber(float number) {
    string powerValue = " kMGTPEZY";
    float result = number;
    int ordinal = 0;
    while (ordinal < powerValue.Length && result >= 1000) {
        result /= 1000;
        ordinal++;
    }
    string resultString = Math.Round(result, 1, MidpointRounding.AwayFromZero).ToString();
    if (ordinal > 0) {
        resultString += " " + powerValue[ordinal];
    }
    return resultString;
}

double FindGravity() {
    var shipControl = new List<IMyShipController>();
    GridTerminalSystem.GetBlocksOfType(shipControl, b => b.CubeGrid == Me.CubeGrid);
    if (shipControl.Count < 1) { return 0; }
    return shipControl[0].GetNaturalGravity().Length() / 9.81;
}

float GetAirTankFill() {
    var airTanks = new List<IMyGasTank>();
    GridTerminalSystem.GetBlocksOfType(airTanks);
    int airTanksCount = 0;
    //get percent in tanks 
    float percentFull = 0;
    for (int i = 0; i < airTanks.Count; ++i) {
        MyResourceSinkComponent sink;
        airTanks[i].Components.TryGet<MyResourceSinkComponent>(out sink);
        var list = sink.AcceptedResources;
        bool hasO2 = false;
        for (int j = 0; j < list.Count; ++j) {
            hasO2 = list[j].SubtypeId.ToString() == "Oxygen";
            if (hasO2) { break; }
        }
        if (hasO2) {
            percentFull += (float)((IMyGasTank)airTanks[i]).FilledRatio * 100;
            ++airTanksCount;
        }
    }
    percentFull /= airTanksCount;
    return percentFull;
}

float GetHydrogenTankFill() {
    var airTanks = new List<IMyGasTank>();
    GridTerminalSystem.GetBlocksOfType(airTanks);
    int airTanksCount = 0;
    //get percent in tanks 
    float percentFull = 0;
    for (int i = 0; i < airTanks.Count; ++i) {
        MyResourceSinkComponent sink;
        airTanks[i].Components.TryGet<MyResourceSinkComponent>(out sink);
        var list = sink.AcceptedResources;
        bool hasH2 = false;
        for (int j = 0; j < list.Count; ++j) {
            hasH2 = list[j].SubtypeId.ToString() == "Hydrogen";
            if (hasH2) { break; }
        }
        if (hasH2) {
            percentFull += (float) ((IMyGasTank)airTanks[i]).FilledRatio * 100;
            ++airTanksCount;
        }
    }
    percentFull /= airTanksCount;
    return percentFull;
}

List<float> GetDetailedNumbers(IMyTerminalBlock block) {
    //returns list of numbers from detailed info 
    //power production 
    //battery max output [0], max input [1], max stored [2], current input [3], current output [4], stored [5] 
    //reactor max output [0], current output [1] 
    //solar panel max output[0], current output [1] 
    //power usage 
    //Antenna current [0] 
    //airvent max [0] 
    //beacon current [0] 
    List<float> results = new List<float>();
    string[] detailedInfoLines = block.DetailedInfo.Split('\n');
    string tempstring = "";

    //now walk though list 
    for (int i = 0; i < detailedInfoLines.Length; ++i) {
        string[] lineParts = detailedInfoLines[i].Split(':');
        if (lineParts.Length < 2) {
            lineParts = detailedInfoLines[i].Split('r');
        }
        if (lineParts.Length < 2) {
            tempstring = lineParts[0];
        } else {
            tempstring = lineParts[1];
        }
        string[] valueLineParts = tempstring.Trim().Split(' ');
        string firstValue = valueLineParts[0];
        //this line should be a if/else statement, yeah I learned new stuff 
        char powerValue = (valueLineParts.Length > 1 ? valueLineParts[1][0] : '.');
        float value = 0;
        float finalValue = 0;
        if (float.TryParse(firstValue, out value)) {
            finalValue = (float)(value * Math.Pow(1000.0, ".kMGTPEZY".IndexOf(powerValue)));
            results.Add(finalValue);
        }
    }
    return results;
}

string GetPowerOutput(out string current, out string max) {
    float c;
    float m;
    float percent = GetPowerOutput(out c, out m);
    current = DisplayLargeNumber(c);
    max = DisplayLargeNumber(m);
    return DisplayLargeNumber(percent);
}

float GetPowerOutput(out float current, out float max) {
    current = 0;
    max = 0;
    float percent = 0;
    float c;
    float m;
    //get all power blocks and add them up 
    List<IMyTerminalBlock> powerItems = new List<IMyTerminalBlock>();
    //all batteries not recharging 
    GridTerminalSystem.GetBlocksOfType<IMyBatteryBlock>(powerItems, BatteryNotRecharging);
    percent += GetPowerOutput(powerItems, out c, out m);
    current += c;
    max += m;
    //all Reactors that are on 
    GridTerminalSystem.GetBlocksOfType<IMyReactor>(powerItems, BlockOn);
    percent += GetPowerOutput(powerItems, out c, out m);
    current += c;
    max += m;
    GridTerminalSystem.GetBlocksOfType<IMySolarPanel>(powerItems);
    percent += GetPowerOutput(powerItems, out c, out m);
    current += c;
    max += m;
    if (max > 0) { return (current / max) * 100; } else { return 100; }
}

float GetPowerOutput(List<IMyTerminalBlock> blocks, out float current, out float max) {
    current = 0;
    max = 0;
    //go though list 
    for (int i = 0; i < blocks.Count; ++i) {
        //what a pain 
        if (blocks[i] is IMyBatteryBlock) {
            current += (blocks[i] as IMyBatteryBlock).CurrentOutput;
            var source = blocks[i].Components.Get<MyResourceSourceComponent>();
            if (source != null) {
                max += source.MaxOutputByType(new MyDefinitionId(typeof(MyObjectBuilder_GasProperties), "Electricity"));
            }
            continue;
        }
        if (blocks[i] is IMyReactor) {
            max += (blocks[i] as IMyReactor).MaxOutput;
            current += (blocks[i] as IMyReactor).CurrentOutput;
            continue;
        }
        if (blocks[i] is IMySolarPanel) {
            max += (blocks[i] as IMySolarPanel).MaxOutput;
            current += (blocks[i] as IMySolarPanel).CurrentOutput;
            continue;
        }
        //hit something that is not a power generator 
    }//for 
    //All in MW, need to change to watts
    max *= 1000000;
    current *= 1000000;
    if (max > 0) {
        return (current / max) * 100;
    } else {
        return 100;
    }
}

List<string> GetZoneNames(List<string> reservedNames) {
    var largeList = new List<IMyTerminalBlock>();
    GridTerminalSystem.SearchBlocksOfName("[", largeList);
    var zoneList = new List<string>();
    string tempName = "";
    for (int i = 0; i < largeList.Count; ++i) {
        tempName = "";
        //walk though largeList and populate zoneList if name is not already in zoneList or reservedNames 
        tempName = largeList[i].CustomName.Remove(0, largeList[i].CustomName.IndexOf("["));
        if ((tempName.IndexOf("]") + 1) < tempName.Length) {
            tempName = tempName.Remove(tempName.IndexOf("]") + 1);
        }
        bool onList = false;
        if (zoneList.Count != 0) {
            for (int j = 0; j < zoneList.Count; ++j) {
                if (tempName == zoneList[j]) {
                    onList = true;
                    break;
                }
            }
        }
        for (int j = 0; j < reservedNames.Count; ++j) {
            if (tempName == reservedNames[j]) {
                onList = true;
                break;
            }
        }
        if (!onList) {
            zoneList.Add(tempName);
        }
    }
    return zoneList;
}

double GravEffectiveLift(float force, double gravity) {
    return MathHelper.Clamp(1 - 2 * gravity, 0f, 1f) * force / (9.81 * gravity);
}

void GreenLight(List<IMyInteriorLight> lights) {
    for (int i = 0; i < lights.Count; ++i) lights[i].Color = Color.Green;
}

void GyroPitch(List<IMyGyro> gyro, float sunTurn) {
    for (int j = 0; j < gyro.Count; ++j) {
        gyro[j].GyroOverride = true;
        gyro[j].Yaw = 0;
        gyro[j].Pitch = sunTurn;
        gyro[j].Roll = 0;
    }
}

void GyroYaw(List<IMyGyro> gyro, float sunTurn) {
    for (int j = 0; j < gyro.Count; ++j) {
        gyro[j].GyroOverride = true;
        gyro[j].Yaw = sunTurn;
        gyro[j].Pitch = 0;
        gyro[j].Roll = 0;
    }
}

void H2Tank(int turnOn, int turnOff) {
    float percentFull = GetHydrogenTankFill();
    //Get Oxygen Generators 
    var oxygenGenerators = new List<IMyGasGenerator>();
    GridTerminalSystem.GetBlocksOfType(oxygenGenerators);
    bool writtenAnything = false;
    if (percentFull >= turnOff) {//This should be short curcuit till H2 only production
        for (int i = 0; i < oxygenGenerators.Count; ++i) {
            oxygenGenerators[i].Enabled = false;
        }
        writtenAnything = true;
        shipStatusLCD.WriteToLCD($"\nHydrogen generators off.  Tanks at {percentFull}%");
    }
    if (percentFull <= turnOn) {
        for (int i = 0; i < oxygenGenerators.Count; ++i) {
            oxygenGenerators[i].Enabled = true;
        }
        writtenAnything = true;
        shipStatusLCD.WriteToLCD($"\nHydrogen generators on.  Tanks at {percentFull}%");
    }
    if (!writtenAnything) {
        shipStatusLCD.WriteToLCD($"\n H2 Tanks at {percentFull}%");
    }
}

void HangerBayControls2(string doorName, string ventName, string soundName,
string lightsName, string bayDoorName, string controlDepressure,
string controlPressure, string sensorName, int airPressureWarning, string outsideVent, bool debug) {
    //See if control light is off 
    //control light 
    //See if control light is off 
    var controlDep = new List<IMyInteriorLight>();
    var controlPre = new List<IMyInteriorLight>();
    GridTerminalSystem.SearchBlocksOfName(controlDepressure, null, b => {
        if (b is IMyInteriorLight && b.CustomName.Contains(controlDepressure) && b.CubeGrid == Me.CubeGrid) {
            controlDep.Add((IMyInteriorLight)b);
        }
        return false;
    });
    GridTerminalSystem.SearchBlocksOfName(controlPressure, null, b => {
        if (b is IMyInteriorLight && b.CustomName.Contains(controlPressure) && b.CubeGrid == Me.CubeGrid) {
            controlPre.Add((IMyInteriorLight)b);
        }
        return false;
    });
    if (controlDep.Count == 0) {
        if (debug) { shipStatusLCD.WriteToLCD("\n No Depressure control light exists for Hanger Bay."); }
        return;
    }
    if (controlPre.Count == 0) {
        if (debug) { shipStatusLCD.WriteToLCD("\n No Pressure control light exists for Hanger Bay."); }
        return;
    }
    //control light is off, state change. 
    if (controlDep[0].Enabled && controlPre[0].Enabled) {
        return; //Both Light are on, no state change. 
    }
    //one control light is off, state change. 

    //make list 
    //simular to airlock system 
    //List<IMyTerminalBlock> shortList = new List<IMyTerminalBlock>(); 
    var hangerDoors = new List<IMyDoor>();
    var bayDoors = new List<IMyDoor>();
    var warningLights = new List<IMyInteriorLight>();
    var hangerVents = new List<IMyAirVent>();
    var soundSystem = new List<IMySoundBlock>();
    var baySensors = new List<IMySensorBlock>();
    //hanger doors 
    GridTerminalSystem.SearchBlocksOfName(doorName, null, b => {
        if (b is IMyDoor && b.CubeGrid == Me.CubeGrid) hangerDoors.Add((IMyDoor)b);
        return false;
    });
    //vents 
    GridTerminalSystem.SearchBlocksOfName(ventName, null, b => {
        if (b is IMyAirVent && b.CubeGrid == Me.CubeGrid) hangerVents.Add((IMyAirVent)b);
        return false;
    });
    //Sound 
    GridTerminalSystem.SearchBlocksOfName(soundName, null, b => {
        if (b is IMySoundBlock && b.CubeGrid == Me.CubeGrid) soundSystem.Add((IMySoundBlock)b);
        return false;
    });
    //Lights 
    GridTerminalSystem.SearchBlocksOfName(lightsName, null, b => {
        if (b is IMyInteriorLight && b.CubeGrid == Me.CubeGrid) warningLights.Add((IMyInteriorLight)b);
        return false;
    });
    //Airtight bay doors 
    GridTerminalSystem.SearchBlocksOfName(bayDoorName, null, b => {
        if (b is IMyDoor && b.CubeGrid == Me.CubeGrid) bayDoors.Add((IMyDoor)b);
        return false;
    });
    //Sensors to control bay doors 
    GridTerminalSystem.SearchBlocksOfName(sensorName, null, b => {
        if (b is IMySensorBlock && b.CubeGrid == Me.CubeGrid) baySensors.Add((IMySensorBlock)b);
        return false;
    });
    //Safety system 
    //at least one vent 
    if (hangerVents.Count == 0) {
        if (debug) shipStatusLCD.WriteToLCD("\nNo Hanger Vents found.");
        return;
    }
    bool depressurizeOn = hangerVents[0].Depressurize;
    float outsidePressure = OutsideOxygenPressure(outsideVent);

    //2 control exists, vent exists, 

    //unknown state 
    //both control lights are turned off 
    //close bay doors, turn off sensor, turn off light 
    if (!controlDep[0].Enabled && !controlPre[0].Enabled) {
        CloseDoors(bayDoors);
        for (int i = 0; i < baySensors.Count; ++i) {
            baySensors[i].Enabled = false;
        }
        TurnOnLights(controlDep);
        TurnOnLights(controlPre);
        shipStatusLCD.WriteToLCD("\n Hanger Bay in unknown state, resetting.");
        return;
    }

    //Special Case, Planetside 
    if (!depressurizeOn && !controlDep[0].Enabled && outsidePressure > airPressureWarning) {
        //sensor on, control light on 
        for (int i = 0; i < baySensors.Count; ++i) {
            baySensors[i].Enabled = true;
        }
        TurnOnLights(controlDep);
        shipStatusLCD.WriteToLCD("\nHanger Bay Planetside ready.  Bay doors ready to open.");
        return;
    }

    //Vent on, depressure 
    //Start depressurization 
    if (!depressurizeOn && !controlDep[0].Enabled) {
        //alarm on, warning lights on, close hanger doors, vents depressure 
        //alarm on 
        PlaySound(soundSystem);
        //warning Lights on 
        TurnOnLights(warningLights);
        CloseDoors(hangerDoors);
        TurnVentsDepressurize(hangerVents);
        shipStatusLCD.WriteToLCD("\nHanger bay starting Depressurization.");
        return;
    }

    //Vent off, depressure, air tanks not full, vent = 0 pressure 
    //depressurzation done 
    if (depressurizeOn && !controlDep[0].Enabled && !(GetAirTankFill() == 100) && hangerVents[0].GetOxygenLevel() * 100 == 0) {
        //alarm off, sensors on(or doors open if you like), control light on 
        //alarm off 
        StopSound(soundSystem);
        //sensor on 
        for (int i = 0; i < baySensors.Count; ++i) {
            baySensors[i].Enabled = true;
        }
        TurnOnLights(controlDep);
        shipStatusLCD.WriteToLCD("\nHanger Bay Depressurized, Bay doors ready to open.");
        return;
    }

    //vent off, depressure, air tanks full 
    //unable to depresurize, end anyways, air will be lost to space 
    if (depressurizeOn && !controlDep[0].Enabled && GetAirTankFill() == 100) {
        //alarm off, sensors on(or doors open if you like), control light on 
        //alarm off 
        StopSound(soundSystem);
        //sensor on 
        for (int i = 0; i < baySensors.Count; ++i) {
            baySensors[i].Enabled = true;
        }
        TurnOnLights(controlDep);
        shipStatusLCD.WriteToLCD("\nHanger Bay unable to depressurized, Bay doors ready to open.");
        return;

    }

    //vent off, pressure 
    //start pressurzation 
    if (depressurizeOn && !controlPre[0].Enabled) {
        //close bay doors, close doors, sensor off, vent on, light on 
        //Close main hanger doors 
        CloseDoors(bayDoors);
        //close hanger side doors of airlocks 
        CloseDoors(hangerDoors);
        //turn off sensor 
        for (int i = 0; i < baySensors.Count; ++i) {
            baySensors[i].Enabled = false;
        }
        //turn on vents 
        TurnVentsPressurize(hangerVents);
        //turn control light on 
        shipStatusLCD.WriteToLCD("\nHanger Bay Pressurizing.");
        return;
    }

    //Special Case Planetside 
    if (!depressurizeOn && !controlPre[0].Enabled && outsidePressure > airPressureWarning) {
        //close bay doors, close doors, sensor off, vent on, light on 
        //Close main hanger doors 
        CloseDoors(bayDoors);
        //close hanger side doors of airlocks 
        CloseDoors(hangerDoors);
        //turn off sensor 
        for (int i = 0; i < baySensors.Count; ++i) {
            baySensors[i].Enabled = false;
        }
        //turn on vents, vents already on 
        //turn control light on 
        TurnOffLights(warningLights);
        TurnOnLights(controlPre);
        shipStatusLCD.WriteToLCD("\nHanger Bay Closed on Planet.");
        return;
    }

    //vent on, pressure, vent > warning 
    if (!depressurizeOn && !controlPre[0].Enabled && hangerVents[0].GetOxygenLevel() * 100 > airPressureWarning) {
        TurnOffLights(warningLights);
        TurnOnLights(controlPre);
    }

    //else stage change happening 
    if (depressurizeOn && !controlDep[0].Enabled && controlPre[0].Enabled) {
        shipStatusLCD.WriteToLCD($"\n Hanger Bay Depressurizing.  At {hangerVents[0].GetOxygenLevel() * 100}");
        return;
    }
    if (!depressurizeOn && !controlPre[0].Enabled && controlDep[0].Enabled) {
        shipStatusLCD.WriteToLCD($"\n Hanger Bay Pressurizing.  At {hangerVents[0].GetOxygenLevel() * 100}");
        return;
    }

    //unknown state 
    //close bay doors, turn off sensor, turn off light 
    CloseDoors(bayDoors);
    for (int i = 0; i < baySensors.Count; ++i) {
        baySensors[i].Enabled = false;
    }
    TurnOnLights(controlDep);
    TurnOnLights(controlPre);
    shipStatusLCD.WriteToLCD("\n Hanger Bay in unknown state, resetting.");
    return;
}

bool HangerVentsDepressurizeOn(string hangerVents) {
    var vents = new List<IMyTerminalBlock>();
    GridTerminalSystem.SearchBlocksOfName(hangerVents, vents, b => b.CubeGrid == Me.CubeGrid && b is IMyAirVent);
    if (vents.Count > 0) return (((IMyAirVent)vents[0]).Depressurize);
    return true;//nothing found assume worse case 
}

bool HangerVentsPressurizeable(string hangerVents) {
    var vents = new List<IMyTerminalBlock>();
    GridTerminalSystem.SearchBlocksOfName(hangerVents, vents, b => b.CubeGrid == Me.CubeGrid && b is IMyAirVent);
    if (vents.Count > 0) return (((IMyAirVent)vents[0]).CanPressurize);
    return false;
}

public bool IsPositionInRange(IMyGravityGenerator grav, Vector3D worldPoint) {
    Vector3 halfExtents = grav.FieldSize * 0.5f;
    MyOrientedBoundingBox myOrientedBoundingBox = new MyOrientedBoundingBox(grav.WorldMatrix.Translation, halfExtents, Quaternion.CreateFromRotationMatrix(grav.WorldMatrix));
    Vector3 vector = worldPoint;
    return myOrientedBoundingBox.Contains(ref vector);
}

void LandingPadLights(List<string> zoneList) {
    var lights = new List<IMyInteriorLight>();
    var gears = new List<IMyLandingGear>();
    var shortList = new List<IMyTerminalBlock>();
    for (int i = 0; i < zoneList.Count; ++i) {
        lights.Clear();
        gears.Clear();
        if (zoneDictionary.TryGetValue(zoneList[i], out shortList)) {
            for (int j = 0; j < shortList.Count; ++j) {
                if (shortList[j] is IMyLandingGear) gears.Add((IMyLandingGear)shortList[j]);
                else if (shortList[j] is IMyInteriorLight) lights.Add((IMyInteriorLight)shortList[j]);
            }
        } else continue;
        //now have lists of LandingGear and lights of name[zonelist] 
        //if no LandingGear go to next name (next loop iteration) 
        if (gears.Count == 0 || lights.Count == 0) { continue; }
        //now have at least 1 gear and 1 light 
        if (gears[0].IsLocked) GreenLight(lights);
        else WhiteLight(lights);
    }
}

void LandingPadLock(List<string> zoneList) {
    //now have a list of zones 
    //Search for first gear in ZoneList and see if landing pad 
    var gears = new List<IMyLandingGear>();
    var connectors = new List<IMyShipConnector>();
    var shortList = new List<IMyTerminalBlock>();
    for (int i = 0; i < zoneList.Count; ++i) {
        gears.Clear();
        connectors.Clear();
        //get list of Landing Gear and Ship Connectors with zone name 
        if (zoneDictionary.TryGetValue(zoneList[i], out shortList)) {
            for (int j = 0; j < shortList.Count; ++j) {
                if (shortList[j] is IMyLandingGear) gears.Add((IMyLandingGear)shortList[j]);
                else if (shortList[j] is IMyShipConnector) connectors.Add((IMyShipConnector)shortList[j]);
            }
        } else continue;
        //now have lists of LandingGear and connector of name[zonelist] 
        //if no LandingGear go to next name (next loop iteration) 
        if (gears.Count == 0) { continue; }
        if (connectors.Count == 0) { continue; }
        //now have at least 1 gear and 1 connector 
        if (connectors[0].Status == MyShipConnectorStatus.Connected) Lock(gears);
        else Unlock(gears);
    }
}

double LidarRange(List<IMyCameraBlock> cameras, float pitch, float yaw) {
    double range = 99999;
    double range2 = 99999;
    MyDetectedEntityInfo info;
    for (int i = 0; i < cameras.Count; ++i) {
        if (cameras[i].EnableRaycast) {
            info = cameras[i].Raycast(cameras[i].AvailableScanRange, pitch, yaw);
            if (info.HitPosition.HasValue) {
                range2 = Vector3D.Distance(cameras[i].GetPosition(), info.HitPosition.Value);
            }
            if (range2 < range) range = range2;
        }
    }
    return range;
}

void Lock(List<IMyLandingGear> gears) {
    for (int i = 0; i < gears.Count; ++i) gears[i].Lock();
}

float MassOfShip(IMyShipController sc) {
    return sc.CalculateShipMass().PhysicalMass;
}

void OpenDoors(List<IMyDoor> doors) {
    for (int i = 0; i < doors.Count; ++i) doors[i].OpenDoor();
}

void Orbital(string orbitThruster, string emergencyThruster, string gravDriveName, bool runGravDrive, double normalGravity, double target, double limit, double vLimit, double heightCockpit, bool useAltitude) {
    var warningLights = new List<IMyInteriorLight>();
    var soundSystem = new List<IMySoundBlock>();
    var thrusters = new List<IMyThrust>();
    var emergencyThrusters = new List<IMyThrust>();
    var gravDrive = new List<IMyGravityGenerator>();
    var gravDriveNeg = new List<IMyGravityGenerator>();
    var gravDrivePos = new List<IMyGravityGenerator>();
    var masses = new List<IMyVirtualMass>();
    var controlStations = new List<IMyShipController>();
    var cameras = new List<IMyCameraBlock>();
    GridTerminalSystem.GetBlocksOfType(controlStations, b => b.CubeGrid == Me.CubeGrid);
    float massShip = 0;
    double velocityGravity = 0;
    float normalThrust = 0;
    float emergencyThrust = 0;
    float gravThrust = 0;
    double seaLevelAltitude = 0;
    double surfaceAltitude = 0;
    double lidarAltitude = 0;
    double landingAltitude = 0;
    GridTerminalSystem.SearchBlocksOfName(orbitThruster, null, b => {
        if (b is IMyThrust) thrusters.Add((IMyThrust)b);
        else if (b is IMyCameraBlock) cameras.Add((IMyCameraBlock)b);
        return false;
    });
    GridTerminalSystem.SearchBlocksOfName(emergencyThruster, null, b => {
        if (b is IMyThrust) emergencyThrusters.Add((IMyThrust)b);
        else if (b is IMySoundBlock) soundSystem.Add((IMySoundBlock)b);
        else if (b is IMyInteriorLight) warningLights.Add((IMyInteriorLight)b);
        return false;
    });
    GridTerminalSystem.SearchBlocksOfName(gravDriveName, null, b => {
        if (b is IMyGravityGenerator) gravDrive.Add((IMyGravityGenerator)b);
        return false;
    });
    for (int i = 0; i < thrusters.Count; ++i) normalThrust += thrusters[i].MaxEffectiveThrust;
    /*for (int i = 0; i < thrusters.Count; ++i) {
        if (thrusters[i].GetValueFloat("Override") > 1.0001) {
            normalThrust += thrusters[i].CurrentThrust * 100 / thrusters[i].GetValueFloat("Override");
        }
    }*/
    if (normalThrust <= 0) normalThrust = 1;
    for (int i = 0; i < emergencyThrusters.Count; ++i) emergencyThrust += emergencyThrusters[i].MaxThrust;
    GridTerminalSystem.GetBlocksOfType(masses);
    double temp = 0;
    if (controlStations.Count > 0) {
        var cs = controlStations[0];
        massShip = MassOfShip(cs);
        velocityGravity = VelocityGravity(cs);
        orbitalStatusLCD.WriteToLCD($"\nMass: {DisplayLargeNumber(massShip)} kg");
        orbitalStatusLCD.WriteToLCD($"\nRate of Change: {velocityGravity.ToString("0.00")} m/s");
        Vector3D grav = cs.GetNaturalGravity();
        cs.TryGetPlanetElevation(MyPlanetElevation.Sealevel, out seaLevelAltitude);
        for (int i = 0; i < controlStations.Count; ++i) {
            cs.TryGetPlanetElevation(MyPlanetElevation.Surface, out temp);
            if (temp > surfaceAltitude) surfaceAltitude = temp;
        }
        for (int i = 0; i < gravDrive.Count; ++i) {
            for (int j = 0; j < masses.Count; ++j) {
                if (IsPositionInRange(gravDrive[i], masses[j].GetPosition())) {
                    Base6Directions.Direction dir = gravDrive[i].WorldMatrix.GetClosestDirection(grav);
                    switch (dir) {
                        case Base6Directions.Direction.Up:
                            gravDrivePos.Add(gravDrive[i]);
                            break;
                        case Base6Directions.Direction.Down:
                            gravDriveNeg.Add(gravDrive[i]);
                            break;
                    }
                }
            }
        }
    }
    if (runGravDrive) gravThrust = 490500 * (gravDriveNeg.Count + gravDrivePos.Count);
    float thrustNeeded = (float)(massShip * normalGravity * 9.81);
    orbitalStatusLCD.WriteToLCD($"\nThrust needed {DisplayLargeNumber(thrustNeeded)} N");
    //Decision Point 
    double targetV = 0;
    double thrustApply = 0;
    if (normalGravity == 0) {
        for (int i = 0; i < gravDrive.Count; ++i) {
            gravDrive[i].GravityAcceleration = 0;
        }
        for (int i = 0; i < thrusters.Count; ++i) {
            thrusters[i].SetValueFloat("Override", 0);
        }
        for (int i = 0; i < cameras.Count; ++i) {
            cameras[i].EnableRaycast = false;
        }
        orbitalStatusLCD.WriteToLCD("\nNot in orbital well");
        return;
    }
    double effectiveGravMulti = MathHelper.Clamp(1 - 2 * normalGravity, 0f, 1f);
    double effectiveGravThrust = effectiveGravMulti * gravThrust;
    double maxThrust = effectiveGravThrust + normalThrust;
    double tempAG = MathHelper.Clamp(normalGravity * 9.81, 0, vLimit / 2);
    double availableThrust = Math.Max(maxThrust - thrustNeeded, 0);
    double tempA = MathHelper.Clamp(availableThrust / massShip, 0, vLimit / 2);
    if (useAltitude) {
        for (int i = 0; i < cameras.Count; ++i) cameras[i].EnableRaycast = true;
        lidarAltitude = LidarRange(cameras, 0, 0);
        landingAltitude = surfaceAltitude;
        if (lidarAltitude < surfaceAltitude) landingAltitude = lidarAltitude;
        if (seaLevelAltitude < target - 5) {
            //targetV = MathHelper.Clamp(Math.Sqrt(Math.Abs((target - seaLevelAltitude-velocityGravity) * normalGravity * 9.81)), 0d, vLimit); 
            targetV = MathHelper.Clamp(Math.Sqrt(tempAG * Math.Abs(target - seaLevelAltitude - velocityGravity)), 0, vLimit);
        } else if (seaLevelAltitude > target + 5) {
            if (landingAltitude < (heightCockpit + 100 + velocityGravity * velocityGravity / tempA)) {
                //landing 
                targetV = -Math.Max(Math.Sqrt(Math.Abs(MathHelper.Clamp((landingAltitude - heightCockpit - 12.5), 0d, 100) * tempA)), 1d);
            } else targetV = -MathHelper.Clamp(Math.Sqrt(0.7 * tempA * Math.Abs(seaLevelAltitude - target + velocityGravity)), 0, vLimit);
        }
        orbitalStatusLCD.WriteToLCD($"\nTargetV = {targetV.ToString("0.00")}");
        //WriteToLCDO("\nTerrian = " + surfaceAltitude);
    } else {
        if (Math.Round(normalGravity, 2) > Math.Round(target, 2)) {
            if (vLimit > tempAG * 10) targetV = 10 * tempAG;
            else targetV = vLimit;
        } else if (Math.Round(normalGravity, 2) < Math.Round(target, 2)) { targetV = -vLimit; }
    }
    double requestedThrust = (targetV - velocityGravity) * massShip + thrustNeeded;
    //GravDrive 
    if (gravDrive.Count > 0) {
        thrustApply = Math.Sign(requestedThrust) * Math.Min(Math.Abs(requestedThrust), effectiveGravThrust);
        requestedThrust -= Math.Min(Math.Abs(requestedThrust), effectiveGravThrust);
    }
    float requestedGrav = (float)((thrustApply / effectiveGravMulti) / 50000) / (gravDrivePos.Count + gravDriveNeg.Count);
    if (requestedGrav < 0 || float.IsNaN(requestedGrav)) { requestedGrav = 0; }
    for (int i = 0; i < gravDrivePos.Count; ++i) {
        gravDrivePos[i].GravityAcceleration = requestedGrav;
    }
    for (int i = 0; i < gravDriveNeg.Count; ++i) {
        gravDriveNeg[i].GravityAcceleration = -requestedGrav;
    }
    //Normal Drive 
    if (thrusters.Count > 0 && requestedThrust > 0) {
        thrustApply = Math.Min(requestedThrust, normalThrust);
        requestedThrust -= thrustApply;
    }
    float normalThrustPer = (float)(thrustApply / normalThrust);
    if (normalThrustPer < 0.0001) { normalThrustPer = 0.0001f; }
    for (int i = 0; i < thrusters.Count; ++i) {
        thrusters[i].ThrustOverridePercentage = normalThrustPer;
    }
    if (normalGravity > limit) {
        orbitalStatusLCD.WriteToLCD("\nEmergency Thruster on.");
        TurnOnThruster(emergencyThrusters);
        TurnOnLights(warningLights);
        PlaySound(soundSystem);
        for (int i = 0; i < emergencyThrusters.Count; ++i) {
            emergencyThrusters[i].ThrustOverridePercentage = 100;
        }
    } else {
        TurnOffThruster(emergencyThrusters);
        TurnOffLights(warningLights);
        StopSound(soundSystem);
        for (int i = 0; i < emergencyThrusters.Count; ++i) {
            emergencyThrusters[i].ThrustOverridePercentage= 0;
        }
    }
    if (useAltitude) {
        orbitalStatusLCD.WriteToLCD($"\nAltitude = {seaLevelAltitude.ToString("0")} m.  Target = {target.ToString("0")}");
        orbitalStatusLCD.WriteToLCD($"\nGround level = {surfaceAltitude.ToString("0")}");
        orbitalStatusLCD.WriteToLCD($"\nObject below = {lidarAltitude.ToString("0")}");
    } else {
        orbitalStatusLCD.WriteToLCD($"\nGravity = {normalGravity.ToString("0.000")} G.  Target = {target.ToString("0.000")}");
    }
    orbitalStatusLCD.WriteToLCD($"\nNormal Lift: {DisplayLargeNumber((float)(normalThrust / (normalGravity * 9.81)))} kg");
    orbitalStatusLCD.WriteToLCD($"\nGrav Lift: {DisplayLargeNumber((float)(GravEffectiveLift(gravThrust, normalGravity)))} kg");
    orbitalStatusLCD.WriteToLCD($"\nEmergency Lift: {DisplayLargeNumber((float)(emergencyThrust / (normalGravity * 9.81)))} kg");
}

float OutsideOxygenPressure(string outsideVent) {
    float pressure = 0;
    var vents = new List<IMyTerminalBlock>();
    GridTerminalSystem.SearchBlocksOfName(outsideVent, vents);
    for (int i = 0; i < vents.Count; ++i) {
        if (vents[i] is IMyAirVent) {
            pressure = ((IMyAirVent)vents[i]).GetOxygenLevel() * 100;
            return pressure;
        }
    }
    return pressure;
}

void PlaySound(List<IMySoundBlock> soundSystem) {
    for (int i = 0; i < soundSystem.Count; ++i) {
        soundSystem[i].Play();
    }
}

void RedLight(List<IMyInteriorLight> lights) {
    for (int i = 0; i < lights.Count; ++i) {
        lights[i].Color = Color.Red;
    }
}

float RotorDirection(List<IMyMotorStator> rotors) {
    if (rotors.Count > 0) { if (rotors[0].TargetVelocityRPM < 0) return -1; }
    return 1;
}

bool RotorMoving(List<IMyMotorStator> rotors) {
    for (int i = 0; i < rotors.Count; ++i) {
        if (!(rotors[i].TargetVelocityRPM == 0)) { return true; }
    }
    return false;
}

void RotorReverse(List<IMyMotorStator> rotors) {
    for (int i = 0; i < rotors.Count; ++i) rotors[i].ApplyAction("Reverse");
}

void RotorSpeed(List<IMyMotorStator> rotors, float step) {
    for (int i = 0; i < rotors.Count; ++i) rotors[i].SetValueFloat("Velocity", step);
}

bool ShipIsPiloted() {
    var controlStations = new List<IMyTerminalBlock>();
    GridTerminalSystem.GetBlocksOfType<IMyShipController>(controlStations);
    for (int i = 0; i < controlStations.Count; ++i) {
        if (((IMyShipController)controlStations[i]).IsUnderControl) { return true; }
    }
    return false;
}

void ShowPowerInLCD() {
    string current;
    string max;
    string percent = GetPowerOutput(out current, out max);
    shipStatusLCD.WriteToLCD($"\n Power {percent}%, Current {current}W, Max {max}W");
}

void SolarPanelTracking(List<string> zoneList, float step) {
    shipStatusLCD.WriteToLCD("\nSolar tracking online.");
    if (solarArrayCount < 5) {
        ++solarArrayCount;
        return;
    }
    solarArrayCount = 0;
    var shortRotor = new List<IMyMotorStator>();
    float solarPower = 0f;
    float solarPowerOld = 0f;
    float direction = 1;
    for (int i = 0; i < zoneList.Count; ++i) {
        shortRotor.Clear();
        solarPower = 0f;
        solarPowerOld = 0f;
        direction = 1;
        GridTerminalSystem.SearchBlocksOfName(zoneList[i], null, b => {
            if (b is IMySolarPanel) solarPower += (((IMySolarPanel)b)?.MaxOutput).GetValueOrDefault();
            if (b is IMyMotorStator) { shortRotor.Add((IMyMotorStator)b); }
            return false;
        });
        if (shortRotor.Count == 0) { continue; }

        if (solarPowerDic.TryGetValue(zoneList[i], out solarPowerOld)) {
            if (solarPower == solarPowerOld) {
                if (RotorMoving(shortRotor)) {
                    solarPowerDic[zoneList[i] + "dir"] = RotorDirection(shortRotor);
                    RotorSpeed(shortRotor, 0);
                }
            } else if (solarPower < solarPowerOld) {
                if (RotorMoving(shortRotor)) { RotorReverse(shortRotor); } else {
                    if (solarPowerDic.TryGetValue(zoneList[i] + "dir", out direction)) {
                        RotorSpeed(shortRotor, step * direction);
                    } else { RotorSpeed(shortRotor, step); }
                }
            } else {
                if (!RotorMoving(shortRotor)) {
                    if (solarPowerDic.TryGetValue(zoneList[i] + "dir", out direction)) {
                        RotorSpeed(shortRotor, step * direction);
                    } else { RotorSpeed(shortRotor, step); }
                }
            }
        }
        solarPowerDic[zoneList[i]] = solarPower;
    }
}

void StartTimer(string x) {
    var timers = new List<IMyTerminalBlock>();
    GridTerminalSystem.SearchBlocksOfName(x, timers, b => b.CubeGrid == Me.CubeGrid);
    for (int i = 0; i < timers.Count; ++i) {
        if (timers[i] is IMyTimerBlock) { timers[i].ApplyAction("Start"); }
    }
}

void StopShipIfNotPiloted() {
    if (!ShipIsPiloted()) {
        shipStatusLCD.WriteToLCD("\n Stopping ship");
        TurnOnDampeners();
    } else { shipStatusLCD.WriteToLCD("\n Ship Piloted"); }
}

void StopSound(List<IMySoundBlock> soundSystem) {
    for (int i = 0; i < soundSystem.Count; ++i) {
        soundSystem[i].Stop();
    }
}

void SunChaser(string sunChaserName, float sunTurn, float sunOverride) {
    var solarPanels = new List<IMySolarPanel>();
    var gyros = new List<IMyGyro>();
    var foreThrusters = new List<IMyThrust>();
    var aftThrusters = new List<IMyThrust>();
    bool moveStarted = false;
    bool turnStarted = false;
    GridTerminalSystem.SearchBlocksOfName(sunChaserName, null, b => {
        if (b is IMySolarPanel) solarPanels.Add((IMySolarPanel)b);
        else if (b is IMyGyro) gyros.Add((IMyGyro)b);
        else if (b is IMyThrust && b.CustomName.Contains("Fore")) foreThrusters.Add((IMyThrust)b);
        else if (b is IMyThrust && b.CustomName.Contains("Aft")) aftThrusters.Add((IMyThrust)b);
        return false;
    });
    for (int i = 0; i < solarPanels.Count; ++i) {
        if (solarPanels[i].CustomName.Contains("Port") && solarPanels[i].MaxOutput > 0) {
            turnStarted = true;
            GyroYaw(gyros, -sunTurn);
        } else if (solarPanels[i].CustomName.Contains("Starboard") && solarPanels[i].MaxOutput > 0) {
            turnStarted = true;
            GyroYaw(gyros, sunTurn);
        } else if (solarPanels[i].CustomName.Contains("Aft") && solarPanels[i].MaxOutput > 0) {
            turnStarted = true;
            GyroYaw(gyros, sunTurn);
        } else if (solarPanels[i].CustomName.Contains("Top") && solarPanels[i].MaxOutput > 0) {
            turnStarted = true;
            GyroPitch(gyros, sunTurn);

        } else if (solarPanels[i].CustomName.Contains("Below") && solarPanels[i].MaxOutput > 0) {
            turnStarted = true;
            GyroPitch(gyros, -sunTurn);
        }
        if (solarPanels[i].CustomName.Contains("Fore") && solarPanels[i].MaxOutput > 0) {
            moveStarted = true;
            TurnOffThruster(foreThrusters);
            for (int j = 0; j < aftThrusters.Count; ++j) { aftThrusters[j].SetValueFloat("Override", sunOverride); }
        }
        if (!moveStarted) {
            for (int j = 0; j < aftThrusters.Count; ++j) { aftThrusters[j].SetValueFloat("Override", 0); }
            TurnOnThruster(foreThrusters);
        }
        if (!turnStarted) {
            for (int j = 0; j < gyros.Count; ++j) { gyros[j].GyroOverride = false; }
            turnStarted = false;
        }
    }
}

void TurnOffDoors(List<IMyDoor> doors) {
    for (int i = 0; i < doors.Count; ++i) doors[i].Enabled = false;
}

void TurnOffLights(List<IMyInteriorLight> lights) {
    for (int i = 0; i < lights.Count; ++i) lights[i].Enabled = false;
}

void TurnOffThruster(List<IMyThrust> thrust) {
    for (int i = 0; i < thrust.Count; ++i) thrust[i].Enabled = false;
}

void TurnOnDampeners() {
    var controlStations = new List<IMyShipController>();
    GridTerminalSystem.GetBlocksOfType(controlStations, b => b.CubeGrid == Me.CubeGrid);
    for (int i = 0; i < controlStations.Count; ++i) {
        if ((controlStations[i]).DampenersOverride == false) {
            controlStations[i].DampenersOverride = true;
        }
    }
}

void TurnOnDoors(List<IMyDoor> doors) {
    for (int i = 0; i < doors.Count; ++i) doors[i].Enabled = true;
}

void TurnOnLights(List<IMyInteriorLight> lights) {
    for (int i = 0; i < lights.Count; ++i) lights[i].Enabled = true;
}

void TurnOnThruster(List<IMyThrust> thrust) {
    for (int i = 0; i < thrust.Count; ++i) thrust[i].Enabled = true;
}

void TurnVentsDepressurize(List<IMyAirVent> vents) {
    for (int i = 0; i < vents.Count; ++i) vents[i].Depressurize = true;
}

void TurnVentsPressurize(List<IMyAirVent> vents) {
    for (int i = 0; i < vents.Count; ++i) vents[i].Depressurize = false;
}

double VelocityGravity(IMyShipController sc) {
    Vector3D gNormal = sc.GetNaturalGravity();
    Vector3D shipVec = sc.GetShipVelocities().LinearVelocity;
    Vector3D rate2 = VectorProjection(shipVec, gNormal);
    int sign = -1 * Math.Sign(gNormal.Dot(shipVec));
    return sign * rate2.Length();
}

Vector3D VectorProjection(Vector3D a, Vector3D b) {//project a onto b 
    Vector3D projection = a.Dot(b) / b.LengthSquared() * b;
    return projection;
}

void Unlock(List<IMyLandingGear> gears) {
    for (int i = 0; i < gears.Count; ++i) gears[i].Unlock();
}

void WhiteLight(List<IMyInteriorLight> lights) {
    for (int i = 0; i < lights.Count; ++i) lights[i].Color = Color.White;
}

bool WorldPressureTurnedOn() {
    var vents = new List<IMyAirVent>();
    GridTerminalSystem.GetBlocksOfType(vents);
    if (vents.Count < 1) { return false; }
    return vents[0].PressurizationEnabled;
}

void ZoneConstruction() {
    airZoneNamesBuild.Clear();
    airLockNamesBuild.Clear();
    padNamesBuild.Clear();
    solarNamesBuild.Clear();
    zoneDictionary.Clear();
    List<string> zoneList = GetZoneNames(reservedNamesStatic);
    for (int i = 0; i < zoneList.Count; ++i) {
        List<IMyTerminalBlock> shortList = new List<IMyTerminalBlock>();
        GridTerminalSystem.SearchBlocksOfName(zoneList[i], shortList, b => {
            if (b.CubeGrid == Me.CubeGrid || b is IMySolarPanel || b is IMyMotorStator) return true;
            return false;
        });
        zoneDictionary[zoneList[i]] = shortList;
        var ventExist = false;
        var lightExist = false;
        var lightControlExist = false;
        var landingGearExist = false;
        var connectorExists = false;
        var solarExist = false;
        var rotorExist = false;
        for (int j = 0; j < shortList.Count; ++j) {
            if (shortList[j] is IMyAirVent) { ventExist = true; } else if (shortList[j] is IMyInteriorLight) {
                lightExist = true;
                if (shortList[j].CustomName.Contains("Control")) { lightControlExist = true; }
            } else if (shortList[j] is IMyLandingGear) { landingGearExist = true; } else if (shortList[j] is IMyShipConnector) { connectorExists = true; } else if (shortList[j] is IMySolarPanel) { solarExist = true; } else if (shortList[j] is IMyMotorStator) { rotorExist = true; }
        }
        //Airlock
        //needs vent and light and light needs Control
        if (ventExist && lightExist && lightControlExist && !airLockNamesBuild.Contains(zoneList[i])) { airLockNamesBuild.Add(zoneList[i]); }
        //Airpressure
        //needs vent
        if (ventExist && !airZoneNamesBuild.Contains(zoneList[i])) { airZoneNamesBuild.Add(zoneList[i]); }
        //LandingPadLights
        //needs landinggear and light
        if (landingGearExist && lightExist && !padNamesBuild.Contains(zoneList[i])) { padNamesBuild.Add(zoneList[i]); }
        //LandingPadLock
        //needs landinggear and connector
        if (landingGearExist && connectorExists && !padNamesBuild.Contains(zoneList[i])) { padNamesBuild.Add(zoneList[i]); }
        //solarZone
        //needs solar panel and rotor or advanced rotor
        if (solarExist && rotorExist && !solarNamesBuild.Contains(zoneList[i])) { solarNamesBuild.Add(zoneList[i]); }
    }//for i
}

public class WriteLCD {
    public WriteLCD(MyGridProgram script) {
        _script = script;
        lcd1 = new StringBuilder();
        lcds = new List<IMyTextPanel>();
    }
    public WriteLCD(MyGridProgram script, string lcdName) {
        _script = script;
        lcd1 = new StringBuilder();
        lcds = new List<IMyTextPanel>();
        LCDBuild(lcdName);
    }

    MyGridProgram _script;
    StringBuilder lcd1;
    List<IMyTextPanel> lcds;

    public bool CleanLCD() {
        return WriteToLCD(lcds, "", Color.White, false);
    }

    public bool FlushToLCD() {
        if (!WriteToLCD(lcds, lcd1.ToString(), Color.White, true)) return false;
        lcd1.Clear();
        return true;
    }

    public bool FlushToLCD(Color color) {
        if (!WriteToLCD(lcds, lcd1.ToString(), color, true)) return false;
        lcd1.Clear();
        return true;
    }

    public void LCDBuild(string lcdName) {
        lcds.Clear();
        _script.GridTerminalSystem.SearchBlocksOfName(lcdName, null, b => {
            if (b is IMyTextPanel) lcds.Add((IMyTextPanel)b);
            return false;
        });
    }

    public void WriteToLCD(string textToWrite) {
        lcd1.Append(textToWrite);
    }

    public void WriteToLCD(string textToWrite, Color color, bool append = true) {
        WriteToLCD(lcds, textToWrite, color, append);
    }

    public bool WriteToLCD(List<IMyTextPanel> LCDs, string textToWrite, Color color, bool append = true) {
        for (int i = 0; i < LCDs.Count; ++i) {
            if (!LCDs[i].IsFunctional) return false;
            LCDs[i].WritePublicText(textToWrite, append);
            LCDs[i].SetValue("FontColor", color);
            //LCDs[i].ShowTextureOnScreen();
            LCDs[i].ShowPublicTextOnScreen();
        }//for
        return true;
    }

    public void WritetoLCDTitle(string textToWrite, Color color, bool append = true) {
        WriteToLCDTitle(lcds, textToWrite, color, append);
    }

    public bool WriteToLCDTitle(List<IMyTextPanel> LCDs, string textToWrite, Color color, bool append) {
        for (int i = 0; i < LCDs.Count; ++i) {
            if (!LCDs[i].IsFunctional) return false;
            LCDs[i].WritePublicTitle(textToWrite, append);
            LCDs[i].SetValue("FontColor", color);
            //LCDs[i].ShowTextureOnScreen();
            LCDs[i].ShowPublicTextOnScreen();
        }//for
        return true;
    }
}

#region Autogyro  
// http://forums.keenswh.com/threads/aligning-ship-to-planet-gravity.7373513/#post-1286885461  

double CTRL_COEFF = 0.5;
int LIMIT_GYROS = 1; // max number of gyros to use to align craft. Leaving some available allows for player control to continue during auto-align  
IMyShipController rc;
List<IMyGyro> gyros = new List<IMyGyro>();
float minAngleRad = 0.01f; // how tight to maintain horizontal Lower is tighter.  

void GyroMain(string argument) {
    shipStatusLCD.WriteToLCD("\nAuto level is turned on");
    if (rc == null) { gyrosetup(); }
    if (rc == null) {
        shipStatusLCD.WriteToLCD("\nNo Cockpit or Remote Control.\nAuto-Level needs.");
        return;
    }
    Matrix or;
    rc.Orientation.GetMatrix(out or);
    Vector3D down;
    if (argument.ToLower().Contains("rocket")) { down = or.Backward; } else { down = or.Down; }
    Vector3D grav = rc.GetNaturalGravity();
    grav.Normalize();
    for (int i = 0; i < gyros.Count; ++i) {
        var g = gyros[i];
        g.Orientation.GetMatrix(out or);
        var localDown = Vector3D.Transform(down, MatrixD.Transpose(or));
        var localGrav = Vector3D.Transform(grav, MatrixD.Transpose(g.WorldMatrix.GetOrientation()));
        //Since the gyro ui lies, we are not trying to control yaw,pitch,roll but rather we  
        //need a rotation vector (axis around which to rotate)  
        var rot = Vector3D.Cross(localDown, localGrav);
        double ang = rot.Length();
        ang = Math.Atan2(ang, Math.Sqrt(Math.Max(0.0, 1.0 - ang * ang)));
        if (double.IsNaN(ang)) { // not in gravity
            g.GyroOverride = false;
            shipStatusLCD.WriteToLCD("\nNot in gravity well");
            return;
        }
        if (ang < minAngleRad) { // close enough  
            g.GyroOverride = false;
            shipStatusLCD.WriteToLCD("\nAuto-level: level");
            continue;
        }
        shipStatusLCD.WriteToLCD($"\nAuto-level:Off level: {(ang * 180.0 / 3.14).ToString("0.000")} deg");
        double ctrl_vel = g.GetMaximum<float>("Yaw") * (ang / Math.PI) * CTRL_COEFF;
        ctrl_vel = Math.Min(g.GetMaximum<float>("Yaw"), ctrl_vel);
        ctrl_vel = Math.Max(0.01, ctrl_vel);
        rot.Normalize();
        rot *= ctrl_vel;
        g.SetValueFloat("Pitch", (float)rot.GetDim(0));
        g.SetValueFloat("Yaw", -(float)rot.GetDim(1));
        g.SetValueFloat("Roll", -(float)rot.GetDim(2));
        g.SetValueFloat("Power", 1.0f);
        g.SetValueBool("Override", true);
    }
}

string gyrosetup() {
    var l = new List<IMyTerminalBlock>();
    if (rc == null) {
        GridTerminalSystem.GetBlocksOfType<IMyShipController>(l, (x => { return x.CubeGrid == Me.CubeGrid; }));
        if (l.Count < 1) return "No RC!";
        rc = (IMyShipController)l[0];
    }
    GridTerminalSystem.GetBlocksOfType<IMyGyro>(l, (x => { return x.CubeGrid == Me.CubeGrid; }));
    if (gyros.Count > 0) gyros.Clear();
    foreach (var tb in l) {
        bool add = true;
        foreach (var name in reservedNamesStatic) {
            if (tb.CustomName.Contains(name) && !(name == "")) { add = false; }
        }
        if (add) { gyros.Add((IMyGyro)tb); }
    }
    //	gyros = l.ConvertAll({ x =>  (IMyGyro)x; });  
    if (gyros.Count > LIMIT_GYROS) { gyros.RemoveRange(LIMIT_GYROS, gyros.Count - LIMIT_GYROS); }
    return "G" + gyros.Count.ToString("00");
}
void gyrosOff() {
    for (int i = 0; i < gyros.Count; ++i) { gyros[i].GyroOverride = false; }
}
#endregion

//Whip's Profiler Graph Code
int count = 1;
int maxSeconds = 60;
StringBuilder profile = new StringBuilder();
void ProfilerGraph() {
    if (count <= maxSeconds * 1) {
        double timeToRunCode = Runtime.LastRunTimeMs;

        profile.Append(timeToRunCode.ToString()).Append("\n");
        count++;
    } else {
        var screen = (IMyTextPanel)GridTerminalSystem.GetBlockWithName("DEBUG");
        screen?.WritePublicText(profile.ToString());
        screen?.ShowPublicTextOnScreen();
    }
}

//OIS Commo system.
public class OutgoingMessage {
    List<RadioMessage> highPriority = new List<RadioMessage>();
    List<RadioMessage> mediumPriority = new List<RadioMessage>();
    List<RadioMessage> lowPriority = new List<RadioMessage>();
    class RadioMessage {
        public IMyRadioAntenna Radio { get; set; }
        public string To { get; set; }
        public string From { get; set; }
        public string Options { get; set; }
        public string Message { get; set; }
        public MyTransmitTarget TransmitTarget { get; set; }
        public char Seperator { get; set; }
        public RadioMessage(IMyRadioAntenna radio, string to, string from, string options, string message, MyTransmitTarget transmitTarget = MyTransmitTarget.Default, char seperator = ';') {
            Radio = radio;
            To = to;
            From = from;
            Options = options;
            Message = message;
            TransmitTarget = transmitTarget;
            Seperator = seperator;
        }
    }
    public void HighPriority(IMyRadioAntenna radio, string to, string from, string options, string message,
MyTransmitTarget transmitTarget = MyTransmitTarget.Default, bool append = false, char seperator = ';') {
        List<IMyRadioAntenna> radios = new List<IMyRadioAntenna> { radio };
        OutGoingMessage(ref highPriority, radios, to, from, options, message, transmitTarget, append, seperator);
    }

    public void HighPriority(List<IMyRadioAntenna> radios, string to, string from, string options, string message,
        MyTransmitTarget transmitTarget = MyTransmitTarget.Default, bool append = false, char seperator = ';') {
        OutGoingMessage(ref highPriority, radios, to, from, options, message, transmitTarget, append, seperator);
    }

    public void MediumPriority(IMyRadioAntenna radio, string to, string from, string options, string message,
MyTransmitTarget transmitTarget = MyTransmitTarget.Default, bool append = false, char seperator = ';') {
        List<IMyRadioAntenna> radios = new List<IMyRadioAntenna> { radio };
        OutGoingMessage(ref mediumPriority, radios, to, from, options, message, transmitTarget, append, seperator);
    }

    public void MediumPriority(List<IMyRadioAntenna> radios, string to, string from, string options, string message,
MyTransmitTarget transmitTarget = MyTransmitTarget.Default, bool append = false, char seperator = ';') {
        OutGoingMessage(ref mediumPriority, radios, to, from, options, message, transmitTarget, append, seperator);
    }

    public void LowPriority(IMyRadioAntenna radio, string to, string from, string options, string message,
MyTransmitTarget transmitTarget = MyTransmitTarget.Default, bool append = false, char seperator = ';') {
        List<IMyRadioAntenna> radios = new List<IMyRadioAntenna> { radio };
        OutGoingMessage(ref lowPriority, radios, to, from, options, message, transmitTarget, append, seperator);
    }

    public void LowPriority(List<IMyRadioAntenna> radios, string to, string from, string options, string message,
MyTransmitTarget transmitTarget = MyTransmitTarget.Default, bool append = false, char seperator = ';') {
        OutGoingMessage(ref lowPriority, radios, to, from, options, message, transmitTarget, append, seperator);
    }

    void OutGoingMessage(ref List<RadioMessage> mlist, List<IMyRadioAntenna> radios, string to, string from, string options, string message,
MyTransmitTarget transmitTarget = MyTransmitTarget.Default, bool append = false, char seperator = ';') {
        if (append) {
            bool added = false;
            for (int i = 0; i < mlist.Count; ++i) {
                for (int j = 0; j < radios.Count; ++j) {
                    if (mlist[i].Radio == radios[j] && mlist[i].To == to &&
                        mlist[i].From == from && mlist[i].Options == options &&
                        mlist[i].TransmitTarget == transmitTarget && mlist[i].Seperator == seperator) {
                        mlist[i].Message += "\n" + message;
                        added = true;
                    }
                }
            }
            if (!added) {
                for (int i = 0; i < radios.Count; ++i) {
                    mlist.Add(new RadioMessage(radios[i], to, from, options, message, transmitTarget, seperator));
                }
            }
        } else {
            for (int i = 0; i < radios.Count; ++i) {
                mlist.Add(new RadioMessage(radios[i], to, from, options, message, transmitTarget, seperator));
            }
        }
    }

    public void SendMessages() {
        bool sent = false;
        for (int i = 0; i < highPriority.Count; ++i) {
            sent = highPriority[i].Radio.TransmitMessage($"MSG{highPriority[i].Seperator}{highPriority[i].To}{highPriority[i].Seperator}{highPriority[i].From}{highPriority[i].Seperator}{highPriority[i].Options}{highPriority[i].Seperator}{highPriority[i].Message}", highPriority[i].TransmitTarget);
            if (sent) {
                if (highPriority.Remove(highPriority[i])) --i;
            }
        }
        for (int i = 0; i < mediumPriority.Count; ++i) {
            sent = mediumPriority[i].Radio.TransmitMessage($"MSG{mediumPriority[i].Seperator}{mediumPriority[i].To}{mediumPriority[i].Seperator}{mediumPriority[i].From}{mediumPriority[i].Seperator}{mediumPriority[i].Options}{mediumPriority[i].Seperator}{mediumPriority[i].Message}", mediumPriority[i].TransmitTarget);
            if (sent) {
                if (mediumPriority.Remove(mediumPriority[i])) --i;
            }
        }
        for (int i = 0; i < lowPriority.Count; ++i) {
            sent = lowPriority[i].Radio.TransmitMessage($"MSG{lowPriority[i].Seperator}{lowPriority[i].To}{lowPriority[i].Seperator}{lowPriority[i].From}{lowPriority[i].Seperator}{lowPriority[i].Options}{lowPriority[i].Seperator}{lowPriority[i].Message}", lowPriority[i].TransmitTarget);
            if (sent) {
                if (lowPriority.Remove(lowPriority[i])) --i;
            }
        }
    }
}
