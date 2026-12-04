/*
 *   R e a d m e
 *   -----------
 *   Version 1.0
 *   
 *   All credit to etopsirhc's Transmitter and Receiver script for inspiration and my starting point
 *   https://steamcommunity.com/sharedfiles/filedetails/?id=1287452364
 *   
 *   Usage:
 *    To receive messages:
 *     Create a programmable block with this script
 *     Create timer blocks to perform actions that you want to remotely activate
 *     Create an active antenna (it does not have to broadcast)
 *     Assign this programmable block to the the antenna
 *    
 *    To send messages:
 *     Create a programmable block with this script
 *     Create an active antenna (it does have to broadcast)
 *     Call this programmable block with the name of a timer block on the _REMOTE_ grid
 *    
 *    This script can send and receive messages, so you only need one per grid
 *    
 *    There are some configurable settings below, but none are required
 *    
 */
// Default antenna to try to use; if it is not set or it is unavailable then the script will look for the best antenna
string preferredAntennaName = "";

// Set the name of an LCD panel if you want to display the activity log
string broadcastLogPanel = "";

// You can change this if you are using the messagesPanel and want to keep more than the last 512 characters
const int maxMessageLogLength = 512;

// By default the PB can transmit and receive, if you only want it to transmit set this to true
bool onlyTransmit = false;

// This is probably only useful if you are going to send A LOT (or maybe on a server?)
bool cacheTransmitter = false;

// END OF OPTIONS

IMyTextPanel messagesPanel = null;
IMyRadioAntenna cachedTransmitter = null;

void BroadcastLog(String msg)
{
    if (messagesPanel != null)
    {
        try
        {
            String currentText = messagesPanel.GetPublicText();
            currentText = msg + "\n" + currentText;
            if(currentText.Length > maxMessageLogLength)
            {
                currentText = currentText.Substring(0, maxMessageLogLength);
            }
            messagesPanel.ShowPublicTextOnScreen();
            messagesPanel.WritePublicText(currentText, false);
        } catch
        {
            Echo("Exception caught trying to display log message");
        }
    }
}

IMyRadioAntenna FindBestAntenna()
{
    IMyRadioAntenna foundTransmitter = null;

    if(cachedTransmitter != null)
    {
        // If we have a cached transmitter, and it is working and broadcasting then we use it
        if (cachedTransmitter.IsWorking && cachedTransmitter.IsBroadcasting)
        {
            return cachedTransmitter;
        }
    }

    if(!String.IsNullOrWhiteSpace(preferredAntennaName))
    {
        foundTransmitter = GridTerminalSystem.GetBlockWithName(preferredAntennaName) as IMyRadioAntenna;
    }

    if (foundTransmitter == null)
    {
        float maxRange = 0.0f;
        List<IMyTerminalBlock> radioAntennas = new List<IMyTerminalBlock>();
        GridTerminalSystem.GetBlocksOfType<IMyRadioAntenna>(radioAntennas);
        foreach(IMyTerminalBlock block in radioAntennas)
        {
            IMyRadioAntenna antenna = block as IMyRadioAntenna;
            float radioRange = antenna.Radius;
            if (radioRange > maxRange && antenna.IsWorking && antenna.IsBroadcasting)
            {
                foundTransmitter = antenna;
                maxRange = radioRange;
            }
        }
    }

    if(cacheTransmitter && foundTransmitter != null)
    {
        cachedTransmitter = foundTransmitter;
    }

    return foundTransmitter;
}

void ActivateTimer(String timerName)
{
    IMyTimerBlock trigger = GridTerminalSystem.GetBlockWithName(timerName) as IMyTimerBlock;
    if (trigger != null)
    {
        try
        {
            trigger.ApplyAction("TriggerNow");
        }
        catch
        {
            BroadcastLog("ERR: recieved " + timerName + ", however that is not recognised as a timer.");
        }
    } else
    {
        BroadcastLog("ERR: Attempted to activate " + timerName + " but the timer was not found on this grid.");
    }
}

public Program()
{
    if (!String.IsNullOrWhiteSpace(broadcastLogPanel))
    {
        messagesPanel = GridTerminalSystem.GetBlockWithName(broadcastLogPanel) as IMyTextPanel;
    }

    if(cacheTransmitter)
    {
        FindBestAntenna();
    }
}

public void Main(string argument)
{
    if(String.IsNullOrWhiteSpace(argument))
    {
        BroadcastLog("Cannot send or receive an empty message.");
        return;
    }

    if(argument.StartsWith("msg:"))
    {
        if(onlyTransmit)
        {
            return;
        }
        // we are receiving a broadcast message
        String timerToActivate = argument.Substring(4);
        if (!String.IsNullOrWhiteSpace(timerToActivate))
        {
            BroadcastLog("Received: " + timerToActivate);
            ActivateTimer(timerToActivate);
        }
    } else
    {
        // we are sending a broadcast message
        BroadcastLog("Broadcasting: " + argument);
        IMyRadioAntenna radio = FindBestAntenna();
        if(radio != null)
        {
            try
            {
                radio.TransmitMessage("msg:" + argument);
            } catch
            {
                Echo("Exception caught trying to send message");
            }
        } else
        {
            BroadcastLog("ERR: Unable to find a broadcasting antenna.");
        }
    }
}
