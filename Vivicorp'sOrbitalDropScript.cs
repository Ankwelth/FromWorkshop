Boolean navigating = false;

public Program(){
	if (Storage != null && Storage != ""){
		navigating = Boolean.Parse(Storage);
	}
}

public void Save(){
	Storage = navigating.ToString();
}

public void Main(string argument, UpdateType updateSource){
	var remotes = new List<IMyTerminalBlock>(); 
	GridTerminalSystem.GetBlocksOfType<IMyRemoteControl>(remotes);
	
	IMyRemoteControl remote = remotes[0] as IMyRemoteControl; 
		
	if (!navigating) {
		Vector3D rPos = remote.GetPosition();
		Vector3D directionOfGravity = remote.GetNaturalGravity(); 
		directionOfGravity.Normalize();
		Double seaLevel;
		remote.TryGetPlanetElevation(MyPlanetElevation.Sealevel, out seaLevel);
		Vector3D planet;
		remote.TryGetPlanetPosition(out planet);
		
		Vector3D difference = rPos - planet;
		Double radius = difference.Length() - seaLevel;
		Double targetLength = radius + seaLevel;
		difference.Normalize();
		
		Vector3D target = getVector(argument);
		target = target - planet;
		target.Normalize();
		
		Vector3D halfTarget = target + difference;
		halfTarget.Normalize();
		
		Vector3D quarterTarget = halfTarget + difference;
		quarterTarget.Normalize();
		
		Vector3D threeQuarterTarget = target + halfTarget;
		threeQuarterTarget.Normalize();
		
		/*
		float angle1 = MyMath.AngleBetween(difference, target) * (float) Math.PI;
		float angle2 = MyMath.AngleBetween(difference, halfTarget) * (float) Math.PI;
		float angle3 = MyMath.AngleBetween(difference, quarterTarget) * (float) Math.PI;
		
		Echo("Total: " + angle1);
		Echo("Half: " + angle2);
		Echo("Quarter: " + angle3);
		*/
		
		quarterTarget = quarterTarget * targetLength;
		quarterTarget = quarterTarget + planet;
		
		halfTarget = halfTarget * targetLength;
		halfTarget = halfTarget + planet;
		
		threeQuarterTarget = threeQuarterTarget * targetLength;
		threeQuarterTarget = threeQuarterTarget + planet;
		
		target = target * targetLength;
		target = target + planet;
		
		remote.ClearWaypoints();   
		remote.AddWaypoint(quarterTarget, "1/4 point");   
		remote.AddWaypoint(halfTarget, "1/2 point");   
		remote.AddWaypoint(threeQuarterTarget, "3/4 point");   
		remote.AddWaypoint(target, argument.Split(':')[1] + " Orbital Point");   
		remote.SetAutoPilotEnabled(true); 
		navigating = true;
		Runtime.UpdateFrequency = UpdateFrequency.Update100;
	} else if (remote.IsAutoPilotEnabled == false) {
		navigating = false;
		Runtime.UpdateFrequency = 0;
		String timerName = getTimerName();
		if(timerName != null) {
			IMyTimerBlock timerBlock = GridTerminalSystem.GetBlockWithName(timerName) as IMyTimerBlock;
			timerBlock.ApplyAction("Start"); 			
		}
	}
}

//Deserializes the vectors passed
private Vector3D getVector(String serializedVector){ 
	String [] values = serializedVector.Split(':'); 
	Double xVal = Double.Parse(values[2]); 
	Double yVal = Double.Parse(values[3]); 
	Double zVal = Double.Parse(values[4]); 
	return new Vector3D(xVal,yVal,zVal); 
} 

private String getTimerName(){
	String name = null;
	String [] myCustomData = Me.CustomData.Split('\n'); 
	 
	for (int i=0; i<myCustomData.Length; i++){ 
		String [] configItem = myCustomData[i].Split('='); 
		if ("TimerName".Equals(configItem[0])) { 
			name = configItem[1].Trim(); 
		}
	} 
	return name;
}