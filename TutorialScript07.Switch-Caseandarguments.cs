// Tutorial Script 07. Switch-Case, args and recordable variables.
int o = 1;// Counter to know the number of changes made on our LCD Screen's Public Title.
int option; // Recordable variable. Have to be placed before void Main. It allows us to continue executing the same
                 // "option" will be selected via string "number" that we pass as argument we pass with a Panel button.

void Main (string number) { // we put the name of our string that we'll pass through buttons, in this eg is "number"
// Firt LCD will be used to change the Public Title propertie.
var screentest1 = GridTerminalSystem.GetBlockWithName ("LCD Panel 2") as IMyTextPanel;
// Second LCD will be used to debug.
var screen = GridTerminalSystem.GetBlockWithName ("LCD Panel") as IMyTextPanel;

// If we run the programm via button with an argument ("number") we use Parse to integer to set "option"
if (number != "") {
option = int.Parse(number);    
}
// We put the different options and how it changes the public title
switch  (option) {
case 1:
string LCD1PublicTitle1 = "AAA";
var setTitle1 = screentest1.WritePublicTitle(LCD1PublicTitle1,  false);
option = 1; // remember to save the option in your  recordable integer because next time the program runs through 
                 // timer block it will consider number = "" and option needs to have a valor tu run right.
break;

case 2:
string LCD1PublicTitle2 = "BBB";
var setTitle2 = screentest1.WritePublicTitle(LCD1PublicTitle2,  false);
option = 2;
break;

case 3:
string LCD1PublicTitle3 = "CCC";
var setTitle3 = screentest1.WritePublicTitle(LCD1PublicTitle3,  false);
option = 3;
break;

default:
string LCD1PublicTitle4 = "DDD";
var setTitle4 = screentest1.WritePublicTitle(LCD1PublicTitle4,  false);
break;
}

var title1 = screentest1.GetPublicTitle();

var info = screen.WritePublicText(screentest1.DetailedInfo + "\n" + "Public Title: " + title1 
+ "\n" 
+"Counter : " + o , false ); 
screen.ShowPublicTextOnScreen();
o ++; // We have add this feature to show more things you can do with recordable variables.

}