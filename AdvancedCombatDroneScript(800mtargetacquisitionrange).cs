        //Advanced Combat Drone Script by Solater 
 
        /*------------------------ 
             USER SET VARIABLES 
         -------------------------*/ 
        String GYRO_HORIZONTAL_NAME = "GyroAzimuth"; //Name of gyro that controls yaw(azimuth) 
        String GYRO_VERTICAL_NAME = "GyroElevation"; //Name of gyro that controls pitch(elevation) 
        String THRUSTER_NAME = "ForwardThrust"; //Name of the thruster(s) responsible for accelerating the ship forwards 
        String FIXED_WEAPON_NAME = "AssaultGun"; // Name of rocket launcher(s) to shoot whenever drone acquires target 
        double GYRO_MARGINS = 0.05; //The margin of error the ship will tolerate when targeting, it will only fire fixed weapons when at this range 
        float GYRO_SPEED = 5; //The speed at which the gyro will turn at 
        double MAX_SPEED = -1; //The maximum speed for the craft, -1 is disabled 
        String GUN_NAME = "GuideGun"; //The name of the large turret that will guide this ship 
        String RC_NAME = "Remote Control"; //The name of the main remote control block for this drone 
        String SENSOR_NAME = "Sensor"; //OPTIONAL: Name of the sensor that will stop this ship if in proximity 
        String MERGE_NAME = "DroneMerge"; //Name of the merge block that this ship will detach with, is follow by the drone number 
        String DRONE_NUMBER = "1"; //Number of the drone, needs to be different for each drone on the grid 
        double MAX_DISTANCE = -1; //Maximum distance from starting location in meters before returning to starting location, -1 is disabled 
        /*------------------------ 
         END OF USER SET VARIABLES 
         -------------------------*/ 
 
         
 
        float aziCarry; 
        float eleCarry; 
        float origAzi; 
        float origEle; 
        double distFromOrigin = 0; 
        bool init = false; 
        List<IMyFunctionalBlock> thrusters = new List<IMyFunctionalBlock>(); 
        List<IMyUserControllableGun> rocketLaunchers = new List<IMyUserControllableGun>(); 
 
        Vector3D origin = new Vector3D(0, 0, 0); 
 
 
        void Main(string argument) 
        { 
 
            string[] argumentSplit = argument.Split(';'); 
 
            for(int i = 0; i < argumentSplit.Length; i++) 
            { 
                string[] argumentFields = argumentSplit[i].Split(' '); 
                String value; 
                float value_float; 
 
                if(argumentFields.Length == 2) 
                { 
                    value = argumentFields[1]; 
                } else 
                { 
                    value = null; 
                } 
 
                switch (argumentFields[0].ToLower()) 
                { 
                    case "gyrospeed": 
                        if(!float.TryParse(value, out value_float)) 
                        { 
                            Echo("Unable to parse gyrospeed argument"); 
                            return; 
                        } 
                        GYRO_SPEED = value_float; 
                        break; 
                    case "maxspeed": 
                        if(!float.TryParse(value, out value_float)) 
                        { 
                            Echo("Unable to parse maxspeed argument"); 
                            return; 
                        } 
                        MAX_SPEED = value_float; 
                        break; 
                    case "dronenumber": 
                        if(!float.TryParse(value, out value_float)) 
                        { 
                            Echo("Unable to parse dronenumber argument"); 
                            return; 
                        } 
                        DRONE_NUMBER = value_float+""; 
                        break; 
                    case "maxdist": 
                        if(!float.TryParse(value, out value_float)) 
                        { 
                            Echo("Unable to parse maxdist argument"); 
                            return; 
                        } 
                        MAX_DISTANCE = value_float; 
                        break; 
                } 
 
            } 
 
            Echo(GYRO_SPEED + " "+ MAX_SPEED + " " +DRONE_NUMBER+" "+MAX_DISTANCE); 
 
            IMyFunctionalBlock merge = GridTerminalSystem.GetBlockWithName(MERGE_NAME +" "+ DRONE_NUMBER) as IMyFunctionalBlock; 
            merge.Enabled = false; 
 
            var gyA = GridTerminalSystem.GetBlockWithName(GYRO_HORIZONTAL_NAME) as IMyFunctionalBlock; 
 
            var gyE = GridTerminalSystem.GetBlockWithName(GYRO_VERTICAL_NAME) as IMyFunctionalBlock; 
            var gat = GridTerminalSystem.GetBlockWithName(GUN_NAME) as IMyLargeTurretBase; 
            var sensor = GridTerminalSystem.GetBlockWithName(SENSOR_NAME) as IMySensorBlock; 
 
            var rc = GridTerminalSystem.GetBlockWithName(RC_NAME) as IMyRemoteControl; 
             
 
            if (!init) 
            { 
                origin = Me.GetPosition(); 
                this.Storage = origin.ToString(); 
 
                gat.Azimuth = 0; 
                gat.Elevation = 0; 
                gat.SyncAzimuth(); 
                gat.SyncElevation(); 
 
 
                origAzi = gat.Azimuth; 
                origEle = gat.Elevation; 
 
                rc.SetAutoPilotEnabled(false); 
 
                List<IMyTerminalBlock> thrustersTemp = new List<IMyTerminalBlock>(); 
                GridTerminalSystem.GetBlocksOfType<IMyThrust>(thrustersTemp); 
 
                for(int i = 0; i < thrustersTemp.Count; i++) 
                { 
                    if (thrustersTemp[i].CustomName.Contains(THRUSTER_NAME)) 
                    { 
                        thrusters.Add(thrustersTemp[i] as IMyFunctionalBlock); 
                    } 
                } 
 
                GridTerminalSystem.GetBlocksOfType(rocketLaunchers, x => x.CustomName.Contains(FIXED_WEAPON_NAME) && !(x is IMyLargeTurretBase) && x.IsFunctional); 
 
                Echo(thrusters.Count+""); 
 
                init = true; 
            } 
 
            distFromOrigin = Vector3D.Distance(origin, Me.GetPosition()); 
            Echo("Distance from Origin: " + distFromOrigin); 
 
            if (MAX_DISTANCE != -1 && distFromOrigin >= MAX_DISTANCE && !gat.HasTarget && !gat.IsUnderControl) 
            { 
                gyA.Enabled = false; 
                gyE.Enabled = false; 
 
                onThrust(); 
                overrideThrust(0); 
 
                if (!rc.IsAutoPilotEnabled && distFromOrigin > 100) 
                { 
                    rc.SetAutoPilotEnabled(true); 
                    rc.AddWaypoint(origin, "Origin"); 
                } 
            } 
 
            float azimuth = gat.Azimuth; 
            while (azimuth > 6.28319) 
            { 
                azimuth -= 6.28319f; 
            } 
            while (azimuth < -6.28319) 
            { 
                azimuth += 6.28319f; 
            } 
 
            if (azimuth < 0) 
            { 
                azimuth = 6.28319f + azimuth; 
            } 
 
 
            if (gat.HasTarget || gat.IsUnderControl) 
            { 
                bool onTarget = true; 
 
                rc.SetAutoPilotEnabled(false); 
                rc.ClearWaypoints(); 
 
                if (azimuth <= GYRO_MARGINS || 6.28319f - azimuth <= GYRO_MARGINS) 
                { 
                    gyA.Enabled = false; 
                } 
                else 
                { 
                    gyA.Enabled = true; 
                    var gyroA = gyA as IMyGyro; 
                    if (azimuth <= 3.14159) 
                    { 
                        gyroA.SetValueFloat("Yaw", -GYRO_SPEED); 
                    } else 
                    { 
                        gyroA.SetValueFloat("Yaw", +GYRO_SPEED); 
                    } 
                    onTarget = false; 
                } 
                if (Math.Abs(gat.Elevation - origEle) <= GYRO_MARGINS) 
                { 
                    gyE.Enabled = false; 
                } else 
                { 
                    gyE.Enabled = true; 
                    var gyroE = gyE as IMyGyro; 
                    if (gat.Elevation > origEle) 
                    { 
                        gyroE.SetValueFloat("Pitch", GYRO_SPEED); 
                    } else 
                    { 
                        gyroE.SetValueFloat("Pitch", -GYRO_SPEED); 
                    } 
                    onTarget = false; 
                } 
                if (onTarget) 
                { 
                    fireRockets(); 
                } 
            } 
            else 
            { 
                gyA.Enabled = false; 
                gyE.Enabled = false; 
            } 
 
            if (!rc.IsAutoPilotEnabled) 
            { 
                aziCarry = gat.Azimuth; 
                eleCarry = gat.Elevation; 
 
                onThrust(); 
                overrideThrust(100); 
 
                if ((sensor != null && sensor.IsActive) || (rc.GetShipSpeed() > MAX_SPEED && MAX_SPEED != -1)) 
                { 
                    offThrust(); 
                } 
            } 
        } 
         
        void offThrust() 
        { 
            for(int i = 0; i < thrusters.Count; i++) 
            { 
                thrusters[i].Enabled = false; 
            } 
        } 
 
        void onThrust() 
        { 
            for (int i = 0; i < thrusters.Count; i++) 
            { 
                thrusters[i].Enabled = true; 
            } 
        } 
         
        void overrideThrust(float value) 
        { 
            for (int i = 0; i < thrusters.Count; i++) 
            { 
                thrusters[i].SetValueFloat("Override", 100f); 
            } 
        } 
 
        void fireRockets() 
        { 
            foreach(IMyUserControllableGun launcher in rocketLaunchers) 
            { 
                launcher.ApplyAction("ShootOnce"); 
            } 
        }