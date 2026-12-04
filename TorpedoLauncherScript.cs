
const string LAUNCHER_SUBTYPE = "LargeBlockTorpedoLauncher";
const string CONTROLLER_NAME = "[Torpedo Controller]";
const double FIRE_INTERVAL = 1.0;

List<IMyTerminalBlock> launchers =
    new List<IMyTerminalBlock>();

int current = 0;
double elapsed = 0;
bool firing = false;
string status = "STANDBY";

public Program()
{
    Me.CustomName = CONTROLLER_NAME;
    Runtime.UpdateFrequency = UpdateFrequency.None;
}

public void Main(string argument, UpdateType source)
{
    argument = (argument ?? "").Trim().ToLower();

    if (argument == "stop")
    {
        Stop();
        status = "CANCELLED";
    }
    else if (argument == "scan")
    {
        if (!firing)
            Scan();
    }
    else if (argument == "fire")
    {
        if (!firing)
        {
            Scan();

            if (launchers.Count > 0)
            {
                current = 0;
                elapsed = 0;
                firing = true;
                status = "FIRING";

                Runtime.UpdateFrequency =
                    UpdateFrequency.Update10;

                LaunchNext();
            }
            else
            {
                status = "NO TORPEDO LAUNCHERS FOUND";
            }
        }
    }
    else if (firing &&
        (source & UpdateType.Update10) != 0)
    {
        elapsed += Runtime.TimeSinceLastRun.TotalSeconds;

        if (elapsed >= FIRE_INTERVAL)
        {
            elapsed -= FIRE_INTERVAL;
            LaunchNext();
        }
    }

    Echo("=== TORPEDO CONTROLLER ===");
    Echo("Status: " + status);
    Echo("Launchers: " + launchers.Count);
    Echo("Progress: " + current + "/" + launchers.Count);

    foreach (var block in launchers)
    {
        Echo(block.CustomName);
    }
}

void Scan()
{
    launchers.Clear();

    GridTerminalSystem.GetBlocksOfType(
        launchers,
        block =>
            block.BlockDefinition.SubtypeName ==
                LAUNCHER_SUBTYPE
    );

    launchers.Sort((a, b) =>
    {
        var posA = a.Position;
        var posB = b.Position;

        int result = posA.X.CompareTo(posB.X);
        if (result != 0) return result;

        result = posA.Y.CompareTo(posB.Y);
        if (result != 0) return result;

        return posA.Z.CompareTo(posB.Z);
    });

    status = "SCAN COMPLETE";
}

void LaunchNext()
{
    if (current >= launchers.Count)
    {
        Stop();
        status = "COMPLETE";
        return;
    }

    IMyTerminalBlock launcher = launchers[current];
    bool success = false;

    if (launcher != null && launcher.IsFunctional)
    {
        IMyFunctionalBlock functional =
            launcher as IMyFunctionalBlock;

        if (functional == null || functional.Enabled)
        {
            string[] actions =
            {
                "ShootOnce",
                "Shoot",
                "Fire"
            };

            foreach (string actionName in actions)
            {
                var action =
                    launcher.GetActionWithName(actionName);

                if (action != null)
                {
                    action.Apply(launcher);
                    success = true;
                    break;
                }
            }
        }
    }

    status = (success ? "FIRED: " : "FAILED: ")
        + launcher.CustomName;

    current++;

    if (current >= launchers.Count)
    {
        Stop();
        status = "COMPLETE";
    }
}

void Stop()
{
    firing = false;
    elapsed = 0;

    Runtime.UpdateFrequency =
        UpdateFrequency.None;
}
