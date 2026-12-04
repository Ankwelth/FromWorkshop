
// This script simply locks all gear on anything it can find.
// Useful for carriers prior to making jumps.

// This is a modified version to also force locking of connectors.
// This is to catch gear on parked but unconnected grids.

public void Main(string argument, UpdateType updateSource)
{
    // The main entry point of the script, invoked every time
    // one of the programmable block's Run actions are invoked,
    // or the script updates itself. The updateSource argument
    // describes where the update came from.
    // 
    // The method itself is required, but the arguments above
    // can be removed if not needed.

    // We'll need a working list. This gets flushed mid operation.
    List<IMyTerminalBlock> BlockList = new List<IMyTerminalBlock>();
    
    // Build a list of all connectors - attempt to lock them if they are in ready state.
    Echo("Looking for docking connectors...\n");

    List<IMyShipConnector> ConnectorList = new List<IMyShipConnector>();
    GridTerminalSystem.GetBlocksOfType<IMyShipConnector>(BlockList);  
    
    for (int i=0; i< BlockList.Count; i++)
    {
        ConnectorList.Add((IMyShipConnector)BlockList[i]);
    }       
    
    // Lock them all.
    for (int i=0; i<ConnectorList.Count; i++)
    {
        ConnectorList[i].Connect();
    }
       

    // Build a list of all landing gear.
    BlockList.Clear();

    Echo("Looking for landing gear...\n");

    List<IMyLandingGear> GearList = new List<IMyLandingGear>();
    
    GridTerminalSystem.GetBlocksOfType<IMyLandingGear>(BlockList);
    
    for (int i = 0; i < BlockList.Count; i++) 
    {
        GearList.Add((IMyLandingGear)BlockList[i]);
    }

    // Lock them all.
    for (int j=0; j<GearList.Count; j++) 
    {
        GearList[j].Lock();
        Echo("Locking:");
        Echo(GearList[j].CustomName);
    }

}
