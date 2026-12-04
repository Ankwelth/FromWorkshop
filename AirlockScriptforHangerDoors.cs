///////////////////////////////////////////////
// Bay Door Airlock With Sensors Script
// Author: Matthew Anderson (KnightwolfSys)
// Copyright (c) 2015 All Rights Reserved
// This code is licensed under the MIT Open Source
// license.  For more inforamation see the license
// at http://opensource.org/licenses/MIT
///////////////////////////////////////////////
List<IMyTerminalBlock> blocks = new List<IMyTerminalBlock>();

//<<<<<  Set the following names to the names of the components in the Air Lock >>>>>>//
string textAirlockName                      = "BayDoor Airlock"; 
string textPanelName                        = "LCD Panel-BayDoor-Mid";           //LCD Panel inside the airlock 
string textPanelStatusExteriorName = "LCD Panel-BayDoor-Ext";  //LCD Panel on exterior outside of airlock  
string textPanelStatusInteriorName  = "LCD Panel-BayDoor-Int";    //LCD panel on interior outside of airlock  
string textPanelStatusName              = "LCD Panel-Command-1-3";  // Text Panel for Airlock Status info  
string timerTriggerForIntDoorsOpenName = "Trigger For Bay Door Int Open";    // interior doors 
string timerTriggerForIntDoorsCloseName = "Trigger For Bay Door Int Close";    // interior doors   
string timerTriggerForExtDoorsOpenName = "Trigger For Bay Door Ext Open";  // exterior doors
string timerTriggerForExtDoorsCloseName = "Trigger For Bay Door Ext Close";  // exterior doors 
string airVentName                            = "Air Vent-BayDoor";             // air vent in the airlock 
string interiorSensorName                 = "Sensor-BayDoor-Int";        // interior sensor  
string exteriorSensorName                = "Sensor-BayDoor-Ext";      // exterior sensor  
string airlockSensorName                 = "Sensor-BayDoor-Mid";            // sensor in the airlock 

// << Do not modify here on down >> //
IMyTextPanel textPanelMid = null; 
IMyTextPanel textPanelExterior = null;  
IMyTextPanel textPanelInterior = null;  
IMyTextPanel textPanelStatus = null;  
IMyTimerBlock interiorDoorOpen = null;  
IMyTimerBlock exteriorDoorOpen = null;    
IMyTimerBlock interiorDoorClose = null;   
IMyTimerBlock exteriorDoorClose = null;     
IMySensorBlock interiorSensor = null;
IMySensorBlock exteriorSensor = null;
IMySensorBlock airlockSensor = null; 
IMyAirVent airVent = null;
ITerminalAction interiorDoorActionOpen = null; 
ITerminalAction interiorDoorActionClose = null; 
ITerminalAction exteriorDoorActionOpen = null;  
ITerminalAction exteriorDoorActionClose = null;   
ITerminalAction airVentActionPressurize = null;
ITerminalAction airVentActionDePressurize = null;
bool initializeBlocks = true;
bool inUse = false;
int exitState = 0;
int enterState = 0;
int waitCount = 0;
int waitCount1 = 0; 
int statusUpdateRate = 5;
int statusUpdateCount = 100;
int doorWaitTime = 12;
int stablizingTime = 6;
int counter = 0;

void Main(string parameter)
{
    if (initializeBlocks) 
    {
        GetBlocks();
        if (AllBlocksValid())
           initializeBlocks = false;
    }

    WriteAirlockStatus(textPanelStatus);

    if (AllBlocksValid()) 
    {
        InitializeTextPanels(); 
 
        SetInitialState();

        if (inUse)
        {
            if (enterState > 0)  RunEnteringRoutine();
            if (exitState > 0) RunExitingRoutine();
        }
    }
}

void SetInitialState()
{
    // check for disabled state and close if 10 seocnds goes by 
    if (!interiorSensor.Enabled || !exteriorSensor.Enabled || !airlockSensor.Enabled)   
    {   
        if (waitCount > 5) 
        { 
            waitCount = 0; 
            exteriorDoorActionClose.Apply(exteriorDoorClose);      
            interiorDoorActionClose.Apply(interiorDoorClose);      
        } 
        waitCount++;    
        textPanelInterior.WritePublicText("DISABLED\r\n");      
        textPanelExterior.WritePublicText("DISABLED\r\n");       
    }

    // check for reset state 
    if (!interiorSensor.IsActive && !exteriorSensor.IsActive && !airlockSensor.IsActive) 
    { 
            inUse = false;  
            exitState = 0;  
            enterState = 0; 
            exteriorDoorActionClose.Apply(exteriorDoorClose);     
            interiorDoorActionClose.Apply(interiorDoorClose);     
            airVentActionPressurize.Apply(airVent);  
    } 
 
    if (interiorSensor.IsActive && exteriorSensor.IsActive && !airlockSensor.IsActive) 
    { 
        inUse = false;   
        exitState = 0;   
        enterState = 0;  
        exteriorDoorActionClose.Apply(exteriorDoorClose);      
        interiorDoorActionClose.Apply(interiorDoorClose);      
        airVentActionPressurize.Apply(airVent);   
        textPanelInterior.WritePublicText("BLOCKED\r\n");   
        textPanelExterior.WritePublicText("BLOCKED\r\n");    
    } 
 
    if (interiorSensor.IsActive && !exteriorSensor.IsActive && !airlockSensor.IsActive)  
    {  
        if (!inUse) 
        { 
            inUse = true; 
            exitState = 1; 
            enterState = 0; 
            textPanelInterior.WritePublicText("Airlock\r\nIN USE\r\n");      
            textPanelInterior.WritePublicText("ENTERING\r\n", true);       
            textPanelExterior.WritePublicText("Airlock\r\nIN USE\r\n");       
            textPanelExterior.WritePublicText("EXITING\r\n", true);        
        } 
    } 
 
    if (!interiorSensor.IsActive && exteriorSensor.IsActive && !airlockSensor.IsActive)   
    {   
        if (!inUse)  
        {  
            inUse = true;  
            exitState = 0;  
            enterState = 1;  
            textPanelInterior.WritePublicText("Airlock\r\nIN USE\r\n");       
            textPanelInterior.WritePublicText("EXITING\r\n", true);        
            textPanelExterior.WritePublicText("Airlock\r\nIN USE\r\n");        
            textPanelExterior.WritePublicText("ENTERING\r\n", true);         
        }  
    }  
}

void RunExitingRoutine()
{
    if (exitState == 1)
    {
        textPanelInterior.WritePublicText(string.Format("PRESSURIZING - %{0}\r\nPLEASE WAIT", 
                                                                                      100.0f * airVent.GetOxygenLevel()), true); 
        exteriorDoorActionClose.Apply(exteriorDoorClose);   
        airVentActionPressurize.Apply(airVent);
        if (airVent.GetOxygenLevel() > 0.9f)
        {
            exitState = 2;
        }
    }
    else if (exitState == 2)
    {
        textPanelInterior.WritePublicText("ENTER AIRLOCK", true);
        interiorDoorActionOpen.Apply(interiorDoorOpen);  
        if (airlockSensor.IsActive)
        {  
            exitState = 3;
            waitCount = doorWaitTime;
            waitCount1 = stablizingTime;
        } 
    }
    else if (exitState == 3) 
    { 
        exteriorDoorActionClose.Apply(exteriorDoorClose);     
        interiorDoorActionClose.Apply(interiorDoorClose);   
        if (waitCount > 0)
        {
            textPanelMid.WritePublicText(string.Format("Waiting on Doors - {0}\r\nPLEASE WAIT", waitCount), true);      
            waitCount--;
        }
        else
        {
            airVentActionDePressurize.Apply(airVent); 
            if (airVent.GetOxygenLevel() < 0.1f) 
            { 
                if (waitCount1 > 0)
                { 
                    textPanelMid.WritePublicText(string.Format("Stablizing - {0}\r\nPLEASE WAIT", waitCount1), true);       
                    waitCount1--;
                }
                else
                {
                    exitState = 4; 
                }
            }
            else
            {
                textPanelMid.WritePublicText(string.Format("DEPRESSURIZING - %{0}\r\nPLEASE WAIT",  
                                                                                         100.0f * airVent.GetOxygenLevel()), true);      
            }
        } 
    }
    else if (exitState == 4)  
    {  
        textPanelMid.WritePublicText("EXIT AIRLOCK", true);   
        exteriorDoorActionOpen.Apply(exteriorDoorOpen);     
        interiorDoorActionClose.Apply(interiorDoorClose);   
        if (exteriorSensor.IsActive)
        {    
            exitState = 5;    
        }   
    }
    else if (exitState == 5)   
    {
        if (!exteriorSensor.IsActive && !airlockSensor.IsActive) 
        {   
            inUse = false;
            exitState = 0;     
        }    
    }  
}         

void RunEnteringRoutine() 
{ 
    if (enterState == 1) 
    { 
        textPanelExterior.WritePublicText(string.Format("DEPRESSURIZING - %{0}\r\nPLEASE WAIT", 
                                                                                       100.0f * airVent.GetOxygenLevel()), true);   
        interiorDoorActionClose.Apply(interiorDoorClose);    
        exteriorDoorActionClose.Apply(exteriorDoorClose);     
        airVentActionDePressurize.Apply(airVent); 
        if (airVent.GetOxygenLevel() < 0.1f) 
        { 
            enterState = 2; 
            waitCount = stablizingTime;
        } 
    } 
    else if (enterState == 2) 
    { 
        if (waitCount > 0)
        {
            textPanelExterior.WritePublicText(string.Format("Stablizing - {0}\r\nPLEASE WAIT", waitCount), true);  
            waitCount--;
        }
        else
        {
            exteriorDoorActionOpen.Apply(exteriorDoorOpen);  
            interiorDoorActionClose.Apply(interiorDoorClose);   
            textPanelExterior.WritePublicText("ENTER AIRLOCK", true); 
            if (airlockSensor.IsActive) 
            {   
                enterState = 3; 
                waitCount = doorWaitTime;
            }  
        }
    } 
    else if (enterState == 3)  
    {  
        exteriorDoorActionClose.Apply(exteriorDoorClose);      
        interiorDoorActionClose.Apply(interiorDoorClose);    
        if (waitCount > 0)
        {
            textPanelMid.WritePublicText(string.Format("Waiting on Door - {0}\r\nPLEASE WAIT", waitCount), true);     
            waitCount--;
        }
        else
        {
            textPanelMid.WritePublicText(string.Format("PRESSURIZING - %{0}\r\nPLEASE WAIT", 
                                                                                    100.0f * airVent.GetOxygenLevel()), true);     
            airVentActionPressurize.Apply(airVent);  
            if (airVent.GetOxygenLevel() > 0.9f)  
            {  
                enterState = 4;  
            }  
        } 
    }
    else if (enterState == 4)   
    {   
        textPanelMid.WritePublicText("EXIT AIRLOCK", true);    
        interiorDoorActionOpen.Apply(interiorDoorOpen);    
        exteriorDoorActionClose.Apply(exteriorDoorClose);      
        if (interiorSensor.IsActive) 
        {     
            enterState = 5;     
        }                  
    } 
    else if (enterState == 5)    
    { 
        if (!interiorSensor.IsActive && !airlockSensor.IsActive)  
        {    
            inUse = false; 
            enterState = 0;      
        }     
    }   
}         

void InitializeTextPanels()
{
    if (inUse)
    {
        textPanelMid.WritePublicText("Airlock\r\nIN USE\r\n");        
        textPanelInterior.WritePublicText("Airlock\r\nIN USE\r\n");       
        textPanelExterior.WritePublicText("Airlock\r\nIN USE\r\n");        
    }
    else
    {
        textPanelMid.WritePublicText("Airlock\r\nAVAILABLE\r\n");         
        textPanelInterior.WritePublicText("Airlock\r\nAVAILABLE\r\n");        
        textPanelExterior.WritePublicText("Airlock\r\nAVAILABLE\r\n");         
    }
    if (exitState > 0)
    {
        textPanelMid.WritePublicText("EXITING\r\n", true);         
        textPanelInterior.WritePublicText("EXITING\r\n", true);        
        textPanelExterior.WritePublicText("EXITING\r\n", true);         
    }
    else if (enterState > 0)
    {
        textPanelMid.WritePublicText("ENTERING\r\n", true);         
        textPanelInterior.WritePublicText("ENTERING\r\n", true);        
        textPanelExterior.WritePublicText("ENTERING\r\n", true);         
    }
}

void WriteAirlockStatus(IMyTextPanel panel)
{
    if (null != panel)  
    {  
        if (statusUpdateCount > statusUpdateRate)
        {
            statusUpdateCount = 0; 
            counter++; 
         
            //clear the text  
            panel.WritePublicText(string.Format("{0} - {1}",textAirlockName, counter));           
            panel.WritePublicText("\r\n***********************\r\n", true);            
  
            WriteDebugText(panel, string.Format("AirPressure = {0}\r\n", airVent.GetOxygenLevel()));  
            if (exitState > 0) 
            { 
                WriteDebugText(panel, string.Format("state = Exit = {0}\r\n", exitState));   
            } 
            else 
            { 
                WriteDebugText(panel, string.Format("state = Enter = {0}\r\n", enterState));    
            } 
 
            WriteTextPanelStatus(panel, textPanelMid, "Airlock Text Panel");    
            WriteTextPanelStatus(panel, textPanelInterior, "Interior Text Panel");   
            WriteTextPanelStatus(panel, textPanelExterior, "Exterior Text Panel");    
          
            //Write open/closed status for each door 
            WriteTimerStatus(panel, interiorDoorOpen, "Interior Door Open Trigger");  
            WriteTimerStatus(panel, interiorDoorClose, "Interior Door Close Trigger");   
            WriteTimerStatus(panel, exteriorDoorOpen, "Exterior Door Open Trigger"); 
            WriteTimerStatus(panel, exteriorDoorClose, "Exterior Door Close Trigger");  
            WriteSensorStatus(panel, interiorSensor, "Interior Sensor"); 
            WriteSensorStatus(panel, airlockSensor, "Airlock Sensor");  
            WriteSensorStatus(panel, exteriorSensor, "Exterior Sensor"); 
            WriteAirVentStatus(panel, airVent, "Air Vent"); 
            WriteActionStatus(panel, interiorDoorActionOpen, "Int Door Open Action"); 
            WriteActionStatus(panel, interiorDoorActionClose, "Int Door Close Action");  
            WriteActionStatus(panel, exteriorDoorActionOpen, "Ext Door Open Action");  
            WriteActionStatus(panel, exteriorDoorActionClose, "Ext Door Close Action");  
            WriteActionStatus(panel, airVentActionPressurize, "Air Vent Pressurize Action");   
            WriteActionStatus(panel, airVentActionDePressurize, "Air Vent DePressurize Action");   
        }
        else
        {
            statusUpdateCount++;
        }
    }
}

void WriteDebugText(IMyTextPanel panel, string text)
{
    panel.WritePublicText(text, true);        
}

void UpdateAirlockStatus(IMyTextPanel textPanel, IMyDoor door)
{
    if(null != door && null != textPanel)
    {
        if (door.Open)
        {
            //textPanel.WritePublicText("WARNING DO NOT OPEN");
            //textPanel.BackgroundColor() = "Red";    
        }
        else
        {
            //textPanel.WritePublicText("SAFE TO OPEN"); 
            //textPanel.BackgroundColor() = "Green";     
        }
    }
    else if (null != textPanel)
    {
        textPanel.WritePublicText("ERROR");
    }
}

void GetBlocks()
{
    blocks.Clear();
    GridTerminalSystem.GetBlocksOfType<IMyTextPanel>(blocks);
    for (int i = 0; i < blocks.Count; i++)
    {
        if (0 == string.Compare(blocks[i].CustomName , textPanelStatusName)) 
        { 
            textPanelStatus = blocks[i] as IMyTextPanel;  
        } 
        if (0 == string.Compare(blocks[i].CustomName , textPanelName))
        {
            textPanelMid = blocks[i] as IMyTextPanel; 
        }
        if (0 == string.Compare(blocks[i].CustomName , textPanelStatusInteriorName)) 
        { 
            textPanelInterior = blocks[i] as IMyTextPanel;  
        }
        if (0 == string.Compare(blocks[i].CustomName , textPanelStatusExteriorName)) 
        { 
            textPanelExterior = blocks[i] as IMyTextPanel;  
        }
    }

    blocks.Clear(); 
    GridTerminalSystem.GetBlocksOfType<IMyTimerBlock>(blocks); 
    for (int i = 0; i < blocks.Count; i++) 
    { 
        if (0 == string.Compare(blocks[i].CustomName , timerTriggerForIntDoorsOpenName)) 
        { 
            interiorDoorOpen = blocks[i] as IMyTimerBlock; 
            interiorDoorActionOpen = interiorDoorOpen.GetActionWithName("TriggerNow"); 
        } 
        if (0 == string.Compare(blocks[i].CustomName , timerTriggerForIntDoorsCloseName))  
       {  
            interiorDoorClose = blocks[i] as IMyTimerBlock;  
            interiorDoorActionClose = interiorDoorClose.GetActionWithName("TriggerNow");  
        }  
        if (0 == string.Compare(blocks[i].CustomName , timerTriggerForExtDoorsOpenName))  
        {  
            exteriorDoorOpen = blocks[i] as IMyTimerBlock;  
            exteriorDoorActionOpen = exteriorDoorOpen.GetActionWithName("TriggerNow");  
        }  
        if (0 == string.Compare(blocks[i].CustomName , timerTriggerForExtDoorsCloseName))   
        {   
            exteriorDoorClose = blocks[i] as IMyTimerBlock;   
            exteriorDoorActionClose = exteriorDoorClose.GetActionWithName("TriggerNow");   
        }   
    }         
    
    blocks.Clear();
    GridTerminalSystem.GetBlocksOfType<IMySensorBlock>(blocks);
    for (int i = 0; i < blocks.Count; i++)
    {
        if (0 == string.Compare(blocks[i].CustomName , interiorSensorName))  
        {  
            interiorSensor = blocks[i] as IMySensorBlock;  
        }  
        if (0 == string.Compare(blocks[i].CustomName , exteriorSensorName))   
        {   
            exteriorSensor = blocks[i] as IMySensorBlock;  
        }
        if (0 == string.Compare(blocks[i].CustomName , airlockSensorName))   
        {   
            airlockSensor = blocks[i] as IMySensorBlock;   
        }   
    }
    
    blocks.Clear(); 
    GridTerminalSystem.GetBlocksOfType<IMyAirVent>(blocks); 
    for (int i = 0; i < blocks.Count; i++) 
    { 
        if (0 == string.Compare(blocks[i].CustomName , airVentName))   
        {   
            airVent = blocks[i] as IMyAirVent;   
            airVentActionPressurize = airVent.GetActionWithName("Depressurize_Off");   
            airVentActionDePressurize = airVent.GetActionWithName("Depressurize_On");  
        }   
    }
}

bool AllBlocksValid()
{
    if (null != textPanelStatus &&
        null != textPanelMid &&
        null != textPanelExterior &&
        null != textPanelInterior &&
        null != interiorDoorOpen &&
        null != interiorDoorClose && 
        null != exteriorDoorOpen &&
        null != exteriorDoorClose && 
        null != interiorSensor &&
        null != exteriorSensor &&
        null != airlockSensor && 
        null != airVent &&
        null != interiorDoorActionOpen &&
        null != interiorDoorActionClose &&
        null != exteriorDoorActionOpen &&
        null != exteriorDoorActionClose &&
        null != airVentActionPressurize &&
        null != airVentActionDePressurize)
    {
        return true;
    }

    return false;
}
void WriteTimerStatus(IMyTextPanel textPanelMain, IMyTimerBlock door, string doorName)
{
    if (null == door) 
    { 
        if (!airVent.Enabled)   
        {   
            textPanelMain.WritePublicText(string.Format("{0} Status\t::\tDISABLED\r\n", doorName), true);    
        }   
        else   
        {   
            textPanelMain.WritePublicText(string.Format("{0} Status\t::\tBAD DOOR\r\n", doorName), true);
        }
    }         
    else
    {
        textPanelMain.WritePublicText(string.Format("{0} Status\t::\tOK\r\n", doorName), true); 
    }  
}
void WriteActionStatus(IMyTextPanel textPanelMain, ITerminalAction door, string actionName) 
{ 
    if (null != door)  
    {  
        textPanelMain.WritePublicText(string.Format("{0} Status\t::\tOK\r\n", actionName), true);  
    }  
    else  
    {   
        textPanelMain.WritePublicText(string.Format("{0} Status\t::\tBAD ACTION\r\n", actionName), true);   
    }   
 }

void WriteTextPanelStatus(IMyTextPanel textPanelMain, IMyTextPanel textPanel, string name)
{
    if (null != textPanel)
    {
        if (!textPanel.Enabled)   
        {   
            textPanelMain.WritePublicText(string.Format("{0} Status\t::\tDISABLED\r\n", name), true);    
        }   
        else   
        {   
            textPanelMain.WritePublicText(string.Format("{0} Status\t::\tOK\r\n", name), true);
        }
    }
    else
    {
        textPanelMain.WritePublicText(string.Format("{0} Status\t::\tBAD PANEL\r\n", name), true); 
    }
}

void WriteSensorStatus(IMyTextPanel textPanelMain, IMySensorBlock sensor, string name) 
{ 
    if (null != sensor) 
    { 
        if (!sensor.Enabled)   
        {   
            textPanelMain.WritePublicText(string.Format("{0} Status\t::\tDISABLED\r\n", name), true);    
        }   
        else   
        {   
            textPanelMain.WritePublicText(string.Format("{0} Status\t::\tOK\r\n", name), true); 
        }
    } 
    else 
    { 
        textPanelMain.WritePublicText(string.Format("{0} Status\t::\tBAD SENSOR\r\n", name), true);  
    } 
}

void WriteAirVentStatus(IMyTextPanel textPanelMain, IMyAirVent airVent, string name)
{
    if (null != airVent)  
    {  
        if (!airVent.Enabled)   
        {   
            textPanelMain.WritePublicText(string.Format("{0} Status\t::\tDISABLED\r\n", name), true);    
        }   
        else   
        {   
            textPanelMain.WritePublicText(string.Format("{0} Status\t::\tOK\r\n", name), true);  
        }
    }  
    else  
    {  
        textPanelMain.WritePublicText(string.Format("{0} Status\t::\tBAD SENSOR\r\n", name), true);   
    } 
}