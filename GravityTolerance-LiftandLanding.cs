// =====================================================================
// Space Engineers: Gravity Tolerance Display Script
//
// ARGUMENTS (Toolbar / Timer / PB Command):
//   "shuttle" - Sets orientation to standard ship mode (calculates UP thrusters).
//   "rocket"  - Sets orientation to vertical mode (calculates FORWARD/REAR thrusters).
//
// CustomData Screen Config (Cockpit / Seat / Remote / PB):
//   SCREEN_0=LIFT:GRAPHIC  (or LIFT_GRAPHIC)
//   SCREEN_1=LIFT:DATA     (or LIFT_DATA)
//   SCREEN_2=LIFT          (or LIFT:FULL)
//
// Block Name Tags (Standalone LCDs):
//   [LiftDisplay]          - Full 3-Column Display
//   [LiftDisplay:Graphic]  - Small Cockpit Graphic Bars
//   [LiftDisplay:Data]     - Small Cockpit Condensed Data
// =====================================================================

const string LCD_TAG         = "[LiftDisplay]";
const string LCD_GRAPHIC_TAG = "[LiftDisplay:Graphic]";
const string LCD_DATA_TAG    = "[LiftDisplay:Data]";

const float MAX_G_SCALE = 2.0f;
const double STD_GRAVITY = 9.81;
const double PERTAM_GRAVITY = 1.2;
const double MAX_ALT_SCALE = 15000.0;

// Atmospheric Ceiling Calibrations
const double EARTH_ATMO_CEILING  = 9000.0;
const double PERTAM_ATMO_CEILING = 2200.0;

// Persistent Mode State across Update10 ticks
private string _currentMode = "SHUTTLE";

public Program()
{
    Runtime.UpdateFrequency = UpdateFrequency.Update10;
}

public void Main(string argument, UpdateType updateSource)
{
    // 0. Parse Command Arguments
    if (!string.IsNullOrWhiteSpace(argument))
    {
        string arg = argument.Trim().ToUpper();
        if (arg == "ROCKET" || arg == "SHUTTLE")
        {
            _currentMode = arg;
        }
    }

    // 1. Get Reference Ship Controller
    var controllers = new List<IMyShipController>();
    GridTerminalSystem.GetBlocksOfType(controllers, c => c.IsSameConstructAs(Me) && c.IsFunctional);
    
    if (controllers.Count == 0)
    {
        Echo("ERROR: No functional Ship Controller found.");
        return;
    }
    
    IMyShipController cockpit = null;
    foreach (var c in controllers)
    {
        if (c.IsUnderControl) { cockpit = c; break; }
    }

    if (cockpit == null)
    {
        IMyRemoteControl remoteFallback = null;
        IMyShipController mainCockpitFallback = null;

        foreach (var c in controllers)
        {
            if (c is IMyRemoteControl && remoteFallback == null)
                remoteFallback = (IMyRemoteControl)c;
                
            if (c.IsMainCockpit && mainCockpitFallback == null)
                mainCockpitFallback = c;
        }

        cockpit = remoteFallback ?? mainCockpitFallback ?? controllers[0];
    }

    // 2. Get Ship Mass & Elevation
    MyShipMass shipMass = cockpit.CalculateShipMass();
    double totalMass = shipMass.TotalMass;
    double baseMass = shipMass.BaseMass;

    if (totalMass <= 0)
    {
        Echo("ERROR: Ship mass is 0.");
        return;
    }

    double currentSeaLevelAlt = 0;
    double currentSurfaceAlt = 0;
    bool hasSL = cockpit.TryGetPlanetElevation(MyPlanetElevation.Sealevel, out currentSeaLevelAlt);
    bool hasAGL = cockpit.TryGetPlanetElevation(MyPlanetElevation.Surface, out currentSurfaceAlt);
    double groundElevSL = (hasSL && hasAGL) ? (currentSeaLevelAlt - currentSurfaceAlt) : 0;

    // 3. Calculate Lift Thrust based on Orientation Mode
    // Shuttle Mode = Cockpit UP | Rocket Mode = Cockpit FORWARD
    Vector3D referenceVector = (_currentMode == "ROCKET") 
        ? cockpit.WorldMatrix.Forward 
        : cockpit.WorldMatrix.Up;

    var thrusters = new List<IMyThrust>();
    GridTerminalSystem.GetBlocksOfType(thrusters, t => t.IsSameConstructAs(Me) && t.IsWorking);

    double thrustHydroCurr = 0, thrustAtmoCurr = 0, thrustIonCurr = 0;
    double thrustHydroMax  = 0, thrustAtmoMax  = 0, thrustIonMax  = 0;

    foreach (var t in thrusters)
    {
        Vector3D thrustDirection = -t.WorldMatrix.Forward;
        if (Vector3D.Dot(thrustDirection, referenceVector) > 0.8)
        {
            double effThrust = t.MaxEffectiveThrust;
            double ratedThrust = t.MaxThrust;
            string subTypeId = t.BlockDefinition.SubtypeId;

            if (subTypeId.IndexOf("Atmospheric", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                thrustAtmoCurr += effThrust;
                thrustAtmoMax  += ratedThrust;
            }
            else if (subTypeId.IndexOf("Hydrogen", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                thrustHydroCurr += effThrust;
                thrustHydroMax  += ratedThrust;
            }
            else
            {
                thrustIonCurr += effThrust;
                thrustIonMax  += ratedThrust;
            }
        }
    }

    double totalUpwardThrustCurr = thrustHydroCurr + thrustAtmoCurr + thrustIonCurr;
    double totalUpwardThrustMax  = thrustHydroMax  + thrustAtmoMax  + thrustIonMax;

    // 4. Earth (1.0G) & Pertam (1.2G) Break-Even Altitude - CURRENT Thrusters (AGL)
    double nonAtmoThrustCurr = thrustHydroCurr + thrustIonCurr;

    // Earth (1.0G) Current
    double reqWeightEarthCurr = totalMass * STD_GRAVITY;
    double reqAtmoThrustEarthCurr = Math.Max(0, reqWeightEarthCurr - nonAtmoThrustCurr);
    double convAltSLEarthCurr = -1;
    if (nonAtmoThrustCurr >= reqWeightEarthCurr)
    {
        convAltSLEarthCurr = MAX_ALT_SCALE;
    }
    else if (thrustAtmoMax > 0)
    {
        double reqEff = reqAtmoThrustEarthCurr / thrustAtmoMax;
        if (reqEff <= 1.0)
        {
            convAltSLEarthCurr = EARTH_ATMO_CEILING * (1.0 - reqEff);
        }
    }
    double convAltAglEarthCurr = (convAltSLEarthCurr >= 0 && convAltSLEarthCurr < MAX_ALT_SCALE) 
        ? (convAltSLEarthCurr - groundElevSL) 
        : convAltSLEarthCurr;

    // Pertam (1.2G) Current
    double reqWeightPertamCurr = totalMass * (STD_GRAVITY * PERTAM_GRAVITY);
    double reqAtmoThrustPertamCurr = Math.Max(0, reqWeightPertamCurr - nonAtmoThrustCurr);
    double convAltSLPertamCurr = -1;
    if (nonAtmoThrustCurr >= reqWeightPertamCurr)
    {
        convAltSLPertamCurr = MAX_ALT_SCALE;
    }
    else if (thrustAtmoMax > 0)
    {
        double reqEff = reqAtmoThrustPertamCurr / thrustAtmoMax;
        if (reqEff <= 1.0)
        {
            convAltSLPertamCurr = PERTAM_ATMO_CEILING * (1.0 - reqEff);
        }
    }
    double convAltAglPertamCurr = (convAltSLPertamCurr >= 0 && convAltSLPertamCurr < MAX_ALT_SCALE) 
        ? (convAltSLPertamCurr - groundElevSL) 
        : convAltSLPertamCurr;

    // 5. Earth (1.0G) & Pertam (1.2G) Break-Even Altitude - MAX PERFORMANCE Thrusters (AGL)
    double nonAtmoThrustMax = thrustHydroMax + thrustIonMax;

    // Earth (1.0G) Max Performance
    double reqWeightEarthMax = totalMass * STD_GRAVITY;
    double reqAtmoThrustEarthMax = Math.Max(0, reqWeightEarthMax - nonAtmoThrustMax);
    double convAltSLEarthMax = -1;
    if (nonAtmoThrustMax >= reqWeightEarthMax)
    {
        convAltSLEarthMax = MAX_ALT_SCALE;
    }
    else if (thrustAtmoMax > 0)
    {
        double reqEffEarth = reqAtmoThrustEarthMax / thrustAtmoMax;
        if (reqEffEarth <= 1.0)
        {
            convAltSLEarthMax = EARTH_ATMO_CEILING * (1.0 - reqEffEarth);
        }
    }
    double convAltAglEarthMax = (convAltSLEarthMax >= 0 && convAltSLEarthMax < MAX_ALT_SCALE) 
        ? (convAltSLEarthMax - groundElevSL) 
        : convAltSLEarthMax;

    // Pertam (1.2G) Max Performance
    double reqWeightPertamMax = totalMass * (STD_GRAVITY * PERTAM_GRAVITY);
    double reqAtmoThrustPertamMax = Math.Max(0, reqWeightPertamMax - nonAtmoThrustMax);
    double convAltSLPertamMax = -1;
    if (nonAtmoThrustMax >= reqWeightPertamMax)
    {
        convAltSLPertamMax = MAX_ALT_SCALE;
    }
    else if (thrustAtmoMax > 0)
    {
        double reqEffPertam = reqAtmoThrustPertamMax / thrustAtmoMax;
        if (reqEffPertam <= 1.0)
        {
            convAltSLPertamMax = PERTAM_ATMO_CEILING * (1.0 - reqEffPertam);
        }
    }
    double convAltAglPertamMax = (convAltSLPertamMax >= 0 && convAltSLPertamMax < MAX_ALT_SCALE) 
        ? (convAltSLPertamMax - groundElevSL) 
        : convAltSLPertamMax;

    // 6. G Breakdown & Capacity Evaluation
    double gHydroCurr = (thrustHydroCurr / totalMass) / STD_GRAVITY;
    double gAtmoCurr  = (thrustAtmoCurr  / totalMass) / STD_GRAVITY;
    double gIonCurr   = (thrustIonCurr   / totalMass) / STD_GRAVITY;
    double maxGCurr   = gHydroCurr + gAtmoCurr + gIonCurr;

    double maxCargo1GCurr     = Math.Max(0, (totalUpwardThrustCurr / STD_GRAVITY) - baseMass);
    double maxCargoPertamCurr = Math.Max(0, (totalUpwardThrustCurr / (PERTAM_GRAVITY * STD_GRAVITY)) - baseMass);

    double maxGStatic         = (totalUpwardThrustMax / totalMass) / STD_GRAVITY;
    double maxCargo1GStatic   = Math.Max(0, (totalUpwardThrustMax / STD_GRAVITY) - baseMass);
    double maxCargoPertamStatic = Math.Max(0, (totalUpwardThrustMax / (PERTAM_GRAVITY * STD_GRAVITY)) - baseMass);

    // 7. Find and Route Target Displays
    var fullLcdList    = new List<IMyTextSurface>();
    var graphicLcdList = new List<IMyTextSurface>();
    var dataLcdList    = new List<IMyTextSurface>();

    var blocks = new List<IMyTerminalBlock>();
    GridTerminalSystem.GetBlocksOfType(blocks, b => b.IsSameConstructAs(Me));

    int mappedCount = 0;

    foreach (var block in blocks)
    {
        if (block is IMyTextPanel && block.CustomName.Contains(LCD_TAG))
        {
            string cName = block.CustomName;
            bool isGraphic = cName.Contains(LCD_GRAPHIC_TAG);
            bool isData    = cName.Contains(LCD_DATA_TAG);
            var surface    = (IMyTextPanel)block;

            if (isGraphic && !graphicLcdList.Contains(surface)) { graphicLcdList.Add(surface); mappedCount++; }
            else if (isData && !dataLcdList.Contains(surface)) { dataLcdList.Add(surface); mappedCount++; }
            else if (!isGraphic && !isData && !fullLcdList.Contains(surface)) { fullLcdList.Add(surface); mappedCount++; }
            continue;
        }

        var surfaceProvider = block as IMyTextSurfaceProvider;
        if (surfaceProvider != null && surfaceProvider.SurfaceCount > 0 && !string.IsNullOrEmpty(block.CustomData))
        {
            string[] lines = block.CustomData.Split(new char[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            foreach (var rawLine in lines)
            {
                string line = rawLine.Trim().ToUpper();
                if (!line.StartsWith("SCREEN")) continue;

                string[] parts = line.Split('=');
                if (parts.Length != 2) continue;

                string key = parts[0].Replace("SCREEN", "").Replace("_", "").Trim();
                int screenIdx;
                if (!int.TryParse(key, out screenIdx)) continue;

                if (screenIdx < 0 || screenIdx >= surfaceProvider.SurfaceCount) continue;

                string val = parts[1].Trim();
                if (!val.Contains("LIFT")) continue;

                var surface = surfaceProvider.GetSurface(screenIdx);

                if (val.Contains("GRAPHIC"))
                {
                    if (!graphicLcdList.Contains(surface)) { graphicLcdList.Add(surface); mappedCount++; }
                }
                else if (val.Contains("DATA"))
                {
                    if (!dataLcdList.Contains(surface)) { dataLcdList.Add(surface); mappedCount++; }
                }
                else if (val.Contains("FULL") || val.Contains("LIFT"))
                {
                    if (!fullLcdList.Contains(surface)) { fullLcdList.Add(surface); mappedCount++; }
                }
            }
        }
    }

    // Terminal Diagnostic Echoes
    Echo($"Controller: {cockpit.CustomName}");
    Echo($"Active Mode: {_currentMode}");
    Echo($"Active Displays Mapped: {mappedCount}");
    Echo($"  - Full Displays: {fullLcdList.Count}");
    Echo($"  - Graphic Displays: {graphicLcdList.Count}");
    Echo($"  - Data Displays: {dataLcdList.Count}");

    if (mappedCount == 0)
    {
        Echo("\n[NO SCREENS FOUND]");
        Echo("Add SCREEN_1=LIFT:DATA to Cockpit CustomData or tag LCD with [LiftDisplay]");
        return;
    }

    // 8. Render Screen Lists
    foreach (var surface in fullLcdList)
    {
        DrawGravityToleranceDisplay(
            surface, totalMass, totalUpwardThrustCurr, totalUpwardThrustMax, 
            maxGCurr, maxGStatic, gHydroCurr, gAtmoCurr, gIonCurr,
            currentSeaLevelAlt, currentSurfaceAlt,
            convAltSLEarthCurr, convAltAglEarthCurr, convAltSLPertamCurr, convAltAglPertamCurr,
            convAltSLEarthMax, convAltAglEarthMax, convAltSLPertamMax, convAltAglPertamMax,
            maxCargo1GCurr, maxCargoPertamCurr, maxCargo1GStatic, maxCargoPertamStatic
        );
    }

    foreach (var surface in graphicLcdList)
    {
        DrawHorizontalGraphicDisplay(
            surface, maxGCurr, maxGStatic, gHydroCurr, gAtmoCurr, gIonCurr
        );
    }

    foreach (var surface in dataLcdList)
    {
        DrawCondensedDataDisplay(
            surface, totalMass, totalUpwardThrustCurr,
            currentSeaLevelAlt, currentSurfaceAlt, maxCargo1GCurr, maxCargoPertamCurr
        );
    }
}

// =====================================================================
// FULL DISPLAY LAYOUT
// =====================================================================
private void DrawGravityToleranceDisplay(
    IMyTextSurface surface, double massKg, double thrustNCurr, double thrustNMax,
    double maxGCurr, double maxGStatic, double gHydroCurr, double gAtmoCurr, double gIonCurr, 
    double altSL, double altAGL,
    double convAltSLEarthCurr, double convAltAglEarthCurr, double convAltSLPertamCurr, double convAltAglPertamCurr,
    double convAltSLEarthMax, double convAltAglEarthMax, double convAltSLPertamMax, double convAltAglPertamMax,
    double cargo1GCurr, double cargoPertamCurr, double cargo1GStatic, double cargoPertamStatic)
{
    surface.ContentType = VRage.Game.GUI.TextPanel.ContentType.SCRIPT;
    surface.Script = "";
    surface.ScriptBackgroundColor = Color.Black;

    Vector2 size = surface.SurfaceSize;
    Vector2 viewportOffset = (surface.TextureSize - size) / 2f;

    using (var frame = surface.DrawFrame())
    {
        frame.Add(new MySprite(SpriteType.TEXTURE, "SquareSimple", viewportOffset + (size / 2f), size, Color.Black));

        Color bgBarColor       = new Color(20, 22, 25);
        Color lineColor        = new Color(200, 200, 200, 180);
        Color textColor        = Color.White;
        Color altBarBgColor    = new Color(15, 35, 45);   
        Color convergenceColor = Color.Yellow;            
        Color shipAltPipColor  = Color.Cyan;              
        Color pertamPipColor   = new Color(230, 140, 30);

        Color colorHydro = new Color(230, 140, 30);  
        Color colorAtmo  = new Color(30, 160, 230);  
        Color colorIon   = new Color(170, 70, 230);  

        Color barColorCurr = Color.Red;
        string statusTextCurr = "LOW LIFT";
        if (maxGCurr >= 1.2) { barColorCurr = Color.Green; statusTextCurr = "CLEAR"; }
        else if (maxGCurr >= 1.0) { barColorCurr = Color.Yellow; statusTextCurr = "CRITICAL"; }

        DrawText(frame, viewportOffset + new Vector2(size.X * 0.5f, size.Y * 0.04f), 
                 $"GRAVITY TOLERANCE [{_currentMode}]", 0.75f * (size.X / 512f), Color.Cyan, TextAlignment.CENTER);

        float startX = size.X * 0.02f;           
        float infoX1 = size.X * 0.68f;           
        float infoX2 = size.X * 0.96f;           

        float barHeight = size.Y * 0.65f;
        float barTopY = viewportOffset.Y + size.Y * 0.20f;
        float barBottomY = barTopY + barHeight;

        float altBarWidth     = size.X * 0.045f; 
        float stackedBarWidth = size.X * 0.085f;
        float totalBarWidth   = size.X * 0.085f;
        float combinedWidth   = altBarWidth + stackedBarWidth + totalBarWidth;

        Vector2 altCenter     = viewportOffset + new Vector2(startX + (altBarWidth / 2f), barTopY + (barHeight / 2f));
        Vector2 stackedCenter = viewportOffset + new Vector2(startX + altBarWidth + (stackedBarWidth / 2f), barTopY + (barHeight / 2f));
        Vector2 totalCenter   = viewportOffset + new Vector2(startX + altBarWidth + stackedBarWidth + (totalBarWidth / 2f), barTopY + (barHeight / 2f));

        float headerY = barTopY - (18f * (size.Y / 512f));
        float headerScale = 0.32f * (size.X / 512f);
        DrawText(frame, viewportOffset + new Vector2(altCenter.X, headerY), "ALT", headerScale, Color.Cyan, TextAlignment.CENTER);
        DrawText(frame, viewportOffset + new Vector2(stackedCenter.X, headerY), "THRUSTER", headerScale, Color.Gray, TextAlignment.CENTER);
        DrawText(frame, viewportOffset + new Vector2(totalCenter.X, headerY), "GRAVITY", headerScale, Color.Gray, TextAlignment.CENTER);

        Vector2 jointBgCenter = viewportOffset + new Vector2(startX + (combinedWidth / 2f), barTopY + (barHeight / 2f));
        frame.Add(new MySprite(SpriteType.TEXTURE, "SquareSimple", jointBgCenter, new Vector2(combinedWidth, barHeight), bgBarColor));

        frame.Add(new MySprite(SpriteType.TEXTURE, "SquareSimple", altCenter, new Vector2(altBarWidth - 2, barHeight), altBarBgColor));

        if (convAltAglPertamMax >= 0 && convAltAglPertamMax < MAX_ALT_SCALE)
        {
            float convRatioPertam = MathHelper.Clamp((float)(convAltAglPertamMax / MAX_ALT_SCALE), 0f, 1f);
            float convY = barBottomY - (convRatioPertam * barHeight);
            Vector2 pipPos = new Vector2(altCenter.X, convY);
            frame.Add(new MySprite(SpriteType.TEXTURE, "SquareSimple", pipPos, new Vector2(altBarWidth + 2, 2), pertamPipColor));
        }

        if (convAltAglEarthMax >= 0 && convAltAglEarthMax < MAX_ALT_SCALE)
        {
            float convRatioEarth = MathHelper.Clamp((float)(convAltAglEarthMax / MAX_ALT_SCALE), 0f, 1f);
            float convY = barBottomY - (convRatioEarth * barHeight);
            Vector2 pipPos = new Vector2(altCenter.X, convY);
            frame.Add(new MySprite(SpriteType.TEXTURE, "SquareSimple", pipPos, new Vector2(altBarWidth + 2, 3), Color.Cyan));
        }

        if (convAltAglEarthCurr >= 0 && convAltAglEarthCurr < MAX_ALT_SCALE)
        {
            float convRatio = MathHelper.Clamp((float)(convAltAglEarthCurr / MAX_ALT_SCALE), 0f, 1f);
            float convY = barBottomY - (convRatio * barHeight);
            Vector2 convPipPos = new Vector2(altCenter.X, convY);
            frame.Add(new MySprite(SpriteType.TEXTURE, "SquareSimple", convPipPos, new Vector2(altBarWidth + 2, 3), convergenceColor));
        }

        float shipAltRatio = MathHelper.Clamp((float)(altAGL / MAX_ALT_SCALE), 0f, 1f);
        float shipAltY = barBottomY - (shipAltRatio * barHeight);
        Vector2 shipPipPos = new Vector2(altCenter.X, shipAltY);
        frame.Add(new MySprite(SpriteType.TEXTURE, "SquareSimple", shipPipPos, new Vector2(altBarWidth + 4, 4), shipAltPipColor));

        float fillHydroHeight = MathHelper.Clamp((float)(gHydroCurr / MAX_G_SCALE), 0f, 1f) * barHeight;
        float fillAtmoHeight  = MathHelper.Clamp((float)(gAtmoCurr  / MAX_G_SCALE), 0f, 1f - (fillHydroHeight / barHeight)) * barHeight;
        float fillIonHeight   = MathHelper.Clamp((float)(gIonCurr   / MAX_G_SCALE), 0f, 1f - ((fillHydroHeight + fillAtmoHeight) / barHeight)) * barHeight;

        float currentY = barBottomY;

        if (fillHydroHeight > 0)
        {
            Vector2 pos = new Vector2(stackedCenter.X, currentY - (fillHydroHeight / 2f));
            frame.Add(new MySprite(SpriteType.TEXTURE, "SquareSimple", pos, new Vector2(stackedBarWidth - 2, fillHydroHeight), colorHydro));
            currentY -= fillHydroHeight;
        }

        if (fillAtmoHeight > 0)
        {
            Vector2 pos = new Vector2(stackedCenter.X, currentY - (fillAtmoHeight / 2f));
            frame.Add(new MySprite(SpriteType.TEXTURE, "SquareSimple", pos, new Vector2(stackedBarWidth - 2, fillAtmoHeight), colorAtmo));
            currentY -= fillAtmoHeight;
        }

        if (fillIonHeight > 0)
        {
            Vector2 pos = new Vector2(stackedCenter.X, currentY - (fillIonHeight / 2f));
            frame.Add(new MySprite(SpriteType.TEXTURE, "SquareSimple", pos, new Vector2(stackedBarWidth - 2, fillIonHeight), colorIon));
        }

        float totalFillRatio = MathHelper.Clamp((float)(maxGCurr / MAX_G_SCALE), 0f, 1f);
        float totalFillHeight = barHeight * totalFillRatio;
        if (totalFillHeight > 0)
        {
            Vector2 totalFillPos = new Vector2(totalCenter.X, barBottomY - (totalFillHeight / 2f));
            frame.Add(new MySprite(SpriteType.TEXTURE, "SquareSimple", totalFillPos, new Vector2(totalBarWidth - 2, totalFillHeight), barColorCurr));
        }

        float[] thresholds = new float[] { 0.25f, 1.0f, 1.2f };
        string[] labels = new string[] { "0.25G (Moon)", "1.00G (Earth)", "1.20G (Pertam)" };

        for (int i = 0; i < thresholds.Length; i++)
        {
            float gVal = thresholds[i];
            float markY = barBottomY - (gVal / MAX_G_SCALE) * barHeight;

            float lineStartX = startX;
            float lineLength = combinedWidth + (6f * (size.X / 512f));
            Vector2 linePos = viewportOffset + new Vector2(lineStartX + (lineLength / 2f), markY);

            frame.Add(new MySprite(SpriteType.TEXTURE, "SquareSimple", linePos, new Vector2(lineLength, 2), lineColor));

            Vector2 labelPos = viewportOffset + new Vector2(startX + combinedWidth + (8f * (size.X / 512f)), markY - (10f * (size.Y / 512f)));
            DrawText(frame, labelPos, labels[i], 0.35f * (size.X / 512f), lineColor, TextAlignment.LEFT);
        }

        float legendY = barBottomY + (10f * (size.Y / 512f));
        float legendScale = 0.50f * (size.X / 512f);
        float spacingOffset = 14f * (size.X / 512f);

        DrawText(frame, viewportOffset + new Vector2(altCenter.X, legendY), "15k", 0.38f * (size.X / 512f), Color.Cyan, TextAlignment.CENTER);
        DrawText(frame, viewportOffset + new Vector2(stackedCenter.X - spacingOffset, legendY), "H", legendScale, colorHydro, TextAlignment.CENTER);
        DrawText(frame, viewportOffset + new Vector2(stackedCenter.X), "A", legendScale, colorAtmo, TextAlignment.CENTER);
        DrawText(frame, viewportOffset + new Vector2(stackedCenter.X + spacingOffset, legendY), "I", legendScale, colorIon, TextAlignment.CENTER);

        float startY = size.Y * 0.11f;
        float spacingY = size.Y * 0.088f;

        float labelScale = 0.38f * (size.X / 512f);
        float valueScale = 0.52f * (size.X / 512f);

        DrawText(frame, viewportOffset + new Vector2(infoX1, startY), "CURRENT", 0.42f * (size.X / 512f), Color.Gray, TextAlignment.RIGHT);
        DrawText(frame, viewportOffset + new Vector2(infoX2, startY), "Max Performance", 0.42f * (size.X / 512f), Color.Cyan, TextAlignment.RIGHT);

        DrawText(frame, viewportOffset + new Vector2(infoX1, startY + spacingY * 0.7f), "SHIP ALT (SL / AGL):", labelScale, Color.Gray, TextAlignment.RIGHT);
        string slStr = FormatAlt(altSL);
        string aglStr = FormatAlt(altAGL);
        DrawText(frame, viewportOffset + new Vector2(infoX1, startY + (spacingY * 0.98f)), $"{slStr} (G: {aglStr})", valueScale, Color.Cyan, TextAlignment.RIGHT);

        DrawText(frame, viewportOffset + new Vector2(infoX1, startY + spacingY * 1.5f), "BREAK EVEN ALT (AGL):", labelScale, Color.Gray, TextAlignment.RIGHT);
        
        string eCurrStr = (convAltSLEarthCurr >= MAX_ALT_SCALE) ? "VAC OK" : ((convAltSLEarthCurr < 0 || convAltAglEarthCurr < 0) ? "N/A" : FormatAlt(convAltAglEarthCurr));
        string pCurrStr = (convAltSLPertamCurr >= MAX_ALT_SCALE) ? "VAC OK" : ((convAltSLPertamCurr < 0 || convAltAglPertamCurr < 0) ? "N/A" : FormatAlt(convAltAglPertamCurr));
        
        string beCurrDisplay;
        if (convAltSLEarthCurr >= MAX_ALT_SCALE && convAltSLPertamCurr >= MAX_ALT_SCALE)
            beCurrDisplay = "VACUUM OK";
        else if ((convAltSLEarthCurr < 0 || convAltAglEarthCurr < 0) && (convAltSLPertamCurr < 0 || convAltAglPertamCurr < 0))
            beCurrDisplay = "INSUFFICIENT";
        else
            beCurrDisplay = $"{eCurrStr} (P: {pCurrStr})";

        Color beCurrColor = (convAltSLEarthCurr >= MAX_ALT_SCALE) ? Color.Green : (((convAltSLEarthCurr < 0 || convAltAglEarthCurr < 0) && (convAltSLPertamCurr < 0 || convAltAglPertamCurr < 0)) ? Color.Red : Color.Yellow);

        string eMaxStr = (convAltSLEarthMax >= MAX_ALT_SCALE) ? "VAC OK" : ((convAltSLEarthMax < 0 || convAltAglEarthMax < 0) ? "N/A" : FormatAlt(convAltAglEarthMax));
        string pMaxStr = (convAltSLPertamMax >= MAX_ALT_SCALE) ? "VAC OK" : ((convAltSLPertamMax < 0 || convAltAglPertamMax < 0) ? "N/A" : FormatAlt(convAltAglPertamMax));
        
        string beStaticDisplay;
        if (convAltSLEarthMax >= MAX_ALT_SCALE && convAltSLPertamMax >= MAX_ALT_SCALE)
            beStaticDisplay = "VACUUM OK";
        else if ((convAltSLEarthMax < 0 || convAltAglEarthMax < 0) && (convAltSLPertamMax < 0 || convAltAglPertamMax < 0))
            beStaticDisplay = "INSUFFICIENT";
        else
            beStaticDisplay = $"{eMaxStr} (P: {pMaxStr})";

        Color beStaticColor = (convAltSLEarthMax >= MAX_ALT_SCALE) ? Color.Green : (((convAltSLEarthMax < 0 || convAltAglEarthMax < 0) && (convAltSLPertamMax < 0 || convAltAglPertamMax < 0)) ? Color.Red : Color.Cyan);

        DrawText(frame, viewportOffset + new Vector2(infoX1, startY + (spacingY * 1.78f)), beCurrDisplay, valueScale, beCurrColor, TextAlignment.RIGHT);
        DrawText(frame, viewportOffset + new Vector2(infoX2, startY + (spacingY * 1.78f)), beStaticDisplay, valueScale, beStaticColor, TextAlignment.RIGHT);

        DrawText(frame, viewportOffset + new Vector2(infoX1, startY + spacingY * 2.3f), "SHIP MASS:", labelScale, Color.Gray, TextAlignment.RIGHT);
        DrawText(frame, viewportOffset + new Vector2(infoX1, startY + (spacingY * 2.58f)), $"{massKg / 1000.0:N1} t", valueScale, textColor, TextAlignment.RIGHT);

        DrawText(frame, viewportOffset + new Vector2(infoX1, startY + spacingY * 3.1f), "MAX CARGO (1G / P):", labelScale, Color.Gray, TextAlignment.RIGHT);
        DrawText(frame, viewportOffset + new Vector2(infoX1, startY + (spacingY * 3.38f)), $"{cargo1GCurr / 1000.0:N0}t ({cargoPertamCurr / 1000.0:N0}t)", valueScale, textColor, TextAlignment.RIGHT);
        DrawText(frame, viewportOffset + new Vector2(infoX2, startY + (spacingY * 3.38f)), $"{cargo1GStatic / 1000.0:N0}t ({cargoPertamStatic / 1000.0:N0}t)", valueScale, Color.Cyan, TextAlignment.RIGHT);

        DrawText(frame, viewportOffset + new Vector2(infoX1, startY + spacingY * 3.9f), "MAX UP THRUST:", labelScale, Color.Gray, TextAlignment.RIGHT);
        DrawText(frame, viewportOffset + new Vector2(infoX1, startY + (spacingY * 4.18f)), $"{thrustNCurr / 1000000.0:F2} MN", valueScale, textColor, TextAlignment.RIGHT);
        DrawText(frame, viewportOffset + new Vector2(infoX2, startY + (spacingY * 4.18f)), $"{thrustNMax / 1000000.0:F2} MN", valueScale, Color.Cyan, TextAlignment.RIGHT);

        DrawText(frame, viewportOffset + new Vector2(infoX1, startY + spacingY * 4.7f), "MAX HOLDABLE G:", labelScale, Color.Gray, TextAlignment.RIGHT);
        DrawText(frame, viewportOffset + new Vector2(infoX1, startY + (spacingY * 5.08f)), $"{maxGCurr:F2} G", 0.85f * (size.X / 512f), barColorCurr, TextAlignment.RIGHT);
        DrawText(frame, viewportOffset + new Vector2(infoX2, startY + (spacingY * 5.08f)), $"{maxGStatic:F2} G", valueScale, Color.Cyan, TextAlignment.RIGHT);

        DrawText(frame, viewportOffset + new Vector2(infoX1, startY + spacingY * 5.75f), $"STATUS: {statusTextCurr}", 0.48f * (size.X / 512f), barColorCurr, TextAlignment.RIGHT);
    }
}

// =====================================================================
// GRAPHIC DISPLAY
// =====================================================================
private void DrawHorizontalGraphicDisplay(
    IMyTextSurface surface, double maxGCurr, double maxGStatic,
    double gHydroCurr, double gAtmoCurr, double gIonCurr)
{
    surface.ContentType = VRage.Game.GUI.TextPanel.ContentType.SCRIPT;
    surface.Script = "";
    surface.ScriptBackgroundColor = Color.Black;

    Vector2 size = surface.SurfaceSize;
    Vector2 viewportOffset = (surface.TextureSize - size) / 2f;

    using (var frame = surface.DrawFrame())
    {
        frame.Add(new MySprite(SpriteType.TEXTURE, "SquareSimple", viewportOffset + (size / 2f), size, Color.Black));

        Color bgBarColor = new Color(20, 22, 25);
        Color lineColor  = new Color(200, 200, 200, 180);
        Color colorHydro = new Color(230, 140, 30);
        Color colorAtmo  = new Color(30, 160, 230);
        Color colorIon   = new Color(170, 70, 230);

        Color barColorCurr = Color.Red;
        string statusTextCurr = "LOW LIFT";
        if (maxGCurr >= 1.2) { barColorCurr = Color.Green; statusTextCurr = "CLEAR"; }
        else if (maxGCurr >= 1.0) { barColorCurr = Color.Yellow; statusTextCurr = "CRITICAL"; }

        float scaleFactor = size.X / 256f;

        DrawText(frame, viewportOffset + new Vector2(size.X * 0.5f, size.Y * 0.04f),
                 $"THRUSTER LIFT ({_currentMode})", 0.55f * scaleFactor, Color.Cyan, TextAlignment.CENTER);

        float barStartX = size.X * 0.08f;
        float barEndX   = size.X * 0.92f;
        float barWidth  = barEndX - barStartX;

        float topBarY = size.Y * 0.3f;
        float barThickness = size.Y * 0.12f;

        Vector2 stackedBgPos = viewportOffset + new Vector2(barStartX + (barWidth / 2f), topBarY);
        frame.Add(new MySprite(SpriteType.TEXTURE, "SquareSimple", stackedBgPos, new Vector2(barWidth, barThickness), bgBarColor));

        float fillHydroW = MathHelper.Clamp((float)(gHydroCurr / MAX_G_SCALE), 0f, 1f) * barWidth;
        float fillAtmoW  = MathHelper.Clamp((float)(gAtmoCurr  / MAX_G_SCALE), 0f, 1f - (fillHydroW / barWidth)) * barWidth;
        float fillIonW   = MathHelper.Clamp((float)(gIonCurr   / MAX_G_SCALE), 0f, 1f - ((fillHydroW + fillAtmoW) / barWidth)) * barWidth;

        float currX = barStartX;

        if (fillHydroW > 0)
        {
            Vector2 pos = viewportOffset + new Vector2(currX + (fillHydroW / 2f), topBarY);
            frame.Add(new MySprite(SpriteType.TEXTURE, "SquareSimple", pos, new Vector2(fillHydroW, barThickness - 2), colorHydro));
            currX += fillHydroW;
        }

        if (fillAtmoW > 0)
        {
            Vector2 pos = viewportOffset + new Vector2(currX + (fillAtmoW / 2f), topBarY);
            frame.Add(new MySprite(SpriteType.TEXTURE, "SquareSimple", pos, new Vector2(fillAtmoW, barThickness - 2), colorAtmo));
            currX += fillAtmoW;
        }

        if (fillIonW > 0)
        {
            Vector2 pos = viewportOffset + new Vector2(currX + (fillIonW / 2f), topBarY);
            frame.Add(new MySprite(SpriteType.TEXTURE, "SquareSimple", pos, new Vector2(fillIonW, barThickness - 2), colorIon));
        }

        float totalBarY = topBarY + barThickness + (6f * scaleFactor);
        Vector2 totalBgPos = viewportOffset + new Vector2(barStartX + (barWidth / 2f), totalBarY);
        frame.Add(new MySprite(SpriteType.TEXTURE, "SquareSimple", totalBgPos, new Vector2(barWidth, barThickness), bgBarColor));

        float totalFillW = MathHelper.Clamp((float)(maxGCurr / MAX_G_SCALE), 0f, 1f) * barWidth;
        if (totalFillW > 0)
        {
            Vector2 pos = viewportOffset + new Vector2(barStartX + (totalFillW / 2f), totalBarY);
            frame.Add(new MySprite(SpriteType.TEXTURE, "SquareSimple", pos, new Vector2(totalFillW, barThickness - 2), barColorCurr));
        }

        float[] thresholds = new float[] { 0.25f, 1.0f, 1.2f };
        string[] labels = new string[] { ".25G", "1.0G", "1.2G" };

        for (int i = 0; i < thresholds.Length; i++)
        {
            float markX = barStartX + (thresholds[i] / MAX_G_SCALE) * barWidth;
            float lineTopY = topBarY - (barThickness / 2f) - 2f;
            float lineLen  = (totalBarY + (barThickness / 2f)) - lineTopY + 2f;

            Vector2 linePos = viewportOffset + new Vector2(markX, lineTopY + (lineLen / 2f));
            frame.Add(new MySprite(SpriteType.TEXTURE, "SquareSimple", linePos, new Vector2(2, lineLen), lineColor));

            Vector2 lblPos = viewportOffset + new Vector2(markX, lineTopY - (10f * scaleFactor));
            DrawText(frame, lblPos, labels[i], 0.35f * scaleFactor, lineColor, TextAlignment.CENTER);
        }

        float bottomCenterY = size.Y * 0.62f;

        DrawText(frame, viewportOffset + new Vector2(size.X * 0.5f, bottomCenterY),
                 "MAX HOLDABLE G", 0.45f * scaleFactor, Color.Gray, TextAlignment.CENTER);

        DrawText(frame, viewportOffset + new Vector2(size.X * 0.5f, bottomCenterY + (16f * scaleFactor)),
                 $"{maxGCurr:F2} G", 0.95f * scaleFactor, barColorCurr, TextAlignment.CENTER);

        DrawText(frame, viewportOffset + new Vector2(size.X * 0.5f, bottomCenterY + (46f * scaleFactor)),
                 $"STATUS: {statusTextCurr}", 0.50f * scaleFactor, barColorCurr, TextAlignment.CENTER);

        DrawText(frame, viewportOffset + new Vector2(size.X * 0.5f, bottomCenterY + (64f * scaleFactor)),
                 $"MAX PERF: {maxGStatic:F2} G", 0.40f * scaleFactor, Color.Cyan, TextAlignment.CENTER);
    }
}

// =====================================================================
// DATA DISPLAY
// =====================================================================
private void DrawCondensedDataDisplay(
    IMyTextSurface surface, double massKg, double thrustNCurr,
    double altSL, double altAGL,
    double cargo1GCurr, double cargoPertamCurr)
{
    surface.ContentType = VRage.Game.GUI.TextPanel.ContentType.SCRIPT;
    surface.Script = "";
    surface.ScriptBackgroundColor = Color.Black;

    Vector2 size = surface.SurfaceSize;
    Vector2 viewportOffset = (surface.TextureSize - size) / 2f;

    using (var frame = surface.DrawFrame())
    {
        frame.Add(new MySprite(SpriteType.TEXTURE, "SquareSimple", viewportOffset + (size / 2f), size, Color.Black));

        float scaleFactor = size.X / 256f;
        
        float leftX  = size.X * 0.015f;
        float rightX = size.X * 0.985f;
        float startY = size.Y * 0.04f;
        float lineSpacing = size.Y * 0.23f;

        float labelScale = 0.88f * scaleFactor;
        float valueScale = 0.95f * scaleFactor;

        float y = startY;

        // 1. SHIP ALTITUDE (SL / AGL)
        string slStr = FormatAlt(altSL);
        string aglStr = FormatAlt(altAGL);
        DrawText(frame, viewportOffset + new Vector2(leftX, y), "ALT:", labelScale, Color.Gray, TextAlignment.LEFT);
        DrawText(frame, viewportOffset + new Vector2(rightX, y), $"{slStr} ({aglStr})", valueScale, Color.Cyan, TextAlignment.RIGHT);

        // 2. SHIP MASS
        y += lineSpacing;
        DrawText(frame, viewportOffset + new Vector2(leftX, y), "MASS:", labelScale, Color.Gray, TextAlignment.LEFT);
        DrawText(frame, viewportOffset + new Vector2(rightX, y), $"{massKg / 1000.0:N1} t", valueScale, Color.White, TextAlignment.RIGHT);

        // 3. MAX CARGO MASS
        y += lineSpacing;
        DrawText(frame, viewportOffset + new Vector2(leftX, y), "CARGO:", labelScale, Color.Gray, TextAlignment.LEFT);
        DrawText(frame, viewportOffset + new Vector2(rightX, y), $"{cargo1GCurr / 1000.0:N0}t ({cargoPertamCurr / 1000.0:N0}t)", valueScale, Color.White, TextAlignment.RIGHT);

        // 4. MAX UP THRUST
        y += lineSpacing;
        DrawText(frame, viewportOffset + new Vector2(leftX, y), "UP THRUST:", labelScale, Color.Gray, TextAlignment.LEFT);
        DrawText(frame, viewportOffset + new Vector2(rightX, y), $"{thrustNCurr / 1000000.0:F2} MN", valueScale, Color.White, TextAlignment.RIGHT);
    }
}

private string FormatAlt(double meters)
{
    if (meters < 0) return "BELOW GND";
    if (meters >= 1000.0) return $"{meters / 1000.0:N2}km";
    return $"{meters:F0}m";
}

private void DrawText(MySpriteDrawFrame frame, Vector2 position, string text, float scale, Color color, TextAlignment alignment)
{
    var sprite = MySprite.CreateText(text, "Debug", color, scale, alignment);
    position.Y = (float)Math.Round(position.Y);
    position.X = (float)Math.Round(position.X);
    sprite.Position = position;
    frame.Add(sprite);
}