
// <language>csharp_7_1</language>

// ================================================
// NAVIGATION LCD SYSTEM - 20 SCREENS
// C# 7.1
// ================================================

List<IMyTextSurface> screens =
    new List<IMyTextSurface>(new IMyTextSurface[20]);

// ================================================
// INDEPENDENT CHEVRON RGB COLOURS
// RGB VALUES: 0-255
// ================================================

// DOUBLE-UP CHEVRON
byte upRed = 255;
byte upGreen = 0;
byte upBlue = 255;

// DOUBLE-DOWN CHEVRON
byte downRed = 255;
byte downGreen = 0;
byte downBlue = 0;

// ================================================
// LABELS
// Order: Up, Up-right, Right, Down-right,
//        Down, Down-left, Left, Up-left
// ================================================

string[][] screenLabels = new string[20][]
{
    new string[] { " System Monitoring", "", "Server & Storage", "" }, // nav-lcd 1
    new string[] { "", "", "", "" }, // nav-lcd 2
    new string[] { "", "", "", "" }, // nav-lcd 3
    new string[] { "", "", "", "" }, // nav-lcd 4
    new string[] { "", "", "", "" }, // nav-lcd 5
    new string[] { "", "", "", "" }, // nav-lcd 6
    new string[] { "", "", "", "" }, // nav-lcd 7
    new string[] { "", "", "", "" }, // nav-lcd 8
    new string[] { "", "", "", "" }, // nav-lcd 9
    new string[] { "", "", "", "" }, // nav-lcd 10
    new string[] { "", "", "", "" }, // nav-lcd 11
    new string[] { "", "", "", "" }, // nav-lcd 12
    new string[] { "", "", "", "" }, // nav-lcd 13
    new string[] { "", "", "", "" }, // nav-lcd 14
    new string[] { "", "", "", "" }, // nav-lcd 15
    new string[] { "", "", "", "" }, // nav-lcd 16
    new string[] { "", "", "", "" }, // nav-lcd 17
    new string[] { "", "", "", "" }, // nav-lcd 18
    new string[] { "", "", "", "" }, // nav-lcd 19
    new string[] { "", "", "", "" }  // nav-lcd 20
};

// ================================================
// INDEPENDENT FONT SIZE CONFIGURATION
//
// Each screen has 4 independently adjustable lines.
//
// Order: Up, Up-right, Right, Down-right
//
// Default font size: 1.0f
// ================================================

float[][] screenFontSizes = new float[20][]
{
    new float[] { 1.0f, 1.0f, 1.0f, 1.0f }, // nav-lcd 1
    new float[] { 1.0f, 1.0f, 1.0f, 1.0f }, // nav-lcd 2
    new float[] { 1.0f, 1.0f, 1.0f, 1.0f }, // nav-lcd 3
    new float[] { 1.0f, 1.0f, 1.0f, 1.0f }, // nav-lcd 4
    new float[] { 1.0f, 1.0f, 1.0f, 1.0f }, // nav-lcd 5
    new float[] { 1.0f, 1.0f, 1.0f, 1.0f }, // nav-lcd 6
    new float[] { 1.0f, 1.0f, 1.0f, 1.0f }, // nav-lcd 7
    new float[] { 1.0f, 1.0f, 1.0f, 1.0f }, // nav-lcd 8
    new float[] { 1.0f, 1.0f, 1.0f, 1.0f }, // nav-lcd 9
    new float[] { 1.0f, 1.0f, 1.0f, 1.0f }, // nav-lcd 10
    new float[] { 1.0f, 1.0f, 1.0f, 1.0f }, // nav-lcd 11
    new float[] { 1.0f, 1.0f, 1.0f, 1.0f }, // nav-lcd 12
    new float[] { 1.0f, 1.0f, 1.0f, 1.0f }, // nav-lcd 13
    new float[] { 1.0f, 1.0f, 1.0f, 1.0f }, // nav-lcd 14
    new float[] { 1.0f, 1.0f, 1.0f, 1.0f }, // nav-lcd 15
    new float[] { 1.0f, 1.0f, 1.0f, 1.0f }, // nav-lcd 16
    new float[] { 1.0f, 1.0f, 1.0f, 1.0f }, // nav-lcd 17
    new float[] { 1.0f, 1.0f, 1.0f, 1.0f }, // nav-lcd 18
    new float[] { 1.0f, 1.0f, 1.0f, 1.0f }, // nav-lcd 19
    new float[] { 1.0f, 1.0f, 1.0f, 1.0f }  // nav-lcd 20
};

// ================================================
// SYMBOL SELECTION
//
// 1  = Up
// 2  = Up-right
// 3  = Right
// 4  = Down-right
// 5  = Down
// 6  = Down-left
// 7  = Left
// 8  = Up-left
// 9  = Floor up
// 10 = Floor down
//
// Order: Up, Left, Right, Down
// ================================================

int[][] arrowDirections = new int[20][]
{
    new int[] { 1, 1, 1, 1 }, // nav-lcd 1
    new int[] { 1, 1, 1, 1 }, // nav-lcd 2
    new int[] { 1, 1, 1, 1 }, // nav-lcd 3
    new int[] { 1, 1, 1, 1 }, // nav-lcd 4
    new int[] { 1, 1, 1, 1 }, // nav-lcd 5
    new int[] { 1, 1, 1, 1 }, // nav-lcd 6
    new int[] { 1, 1, 1, 1 }, // nav-lcd 7
    new int[] { 1, 1, 1, 1 }, // nav-lcd 8
    new int[] { 1, 1, 1, 1 }, // nav-lcd 9
    new int[] { 1, 1, 1, 1 }, // nav-lcd 10
    new int[] { 1, 1, 1, 1 }, // nav-lcd 11
    new int[] { 1, 1, 1, 1 }, // nav-lcd 12
    new int[] { 1, 1, 1, 1 }, // nav-lcd 13
    new int[] { 1, 1, 1, 1 }, // nav-lcd 14
    new int[] { 1, 1, 1, 1 }, // nav-lcd 15
    new int[] { 1, 1, 1, 1 }, // nav-lcd 16
    new int[] { 1, 1, 1, 1 }, // nav-lcd 17
    new int[] { 1, 1, 1, 1 }, // nav-lcd 18
    new int[] { 1, 1, 1, 1 }, // nav-lcd 19
    new int[] { 1, 1, 1, 1 }  // nav-lcd 20
};

// ================================================
// DIRECTION ROTATIONS
// ================================================

float[] directionAngles = new float[]
{
    0f,
    0f,
    0.7853982f,
    1.5707963f,
    2.3561945f,
    3.1415927f,
    -2.3561945f,
    -1.5707963f,
    -0.7853982f
};

// ================================================
// PROGRAM SETUP
// ================================================

public Program()
{
    var blocks = new List<IMyTerminalBlock>();
    GridTerminalSystem.GetBlocks(blocks);

    for (int i = 1; i <= 20; i++)
    {
        string searchName = "nav-lcd " + i;

        var block = blocks.Find(
            b => b.CustomName == searchName
        );

        var provider = block as IMyTextSurfaceProvider;

        if (provider != null)
        {
            var screen = provider.GetSurface(0);
            screen.ContentType = ContentType.SCRIPT;
            screens[i - 1] = screen;
        }
    }

    Runtime.UpdateFrequency = UpdateFrequency.Update100;
}

// ================================================
// MAIN DISPLAY
// ================================================

public void Main(string argument, UpdateType updateSource)
{
    for (int i = 0; i < screens.Count; i++)
    {
        var screen = screens[i];

        if (screen == null)
            continue;

        Vector2 center = screen.TextureSize / 2f;

        using (var frame = screen.DrawFrame())
        {
            for (int j = 0; j < 4; j++)
            {
                string label = screenLabels[i][j];

                if (string.IsNullOrEmpty(label))
                    continue;

                int direction = arrowDirections[i][j];

                float fontSize = screenFontSizes[i][j];

                AddEntry(
                    frame,
                    center,
                    GetPosition(j),
                    label,
                    direction,
                    fontSize
                );
            }
        }
    }
}

// ================================================
// FIXED LABEL POSITIONS
// ================================================

float GetPosition(int index)
{
    if (index == 0) return -135f;
    if (index == 1) return -45f;
    if (index == 2) return 45f;

    return 135f;
}

// ================================================
// DRAW ARROW AND LABEL
// ================================================

void AddEntry(
    MySpriteDrawFrame frame,
    Vector2 center,
    float y,
    string label,
    int direction,
    float fontSize)
{
    Vector2 arrowPosition =
        center + new Vector2(-125f, y);

    string spriteName = "Arrow";

    float rotation = 0f;

    if (direction >= 1 && direction <= 8)
    {
        rotation = directionAngles[direction];
    }
    else if (direction == 9 || direction == 10)
    {
        // ========================================
        // INDEPENDENT UP/DOWN RGB COLOURS
        // ========================================

        Color chevronColor;

        if (direction == 9)
        {
            chevronColor = new Color(
                upRed,
                upGreen,
                upBlue
            );
        }
        else
        {
            chevronColor = new Color(
                downRed,
                downGreen,
                downBlue
            );
        }

        // Two triangle sprites form the double chevron.
        // Original shape and positioning preserved.

        float angle = direction == 9
            ? 0f
            : 3.1415927f;

        MySprite first = MySprite.CreateSprite(
            "Triangle",
            arrowPosition + new Vector2(0f, -10f),
            new Vector2(28f, 28f)
        );

        first.RotationOrScale = angle;
        first.Color = chevronColor;
        frame.Add(first);

        MySprite second = MySprite.CreateSprite(
            "Triangle",
            arrowPosition + new Vector2(0f, 10f),
            new Vector2(28f, 28f)
        );

        second.RotationOrScale = angle;
        second.Color = chevronColor;
        frame.Add(second);

        spriteName = "";
    }

    if (spriteName != "")
    {
        MySprite arrow = MySprite.CreateSprite(
            spriteName,
            arrowPosition,
            new Vector2(65f, 65f)
        );

        arrow.RotationOrScale = rotation;
        arrow.Color = Color.White;

        frame.Add(arrow);
    }

    MySprite text = MySprite.CreateText(
        label,
        "Debug",
        Color.White,
        fontSize,
        TextAlignment.LEFT
    );

    float verticalOffset = y - (fontSize * 16f);

    text.Position =
        center + new Vector2(-70f, verticalOffset);

    frame.Add(text);
}

