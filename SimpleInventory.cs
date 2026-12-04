/*
By: Silver
Version: 1.00

About:
Shows a list of inventory items. Optionally also shows ice in the  oxygen generator.

Instructions:
- Make sure that you are the owner of this program block or it may not find the blocks.
- Configure settings as needed.
*/

// Settings
const string LCD_NAME            = "Wide LCD Left"; // Name of the LCD
const int LCD_WIDTH                = 50;
const string EMPTY_TEXT         = "You have no cargo.";
//////////////////////////////////////////////////////////////////////////////////////////////////////////////// 
// DO NOT EDIT BELOW THIS LINE
////////////////////////////////////////////////////////////////////////////////////////////////////////////////
void Main() 
{ 
    // Variables
    List<IMyTerminalBlock> cargosList = new List<IMyTerminalBlock>(); 
    GridTerminalSystem.GetBlocksOfType<IMyCargoContainer>(cargosList); 
    Dictionary<String,float> allItems = new Dictionary<String,float>();  
	 
    List<IMyInventoryItem> items; 
    for(int c=0; c<cargosList.Count;c++) 
    { 
        IMyTerminalBlock cargo = cargosList[c]; 
        items = new List<IMyInventoryItem>(); 
        items = cargo.GetInventory(0).GetItems(); 
 
        // Add cargo-items to the dictionary
        for(int i=0; i<items.Count; i++)  
        {  
            			string itemName = items[i].Content.SubtypeName; 
            			float itemAmount = (float)items[i].Amount; 
		 
            			if (!allItems.ContainsKey(itemName)) 
            			   allItems[itemName] = itemAmount;
            			else 
            			   allItems[itemName] += itemAmount;
        } 
    } 

    List<string> textLines = new List<string>();
    		var enumerator = allItems.GetEnumerator();   
    		while (enumerator.MoveNext())  
    		{  
        			var kvp = enumerator.Current; // kvp = KeyValuePair 
			  
        			string line = kvp.Key; 
        			line = line.PadRight(LCD_WIDTH - line.Length, '.') + FormatAmount(kvp.Value); 
        textLines.Add(line);
    		} 
 
    // Add 'empty-item' if the list is empty.
    if (textLines.Count == 0)
        textLines.Add(EMPTY_TEXT);

    // Sort the items by name and convert them to a string.
    textLines.Sort();
    string text = String.Join("\n", textLines.ToArray());

    // Show text on LCD
    RenderText(text);
}

void RenderText(string text) 
{ 
    IMyTextPanel display = GridTerminalSystem.GetBlockWithName(LCD_NAME) as IMyTextPanel;
    if (display == null) { throw new Exception("LCD-block not found! Check ownership & LCD name"); } 
    display.WritePublicText(text, false);      
    display.ShowPublicTextOnScreen();          
    display.UpdateVisual();  
}
 
string FormatAmount(float amount) 
{ 
    	if (amount > 1000) 
        		return ((int)(amount / 1000) + "k").ToString();
    	else 
        		return amount.ToString(); 
}