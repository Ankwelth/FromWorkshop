
public Program()
{
    Runtime.UpdateFrequency = UpdateFrequency.Update100;
}

// =============================================
// INVENTORY & CONSTRUCTION MANAGER
// SPACE ENGINEERS 1
// =============================================

public void Main(string argument, UpdateType updateSource)
{
    // LISTAS DE INVENTARIO
    var componentes = new SortedDictionary<string, double>();
    var lingotes = new SortedDictionary<string, double>();
    var minerales = new SortedDictionary<string, double>();

    // COMPONENTES NECESARIOS PARA CONSTRUIR
    var pendientes = new SortedDictionary<string, int>();

    // COMPONENTES DISPONIBLES
    var disponibles = new SortedDictionary<string, double>();

    int bloquesIncompletos = 0;

    // =============================================
    // 1. ANALIZAR INVENTARIOS
    // =============================================

    var bloques = new List<IMyTerminalBlock>();

    GridTerminalSystem.GetBlocks(bloques);

    foreach (var bloque in bloques)
    {
        if (!bloque.HasInventory)
            continue;

        for (int i = 0; i < bloque.InventoryCount; i++)
        {
            var inventario = bloque.GetInventory(i);

            var items = new List<MyInventoryItem>();

            inventario.GetItems(items);

            foreach (var item in items)
            {
                string tipo = item.Type.TypeId.ToString();
                string nombre = item.Type.SubtypeId.ToString();

                double cantidad = (double)item.Amount;

                if (tipo == "MyObjectBuilder_Component")
                {
                    AddAmount(componentes, nombre, cantidad);
                    AddAmount(disponibles, nombre, cantidad);
                }
                else if (tipo == "MyObjectBuilder_Ingot")
                {
                    AddAmount(lingotes, nombre, cantidad);
                }
                else if (tipo == "MyObjectBuilder_Ore")
                {
                    AddAmount(minerales, nombre, cantidad);
                }
            }
        }
    }

    // =============================================
    // 2. ANALIZAR BLOQUES INCOMPLETOS
    // =============================================

    var bloquesConstruccion = new List<IMySlimBlock>();

var bloquesTerminal = new List<IMyTerminalBlock>();

GridTerminalSystem.GetBlocks(bloquesTerminal);

foreach (var bloqueTerminal in bloquesTerminal)
{
    if (bloqueTerminal.CubeGrid != Me.CubeGrid)
        continue;

    var slim = bloqueTerminal.CubeGrid.GetCubeBlock(
        bloqueTerminal.Position
    );

    if (slim != null)
    {
        bloquesConstruccion.Add(slim);
    }
}

    foreach (var bloque in bloquesConstruccion)
    {
        if (bloque.IsFullIntegrity)
            continue;

        bloquesIncompletos++;

        var faltantes = new Dictionary<string, int>();

        bloque.GetMissingComponents(faltantes);

        foreach (var componente in faltantes)
        {
            AddAmount(
                pendientes,
                componente.Key,
                componente.Value
            );
        }
    }

    // =============================================
    // 3. ACTUALIZAR LCD DE INVENTARIOS
    // =============================================

    WriteLCD("LCD COMPONENTES", "COMPONENTES", componentes);
    WriteLCD("LCD LINGOTES", "LINGOTES", lingotes);
    WriteLCD("LCD MINERALES", "MINERALES", minerales);

    // =============================================
    // 4. ACTUALIZAR LCD DE CONSTRUCCION
    // =============================================

    WriteConstructionLCD(
        "LCD CONSTRUCCION",
        bloquesIncompletos,
        pendientes,
        disponibles
    );

    // =============================================
    // 5. INFORMACION DEL PROGRAMMABLE BLOCK
    // =============================================

    Echo("INVENTORY MANAGER");
    Echo("--------------------------");
    Echo("Bloques analizados: " + bloques.Count);
    Echo("Componentes: " + componentes.Count);
    Echo("Lingotes: " + lingotes.Count);
    Echo("Minerales: " + minerales.Count);
    Echo("--------------------------");
    Echo("Bloques incompletos: " + bloquesIncompletos);
    Echo("Componentes pendientes: " + pendientes.Count);
}


// =============================================
// SUMAR CANTIDADES
// =============================================

void AddAmount(
    SortedDictionary<string, double> lista,
    string nombre,
    double cantidad)
{
    if (lista.ContainsKey(nombre))
    {
        lista[nombre] += cantidad;
    }
    else
    {
        lista.Add(nombre, cantidad);
    }
}

void AddAmount(
    SortedDictionary<string, int> lista,
    string nombre,
    int cantidad)
{
    if (lista.ContainsKey(nombre))
    {
        lista[nombre] += cantidad;
    }
    else
    {
        lista.Add(nombre, cantidad);
    }
}


// =============================================
// LCD DE INVENTARIOS
// =============================================

void WriteLCD(
    string nombreLCD,
    string titulo,
    SortedDictionary<string, double> datos)
{
    var lcd = GridTerminalSystem.GetBlockWithName(nombreLCD)
        as IMyTextPanel;

    if (lcd == null)
    {
        Echo("LCD NO ENCONTRADA: " + nombreLCD);
        return;
    }

    lcd.ContentType = ContentType.TEXT_AND_IMAGE;
    lcd.Font = "Monospace";
    lcd.FontSize = 0.7f;
    lcd.Alignment = TextAlignment.LEFT;

    string texto = "";

    texto += "==============================\n";
    texto += "       " + titulo + "\n";
    texto += "==============================\n\n";

    if (datos.Count == 0)
    {
        texto += "SIN MATERIAL ALMACENADO\n";
    }
    else
    {
        foreach (var item in datos)
        {
            texto += item.Key.PadRight(22);
            texto += item.Value.ToString("N2");
            texto += "\n";
        }
    }

    texto += "\n------------------------------\n";
    texto += "TIPOS DIFERENTES: " + datos.Count;

    lcd.WriteText(texto, false);
}


// =============================================
// LCD DE CONSTRUCCION
// =============================================

void WriteConstructionLCD(
    string nombreLCD,
    int bloquesIncompletos,
    SortedDictionary<string, int> pendientes,
    SortedDictionary<string, double> disponibles)
{
    var lcd = GridTerminalSystem.GetBlockWithName(nombreLCD)
        as IMyTextPanel;

    if (lcd == null)
    {
        Echo("LCD NO ENCONTRADA: " + nombreLCD);
        return;
    }

    lcd.ContentType = ContentType.TEXT_AND_IMAGE;
    lcd.Font = "Monospace";
    lcd.FontSize = 0.7f;
    lcd.Alignment = TextAlignment.LEFT;

    string texto = "";

    texto += "==============================\n";
    texto += "     CONSTRUCTION MANAGER\n";
    texto += "==============================\n\n";

    texto += "BLOQUES INCOMPLETOS: ";
    texto += bloquesIncompletos + "\n\n";

    texto += "COMPONENTES NECESARIOS\n";
    texto += "------------------------------\n";

    if (pendientes.Count == 0)
    {
        texto += "NO HAY COMPONENTES PENDIENTES\n";
    }
    else
    {
        foreach (var item in pendientes)
        {
            double stock = 0;

            if (disponibles.ContainsKey(item.Key))
            {
                stock = disponibles[item.Key];
            }

            double falta = Math.Max(0, item.Value - stock);

            texto += item.Key + "- Falta: " + falta.ToString("N0") + "\n\n";
     //       texto += "Necesario: " + item.Value + "\n";
     //       texto += "Disponible: " + stock.ToString("N0") + "\n";
     //       texto += "Falta: " + falta.ToString("N0") + "\n\n";
        }
    }

    texto += "------------------------------\n";
    texto += "TIPOS PENDIENTES: " + pendientes.Count;

    lcd.WriteText(texto, false);
}
