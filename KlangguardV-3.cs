// === CONFIGURATION ===
string NOM_ECRAN = "LCD Poids";       // Nom de l'écran LCD externe (optionnel)
string NOM_ALARME = "Alarme Klang";   // Nom du Sound Block
string NOM_GYRO = "Gyro Alerte";      // Nom du gyrophare d'alerte
string GROUPE_H2_SECOURS = "Reserve H2 Secours"; // Nom exact de ton groupe de secours
double SEUIL_ALERTE = 90.0;           // Seuil de sécurité poids (en %)
double SEUIL_CARGO_BIP = 95.0;        // Seuil du bip sonore de soute pleine (en %)
int NUMERO_ECRAN_COCKPIT = 0;         // 0 = 1er écran, 1 = 2e écran (mets 99 pour désactiver)
double FORCE_ALIGNEMENT = 0.8;        // Réactivité des gyroscopes (0.5 = très doux, 1.2 = ferme)
bool AFFICHER_DETAIL_CARGO = true;    // true = affiche la liste des minerais/objets en kg

bool alarmeActive = false;
bool alerteCargoJouee = false;
bool horizonActif = false;
int compteurAffichage = 0;

public Program()
{
    Runtime.UpdateFrequency = UpdateFrequency.Update10;
}

public void Main(string argument, UpdateType updateSource)
{
    if (!string.IsNullOrEmpty(argument))
    {
        string arg = argument.Trim().ToUpper();
        if (arg == "HORIZON")
        {
            horizonActif = !horizonActif;
            if (!horizonActif) LibererGyroscopes();
        }
        else if (arg == "HORIZON_ON")
        {
            horizonActif = true;
        }
        else if (arg == "HORIZON_OFF")
        {
            horizonActif = false;
            LibererGyroscopes();
        }
    }

    List<IMyShipController> controleurs = new List<IMyShipController>();
    GridTerminalSystem.GetBlocksOfType(controleurs, c => c.IsSameConstructAs(Me));

    if (controleurs.Count == 0)
    {
        Echo("ERREUR : Aucun cockpit trouve !");
        return;
    }

    IMyShipController cockpit = controleurs.First();
    foreach (var c in controleurs)
    {
        if (c is IMyCockpit) { cockpit = c; break; }
    }

    Vector3D graviteVec = cockpit.GetNaturalGravity();
    double gravite = graviteVec.Length();

    if (horizonActif && gravite > 0.1)
    {
        AlignerHorizon(cockpit, graviteVec);
    }

    compteurAffichage++;
    if (compteurAffichage < 10 && string.IsNullOrEmpty(argument)) return;
    compteurAffichage = 0;

    MyShipMass masses = cockpit.CalculateShipMass();
    double masseTotale = masses.TotalMass;

    List<IMyThrust> propulseurs = new List<IMyThrust>();
    GridTerminalSystem.GetBlocksOfType(propulseurs, p => p.IsSameConstructAs(Me));

    double pousseeHaut = 0;
    foreach (var prop in propulseurs)
    {
        if (prop.IsWorking && prop.WorldMatrix.Backward == cockpit.WorldMatrix.Up)
        {
            pousseeHaut += prop.MaxEffectiveThrust;
        }
    }

    double masseMaxSupportable = (gravite > 0.1) ? (pousseeHaut / gravite) : 0;
    double chargePct = (masseMaxSupportable > 0) ? (masseTotale / masseMaxSupportable) * 100.0 : 0;
    bool enSurcharge = (gravite > 0.1 && masseMaxSupportable > 0 && chargePct >= SEUIL_ALERTE);

    List<IMyGasTank> tousTanks = new List<IMyGasTank>();
    GridTerminalSystem.GetBlocksOfType(tousTanks, t => t.IsSameConstructAs(Me) && t.BlockDefinition.SubtypeId.Contains("Hydrogen"));

    List<IMyTerminalBlock> groupeSecours = new List<IMyTerminalBlock>();
    var grp = GridTerminalSystem.GetBlockGroupWithName(GROUPE_H2_SECOURS);
    if (grp != null) grp.GetBlocks(groupeSecours);

    double h2PrincActuel = 0, h2PrincMax = 0;
    double h2SecActuel = 0, h2SecMax = 0;
    bool secoursActif = false;

    foreach (var tank in tousTanks)
    {
        if (groupeSecours.Contains(tank))
        {
            h2SecActuel += tank.Capacity * tank.FilledRatio;
            h2SecMax += tank.Capacity;
            if (!tank.Stockpile) secoursActif = true;
        }
        else
        {
            h2PrincActuel += tank.Capacity * tank.FilledRatio;
            h2PrincMax += tank.Capacity;
        }
    }

    double pctH2Princ = h2PrincMax > 0 ? (h2PrincActuel / h2PrincMax) * 100.0 : 0;
    double pctH2Sec = h2SecMax > 0 ? (h2SecActuel / h2SecMax) * 100.0 : 0;

    // === SCAN CONTENEURS & DRILLS ===
    double volActuel = 0, volMax = 0;
    Dictionary<string, double> inventaireGlobal = new Dictionary<string, double>();

    List<IMyCargoContainer> conteneurs = new List<IMyCargoContainer>();
    GridTerminalSystem.GetBlocksOfType(conteneurs, c => c.IsSameConstructAs(Me));
    foreach (var c in conteneurs)
    {
        ScannerInventaire(c.GetInventory(0), ref volActuel, ref volMax, inventaireGlobal);
    }

    List<IMyShipDrill> foreuses = new List<IMyShipDrill>();
    GridTerminalSystem.GetBlocksOfType(foreuses, f => f.IsSameConstructAs(Me));
    foreach (var f in foreuses)
    {
        ScannerInventaire(f.GetInventory(0), ref volActuel, ref volMax, inventaireGlobal);
    }

    double pctCargo = volMax > 0 ? (volActuel / volMax) * 100.0 : 0;

    // === BIP SONORE SOUS 95% DE CARGAISON ===
    if (pctCargo >= SEUIL_CARGO_BIP && !alerteCargoJouee)
    {
        alerteCargoJouee = true;
        IMySoundBlock son = GridTerminalSystem.GetBlockWithName(NOM_ALARME) as IMySoundBlock;
        if (son != null && !alarmeActive)
        {
            son.Volume = 0.8f;
            son.Range = 30f;
            son.LoopPeriod = 1f;
            son.Play();
        }
    }
    else if (pctCargo < (SEUIL_CARGO_BIP - 5.0))
    {
        alerteCargoJouee = false;
    }

    GererSecurite(enSurcharge, propulseurs, foreuses);

    string etatSec = secoursActif ? "ACT" : "LCK";
    string etatHor = horizonActif ? "ON" : "OFF";
    string texte = "PDS " + CreerJauge(chargePct, 8) + " " + chargePct.ToString("0") + "%\n"
                 + "STO " + CreerJauge(pctCargo, 8) + " " + pctCargo.ToString("0") + "%\n"
                 + "H2  " + CreerJauge(pctH2Princ, 8) + " " + pctH2Princ.ToString("0") + "%\n"
                 + "SEC " + CreerJauge(pctH2Sec, 8) + " " + pctH2Sec.ToString("0") + "% (" + etatSec + ")\n"
                 + "HORIZON: " + etatHor;

    if (enSurcharge)
    {
        texte += "\n!! SURCHARGE !!";
    }
    else if (pctCargo >= SEUIL_CARGO_BIP)
    {
        texte += "\n!! SOUTE PLEINE !!";
    }

    if (AFFICHER_DETAIL_CARGO && inventaireGlobal.Count > 0)
    {
        texte += "\n--- CARGAISON ---";
        foreach (var item in inventaireGlobal.OrderByDescending(x => x.Value))
        {
            texte += "\n" + item.Key + ": " + item.Value.ToString("0") + " kg";
        }
    }

    Echo(texte);

    VRageMath.Color couleurTexte = VRageMath.Color.Green;
    if (enSurcharge || pctH2Princ < 10.0) couleurTexte = VRageMath.Color.Red;
    else if (chargePct >= 75.0 || pctH2Princ < 25.0 || pctCargo >= SEUIL_CARGO_BIP) couleurTexte = VRageMath.Color.Orange;

    IMyTextSurfaceProvider fournisseurEcran = cockpit as IMyTextSurfaceProvider;
    if (fournisseurEcran != null && fournisseurEcran.SurfaceCount > NUMERO_ECRAN_COCKPIT)
    {
        IMyTextSurface ecranCockpit = fournisseurEcran.GetSurface(NUMERO_ECRAN_COCKPIT);
        ecranCockpit.ContentType = VRage.Game.GUI.TextPanel.ContentType.TEXT_AND_IMAGE;
        ecranCockpit.Font = "Monospace";
        ecranCockpit.FontSize = 0.50f;
        ecranCockpit.TextPadding = 2f;
        ecranCockpit.FontColor = couleurTexte;
        ecranCockpit.WriteText(texte);
    }

    IMyTextPanel lcd = GridTerminalSystem.GetBlockWithName(NOM_ECRAN) as IMyTextPanel;
    if (lcd != null)
    {
        lcd.ContentType = VRage.Game.GUI.TextPanel.ContentType.TEXT_AND_IMAGE;
        lcd.Font = "Monospace";
        lcd.FontSize = 0.85f;
        lcd.FontColor = couleurTexte;
        lcd.WriteText(texte);
    }
}

void ScannerInventaire(IMyInventory inv, ref double volActuel, ref double volMax, Dictionary<string, double> dico)
{
    if (inv == null) return;
    volActuel += (double)inv.CurrentVolume;
    volMax += (double)inv.MaxVolume;

    if (!AFFICHER_DETAIL_CARGO) return;

    List<MyInventoryItem> items = new List<MyInventoryItem>();
    inv.GetItems(items);
    foreach (var item in items)
    {
        string nom = item.Type.SubtypeId;
        double qte = (double)item.Amount;
        if (dico.ContainsKey(nom)) dico[nom] += qte;
        else dico[nom] = qte;
    }
}

void AlignerHorizon(IMyShipController cockpit, Vector3D graviteVec)
{
    Vector3D basCible = Vector3D.Normalize(graviteVec);
    Vector3D basVaisseau = cockpit.WorldMatrix.Down;
    Vector3D axeErreur = Vector3D.Cross(basVaisseau, basCible);

    float lacetManuel = cockpit.RotationIndicator.Y * 0.03f;

    List<IMyGyro> gyros = new List<IMyGyro>();
    GridTerminalSystem.GetBlocksOfType(gyros, g => g.IsSameConstructAs(Me));

    foreach (var g in gyros)
    {
        if (!g.IsWorking) continue;
        
        MatrixD matGyro = g.WorldMatrix.GetOrientation();
        Vector3D cmdLocale = Vector3D.TransformNormal(axeErreur * FORCE_ALIGNEMENT, MatrixD.Transpose(matGyro));
        Vector3D lacetLocal = Vector3D.TransformNormal(cockpit.WorldMatrix.Down * lacetManuel, MatrixD.Transpose(matGyro));

        g.GyroOverride = true;
        g.Pitch = (float)(-cmdLocale.X - lacetLocal.X);
        g.Yaw   = (float)(-cmdLocale.Y - lacetLocal.Y);
        g.Roll  = (float)(-cmdLocale.Z - lacetLocal.Z);
    }
}

void LibererGyroscopes()
{
    List<IMyGyro> gyros = new List<IMyGyro>();
    GridTerminalSystem.GetBlocksOfType(gyros, g => g.IsSameConstructAs(Me));
    foreach (var g in gyros)
    {
        g.GyroOverride = false;
        g.Pitch = 0f;
        g.Yaw = 0f;
        g.Roll = 0f;
    }
}

string CreerJauge(double pourcentage, int totalBarres)
{
    double pctBorne = Math.Max(0, Math.Min(100, pourcentage));
    int barresPleines = (int)Math.Round((pctBorne / 100.0) * totalBarres);
    return "(" + new string('█', barresPleines) + new string('░', totalBarres - barresPleines) + ")";
}

void GererSecurite(bool activer, List<IMyThrust> propulseurs, List<IMyShipDrill> foreuses)
{
    IMySoundBlock son = GridTerminalSystem.GetBlockWithName(NOM_ALARME) as IMySoundBlock;
    IMyLightingBlock gyro = GridTerminalSystem.GetBlockWithName(NOM_GYRO) as IMyLightingBlock;

    if (activer)
    {
        foreach (var f in foreuses) f.Enabled = false;
        foreach (var prop in propulseurs) prop.Enabled = true;

        if (!alarmeActive)
        {
            alarmeActive = true;
            if (son != null)
            {
                son.Volume = 1.0f;
                son.Range = 50f;
                son.LoopPeriod = 10f;
                son.Play();
            }
            if (gyro != null)
            {
                gyro.Color = VRageMath.Color.Red;
                gyro.BlinkIntervalSeconds = 0.5f;
                gyro.BlinkLength = 50f;
                gyro.Enabled = true;
            }
        }
    }
    else if (alarmeActive)
    {
        alarmeActive = false;
        if (son != null) son.Stop();
        if (gyro != null) gyro.Enabled = false;
    }
}
