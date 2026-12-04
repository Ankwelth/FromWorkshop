Vector3D passedPos;  
Vector3D passedUpPos;  
Vector3D passedForwardPos;  
Vector3D passedRightPos;  
Boolean navigated = false;  
Boolean aligned = false;  
Vector3D lastPosition = new Vector3D(0,0,0);  
int alignmentCounter = 0;  
Boolean initialized = false;  
MyList<OrientedGyro> orientedGyros = new MyList<OrientedGyro>();  
MyList<DockBlock> dBlockList;  
DockBlock defaultDBlock;  
DockBlock currentDock;  
String defaultMothership; 
String currentMothership;  
String requestedMothership;  
String childshipName;  
Boolean isDocked = false;  
Boolean isDocking = false;  
Boolean hadToUndock = false;  
Boolean didUndock = false;  
Boolean hasRelatedDocksToLock = false;  
Boolean hasOnDock = false;  
Boolean useSecondDelay = false; 
List<String> relatedDocksToLock = new List<String>();  
Matrix shipOrientationByDockingPoint;  
int responseWaitCounter=0;  
int dockedDelay=0;  
IMyRemoteControl remote;  
String lastArgument;  
String currentMothershipSize;  
String passThroughBlockName; 
int runningTasks = 0; 
String version="1.1"; 
 
public Program() {  
	initialize(); 
	//If storage is populated load from it 
	Echo("Loading, Storage Length: " + Storage.Length); 
	 
	//If the storage version does not match this version, don't load storage. Otherwise, rip off the version and continue 
	if (!Storage.StartsWith(version + ";")) { 
		Storage = ""; 
	} else { 
		Storage = Storage.Substring(version.Length + 1); 
	} 
	 
	if (Storage.Length > 0) {  
		var parts = Storage.Split(';');  
		lastArgument = getString(parts[0]);  
		currentMothershipSize = getString(parts[1]);  
		currentMothership = getString(parts[2]); 
		requestedMothership = getString(parts[3]); 
		String thisDockId = getString(parts[4]); 
		if (thisDockId != null) { 
			for(int i=0; i<dBlockList.Count; i++){  
				if(thisDockId.Equals(dBlockList[i].DockId) && "".Equals(dBlockList[i].RingLeader)){  
					currentDock = dBlockList[i];  
					break;  
				}  
			}  
		} 
		alignmentCounter = Int32.Parse(parts[5]); 
		dockedDelay = Int32.Parse(parts[6]); 
		responseWaitCounter = Int32.Parse(parts[7]); 
		isDocked = Boolean.Parse(parts[8]); 
		isDocking = Boolean.Parse(parts[9]); 
		hadToUndock = Boolean.Parse(parts[10]); 
		didUndock = Boolean.Parse(parts[11]); 
		hasOnDock = Boolean.Parse(parts[12]); 
		hasRelatedDocksToLock = Boolean.Parse(parts[13]); 
		navigated = Boolean.Parse(parts[14]); 
		aligned = Boolean.Parse(parts[15]); 
		passedPos = getVector(parts[16]); 
		passedForwardPos = getVector(parts[17]); 
		passedUpPos = getVector(parts[18]); 
		passedRightPos = getVector(parts[19]); 
		relatedDocksToLock = getStringList(parts[20]); 
		if (parts.Length > 21){ 
			runningTasks = Int32.Parse(parts[21]); 
		} 
	}  
} 
 
public void Save() { 
	Storage = ""; 
 
	Echo("Saving..."); 
	//Strings 
	Storage = version + ";" + lastArgument + ";" + currentMothershipSize + ";" + currentMothership + ";" + requestedMothership + ";" + currentDock.DockId + ";"; 
	Echo("Strings saved..."); 
	//Ints 
	Storage = Storage + alignmentCounter + ";" + dockedDelay + ";" + responseWaitCounter + ";"; 
	Echo("Ints saved..."); 
	//Booleans 
	Storage = Storage + isDocked + ";" + isDocking + ";" + hadToUndock + ";" + didUndock + ";" + hasOnDock + ";" + hasRelatedDocksToLock + ";" +navigated + ";" + aligned + ";"; 
	Echo("Booleans saved..."); 
	//Vectors 
	Storage = Storage + passedPos + ";" + passedForwardPos + ";" + passedUpPos + ";" + passedRightPos + ";"; 
	Echo("Vectors saved..."); 
	//Lists 
	Storage = Storage + "["; 
	for(int i=0; i<relatedDocksToLock.Count; i++){ 
		Storage = Storage + relatedDocksToLock[i]; 
		if (relatedDocksToLock.Count - i > 1){ 
			Storage = Storage + "`"; 
		} 
	} 
	Storage = Storage + "]"; 
	Echo("Docks saved..."); 
	 
	Storage = Storage + ";" + runningTasks; 
} 
   
public void Main(string argument) {   
	String inUseArgument = argument;  
	if(hadToUndock){  
		inUseArgument = lastArgument;  
		hadToUndock = false;  
	}  
	  
	//Needs to wait a second to know if the other block can lock 
	//Waits two seconds before calling on dock so if its dependant on the ring it works 
	if (hasRelatedDocksToLock || hasOnDock) {  
		dockedDelay++; 
	}  
	  
	//Locks related docks if necessary 
	if (hasRelatedDocksToLock && dockedDelay > (useSecondDelay ? 1 : 60)) {  
		for (int i=0; i<relatedDocksToLock.Count; i++){  
			String relatedBlock = relatedDocksToLock[i];  
			for (int j=0; j<dBlockList.Count; j++){  
				if(relatedBlock.Equals(dBlockList[j].DockId) && dBlockList[j].RingLeader.Equals(currentDock.DockId) ){  
					DockBlock ringDock = dBlockList[j];  
					ringDock.Lock();  
				}  
			}  
		}  
		relatedDocksToLock=new List<String>();  
		hasRelatedDocksToLock=false;  
	}  
	 
	//Calls the onDock if necessary. 
	if (hasOnDock && dockedDelay > (useSecondDelay ? 2 : 120)) {  
		runEvent(currentDock.OnDock, currentDock.OnDockParameters,"OnDock"); 
		hasOnDock=false;  
		runningTasks--; 
	} 
	 
	//Once its hit two seconds its no longer needed. Reset for next call. 
	if (dockedDelay > (useSecondDelay ? 2 : 120)){ 
		dockedDelay = 0; 
	} 
	 
	//Only wait five seconds for a response. Should be way more than enough 
	if (isDocking && !navigated){  
		responseWaitCounter++;  
	}  
	  
	if (responseWaitCounter > (useSecondDelay ? 10 : 300)) {  
		Echo("Docking Request Timeout");  
		isDocking = false;  
		runningTasks--; 
		responseWaitCounter = 0; 
	}  
	 
	//TODO: Expand this to find out where you're docked 
	if(currentDock != null){  
		if(isDocked && !currentDock.isLocked()){ 
			currentMothership = ""; 
			if(!"".Equals(currentDock.OnUndock)) { 
				runningTasks--; 
				runEvent(currentDock.OnUndock, currentDock.OnUndockParameters,"OnUndock"); 
			} 
		} 
		isDocked = currentDock.isLocked(); 
	}  
	 
	//If this is the first run or its being reloaded, gather needed information/blocks 
	if(!initialized || "Reinitialize".Equals(inUseArgument)) {  
		Storage = ""; 
		initialize(); 
		navigated = false;  
		aligned = false;  
		isDocking = false;  
	}  
	 
	Vector3D velocity = remote.GetShipVelocities().LinearVelocity; 
	double speed = remote.GetShipSpeed(); 
	 
	if (inUseArgument != null &&  
		!"".Equals(inUseArgument) &&  
		!"Reinitialize".Equals(inUseArgument) && 
		!inUseArgument.StartsWith("GetChildren") && 
		!inUseArgument.StartsWith("CancelDocking") && 
		!inUseArgument.StartsWith("KeepAlive") &&  
		!inUseArgument.StartsWith("RequestDocking") &&  
		!inUseArgument.StartsWith("MothershipResponse") && 
		passThroughBlockName != null && 
		!"".Equals(passThroughBlockName)) 
	{ 
		IMyTerminalBlock passThroughBlock = GridTerminalSystem.GetBlockWithName(passThroughBlockName);  
		if (passThroughBlock != null) { 
			IMyProgrammableBlock pTProgBlock = (IMyProgrammableBlock) passThroughBlock;  
			pTProgBlock.TryRun(inUseArgument); 
		} 
	} 
	 
	//If a mothership has requested children, see if this ship is either the requested one or specifically asked for 
	if(inUseArgument != null && inUseArgument.StartsWith("GetChildren") && !isDocking) {  
		String [] splitArgs = inUseArgument.Split(',');  
		String mothershipToGo = "";  
		String shipList = "";  
		Boolean shouldGo = false;  
		for (int i=1; i<splitArgs.Length; i++){  
			String[] argItem = splitArgs[i].Split('=');  
			if("MothershipName".Equals(argItem[0])){  
				mothershipToGo = argItem[1];  
			} else if ("ShipsToCall".Equals(argItem[0])){  
				shipList = argItem[1];  
			}  
		}  
		  
		if (!"".Equals(shipList)){  
			shouldGo = shipList.Contains("|" + childshipName + "|");  
		} else {  
			shouldGo = mothershipToGo.Equals(defaultMothership);  
		}  
		  
		if (shouldGo) {  
			inUseArgument = "RequestDocking,DockAt=" + mothershipToGo;  
		}  
	}  
	 
	//Cancel an ongoing docking request 
	if(inUseArgument != null && inUseArgument.StartsWith("CancelDocking") && isDocking) { 
		String [] splitArgs = inUseArgument.Split(','); 
		Boolean forMe = false; 
		for (int i=0; i<splitArgs.Length; i++){ 
			String [] thisArg = splitArgs[i].Split('='); 
			if("ChildshipName".Equals(thisArg[0]) && childshipName.Equals(thisArg[1])) {  
				forMe = true;  
			} 
		}	 
		 
		if(!forMe) { 
			doBeforeReturn(); 
			return; 
		} 
		var antennas = new List<IMyTerminalBlock>();  
		GridTerminalSystem.GetBlocksOfType<IMyRadioAntenna>(antennas);  
		IMyRadioAntenna antenna = antennas[0] as IMyRadioAntenna;  
		  
		String message = "CancelNotification,ChildshipName=" + childshipName + ",MothershipName=" + currentMothership;  
		antenna.TransmitMessage(message);  
		 
		runningTasks = 0; 
		navigated = false;  
		aligned = false;  
		isDocking = false;  
		isDocked = false;  
		currentMothership = ""; 
		orientedGyros = new MyList<OrientedGyro>(); 
		remote.SetAutoPilotEnabled(false);  
		remote.ClearWaypoints();		 
	} else if(inUseArgument != null && inUseArgument.StartsWith("KeepAlive") && isDocking) { 
		String [] splitArgs = inUseArgument.Split(','); 
		Boolean forMe = false; 
		Boolean currentRequest = false; 
		int delay = 0; 
		for (int i=0; i<splitArgs.Length; i++){ 
			String [] thisArg = splitArgs[i].Split('='); 
			if("ChildshipName".Equals(thisArg[0]) && childshipName.Equals(thisArg[1])) {  
				forMe = true;  
			} else if ("MothershipName".Equals(thisArg[0]) && requestedMothership.Equals(thisArg[1])){ 
				currentRequest = true; 
			} else if ("Time".Equals(thisArg[0])) { 
				delay = Int32.Parse(thisArg[1]); 
			} 
		}	 
				 
		if(forMe && currentRequest) { 
			responseWaitCounter = -(useSecondDelay ? 1 : 60) * delay; 
		}	 
	} else if(inUseArgument != null && inUseArgument.StartsWith("RequestDocking") && isDocking) { 
		Echo("Already docking!"); 
	} else if(inUseArgument != null && inUseArgument.StartsWith("RequestDocking") && !isDocking){  
		//Request docking 
		String [] splitArgs = inUseArgument.Split(',');  
		String dockId = null;  
		requestedMothership = defaultMothership;  
		for (int i=1; i<splitArgs.Length; i++){  
			String [] parameter = splitArgs[i].Split('=');  
			if ("DockAt".Equals(parameter[0])){  
				requestedMothership = parameter[1].Trim();  
			} else if ("Using".Equals(parameter[0])){  
				dockId = childshipName + "-" + parameter[1].Trim();  
			}  
		}  
		DockBlock dock = null;  
		if (dockId != null) {  
			for(int i=0; i<dBlockList.Count; i++){  
				if(dockId.Equals(dBlockList[i].DockId) && "".Equals(dBlockList[i].RingLeader)){  
					dock = dBlockList[i];  
					break;  
				}  
			}  
		} else if (dockId == null && defaultDBlock != null) { 
			dock = defaultDBlock; 
		} 
		  
		if (dock == null) { 
			Echo("No dock found!"); 
			doBeforeReturn(); 
			return; 
		} 
		  
		DockBlock lastDock = currentDock;  
		  
		if (requestedMothership.Equals(currentMothership) && isDocked){  
			//If you're already docked here, don't redock 
			Echo("Already docked at " + requestedMothership + " using " + dock.DockId);  
			doBeforeReturn(); 
			return;  
		} else {  
			currentDock = dock;  
		}  
		  
		var antennas = new List<IMyTerminalBlock>();  
		GridTerminalSystem.GetBlocksOfType<IMyRadioAntenna>(antennas);  
		IMyRadioAntenna antenna = antennas[0] as IMyRadioAntenna;  
		  
		String message = "MothershipRequest,MothershipName=" + requestedMothership + ",RequestorName=" + childshipName + "," + currentDock.getMessageData();  
		antenna.TransmitMessage(message);  
		responseWaitCounter = 0;  
		isDocking = true;  
		runningTasks++; 
		Echo("Requesting docking at " + requestedMothership + " Using " + currentDock.DockId);  
	} else if(inUseArgument != null && inUseArgument.StartsWith("MothershipResponse") && isDocking){  
		//If docking is in requested, process the mothership response 
		String [] splitArgs = inUseArgument.Split(',');  
		  
		if(!requestedMothership.Equals(splitArgs[1].Split('=')[1]) || !childshipName.Equals(splitArgs[2].Split('=')[1])) {  
			//If the response isn't for this ship, quit 
			doBeforeReturn(); 
			return;  
		}  
		  
		//If the request is rejected or malformed, return 
		//TODO - If the default dock was used try alternatives? 
		if("REJECTED".Equals(splitArgs[3].Split('=')[1])) {  
			Echo("Docking Request Rejected " + argument);  
			isDocking = false;  
			DockBlock dock = null;  
			runningTasks--; 
			 
			if (currentDock.BackupDock != null && !"".Equals(currentDock.BackupDock)) {  
				for(int i=0; i<dBlockList.Count; i++){  
					if(currentDock.BackupDock.Equals(dBlockList[i].DockId) && "".Equals(dBlockList[i].RingLeader)){  
						dock = dBlockList[i];  
						break;  
					}  
				}  
				if (dock == null) { 
					Echo("No dock found for ID : " + currentDock.BackupDock); 
					doBeforeReturn(); 
					return; 
				} 
				currentDock = dock; 
				var antennas = new List<IMyTerminalBlock>();  
				GridTerminalSystem.GetBlocksOfType<IMyRadioAntenna>(antennas);  
				IMyRadioAntenna antenna = antennas[0] as IMyRadioAntenna;  
				  
				String message = "MothershipRequest,MothershipName=" + requestedMothership + ",RequestorName=" + childshipName + "," + currentDock.getMessageData();  
				antenna.TransmitMessage(message);  
				responseWaitCounter = 0;  
				isDocking = true;  
				runningTasks++; 
				Echo("Requesting docking at " + requestedMothership + " Using " + currentDock.DockId);  
			}  
			doBeforeReturn();	 
			return;  
		} else if(!"SUCCESS".Equals(splitArgs[3].Split('=')[1])) {  
			Echo("Docking Request Returned Error");  
			isDocking = false;  
			runningTasks--; 
			doBeforeReturn(); 
			return;  
		} 
  
		Echo("Docking Request Accepted at " + requestedMothership + " Using " + currentDock.DockId);  
		  
		runEvent(currentDock.OnAccept, currentDock.OnAcceptParameters,"OnAccept"); 
		 
		currentMothership = requestedMothership;  
		  
		Echo("Unlocking...");  
		  
		for (int i=0; i<dBlockList.Count;i++){  
			if(dBlockList[i].isLocked() && !hadToUndock){  
				hadToUndock = true;  
				lastArgument = inUseArgument;  
			}  
			dBlockList[i].turnOn();  
			dBlockList[i].Unlock();  
			dBlockList[i].turnOff();  
		}  
		  
		//Need to up the delay if undocking had to occur 
		if(hadToUndock) {  
			responseWaitCounter = 0;  
			doBeforeReturn(); 
			return;  
		}  
		  
		isDocked = false;  
		 
		//Get a list of gyros and wrap them in the helper class 
		if (orientedGyros.Count == 0) {		 
			shipOrientationByDockingPoint = getAdjustedOrientation(); 
			 
			var gyroscopes = new List<IMyTerminalBlock>();  
			GridTerminalSystem.GetBlocksOfType<IMyGyro>(gyroscopes, x => ((IMyFunctionalBlock) x).Enabled);  
			orientedGyros  = new MyList<OrientedGyro>();  
			for(int i=0; i<gyroscopes.Count; i++){  
				OrientedGyro oGyro = new OrientedGyro(gyroscopes[i],shipOrientationByDockingPoint);  
				orientedGyros.Add(oGyro);  
			}  
		}  
		  
		Echo("Parsing passed data...");  
		 
		//Parse the response data needed to dock properly 
		double dockDistance = 50.0;  
		double upOffset = 0.0; 
		double rightOffset = 0.0; 
		for(int i=4; i<splitArgs.Length; i++){  
			String [] argNameAndValue = splitArgs[i].Split('=');  
			if(argNameAndValue[0] == "Position"){  
				passedPos = getVector (argNameAndValue[1]);  
			} else if(argNameAndValue[0] == "ForwardPosition"){  
				passedForwardPos = getVector (argNameAndValue[1]);  
			} else if(argNameAndValue[0] == "RightPosition"){  
				passedRightPos = getVector (argNameAndValue[1]);  
			} else if(argNameAndValue[0] == "UpPosition"){  
				passedUpPos = getVector (argNameAndValue[1]);  
			} else if(argNameAndValue[0] == "DockDistance"){  
				dockDistance = Double.Parse(argNameAndValue[1]);  
			} else if(argNameAndValue[0] == "MothershipSize"){  
				currentMothershipSize = argNameAndValue[1];  
			} else if(argNameAndValue[0] == "UpOffset"){  
				upOffset = Double.Parse(argNameAndValue[1]);  
			} else if(argNameAndValue[0] == "RightOffset"){  
				rightOffset = Double.Parse(argNameAndValue[1]);  
			} 
		}  
		  
		Vector3D newPos = Vector3D.Multiply(passedForwardPos, (float) dockDistance);   
		newPos = Vector3D.Add(newPos, passedPos);   
		 
		if (rightOffset != 0.0) { 
			Vector3D rightOffsetVector = Vector3D.Multiply(passedRightPos, (float) rightOffset); 
			newPos = Vector3D.Add(newPos, rightOffsetVector); 
		} 
		 
		if (upOffset != 0.0) { 
			Vector3D upOffsetVector = Vector3D.Multiply(passedUpPos, (float) upOffset); 
			newPos = Vector3D.Add(newPos, upOffsetVector); 
		} 
		  
		//Pilot to the necessary point. 
		remote.ClearWaypoints();    
		remote.AddWaypoint(newPos, "Last Docking Pos");    
		remote.SetAutoPilotEnabled(true);   
		navigated = true;  
		aligned = false;	  
	} else if (remote.IsAutoPilotEnabled == false && navigated == true && aligned == false) {  
		//Once autopilot completes, do alignment and dock 
		shipOrientationByDockingPoint = getAdjustedOrientation(); 
		 
		//Get a list of gyros and wrap them in the helper class - try here in case this is a reset 
		if (orientedGyros.Count == 0) {				 
			var gyroscopes = new List<IMyTerminalBlock>();  
			GridTerminalSystem.GetBlocksOfType<IMyGyro>(gyroscopes);  
			orientedGyros  = new MyList<OrientedGyro>();  
			for(int i=0; i<gyroscopes.Count; i++){  
				OrientedGyro oGyro = new OrientedGyro(gyroscopes[i],shipOrientationByDockingPoint);  
				orientedGyros.Add(oGyro);  
			}  
		} 
  
		//If orientation is completed, adjust the location and dock. 
		if(orient(orientedGyros, shipOrientationByDockingPoint, Vector3D.Negate(passedForwardPos), passedUpPos)){  
			currentDock.turnOn();  
			double shipMass = remote.CalculateShipMass().PhysicalMass; 
			  
			Vector3D forwardPos = shipOrientationByDockingPoint.Forward;    
			Vector3D rightPos = shipOrientationByDockingPoint.Right;    
			Vector3D upPos = shipOrientationByDockingPoint.Up;  
			Vector3D pos = currentDock.GetPosition();    
  
			float upPower;  
			float downPower;  
			float rightPower;  
			float leftPower;  
			float forwardPower;  
			float backwardPower;  
			  
			//Fetch thrusters and their power. 
			var upThrusters = get_thrusters_in_direction(shipOrientationByDockingPoint.Up, out upPower);  
			var downThrusters = get_thrusters_in_direction(shipOrientationByDockingPoint.Down, out downPower);  
			var rightThrusters = get_thrusters_in_direction(shipOrientationByDockingPoint.Right, out rightPower);  
			var leftThrusters = get_thrusters_in_direction(shipOrientationByDockingPoint.Left, out leftPower);  
			var forwardThrusters = get_thrusters_in_direction(shipOrientationByDockingPoint.Forward, out forwardPower);  
			var backwardThrusters = get_thrusters_in_direction(shipOrientationByDockingPoint.Backward, out backwardPower);  
  
			Vector3D distance = pos - passedPos;  
			double distanceLength = distance.Length();  
			double bufferDistance = 0.0; 
			  
			//Different blocks and grid combos need different stopping distances 
			//TODO: Probably needs some refinement for some combos. 
			if(currentDock.Type != DockBlock.DockType.LandingGear){  
				if (currentDock.ShipClass.ToString().Equals(currentMothershipSize)){ 
					bufferDistance = (currentDock.ShipClass == DockBlock.DockShipClass.LargeShip) ? 2.7 : 0.7;  
				} else { 
					bufferDistance = 2.0;  
				} 
			} else if(currentDock.Type == DockBlock.DockType.LandingGear){  
				if (currentDock.ShipClass.ToString().Equals(currentMothershipSize)){ 
					bufferDistance = (currentDock.ShipClass == DockBlock.DockShipClass.LargeShip) ? 1.7 : -0.25;  
				} else { 
					bufferDistance = -1.7;  
				} 
			}  
			 
			//Set thruster overrride to 0 before recalculating what movement to take. 
			set_thrust_override(upThrusters, 0.0f);  
			set_thrust_override(downThrusters, 0.0f);  
			set_thrust_override(leftThrusters, 0.0f);  
			set_thrust_override(rightThrusters, 0.0f);  
			set_thrust_override(forwardThrusters, 0.0f);  
			set_thrust_override(backwardThrusters, 0.0f);  
						  
			forwardPos = forwardPos * 0.5;  
			upPos = upPos * 0.5;  
			rightPos = rightPos * 0.5;  
			 
			Vector3D directionOfGravity = remote.GetNaturalGravity();  
			  
			//Figure out the largest distance to go and move along it until docked. 
			if ( (distance + rightPos).Length() < distanceLength) {  
				Vector3D remainingDistance = getRemainingDistanceVector(rightPos, distance, 0.2);  
				double gravityForce = getGravityForce(rightPos, directionOfGravity, shipMass);  
				adjustThrust(rightThrusters, leftThrusters, speed, rightPower, leftPower, gravityForce, shipMass, remainingDistance.Length());  
			} else if ( (distance - rightPos).Length() < distanceLength) {  
				Vector3D remainingDistance = getRemainingDistanceVector(Vector3D.Negate(rightPos), distance, 0.2);  
				double gravityForce = getGravityForce(Vector3D.Negate(rightPos), directionOfGravity, shipMass);  
				adjustThrust(leftThrusters, rightThrusters, speed, leftPower, rightPower, gravityForce, shipMass, remainingDistance.Length());  
			} else if ( (distance + upPos).Length() < distanceLength) {  
				Vector3D remainingDistance = getRemainingDistanceVector(upPos, distance, 0.2);  
				double gravityForce = getGravityForce(upPos, directionOfGravity, shipMass);  
				adjustThrust(upThrusters, downThrusters, speed, upPower, downPower, gravityForce, shipMass, remainingDistance.Length());  
			} else if ( (distance - upPos).Length() < distanceLength) {  
				Vector3D remainingDistance = getRemainingDistanceVector(Vector3D.Negate(upPos), distance, 0.2);  
				double gravityForce = getGravityForce(Vector3D.Negate(upPos), directionOfGravity, shipMass);  
				adjustThrust(downThrusters, upThrusters, speed, downPower, upPower, gravityForce, shipMass, remainingDistance.Length());  
			} else if ( (distance + forwardPos).Length() < distanceLength && distanceLength > Math.Abs(bufferDistance)) {  
				Vector3D remainingDistance = getRemainingDistanceVector(forwardPos, distance, bufferDistance);  
				double gravityForce = getGravityForce(forwardPos, directionOfGravity, shipMass);  
				adjustThrust(forwardThrusters, backwardThrusters, speed, forwardPower, backwardPower, gravityForce, shipMass, remainingDistance.Length());  
			} else if ( (distance - forwardPos).Length() < distanceLength && distanceLength > Math.Abs(bufferDistance)) {  
				Vector3D remainingDistance = getRemainingDistanceVector(Vector3D.Negate(forwardPos), distance, bufferDistance);  
				double gravityForce = getGravityForce(Vector3D.Negate(forwardPos), directionOfGravity, shipMass);  
				adjustThrust(backwardThrusters, forwardThrusters, speed, backwardPower, forwardPower, gravityForce, shipMass, remainingDistance.Length());  
			} else if (currentDock.CanLock()){  
				navigated = false;  
				aligned = false;  
				isDocking = false;  
				isDocked = true;  
				orientedGyros = new MyList<OrientedGyro>();  
				currentDock.Lock();  
				remote.ClearWaypoints();  
				List<String> relatedBlocks = currentDock.RelatedDocks;  
				hasRelatedDocksToLock = currentDock.RelatedDocks.Count > 0;  
				if (hasRelatedDocksToLock) {  
					relatedDocksToLock = currentDock.RelatedDocks;  
				}  
				for (int i=0; i<relatedBlocks.Count; i++){  
					String relatedBlock = relatedBlocks[i];  
					for (int j=0; j<dBlockList.Count; j++){  
						if(relatedBlock.Equals(dBlockList[j].DockId) && dBlockList[j].RingLeader.Equals(currentDock.DockId) ){  
							DockBlock ringDock = dBlockList[j];  
							ringDock.turnOn();  
						}  
					}  
				}  
				  
				Echo("Successfully Docked");  
				runningTasks--; 
				 
				if(!"".Equals(currentDock.OnDock)) {  
					hasOnDock=true; 
					runningTasks++; 
				}  
				if(!"".Equals(currentDock.OnUndock)) {  
					runningTasks++; 
				}  
			}  
		}  
	} 
	doBeforeReturn(); 
}   
  
private Boolean runEvent(String progBlockName, String argument, String action){ 
	Boolean ran = false; 
	IMyTerminalBlock onDockBlock = GridTerminalSystem.GetBlockWithName(progBlockName);  
	if (onDockBlock != null) { 
		IMyProgrammableBlock progBlock = (IMyProgrammableBlock) onDockBlock;  
		String fixedArg = argument.Replace("%MothershipName%",currentMothership).Replace("%CurrentDock%",currentDock.DockId.Split('-')[1]).Replace("%Action%",action);  
		ran = progBlock.TryRun(fixedArg); 
	} 
	return ran; 
} 
  
//Returns the force of natural gravity along the specified movement direction. 
private double getGravityForce(Vector3D directionOfMovement, Vector3D gravityVector, double shipMass) {  
	Vector3D normalizedGravity = gravityVector;  
	  
	if ( gravityVector.Length() == 0 ) {  
		return 0;  
	}  
	  
	double gravityAcceleration = normalizedGravity.Normalize();  
	Vector3D normalizedMovement = directionOfMovement;  
	normalizedMovement.Normalize();  
	  
	return gravityAcceleration *  Vector3D.Dot(normalizedGravity, normalizedMovement) * shipMass;  
}  
  
//Gets a vector representing the total best distance to travel in that direction to get closer to the nearest tenth unit  
private Vector3D getRemainingDistanceVector(Vector3D directionOfChange, Vector3D directionToGo, double bufferDistance) {  
	Vector3D returnVector = directionOfChange;  
	returnVector.Normalize();  
	Vector3D normalizedDirectionToGo = directionToGo;  
	double directionLength = normalizedDirectionToGo.Normalize();  
	double movementLength = Math.Abs(directionLength * Vector3D.Dot(normalizedDirectionToGo, returnVector)) - bufferDistance;  
	  
	returnVector = returnVector * movementLength;  
	  
	return returnVector;  
}  
  
//Deserializes the vectors passed 
private Vector3D getVector(String serializedVector){  
	String [] values = serializedVector.Replace("{","").Replace("}","").Split(' ');  
	Double xVal = Double.Parse(values[0].Split(':')[1]);  
	Double yVal = Double.Parse(values[1].Split(':')[1]);  
	Double zVal = Double.Parse(values[2].Split(':')[1]);  
	return new Vector3D(xVal,yVal,zVal);  
}  
 
//Orients a ship using a given matrix. 
Boolean orient(MyList<OrientedGyro> gyros, Matrix shipOrientation, Vector3D desiredForward, Vector3D desiredUp){  
	double ffDot = Vector3D.Dot(shipOrientation.Forward, desiredForward);  
	double rfDot = Vector3D.Dot(shipOrientation.Right, desiredForward);  
	double ufDot = Vector3D.Dot(shipOrientation.Up, desiredForward);  
	double ruDot = Vector3D.Dot(shipOrientation.Right, desiredUp);  
	double uuDot = Vector3D.Dot(shipOrientation.Up, desiredUp);  
	float yawRadians = (float) (Math.PI / 2.0 - Math.Acos(rfDot));  
	float pitchRadians = (float) (Math.PI / 2.0  -  Math.Acos(ufDot));  
	float rollRadians = (float) (Math.PI / 2.0 - Math.Acos(ruDot));  
	Boolean oriented = false;  
	  
	if (ffDot < 0.999) {  
		alignmentCounter = 0;  
		if (Math.Abs(rfDot) > Math.Abs(ufDot)){  
			setGyros(yawRadians,0.0f,0.0f,true,gyros);  
		} else {  
			setGyros(0.0f,pitchRadians,0.0f,true,gyros);  
		}  
	} else if (uuDot < 0.999) {  
		alignmentCounter = 0;  
		setGyros(0.0f,0.0f,rollRadians,true,gyros);  
	} else {  
		if (alignmentCounter == 0) { 
			setGyros(0.0f,0.0f,0.0f,false,gyros);  
		} 
		alignmentCounter++;  
		oriented = alignmentCounter > (useSecondDelay ? 5 : 60);  
	}  
	  
	return oriented;  
}  
  
//Sets gyro overrides for a list of oriented gyros  
void setGyros(float yaw, float pitch, float roll, Boolean gyroOverride, MyList<OrientedGyro> gyros){  
	for(int i = 0; i < gyros.Count; i++){  
		OrientedGyro gyro = gyros[i];  
		gyro.setRoll(roll);  
		gyro.setPitch(pitch);  
		gyro.setYaw(yaw);  
		gyro.setGyroOverride(gyroOverride);  
	}  
}  
  
//Returns a list of thrusters along a certain direction. Out variable houses the total force available in that direction 
List<IMyThrust> get_thrusters_in_direction(Vector3D desiredDirection, out float totalThrustInDirection){  
	totalThrustInDirection = 0.0f;  
	var thrusters = new List<IMyTerminalBlock>();    
	GridTerminalSystem.GetBlocksOfType<IMyThrust>(thrusters, (IMyTerminalBlock x) => Vector3D.Dot(desiredDirection, Vector3D.Normalize(x.WorldMatrix.GetOrientation().Forward)) < -0.9  
		&& ((IMyFunctionalBlock) x).Enabled  
		&& ((IMyThrust) x).MaxEffectiveThrust > 0);    
		var returnThrusters = new List<IMyThrust>();  
	for (int i=0;i<thrusters.Count; i++){  
		IMyThrust thruster = thrusters[i] as IMyThrust;  
		returnThrusters.Add(thruster);  
		totalThrustInDirection = totalThrustInDirection + thruster.MaxEffectiveThrust;  
	}  
	return returnThrusters;  
}  
 
//Gets the maximum acceleration to apply before the ship cannot stop in time 
double getAccelToMaxSpeed(double distanceToGo, double maxDeceleration, double speed){  
	return (Math.Sqrt(2.0 * maxDeceleration * distanceToGo) - speed) / (useSecondDelay ? 120.0 : 1.0);  
}  
 
//Adjusts thrust along a direction to get the ship a given distance 
void adjustThrust(List<IMyThrust> thrusters, List<IMyThrust> stopThrusters, double speed, float accelerationPower, float stoppingPower, double gravityForce, double shipMass, double distanceToGo){  
	double gravityAcceleration = gravityForce / shipMass;  
	double maxDeceleration = (stoppingPower - gravityForce) / shipMass;  
	double nextAccel = getAccelToMaxSpeed(distanceToGo, maxDeceleration, speed) ; 
	double nextForce = nextAccel * shipMass; 
	double forceOverTick = gravityForce / (useSecondDelay ? 1.0 : 60.0); 
	 
	if (nextAccel > 0.0) {  
		if (nextForce - forceOverTick > 0.0) { 
			float thrustPercentage = (float) (nextForce - forceOverTick) / accelerationPower ;  
			set_thrust_override(thrusters,thrustPercentage);  
		} else if (nextForce - forceOverTick < 0.0) { 
			float thrustPercentage = ( (float) Math.Abs(nextForce - forceOverTick)) / stoppingPower;  
			set_thrust_override(stopThrusters,thrustPercentage);  
		} 
	} else {  
		set_thrust_override(thrusters, 0.00f);  
		set_thrust_override(stopThrusters,0.00f);  
	}  
}  
  
//Sets thruster override for a list of thrusters 
void set_thrust_override(List<IMyThrust> thrusters, float overrideValue){  
	if (overrideValue > 1.0f) {  
		overrideValue = 1.0f;  
	}  
	for (int i=0; i< thrusters.Count; i++) {  
		IMyThrust thruster = thrusters[i];  
		thruster.SetValue("Override",overrideValue * thruster.MaxEffectiveThrust);  
	}  
}  
 
//Parses the config for a docking block 
public Boolean parseConfig(ref DockBlock dBlock, String [] configData){  
	Boolean defaultBlock = false;  
	for(int i=1; i < configData.Length; i++){  
		String [] configItem = configData[i].Split(new char[]{'='},2);  
		if ("DockName".Equals(configItem[0])){  
			dBlock.DockName = configItem[1].Trim();  
		} else if ("ShipSize".Equals(configItem[0])){  
			dBlock.ShipSize = (DockBlock.DockShipSize) Enum.Parse(typeof(DockBlock.DockShipSize),configItem[1].Trim(), true);  
		} else if ("DockId".Equals(configItem[0])){  
			dBlock.DockId = childshipName + "-" + configItem[1].Trim();  
		} else if ("DefaultDock".Equals(configItem[0]) && "true".ToUpper().Equals(configItem[1].ToUpper().Trim())){  
			defaultBlock = true;  
		} else if ("RingLeader".Equals(configItem[0])) {  
			dBlock.RingLeader = childshipName + "-" + configItem[1].Trim();  
		} else if ("RelatedDocks".Equals(configItem[0])) {  
			String []  relatedBlocks = configItem[1].Trim().Split('|');  
			for (int j=0; j<relatedBlocks.Length; j++){  
				dBlock.RelatedDocks.Add(childshipName + "-" + relatedBlocks[j].Trim());  
			}  
		} else if ("OnDock".Equals(configItem[0])){ 
			dBlock.OnDock = configItem[1].Trim(); 
		} else if ("OnAccept".Equals(configItem[0])){ 
			dBlock.OnAccept = configItem[1].Trim(); 
		} else if ("OnUndock".Equals(configItem[0])){ 
			dBlock.OnUndock = configItem[1].Trim(); 
		} else if ("OnDockParameters".Equals(configItem[0])){ 
			dBlock.OnDockParameters = configItem[1].Trim(); 
		} else if ("OnAcceptParameters".Equals(configItem[0])){ 
			dBlock.OnAcceptParameters = configItem[1].Trim(); 
		} else if ("OnUndockParameters".Equals(configItem[0])){ 
			dBlock.OnUndockParameters = configItem[1].Trim(); 
		} else if ("BackupDock".Equals(configItem[0])){ 
			dBlock.BackupDock = childshipName + "-" + configItem[1].Trim(); 
		} 
	}  
	return defaultBlock;  
}  
 
//Turns a list of terminal blocks and adds them to the dockblock list 
public void blockListToDockBlocks(List<IMyTerminalBlock> blocks, DockBlock.DockType type) { 
	for(int i=0;i < blocks.Count;i++){  
		IMyTerminalBlock block = blocks[i];  
		String [] configData = block.CustomData.Split('\n');  
		DockBlock dBlock = new DockBlock(type, block, remote);  
		  
		if(parseConfig(ref dBlock, configData)) {  
			defaultDBlock = dBlock;  
		}  
		  
		dBlockList.Add(dBlock);  
	}  
} 
 
//Gets the orientation relative to the current dock block 
public Matrix getAdjustedOrientation(){ 
	Matrix returnMatrix = Matrix.Zero; 
	returnMatrix.Forward = currentDock.Forward(remote);  
	returnMatrix.Backward = Vector3D.Negate(returnMatrix.Forward);  
	  
	returnMatrix.Right= currentDock.Right(remote);  
	returnMatrix.Left= Vector3D.Negate(returnMatrix.Right);  
	  
	returnMatrix.Up = currentDock.Up(remote);  
	returnMatrix.Down = Vector3D.Negate(returnMatrix.Up);  
	return returnMatrix; 
} 
 
//Convenience class for gyros so that I can use an orientation to make them all work the same  
public class OrientedGyro {  
	private enum Faces {Forward, Backward, Left, Right, Up, Down};  
	  
	private String [,] actualRotationArray = new String[,] {  
		{null,null,"Yaw|-","Yaw|+","Pitch|+","Pitch|-"},  
		{null,null,"Yaw|+","Yaw|-","Pitch|-","Pitch|+"},  
		{"Yaw|+","Yaw|-",null,null,"Roll|+","Roll|-"},  
		{"Yaw|-","Yaw|+",null,null,"Roll|-","Roll|+"},  
		{"Pitch|-","Pitch|+","Roll|-","Roll|+",null,null},  
		{"Pitch|+","Pitch|-","Roll|+","Roll|-",null,null}};  
	  
	//Stores the faces that are facing forward/up/right relative to the passed orientation in the constructor  
	Faces forward;  
	Faces up;  
	Faces right;  
	String pitch;  
	String roll;  
	String yaw;  
	double pitchModifier;  
	double rollModifier;  
	double yawModifier;  
	  
	IMyGyro gyro;  
	  
	public OrientedGyro(IMyTerminalBlock gyro, Matrix orientation){  
		this.gyro = gyro as IMyGyro;  
		Matrix gyroOrientation = gyro.WorldMatrix.GetOrientation();  
		Vector3D forwardFace = orientation.Forward;  
		Vector3D upFace = orientation.Up;  
		Vector3D rightFace = orientation.Right;  
		  
		this.forward = findMatchingFace(forwardFace, gyroOrientation);  
		this.up = findMatchingFace(upFace, gyroOrientation);  
		this.right = findMatchingFace(rightFace, gyroOrientation);  
		  
		String [] pitchData = actualRotationArray[(int) this.forward, (int) this.up].Split('|');  
		this.pitch = pitchData[0];  
		if (pitchData[1] == "-"){  
			this.pitchModifier = -1.0;  
		} else {  
			this.pitchModifier = 1.0;  
		}  
		  
		String [] rollData = actualRotationArray[(int) this.up, (int) this.right].Split('|');  
		this.roll = rollData[0];  
		if (rollData[1] == "-"){  
			this.rollModifier = -1.0;  
		} else {  
			this.rollModifier = 1.0;  
		}  
		  
		String [] yawData = actualRotationArray[(int) this.forward, (int) this.right].Split('|');  
		this.yaw = yawData[0];  
		if (yawData[1] == "-"){  
			this.yawModifier = -1.0;  
		} else {  
			this.yawModifier = 1.0;  
		}  
		  
	}  
	  
	public void setGyroOverride(Boolean enable){  
		if(!gyro.GyroOverride && enable){  
			gyro.ApplyAction("Override"); 
		} else if (gyro.GyroOverride && !enable){  
			gyro.ApplyAction("Override");  
		}  
	}  
	  
	public void setPitch(float pitchValue){  
		gyro.SetValue(this.pitch, (float) (pitchValue * this.pitchModifier));  
	}  
	  
	public void setYaw(float yawValue){  
		gyro.SetValue(this.yaw, (float) (yawValue * this.yawModifier));  
	}  
	public void setRoll(float rollValue){  
		gyro.SetValue(this.roll, (float) (rollValue * this.rollModifier));  
	}  
	  
	private Faces findMatchingFace(Vector3D faceToMatch, Matrix orientationToMatch) {  
		Vector3D matchForward = orientationToMatch.Forward;  
		Vector3D matchUp = orientationToMatch.Up;  
		Vector3D matchRight = orientationToMatch.Right;  
		  
		Vector3D normalizedMatch = faceToMatch;  
		faceToMatch.Normalize();  
		  
		Faces returnFace = Faces.Forward;  
		  
		if (Vector3D.Dot(faceToMatch, matchForward) > 0.9){  
			returnFace = Faces.Forward;  
		} else if (Vector3D.Dot(faceToMatch, matchForward) < -0.9) {  
			returnFace = Faces.Backward;  
		} else if (Vector3D.Dot(faceToMatch, matchUp) > 0.9){  
			returnFace = Faces.Up;  
		} else if (Vector3D.Dot(faceToMatch, matchUp) < -0.9){  
			returnFace = Faces.Down;  
		} else if (Vector3D.Dot(faceToMatch, matchRight) > 0.9){  
			returnFace = Faces.Right;  
		} else if (Vector3D.Dot(faceToMatch, matchRight) < -0.9){  
			returnFace = Faces.Left;  
		}   
		  
		return returnFace;  
	}  
}  
  
//Helper class for docking blocks  
public class DockBlock {  
	private enum Faces {Forward, Backward, Left, Right, Up, Down};  
	public enum DockType {MergeBlock, Connector, LandingGear};  
	public enum DockShipClass {LargeShip, SmallShip, Any};  
	public enum DockShipSize {Tiny, Small, Medium, Large, Massive, Any};  
	  
	//Forward face will always be the docking face and comes from the dockBlock  
	Faces forwardFace;  
	  
	//Up and right face come from the reference block (remote).  
	Faces rightFace;  
	Faces upFace;  
	List<String> relatedDocks = new List<String>();  
	String ringLeader = "";  
	String dockName = "*";  
	String dockId = "";  
	String onDock = ""; 
	String onAccept = ""; 
	String onUndock = ""; 
	String onDockParameters = ""; 
	String onAcceptParameters = ""; 
	String onUndockParameters = ""; 
	String backupDockId = ""; 
	  
	DockType dType;  
	DockShipClass dShipClass = DockShipClass.Any;  
	DockShipSize dShipSize = DockShipSize.Any;  
	IMyTerminalBlock dockBlock;  
	  
	public DockBlock(DockType type, IMyTerminalBlock dBlock, IMyTerminalBlock orientationBlock){  
		dType = type;  
		dockBlock = dBlock;  
		if ((int) dockBlock.CubeGrid.GridSizeEnum == 0) {  
			dShipClass = DockShipClass.LargeShip;  
		} else {  
			dShipClass = DockShipClass.SmallShip;  
		}  
		  
		if (dType == DockType.MergeBlock){  
			findMatchingFaces(orientationBlock, Faces.Right, dockBlock.WorldMatrix.GetOrientation().Right);  
		} else if (dType == DockType.Connector) {  
			findMatchingFaces(orientationBlock, Faces.Forward, dockBlock.WorldMatrix.GetOrientation().Forward);  
		} else if (dType == DockType.LandingGear) {  
			findMatchingFaces(orientationBlock, Faces.Down, dockBlock.WorldMatrix.GetOrientation().Down);  
		}  
	}  
	  
	public String getMessageData() {  
		return "Type=" + dType + ",DockName=" + dockName + ",ShipSize=" + dShipSize + ",ShipClass=" + dShipClass;  
	}  
	  
	public Boolean isLocked(){  
		Boolean locked = false;  
		if (dType == DockType.LandingGear) {  
			IMyLandingGear gear = (IMyLandingGear) dockBlock;  
			locked = gear.IsLocked;  
		} else if (dType == DockType.Connector) {  
			IMyShipConnector conn = (IMyShipConnector) dockBlock;  
			locked = conn.Status == MyShipConnectorStatus.Connected; 
		} else if (dType == DockType.MergeBlock) {  
			locked = IsMerged(dockBlock);  
		}  
		return locked;  
	}  
	  
	public Vector3D GetPosition(){  
		return dockBlock.GetPosition();  
	}  
	  
	public DockShipClass ShipClass {  
		get { return dShipClass; }  
	}  
	  
	public DockType Type {  
		get { return dType; }  
	}  
	  
	public String DockName {  
		get { return dockName; }  
		set { dockName = value; }  
	}  
	 
	public String BackupDock {  
		get { return backupDockId; }  
		set { backupDockId = value; }  
	}  
	  
	public String OnDock {  
		get { return onDock; }  
		set { onDock = value; }  
	}  
	 
	public String OnAccept { 
		get { return onAccept; } 
		set { onAccept = value; } 
	} 
	 
	public String OnUndock { 
		get { return onUndock; } 
		set { onUndock = value; } 
	} 
	 
	public String OnDockParameters { 
		get { return onDockParameters; } 
		set { onDockParameters = value; } 
	} 
	 
	public String OnAcceptParameters { 
		get { return onAcceptParameters; } 
		set { onAcceptParameters = value; } 
	} 
	 
	public String OnUndockParameters { 
		get { return onUndockParameters; } 
		set { onUndockParameters = value; } 
	} 
	 
	public String RingLeader {  
		get { return ringLeader; }  
		set { ringLeader = value; }  
	}  
	  
	public String DockId {  
		get { return dockId; }  
		set { dockId = value; }  
	}  
	  
	public DockShipSize ShipSize {  
		get { return dShipSize; }  
		set { dShipSize = value; }  
	}  
	  
	public List<String> RelatedDocks {  
		get { return relatedDocks; }  
	}  
	  
	public String DetailedInfo {  
		get { return dockBlock.DetailedInfo; }  
	}  
			  
	private void findMatchingFaces (IMyTerminalBlock orientationBlock, Faces dockFaceForward, Vector3D dockVectorForward) {  
		forwardFace = dockFaceForward;  
		Matrix orientationMatrix;  
		orientationMatrix = orientationBlock.WorldMatrix.GetOrientation();  
		  
		double upDot = Vector3D.Dot(dockVectorForward, orientationMatrix.Up);  
		double forwardDot = Vector3D.Dot(dockVectorForward, orientationMatrix.Forward);  
		double rightDot = Vector3D.Dot(dockVectorForward, orientationMatrix.Right);  
		  
		if (Math.Abs(upDot) < 0.1 && forwardDot > 0.9){  
			upFace = Faces.Up;  
			rightFace = Faces.Right;  
		} else if (Math.Abs(upDot) < 0.1 && forwardDot < -0.9){  
			upFace = Faces.Up;  
			rightFace = Faces.Left;  
		} else if (Math.Abs(upDot) < 0.1 && rightDot > 0.9){  
			upFace = Faces.Up;  
			rightFace = Faces.Backward;  
		} else if (Math.Abs(upDot) < 0.1 && rightDot < -0.9){  
			upFace = Faces.Up;  
			rightFace = Faces.Forward;  
		} else if (upDot > 0.9){  
			upFace = Faces.Forward;  
			rightFace = Faces.Left;  
		}  else {  
			upFace = Faces.Forward;  
			rightFace = Faces.Right;  
		}  
	}  
	  
	public Vector3D Forward(IMyTerminalBlock referenceBlock) {  
		Vector3D returnVector = getDirection(dockBlock.WorldMatrix.GetOrientation(), forwardFace);  
		returnVector.Normalize();  
		return returnVector;  
	}  
	  
	public Vector3D Right(IMyTerminalBlock referenceBlock) {  
		Vector3D returnVector =  getDirection(referenceBlock.WorldMatrix.GetOrientation(), rightFace);  
		returnVector.Normalize();  
		return returnVector;  
	}  
	  
	public Vector3D Up(IMyTerminalBlock referenceBlock) {  
		Vector3D returnVector =  getDirection(referenceBlock.WorldMatrix.GetOrientation(), upFace);  
		returnVector.Normalize();  
		return returnVector;  
	}  
	  
	public void turnOff(){   
		dockBlock.ApplyAction("OnOff_Off");  
	}  
	  
	public void turnOn(){  
		dockBlock.ApplyAction("OnOff_On");  
	}  
	  
	public Boolean CanLock() {  
		Boolean canLock = false;  
		if (dType == DockType.LandingGear) {  
			//Commented out for now. Cannot access LandingGearMode 
			//IMyLandingGear gear = (IMyLandingGear) dockBlock; 
			//canLock = gear.LockMode == LandingGearMode.ReadyToLock;  
			canLock = dockBlock.DetailedInfo.Contains("Ready To Lock");  
		} else if (dType == DockType.Connector) {  
			IMyShipConnector conn = (IMyShipConnector) dockBlock;  
			canLock = conn.Status == MyShipConnectorStatus.Connectable;  
		} else if (dType == DockType.MergeBlock) {  
			canLock = true;  
		}  
		return canLock;  
	}  
	  
	public void Lock(){  
		if (dType == DockType.LandingGear) {  
			IMyLandingGear gear = (IMyLandingGear) dockBlock;  
			gear.ApplyAction("Lock");  
		} else if (dType == DockType.Connector) {  
			IMyShipConnector conn = (IMyShipConnector) dockBlock;  
			if(conn.Status == MyShipConnectorStatus.Connectable) {  
				conn.ApplyAction("SwitchLock");  
			}  
		} else if (dType == DockType.MergeBlock) {  
			//Nothing to do. Just here so I don't wonder why I didn't do it.  
		}  
	}  
	  
	public void Unlock(){  
		if (dType == DockType.LandingGear) {  
			IMyLandingGear gear = (IMyLandingGear) dockBlock;  
			gear.ApplyAction("Unlock");  
			turnOff();  
		} else if (dType == DockType.Connector) {  
			IMyShipConnector conn = (IMyShipConnector) dockBlock;  
			if(conn.Status == MyShipConnectorStatus.Connected) {  
				conn.ApplyAction("SwitchLock");  
			}  
			turnOff();  
		} else if (dType == DockType.MergeBlock) {  
			turnOff();  
		}  
	}  
	  
	private Vector3D getDirection(Matrix orientation, Faces direction) {  
		Vector3D returnVector;  
		  
		if (direction == Faces.Forward) {  
			returnVector = orientation.Forward;  
		} else if (direction == Faces.Backward) {  
			returnVector = orientation.Backward;  
		} else if (direction == Faces.Left) {  
			returnVector = orientation.Left;  
		} else if (direction == Faces.Right) {  
			returnVector = orientation.Right;  
		} else if (direction == Faces.Up) {  
			returnVector = orientation.Up;  
		} else {  
			returnVector = orientation.Down;  
		}  
		  
		return returnVector;  
	}  
	  
	private bool IsMerged(IMyTerminalBlock mrg1)  
	{  
	  //Find direction that block merges to  
	  Matrix mat;  
	  mrg1.Orientation.GetMatrix(out mat);  
	  Vector3I right1=new Vector3I(mat.Right);  
	   
	  //Check if there is a block in front of merge face  
	  IMySlimBlock sb=mrg1.CubeGrid.GetCubeBlock(mrg1.Position+right1);  
	  if(sb==null) return false;  
	   
	  //Check if the other block is actually a merge block  
	  IMyShipMergeBlock mrg2=sb.FatBlock as IMyShipMergeBlock;  
	  if(mrg2==null) return false;  
	   
	  //Check that other block is correctly oriented  
	  mrg2.Orientation.GetMatrix(out mat);  
	  Vector3I right2=new Vector3I(mat.Right);  
	  return right2==-right1;  
	}  
}  
  
//Helper class because SE does not support Lists of custom objects 
public class MyList<T> {   
	private List<object> list = new List<object>();   
	public T this[int index] {   
		// this typecast must not fail, should be guaranteed by the Add method   
		get { return (T) list[index]; }   
		set { list[index] = value; }   
	}   
	  
	public void Add(T element) {   
		list.Add(element);   
	}  
	  
	public int Count {  
		get {return list.Count;}  
	}  
} 
 
public String getString(String value){ 
	String returnVal = null; 
	if (!"null".Equals(value)){ 
		returnVal = value; 
	} 
	return returnVal; 
} 
public List<String> getStringList(String value){ 
	String [] splitVals = value.Replace("[","").Replace("]","").Split('`'); 
	return splitVals.ToList(); 
} 
 
public void initialize(){ 
	String [] myCustomData = Me.CustomData.Split('\n');  
	  
	for (int i=0; i<myCustomData.Length; i++){  
		String [] configItem = myCustomData[i].Split('=');  
		if ("ChildshipName".Equals(configItem[0])) {  
			childshipName = configItem[1].Trim();  
		} else if ("UseSecondDelay".Equals(configItem[0])) { 
			//useSecondDelay = Boolean.Parse(configItem[1].Trim()); 
		} else if ("PassThroughBlockName".Equals(configItem[0])){ 
			passThroughBlockName = configItem[1].Trim(); 
		} 
	}  
  
	var remotes = new List<IMyTerminalBlock>();    
	GridTerminalSystem.GetBlocksOfType<IMyRemoteControl>(remotes, (IMyTerminalBlock x) => belongsWithThisBlock(x.CustomData,childshipName));     
	  
	if(remotes.Count < 1){  
		return;  
	}  
	  
	remote = remotes[0] as IMyRemoteControl;  
	  
	lastPosition = Me.GetPosition();  
	String [] remoteConfig = remote.CustomData.Split('\n');  
	  
	for (int i=0; i<remoteConfig.Length; i++){  
		String [] configItem = remoteConfig[i].Split('=');  
		if ("DefaultMothership".Equals(configItem[0])) {  
			defaultMothership = configItem[1].Trim();  
		}  
	}  
	 
	Echo("Remote Config Completed...");  
	  
	dBlockList = new MyList<DockBlock>();  
	  
	var mergeBlocks = new List<IMyTerminalBlock>();  
	GridTerminalSystem.GetBlocksOfType<IMyShipMergeBlock>(mergeBlocks, (IMyTerminalBlock x) => belongsWithThisBlock(x.CustomData,childshipName));  
	blockListToDockBlocks(mergeBlocks,DockBlock.DockType.MergeBlock); 
	  
	Echo("Merge Blocks Found: " + mergeBlocks.Count);  
	  
	var connectors = new List<IMyTerminalBlock>();  
	GridTerminalSystem.GetBlocksOfType<IMyShipConnector>(connectors, (IMyTerminalBlock x) => belongsWithThisBlock(x.CustomData,childshipName));  
	blockListToDockBlocks(connectors,DockBlock.DockType.Connector); 
	  
	Echo("Connectors Found: " + connectors.Count);  
	  
	var landingGears = new List<IMyTerminalBlock>();  
	GridTerminalSystem.GetBlocksOfType<IMyLandingGear>(landingGears, (IMyTerminalBlock x) => belongsWithThisBlock(x.CustomData,childshipName));  
	blockListToDockBlocks(landingGears,DockBlock.DockType.LandingGear); 
	  
	Echo("Landing Gear Found: " + landingGears.Count);  
	  
	if(currentDock == null){  
		currentDock = defaultDBlock;  
	}  
	  
	initialized = true;  
	Echo("Ready, Docks Found: " + dBlockList.Count);  
} 
 
//Returs true if the passed block's custom config is for this ship name 
public Boolean belongsWithThisBlock(String customData, String shipName){ 
	Boolean matches = false; 
	 
	if(customData.StartsWith("ChildshipConfig")){ 
		String [] splitData = customData.Split('\n'); 
		for(int i=0; i<splitData.Length && !matches; i++){ 
			matches = splitData[i].Trim().Equals("ChildshipName=" + shipName); 
		} 
	} 
	 
	return matches; 
} 
 
public void doBeforeReturn(){ 
	if (runningTasks < 0) { 
		Echo("Error in script - running tasks should not be negative"); 
		runningTasks = 0; 
	} 
	 
	 
	Echo("Tasks running: " + runningTasks); 
	 
	if (runningTasks == 0) { 
		Runtime.UpdateFrequency = 0; 
	} else { 
		Runtime.UpdateFrequency = UpdateFrequency.Update1; 
	} 
}