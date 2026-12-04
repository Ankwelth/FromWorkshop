 
 
        const bool useConnector = false; //true for using connector, false for using ejector 
 
        const string textPanelName = "LCD Panel"; 
        const string remoteName = "remote"; 
        const string ejectorName = "ejector"; 
 
        const string roidWaypointKeyword = "roid"; 
        const string dropoffWaypointKeyword = "dropoff point"; 
        const string dockStartWaypointKeyword = "dock start"; 
        const string dockEndWaypointKeyword = "dock end"; 
 
        //which way the ship turns to dock 
        const string dockDirectionAction = "Backward"; //Forward, Backward, Left, Right, Up, Down 
 
        const string State_Keyword = "State"; 
        //states: bot uses these to remember what it was doing 
        const string state_goingToEject = "Going to eject location."; 
        const string state_preparingToDock = "Preparing to dock."; 
        const string state_attemptingToDock = "Docking."; 
        const string state_docked = "Docked."; 
        const string state_goingToMine = "Going to mine."; 
        const string state_ejecting = "Ejecting."; 
        const string state_mining_clearing = "Mining - Clearing."; 
        const string state_mining_preparing = "Mining - Preparing."; 
 
        const string TimeInStatus_Keyword = "Ticks"; 
        int timeInStatus = 0; 
        const int stateTimeoutThreshold = 180; //ticks of timer block before reset 
        const string GPS_Keyword = "GPS"; 
 
        const string Slice_Keyword = "Slice"; 
        //default slice values (can be set on panel) 
        double sliceMin = 0.0; 
        double sliceMax = 100.0; 
 
        //How far many units wide are the tunnels (can be set on panel) 
        int spacing = 5; 
 
        //Panel info to store progress: 
        const string XClearedKeyword = "XCleared"; 
        const string YClearedKeyword = "YCleared"; 
        const string ZClearedKeyword = "ZCleared"; 
 
        //For where the drone is going: 
        const string destinationWaypointName = "destination"; 
        double destinationX; 
        double destinationY; 
        double destinationZ; 
        double positionX; 
        double positionY; 
        double positionZ; 
 
        //What % full the drone's cargo must be before it returns to drop off: 
        const float fullEnough = 98f; 
        //What % full the drone's cargo must be before it finishes dropping off: 
        const float emptyEnough = 1f; 
 
        //How close to the destination must the drone be before it moves to the next point: 
        const double GPSCloseEnough = 2.0; 
 
        //default box radius if only one gps point for the roid is provided. 
        const int defaultRadius = 10; 
 
        string data = ""; //this is what we are going to write to the text panel 
        string state = ""; //this is what the bot was doing just now 
         
 
        int remoteIndex; 
        int panelIndex; 
 
        //Max/min x,y,z values from roid waypoints 
        double minX; 
        double minY; 
        double minZ; 
        double maxX; 
        double maxY; 
        double maxZ; 
 
        List<IMyTerminalBlock> remotes = new List<IMyTerminalBlock>(); 
        List<IMyTerminalBlock> cargos = new List<IMyTerminalBlock>(); 
        List<IMyTerminalBlock> drills = new List<IMyTerminalBlock>(); 
        List<IMyTerminalBlock> panels = new List<IMyTerminalBlock>(); 
        List<IMyTerminalBlock> ejectors = new List<IMyTerminalBlock>(); 
 
        //All waypoints in LCD panel: 
        List<GPS> gpsList = new List<GPS>(); 
        //Roid waypoints in LCD panel: 
        List<GPS> roidPoints = new List<GPS>(); 
        //ClearableVolume used to track what has been mined so far: 
        ClearableVolume clearedVol = new ClearableVolume(); 
 
 
        //For counting inventory space: 
        const long convToQuant = 1000; 
 
        string debugText = ""; 
        const bool debugMode =  false; 
 
        void MineCuboid() 
        { 
             
            //Set a new destination to mine out. 
 
 
            //Creates a box to mine out. 
            //Cuboid poly = new Cuboid(roidPoints, minX, minY, minZ, maxX, maxY, maxZ); 
 
            if (state.Equals(state_mining_preparing)) 
            { 
                //we finished preparing our position, so now it's ok to clear 
                state = state_mining_clearing; 
                //we want to loop through all the points in the cuboid 
                if (clearedVol.XCleared < clearedVol.XMax) 
                { 
                    //clear the x row 
                    clearedVol.XCleared = clearedVol.XMax; 
                    //point(xmax,ycleared,zcleared) 
 
                } 
                else if (clearedVol.YCleared < clearedVol.YMax) 
                { 
                    //increment the y 
                    //reset the x 
                    clearedVol.YCleared += spacing; 
                    clearedVol.XCleared = 1; 
 
                } 
                else if (clearedVol.ZCleared < clearedVol.ZMax) 
                { 
                    //increment the z 
                    //reset the y 
                    //reset the x 
                    clearedVol.ZCleared += spacing; 
                    clearedVol.YCleared = 1; 
                    clearedVol.XCleared = 1; 
                } 
                else 
                { 
                    //all are maxxed out. we should drop the last load and park somewhere. 
 
                } 
 
                GPS destination = new GPS(); 
                destination.X = clearedVol.XMax + minX; // poly.origin.X; 
                destination.Y = clearedVol.YCleared + minY; //poly.origin.Y; 
                destination.Z = clearedVol.ZCleared + minZ; //poly.origin.Z; 
                SetDestination(destination); 
 
            } 
            else //if (state.Equals(state_mining_clearing) || state.Equals(state_goingToMine)) 
            { 
                //we need to prepare to do a column of mining 
                state = state_mining_preparing; 
                //point(xmin,ycleared,zcleared) 
 
                GPS destination = new GPS(); 
                destination.X = minX; //poly.origin.X; 
                destination.Y = clearedVol.YCleared + minY; //poly.origin.Y; 
                destination.Z = clearedVol.ZCleared + minZ; //poly.origin.Z; 
                SetDestination(destination); 
            } 
 
        } 
 
        void GoToArea(string area,List<GPS> gps) 
        { 
 
            int index = -1; 
            //find the dropoff waypoint and go to it 
            for (int i = 0; i < gps.Count; i++) 
            { 
                if (gps[i].Name.ToLower().Contains(area.ToLower())) 
                { 
                    index = i; 
                    break; 
                } 
            } 
            if (index == -1) { throw new Exception(area + " Waypoint not found."); } 
 
            SetDestination(gps[index]); 
 
        } 
 
 
        void SetDestination(GPS point) 
        { 
 
            IMyRemoteControl remote = remotes[remoteIndex] as IMyRemoteControl; 
 
            //initialize the empty vector 
            VRageMath.Vector3D vec = new VRageMath.Vector3D(0, 0, 0); 
 
            //create unit vectors which we will add linear combinations of 
            VRageMath.Vector3D X = new VRageMath.Vector3D(1, 0, 0); 
            VRageMath.Vector3D Y = new VRageMath.Vector3D(0, 1, 0); 
            VRageMath.Vector3D Z = new VRageMath.Vector3D(0, 0, 1); 
 
            vec = X * point.X + Y * point.Y + Z * point.Z; 
 
            remote.ClearWaypoints(); 
            remote.AddWaypoint(vec, destinationWaypointName); 
            remote.ApplyAction("AutoPilot_On"); 
             
            destinationX = point.X; 
            destinationY = point.Y; 
            destinationZ = point.Z; 
         
        } 
 
        bool CargoFull(List<IMyTerminalBlock> blocks, float fullnessCheck) 
        { 
            //determine if the inventory for the block type is full/nearly full 
            long totVolume = 0; 
            long volume = 0; 
            float percentFull; 
            for (int i = 0; i < blocks.Count; i++) 
            { 
                 
                for (int j = 0; j < blocks[i].GetInventoryCount(); j++) 
                { 
                    IMyInventory inventory = blocks[i].GetInventory(j); 
                    volume += inventory.CurrentVolume.RawValue / convToQuant; 
                    totVolume += inventory.MaxVolume.RawValue / convToQuant; 
                } 
                 
            } 
            debugText += "CurVol: " + volume + " TotVol: " + totVolume + "\n"; 
            if (totVolume == 0) 
            { 
                //no cargo, it's full 
                return true; 
            } 
            else 
            { 
                percentFull = volume / totVolume * 100f; 
                if (percentFull > fullnessCheck) 
                { 
                    //basically full 
                    return true; 
                } 
                else 
                { 
                    //not full 
                    return false; 
                } 
            } 
             
 
 
        } 
 
 
 
        private class GPS 
        { 
            //custom list for holding GPS info 
            public string Name { get; set; } 
            public double X { get; set; } 
            public double Y { get; set; } 
            public double Z { get; set; } 
            public string ToString() 
            { 
                //looks like: GPS:Dump Zone:-1.63:6.51:-0.02: 
                return "GPS:" + Name + ":" + X + ":" + Y + ":" + Z + ":"; 
            } 
 
        } 
 
        void ParsePanelText() 
        { 
            //example gps string: 
            //GPS:Starting Roid:110.86:-30.34:34.04: 
            //List<GPS> gpsList = new List<GPS>(); 
            IMyTextPanel panel = panels[panelIndex] as IMyTextPanel; 
            string text = panel.GetPublicText(); 
            string[] lines = text.Split('\n'); 
            //for each line: 
            for (int i = 0; i < lines.Length; i++) 
            { 
                string[] segments = lines[i].Split(':'); 
                if (segments[0].Equals(GPS_Keyword)) 
                { 
                     
                    if (lines[i].Length < 5) { throw new Exception("Bad GPS format in LCD. Should be 'gps_keyword:name:x:y:z:"); } 
                    //name,x,y,z 
                    gpsList.Add(new GPS{Name = segments[1],  
                        X = double.Parse(segments[2]),  
                        Y = double.Parse(segments[3]),  
                        Z = double.Parse(segments[4])}); 
                 
                } 
                else if (segments[0].Equals(Slice_Keyword)) 
                { 
                    //modify the max values for Z using slice info from panel 
                    if (segments.Length < 3) { throw new Exception("Bad slice format. Should be 'slice_keyword:number:number'."); } 
                    //reduce zmax by whatever % the user entered from the slice max 
                    sliceMin = double.Parse(segments[1]); 
                    sliceMax = double.Parse(segments[2]); 
                } 
                else if (segments[0].Equals(State_Keyword)) 
                { 
                    if (segments.Length < 2) { throw new Exception("Bad state format. Should be state_keyword:text"); } 
                    state = segments[1]; 
                } 
                else if (segments[0].Equals(TimeInStatus_Keyword)) 
                { 
                    if (segments.Length < 2) { throw new Exception("Bad state format. Should be timeinstatus_keyword:int"); } 
                    timeInStatus = 1 + int.Parse(segments[1]); 
                } 
                else 
                { 
                    //bad string, ignore? 
                } 
            } 
            //return gpsList; 
        } 
        int ReturnWaypointIndex(List<GPS> gpsList,string name) 
        { 
            //gets the index of the waypoint that has the name of where we want to go 
            //returns -1 if it can't find it 
            for (int i = 0; i < gpsList.Count; i++) 
            { 
                if (gpsList[i].Name.ToLower().Contains(name)) 
                { 
                    return i; 
                } 
            } 
            return -1; 
        } 
        private class ClearableVolume 
        { 
            //There is a volume that we can mine out. 
            //Go through like a for loop. 
            //When XCleared reaches XMax, reset XCleared & increment YCleared, etc. 
 
            //Should go from 1 to max. 
 
            public int XCleared; 
            public int XMax; 
 
            public int YCleared; 
            public int YMax; 
 
            public int ZCleared; 
            public int ZMin; //defined by slice specified by user 
            public int ZMax; 
             
        } 
        ClearableVolume GetClearableVolume() 
        { 
            ClearableVolume vol = new ClearableVolume(); 
 
            //get the maxes 
 
            //defaults 
            vol.XCleared = 1; 
            vol.YCleared = 1; 
            vol.ZCleared = 1; 
            vol.ZMin = 1; 
 
            vol.XMax = (int)(maxX - minX); 
            vol.YMax = (int)(maxY - minY); 
            vol.ZMax = (int)(maxZ - minZ); 
 
            vol.ZMax = (int)(vol.ZMax * sliceMax / 100f); 
            vol.ZMin = (int)(vol.ZMax * sliceMin / 100f); 
            if (vol.ZMin >= vol.ZMax) { throw new Exception("Slice min must be less than slice max."); } 
 
            //get the progress from the panel 
             
            IMyTextPanel panel = panels[panelIndex] as IMyTextPanel; 
            string text = panel.GetPublicText(); 
            string[] lines = text.Split('\n'); 
            for (int i = 0; i < lines.Length; i++) 
            { 
                 
                string[] segments = lines[i].Split(':'); 
                //if (segments.Length < 2) { throw new Exception("Vol Cleared text is missing. Reset. " + segments.Length.ToString()); } 
                //if (lines[i].ToLower().Contains(sliceKeyword.ToLower())) 
                //{ 
                //    //modify the max values for Z using slice info from panel 
                //    if (segments.Length < 3) { throw new Exception("Bad slice format. Should be 'slice:number:number'."); } 
                //    //reduce zmax by whatever % the user entered from the slice max 
 
                 
                //} 
                if (lines[i].ToLower().Contains(XClearedKeyword.ToLower())) 
                { 
                    vol.XCleared = int.Parse(segments[1]); 
                } 
                else if (lines[i].ToLower().Contains(YClearedKeyword.ToLower())) 
                { 
                    vol.YCleared = int.Parse(segments[1]); 
                } 
                else if (lines[i].ToLower().Contains(ZClearedKeyword.ToLower())) 
                { 
                    vol.ZCleared = int.Parse(segments[1]); 
                } 
            } 
 
 
            return vol; 
        } 
 
        void EjectCargo(string ON_OFF) 
        { 
            //throw out all cargo 
            int index = -1; 
            for (int i = 0; i < ejectors.Count; i++) 
            { 
                if (ejectors[i].CustomName.ToLower().Contains(ejectorName.ToLower())) 
                { 
                    index = i; 
                    break; 
                } 
            } 
            if (index == -1) { throw new Exception("Couldn't find ejector on ship."); } 
 
            IMyCollector ejector = ejectors[index] as IMyCollector; 
 
            if (ON_OFF == "ON") 
            { 
                ejector.ApplyAction("OnOff_On"); 
                ejector.SetValueBool("CollectAll", true); 
                ejector.SetValueBool("ThrowOut", true); 
 
            } 
            else 
            { 
                ejector.ApplyAction("OnOff_Off"); 
                ejector.SetValueBool("CollectAll", false); 
                ejector.SetValueBool("ThrowOut", false); 
            } 
 
        } 
        void SetupMinMaxXYZ(List<GPS> points) 
        { 
 
 
            if (points.Count == 0) 
            { 
                throw new Exception("Didn't find GPS waypoints on panel."); 
            } 
            else if (points.Count == 1) 
            { 
                //if only one point, create a box of default size around that point. 
 
                minX = (int)(points[0].X - defaultRadius); 
                minY = (int)(points[0].Y - defaultRadius); 
                minZ = (int)(points[0].Z - defaultRadius); 
 
                maxX = (int)(points[0].X + defaultRadius); 
                maxY = (int)(points[0].Y + defaultRadius); 
                maxZ = (int)(points[0].Z + defaultRadius); 
            } 
            else if (points.Count == 2) 
            { 
                 
                //if there are only two points,  
                //create a box centered on the midpoint between the two, 
                //with the diameter equal to the distance between them. 
                double delx; 
                double dely; 
                double delz; 
                double diameter; 
                delx = points[0].X - points[1].X; 
                dely = points[0].Y - points[1].Y; 
                delz = points[0].Z - points[1].Z; 
                diameter = Math.Sqrt(Math.Pow(delx, 2.0) + Math.Pow(dely, 2.0) + Math.Pow(delz, 2.0)); 
 
                //Get the vector that points to the midpoint of the two GPS points 
                double midx;// x1-xm-x2------0;xm = x2 + (x1 - x2)/2 = .5x2 + .5x1; xm = x1 - (x1 - x2)/2 = .5x1 + .5x2; 
                double midy; 
                double midz; 
                midx = (points[0].X + points[1].X) / 2.0; 
                midy = (points[0].Y + points[1].Y) / 2.0; 
                midz = (points[0].Z + points[1].Z) / 2.0; 
                //midx = delx / 2.0; 
                //midy = dely / 2.0; 
                //midz = delz / 2.0; 
 
                minX = (int)(midx - diameter / 2.0); 
                minY = (int)(midy - diameter / 2.0); 
                minZ = (int)(midz - diameter / 2.0); 
 
                maxX = (int)(midx + diameter / 2.0); 
                maxY = (int)(midy + diameter / 2.0); 
                maxZ = (int)(midz + diameter / 2.0); 
 
            } 
            else 
            { 
                //if there are many points, create a box that encompases all points. 
                minX = int.MaxValue; 
                minY = int.MaxValue; 
                minZ = int.MaxValue; 
                maxX = int.MinValue; 
                maxY = int.MinValue; 
                maxZ = int.MinValue; 
 
                for (int i = 0; i < points.Count; i++) 
                { 
                    if (maxX < points[i].X) 
                    { 
                        maxX = points[i].X; 
                    } 
                    if (maxY < points[i].Y) 
                    { 
                        maxY = points[i].Y; 
                    } 
                    if (maxZ < points[i].Z) 
                    { 
                        maxZ = points[i].Z; 
                    } 
                    if (minX > points[i].X) 
                    { 
                        minX = points[i].X; 
                    } 
                    if (minY > points[i].Y) 
                    { 
                        minY = points[i].Y; 
                    } 
                    if (minZ > points[i].Z) 
                    { 
                        minZ = points[i].Z; 
                    } 
                } 
            } 
        } 
 
         
        bool IsShipCloseEnough(IMyRemoteControl remote) 
        { 
 
            double xNow = (double)remote.GetPosition().GetDim(0); 
            double yNow = (double)remote.GetPosition().GetDim(1); 
            double zNow = (double)remote.GetPosition().GetDim(2); 
            positionX = xNow; 
            positionY = yNow; 
            positionZ = zNow; 
             
 
            //3d distance formula: 
            if (GPSCloseEnough > Math.Sqrt(Math.Pow(xNow - destinationX, 2) + Math.Pow(yNow - destinationY, 2) + Math.Pow(zNow - destinationZ, 2))) 
            { 
                return true; 
                //remote.ApplyAction("AutoPilot_Off"); 
            } 
            else 
            { 
                return false; 
            } 
             
        } 
        void GetCurrentDestination() 
        { 
            //if it's in the list, we want to update it 
            bool inlist = false; 
            for (int i = 0; i < gpsList.Count; i++) 
            { 
                if (gpsList[i].Name.Equals(destinationWaypointName)) 
                { 
                    gpsList[i].X = (int)destinationX; 
                    gpsList[i].Y = (int)destinationY; 
                    gpsList[i].Z = (int)destinationZ; 
                    inlist = true; 
                    break; 
                } 
            } 
            //if it's not in the list, we want to add it 
            if (!inlist) 
            { 
                GPS des = new GPS(); 
                des.Name = destinationWaypointName; 
                des.X = (int)destinationX; 
                des.Y = (int)destinationY; 
                des.Z = (int)destinationZ; 
                gpsList.Add(des); 
            } 
        } 
 
        void GetAllStoredInfo() 
        { 
            //The purpose of this function is to get all the information in the text panel. 
 
 
            for (int i = 0; i < panels.Count; i++) 
            { 
                if (panels[i].CustomName.ToLower().Contains(textPanelName.ToLower())) 
                { 
                    //get the index for the text panel for outputting 
                    panelIndex = i; 
                    break; 
                } 
            } 
            if (panelIndex < 0) { throw new Exception("Need LCD Panel."); } 
 
 
            //read waypts from text panel and store them all in a list 
            ParsePanelText(); 
 
             
            for (int i = 0; i < gpsList.Count; i++) 
            { 
                //add roid points to the list 
                if (gpsList[i].Name.ToLower().Contains(roidWaypointKeyword)) 
                { 
                    roidPoints.Add(gpsList[i]); 
                } 
            } 
            SetupMinMaxXYZ(roidPoints); 
 
            clearedVol = GetClearableVolume(); 
 
            //GetState(); //get the text state of the bot from the panel or initialize it to go mine 
 
        } 
        void Handler_Mining() 
        { 
            //go mine more 
            debugText += "CargoFull()?\n"; 
            if ((!CargoFull(cargos, fullEnough) || !CargoFull(drills, fullEnough)) && clearedVol.ZCleared < clearedVol.ZMax) 
            { 
                //if there is still room in the cargo and there is area to clear,  
                //mine more 
                debugText += "Mine()\n"; 
                MineCuboid(); 
            } 
            else 
            { 
                //we are all done mining and need to drop off 
                debugText += "CargoFull() returning...\n"; 
 
                 
 
                if (useConnector) 
                { 
                    GoToArea(dockStartWaypointKeyword, gpsList); 
                    state = state_preparingToDock; 
                    //align for the docking 
                } 
                else 
                { 
                    GoToArea(dropoffWaypointKeyword, gpsList); 
                    state = state_goingToEject; 
                    //return to the drop zone to eject 
                } 
            } 
        } 
        void Handler_ReturnToStart() 
        { 
 
            //make sure that dropping off has finished, i.e. cargo is basically empty 
 
            //turn off connector 
            EjectCargo("OFF"); 
            //go forward 
            IMyRemoteControl remote = remotes[remoteIndex] as IMyRemoteControl; 
            remote.ApplyAction("Forward"); 
            if (CargoFull(cargos, emptyEnough)) 
            { 
                //go to mining area 
                if (clearedVol.ZCleared < clearedVol.ZMax) 
                { 
                    //GoToArea(, gpsList); 
 
                    GPS destination = new GPS(); 
                    destination.X = minX; 
                    destination.Y = minY; 
                    destination.Z = minZ; 
                    SetDestination(destination); 
                     
                    state = state_goingToMine; 
                } 
            } 
        } 
        void Handler_DumpOnArrival() 
        { 
 
            //dump stuff 
            EjectCargo("ON"); 
            state = state_ejecting; 
             
        } 
        void Handler_GoToDock() 
        { 
            IMyRemoteControl remote = remotes[remoteIndex] as IMyRemoteControl; 
            remote.ApplyAction(dockDirectionAction);//reverse into the docking spot 
            GoToArea(dockEndWaypointKeyword, gpsList); 
 
            state = state_attemptingToDock; 
        } 
        void UpdateStates() 
        { 
            switch (state) 
            { 
                case state_mining_clearing: 
                    Handler_Mining(); 
                    break; 
                case state_mining_preparing: 
                    Handler_Mining(); 
                    break; 
                case state_goingToMine: 
                    Handler_Mining(); 
                    break; 
                case state_goingToEject: 
                    Handler_DumpOnArrival(); 
                    break; 
                case state_ejecting: 
                    Handler_ReturnToStart(); 
                    break; 
                case state_preparingToDock: 
                    Handler_GoToDock(); 
                    break; 
                case state_attemptingToDock: 
                    Handler_DumpOnArrival(); 
                    break; 
                case state_docked: 
                    Handler_ReturnToStart(); 
                    break; 
                default: 
                    //couldn't find the state, so start over 
                    state = ""; 
                    break; 
            } 
            timeInStatus = 0; 
        } 
 
        void WriteToTextPanel() 
        { 
 
            IMyTextPanel panel = panels[panelIndex] as IMyTextPanel; 
            //Write the gps points back onto the panel. 
            for (int i = 0; i < gpsList.Count; i++) 
            { 
                data += gpsList[i].ToString() + "\n"; 
            } 
            data += "current position:" + (int)positionX + ":" + (int)positionY + ":" + (int)positionZ + ":\n"; 
            //data += "GPS:" + destinationWaypointName + ":" + destinationX + ":" + destinationY + ":" + destinationZ + ":\n"; 
            //write slice info: 
            data += Slice_Keyword + ":" + sliceMin + ":" + sliceMax + "\n"; 
            //write the state of the bot: 
            data += State_Keyword + ":" + state + "\n"; 
            //update time in status 
            data += TimeInStatus_Keyword + ":" + timeInStatus + "\n"; 
            //write the area cleared info onto the panel 
            data += XClearedKeyword + ":" + clearedVol.XCleared + ":" + clearedVol.XMax + "\n"; 
            data += YClearedKeyword + ":" + clearedVol.YCleared + ":" + clearedVol.YMax + "\n"; 
            data += ZClearedKeyword + ":" + clearedVol.ZCleared + ":" + clearedVol.ZMax + "\n"; 
 
            panel.WritePublicText(data, false); 
            if (debugMode) 
            { 
                panel.WritePublicText(debugText, true); 
            } 
        } 
 
        void Main(string args) 
        { 
            //GridTerminalSystem.GetBlocks(blocks); 
            GridTerminalSystem.GetBlocksOfType<IMyRemoteControl>(remotes); 
            GridTerminalSystem.GetBlocksOfType<IMyCargoContainer>(cargos); 
            GridTerminalSystem.GetBlocksOfType<IMyShipDrill>(drills); 
            GridTerminalSystem.GetBlocksOfType<IMyTextPanel>(panels); 
            GridTerminalSystem.GetBlocksOfType<IMyShipConnector>(ejectors); 
 
 
            GetAllStoredInfo(); 
             
            //get that remote block index 
            for (int i = 0; i < remotes.Count; i++ ) 
            { 
                if (remotes[i].CustomName.ToLower().Contains(remoteName.ToLower())) 
                { 
                    remoteIndex = i; 
                    break; 
                } 
            } 
            if (remoteIndex == null) { throw new Exception("Didn't find remote block."); } 
 
 
            if (!remotes[remoteIndex].GetValueBool("AutoPilot")) 
            { 
                //if autopilot is off & we reached our destination, do something new 
 
                //checks if desx,y,z is reasonably close to current location of remote 
                if (IsShipCloseEnough(remotes[remoteIndex] as IMyRemoteControl) ||  
                    (destinationX == 0 && destinationY == 0 && destinationZ == 0)) 
                { 
                    UpdateStates(); 
                } 
                else 
                { 
                    //tizurn dat thang back on yo 
                    remotes[remoteIndex].SetValueBool("AutoPilot", true); 
                     
                } 
                 
            } 
            else if (timeInStatus > stateTimeoutThreshold) 
            { 
                //try turning off autopilot b/c it might be stuck 
                remotes[remoteIndex].SetValueBool("AutoPilot", false); 
            } 
            else if (destinationX == 0 && destinationY == 0 && destinationZ == 0) 
            { 
                //the destination is probably messed up. reset 
                remotes[remoteIndex].SetValueBool("AutoPilot", false); 
            } 
 
             
 
 
            //getcurrent destination 
            //sets desx,y,z for outputting to panel 
            GetCurrentDestination(); 
 
            WriteToTextPanel(); 
 
 
            data = ""; 
            debugText = ""; 
            cargos.Clear(); 
            drills.Clear(); 
            panels.Clear(); 
            remotes.Clear(); 
            ejectors.Clear(); 
 
            gpsList.Clear(); 
            roidPoints.Clear(); 
            remoteIndex = -1; 
            panelIndex = -1; 
 
 
        } 
