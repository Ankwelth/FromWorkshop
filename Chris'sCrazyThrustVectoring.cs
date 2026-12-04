public Program(){ 
	 Runtime.UpdateFrequency = UpdateFrequency.Update1;
} 

public void Main(string argument, UpdateType updateSource){ 
	// CONTROL VARIABLES

		//TODO: Replace fine/raw with gradual scale variable
		const float MAX_FINE_ADJUST=5f; //The fastest a rotor can turn while at low speed
		const float MAX_RAW_ADJUST=15f; //The fastest a rotor can turn while at higher speed
		const int FINE_ADJUST_RANGE=10; //All speeds will be summed, and if less than this, rotors will react slowly
	
		const int MAX_CONTROL_ADJUST=90; //Most a rotor can turn, should be kept higher than 0 and less or = to 90
		const float VERTICAL_POWER_UP=3f; //Multiplier applied to thrust when holding space. Above 1 at least
		const float VERTICAL_POWER_DOWN=.1f; //Multiplier applied to thrust when holding c. Below 1 at least
		const string COCKPIT_NAME="Cockpit"; //Cockpit to read controls from, can be on any grid
		const string THRUSTER_GROUP_NAME="VThrusters"; //Name for thrusters to use, if you want to specify
		const string GYROSCOPE_DAMPENER_NAME="GyroDampen"; //Name for a gyroscope GROUP that will help you stay level, if you want it
		const float MAX_GYRO_STRENGTH=4f; //2 seems good for a smaller ship with 1 gyro, you should change this depending on how the size of your ship and
										   // how many gyros you have in your group, as well as how strong you want it.
		const float DAMPENER_MULTIPLIER=2f; //How much the dampeners react 
		const string DISPLAY_GROUP_NAME="Display";// Not functional yet, only used for debugging.
		const bool FANCY_MODE=false; //Keep this set as FALSE
		const bool POD_RACER=false; //Thruster pitch will be framed to your controller
	//
	
	
	//Get cockpit and some associated vectors 
	IMyShipController cockpit;
	try{
		cockpit = GridTerminalSystem.GetBlockWithName(COCKPIT_NAME) as IMyShipController;  
	}catch(Exception e){
		//Else, use first cockpit it can find
		List<IMyShipController> cockpitList = new List<IMyShipController>();
		GridTerminalSystem.GetBlocksOfType<IMyShipController>(cockpitList); 
		cockpit=cockpitList[0];
	}
	
	Vector3D cockpitControlVector = cockpit.MoveIndicator; 
	Vector3D linearVelocity = Vector3D.Normalize(cockpit.GetShipVelocities().LinearVelocity); 
	 
	//Setup thrust lists
	List<IMyThrust> thrusterList = new List<IMyThrust>(); 
	
	//TODO: Implement specific pitch/roll lists
	//List<IMyThrust> thrusterRollList = new List<IMyThrust>(); 
	//List<IMyThrust> thrusterPitchList = new List<IMyThrust>(); 
	
	//Try to get a specific thruster group to use
	try{
		/*
		try {
			//TODO: Implement finding specific pitch/roll groups
		}
		*/
		GridTerminalSystem.GetBlockGroupWithName(THRUSTER_GROUP_NAME).GetBlocksOfType<IMyThrust>(thrusterList); 
	}catch (Exception e){
		//Else use all thrusters
		GridTerminalSystem.GetBlocksOfType<IMyThrust>(thrusterList); 
	}
	

	List<IMyTextPanel> displayList = new List<IMyTextPanel>();
	try{
		GridTerminalSystem.GetBlockGroupWithName(DISPLAY_GROUP_NAME).GetBlocksOfType<IMyTextPanel>(displayList); 
	}catch(Exception e){
			//null
	}
	List<IMyGyro> gyroList = new List<IMyGyro>();
	try{
		GridTerminalSystem.GetBlockGroupWithName(GYROSCOPE_DAMPENER_NAME).GetBlocksOfType<IMyGyro>(gyroList); 
	}catch(Exception e){
			//null
	}
	
	
	//Get and sort rotors 
	List<IMyMotorStator> rotorList = new List<IMyMotorStator>(); 
	List<IMyMotorStator> rotorList2 = new List<IMyMotorStator>(); 
    GridTerminalSystem.GetBlocksOfType<IMyMotorStator>(rotorList2); 
	foreach (IMyMotorStator rotor in rotorList2) 
    {
		if (rotor.CustomName=="RotorRoll"){
			rotorList.Add((IMyMotorStator)rotor);
		}else{
			if (rotor.CustomName=="RotorPitch"){
			rotorList.Add((IMyMotorStator)rotor);
			}else{
				if (rotor.CustomName=="RotorPitchInv"){
				rotorList.Add((IMyMotorStator)rotor);
				}else{
					if (rotor.CustomName=="RotorRollInv"){
					rotorList.Add((IMyMotorStator)rotor);
					}
				}
			}
		} 
	}
	
	
	
	
	
	//Find max thrust available 
	double thrustAvailableNewtons=1; //Initialize at 1, 0 will cause NaN problems later on if no thrusters available
	double desiredThrustNewtons;
    foreach (IMyThrust thruster in thrusterList) 
    {thrustAvailableNewtons+=thruster.MaxThrust;} 

	//Get total Mass 
	var Masses = cockpit.CalculateShipMass();  
	double MassN= quickMath.kgtoN(Masses.TotalMass); 
	 
	//Get gravity stuff 
	Vector3D gravity = -Vector3D.Normalize(cockpit.GetNaturalGravity()); 
	double gravityStrength = cockpit.GetNaturalGravity().Length()/9.81; 
	double idealHoverPower= MassN*gravityStrength; //Hover force opposite to gravity
	double thrustRatio=idealHoverPower/thrustAvailableNewtons;

	//Figure out how much we are able to turn rotors
	double controlAdjustment=(double)MAX_CONTROL_ADJUST-(gravityStrength*(thrustRatio*MAX_CONTROL_ADJUST)); 
	//EXAMPLE: Twice as much thrust available as hover requires: thrustRatio will be .5
	//In 1.0 gravity 90-(1*(90*.5)) will be 45. This means the rotors can turn a maximum of 45 degrees
	//while at full thrust and keep their altitude steady
	
	
	//thrustRatio > 1 indicates insufficient thrust to lift
	
	//TODO: Implement seperate pitch/roll adjustments if thruster groups exist
	//double pitchAdjustment;
	//double rollAdjustment;
	
	//Assume we are aligned with gravity and wanting to hover
	desiredThrustNewtons=idealHoverPower; 

	//TODO: Figure out gravity situation 
	bool inGravity=true; 
	if (gravityStrength==0){ 
		inGravity=false; 
	} 
	
	
	//Calculate some planet-specific vectors into usable numbers, basically magic.
	//In space these numbers will not work, I mean I think.
	double worldSpeedForward = quickMath.NotNan(Vector3D.Dot(linearVelocity, Vector3D.Cross(gravity, cockpit.WorldMatrix.Right)) * cockpit.GetShipSpeed()); 
	double worldSpeedRight = quickMath.NotNan(Vector3D.Dot(linearVelocity, Vector3D.Cross(gravity, cockpit.WorldMatrix.Forward)) * cockpit.GetShipSpeed()); 
	double worldSpeedUp = quickMath.NotNan(Vector3D.Dot(linearVelocity, gravity) * cockpit.GetShipSpeed()); 
	double pitch = quickMath.NotNan(Math.Acos(Vector3D.Dot(cockpit.WorldMatrix.Forward, gravity)) * quickMath.radToDeg); 
	double roll = quickMath.NotNan(Math.Acos(Vector3D.Dot(cockpit.WorldMatrix.Right, gravity)) * quickMath.radToDeg); 
	/*var angVel = cockpit.GetShipVelocities().AngularVelocity;
	var angVelAroundWorld_X_Axis = angVel.X;
	var angVelAroundWorld_Y_Axis = angVel.Y; // YAW
	var angVelAroundWorld_Z_Axis = angVel.Z;
	*/
	//Calculate some gyro information
	float yawAdjustment=(float)((90-roll))/10f*.5f;
	yawAdjustment=Math.Min(yawAdjustment,MAX_GYRO_STRENGTH);
	yawAdjustment=Math.Max(yawAdjustment,-MAX_GYRO_STRENGTH);
	float pitchAdjustment=(float)((90-pitch)/10f)*.5f;
	pitchAdjustment=Math.Min(pitchAdjustment,MAX_GYRO_STRENGTH);
	pitchAdjustment=Math.Max(pitchAdjustment,-MAX_GYRO_STRENGTH);	
	
	//DEBUG

	



	double angleThrustOffset=0; // Used later, but determines the thrust extra needed to compensate for angle
	//TODO: specific anglethrustoffsets for pitch/roll
	
	bool userVertical=false; 
	bool userRoll=false; 
	bool userPitch=false; 

	//READ A/D 
	if (cockpitControlVector.X==-1){ 
		userRoll=true; 
	} 
	if (cockpitControlVector.X==1){ 
		userRoll=true; 
	} 
	//READ W/S 
	if (cockpitControlVector.Z==-1){ 
		userPitch=true; 
	} 
	if (cockpitControlVector.Z==1){ 
		userPitch=true; 
	} 
	//READ UP/DOWN 
	if (cockpitControlVector.Y==1){ 
		desiredThrustNewtons=(double)desiredThrustNewtons*VERTICAL_POWER_UP; 
		userVertical=true; 
	} 
	if (cockpitControlVector.Y==-1){ 
		desiredThrustNewtons=(double)desiredThrustNewtons*VERTICAL_POWER_DOWN; 
		userVertical=true; 
	} 
	
		//Apply gyro correction
	if (//(!userPitch)&&(!userRoll)&&(!userVertical)
		//&&((Math.Abs(worldSpeedForward)+Math.Abs(worldSpeedRight)+Math.Abs(worldSpeedUp))<FINE_ADJUST_RANGE) // IN FINE CONTROL ONLY
		true){
		foreach (IMyGyro g in gyroList){
			g.SetValueFloat("Pitch",yawAdjustment);
			g.SetValueFloat("Roll",pitchAdjustment);
			if (yawAdjustment == 0&&pitchAdjustment==0)
			{
				if (g.GyroOverride)
				{
					g.GetActionWithName("Override").Apply(g);
				}
			}
			else
			{
				if (!g.GyroOverride)
				{
					g.GetActionWithName("Override").Apply(g);
				}
			}
		}
	}else{
		foreach (IMyGyro g in gyroList){
				if (g.GyroOverride)
				{
					g.GetActionWithName("Override").Apply(g);
				}
		}
	}
	
	
	
	
	
	//Now things heat up
	foreach (IMyMotorStator rotor in rotorList){
		
		// Figure out which axis we are working with
		int CI=0;
		bool r=false;
		bool p=false;
		 
		if (rotor.CustomName=="RotorRoll"){
			CI=1;
			r=true;
		}else{
			if (rotor.CustomName=="RotorPitch"){
			CI=1;
			p=true;
			}else{
				if (rotor.CustomName=="RotorRollInv"){
				CI=-1;
				r=true;
				}else{
					if (rotor.CustomName=="RotorPitchInv"){
					CI=-1;
					p=true;
					}
				}
			}
		}
		
		//Angle we want out rotor to be at, remember we want it to be pointing straight against the gravity to hover
		double desiredAngle=0;
		if (r){
			desiredAngle=roll; 
		}else if (p){
			desiredAngle=pitch; 
		}
		
		double dummyAngle=0;
		if (inGravity){ 
		desiredAngle-=90; 
		if(p&&POD_RACER){
			desiredAngle+=(90-pitch);
		}
		dummyAngle=desiredAngle; //We keep this for later comparison 
		} 
			 
		//Get current angle
		double currentAngle=rotor.Angle*quickMath.radToDeg; 
		//If RotorInv, inverse the angle
		if (CI==-1){
			if (currentAngle<0){
				currentAngle+=360;
			}
			currentAngle=360-currentAngle;
		}

		//Adjust desired angle for user input, remember we can turn as much
		//away from a perfect hover as controlAdjustment will allow us
		
		
		//Adjust for A/D
		if (r){
			if (cockpitControlVector.X==-1){ 
				desiredAngle+=controlAdjustment; 
			} 
			if (cockpitControlVector.X==1){ 
				desiredAngle-=controlAdjustment; 
			} 
		}
		//Adjust for W/S 
		if (p){
			if (cockpitControlVector.Z==-1){ 
				desiredAngle-=controlAdjustment; 
			} 
			if (cockpitControlVector.Z==1){ 
				desiredAngle+=controlAdjustment; 
			} 
		}
	
		//Intertial Dampening
		double angleAdjust;
		//These methods do the same thing, one for roll one for pitch, only if the user isn't overriding
		if (!userRoll&&r){ 
			angleAdjust=Math.Min(DAMPENER_MULTIPLIER*(1.05-thrustRatio)*(worldSpeedRight*(1-(-worldSpeedUp/100))),controlAdjustment); 
			//Let me break this monstrosity down a bit
			// Math.min (something,controlAdjustment), it can't dampen higher than control adjustment
			// (1.05-thrustRatio) will let the dampening lose a little altitude if it means staying in control
			// (1-(worldSpeedUp/100))  50 speed down will give .5, up 1.5. 100 will give 0 giving priority to stop falling
			// Multiplied by worldSpeedRight (-20) will give -10 to -30. (20) 10 to 30 in this example (50 speed up/down)
			// 1.5 to buff it out
			
			if (Math.Abs(angleAdjust)<90){ 
				desiredAngle-=angleAdjust; 
			}else{ 
				desiredAngle-=angleAdjust*.8; 
			} 
		} 
		if (!userPitch&&p){ 
			angleAdjust =Math.Min(DAMPENER_MULTIPLIER*(1.1-thrustRatio)*(worldSpeedForward*(1-(worldSpeedUp/100))),controlAdjustment); 
			if (Math.Abs(angleAdjust)<90){ 
				desiredAngle+=angleAdjust; 
			}else{ 
				desiredAngle+=angleAdjust*.8; 
			} 
		}  
		
	
		//Find largest angle offset for scaling thrust, this would be 2 ifs for pitch/roll if thats implemented
		if (Math.Abs(desiredAngle-dummyAngle)>angleThrustOffset){ 
			angleThrustOffset=Math.Abs(desiredAngle-dummyAngle); 
		} 

		//Fix a mistake
		if (p){
		desiredAngle*=-1; //I think I calculated pitch backwards
		}
		
		//Do some math to make comparisons easier in a 0-360 context
		if (desiredAngle<-360){ 
			desiredAngle+=360; 
		}else if (desiredAngle>360){ 
			desiredAngle-=360; 
		} 
		 
		if (currentAngle>180&&desiredAngle<0){ 
			desiredAngle+=360; 
		} 
		if (currentAngle<-180&&desiredAngle>0){ 
			desiredAngle-=360; 
		} 
		
	
		//Calculate desired rotor speeds 
		float distanceAngle = (float)(Math.Sqrt(Math.Pow((desiredAngle-currentAngle),2)))/2; 
		//Find a number based on distance from current to desired angle
		//TODO: apply a better algorithm
		
		if (p&&(CI==-1)){
			foreach (IMyTextPanel display in displayList){ 
				display.WritePublicText("D "+desiredAngle+"\nC: "+currentAngle+"\nDIS "+distanceAngle); 
				display.ShowPublicTextOnScreen(); 
			}	
			
		}
		
		
		
		if (distanceAngle>180){
			distanceAngle=Math.Abs(distanceAngle-360);
		}
		
		float speed=distanceAngle*CI; //flip it if its inverse
		
		//Keep it in bounds of the adjust constants
		if (speed>MAX_RAW_ADJUST){ 
			speed=MAX_RAW_ADJUST; 
		} else if (Math.Abs(speed)>MAX_RAW_ADJUST){
			speed=-MAX_RAW_ADJUST; 
		}

		//&&(!userPitch)&&(!userRoll)&&(!userVertical)
		
		//Fine adjust margin
		if ((Math.Abs(worldSpeedForward)+Math.Abs(worldSpeedRight)+Math.Abs(worldSpeedUp))<FINE_ADJUST_RANGE){ 
			if (speed>MAX_FINE_ADJUST){ 
			speed=MAX_FINE_ADJUST; 
			}else if (Math.Abs(speed)>MAX_FINE_ADJUST){
				speed=-MAX_FINE_ADJUST;
			}
		} 
		
		//Ew, look at this thing. Anyways it applies the speed to the rotor
		//based on its position relative to the desired position
		if (currentAngle>180||currentAngle<-180){ 
			if (currentAngle>180){ 
				if (currentAngle-desiredAngle<180){ 
					if (currentAngle-desiredAngle>0){ 
						applyStuff(rotor,-speed);
					}else{ 
						applyStuff(rotor,speed);
					} 
				}else{ 
					applyStuff(rotor,speed);
				} 
			}else{ 
				if (currentAngle-desiredAngle>-180){ 
					applyStuff(rotor,speed);
				}else{ 
					applyStuff(rotor,-speed);
				}
			} 
		}else{ 
			if (currentAngle<desiredAngle){ 
				applyStuff(rotor,speed);
			}else if (currentAngle>desiredAngle){ 
				applyStuff(rotor,-speed);
			} 
		}
	}
	
	//We have left the foreach loop
	
	//Heres the inertial dampening for vertical speed, pretty easy.
	if (!userVertical){ 
		desiredThrustNewtons*=(1-worldSpeedUp)*DAMPENER_MULTIPLIER; 
	} 
	
	//Scale desired thrust to compensate for tilt from idealHover 
	desiredThrustNewtons+=idealHoverPower*(angleThrustOffset/MAX_CONTROL_ADJUST); 
	double fancy=1;
	if (FANCY_MODE){
		fancy=desiredThrustNewtons/thrusterList.Count;
	}
	//Apply thrust (needs balance fix)
	foreach (IMyThrust thruster in thrusterList) 
    { 
		thruster.ThrustOverridePercentage=0.1f; 
		//thruster.SetValueFloat( "Override", 0.1f); 
		if (desiredThrustNewtons>1&&!FANCY_MODE){
			if (desiredThrustNewtons-thruster.MaxThrust>0){ 
				//thruster.SetValueFloat( "Override", 0f);  
				thruster.ThrustOverridePercentage=1;
				desiredThrustNewtons-=thruster.MaxThrust; 
			}else{ 
				//thruster.SetValueFloat( "Override", (float)((100*(desiredThrustNewtons/thruster.MaxThrust)))); 
				thruster.ThrustOverridePercentage = (float)(((desiredThrustNewtons/thruster.MaxThrust)));
				desiredThrustNewtons=0; 
			} 
		}else if (FANCY_MODE){
			thruster.ThrustOverridePercentage = (float)(fancy/thruster.MaxThrust);
		}
	} 
	


}

	public void applyStuff(IMyMotorStator rotor,float speed){
		rotor.SetValueFloat("Velocity", speed); 
	}
//Useful Math tools
public class quickMath{ 
	 
	public const double halfPi = Math.PI / 2; 
    public const double radToDeg = 180 / Math.PI; 
    public const double degToRad = Math.PI / 180; 
	public const float kgN = 9.8066500f; 
    public static double NotNan(double val) 
    { 
        if (double.IsNaN(val)) 
            return 0; 
        return val; 
    } 
	public static double kgtoN(double kg){ 
		return ((double)(kgN*kg)); 
	} 
	
}