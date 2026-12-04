/* 
Configurable automatic load/unload to get exact number of items in container [in-game script by MMaster] 
 
Automatically loads/unloads items from station container to ship container. Works through connectors! 
Tries to get to exact counts of items in ship container.     
 
Thanks a lot to these which I heavily used to construct this:  
    Crafting Components Quotas by Span  
    Programming #4 - Ensure Minimum Items by PilotError42  
  
 
 
 
 
Set ship container and station container names below. 
Set item numbers below in Setup() section. 
Set enable_debug = false; if you don't want to get info displayed on your antenna. 
*/ 
bool enable_debug = true;  
  
// EDIT these 2 values 
string shipContainer = "Skeleton Container"; 
string stationContainer = "Storage Container";  
 
// DON'T touch these few lines 
List<int> itemQuota = new List<int>();     
List<string> itemName = new List<string>();      
  
void Setup() {  
/* EDIT _ONLY_ itemQuota NUMBERS BELOW: 
 *      Set exact item quota you want to have in your container  
 * 
 * Advanced: you can add other modded items if you know how they are called 
 */  
        itemName.Add("Ore Stone"); 
        itemQuota.Add(0); 
        itemName.Add("Ore Iron"); 
        itemQuota.Add(0); 
        itemName.Add("Ore Nickel"); 
        itemQuota.Add(0); 
        itemName.Add("Ore Cobalt"); 
        itemQuota.Add(0); 
        itemName.Add("Ore Magnesium"); 
        itemQuota.Add(0); 
        itemName.Add("Ore Silicon"); 
        itemQuota.Add(0); 
        itemName.Add("Ore Silver"); 
        itemQuota.Add(0); 
        itemName.Add("Ore Gold"); 
        itemQuota.Add(0); 
        itemName.Add("Ore Platinum"); 
        itemQuota.Add(0); 
        itemName.Add("Ore Uranium"); 
        itemQuota.Add(0); 
        itemName.Add("Ingot Stone"); 
        itemQuota.Add(0); 
        itemName.Add("Ingot Iron"); 
        itemQuota.Add(0); 
        itemName.Add("Ingot Nickel"); 
        itemQuota.Add(0); 
        itemName.Add("Ingot Cobalt"); 
        itemQuota.Add(0); 
        itemName.Add("Ingot Magnesium"); 
        itemQuota.Add(0); 
        itemName.Add("Ingot Silicon"); 
        itemQuota.Add(0); 
        itemName.Add("Ingot Silver"); 
        itemQuota.Add(0); 
        itemName.Add("Ingot Gold"); 
        itemQuota.Add(0); 
        itemName.Add("Ingot Platinum"); 
        itemQuota.Add(0); 
        itemName.Add("Ingot Uranium"); 
        itemQuota.Add(10); 
        itemName.Add("Construction");    
        itemQuota.Add(4000); 
        itemName.Add("MetalGrid");    
        itemQuota.Add(500); 
        itemName.Add("InteriorPlate");    
        itemQuota.Add(4000); 
        itemName.Add("SteelPlate");    
        itemQuota.Add(10000); 
        itemName.Add("Girder");    
        itemQuota.Add(500); 
        itemName.Add("SmallTube");    
        itemQuota.Add(500); 
        itemName.Add("LargeTube");    
        itemQuota.Add(100); 
        itemName.Add("Motor");    
        itemQuota.Add(500); 
        itemName.Add("Display");    
        itemQuota.Add(100); 
        itemName.Add("BulletproofGlass");    
        itemQuota.Add(100); 
        itemName.Add("Computer");    
        itemQuota.Add(1000); 
        itemName.Add("Reactor");    
        itemQuota.Add(1000); 
        itemName.Add("Thrust");    
        itemQuota.Add(1000); 
        itemName.Add("GravityGenerator");    
        itemQuota.Add(40); 
        itemName.Add("Medical");    
        itemQuota.Add(40); 
        itemName.Add("RadioCommunication");    
        itemQuota.Add(100); 
        itemName.Add("Detector");    
        itemQuota.Add(20); 
        itemName.Add("Explosives");    
        itemQuota.Add(0); 
        itemName.Add("Scrap");    
        itemQuota.Add(0); 
        itemName.Add("SolarCell");    
        itemQuota.Add(100); 
        itemName.Add("PowerCell");    
        itemQuota.Add(100); 
        itemName.Add("RifleGun");    
        itemQuota.Add(0); 
        itemName.Add("AutomaticRifleItem");    
        itemQuota.Add(0); 
        itemName.Add("RocketLauncher");    
        itemQuota.Add(0); 
        itemName.Add("AutomaticRocketLauncher");    
        itemQuota.Add(0); 
        itemName.Add("WelderItem");    
        itemQuota.Add(0); 
        itemName.Add("AngleGrinderItem");    
        itemQuota.Add(0); 
        itemName.Add("HandDrillItem");    
        itemQuota.Add(0); 
        itemName.Add("CubePlacerItem");    
        itemQuota.Add(0); 
        itemName.Add("NATO_5p56x45mm");    
        itemQuota.Add(0); 
        itemName.Add("NATO_25x184mm");    
        itemQuota.Add(0); 
        itemName.Add("Missile200mm");   
        itemQuota.Add(0); 
    
//  
// NO MORE EDITING BELOW THIS  
//  
}  
  
void Main() {  
    // source container is container on station  
    IMyTerminalBlock srcBlk = GridTerminalSystem.GetBlockWithName(stationContainer);  
    // destination container is container on ship (being restocked / unloaded)  
    IMyTerminalBlock dstBlk = GridTerminalSystem.GetBlockWithName(shipContainer);    
    if (srcBlk == null) {  
        debug("Station container not found");  
        return;  
    }  
    if (dstBlk == null) {  
        debug("Ship container not found");  
        return;  
    }  
    IMyInventory source = (srcBlk as IMyInventoryOwner).GetInventory(0);   
    IMyInventory dest = (dstBlk as IMyInventoryOwner).GetInventory(0);    
      
    Setup();  
    bool repeat = true;  
    int loops = 0;  
    // repeating disabled for now  
    while (repeat && loops < 1) {  
        loops++;  
        repeat = false;  
        for (int i=0; i<itemName.Count; i++) {  
            if (!ensureAmount(source, dest, itemName[i], itemQuota[i])) {  
                repeat = true;  
            }  
        }  
    }  
      
     if (!shouldReset) {  
        debug("Done.");  
        shouldReset = true;  
    }  
}   
  
bool shouldReset = true;  
  
bool ensureAmount(IMyInventory source, IMyInventory dest, string itemType, int num) {  
    if(shouldReset) {   
        resetDebugger();   
        debug("Transporting");   
        shouldReset = false;   
    }  
  if (cmpItemCount ( dest, itemType, num) > 0) {   
        //transfer 1 of the item   
        int? index = indexOfItem(dest, itemType);   
        if (index == null) {  
            debug("Unloading " + itemType + " not found");  
            return true;   
        }  
        debug("Unloading " + (-num + numberOfItemInContainer(dest, itemType)) + " of " + itemType);   
        dest.TransferItemTo(source, (int)index, null, true, (int)(-num + numberOfItemInContainer(dest, itemType)) );   
        return false;  
    }    
   
  if (cmpItemCount ( dest, itemType, num) < 0) {  
        //transfer 1 of the item  
        int? index = indexOfItem(source, itemType);  
        if (index == null) {  
            debug("Loading " + itemType + " not found");  
            return true;  
        }  
        debug("Loading " + (num - numberOfItemInContainer(dest, itemType)) + " of " + itemType);  
        source.TransferItemTo(dest, (int)index, null, true, (int)(num - numberOfItemInContainer(dest, itemType)) );  
        return false;  
    }   
    return true;  
}     
  
Nullable <int> indexOfItem( IMyInventory source, string item) {  
    List<IMyInventoryItem> items = source.GetItems();  
    string[] splitName = item.Split(' '); 
 
    if (splitName.Length == 1) { 
        for (int c = 0; c < items.Count; c++) {  
            if (items[c].Content.SubtypeId.ToString().Equals(item))  
                return c;  
        }  
    } 
    if (splitName.Length == 2) { 
        for (int c = 0; c < items.Count; c++ )  {  
            if (items[c].Content.SubtypeId.ToString().Equals(splitName[1])  
                    && items[c].Content.ToString().Contains(splitName[0]) ) {  
                return c; 
            }   
        }  
    } 
  
    return null;  
}  
  
int cmpItemCount(IMyInventory inventoryToSearch, string itemName, int minAmount) {   
    int num = numberOfItemInContainer (inventoryToSearch, itemName);  
    if (num > minAmount) {  
        return 1;  
    } else {  
        if (num < minAmount) {  
            return -1;  
        } else {  
            return 0;  
        }  
    }  
}   
   
int numberOfItemInContainer( IMyInventory inventoryToSearch, string itemName) {   
    int total = 0;   
    List<IMyInventoryItem> items = inventoryToSearch.GetItems();  
    string[] splitName = itemName.Split(' '); 
 
    if (splitName.Length == 1) { 
        for (int c = 0; c < items.Count; c++ )  {  
            if (items[c].Content.SubtypeId.ToString().Equals( itemName) ) {  
                total += (int)(items[c].Amount);  
            }   
        }  
    } 
    if (splitName.Length == 2) { 
        for (int c = 0; c < items.Count; c++ )  {  
            if (items[c].Content.SubtypeId.ToString().Equals(splitName[1])  
                    && items[c].Content.ToString().Contains(splitName[0]) ) {  
                total += (int)(items[c].Amount);  
            }   
        }  
    } 
  
    return total;  
}  
  
//debugging code:    
IMyTerminalBlock antenna = null;    
    
void resetDebugger() {    
    debug("", false);    
}    
   
void debug(string line, bool append = true) {    
    if (!enable_debug)  
        return;  
    //make sure we have the antenna, but only do it once   
    if (antenna == null) {    
        List <IMyTerminalBlock> ants = new List<IMyTerminalBlock>();    
        GridTerminalSystem.GetBlocksOfType<IMyRadioAntenna>(ants);    
        if (ants.Count > 0)    
            antenna = ants[0];    
    }    
       
    //give up if there are no antennas   
    if (antenna == null)    
        return;    
      
    antenna.SetCustomName( (append? antenna.CustomName + "\n" : "") + line );   
}  