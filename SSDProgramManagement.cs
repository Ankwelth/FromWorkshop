// Space Engineers - Program Management
// Monitors ALL programmable blocks on the same CubeGrid, including this PB.
// Displays LCD text if available; otherwise displays the block name.
// Output panel name: [LCD Program Management]
// Refreshes about once per second (6 x Update10).

const string OUTPUT_NAME = "[LCD Program Management]";
const int REFRESH_TICKS = 6;
const int MAX_LINE_CHARS = 72; // Adjust for your LCD width if needed.

readonly List<IMyProgrammableBlock> programs = new List<IMyProgrammableBlock>();
readonly List<IMyTextPanel> panels = new List<IMyTextPanel>();
readonly System.Text.StringBuilder output = new System.Text.StringBuilder();
int ticks = 0;

public Program()
{
    Runtime.UpdateFrequency = UpdateFrequency.Update10;
    SetupOwnScreen();
}

void SetupOwnScreen()
{
    var surface = Me.GetSurface(0);
    surface.ContentType = ContentType.TEXT_AND_IMAGE;
    surface.Alignment = TextAlignment.CENTER;
    surface.FontSize = 2.5f;
    surface.WriteText("Program\nManagement");
}

public void Main(string argument, UpdateType updateSource)
{
    ticks++;
    if (ticks < REFRESH_TICKS && string.IsNullOrWhiteSpace(argument)) return;
    ticks = 0;
    SetupOwnScreen();

    programs.Clear();
    GridTerminalSystem.GetBlocksOfType(programs,
        p => p.CubeGrid.EntityId == Me.CubeGrid.EntityId);
    programs.Sort((a, b) => string.Compare(a.CustomName, b.CustomName,
        StringComparison.OrdinalIgnoreCase));

    output.Clear();
    output.AppendLine("PROGRAM MANAGEMENT");
    output.AppendLine("------------------");

    foreach (var p in programs)
    {
        string lcdText = "";
        try { lcdText = p.GetSurface(0).GetText(); }
        catch { /* Some blocks/surfaces may be unavailable. */ }

        // Flatten all LCD lines into one short, readable line.
        lcdText = Flatten(lcdText);

        string status = (!p.Enabled || !p.IsFunctional) ? "OFF" : "ON";
        // The API does not expose another PB's execution state directly.
        if (status == "ON" && lcdText.IndexOf("RUNNING",
            StringComparison.OrdinalIgnoreCase) >= 0) status = "RUNNING";

        // Prefer the PB LCD text; use its block name only when LCD is blank.
        string label = lcdText.Length > 0 ? lcdText : p.CustomName;
        string suffix = " [" + status + "]";
        int available = Math.Max(0, MAX_LINE_CHARS - suffix.Length);
        if (label.Length > available)
            label = available > 3 ? label.Substring(0, available - 3) + "..." : label.Substring(0, available);
        output.AppendLine(label + suffix);
    }

    panels.Clear();
    GridTerminalSystem.GetBlocksOfType(panels,
        p => p.CubeGrid.EntityId == Me.CubeGrid.EntityId && p.CustomName == OUTPUT_NAME);
    foreach (var panel in panels)
    {
        panel.ContentType = ContentType.TEXT_AND_IMAGE;
        panel.Alignment = TextAlignment.LEFT;
        panel.FontSize = 1.0f;
        panel.WriteText(output.ToString());
    }

    Echo("Program Management\nLocal PBs: " + programs.Count +
         "\nLocal LCDs: " + panels.Count + "\nRefresh: ~1 second");
}

string Flatten(string value)
{
    if (string.IsNullOrWhiteSpace(value)) return "";
    var sb = new System.Text.StringBuilder();
    bool space = false;
    foreach (char ch in value)
    {
        if (char.IsWhiteSpace(ch))
        {
            if (sb.Length > 0) space = true;
        }
        else
        {
            if (space) sb.Append(' ');
            sb.Append(ch);
            space = false;
        }
    }
    return sb.ToString();
}
