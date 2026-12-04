
List<T> gts<T>(Func<T, bool> b = null) where T : class
{
    b = b ?? (x => true);
    List<T> l = new List<T>();

    Func<T, bool> f = x =>
        (x as IMyTerminalBlock).IsSameConstructAs(Me);

    GridTerminalSystem.GetBlocksOfType(l, k => f(k) && b(k));

    return l;
}

int g_on = 90; // Generator activation percentage
int r_on = 70; // Reactor activation percentage

public Program()
{
    Runtime.UpdateFrequency = UpdateFrequency.Update100;
}

public void Main(string arg)
{
    /* Programmable Block screen */
    var m = Me.GetSurface(0);

    m.FontSize = 26.4f / 20;
    m.ContentType = ContentType.TEXT_AND_IMAGE;
    m.Alignment = TextAlignment.CENTER;
    m.TextPadding = 0;
    m.Font = "";

    /* Reactors */
    var reactors = gts<IMyReactor>(b => b.IsFunctional);

    /* Generators (Hydrogen Engines) */
    var engines = gts<IMyPowerProducer>(b =>
        b.IsFunctional &&
        b.BlockDefinition.TypeIdString.Contains("HydrogenEngine"));

    /* Batteries */
    var batterys = gts<IMyBatteryBlock>(b => b.IsFunctional);

    /* Variables */
    double cpr = 0;
    double totalStored = 0;
    double totalCapacity = 0;

    string r_status = "";
    string g_status = "";
    string ERROR = "";
    string screen = "";

    /* Combined battery charge */
    foreach (var battery in batterys)
    {
        totalStored += battery.CurrentStoredPower;
        totalCapacity += battery.MaxStoredPower;
    }

    bool validBatteries = totalCapacity > 0;

    if (validBatteries)
    {
        cpr = (totalStored / totalCapacity) * 100;

        screen += $" Batteries {batterys.Count}: {Math.Round(cpr, 1)} %\n";
        screen += $" Stored: {Math.Round(totalStored, 2)} MWh\n";
        screen += $" Capacity: {Math.Round(totalCapacity, 2)} MWh\n\n";
    }
    else
    {
        ERROR += "No valid batteries found\n";
    }

    /* Generator control */
    if (engines.Count > 0)
    {
        if (validBatteries)
        {
            if (cpr < g_on)
            {
                foreach (var gen in engines)
                    gen.ApplyAction("OnOff_On");

                g_status = "ON";
            }
            else
            {
                foreach (var gen in engines)
                    gen.ApplyAction("OnOff_Off");

                g_status = "OFF";
            }
        }
        else
        {
            g_status = "UNCHANGED";
        }

        screen += $" Generators {engines.Count} {g_status}\n" +
                  $" Start at {g_on} %\n\n";
    }
    else
    {
        ERROR += "No generators found\n";
    }

    /* Reactor control */
    List<MyInventoryItem> items = new List<MyInventoryItem>();

    if (reactors.Count > 0)
    {
        float uran = 0f;

        foreach (var reactor in reactors)
        {
            IMyInventory inventory = reactor.GetInventory(0);

            items.Clear();
            inventory.GetItems(items);

            foreach (MyInventoryItem u in items)
            {
                if (u.Type.SubtypeId == "Uranium")
                    uran += (float)u.Amount;
            }
        }

        if (validBatteries)
        {
            if (cpr < r_on)
            {
                foreach (var reactor in reactors)
                    reactor.ApplyAction("OnOff_On");

                r_status = "ON";
            }
            else
            {
                foreach (var reactor in reactors)
                    reactor.ApplyAction("OnOff_Off");

                r_status = "OFF";
            }
        }
        else
        {
            r_status = "UNCHANGED";
        }

        screen += $" Reactors {reactors.Count} {r_status}\n" +
                  $" Start at {r_on} %\n" +
                  $" Uranium in reactors: {Math.Round(uran, 2)}\n";
    }
    else
    {
        ERROR += "No reactors found\n";
    }

    m.WriteText($"{ERROR}{screen}");
}
