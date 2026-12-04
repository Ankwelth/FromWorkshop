/*LIBRARY VERSION: 2 
Change Note: 
- Seperated methods on LCD read/write section: 
Now include seperate methods for reading/writing public text 
as well as reading/writing private text. 
- Added methods for changing LCD font size, Font color 
and background color, as well as reading those properties 
- Added piston examples. 
- Added gyroscop code. 
- Added in some areas better explaination on how the code work. 
If I missed something feel free to contact me and ask :) 
 
SIDE NOTE: SE Workbench break almost weekly due to game API changes. 
Due to that it and due to other real life personal matters it could 
make it slow for me to update as often as I'd like to. 
Thank you for your understanding. 
*/ 
 
/* 
NOTICE: Turning a block of and off take more 
than one game tick, on single player you 
may be able to preform on a block function such 
as turning it on and then opening (in case of a door for example) 
but that is not promissed and certianly does not work in MP, 
partly due to MP not being stable enough (thus some commands get lost on the way 
to the server) and partly due to the fact programmable block must preform a script within 
a single game tick. 
*/ 
 
//turn a block on 
void TurnOn(string BlockName) 
{ 
    IMyTerminalBlock Block = GridTerminalSystem.GetBlockWithName(BlockName) as IMyTerminalBlock; 
    var CheckAction = Block.GetActionWithName("OnOff_On"); 
    if(CheckAction != null) 
    { 
        Block.ApplyAction("OnOff_On"); 
    } 
} 
//turn a block off 
void TurnOff(string BlockName) 
{ 
    IMyTerminalBlock Block = GridTerminalSystem.GetBlockWithName(BlockName) as IMyTerminalBlock; 
    var CheckAction = Block.GetActionWithName("OnOff_Off"); 
    if(CheckAction != null) 
    { 
        Block.ApplyAction("OnOff_Off"); 
    } 
} 
 
/* 
Door Opening and closing code. 
V1 
*/ 
 
void OpenDoor(string DoorName) 
{ 
    IMyDoor DoorBlock = GridTerminalSystem.GetBlockWithName(DoorName) as IMyDoor; 
    DoorBlock.ApplyAction("Open_On"); 
} 
 
void CloseDoor(string DoorName) 
{ 
    IMyDoor DoorBlock = GridTerminalSystem.GetBlockWithName(DoorName) as IMyDoor; 
    DoorBlock.ApplyAction("Open_Off"); 
} 
 
/* 
Code for changing the image on an LCD 
V1 
*/ 
 
//add a single picture to a screen 
void ChangeImage(string LCD_Name, string PictureName) 
{ 
    IMyTextPanel LCD = GridTerminalSystem.GetBlockWithName(LCD_Name) as IMyTextPanel; 
    LCD.ShowTextureOnScreen(); 
    LCD.AddImageToSelection(PictureName,true); 
} 
 
//receive an array of pictures and add them to a screen 
void ChangeImage(string LCD_Name, string[] Pictures) 
{    
    int ArrSize = Pictures.Length; 
     
    for(int i = 0; i < ArrSize; i++) 
    { 
        ChangeImage(LCD_Name,Pictures[i]); 
    } 
} 
 
// Write text to LCD public text property   
void WriteToPublicScreenText(string ScreenName, string text, bool AppendToScreen)   
{   
    IMyTextPanel LCD = GridTerminalSystem.GetBlockWithName(ScreenName) as IMyTextPanel;   
    if (LCD !=null)   
        {    
            LCD.WritePublicText(text,AppendToScreen);   
            LCD.ShowPublicTextOnScreen();   
        }   
}   
//Read text from LCD public text 
string ReadPublicTextFromScreen(string ScreenName)   
{     
    IMyTextPanel LCD = GridTerminalSystem.GetBlockWithName(ScreenName) as IMyTextPanel;     
    return LCD.GetPublicText();   
} 
// Write text to LCD private text property   
void WriteToPrivateScreenText(string ScreenName, string text, bool AppendToScreen)   
{   
    IMyTextPanel LCD = GridTerminalSystem.GetBlockWithName(ScreenName) as IMyTextPanel;   
    if (LCD !=null)   
        {    
            LCD.WritePrivateText(text,AppendToScreen);   
            LCD.ShowPrivateTextOnScreen();   
        }   
}   
//Read text from LCD private text 
string ReadPrivateTextFromScreen(string ScreenName)   
{     
    IMyTextPanel LCD = GridTerminalSystem.GetBlockWithName(ScreenName) as IMyTextPanel;     
    return LCD.GetPrivateText();   
} 
 
/* 
Light Control Code. 
V1 
*/ 
 
//change light color 
void ChangeLightColor(string LightName, short RedColorVal, short GreenColorVal, short BlueColorVal) 
{ 
    IMyLightingBlock LightBlock = GridTerminalSystem.GetBlockWithName(LightName) as IMyLightingBlock; 
    LightBlock.SetValue<Color>("Color",new Color(RedColorVal,GreenColorVal,BlueColorVal)); 
} 
 
//get RGB color value in the form of an array from the light source 
short[] GetRGBValue(string LightName) 
{ 
    IMyLightingBlock LightBlock = GridTerminalSystem.GetBlockWithName(LightName) as IMyLightingBlock; 
    short[] ColorValue = new short[3]; 
     
    Color lightColor = LightBlock.GetValue<Color>("Color"); 
     
    ColorValue[0] = lightColor.R; 
    ColorValue[1] = lightColor.G; 
    ColorValue[2] = lightColor.B; 
     
    return ColorValue; 
} 
 
//change light blink offset 
void ChangeLightBlinkOffset(string LightName, float BlinkOffsetValue) 
{ 
    IMyLightingBlock LightBlock = GridTerminalSystem.GetBlockWithName(LightName) as IMyLightingBlock; 
    LightBlock.SetValue("Blink Offset", BlinkOffsetValue); 
} 
 
//get BlinkOffset of a light source 
float GetBlinkOffsetVal(string LightName) 
{ 
    IMyLightingBlock LightBlock = GridTerminalSystem.GetBlockWithName(LightName) as IMyLightingBlock; 
    return LightBlock.GetValueFloat("Blink Offset"); 
} 
 
//change light blink interval 
void ChangeLightInterval(string LightName, float BlinkIntervalValue) 
{ 
    IMyLightingBlock LightBlock = GridTerminalSystem.GetBlockWithName(LightName) as IMyLightingBlock; 
    LightBlock.SetValue("Blink Interval", BlinkIntervalValue); 
} 
 
//get blink interval value 
float GetBlinkIntervalValue(string LightName) 
{ 
    IMyLightingBlock LightBlock = GridTerminalSystem.GetBlockWithName(LightName) as IMyLightingBlock; 
    return LightBlock.GetValueFloat("Blink Interval"); 
} 
 
//change light blink lenght 
void ChangeLightLenght(string LightName, float BlinkLenghtValue) 
{ 
    IMyLightingBlock LightBlock = GridTerminalSystem.GetBlockWithName(LightName) as IMyLightingBlock; 
    LightBlock.SetValue("Blink Lenght", BlinkLenghtValue); 
} 
 
//get blink lenght 
float GetBlinkLenghtValue(string LightName) 
{ 
    IMyLightingBlock LightBlock = GridTerminalSystem.GetBlockWithName(LightName) as IMyLightingBlock; 
    return LightBlock.GetValueFloat("Blink Lenght"); 
} 
 
//change light radius 
void ChangeLightRadius(string LightName, float RadiusValue) 
{ 
    IMyLightingBlock LightBlock = GridTerminalSystem.GetBlockWithName(LightName) as IMyLightingBlock; 
    LightBlock.SetValue("Radius", RadiusValue);  
} 
 
//get radius 
float GetRadiusValue(string LightName) 
{ 
    IMyLightingBlock LightBlock = GridTerminalSystem.GetBlockWithName(LightName) as IMyLightingBlock; 
    return LightBlock.GetValueFloat("Radius"); 
} 
 
//change light falloff 
void ChangeLightFalloff(string LightName, float FalloffValue) 
{ 
    IMyLightingBlock LightBlock = GridTerminalSystem.GetBlockWithName(LightName) as IMyLightingBlock; 
    LightBlock.SetValue("Falloff", FalloffValue);   
} 
 
//get falloff 
float GetFalloffValue(string LightName) 
{ 
    IMyLightingBlock LightBlock = GridTerminalSystem.GetBlockWithName(LightName) as IMyLightingBlock; 
    return LightBlock.GetValueFloat("Falloff"); 
} 
 
//change light intensity 
void ChangeLightIntensity(string LightName, float IntensityValue) 
{ 
    IMyLightingBlock LightBlock = GridTerminalSystem.GetBlockWithName(LightName) as IMyLightingBlock; 
    LightBlock.SetValue("Intensity", IntensityValue);  
} 
 
//get intensity 
float GetIntensityValue(string LightName) 
{ 
    IMyLightingBlock LightBlock = GridTerminalSystem.GetBlockWithName(LightName) as IMyLightingBlock; 
    return LightBlock.GetValueFloat("Intensity"); 
} 
 
/* 
Piston control procedure 
V1 
*/ 
 
//Extend a piston 
void ExtendPiston(string PistonName) 
{ 
    IMyPistonBase Piston = GridTerminalSystem.GetBlockWithName(PistonName) as IMyPistonBase; 
    Piston.ApplyAction("Extend"); 
} 
//Retract a piston 
void RetractPiston(string PistonName) 
{ 
    IMyPistonBase Piston = GridTerminalSystem.GetBlockWithName(PistonName) as IMyPistonBase; 
    Piston.ApplyAction("Retract"); 
} 
/* 
Reverse the piston: 
If it is extending/fully extended will retract. 
If it is retracting/fully retracted will extend. 
*/ 
void ReversePiston(string PistonName) 
{ 
    IMyPistonBase Piston = GridTerminalSystem.GetBlockWithName(PistonName) as IMyPistonBase; 
    Piston.ApplyAction("Reverse"); 
} 
//Set piston upper limit (in meters) 
void SetUpperLimit(string PistonName, float UpLimit) 
{ 
    IMyPistonBase Piston = GridTerminalSystem.GetBlockWithName(PistonName) as IMyPistonBase; 
    float MinLimit = Piston.GetValueFloat("LowerLimit"); 
    //if attempting to set a limit lower than the minimal limit to which 
    //the piston was already set, the value will preset to the original max limit 
    //the piston is currently holding. 
    //this does not prevent change via manually going to the piston in the terminal window. 
    //this is failsafe so one can't write a code that render a piston unmoveable. 
    if(UpLimit < MinLimit) 
    { 
        UpLimit = Piston.GetValueFloat("UpperLimit"); 
    } 
     
    Piston.SetValueFloat("UpperLimit",UpLimit); 
} 
//Set piston lower limit (in meters) 
void SetLowerLimit(string PistonName, float LowLimit) 
{ 
    IMyPistonBase Piston = GridTerminalSystem.GetBlockWithName(PistonName) as IMyPistonBase; 
    float MaxLimit = Piston.GetValueFloat("UpperLimit"); 
    //if attempting to set a limit higher than the maximal limit to which 
    //the piston was already set, the value will preset to the original min limit 
    //the piston is currently holding. 
    //this does not prevent change via manually going to the piston in the terminal window. 
    //this is failsafe so one can't write a code that render a piston unmoveable. 
    if(LowLimit > MaxLimit) 
    { 
        LowLimit = Piston.GetValueFloat("LowerLimit"); 
    } 
     
    Piston.SetValueFloat("LowerLimit",LowLimit); 
} 
/* 
Set piston speed 
can get positive and negative numbers 
current range is -10 to +10 
modded pistons may allow different speeds 
*/ 
void SetSpeed(string PistonName, float Speed) 
{ 
    const float MaxNegativeSpeed = -10f; 
    const float MaxPositiveSpeed = 10f; 
     
    //conditions to make sure speed does not exit limits 
    if(Speed < MaxNegativeSpeed) Speed = MaxNegativeSpeed; 
    if(Speed > MaxPositiveSpeed) Speed = MaxPositiveSpeed; 
     
    IMyPistonBase Piston = GridTerminalSystem.GetBlockWithName(PistonName) as IMyPistonBase; 
    Piston.SetValueFloat("Velocity",Speed); 
} 
//reset the speed of a piston 
void ResetVelocity(string PistonName) 
{ 
    IMyPistonBase Piston = GridTerminalSystem.GetBlockWithName(PistonName) as IMyPistonBase; 
    var Action = Piston.GetActionWithName("ResetVelocity"); 
    if(Action != null) 
    { 
        Piston.ApplyAction("ResetVelocity"); 
    } 
} 
//get min limit 
float GetMinLimitValue(string PistonName) 
{ 
    IMyPistonBase Piston = GridTerminalSystem.GetBlockWithName(PistonName) as IMyPistonBase; 
    return Piston.GetValueFloat("LowerLimit"); 
} 
//get max limit 
float GetMaxLimitValue(string PistonName) 
{ 
    IMyPistonBase Piston = GridTerminalSystem.GetBlockWithName(PistonName) as IMyPistonBase; 
    return Piston.GetValueFloat("UpperLimit"); 
} 
//get speed 
float GetVelocityValue(string PistonName) 
{ 
    IMyPistonBase Piston = GridTerminalSystem.GetBlockWithName(PistonName) as IMyPistonBase; 
    return Piston.GetValueFloat("Velocity"); 
} 
/* 
BONUS! 
Get lower limit, upper limit and velocity with a single function! 
*/ 
float[] GetPistonValues(string PistonName) 
{ 
    float[] PistonValues = new float[3]; 
     
    IMyPistonBase Piston = GridTerminalSystem.GetBlockWithName(PistonName) as IMyPistonBase; 
     
    PistonValues[0] = Piston.GetValueFloat("LowerLimit"); 
    PistonValues[1] = Piston.GetValueFloat("UpperLimit"); 
    PistonValues[2] = Piston.GetValueFloat("Velocity"); 
     
    return PistonValues; 
} 
 
//change Background 
void ChangeLCDBackgroundColor(string ScreenName,short RedVal,short GreenVal,short BlueVal) 
{ 
    IMyTextPanel Screen = GridTerminalSystem.GetBlockWithName(ScreenName) as IMyTextPanel; 
    // ^ search a block of type IMyTextPanel by the name given in the string ScreenName 
    Screen.SetValue<Color>("Background",new Color(RedVal,GreenVal,BlueVal)); 
    /* ^ Explaination: Here you want to set the color of the background so the SetValue<Color> 
    tells the game the data you supply is to be treated as color values. Virtually all modern day 
    machines that display color to us receive this data in the form of RGB, since the human eye have for 
    most parts only three color receptors with these colors. (a rare case for some woman is a forth repector that 
    react to the yellow wave-length). 
    In the past few displays had different scheme of cyan,yellow and magenta but they didn't catch much popularity. 
    Now you need to tell the game to what property you want to apply this color, in this case the Background property 
    of the LCD, after that you just supply the color values. 
    The color values here is in short: aka short integer (full number) and its range is 0 to 255 for a total of 256 options. 
    In the end the total quantity of possible colors is 256*256*256 which equal to 16777216 possible colors (!) Thats alot :) 
    0 on all values make the color black, 255 on all values makes white. 
    */ 
} 
//change font color 
void ChangeLCDFontColor(string ScreenName,short RedVal,short GreenVal,short BlueVal) 
{ 
    IMyTextPanel Screen = GridTerminalSystem.GetBlockWithName(ScreenName) as IMyTextPanel; 
    Screen.SetValue<Color>("Font",new Color(RedVal,GreenVal,BlueVal)); 
    // ^ Similar to previous method to change the color of the background 
    //This time I supply the parameter Font so the game will know that 
    //this data change the font color. 
} 
/*BONUS: Give either "Font" or "Background" as interchangeable 
parameter and effect only the selected property*/ 
void ChangeLCDColor(string ScreenName,string PropertyName,short RedVal,short GreenVal,short BlueVal) 
{ 
    if(PropertyName != "Background" || PropertyName != "Font") 
    { 
        throw new Exception("Cannot proceed! Invalid Property given!"); 
    } 
    //^ the condition above check that a valid property was given 
    //^ if not the script will throw exception and stop working 
    IMyTextPanel Screen = GridTerminalSystem.GetBlockWithName(ScreenName) as IMyTextPanel; 
    Screen.SetValue<Color>(PropertyName,new Color(RedVal,GreenVal,BlueVal)); 
} 
//ChangeFontSize 
void ChangeFontSize(string ScreenName, float FontSize) 
{ 
    IMyTextPanel Screen = GridTerminalSystem.GetBlockWithName(ScreenName) as IMyTextPanel; 
    Screen.SetValueFloat("Font Size",FontSize); 
    //^ This is a simple method that look for block by given name and change its font size 
} 
//get font size 
float GetFontSize(string ScreenName) 
{ 
    IMyTextPanel Screen = GridTerminalSystem.GetBlockWithName(ScreenName) as IMyTextPanel; 
    return Screen.GetValueFloat("Font Size"); 
} 
//get selected property color: may be font color or background color 
//could be seperated into two methods, each return only one property color 
//value return as an array of three items, each represent a value of red,green and blue 
short[] GetLCDPropertyColor(string ScreenName,string PropertyName) 
{ 
    if(PropertyName != "Background" || PropertyName != "Font") 
    { 
        throw new Exception("Cannot proceed! Invalid Property given!"); 
    }//again making sure a valid propertyname was given 
    IMyTextPanel Screen = GridTerminalSystem.GetBlockWithName(ScreenName) as IMyTextPanel; 
     
    short[] PropertyColor = new short[3];//create an array to hold the color values on each item 
    Color ColorValue = Screen.GetValue<Color>(PropertyName); 
     
    PropertyColor[0] = ColorValue.R;//populate the red value into the first item in the array 
    PropertyColor[1] = ColorValue.G;//populate the green value into the second item in the array 
    PropertyColor[2] = ColorValue.B;//populate the blue value into the third item in the array 
     
    return PropertyColor; 
} 
 
/* 
Timer control procedure 
V1 
*/ 
 
void SetTime(string TimerName, float Time) 
{ 
    IMyTimerBlock TimerBlock = GridTerminalSystem.GetBlockWithName(TimerName) as IMyTimerBlock; 
    TimerBlock.SetValueFloat("Trigger Delay",Time); 
} 
 
void StartTimer(string TimerName) 
{ 
    IMyTimerBlock TimerBlock = GridTerminalSystem.GetBlockWithName(TimerName) as IMyTimerBlock; 
    TimerBlock.ApplyAction("Start");//will start the timer 
} 
 
void StopTimer(string TimerName) 
{ 
    IMyTimerBlock TimerBlock = GridTerminalSystem.GetBlockWithName(TimerName) as IMyTimerBlock; 
    TimerBlock.ApplyAction("Stop");//will stop the timer 
} 
 
void TriggerTimer(string TimerName) 
{ 
    IMyTimerBlock TimerBlock = GridTerminalSystem.GetBlockWithName(TimerName) as IMyTimerBlock; 
    TimerBlock.ApplyAction("Trigger now");//will applay trigger now and timer will preform selected actions 
} 
 
bool IsTimerCounting(string TimerName) 
{ 
    IMyTimerBlock TimerBlock = GridTerminalSystem.GetBlockWithName(TimerName) as IMyTimerBlock; 
    return TimerBlock.IsCountingDown;//return true if timer is ticking, otherwise false 
} 
 
float GetTimeSetting(string TimerName) 
{ 
    IMyTimerBlock TimerBlock = GridTerminalSystem.GetBlockWithName(TimerName) as IMyTimerBlock; 
    return TimerBlock.TriggerDelay;//return a float value of the time that was setup for selected timer 
} 
 
/* 
Examples for gyroscop. 
Importent: You will see here that the SetYaw, SetPitch and SetRoll 
functions all have the same constant variables and code to make sure 
the value is in range. 
As a general programming rule constants are better defined in the top most 
part of the program/script, where other global variables are defined so all 
the functions and methods will have access to them. 
It also save importent space since in SE there is 100k limit on characters 
for code writing and it DOES count space, extra lines and comments (such as this one). 
*/ 
//Set gyro Override on 
void GyroOverrideOn(string GyroName) 
{ 
    IMyGyro Gyro = GridTerminalSystem.GetBlockWithName(GyroName) as IMyGyro;//look for a gyroscop with given name 
    Gyro.SetValueBool("Override",true); 
} 
//Set gyro Override off 
void GyroOverrideOff(string GyroName) 
{ 
    IMyGyro Gyro = GridTerminalSystem.GetBlockWithName(GyroName) as IMyGyro;//look for a gyroscop with given name 
    Gyro.SetValueBool("Override",false); 
} 
//get gyro override state 
bool GetGyroOverrideState(string GyroName) 
{ 
    IMyGyro Gyro = GridTerminalSystem.GetBlockWithName(GyroName) as IMyGyro; 
    return Gyro.GyroOverride; 
} 
//set gyro yaw 
void SetYaw(string GyroName, double YawVal) 
{ 
    //check if given value is in range 
    const double MIN_VAL = -6.2832; 
    const double MAX_VAL = 6.2832; 
     
    if(YawVal >= MIN_VAL && YawVal <= MAX_VAL) 
    { 
        IMyGyro Gyro = GridTerminalSystem.GetBlockWithName(GyroName) as IMyGyro; 
        Gyro.SetValue("Yaw override",YawVal); 
    } 
} 
//get gyro yaw 
float GetYaw(string GyroName) 
{ 
    IMyGyro Gyro = GridTerminalSystem.GetBlockWithName(GyroName) as IMyGyro; 
    return Gyro.Yaw; 
} 
//set gyro pitch 
void SetPitch(string GyroName, double PitchVal) 
{ 
    //check if given value is in range 
    const double MIN_VAL = -6.2832; 
    const double MAX_VAL = 6.2832; 
     
    if(PitchVal >= MIN_VAL && PitchVal <= MAX_VAL) 
    { 
        IMyGyro Gyro = GridTerminalSystem.GetBlockWithName(GyroName) as IMyGyro; 
        Gyro.SetValue("Pitch override",PitchVal); 
    } 
} 
//get gyro pitch 
float GetPitch(string GyroName) 
{ 
    IMyGyro Gyro = GridTerminalSystem.GetBlockWithName(GyroName) as IMyGyro; 
    return Gyro.Pitch; 
} 
//set gyro roll 
void SetRoll(string GyroName, double RollVal) 
{ 
    //check if given value is in range 
    const double MIN_VAL = -6.2832; 
    const double MAX_VAL = 6.2832; 
     
    if(RollVal >= MIN_VAL && RollVal <= MAX_VAL) 
    { 
        IMyGyro Gyro = GridTerminalSystem.GetBlockWithName(GyroName) as IMyGyro; 
        Gyro.SetValue("Roll override",RollVal); 
    } 
} 
//get gyro roll 
float GetRoll(string GyroName) 
{ 
    IMyGyro Gyro = GridTerminalSystem.GetBlockWithName(GyroName) as IMyGyro; 
    return Gyro.Roll; 
}