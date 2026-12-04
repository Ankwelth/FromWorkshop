//----------------------------------------------------------------------------------------------------
// Script must be recompiled if controlled blocks are added/removed/destroyed.
// ----------------------------------------------------------------------------------------------------
// *** Docking Detector Power Control feature ***

/*
Control of Hydrogen Engines and Batteries, and the DOCK connector. Name can be set below.

Name of connector on other grid to serve as the Dock, script will set batteries to recharge
and turn Hydrogen Engines off when a connector on the vehicle is locked to a connector
with this name. 
*/

string DockConnectorName = "Connector Vehicle Dock"; /* leave blank to disable feature, if not blank
then you also need to choose options below */

	// set true or false for controlling battery recharge/auto when docked AND you leave/enter cockpit
	bool ControlBatteries = true; // Batteries must be set on Auto when script first runs
	// Batteries switched off at run-time will be ignored (allows for an emergency battery)

	// set true or false for controlling Hydrogen Engine off/on when docked AND you leave/enter cockpit.
	bool ControlHydrogenEngines = true; // Hydrogen Engine Blocks must be enabled when script first runs.
/*----------------------------------------------------------------------------------------------------*/
// *** Wheel Suspension Power State Controller feature ***
// enable control of suspensions on/off state when exiting/entering vehicle control
bool ControlSuspensions = true; // also includes handbrake enable on releasing control of vehicle/exiting cockpit.
/*----------------------------------------------------------------------------------------------------*/
// *** O2H2 Generator Control for H2 Engines ***
// monitor Hydrogen Engines and control O2H2 Generators on/off state when docked, and when h2 engine internal tanks are at certain level
bool ControlO2H2gens = true; //if true, you also need to set/change the options below.

	// set the group names here VVVVVVV in between the double quote marks, ore leave empty for auto-detect

	string H2engineGroupName = ""; // Hydrogen Engines group, or leave empty for auto-detect and control all of them.
	string O2H2genGroupName = ""; // O2/H2 Generators group, or leave empty for auto-detect and control all of them.
	// please note, this script requires/expects o2h2 generators to be enabled before it starts

	// H2 Engine internal fuel tank percentage to turn O2/H2 Generators OFF, must be no higher than 1.000
	double TurnO2H2gensOffAt = 0.99; // default 99%
	// H2 Engine internal fuel tank percentage to turn O2/H2 Generators ON, must be no higher than 1.000, no lower than 0.000
	double TurnO2H2gensOnAt = 0.95; //default 95%
/*----------------------------------------------------------------------------------------------------*/
// XXX script stuff, do not touch unless you know what you are doing, not that i fully know what im doing :)

/*
TODO: condense excessive use of "if" statements and use more "| &" where possible, condense "else" and "if" into "else if" where possible.
Remove debug stuff, convert all boolean false checkings in "if" statements to "!variable".
Figure out how to call other subroutines (i think they are called classes in this programming language), so i dont need to have multiple sections of code doing the same thing
*/
bool initz = false;
int runs = 0;
bool bDocked = false;
//string debug = "";
bool bHElistAlreadyPopulated = false;
//string sH2engineCount = "";
//string sO2H2genCount = "";
string sO2H2genState = "ON";
string sSuspensionStatus = "Unknown";
string sEstate = "";
string sBattState = "";
string sDockState = "";
bool bH2EnginesEnabled = true;
bool bO2H2genDockOverride = false;
bool bBattsOnCharge = false;
bool bGasGensEnabled = true;
List<IMyMotorSuspension> lMotSuspensions = new List<IMyMotorSuspension>(); // list of motor suspensions
List<IMyShipController> lShipControllers = new List<IMyShipController>(); // list of ship controllers
List<IMyShipController> lMainShipControllers = new List<IMyShipController>(); // list of ship controllers set to Main
List<IMyShipConnector> lInternalConnectors = new List<IMyShipConnector>();
List<IMyFunctionalBlock> lH2Engines = new List<IMyFunctionalBlock>();
List<IMyGasGenerator> lGasGens = new List<IMyGasGenerator>();
List<double> lTankFilledRatio = new List<double>();
List<IMyBatteryBlock> lBatteries = new List<IMyBatteryBlock>();
// cant yet figure out how to do one GetBlocks call and send blocks to where they are needed
// List<IMyFunctionalBlock> lAllFuncBlocks = new List<IMyFunctionalBlock>();
IMyShipController lastController;
IMyShipController firstMainController; // to set handbrake without knowing last controlled ShipController block
IMyShipConnector blOtherConnector = null;
IMyShipConnector blOurDockedConnector = null;
IMyShipConnector blExternalDockedConnector = null;
IMyTextSurface MeMainTextSurface = null;
public Program()
{
  Runtime.UpdateFrequency = UpdateFrequency.Update100;
  
  // get all functional blocks on this grid (im not clever enough yet)
  // GridTerminalSystem.GetBlocksOfType(lAllFuncBlocks, ThisGrid);
  
  string ERR_TXT = "";
  MeMainTextSurface = Me.GetSurface(0);
  MeMainTextSurface.ContentType = ContentType.TEXT_AND_IMAGE;
  MeMainTextSurface.FontSize = 1.2f;
  MeMainTextSurface.TextPadding = 0.5f;
  if(ControlO2H2gens)
  {
    if(H2engineGroupName != "")
    {
      if(GridTerminalSystem.GetBlockGroupWithName(H2engineGroupName) != null)
      {
        GridTerminalSystem.GetBlockGroupWithName(H2engineGroupName).GetBlocksOfType(lH2Engines, ThisGridH2E);
        if(lH2Engines.Count == 0)
  	    {
          ERR_TXT += "ControlO2H2gens is set true, but group " + H2engineGroupName + " has no Hydrogen Engine blocks\n";
        }
      }
      else
      {
        ERR_TXT += "ControlO2H2gens is set true, but group " + H2engineGroupName + " not found\n";
      }  
    }
    else
    {
      // autoscan h2 engine blocks if h2 engine group is ""
      GridTerminalSystem.GetBlocksOfType(lH2Engines, ThisGridH2E);
      if(lH2Engines.Count == 0)
      {
        ERR_TXT += "ControlO2H2gens is set true, but no Hydrogen Engine blocks found\n";
      }
	  else
	  {
		bHElistAlreadyPopulated = true;
	  }
    }
  
    // check o2h2 gen blocks/group
  
    if(O2H2genGroupName != "")
    {
      if(GridTerminalSystem.GetBlockGroupWithName(O2H2genGroupName) != null)
      {
        GridTerminalSystem.GetBlockGroupWithName(O2H2genGroupName).GetBlocksOfType(lGasGens, ThisGridO2H2);
        if(lGasGens.Count == 0)
        {
          ERR_TXT += "ControlO2H2gens is set true, but group " + O2H2genGroupName + " has no O2/H2 Generator blocks\n";
        }
      }
      else
      {
        ERR_TXT += "ControlO2H2gens is set true, but group " + O2H2genGroupName + " not found\n";
      }
    }
    else
    {
      // autoscan o2h2 gen blocks if o2h2 gen group is ""
      GridTerminalSystem.GetBlocksOfType(lGasGens, ThisGridO2H2);
      if(lGasGens.Count == 0)
      {
        ERR_TXT += "ControlO2H2gens is set true, but no O2/H2 Generator blocks found\n";
      }
    }
  }  
  
  if(ControlSuspensions)
  {
	GridTerminalSystem.GetBlocksOfType(lMotSuspensions, ThisGridMS);
    if(lMotSuspensions.Count == 0)
    {
      ERR_TXT += "ControlSuspensions is set true, but no Motor Suspension blocks found\n";
    }
  }
  
  if(DockConnectorName != "")
  {
	GridTerminalSystem.GetBlocksOfType(lInternalConnectors, ThisGrid);
	if (lInternalConnectors.Count == 0)
	{
	  ERR_TXT="DockConnectorName is set, but no connectors are on this grid";
	}
  }
  if(ControlHydrogenEngines == true && bHElistAlreadyPopulated == false)
  {
	// autoscan h2 engine blocks
    GridTerminalSystem.GetBlocksOfType(lH2Engines, ThisGridH2E);
    if(lH2Engines.Count == 0)
    {
      ERR_TXT += "ControlHydrogenEngines is set true, but no Hydrogen Engine blocks found\n";
    }
	else
	{
	  bHElistAlreadyPopulated = true;
	}
  }
  // control batteries when docked
  if(ControlBatteries)
  {
	GridTerminalSystem.GetBlocksOfType(lBatteries, ThisGridBatt);
    if(lBatteries.Count == 0)
    {
      ERR_TXT += "no Battery blocks found\n";
    }
  }
  
  GridTerminalSystem.GetBlocksOfType(lShipControllers, ThisGridSC);
  if(lShipControllers.Count == 0)
  {
	if(ControlBatteries == true || ControlHydrogenEngines == true || ControlSuspensions == true)
	{
	  ERR_TXT += "no Ship Controller (Cockpit/Remote) blocks found\n";
	}
  }
  for(int i = 0; i < lShipControllers.Count; i++)
  {
    if((lShipControllers[i]).IsMainCockpit == true)
    {
      lMainShipControllers.Add(lShipControllers[i]);
    }
  }
  
  if(lMainShipControllers.Count == 0)
  {
	if(ControlBatteries == true || ControlHydrogenEngines == true || ControlSuspensions == true || ControlO2H2gens == true)
	{
	  ERR_TXT += "no Ship Controller (Cockpit/Remote) blocks set to Main\n";
	}
  }
  // display errors
  if(ERR_TXT != "")
  {
    Echo("Script Errors:\n"+ERR_TXT+"(is block ownership set correctly?)");
    return;
  }
  else
  {
    Echo("Initialized\n");
	initz = true;
	if(ControlO2H2gens == false)
	{
	  sO2H2genState = "(Not Controlled)";
	}
	if(ControlBatteries == false)
	{
	  sBattState = "(Not Controlled)";
	}
	else
	{
	  sBattState = "Auto";
	}
	if(ControlHydrogenEngines == false)
	{
	  sEstate = "(Not Controlled)";
	}
	else
	{
	  sEstate = "ON";
	}
	if(ControlSuspensions == false)
	{
	  sSuspensionStatus = "(Not Controlled)";
	}
	if(DockConnectorName == "")
	{
	  sDockState = "Dock State Not Monitored";
	}
  }
}

void Main(string argument)
{
  if(initz == true)
  {
	// check ship controllers list, if ONE is controlled, set bShipControlled flag true, break.
	bool bShipControlled = false;
	firstMainController = ((IMyShipController)lMainShipControllers[0]);
	// debug Echo("\nFirst Ship Controller "+firstMainController.CustomName);
	for(int i = 0; i < lMainShipControllers.Count; i++)
	{
      if(((lMainShipControllers[i]).IsUnderControl == true))
	  {
        bShipControlled = true;
		//currentController = ((IMyShipController)lMainShipControllers[i]);
		lastController = ((IMyShipController)lMainShipControllers[i]);
        break;
      }
    }
	// handbrake and suspensions code
	// if bShipControlled flag true, turn suspensions ON
    if(ControlSuspensions)
	{

	  if(bShipControlled)
	  {
        for(int i = 0; i < lMotSuspensions.Count; i++)
	    {
          lMotSuspensions[i].Enabled = true;
		  sSuspensionStatus = "ON";
	    }
	    //currentController.HandBrake = false;
      }
	
      // if bShipControlled flag is still false, then none are controlled, turn suspensions OFF and activate handbrake
      else // if(!(bShipControlled))
	  {
        for(int i = 0; i < lMotSuspensions.Count; i++)
	    {
		
          lMotSuspensions[i].Enabled = false;
		  sSuspensionStatus = "OFF";
	    }
	    if (lastController == null)
	    {
	      firstMainController.HandBrake = true;
		  // debug Echo("\nhere");
	    }
	    else 
	    {
	      lastController.HandBrake = true;
	    }
	  }
	}
	// connector docking code
	if(DockConnectorName != "")
	{
	  // check all connectors on current vehicle to see if connected to named connector if other connector has not been obtained
	  if(bDocked == false) // this will be false on first run, and after unlocking from the "dock" connector
	  {
	    for(int i = 0; i < lInternalConnectors.Count; i++)
	    {
		  
	      if(((lInternalConnectors[i]).Status == MyShipConnectorStatus.Connected)) //check if any connectors are connected
		  {
		    blOurDockedConnector = (lInternalConnectors[i]);
		    blOtherConnector = blOurDockedConnector.OtherConnector;
		    //Echo(blOurDockedConnector+" is connected to "+blOtherConnector.Name);
		    if((blOtherConnector.DisplayNameText == DockConnectorName)) // what we wanted so...
	        {
		      blExternalDockedConnector = blOtherConnector;
			  bDocked = true;
			  sDockState = "Docked";
		    }
		    else
		    {
		      bDocked = false;
			  sDockState = "Not Docked";
		    }
	      }
		  else // if connected to some other connector other than the named 'dock' connector...
		  {
		    bDocked = false;
			sDockState = "Not Docked";
		  }
	    }
	  }
	  else // check saved docked connector status every run, if it is anything other than Connected...
	  {
	    
	    // debug Echo("\nblExternalDockedConnector != null");
	    
	    if (blExternalDockedConnector.Status != MyShipConnectorStatus.Connected)
	    {
		  // ...set some variables to false and null ready to re-check above
		  blExternalDockedConnector = null;
		  bDocked = false;
		  sDockState = "Not Docked";
	    }
	  }
	  // recharge state control for batteries
	  if (runs == 0 & ControlBatteries) // set to auto on first run
	  {
	    for(int i = 0; i < lBatteries.Count; i++)
	    {
          lBatteries[i].ChargeMode = ChargeMode.Auto;
		  bBattsOnCharge = false;
		  sBattState = "Auto";
	    }
	  }
	  if(ControlBatteries & bDocked)
	  {
		if(bBattsOnCharge == false & bShipControlled == false) 
	    {
          for(int i = 0; i < lBatteries.Count; i++)
	      {
            lBatteries[i].ChargeMode = ChargeMode.Recharge;
		    bBattsOnCharge = true;
			sBattState = "Recharge";
	      }
        }
		if(bBattsOnCharge == true & bShipControlled == true)
	    {
          for(int i = 0; i < lBatteries.Count; i++)
	      {
            lBatteries[i].ChargeMode = ChargeMode.Auto;
		    bBattsOnCharge = false;
			sBattState = "Auto";
	      }
        }
	  }
	  // engine power state switch
	  if (runs == 0 & ControlHydrogenEngines) // set to ON, on first run
	  {
	    for(int i = 0; i < lH2Engines.Count; i++)
		{
		  lH2Engines[i].Enabled = true;
		  sEstate = "ON";
		}
	  }
	  if(ControlHydrogenEngines & bDocked)
	  {
		if(bH2EnginesEnabled == true & bShipControlled == false)
		{
		  //turn list of engines off
		  sEstate = "Off";
		  bH2EnginesEnabled = false;
		  for(int i = 0; i < lH2Engines.Count; i++)
		  {
		    lH2Engines[i].Enabled = false;
		  }
		}
		if(bH2EnginesEnabled == false & bShipControlled == true)
		{
		  //turn list of engines on
		  sEstate = "On";
		  bH2EnginesEnabled = true;
		  for(int i = 0; i < lH2Engines.Count; i++)
		  {
		    lH2Engines[i].Enabled = true;
		  }
		}
	  }
	  
	  
	  
	  // debug
	  //string debug = Convert.ToString((lInternalConnectors[0]).Status);
	  /* if (blOtherConnector == null)
	  {
	    Echo("\nblOtherConnector == null");
	  }
	  if (blOurDockedConnector != null)
	  {
	    if (blOurDockedConnector.Status == MyShipConnectorStatus.Connected)
	    {
	      Echo(blOurDockedConnector+" is connected to "+blOtherConnector.DisplayNameText);
	    }
	  } */
	  
	}
	if(ControlO2H2gens == true & bDocked == false) // if bDocked is true, then dont check h2e internal tanks
    {
	  if (runs == 0) // set to ON, on first run, wont be seen if docked at first run, TODO: move this somewhere else later
	  {
	    for(int i = 0; i < lGasGens.Count; i++)
	    {
          lGasGens[i].Enabled = true;
		  sO2H2genState = "ON";
		  bGasGensEnabled = true;
	    }
	  }
	  
	  lTankFilledRatio.Clear();
      for(int i = 0; i < lH2Engines.Count; i++) // get the all h2e internal tank % from detailed info
	  {
	    double tankFilledRatio = 0;
	    IMyFunctionalBlock block = ((IMyFunctionalBlock)lH2Engines[i]);
	    string[] aDIoutput = block.DetailedInfo.Split('\n');
	    string[] aLastLine = aDIoutput[3].Split(' ');
	    string TankPC = aLastLine[1].Trim('%', ' ');
	    tankFilledRatio = double.Parse(TankPC);
	    tankFilledRatio /= 100.0;
	    lTankFilledRatio.Add(tankFilledRatio);
	  }
	  // check tanks upper
	  bool bAboveUpper = true;
	  for(int i = 0; i < lH2Engines.Count; i++)
	  {
	    if(!((lTankFilledRatio[i]) > TurnO2H2gensOffAt))
	    {
          bAboveUpper = false;
          break;
        }
	  }
      // if all above higher % value turn gas gens OFF
      if(bAboveUpper && bGasGensEnabled == true)
	  {
        for(int i = 0; i < lGasGens.Count; i++)
	    {
          lGasGens[i].Enabled = false;
		  sO2H2genState = "OFF";
		  bGasGensEnabled = false;
	    }
      }
      // check tanks lower
      bool bBelowLower = true;
      for(int i = 0; i < lH2Engines.Count; i++)
	  {
        if(!((lTankFilledRatio[i]) < TurnO2H2gensOnAt))
	    {
          bBelowLower = false;
          break;
        }
      }
	  // if all below lower % value turn gas gens ON
      if(bBelowLower && bGasGensEnabled == false)
	  {
        for(int i = 0; i < lGasGens.Count; i++)
	    {
          lGasGens[i].Enabled = true;
		  sO2H2genState = "ON";
		  bGasGensEnabled = true;
	    }
      }
	}
	else
	{
	  if(ControlO2H2gens & bDocked)
	  {
		if(bGasGensEnabled) // if docked and bGasGensEnabled is true then turn them off
		{
		  // switch o2h2gens off and set override true
		  for(int i = 0; i < lGasGens.Count; i++)
	      {
            lGasGens[i].Enabled = false;
		    sO2H2genState = "OFF (Docked)";
		    bGasGensEnabled = false;
			bO2H2genDockOverride = true;
	      }
		}
	  } // if bGasGensEnabled is false then o2h2gens are already off and override is not needed
	  else
	  {
		if(ControlO2H2gens & bDocked == false & bO2H2genDockOverride) // if undocked and overriden, then turn them back on and disable the override switch
		{
		  for(int i = 0; i < lGasGens.Count; i++)
	      {
            lGasGens[i].Enabled = true;
		    sO2H2genState = "ON";
		    bGasGensEnabled = true;
			bO2H2genDockOverride = false;
		  }
		}
	  }
	}
	// display information on PB info panel
/* 	if(ControlBatteries == false)
	{
	  sBattState = "Not Controlled";
	}
	if(ControlHydrogenEngines == false)
	{
	  sEstate = "Not Controlled";
	} */
	if (runs <= 2)
	{
	  runs++;
	}
	if (runs >= 2)
	{
	  Echo(sDockState+"\nBatteries set to " +sBattState+"\nHydrogen Engines are "+sEstate+"\nHydrogen Engines monitored: " + lH2Engines.Count + "\nO2/H2 Generators controlled: " + lGasGens.Count + "\nO2H2 Generators are " + sO2H2genState+"\nWheels Suspensions Controlled: "+lMotSuspensions.Count+"\nMain Remotes/Cockpits Monitored: "+lMainShipControllers.Count+"\nWheel Suspension Status: "+sSuspensionStatus);
	  MeMainTextSurface.WriteText(sDockState+"\nBatteries set to " +sBattState+"\nHydrogen Engines are "+sEstate+"\nHydrogen Engines monitored: " + lH2Engines.Count + "\nO2/H2 Generators controlled: " + lGasGens.Count + "\nO2H2 Generators are " + sO2H2genState+"\nWheels Suspensions Controlled: "+lMotSuspensions.Count+"\nMain Remotes/Cockpits Monitored: "+lMainShipControllers.Count+"\nWheel Suspension Status: "+sSuspensionStatus);
	}
  }
}


// blocks only on this grid as we dont want to affect other grids
bool ThisGrid(IMyFunctionalBlock block)
{
  return block.CubeGrid == Me.CubeGrid;
}
// blocks only on this grid with subtype id containing motor suspension
bool ThisGridMS(IMyFunctionalBlock block)
{
  return (block.CubeGrid == Me.CubeGrid && block.BlockDefinition.TypeIdString.Contains("MotorSuspension"));
}
// blocks only on this grid and only want hydrogen engines
bool ThisGridH2E(IMyFunctionalBlock block)
{
  return (block.CubeGrid == Me.CubeGrid && block.BlockDefinition.TypeIdString.Contains("HydrogenEngine"));
}
// blocks only on this grid that are ship controllers
bool ThisGridSC(IMyShipController block)
{
  return block.CubeGrid == Me.CubeGrid;
}
// blocks only on this grid with subtype id containing battery that are enabled
bool ThisGridBatt(IMyFunctionalBlock block)
{
  return (block.CubeGrid == Me.CubeGrid && block.BlockDefinition.TypeIdString.Contains("Battery") && block.Enabled == true);
}
// blocks only on this grid that are O2H2 Generators
bool ThisGridO2H2(IMyFunctionalBlock block)
{
  return (block.CubeGrid == Me.CubeGrid && block.BlockDefinition.TypeIdString.Contains("OxygenGenerator"));
}
// blocks only on this grid with subtype id containing a block
bool ThisGridSomething(IMyFunctionalBlock block)
{
  return (block.CubeGrid == Me.CubeGrid && block.BlockDefinition.TypeIdString.Contains("Block"));
}