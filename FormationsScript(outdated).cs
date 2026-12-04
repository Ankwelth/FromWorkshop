    // Welcome to the Formations Script. Refer to the steam workshop page for installation instructions and questions.

    private bool IsDirector = true;// Set to either true or false depending if this ship is a director or not.
    private string Channel = "0";// Channel for this unit. Match the channel up with other subordinates.

    bool NameOverride = false; // Where to use the control name as the way to use a specific control block.
    string ControlName = "Cockpit: Formations"; // Name of the block

    // Do not have 2+ directors on the same channel.
    private string DefaultForm = "F.Line";// Default Formation for when the script runs after "Remember and Exit".

    private string DefaultCommand = "C.Follow";// Default Command for when the script runs after "Remember and Exit".

    //Director Config - Change these if this ship is a director.
    private double Dist = 35; //Scaling factor for formations, base distance between points.

    private int DroneCount = 8;//(AS DIRECTOR) Set to however many drones you want following.

    //Subordinate Config - Change these if this ship is a Subordinate.
    private bool AllowAttack = true; //Allow this subordinate to break formation to attack an enemy. Must have AI controlled turret.

    private int DroneNum = 1; // Position number for this Subordinate; Use #1-X; Do not repeat.
    private double ControlFactor = 5; //Distance in meters to target point for autopilot to shut off. Generally, use half the length of your ship.
                                      // Small ship blocks are 0.5M, large blocks are 2M.

    // Runtime config
    private long GatherInterval = 60; // How many times the script runs before it gathers blocks again.
                                    // If ship is constantly getting new blocks then lower, not needed to change really.

    private bool PreventFurtherRuns = false;// Turn on for debugging purposes. Essentially skips exceptions and retrys.

    //Do not touch below this line --------------------------------------------

    //Begin ship data
    private List<IMyRemoteControl> Remotes = new List<IMyRemoteControl>();

    private List<IMyCockpit> Cockpits = new List<IMyCockpit>();
    private List<IMyRadioAntenna> Antennae = new List<IMyRadioAntenna>();
    private List<IMyLargeTurretBase> Weapons = new List<IMyLargeTurretBase>();
    private List<MyWaypointInfo> Waypoints = new List<MyWaypointInfo>();
    private List<IMyLandingGear> Gears = new List<IMyLandingGear>();

    private bool CommandOverride = false;// Not used yet.
    private Vector3D GblPosition;
    private Vector3D DirVec;
    private Vector3D Target;

    private string Form = "";
    private string Command = "";
    private string[] PCS;

    private long GatherCounter = 0;
    private bool Init = false;

    //Begin Methods
    private void ClearAndGather()
    {
        Remotes.Clear();
        Cockpits.Clear();
        Antennae.Clear();
        Weapons.Clear();
        Waypoints.Clear();
        Gears.Clear();

        GridTerminalSystem.GetBlocksOfType(Antennae);

        if (NameOverride)
        {
            SetToOveriddenControlBlock();
        }
        else
        {
            if (IsDirector)
            {
                GridTerminalSystem.GetBlocksOfType(Cockpits, x => x.CubeGrid == Me.CubeGrid);
                GblPosition = Vector3D.Round(Cockpits[0].GetPosition());

            }
            else
            {

                GridTerminalSystem.GetBlocksOfType(Remotes, x => x.CubeGrid == Me.CubeGrid);
                Remotes[0].GetWaypointInfo(Waypoints);
                GridTerminalSystem.GetBlocksOfType(Weapons, x => x.CubeGrid == Me.CubeGrid);
                GridTerminalSystem.GetBlocksOfType(Gears, x => x.CubeGrid == Me.CubeGrid);

                GblPosition = Vector3D.Round(Remotes[0].GetPosition());

            }
        }

    }

    void SetToOveriddenControlBlock()
    {
            try
            {

                if (IsDirector)
                {
                    Cockpits[0] = (IMyCockpit)GridTerminalSystem.GetBlockWithName(ControlName); // Get block with name regardless of grid
                }
                else
                {
                    Remotes[0] = (IMyRemoteControl)GridTerminalSystem.GetBlockWithName(ControlName); // Get block with name regardless of grid
                }

            }
            catch (Exception EX)
            {
                Echo("Error: NameOverride enabled, but couldn't find block::" + EX.Message);
                if (IsDirector)
            {
                GridTerminalSystem.GetBlocksOfType(Cockpits, x => x.CubeGrid == Me.CubeGrid);

            }
                else
            {
                GridTerminalSystem.GetBlocksOfType(Remotes, x => x.CubeGrid == Me.CubeGrid);

            }
        }

    }
    private void Main(string Package)
    {
        try
        {
            if (!Init)
            {
                //if (IsDirector)
                //{
                //    Runtime.UpdateFrequency = UpdateFrequency.Update10;
                //}
                //else
                //{
                //    Runtime.UpdateFrequency = UpdateFrequency.None;
                //}
                Echo("Initializing:: ...");
                Init = true;
            }

            if (GatherCounter % GatherInterval == 0)
            {
                ClearAndGather();
                GatherCounter = 0;
            }
            GatherCounter++;

            if (IsDirector)
            {
                if (!Package.Contains(":"))
                {
                    string Argument = Package;
                    Director(Argument);
                }
            }
            else
            {
                if (Package.Contains(":"))
                {
                    Recieve(Package);
                }
            }
        }
        catch (Exception EX)
        {
            Echo("Exception at site: " + EX.StackTrace);
            //Echo(EX.Message);

            if (PreventFurtherRuns)
            {
                throw (EX);
            }
            else
            {
                ClearAndGather();
            }
        }
    }

    private void Director(string Argument)
    {
        Echo("Running Director Method");
        DroneCount++;// Add 1 because 0 based index (director is 0);

        if (Argument.Contains("M.Dist"))
        {
            char[] digits = Command.Where(c => char.IsDigit(c)).ToArray();
            Dist = Int32.Parse(digits.ToString());
        }

        // Declare Vectors
        Vector3D Forward = Cockpits[0].WorldMatrix.Forward * Dist;
        Vector3D Back = Cockpits[0].WorldMatrix.Backward * Dist;
        Vector3D Right = Cockpits[0].WorldMatrix.Right * Dist;
        Vector3D Left = Cockpits[0].WorldMatrix.Left * Dist;
        Vector3D Up = Cockpits[0].WorldMatrix.Up * Dist;
        Vector3D Down = Cockpits[0].WorldMatrix.Down * Dist;

        Echo(Dist.ToString());
        // Declare and blank out strings
        string Package = "";
        string DirStr = "";

        // List
        List<Vector3D> AssignedDrones = new List<Vector3D>(); //Actual list of assigned vector points which represent each drone.

        // Storage & Run checks

        if (Command == "")
        {
            Command = DefaultCommand;
        }
        if (Form == "")
        {
            Form = DefaultForm;
        }
        // Argument checks
        if (Argument == "Reset")
        {
            Storage = "";
            DirStr = "";
            Package = "";
            Command = "";
            Form = "";
            AssignedDrones.Clear();
            //Subordiantes.Clear();
        }

        if (Argument.Contains("C.")) //Set command or formation
        {
            Command = Argument;
        }
        else if (Argument.Contains("F."))
        {
            Form = Argument;
        }

        //Formations
        if (Form != "")
        {
            bool DirMem = false;//Thanks Digi!

            if (Form == "F.Line")
            {
                int j = 1;
                for (int i = 1; i < DroneCount; i++)//Position adding
                {
                    i = (DirMem ? (i - j) : i);//Every other
                    AssignedDrones.Add(((DirMem ? Left : Right) * i) + GblPosition);
                    DirMem = !DirMem;
                }
            }

            if (Form == "F.Wedge")
            {
                int j = 1;
                for (int i = 1; i < DroneCount; i++)//Position adding
                {
                    i = (DirMem ? (i - j) : i);//Every other
                    AssignedDrones.Add((Back + (DirMem ? (Left) : Right) * i) + GblPosition);
                    DirMem = !DirMem;
                }
            }

            if (Form == "F.Dual Column")
            {
                AssignedDrones.Add(Right + Back + GblPosition); AssignedDrones.Add(Left + Back + GblPosition);
                AssignedDrones.Add(Right + 2 * Back + GblPosition); AssignedDrones.Add(Left + 2 * Back + GblPosition);
                AssignedDrones.Add(Right + 3 * Back + GblPosition); AssignedDrones.Add(Left + 3 * Back + GblPosition);
                int j = 1;
                for (int i = 1; i < DroneCount; i++)
                {
                    i = (DirMem ? (i - j) : i);//Every other
                    AssignedDrones.Add(((DirMem ? (Back) : (2 * Back)) * i) + GblPosition);
                    DirMem = !DirMem;
                }//Extras
            }

            if (Form == "F.VBox")
            {
                AssignedDrones.Add(Up + Right + GblPosition);
                AssignedDrones.Add(Up + Left + GblPosition);
                AssignedDrones.Add(2 * Right + GblPosition);
                AssignedDrones.Add(2 * Left + GblPosition);
                AssignedDrones.Add(Down + Right + GblPosition);
                AssignedDrones.Add(Down + Left + GblPosition);
                int j = 1;
                for (int i = 1; i < DroneCount; i++)//Position adding
                {
                    i = (DirMem ? (i - j) : i);
                    AssignedDrones.Add(((DirMem ? (3 * Back) : (2 * Back)) * i) + GblPosition);
                    DirMem = !DirMem;
                }//Every other
            }

            if (Form == "F.HBox")
            {
                AssignedDrones.Add(Forward + Right + GblPosition);
                AssignedDrones.Add(Forward + Left + GblPosition);
                AssignedDrones.Add(Right + GblPosition);
                AssignedDrones.Add(Left + GblPosition);
                AssignedDrones.Add(Back + Right + GblPosition);
                AssignedDrones.Add(Back + Left + GblPosition);
                int j = 1;
                for (int i = 1; i < DroneCount; i++)//Position adding
                {
                    i = (DirMem ? (i - j) : i);
                    AssignedDrones.Add(((DirMem ? (3 * Back) : (2 * Back)) * i) + GblPosition);
                    DirMem = !DirMem;
                }//Every other
            }

            if (Form == "F.Single Column")
            {
                for (int i = 1; i < DroneCount; i++)//Position adding
                {
                    AssignedDrones.Add(((DirMem ? Back : Back) * i) + GblPosition);
                    DirMem = !DirMem;
                }
            }

            //if (Form == "F.Circle")
            //{
            //    for (int i = 1; i < DroneCount; i++)//Position adding
            //    {
            //        Math.
            //    }
            //}

            //if (Form == "")
            //{
            //    for(int i = 1; i < DroneCount; i++)
            //    {
            //        AssignedDrones.Add(AssignedDrones[0]);
            //    }
            //}

            //Commands
            if (Command == "C.Land")
            {
                double Height;
                bool InPlanet = Cockpits[0].TryGetPlanetElevation(MyPlanetElevation.Surface, out Height);
                if (InPlanet)
                {
                    for (int i = 1; i < AssignedDrones.Count; i++)
                    {
                        AssignedDrones[i] = AssignedDrones[i] + ((Down / Dist) * Height);
                    }
                }
                else
                {
                    Echo("Not in planet gravity: Subordinates commanded to wait.");
                    Command = ("C.Wait");
                }
            }

            //if (Command.Contains("C.Move"))
            //{
            //    char[] digits = Command.Where(c => char.IsDigit(c)).ToArray();
            //    double MoveAmount = Int32.Parse(digits.ToString());
            //    for (int i = 1; i < AssignedDrones.Count; i++)
            //    {
            //        AssignedDrones[i] = AssignedDrones[i] + (Forward * MoveAmount);
            //    }

            //}
        }
        DroneCount--;// Remove 1 from drone count to reset to 0 index modification
        //Compile and transmit
        if (AssignedDrones.Count == 0)
        {
            Echo("Error: No drones assigned. Either internal error or argument has not been stated.");
        }
        else
        {
            DirStr = (GblPosition.X.ToString() + "," + GblPosition.Y.ToString() + "," + GblPosition.Z.ToString());
            Package = Channel + ":" + DirStr + ":" + Command + ":" + Form + ":";

            // Create Package
            foreach (Vector3D drone in AssignedDrones)
            {
                Package += (Math.Round(drone.X).ToString() + "," + Math.Round(drone.Y).ToString() + "," + Math.Round(drone.Z).ToString()) + ":";
            }


            
                // Broadcast Package
                bool Transmitted = Antennae[0].TransmitMessage(Package, MyTransmitTarget.Default);
                if (Transmitted) { Echo("Broadcasting Secure Package. Channel: " + Channel); } else { Echo("Error: Transmit Failed"); }
                Echo("DroneCount: " + DroneCount);
                Echo("Formation: " + Form);
                Echo("Command: " + Command);
                AssignedDrones.Clear();
           


        }
    }

    private void Recieve(string Package)
    {
        PCS = (Package.Contains(":")) ? (PCS = Package.Split(':')) : null; Echo("Package is not able to be disassembled.");

        Command = PCS[2];// Set Command
        Form = PCS[3];// Set Formation
        if (Channel == PCS[0])
        {
            string DirStr = PCS[1];

            DirVec.X = Convert.ToDouble(DirStr.Split(',')[0]);
            DirVec.Y = Convert.ToDouble(DirStr.Split(',')[1]);
            DirVec.Z = Convert.ToDouble(DirStr.Split(',')[2]);

            string PosStr = PCS[DroneNum + 3];

            Target.X = Convert.ToDouble(PosStr.Split(',')[0]);
            Target.Y = Convert.ToDouble(PosStr.Split(',')[1]);
            Target.Z = Convert.ToDouble(PosStr.Split(',')[2]);

            Echo("Package Recieved and disassembled.");
            DroneModeSelect();
        }
        else
        {
            Echo("Package is not the correct channel.");
        }
    }

    private void DroneModeSelect()
    {
        Echo("Selecting Mode...");
        bool TargetFound = false;
        if (Command != "C.Recall" && Command != "C.PFollow")
        { TargetFound = AllowAttack ? WeaponCheck() : false; }
        if (!TargetFound)
        {
            if (Command == "")
            {
                Command = DefaultCommand;
            }

            if (Command == "C.Recall")
            {
                foreach (IMyLargeTurretBase weapon in Weapons)
                {
                    weapon.ApplyAction("OnOff_Off");
                    weapon.SetValueBool("Shoot", false);
                }
                Move(Target, false);
            }

            if (Command == "C.Follow" | Command == "C.Land" | Command == "C.PFollow" | Command == "C.Move")
            {
                foreach (IMyLargeTurretBase weapon in Weapons)
                {
                    weapon.ApplyAction("OnOff_On");
                }
                Move(Target, false);
            }

            if (Command == "C.Wait")
            {
                foreach (IMyLargeTurretBase weapon in Weapons)
                {
                    weapon.ApplyAction("OnOff_On");
                }
                Wait();
            }

            if (Command == "C.Freelance")
            {
                WeaponCheck();
                Freelance();
            }
            else
            {
                CommandOverride = false;
            }
        }
    }

    private bool WeaponCheck()
    {
        bool TargetFound = false;
        if (Weapons.Count > 0)
        {
            if (Command == "C.Freelance")
            {
                CommandOverride = true;
            }

            foreach (IMyLargeTurretBase item in Weapons)
            {
                item.ApplyAction("OnOff_On");
            }

            IMyLargeTurretBase Weapon = Weapons[0];

            for (int i = 0; i < Weapons.Count; i++)
            {
                if (Weapons[i].IsShooting)
                {
                    Weapon = Weapons[i];
                    TargetFound = true;
                    break;
                }
            }

            if (TargetFound | CommandOverride)
            {
                Echo("Attack Mode Activated");
                //Start Whip's GetTargetPoint
                //Get Up vector for ship
                Vector3D Up = new Vector3D(Remotes[0].WorldMatrix.Up * (Dist * 2));

                Vector3D weaponForwardVec = Weapon.WorldMatrix.Forward;
                Vector3D weaponLeftVec = Weapon.WorldMatrix.Left;
                Vector3D weaponUpVec = Weapon.WorldMatrix.Up;

                double az = Weapon.Azimuth;
                double el = Weapon.Elevation;

                Vector3D targetVec = VectorAzimuthElevation(az, el);

                Vector3D transformedTargetVec = weaponForwardVec * targetVec.X + weaponLeftVec * targetVec.Y + weaponUpVec * targetVec.Z;
                transformedTargetVec = Vector3D.Normalize(transformedTargetVec);

                Target = Weapon.GetPosition() + transformedTargetVec * (Weapon.Range / 3);
                //End Whip's GetTargetPoint

                return TargetFound;
            }
            else
            {
                Echo("No enemies found");
                return TargetFound;
            }
        }
        Echo("No turrets on grid");
        return TargetFound;
    }

    private void Freelance()
    {
        Echo("FreelanceMode");
        if (!(Waypoints.Count > 0))
        Move(Target, true);
    }

    private void Move(Vector3D Target, bool TargetFound)
    {
        Echo("Moving/Following");
        double Dirdist = new double();
        double Targetdist = new double();

        //Calculate distances
        Dirdist = Distance(GblPosition, DirVec);
        Targetdist = Distance(GblPosition, Target);
        Echo(Targetdist.ToString());

        //Set FlightMode
        if (Remotes[0].GetValue<Int64>("FlightMode") != 2)
        {
            Remotes[0].SetValue<Int64>("FlightMode", 2);
        }

        //Planet checks and calculation.
        double Height;
        bool InPlanet = Remotes[0].TryGetPlanetElevation(MyPlanetElevation.Surface, out Height);

        if (Command == "C.PFollow")
        {
            Remotes[0].ApplyAction("CollisionAvoidance_Off");
            Remotes[0].ApplyAction("DockingMode_On");
        }
        else
        {
            if (InPlanet == false)
            {
                Remotes[0].ApplyAction("CollisionAvoidance_On");
                Remotes[0].ApplyAction("DockingMode_Off");
            }

            if (InPlanet == true)
            {
                Height--;// Lower height by one so landing is possible.
                Target = (Remotes[0].WorldMatrix.Down * 2 + Target);

                if (Height < 10)
                {
                    Remotes[0].ApplyAction("CollisionAvoidance_Off");
                    Remotes[0].ApplyAction("DockingMode_On");
                }

                if (Dirdist > 50 && Command != "C.Land")
                {
                    if (Gears.Count > 0)
                    {
                        foreach (var gear in Gears)
                        {
                            gear.ApplyAction("Unlock");
                        }
                    }
                }
                else
                {
                    if (Height < ControlFactor && Command == "C.Land")
                    {
                        if (Gears.Count > 0)
                        {
                            foreach (var gear in Gears)
                            {
                                gear.ApplyAction("Lock");
                            }
                        }
                    }
                }

                if (Height > 20 && Height < 1000)
                {
                    Remotes[0].ApplyAction("CollisionAvoidance_On");
                    Remotes[0].ApplyAction("DockingMode_Off");
                }
            }
        }

        if (TargetFound)
        {
            Target = Target + RandVectorGen(1000);
        }

        Remotes[0].ClearWaypoints();
        Remotes[0].AddWaypoint(Target, "Target");
        if (Targetdist < ControlFactor)
        {
            Remotes[0].SetAutoPilotEnabled(false);
        }
        else
        {
            Remotes[0].SetAutoPilotEnabled(true);
        }
    }

    private void Wait()
    {
        Echo("Waiting");

        if (Remotes[0].IsAutoPilotEnabled)
        {
            Remotes[0].SetAutoPilotEnabled(false);
        }
    }

    private Vector3D VectorAzimuthElevation(double az, double el)
    {// Whip's VectorAzimuthElevation Method
        el = el % (2 * Math.PI);
        az = az % (2 * Math.PI);
        // Whip's VectorAzimuthElevation Method
        if (az != Math.Abs(az))
        {
            az = 2 * Math.PI + az;
        }

        int x_mult = 1;
        // Whip's VectorAzimuthElevation Method
        if (az > Math.PI / 2 && az < Math.PI)
        {
            az = Math.PI - (az % Math.PI);
            x_mult = -1;
        }
        else if (az > Math.PI && az < Math.PI * 3 / 2)
        {
            az = 2 * Math.PI - (az % Math.PI);
            x_mult = -1;
        }
        // Whip's VectorAzimuthElevation Method
        double x; double y; double z;
        // Whip's VectorAzimuthElevation Method
        if (el == Math.PI / 2)
        {
            x = 0;
            y = 0;
            z = 1;
        }
        else if (az == Math.PI / 2)
        {
            x = 0;
            y = 1;
            z = y * Math.Tan(el);
        }
        else
        {
            x = 1 * x_mult;
            y = Math.Tan(az);
            double v_xy = Math.Sqrt(1 + y * y);
            z = v_xy * Math.Tan(el);
        }
        // Whip's VectorAzimuthElevation Method
        return new Vector3D(x, y, z);
    }// Whip's VectorAzimuthElevation Method

    private double Distance(Vector3D VectorOne, Vector3D VectorTwo)
    {
        double distance = Math.Round(Vector3D.Distance(VectorOne, VectorTwo));
        return distance;
    }

    private Vector3D RandVectorGen(int Max)
    {
        Random r = new Random();
        int Min = 1;
        Vector3D RandVector = new Vector3D((r.Next(Min, Max) - (r.Next(Min, Max))), (r.Next(Min, Max) - (r.Next(Min, Max))), (r.Next(Min, Max) - (r.Next(Min, Max))));
        return RandVector;
    }
