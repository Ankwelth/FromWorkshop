////////////////////////////////////////////
//
//  Writer : Multie9000
//
//  Date : 13.01.2016
//
//  Version : 1
//
///////////////////////////////////////////
//  Type:Ore/Componet/Ammo/Gun 





void Main(string argument) 
{ 
	string error = ""; 
	 
	List<IMyTerminalBlock> lcds = new List<IMyTerminalBlock>(); 
	GridTerminalSystem.GetBlocksOfType<IMyTextPanel>(lcds); 
	foreach (IMyTerminalBlock lcdT in lcds) 
	{ 
		var lcd = lcdT as IMyTextPanel; 
		string type = lcd.GetPublicTitle(); 
		if (type == "Ore" || type == "Component" || type == "Ammo" || type == "Gun") 
		{ 
			string  content= "Type : " + type + "\n"; 
			List<Entrie> entries = new List<Entrie>(); 
			List<IMyInventoryItem> items = getItemsContainsName("container",type); 
			foreach (IMyInventoryItem item in items) 
			{ 
				Entrie ent = getEntrieWithName(entries,item.Content.SubtypeName); 
				if (ent != null) 
				{ 
					ent.Count += Convert.ToDouble(item.Amount.ToString()); 
				} 
				else 
				{ 
					var e = new Entrie(); 
					e.Name = item.Content.SubtypeName; 
					e.Count = Convert.ToDouble(item.Amount.ToString()); 
					entries.Add(e); 
				} 
			} 
			foreach (Entrie e in entries) 
			{ 
				double countT = e.Count / 1000; 
				content +="    " + e.Name + "   :   " + Math.Round(countT,2).ToString() + " T\n"; 
			} 
			lcd.WritePublicText(content);  
			lcd.ShowPublicTextOnScreen();  
		} 
	} 
} 
 
List<IMyInventoryItem> getItemsContainsName(string BlocksName,string Name) 
{ 
	List<IMyInventoryItem>items = new List<IMyInventoryItem>(); 
	List<IMyTerminalBlock> blocks = new List<IMyTerminalBlock>(); 
	GridTerminalSystem.SearchBlocksOfName(BlocksName,blocks); 
	foreach (IMyTerminalBlock block in blocks) 
	{ 
		if (block.HasInventory()) 
		{ 
			for (int a = 0; a < block.GetInventoryCount(); a++) 
			{ 
				var b = block.GetInventory(a).GetItems(); 
				foreach (IMyInventoryItem c in b) 
				{ 
					if (c.Content.ToString().Contains(Name)) 
					{ 
						items.Add(c); 
					} 
				} 
			} 
			 
		} 
	} 
	return items; 
} 
Entrie getEntrieWithName(List<Entrie> list, string Name) 
{ 
	foreach (Entrie e in list) 
	{ 
		if (e.Name == Name) 
			return e; 
	} 
	return null; 
} 
class Entrie 
{ 
	public string Name { get; set; } 
	public double Count {get; set;} 
} 
