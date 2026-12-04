Boolean initialized = false; 
Boolean useSecondDelay = false; 
MyList<DockBlock> dBlockList; 
MyList<DockBlock> delayedDocks = new MyList<DockBlock>(); 
IMyTerminalBlock configBlock; 
String mothershipName; 
Queue<String> queuedRequests = new Queue<String>(); 
Queue<String> queuedTransmissions = new Queue<String>(); 
String passThroughBlockName = ""; 
int runningTasks = 0; 
IMyRadioAntenna antenna = null; 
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
		List<String> requestQueue = getStringList(parts[0]); 
		List<String> transmissionQueue = getStringList(parts[1]); 
		List<String> delayedDList = getStringList(parts[2]); 
		List<String> inProgressDList = getStringList(parts[3]); 
		 
		for (int i=0; i<requestQueue.Count;i++){ 
			queuedRequests.Enqueue(requestQueue[i]); 
		} 
		 
		for (int i=0; i<transmissionQueue.Count;i++){ 
			queuedTransmissions.Enqueue(transmissionQueue[i]); 
		} 
		 
		for (int i=0; i<dBlockList.Count; i++){ 
			String dockId = dBlockList[i].DockId; 
			if (inProgressDList.Contains(dockId)){ 
				dBlockList[i].DockInProgress = true; 
			} 
			 
			var matchedItem = delayedDList.FirstOrDefault(x => x.StartsWith(dockId)); 
			if (matchedItem != null){ 
				String match = (String) matchedItem; 
				dBlockList[i].CurrentDelayCounter = Int32.Parse(match.Split(':')[1]); 
				delayedDocks.Add(dBlockList[i]); 
			} 
		} 
		 
		 
		if (parts.Length > 4){ 
			runningTasks = Int32.Parse(parts[4]); 
		} 
 
	} 
} 
 
public void Save() { 
	Echo("Saving..."); 
	//Save to storage 
	Storage = version + ";["; 
	List<String> currentQueue = queuedRequests.ToList(); 
	for (int i=0; i<currentQueue.Count; i++) { 
		Storage = Storage + currentQueue[i]; 
		if (currentQueue.Count > i + 1) { 
			Storage = Storage + "`"; 
		} 
	} 
	 
	Storage = Storage + "];["; 
	currentQueue = queuedTransmissions.ToList(); 
	for (int i=0; i<currentQueue.Count; i++) { 
		Storage = Storage + currentQueue[i]; 
		if (currentQueue.Count > i + 1) { 
			Storage = Storage + "`"; 
		} 
	} 
	 
	Storage = Storage + "];["; 
	for (int i=0;i<delayedDocks.Count;i++) { 
		Storage = Storage + delayedDocks[i].DockId + ":" + delayedDocks[i].CurrentDelayCounter; 
		if(delayedDocks.Count - i > 1) { 
			Storage = Storage + "`"; 
		} 
	} 
	 
	Storage = Storage + "];["; 
	for (int i=0;i<dBlockList.Count;i++) { 
		if (dBlockList[i].DockInProgress){ 
			Storage = Storage + dBlockList[i].DockId + "`"; 
		} 
	} 
	 
	Storage = Storage.Substring(0,Storage.Length-1) + "]"; 
	Storage = Storage + ";" + runningTasks; 
} 
 
public void Main(string argument) {   
	Echo(argument); 
	String inUseArgument = argument; 
	//Clear this in case the antenna has been replaced or we accidentally cached one part of a docked ship. 
	antenna = null; 
	if ((inUseArgument == null || "".Equals(inUseArgument)) && queuedRequests.Count > 0){ 
		inUseArgument = queuedRequests.Dequeue(); 
	} 
	 
	if ((inUseArgument == null || "".Equals(inUseArgument)) && queuedTransmissions.Count > 0){ 
		String nextMessage = queuedTransmissions.Dequeue(); 
		FetchAntenna(); 
		if (!antenna.TransmitMessage(nextMessage)){ 
			queuedTransmissions.Enqueue(nextMessage); 
		}  
	} 
	 
	if (!initialized || "Reinitialize".Equals(inUseArgument)){ 
		Storage=""; 
		runningTasks=0; 
		initialize(); 
	} 
	 
	if (inUseArgument != null &&  
		!"".Equals(inUseArgument) &&  
		!"Reinitialize".Equals(inUseArgument) && 
		!inUseArgument.StartsWith("RequestChildren") && 
		!inUseArgument.StartsWith("CancelNotification") && 
		!inUseArgument.StartsWith("MothershipRequest") && 
		passThroughBlockName != null && 
		!"".Equals(passThroughBlockName)) 
	{ 
		IMyTerminalBlock passThroughBlock = GridTerminalSystem.GetBlockWithName(passThroughBlockName);  
		if (passThroughBlock != null) { 
			IMyProgrammableBlock pTProgBlock = (IMyProgrammableBlock) passThroughBlock;  
			pTProgBlock.TryRun(inUseArgument); 
		} 
	} 
 
	for (int i=0;i < dBlockList.Count;i++) { 
		Boolean isLocked = dBlockList[i].isLocked(); 
		if (dBlockList[i].DockInProgress && isLocked) { 
			dBlockList[i].DockInProgress = false; 
			dBlockList[i].CurrentlyDocked = true; 
			runEvent(dBlockList[i].OnDock,dBlockList[i].OnDockParameters,dBlockList[i].CurrentShipName,dBlockList[i].DockId,"OnDock"); 
			if (dBlockList[i].OnUndock == null || "".Equals(dBlockList[i].OnUndock)){ 
				//If this dock does not have to be constantly monitored for an undock event, remove from remaining tasks 
				runningTasks--; 
			} 
		} else if (dBlockList[i].CurrentlyDocked && !isLocked) { 
			dBlockList[i].CurrentlyDocked = false; 
			runEvent(dBlockList[i].OnUndock,dBlockList[i].OnUndockParameters,dBlockList[i].CurrentShipName,dBlockList[i].DockId,"OnUndock"); 
			dBlockList[i].CurrentShipName = ""; 
			if (dBlockList[i].OnUndock != null && !"".Equals(dBlockList[i].OnUndock)){ 
				//If this dock just ran an Undock event, remove it from remaining tasks 
				runningTasks--; 
			} 
		} 
	} 
 
	for (int i= delayedDocks.Count-1;i>=0;i--){ 
		delayedDocks[i].CurrentDelayCounter = delayedDocks[i].CurrentDelayCounter - 1; 
		if (delayedDocks[i].CurrentDelayCounter == 0) { 
			FetchAntenna(); 
			String message = "MothershipResponse,MothershipName=" + mothershipName + ",RequestorName=" + delayedDocks[i].CurrentShipName+",Status=SUCCESS," + delayedDocks[i].getMessageData(configBlock);	 
			if ((int) configBlock.CubeGrid.GridSizeEnum == 0) { 
				message = message + ",MothershipSize=" + DockBlock.DockShipClass.LargeShip; 
			} else { 
				message = message + ",MothershipSize=" + DockBlock.DockShipClass.SmallShip; 
			} 
			 
			if (!antenna.TransmitMessage(message)){ 
				queuedTransmissions.Enqueue(message); 
			}  
			 
			delayedDocks.RemoveAt(i); 
		} 
	} 
	 
	if(inUseArgument != null && inUseArgument.StartsWith("CancelNotification")) { 
		Boolean forMe = false; 
		String whichChild = ""; 
		String [] splitArgs = inUseArgument.Split(','); 
		for (int i=0; i<splitArgs.Length; i++){ 
			String [] thisArg = splitArgs[i].Split('='); 
			if("MothershipName".Equals(thisArg[0]) && mothershipName.Equals(thisArg[1])) {  
				forMe = true;  
			} else if ("ChildshipName".Equals(thisArg[0])) { 
				whichChild = thisArg[1]; 
			} 
		}	 
		 
		if(forMe) { 
			for (int i=0; i<dBlockList.Count; i++){ 
				if (whichChild.Equals(dBlockList[i].CurrentShipName) && dBlockList[i].DockInProgress) { 
					dBlockList[i].CurrentShipName = ""; 
					dBlockList[i].DockInProgress = false; 
					delayedDocks.Remove(dBlockList[i]); 
					//There was a child found that was docking, remove it from running tasks 
					runningTasks--; 
					doBeforeReturn(); 
					return; 
				} 
			} 
		} 
		 
	} else if(inUseArgument != null && inUseArgument.StartsWith("MothershipRequest")) { 
		FetchAntenna(); 
 
		String [] passedParameters = inUseArgument.Split(','); 
		if(!mothershipName.Equals(passedParameters[1].Split('=')[1])){ 
			doBeforeReturn(); 
			return; 
		} 
		String requestorName = passedParameters[2].Split('=')[1]; 
		DockBlock.DockShipClass shipClass = DockBlock.DockShipClass.Any; 
		DockBlock.DockShipSize shipSize = DockBlock.DockShipSize.Any; 
		DockBlock.DockType type = DockBlock.DockType.LandingGear; 
		String dockName = "*"; 
		 
		Echo("Received request from: " + requestorName); 
		 
		String message = "MothershipResponse,MothershipName=" + mothershipName + ",RequestorName=" + requestorName; 
		 
		for(int i=3; i < passedParameters.Length; i++) { 
			String [] requestItem = passedParameters[i].Split('='); 
			if ("ShipClass".Equals(requestItem[0])){ 
				shipClass = (DockBlock.DockShipClass) Enum.Parse(typeof(DockBlock.DockShipClass),requestItem[1], true); 
			} else if ("DockName".Equals(requestItem[0])){ 
				dockName = requestItem[1]; 
			} else if ("ShipSize".Equals(requestItem[0])){ 
				shipSize = (DockBlock.DockShipSize) Enum.Parse(typeof(DockBlock.DockShipSize),requestItem[1], true); 
			} else if ("Type".Equals(requestItem[0])){ 
				type = (DockBlock.DockType) Enum.Parse(typeof(DockBlock.DockType),requestItem[1], true); 
			}  
		} 
		 
		for (int i=0; i<dBlockList.Count; i++){ 
			if(dBlockList[i].matchesRequirements(type,shipClass,shipSize,dockName)){ 
				Echo("Found a match"); 
				if(dBlockList[i].OnAcceptDelay > 0){ 
					DockBlock thisDock = dBlockList[i]; 
					thisDock.CurrentDelayCounter = thisDock.OnAcceptDelay * (useSecondDelay ? 1 : 60); 
					message = "KeepAlive,MothershipName="+mothershipName+",ChildshipName="+requestorName+",Time="+thisDock.OnAcceptDelay; 
					if (antenna.TransmitMessage(message)){ 
						dBlockList[i].DockInProgress = true; 
						dBlockList[i].CurrentShipName = requestorName; 
						delayedDocks.Add(thisDock); 
						runEvent(dBlockList[i].OnAccept,dBlockList[i].OnAcceptParameters,requestorName,dBlockList[i].DockId,"OnAccept"); 
						runningTasks++; 
					} else { 
						queuedRequests.Enqueue(inUseArgument); 
					} 
				} else { 
					message = message + ",Status=SUCCESS," + dBlockList[i].getMessageData(configBlock);	 
					Echo("Success"); 
					if ((int) configBlock.CubeGrid.GridSizeEnum == 0) { 
						message = message + ",MothershipSize=" + DockBlock.DockShipClass.LargeShip; 
					} else { 
						message = message + ",MothershipSize=" + DockBlock.DockShipClass.SmallShip; 
					} 
					if (antenna.TransmitMessage(message)){ 
						dBlockList[i].DockInProgress = true; 
						dBlockList[i].CurrentShipName = requestorName; 
						runEvent(dBlockList[i].OnAccept,dBlockList[i].OnAcceptParameters,requestorName,dBlockList[i].DockId,"OnAccept"); 
						runningTasks++; 
					} else { 
						queuedRequests.Enqueue(inUseArgument); 
					} 
				} 
				doBeforeReturn(); 
				return; 
			} 
		} 
		 
		Echo("Rejecting"); 
		message = message + ",Status=REJECTED"; 
		if (!antenna.TransmitMessage(message)){ 
			queuedRequests.Enqueue(inUseArgument); 
		} 
		doBeforeReturn(); 
		return; 
	} else if (inUseArgument != null && inUseArgument.StartsWith("RequestChildren")) { 
		FetchAntenna(); 
		 
		String shipList = ""; 
				 
		String [] splitArgs = inUseArgument.Split(','); 
		for (int i=1; i<splitArgs.Length; i++){ 
			if (splitArgs[i].StartsWith("ShipsToCall")){ 
				shipList = "," + splitArgs[i]; 
			} 
		} 
		 
		String message = "GetChildren" + shipList + ",MothershipName=" + mothershipName; 
		antenna.TransmitMessage(message); 
		doBeforeReturn(); 
		return; 
	} 
	 
	doBeforeReturn(); 
}  
 
public void parseConfig(ref DockBlock dBlock, String [] configData){ 
	for(int i=1; i < configData.Length; i++){ 
		String [] configItem = configData[i].Split(new char[]{'='},2); 
		if ("ShipClass".Equals(configItem[0])){ 
			dBlock.ShipClass = (DockBlock.DockShipClass) Enum.Parse(typeof(DockBlock.DockShipClass),configItem[1].Trim(), true); 
		} else if ("DockName".Equals(configItem[0])){ 
			dBlock.DockName = configItem[1].Trim(); 
		} else if ("DockId".Equals(configItem[0])){ 
			dBlock.DockId = configItem[1].Trim(); 
		} else if ("ShipSize".Equals(configItem[0])){ 
			dBlock.ShipSize = (DockBlock.DockShipSize) Enum.Parse(typeof(DockBlock.DockShipSize),configItem[1].Trim(), true); 
		} else if ("ShipSizeMode".Equals(configItem[0])){ 
			dBlock.ShipSizeMode = (DockBlock.DockShipSizeMode) Enum.Parse(typeof(DockBlock.DockShipSizeMode),configItem[1].Trim(), true); 
		} else if ("DockDistance".Equals(configItem[0])){ 
			dBlock.DockDistance = Int32.Parse(configItem[1].Trim()); 
		} else if ("RightOffset".Equals(configItem[0])){ 
			dBlock.RightOffset = Int32.Parse(configItem[1].Trim()); 
		} else if ("LeftOffset".Equals(configItem[0])){ 
			dBlock.LeftOffset = Int32.Parse(configItem[1].Trim()); 
		} else if ("UpOffset".Equals(configItem[0])){ 
			dBlock.UpOffset = Int32.Parse(configItem[1].Trim()); 
		} else if ("DownOffset".Equals(configItem[0])){ 
			dBlock.DownOffset = Int32.Parse(configItem[1].Trim()); 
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
		} else if ("OnAcceptDelay".Equals(configItem[0])){ 
			dBlock.OnAcceptDelay = Int32.Parse(configItem[1].Trim()); 
		} 
	} 
} 
 
//Turns a list of terminal blocks and adds them to the dockblock list 
public void blockListToDockBlocks(List<IMyTerminalBlock> blocks, DockBlock.DockType type) { 
	for(int i=0;i < blocks.Count;i++){ 
		IMyTerminalBlock block = blocks[i]; 
		String [] configData = block.CustomData.Split('\n'); 
		DockBlock dBlock = new DockBlock(type, block, configBlock); 
		parseConfig(ref dBlock, configData); 
		dBlockList.Add(dBlock); 
	} 
} 
 
//Helper class for docking blocks 
public class DockBlock { 
	private enum Faces {Forward, Backward, Left, Right, Up, Down}; 
	public enum DockType {MergeBlock, Connector, LandingGear}; 
	public enum DockShipClass {LargeShip, SmallShip, Any}; 
	public enum DockShipSize {Tiny, Small, Medium, Large, Massive, Any}; 
	public enum DockShipSizeMode {Exact, OrSmaller, OrLarger}; 
	 
	//Forward face will always be the docking face and comes from the dockBlock 
	Faces forwardFace; 
	 
	//Up and right face come from the reference block (remote). 
	Faces rightFace; 
	Faces upFace; 
	 
	String dockName = "*"; 
	String dockId = "*"; 
	String currentShipName = ""; 
	String onDock = ""; 
	String onAccept = ""; 
	String onUndock = ""; 
	String onDockParameters = ""; 
	String onAcceptParameters = ""; 
	String onUndockParameters = ""; 
	DockType dType; 
	DockShipClass dShipClass = DockShipClass.Any; 
	DockShipSize dShipSize = DockShipSize.Any; 
	DockShipSizeMode dShipSizeMode = DockShipSizeMode.Exact; 
	IMyTerminalBlock dockBlock; 
	Boolean dockInProgress = false; 
	Boolean currentlyDocked = false; 
	int onAcceptDelay = 0; 
	int currentDelayCounter = 0; 
	int dockDistance = 50; 
	int rightOffset = 0; 
	int upOffset = 0; 
	 
	public DockBlock(DockType type, IMyTerminalBlock dBlock, IMyTerminalBlock orientationBlock){ 
		dType = type; 
		dockBlock = dBlock; 
		if (dType == DockType.MergeBlock){ 
			if ((int) dockBlock.CubeGrid.GridSizeEnum == 0) { 
				dShipClass = DockShipClass.LargeShip; 
			} else { 
				dShipClass = DockShipClass.SmallShip; 
			} 
			findMatchingFaces(orientationBlock, Faces.Right, dockBlock.WorldMatrix.GetOrientation().Right); 
		} else if (dType == DockType.Connector) { 
			findMatchingFaces(orientationBlock, Faces.Forward, dockBlock.WorldMatrix.GetOrientation().Forward); 
		} else if (dType == DockType.LandingGear) { 
			findMatchingFaces(orientationBlock, Faces.Forward, dockBlock.WorldMatrix.GetOrientation().Forward); 
		} 
	} 
	 
	public String getMessageData(IMyTerminalBlock orientationBlock) { 
		Matrix dockMatrix; 
		Matrix orientationMatrix; 
		dockMatrix = dockBlock.WorldMatrix.GetOrientation(); 
		orientationMatrix = orientationBlock.WorldMatrix.GetOrientation(); 
		 
		Vector3D pos = dockBlock.GetPosition(); 
		Vector3D forwardPos = getDirection(dockMatrix, forwardFace); 
		Vector3D rightPos = getDirection(orientationMatrix, rightFace); 
		Vector3D upPos = getDirection(orientationMatrix, upFace); 
		 
		return "Position="+pos+",ForwardPosition="+forwardPos+",RightPosition="+rightPos+",UpPosition="+upPos+",DockDistance="+dockDistance+",UpOffset="+upOffset+",RightOffset="+rightOffset; 
	} 
	 
	public Boolean isLocked(){ 
		Boolean locked = false; 
		if (dType == DockType.LandingGear) { 
			IMySensorBlock gear = (IMySensorBlock) dockBlock; 
			locked = gear.IsActive; 
		} else if (dType == DockType.Connector) { 
			IMyShipConnector conn = (IMyShipConnector) dockBlock; 
			locked = conn.Status == MyShipConnectorStatus.Connected; 
		} else if (dType == DockType.MergeBlock) { 
			locked = IsMerged(dockBlock); 
		} 
		return locked; 
	} 
	 
	public Boolean matchesRequirements(DockType type, DockShipClass shipClass, DockShipSize shipSize, String dockName) { 
		Boolean isMatch = dType == type && !dockInProgress && !isLocked(); 
				 
		if (!"*".Equals(dockName) || !"*".Equals(this.dockName)){ 
			isMatch = isMatch && dockName.Equals(this.dockName); 
		} 
		 
		if (dShipClass != DockShipClass.Any){ 
			isMatch = isMatch && dShipClass == shipClass; 
		} 
		 
		if (dShipSize != DockShipSize.Any) { 
			if (dShipSizeMode == DockShipSizeMode.Exact) { 
				isMatch = isMatch && dShipSize == shipSize; 
			} else if (dShipSizeMode == DockShipSizeMode.OrSmaller) { 
				isMatch = isMatch && (int) dShipSize >= (int) shipSize; 
			} else { 
				isMatch = isMatch && (int) dShipSize <= (int) shipSize  && shipSize != DockShipSize.Any; 
			} 
		} 
		 
		return isMatch; 
	} 
	 
	public DockShipClass ShipClass { 
		get { return dShipClass; } 
		set { if(dType != DockType.MergeBlock) { dShipClass = value; } } 
	} 
	 
	public String DockName { 
		get { return dockName; } 
		set { dockName = value; } 
	} 
	 
	public String DockId { 
		get { return dockId; } 
		set { dockId = value; } 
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
	 
	public String CurrentShipName { 
		get { return currentShipName; } 
		set { currentShipName = value; } 
	} 
	 
	public DockShipSize ShipSize { 
		get { return dShipSize; } 
		set { dShipSize = value; } 
	} 
	 
	public DockShipSizeMode ShipSizeMode { 
		get { return dShipSizeMode; } 
		set { dShipSizeMode = value; } 
	} 
	 
	public int DockDistance { 
		get { return dockDistance; } 
		set { dockDistance = value < 10 ? 10 : value; } 
	} 
	 
	public int UpOffset { 
		get { return upOffset; } 
		set { upOffset = value; } 
	} 
	 
	public int DownOffset { 
		get { return -1 * upOffset; } 
		set { upOffset = -1 * value; } 
	} 
	 
	public int RightOffset { 
		get { return rightOffset; } 
		set { rightOffset = value; } 
	} 
	 
	public int LeftOffset { 
		get { return -1 * rightOffset; } 
		set { rightOffset = -1 * value; } 
	} 
	 
	public int OnAcceptDelay { 
		get { return onAcceptDelay; } 
		set { onAcceptDelay = value; } 
	} 
	 
	public int CurrentDelayCounter { 
		get { return currentDelayCounter; } 
		set { currentDelayCounter = value; } 
	} 
	 
	public Boolean DockInProgress { 
		get { return dockInProgress; } 
		set { dockInProgress = value; } 
	} 
	 
	public Boolean CurrentlyDocked { 
		get { return currentlyDocked; } 
		set { currentlyDocked = value; } 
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
	 
	private bool IsMerged(IMyTerminalBlock mrg1) { 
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
	 
	public void RemoveAt(int index) { 
		list.RemoveAt(index); 
	} 
	 
	public void Remove(object obj){ 
		list.Remove(obj); 
	}	 
	 
	public int Count { 
		get {return list.Count;} 
	} 
} 
 
public Boolean belongsWithThisBlock(String customData, String shipName){ 
	Boolean matches = false; 
	 
	if(customData.StartsWith("MothershipConfig")){ 
		String [] splitData = customData.Split('\n'); 
		for(int i=0; i<splitData.Length && !matches; i++){ 
			matches = splitData[i].Trim().Equals("MothershipName=" + shipName); 
		} 
	} 
	 
	return matches; 
} 
 
private Boolean runEvent(String progBlockName, String argument, String childshipName, String thisDock, String action){ 
	Boolean ran = false; 
	if (progBlockName == null || "".Equals(progBlockName)){ 
		return ran; 
	} 
	IMyTerminalBlock onDockBlock = GridTerminalSystem.GetBlockWithName(progBlockName);  
	if (onDockBlock != null) { 
		IMyProgrammableBlock progBlock = (IMyProgrammableBlock) onDockBlock;  
		String fixedArg = argument.Replace("%ChildshipName%",childshipName).Replace("%ThisDock%",thisDock).Replace("%Action%",action);  
		ran = progBlock.TryRun(fixedArg); 
	} 
	return ran; 
} 
 
public void initialize(){ 
	String [] myCustomData = Me.CustomData.Split('\n'); 
		 
	for (int i=0; i<myCustomData.Length; i++){ 
		String [] configItem = myCustomData[i].Split('='); 
		if ("MothershipName".Equals(configItem[0])) { 
			mothershipName = configItem[1].Trim(); 
		} else if ("UseSecondDelay".Equals(configItem[0])) { 
			//useSecondDelay = Boolean.Parse(configItem[1].Trim()); 
		} else if ("PassThroughBlockName".Equals(configItem[0])){ 
			passThroughBlockName = configItem[1].Trim(); 
		} 
	} 
	 
	Echo("Loading config..."); 
	 
	var remotes = new List<IMyTerminalBlock>();   
	GridTerminalSystem.GetBlocksOfType<IMyRemoteControl>(remotes, (IMyTerminalBlock x) => belongsWithThisBlock(x.CustomData,mothershipName));    
	 
	if(remotes.Count < 1){ 
		return; 
	} 
	 
	configBlock = remotes[0]; 
	 
	dBlockList = new MyList<DockBlock>(); 
	delayedDocks = new MyList<DockBlock>(); 
	 
	var mergeBlocks = new List<IMyTerminalBlock>(); 
	GridTerminalSystem.GetBlocksOfType<IMyShipMergeBlock>(mergeBlocks, (IMyTerminalBlock x) => belongsWithThisBlock(x.CustomData,mothershipName)); 
	blockListToDockBlocks(mergeBlocks,DockBlock.DockType.MergeBlock); 
	 
	var connectors = new List<IMyTerminalBlock>(); 
	GridTerminalSystem.GetBlocksOfType<IMyShipConnector>(connectors, (IMyTerminalBlock x) => belongsWithThisBlock(x.CustomData,mothershipName)); 
	blockListToDockBlocks(connectors,DockBlock.DockType.Connector);	 
	 
	var landingGears = new List<IMyTerminalBlock>(); 
	GridTerminalSystem.GetBlocksOfType<IMySensorBlock>(landingGears, (IMyTerminalBlock x) => belongsWithThisBlock(x.CustomData,mothershipName)); 
	blockListToDockBlocks(landingGears,DockBlock.DockType.LandingGear);	 
	 
	initialized = true; 
	Echo("Ready, Docks Found: " + dBlockList.Count); 
} 
 
public List<String> getStringList(String value){ 
	String [] splitVals = value.Replace("[","").Replace("]","").Split('`'); 
	return splitVals.ToList(); 
} 
 
public String getString(String value){ 
	String returnVal = null; 
	if (!"null".Equals(value)){ 
		returnVal = value; 
	} 
	return returnVal; 
} 
 
public void FetchAntenna(){ 
	if(antenna==null){ 
		var antennas = new List<IMyTerminalBlock>(); 
		GridTerminalSystem.GetBlocksOfType<IMyRadioAntenna>(antennas); 
		antenna = antennas[0] as IMyRadioAntenna; 
	} 
} 
 
public void doBeforeReturn(){ 
	if (runningTasks < 0) { 
		Echo("Error in script - running tasks should not be negative"); 
		runningTasks = 0; 
	} 
	 
	 
	Echo("Tasks running: " + runningTasks); 
	 
	if (runningTasks == 0 &&  
		delayedDocks.Count == 0 &&   
		queuedTransmissions.Count == 0 && 
		queuedRequests.Count == 0) { 
		Runtime.UpdateFrequency = 0;  
	} else { 
		Runtime.UpdateFrequency = UpdateFrequency.Update1; 
	} 
}