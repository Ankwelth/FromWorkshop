// Włącznik rafinerii — co 5 s sprawdza rafinerie z grupy i włącza wyłączone.
// Argumenty (Run w PB): "pauza" = przestaje włączać (np. gdy chcesz je wyłączyć ręcznie), "start" = wraca.

const string GroupName = "refi 2";
const double IntervalSec = 5;

double timer = IntervalSec;
bool paused = false;
int totalRestarts = 0;
string lastRestart = "—";
List<IMyRefinery> refineries = new List<IMyRefinery>();

public Program()
{
    Runtime.UpdateFrequency = UpdateFrequency.Update100;
}

public void Main(string argument, UpdateType updateSource)
{
    string arg = (argument ?? "").Trim().ToLower();
    if (arg == "pauza") paused = true;
    else if (arg == "start") { paused = false; timer = IntervalSec; }

    timer += Runtime.TimeSinceLastRun.TotalSeconds;
    if (timer < IntervalSec && arg == "") return;
    timer = 0;

    if (paused) { Echo("PAUZA — rafinerie nie są włączane.\nArgument \"start\" = wznów."); return; }

    var group = GridTerminalSystem.GetBlockGroupWithName(GroupName);
    if (group == null) { Echo("Brak grupy \"" + GroupName + "\"."); return; }
    group.GetBlocksOfType(refineries);
    if (refineries.Count == 0) { Echo("Grupa \"" + GroupName + "\" nie ma rafinerii."); return; }

    int on = 0, damaged = 0, now = 0;
    foreach (var r in refineries)
    {
        if (!r.IsFunctional) { damaged++; continue; }
        if (!r.Enabled)
        {
            r.Enabled = true;
            now++;
            totalRestarts++;
            lastRestart = r.CustomName;
        }
        on++;
    }

    Echo("Grupa \"" + GroupName + "\": " + refineries.Count + " rafinerii");
    Echo("Włączone: " + on + (damaged > 0 ? ", uszkodzone: " + damaged : ""));
    if (now > 0) Echo("Teraz włączono: " + now);
    Echo("Razem włączeń: " + totalRestarts + " (ostatnio: " + lastRestart + ")");
    Echo("Sprawdzam co " + IntervalSec + " s. Argument \"pauza\" = stop.");
}