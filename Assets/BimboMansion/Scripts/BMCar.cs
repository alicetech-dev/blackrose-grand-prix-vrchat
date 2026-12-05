// BIMBOLAND 2049 — auto de fórmula (UdonSharp). Física propia por raycast: lo más importante del juego.
// Raíz del auto: Rigidbody + VRCObjectSync + VRCStation + este script (sync Continuous). Dueño = quien maneja.
//  · Suspensión por rueda (resorte + amortiguador + barra estabilizadora), neumático con curva de deriva (Pacejka simple)
//    y círculo de fricción, carga aerodinámica ∝ v², resistencia ∝ v², dirección que se acorta con la velocidad.
//  · Asistencias (se apagan desde el panel): control de tracción/ABS (prioriza el agarre lateral), contravolante suave
//    y control de guiñada.
//  · Cámara: cockpit con horizonte fijo (sin balanceo, no marea) o tercera persona. El asiento se mueve, no la cabeza.
//  · Carrera: vueltas con CP_00..11, DRS por zonas, gasolina (como carrera.js), daño leve, boxes y respawn.
// CONTROLES  VR: gatillo der. = acelerar · gatillo izq. = frenar/reversa · stick izq. = dirección · A (saltar) toque = DRS,
//                mantener 1,2 s = bajarse · grip der. = cambiar cámara · grip izq. mantener 1 s = volver a la pista
//            PC: W/S o flechas · A/D · Espacio toque = DRS, mantener = bajarse · C = cámara · R = volver a la pista
//  · COHETE BLACKROSE (caja "?" en el piso, pedido 2026-11-10: "el auto con propulsores de metano"): al pasar por una caja
//    se carga un cohete. Se dispara con stick der. arriba / E (o A fuera de zona DRS). Durante `rocketTime` s:
//      1) empuje de cohete de metano (no depende del agarre: sigue acelerando aunque las ruedas patinen),
//      2) succión al piso con ventilador: carga constante desde 0 km/h (agarre aunque vaya lento),
//      3) propulsores laterales de giro: el volante manda torque directo de guiñada (gira en el lugar / derrapes).
//      4) SALTO AUTOMÁTICO (pedido 2026-11-12): con el cohete encendido, volver a apretar el mismo botón (stick der. ↑ / E /
//         toque de saltar). La IA del auto toma el control: salta con el metano por encima de semáforos, tráfico u
//         obstáculos, da un giro de 360° en horizontal dejando una estela de vapor y cae con gracia más adelante.
//         La piloto solo ve girar el mundo; recupera el volante un instante antes de tocar el piso. Una vez por carga.
using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using VRC.Udon.Common;
using TMPro;

[UdonBehaviourSyncMode(BehaviourSyncMode.Continuous)]
public class BMCar : UdonSharpBehaviour
{
    [Header("Identidad")]
    public string dollName = "Vale Gloss";
    public int slot;

    [Header("Referencias")]
    public BMTrack track;
    public BMRace race;
    public VRCStation station;
    public Transform seat;                  // stationEnterPlayerLocation
    public Transform[] wheels;              // FL, FR, RL, RR (visuales)
    public Transform steeringWheel, rearFlap;
    public AudioSource engine, fx;
    public AudioClip hitClip, drsClip;
    public ParticleSystem sparks;
    public TextMeshPro dash;
    public Transform dashT;                 // transform del tablero (TMP.transform no está expuesto a Udon)

    [Header("Ajuste (fórmula 2049)")]
    public float mass = 720f;
    public float power = 380000f;            // W
    public float maxTractive = 9500f;        // N (dos ruedas traseras)
    public float brakeMax = 30000f;          // N
    // aerodinámica (2026-11-09: "que a medida que acelera el aire presione hacia abajo según la inclinación de los alerones")
    // carga de cada alerón = kWing · sen(2·ángulo) · v² (máxima a 45°), más el fondo plano (efecto suelo) = kFloor · v².
    // El arrastre crece con la carga (arrastre inducido). El DRS aplana el alerón trasero a drsRearDeg.
    public float frontWingDeg = 14f, rearWingDeg = 18f, drsRearDeg = 4f;
    public float kWing = 5.5f, kFloor = 1.8f;
    public float cDragBase = 0.95f, cDragInduced = 0.12f;
    public float mu = 2.0f, muOff = 0.8f;
    public float springK = 88000f, damperC = 6400f, restLen = 0.22f, antiRoll = 19000f;   // más dura: aguanta ~3 g de carga aerodinámica sin tocar fondo
    public float wheelbase = 3.4f;
    public float pitLimit = 12f;
    public float fuelPerMeter = 0.00040f;    // pista de 1357 m: ~2 vueltas por tanque (1 parada en 3 vueltas)
    public float fuelMass = 110f;            // kg de nafta con el tanque lleno: el peso cambia la aceleración y la frenada
    public bool assists = true;
    public bool showLine = true;             // trazada ideal verde/roja (L en PC)

    [Header("Livery, número y nick (selector en el garaje)")]
    public BMLivery liveryCtl;
    public Material liveryMat;               // material propio de la carrocería (BM_CarLivery)
    public TextMeshPro[] numberTexts;        // número grande (trompa, alerón)
    public TextMeshPro[] nickTexts;          // número + nick a los costados
    [Header("Cabina: los ojos quedan acá (local del auto); el asiento se calibra solo al subir")]
    public Vector3 eyeTarget = new Vector3(0f, 0.9f, -0.02f);

    [Header("Cohete Blackrose (caja ?)")]
    public float rocketThrust = 11000f;      // N ≈ 1,4 g extra
    public float fanSuction = 11000f;        // N de succión del ventilador (≈ 1,5 veces el peso, a cualquier velocidad)
    public float spinTorque = 16000f;        // N·m de los propulsores de giro
    public float rocketTime = 3.5f;          // s de metano por carga
    public float jumpTime = 1.8f;            // s de vuelo de la maniobra automática
    public float jumpHeight = 6f;            // m sobre la recta entre despegue y aterrizaje
    public float jumpMinDist = 22f, jumpMaxDist = 70f;
    public float jumpRelease = 0.95f;        // fracción del vuelo en la que la piloto recupera el control
    public ParticleSystem vapor;             // estela de vapor de la maniobra
    public ParticleSystem[] flames;          // toberas traseras
    public GameObject fanGlow;               // brillo del ventilador bajo el auto
    public AudioSource rocketSrc;            // loop del cohete
    public AudioClip igniteClip, pickupClip;

    [Header("Prueba automática (solo editor)")]
    public bool autoTest;
    public float testThr, testBrk, testSteer, testRocketAt = -1f, testJumpAt = -1f;
    float testLogAt;

    [Header("Estado sincronizado")]
    [UdonSynced] public float sSteer;
    [UdonSynced] public float sThrottle;
    [UdonSynced] public bool sDrs;
    [UdonSynced] public bool occupied;
    [UdonSynced] public float fuel = 1f;
    [UdonSynced] public float damage;
    [UdonSynced] public int lap;
    [UdonSynced] public int nextCp;
    [UdonSynced] public int lapStartMs;
    [UdonSynced] public float lastLap;
    [UdonSynced] public float bestLap;
    [UdonSynced] public int finishMs;
    [UdonSynced] public float progress;      // vueltas + fracción, para las posiciones
    [UdonSynced] public bool hasRocket;      // tiene una carga de la caja
    [UdonSynced] public bool sRocket;        // cohete encendido (todas ven las llamas)
    [UdonSynced] public bool bot;            // lo maneja la IA (rival para jugar sola); la clienta master es su dueña
    public bool isLocalDrive;                // la jugadora local está al volante (para el mapa/HUD)
    public bool thirdPerson;                 // cámara fuera del cockpit (el mapa HUD solo se muestra así)

    // ---- local ----
    Rigidbody rb;
    Vector3[] wLocal = new Vector3[4];
    float[] radius = new float[4];
    float[] compPrev = new float[4];
    float[] wheelDist = new float[4];
    float[] spin = new float[4];
    float[] load = new float[4];
    float[] grip = new float[4];
    Vector3[] contact = new Vector3[4];
    Vector3[] nrm = new Vector3[4];
    VRC.SDK3.Components.VRCObjectSync objSync;
    float steerAngle, steerIn, thrIn, brkIn, moveH, moveV;
    bool botDrive; float botTimer, botSteerT, botThr, botBrk, botStuck, botLane;
    bool driving, chase, drsAvailable, inPitLane, inPitBox, onTrack;
    float jumpDownAt = -1f, lGripHeld, rGripPrev, offTimer, flipTimer, reverseHold, hudTimer, syncTimer;
    int nearIdx = -1, lastGoodIdx = -1, groundMask;
    Vector3 homePos, chasePos, lastPos;
    Quaternion homeRot;
    VRCPlayerApi local;
    int raceStateSeen = -1;
    bool frozen;
    int lineId = -1;
    bool lineShown;
    float rocketLeft, lookV, lookVPrev, jT, jYaw0, jPitch0;
    bool hopUsed, jumping;
    Vector3 jP0, jP1;
    [UdonSynced] public bool sJump;          // maniobra en curso (todas ven la estela)
    int shownLivery = -1, shownNumber = -1; string shownNick = ""; float nickTimer;
    Vector3 seatAdj; float calibT;
    // rebufo, háptica, ayudas en el tablero y ahorro de CPU de los autos estacionados
    float draft, draftSm, hapT, hintT, lastVisT, speedNow;
    bool wrongWay, vr, anyGroundNow;
    // frenado asistido (para que cualquiera pueda manejar; T en PC lo apaga) y cinemática de presentación
    public bool easy = true;
    float assistBrk; bool cine, tcam; float cineIdx = -1f, cineYaw; Vector3 cinePos;
    Vector3 dashOff; Quaternion dashRot; bool dashOk;     // la pantalla del HUD acompaña al volante
    Collider[] lastCol = new Collider[4];
    bool[] lastAsph = new bool[4];
    bool[] lastSand = new bool[4];

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        rb.mass = mass;
        rb.centerOfMass = new Vector3(0f, 0.24f, -0.12f);
        rb.maxAngularVelocity = 12f;
        for (int i = 0; i < 4; i++)
        {
            wLocal[i] = transform.InverseTransformPoint(wheels[i].position);
            radius[i] = i < 2 ? 0.33f : 0.36f;
            wheelDist[i] = restLen;
        }
        homePos = transform.position; homeRot = transform.rotation; lastPos = homePos;
        if (steeringWheel != null && dashT != null)
        {
            steeringWheel.localRotation = Quaternion.Euler(-20f, 0f, 0f);
            dashOff = steeringWheel.InverseTransformPoint(dashT.position);
            dashRot = Quaternion.Inverse(steeringWheel.rotation) * dashT.rotation; dashOk = true;
        }
        local = Networking.LocalPlayer;
        objSync = (VRC.SDK3.Components.VRCObjectSync)GetComponent(typeof(VRC.SDK3.Components.VRCObjectSync));
        // todo menos jugadoras, UI, espejos e ignore raycast
        groundMask = ~((1 << 2) | (1 << 5) | (1 << 9) | (1 << 10) | (1 << 18) | (1 << 19));
        if (engine != null) { engine.loop = true; engine.volume = 0f; engine.Play(); }
        lineId = VRCShader.PropertyToID("_UdonBMLine");
        if (track != null && track.lapLength > 0f) VRCShader.SetGlobalFloat(VRCShader.PropertyToID("_UdonBMLineLen"), track.lapLength);
        UpdateDash();
    }

    // ------------------------------------------------------------ subir / bajar
    public override void Interact()
    {
        if (occupied || bot) return;
        local.UseAttachedStation();
    }

    public override void OnStationEntered(VRCPlayerApi p)
    {
        if (!p.isLocal) return;
        driving = true; isLocalDrive = true; botDrive = false; bot = false;
        Networking.SetOwner(p, gameObject);
        occupied = true; chase = false; hintT = 14f; vr = p.IsUserInVR();
        seatAdj = Vector3.zero; calibT = 2f;                                      // calibrar la cabina a este avatar
        rb.isKinematic = false; rb.WakeUp();
        if (lapStartMs == 0) nextCp = 0;
        RequestSerialization();
    }

    public override void OnStationExited(VRCPlayerApi p)
    {
        if (!p.isLocal) return;
        if (jumping) { jumping = false; sJump = false; rb.isKinematic = false; }
        driving = false; isLocalDrive = false; thirdPerson = false; occupied = false; tcam = false; thrIn = 0f; brkIn = 0f; steerIn = 0f; sThrottle = 0f; sDrs = false; sRocket = false;
        seat.localPosition = SeatCockpitLocal(); seat.localRotation = Quaternion.identity;
        HideLine();
    }

    void HideLine()
    {
        if (!lineShown) return;
        lineShown = false;
        VRCShader.SetGlobalVector(lineId, Vector4.zero);
    }

    // trazada ideal: el shader necesita dónde está el auto en la vuelta, qué tan rápido va y cuánto puede acelerar
    void PushLine()
    {
        if (!showLine || track == null || track.lapLength <= 0f || nearIdx < 0) { HideLine(); return; }
        float v = Mathf.Max(0f, Vector3.Dot(rb.velocity, transform.forward));
        float m = rb.mass;
        float cd = cDragBase + cDragInduced * (WingK(frontWingDeg) + WingK(sDrs ? drsRearDeg : rearWingDeg));
        float a = (Mathf.Min(maxTractive, power / Mathf.Max(v, 4f)) - cd * v * v - 72f * v) / m;
        float s = track.ArcAt(transform.position, nearIdx);
        VRCShader.SetGlobalVector(lineId, new Vector4(s, v, Mathf.Clamp(a, 0.5f, 14f), 1f));
        lineShown = true;
    }

    public override void OnOwnershipTransferred(VRCPlayerApi p)
    {
        if (!p.isLocal) { driving = false; isLocalDrive = false; botDrive = false; return; }
        if (bot)
        {   // la master anterior se fue: la nueva master sigue manejando a este rival
            botDrive = race != null && race.state == 1;
            if (botDrive) { rb.isKinematic = false; rb.WakeUp(); }
            return;
        }
        if (!driving && occupied)
        {
            occupied = false; sThrottle = 0f; sDrs = false; sRocket = false; hasRocket = false;
            _ParkHome();
        }
    }

    void Haptic(float dur, float amp)
    {
        if (!vr || local == null) return;
        local.PlayHapticEventInHand(VRC_Pickup.PickupHand.Left, dur, amp, 90f);
        local.PlayHapticEventInHand(VRC_Pickup.PickupHand.Right, dur, amp, 90f);
    }

    // cabina normal o cámara T (arriba de la toma de aire, como la TV de la F1)
    Vector3 SeatCockpitLocal() { return new Vector3(0f, 0.30f, 0.15f) + seatAdj + (tcam ? new Vector3(0f, 0.46f, -0.7f) : Vector3.zero); }

    /// La premiación baja a la piloto del auto.
    public void _Eject() { if (driving && station != null && local != null) station.ExitStation(local); }

    // Cada avatar se sienta distinto (altura, piernas, pose): durante unos segundos después de subir se mide dónde quedó la
    // cabeza y se corre el asiento para que los ojos queden en eyeTarget (detrás del volante, debajo del halo).
    void CalibrateSeat(float dt)
    {
        if (calibT <= 0f || chase || tcam || local == null) return;
        calibT -= dt;
        Vector3 head = local.GetTrackingData(VRCPlayerApi.TrackingDataType.Head).position;
        Vector3 hl = transform.InverseTransformPoint(head);
        Vector3 err = eyeTarget - hl;
        float k = 1f - Mathf.Exp(-6f * dt);
        seatAdj.y = Mathf.Clamp(seatAdj.y + err.y * k, -1.6f, 0.6f);
        seatAdj.z = Mathf.Clamp(seatAdj.z + err.z * k, -0.8f, 0.8f);
    }

    // ------------------------------------------------------------ entradas
    public override void InputMoveHorizontal(float value, UdonInputEventArgs args) { moveH = value; }
    public override void InputMoveVertical(float value, UdonInputEventArgs args) { moveV = value; }
    public override void InputLookVertical(float value, UdonInputEventArgs args) { lookV = value; }

    public override void InputJump(bool value, UdonInputEventArgs args)
    {
        if (!driving) return;
        if (value) jumpDownAt = Time.time;
        else
        {
            if (jumpDownAt > 0f && Time.time - jumpDownAt < 0.4f)
            {
                if ((hasRocket || (sRocket && !hopUsed)) && !sDrs && (!drsAvailable || sRocket)) FireRocket(); else ToggleDrs();
            }
            jumpDownAt = -1f;
        }
    }

    void ReadInput(float dt)
    {
        if (autoTest)
        {
            thrIn = testThr; brkIn = testBrk; steerIn = Mathf.MoveTowards(steerIn, testSteer, 6f * dt);
            if (testRocketAt > 0f && Time.timeSinceLevelLoad > testRocketAt) { testRocketAt = -1f; hasRocket = true; FireRocket(); }
            if (testJumpAt > 0f && Time.timeSinceLevelLoad > testJumpAt) { testJumpAt = -1f; FireRocket(); }
            if (Time.timeSinceLevelLoad > testLogAt) { testLogAt = Time.timeSinceLevelLoad + 0.5f; Debug.Log("[BMCar] t=" + Time.timeSinceLevelLoad.ToString("0.0") + " v=" + Mathf.RoundToInt(rb.velocity.magnitude * 3.6f).ToString() + " km/h aero=" + Mathf.RoundToInt(aeroDown / 9.81f).ToString() + " kg cohete=" + sRocket.ToString() + " up=" + transform.up.y.ToString("0.00")); }
            return;
        }
        float thr = Input.GetAxisRaw("Oculus_CrossPlatform_SecondaryIndexTrigger");
        float brk = Input.GetAxisRaw("Oculus_CrossPlatform_PrimaryIndexTrigger");
        if (moveV > 0.1f) thr = Mathf.Max(thr, moveV);
        if (moveV < -0.1f) brk = Mathf.Max(brk, -moveV);
        if (Input.GetKey(KeyCode.UpArrow)) thr = 1f;
        if (Input.GetKey(KeyCode.DownArrow)) brk = 1f;
        float st = moveH;
        if (Input.GetKey(KeyCode.LeftArrow)) st = -1f;
        if (Input.GetKey(KeyCode.RightArrow)) st = 1f;
        thrIn = Mathf.Clamp01(thr); brkIn = Mathf.Clamp01(brk);
        // stick: respuesta un poco más suave en el centro (precisión en recta)
        float shaped = Mathf.Sign(st) * Mathf.Pow(Mathf.Abs(st), 1.4f);
        steerIn = Mathf.MoveTowards(steerIn, shaped, 6f * dt);

        // mantener saltar = bajarse
        if (jumpDownAt > 0f && Time.time - jumpDownAt > 1.2f) { jumpDownAt = -1f; station.ExitStation(local); return; }
        // cámara
        float rg = Input.GetAxisRaw("Oculus_CrossPlatform_SecondaryHandTrigger");
        if ((rg > 0.8f && rGripPrev <= 0.8f) || Input.GetKeyDown(KeyCode.C)) {   // cabina -> cámara T -> tercera persona -> cabina
            if (!chase && !tcam) tcam = true;
            else if (tcam) { tcam = false; chase = true; chasePos = transform.position; }
            else { chase = false; calibT = 1.5f; }
        }
        if (Input.GetKeyDown(KeyCode.H)) calibT = 1.5f;                            // recalibrar la cabina
        rGripPrev = rg;
        // volver a la pista
        float lg = Input.GetAxisRaw("Oculus_CrossPlatform_PrimaryHandTrigger");
        lGripHeld = lg > 0.8f ? lGripHeld + dt : 0f;
        if (lGripHeld > 1f || Input.GetKeyDown(KeyCode.R)) { lGripHeld = 0f; Respawn(); }
        if (Input.GetKeyDown(KeyCode.Q)) ToggleDrs();
        if (Input.GetKeyDown(KeyCode.L)) showLine = !showLine;
        if (Input.GetKeyDown(KeyCode.T)) easy = !easy;
        // cohete: stick derecho arriba o E
        if ((lookV > 0.7f && lookVPrev <= 0.7f) || Input.GetKeyDown(KeyCode.E)) FireRocket();
        lookVPrev = lookV;
    }

    // ------------------------------------------------------------ cohete Blackrose
    /// La caja "?" llama esto en la clienta dueña del auto.
    public void _GiveRocket()
    {
        if (!Networking.IsOwner(gameObject)) return;
        if (fx != null && pickupClip != null) fx.PlayOneShot(pickupClip, 0.7f);
        if (hasRocket || sRocket) return;
        hasRocket = true; Haptic(0.12f, 0.5f);
    }

    void FireRocket()
    {
        if (frozen) return;
        if (sRocket) { if (!hopUsed && !jumping && anyGroundNow) { hopUsed = true; StartJump(); } return; }   // segundo toque = salto automático
        if (!hasRocket) return;
        hasRocket = false; sRocket = true; rocketLeft = rocketTime; hopUsed = false; Haptic(0.3f, 1f);
    }

    void ToggleDrs()
    {
        if (sDrs) { sDrs = false; return; }
        if (!drsAvailable) return;
        sDrs = true;
        if (fx != null && drsClip != null) fx.PlayOneShot(drsClip, 0.6f);
    }

    // ------------------------------------------------------------ rival IA (para jugar sola)
    // La clienta master es dueña de los rivales: ellos corren la física y todas los ven por la sincronización normal.
    public void _BotStart()
    {
        Networking.SetOwner(Networking.LocalPlayer, gameObject);
        bot = true; occupied = true; botDrive = true; easy = false; assistBrk = 0f;
        botLane = ((slot % 5) - 2) * 1.5f; botStuck = 0f; botTimer = 0f;
        raceStateSeen = -1;                       // fuerza el viaje a la grilla en el próximo RaceLogic
        rb.isKinematic = false; rb.WakeUp();
        RequestSerialization();
    }

    /// Terminó la carrera: deja de manejar y, unos segundos después (para que se vea la tabla y el podio), vuelve a su box.
    public void _BotRelease()
    {
        if (!bot) return;
        botDrive = false; thrIn = 0f; brkIn = 0f; sThrottle = 0f; sDrs = false;
        SendCustomEventDelayedSeconds(nameof(_BotPark), 12f);
    }

    public void _BotPark()
    {
        if (!bot || botDrive || !Networking.IsOwner(gameObject)) return;
        if (race != null && race.state == 1) return;   // empezó otra carrera: no lo muevas
        bot = false; occupied = false; easy = true;
        _ParkHome();
    }

    void BotInput(float dt)
    {
        botTimer -= dt;
        if (botTimer <= 0f && track != null && track.pts.Length > 8)
        {
            botTimer = 0.08f;
            int n = track.pts.Length;
            nearIdx = track.Nearest(transform.position, nearIdx);
            float v = Mathf.Max(0f, Vector3.Dot(rb.velocity, transform.forward));
            // dirección: punto de la trazada más adelante (pure pursuit)
            float ld = Mathf.Clamp(7f + v * 0.35f, 9f, 36f);
            int ti = (nearIdx + Mathf.RoundToInt(ld / 4f)) % n;
            Vector3 rgt = new Vector3(track.dirs[ti].z, 0f, -track.dirs[ti].x);
            float lane = Mathf.Min(Mathf.Abs(botLane), track.widths[ti] * 0.5f - 2.5f) * Mathf.Sign(botLane);
            Vector3 to = track.pts[ti] + rgt * lane - transform.position; to.y = 0f;
            Vector3 fw = transform.forward; fw.y = 0f;
            float alpha = Vector3.SignedAngle(fw, to, Vector3.up) * Mathf.Deg2Rad;
            float delta = Mathf.Atan(2f * wheelbase * Mathf.Sin(alpha) / Mathf.Max(to.magnitude, 2f)) * Mathf.Rad2Deg;
            float maxSteer = Mathf.Lerp(24f, 7f, Mathf.Clamp01(v / 60f));
            botSteerT = Mathf.Clamp(delta * 1.15f / maxSteer, -1f, 1f);
            // velocidad: la curva más lenta que viene, con la frenada que alcanza
            float skill = race != null ? race.botSkill : 0.8f;
            float aLat = 26f * skill * skill;
            float vT = 88f * Mathf.Lerp(0.8f, 1f, skill);
            for (int q = 0; q < 7; q++)
            {
                float dist = q == 0 ? 0f : 6f + q * q * 3.2f;
                int i0 = (nearIdx + Mathf.RoundToInt(dist / 4f)) % n, i1 = (i0 + 3) % n;
                float curv = Vector3.Angle(track.dirs[i0], track.dirs[i1]) * Mathf.Deg2Rad / 12f;
                float vSafe = Mathf.Sqrt(aLat / Mathf.Max(curv, 0.0002f));
                float vAllow = Mathf.Sqrt(vSafe * vSafe + 2f * 17f * dist);
                if (vAllow < vT) vT = vAllow;
            }
            if (finishMs != 0) vT = Mathf.Min(vT, 14f);
            float err = vT - v;
            botThr = err > 0f ? Mathf.Clamp01(err * 0.4f + 0.2f) : 0f;
            botBrk = err < -1.5f ? Mathf.Clamp01((-err - 1.5f) * 0.18f) : 0f;
            if (drsAvailable && !sDrs && botBrk < 0.05f && Mathf.Abs(botSteerT) < 0.15f) sDrs = true;
            if (botBrk > 0.2f) sDrs = false;
            if (fuel < 0.25f) fuel = 1f;          // los rivales no paran a cargar nafta
            // atascado (de costado, contra algo): vuelve a la pista
            if (!frozen && v < 1.5f && finishMs == 0) botStuck += 0.08f; else botStuck = 0f;
            if (botStuck > 3.5f) { botStuck = 0f; Respawn(); }
        }
        thrIn = botThr; brkIn = botBrk;
        steerIn = Mathf.MoveTowards(steerIn, botSteerT, 5f * dt);
    }

    // ------------------------------------------------------------ bucle
    void Update()
    {
        float dt = Time.deltaTime;
        bool owner = Networking.IsOwner(gameObject);
        if (autoTest && owner) driving = true;
        if (driving && owner)
        {
            ReadInput(dt); RaceLogic(); PushLine();
            hapT -= dt;
            if (hapT <= 0f)
            {
                hapT = 0.1f;
                if (sRocket) Haptic(0.1f, 0.55f);                                           // el cohete vibra
                else if (anyGroundNow && !onTrack && speedNow > 4f) Haptic(0.1f, 0.3f);     // fuera del asfalto
            }
        }
        else if (botDrive && owner) { BotInput(dt); RaceLogic(); }
        // estacionado y vacío: 1 de cada 20 cuadros alcanza (8 autos en Udon cada cuadro cuestan)
        bool idle = !occupied && !driving && !sRocket && !sJump && Mathf.Abs(remoteSpeed) < 0.05f;
        if (idle && (Time.frameCount + slot) % 20 != 0) return;
        float vdt = Mathf.Min(Time.time - lastVisT, 0.5f); lastVisT = Time.time;
        if (vdt <= 0f) vdt = dt;
        Visuals(vdt, owner);
        Sound(vdt);
        Livery(vdt);
        hudTimer -= vdt;
        if (hudTimer <= 0f) { hudTimer = driving ? 0.1f : 1f; UpdateDash(); }
    }

    public override void PostLateUpdate()
    {
        if (!driving) return;
        float yaw = transform.eulerAngles.y;
        Quaternion flat = Quaternion.Euler(0f, yaw, 0f);
        if (cine && race != null && track != null)
        {   // presentación del circuito: el asiento vuela una vuelta entera por arriba de la pista y baja al auto
            float toGo = (race.startMs - Networking.GetServerTimeInMilliseconds()) / 1000f;
            float k = Mathf.Clamp01(1f - (toGo - 7f) / Mathf.Max(race.introSec, 1f));
            int n = track.pts.Length; float f = cineIdx + k * n; int i0 = Mathf.FloorToInt(f) % n, i1 = (i0 + 1) % n; float fr = f - Mathf.Floor(f);
            float rise = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(k / 0.12f)) * (1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((k - 0.86f) / 0.14f)));
            Vector3 dir = Vector3.Lerp(track.dirs[i0], track.dirs[i1], fr);
            Vector3 p = Vector3.Lerp(track.pts[i0], track.pts[i1], fr) + Vector3.up * (2f + 24f * rise) - dir * 6f;
            float e = 1f - Mathf.Exp(-3.5f * Time.deltaTime);
            cinePos = Vector3.Lerp(cinePos, p, e);
            cineYaw = Mathf.LerpAngle(cineYaw, Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg, e);
            seat.position = cinePos;
            seat.rotation = Quaternion.Euler(vr ? 0f : 16f * rise, cineYaw, 0f);
            return;
        }
        thirdPerson = chase || tcam;
        if (!chase)
        {
            // cockpit estable: sigue la posición del auto pero sin cabeceo ni rolido (no marea en VR)
            CalibrateSeat(Time.deltaTime);
            seat.position = transform.TransformPoint(SeatCockpitLocal());
            seat.rotation = flat;
        }
        else
        {
            Vector3 target = transform.position - (flat * Vector3.forward) * 6.8f + Vector3.up * 1.5f;
            chasePos = Vector3.Lerp(chasePos, target, 1f - Mathf.Exp(-9f * Time.deltaTime));
            seat.position = chasePos;
            seat.rotation = flat;
        }
    }

    void FixedUpdate()
    {
        if (!Networking.IsOwner(gameObject)) return;
        if (!driving && !botDrive && rb.IsSleeping()) return;
        Simulate(Time.fixedDeltaTime);
    }

    // ------------------------------------------------------------ física
    float Tire(float slip)
    {
        // neumático de fórmula: pico de agarre a ~7,5° de deriva y caída suave (antes ~15°: se sentía que patinaba)
        return Mathf.Sin(1.45f * Mathf.Atan(14f * slip));
    }

    float aeroDown;   // N, para el tablero
    float WingK(float deg) { return kWing * Mathf.Sin(2f * deg * Mathf.Deg2Rad); }

    // ------------------------------------------------------------ salto automático (maniobra guionada)
    void StartJump()
    {
        Vector3 f = transform.forward; f.y = 0f; if (f.sqrMagnitude < 0.01f) return; f.Normalize();
        float v = Mathf.Max(Vector3.Dot(rb.velocity, f), 12f);
        float d = Mathf.Clamp(v * jumpTime, jumpMinDist, jumpMaxDist);
        jP0 = rb.position;
        float g0 = GroundY(jP0, jP0.y - 0.3f), off = jP0.y - g0;
        // buscar dónde posarse: piso firme (no techos de autos) y libre de otros autos; probar más lejos y más cerca
        jP1 = jP0 + f * d; bool ok = false;
        for (int k = 0; k < 9 && !ok; k++)
        {
            float dk = d + (k % 2 == 1 ? 1f : -1f) * ((k + 1) / 2) * 6f;
            if (dk < 12f || dk > jumpMaxDist + 18f) continue;
            Vector3 c = jP0 + f * dk; float g = GroundY(c, float.NaN);
            if (float.IsNaN(g)) continue;
            if (CarAt(new Vector3(c.x, g + 1f, c.z), f)) continue;
            jP1 = c; jP1.y = g + off; ok = true;
        }
        if (!ok) return;                                                          // no hay dónde caer: no salta
        jYaw0 = transform.eulerAngles.y; jPitch0 = 0f;
        jT = 0f; jumping = true; sJump = true; rb.isKinematic = true;
        Haptic(0.4f, 1f);
        if (fx != null && igniteClip != null) fx.PlayOneShot(igniteClip, 1f);
        RequestSerialization();
    }

    // altura del piso bajo p (ignora el propio auto); NaN si no hay
    float GroundY(Vector3 p, float fallback)
    {
        var hits = Physics.RaycastAll(p + Vector3.up * 30f, Vector3.down, 80f, ~0, QueryTriggerInteraction.Ignore);
        float best = float.NaN; float bestD = 1e9f;
        for (int i = 0; i < hits.Length; i++)
        {
            if (hits[i].rigidbody != null) continue;                               // autos y cosas móviles no son piso
            if (hits[i].distance < bestD) { bestD = hits[i].distance; best = hits[i].point.y; }
        }
        return float.IsNaN(best) ? fallback : best;
    }

    bool CarAt(Vector3 c, Vector3 f)
    {
        var cols = Physics.OverlapBox(c, new Vector3(1.6f, 0.9f, 3.2f), Quaternion.LookRotation(f), ~0, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < cols.Length; i++) if (cols[i].attachedRigidbody != null && cols[i].attachedRigidbody != rb) return true;
        return false;
    }

    float landT;

    void JumpStep(float dt)
    {
        jT += dt; float u = Mathf.Clamp01(jT / jumpTime);
        if (autoTest && Time.frameCount % 6 == 0) Debug.Log("[BMCar] SALTO u=" + u.ToString("0.00") + " y=" + rb.position.y.ToString("0.00") + " yaw=" + transform.eulerAngles.y.ToString("0") + " d=" + Vector3.Distance(new Vector3(jP0.x, 0, jP0.z), new Vector3(rb.position.x, 0, rb.position.z)).ToString("0.0"));
        float sp = Mathf.Sin(Mathf.PI * u);
        // altura sin²: despega con fuerza creciente y se posa casi sin velocidad vertical
        Vector3 pos = Vector3.Lerp(jP0, jP1, u) + Vector3.up * jumpHeight * sp * sp;
        float spin = 360f * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.08f, 0.85f, u));
        float pitch = -9f * Mathf.Sin(Mathf.PI * Mathf.Min(u * 1.3f, 1f));          // nariz arriba al despegar, nivelado al caer
        float roll = 7f * Mathf.Sin(2f * Mathf.PI * u);
        rb.MovePosition(pos);
        rb.MoveRotation(Quaternion.Euler(pitch, jYaw0 + spin, roll));
        if (u >= jumpRelease)
        {   // la piloto recupera el control con la velocidad de la trayectoria
            float du = 0.001f; float s2 = Mathf.Sin(Mathf.PI * (u + du));
            Vector3 next = Vector3.Lerp(jP0, jP1, u + du) + Vector3.up * jumpHeight * s2 * s2;
            jumping = false; sJump = false; rb.isKinematic = false; landT = 0.8f;
            rb.velocity = (next - pos) / (du * jumpTime); rb.angularVelocity = Vector3.zero;
            Haptic(0.15f, 0.5f);
            RequestSerialization();
        }
    }

    void Simulate(float dt)
    {
        if (jumping) { JumpStep(dt); return; }
        if (landT > 0f)
        {   // aterrizaje con gracia: los propulsores mantienen el auto derecho mientras se asienta
            landT -= dt;
            Vector3 axis = Vector3.Cross(transform.up, Vector3.up);
            rb.AddTorque(axis * 60f - Vector3.ProjectOnPlane(rb.angularVelocity, Vector3.up) * 8f, ForceMode.Acceleration);
        }
        Vector3 up = transform.up, fwdCar = transform.forward;
        Vector3 vel = rb.velocity; float speed = vel.magnitude; float vf = Vector3.Dot(vel, fwdCar);

        rb.mass = mass + fuelMass * Mathf.Clamp01(fuel);                       // el peso de la nafta: tanque lleno = más lenta
        bool ctl = driving || botDrive;
        float thr = ctl && !frozen ? thrIn : 0f;
        float brk = ctl ? (frozen ? 1f : brkIn) : 1f;
        if (fuel <= 0f) thr = 0f;
        if (inPitLane && vf > pitLimit) thr = 0f;                                  // limitador de boxes
        if (inPitLane && vf > pitLimit + 1.5f) brk = Mathf.Max(brk, 0.35f);
        if (assistBrk > 0f && ctl && !frozen && !sRocket) { thr *= 1f - assistBrk; brk = Mathf.Max(brk, assistBrk); }
        if (sDrs && brkIn > 0.2f) sDrs = false;                                    // frenar cierra el DRS

        // reversa: frenando quieta un rato
        bool reverse = false;
        if (brk > 0.3f && thr < 0.05f && vf < 0.6f && ctl && !frozen) { reverseHold += dt; if (reverseHold > 0.35f) reverse = true; } else reverseHold = 0f;

        // dirección
        float maxSteer = Mathf.Lerp(24f, 7f, Mathf.Clamp01(speed / 60f));
        float target = steerIn * maxSteer;
        if (assists && vf > 6f)
        {
            Vector3 vr = rb.GetPointVelocity(transform.TransformPoint(wLocal[2]));
            float rearSlip = Mathf.Atan2(Vector3.Dot(vr, transform.right), Mathf.Abs(Vector3.Dot(vr, fwdCar))) * Mathf.Rad2Deg;
            target += Mathf.Clamp(rearSlip * 0.55f, -9f, 9f);                     // contravolante suave
        }
        steerAngle = Mathf.MoveTowards(steerAngle, target, 220f * dt);
        sSteer = steerAngle;

        // suspensión
        bool anyGround = false; onTrack = false;
        for (int i = 0; i < 4; i++)
        {
            Vector3 origin = transform.TransformPoint(wLocal[i]) + up * restLen;
            RaycastHit hit;
            if (Physics.Raycast(origin, -up, out hit, restLen * 2f + radius[i], groundMask, QueryTriggerInteraction.Ignore))
            {
                float dist = Mathf.Clamp(hit.distance - radius[i], 0f, restLen * 2f);
                float comp = restLen - dist;
                float cv = (comp - compPrev[i]) / dt; compPrev[i] = comp;
                float f = springK * comp + damperC * cv;
                if (comp > restLen * 0.85f) f += (comp - restLen * 0.85f) * springK * 6f;   // tope
                load[i] = Mathf.Max(0f, f);
                contact[i] = hit.point; nrm[i] = hit.normal; wheelDist[i] = dist;
                Collider col = hit.collider;
                if (col != lastCol[i])
                {
                    lastCol[i] = col;
                    string n = col.gameObject.name;
                    lastAsph[i] = n.StartsWith("Sec_") || n.StartsWith("Pit") || n.StartsWith("Grid") || n.StartsWith("Puente");
                    lastSand[i] = n.StartsWith("RunOff_Sand");
                }
                bool asphalt = lastAsph[i];
                grip[i] = asphalt ? mu : (lastSand[i] ? 0.55f : muOff);
                if (asphalt) onTrack = true;
                anyGround = true;
            }
            else { load[i] = 0f; compPrev[i] = 0f; wheelDist[i] = Mathf.MoveTowards(wheelDist[i], restLen * 1.6f, dt); }
        }
        // barras estabilizadoras
        for (int a = 0; a < 4; a += 2)
        {
            if (load[a] <= 0f || load[a + 1] <= 0f) continue;
            float d = (compPrev[a] - compPrev[a + 1]) * antiRoll;
            load[a] = Mathf.Max(0f, load[a] + d); load[a + 1] = Mathf.Max(0f, load[a + 1] - d);
        }

        float dmgK = 1f - Mathf.Clamp01(damage / 100f) * 0.25f;
        for (int i = 0; i < 4; i++)
        {
            if (load[i] <= 0f) continue;
            rb.AddForceAtPosition(up * load[i], contact[i]);

            Vector3 n = nrm[i];
            Vector3 wf = fwdCar; if (i < 2) wf = Quaternion.AngleAxis(steerAngle, up) * wf;
            wf = Vector3.ProjectOnPlane(wf, n).normalized;
            Vector3 wr = Vector3.Cross(n, wf);
            Vector3 pv = rb.GetPointVelocity(contact[i]);
            float vLong = Vector3.Dot(pv, wf), vLat = Vector3.Dot(pv, wr);
            float maxF = grip[i] * load[i] * dmgK;

            // lateral
            float slip = Mathf.Atan2(vLat, Mathf.Abs(vLong) + 0.5f);
            float fy = -Tire(slip) * maxF;
            float lowK = Mathf.Clamp01(speed / 3f);
            fy = Mathf.Lerp(-vLat * load[i] * 0.9f, fy, lowK);

            // longitudinal
            float fx = 0f;
            if (i >= 2)
            {
                float drive = Mathf.Min(maxTractive, power / Mathf.Max(Mathf.Abs(vf), 4f)) * 0.5f * dmgK;
                if (reverse) fx -= maxTractive * 0.22f * brk;
                else fx += thr * drive;
            }
            if (!reverse)
            {
                float share = i < 2 ? 0.3f : 0.2f;
                float fb = brk * brakeMax * share;
                if (Mathf.Abs(vLong) < 0.6f) fx += -vLong * load[i] * 0.8f;           // sostiene quieta
                else fx -= Mathf.Sign(vLong) * fb;
            }
            fx -= vLong * (lastSand[i] ? 45f : 18f);                                 // rodadura (la arena frena fuerte)
            if (thr < 0.05f && !reverse && i >= 2) fx -= Mathf.Sign(vLong) * Mathf.Min(Mathf.Abs(vLong) * 60f, 900f); // freno motor

            // círculo de fricción (con asistencias: el lateral manda, TC/ABS recortan el longitudinal)
            if (assists)
            {
                float room = Mathf.Sqrt(Mathf.Max(0f, maxF * maxF - fy * fy * 0.7f));
                fx = Mathf.Clamp(fx, -room, room);
            }
            float mag = Mathf.Sqrt(fx * fx + fy * fy);
            if (mag > maxF && mag > 0.001f) { float k = maxF / mag; fx *= k; fy *= k; }
            rb.AddForceAtPosition(wf * fx + wr * fy, contact[i] + up * 0.12f);
            spin[i] += vLong / radius[i] * dt * Mathf.Rad2Deg;
        }

        // aerodinámica: cada alerón empuja en su eje; el fondo plano en el centro (pierde efecto en el aire)
        float kF = WingK(frontWingDeg), kR = WingK(sDrs ? drsRearDeg : rearWingDeg);
        float v2 = vf * vf * (vf > 0f ? 1f : 0.3f);
        float gnd = anyGround ? 1f : 0.35f;
        float fFront = kF * v2, fRear = kR * v2, fFloor = kFloor * v2 * gnd;
        rb.AddForceAtPosition(-up * fFront, transform.TransformPoint(new Vector3(0f, 0.3f, 2.2f)));
        rb.AddForceAtPosition(-up * fRear, transform.TransformPoint(new Vector3(0f, 0.8f, -2.3f)));
        rb.AddForceAtPosition(-up * fFloor, transform.TransformPoint(new Vector3(0f, 0.15f, -0.2f)));
        aeroDown = fFront + fRear + fFloor;

        // cohete Blackrose: metano + succión + propulsores de giro
        bool rocketOn = sRocket && rocketLeft > 0f;
        if (sRocket)
        {
            rocketLeft -= dt;
            if (rocketLeft <= 0f || !ctl) { sRocket = false; rocketLeft = 0f; rocketOn = false; }
        }
        if (rocketOn)
        {
            float ramp = Mathf.Clamp01((rocketTime - rocketLeft) / 0.35f) * Mathf.Clamp01(rocketLeft / 0.4f);   // encendido y apagado suaves
            rb.AddForceAtPosition(fwdCar * rocketThrust * ramp * Mathf.Max(thr, 0.35f) * (anyGround ? 1f : 0.3f), transform.TransformPoint(new Vector3(0f, 0.45f, -2.4f)));
            if (anyGround)
            {   // el ventilador chupa el aire de abajo: pega el auto al piso aunque vaya despacio
                rb.AddForceAtPosition(-up * fanSuction * ramp, transform.TransformPoint(new Vector3(0f, 0.15f, -0.1f)));
                aeroDown += fanSuction * ramp;
            }
            // propulsores laterales: el volante gira el auto directo (sin esperar a las ruedas)
            rb.AddTorque(up * steerIn * spinTorque * ramp);
        }
        draftSm = Mathf.MoveTowards(draftSm, draft, dt * 1.2f);
        float cDrag = (cDragBase + cDragInduced * (kF + kR)) * (1f - 0.3f * draftSm);
        anyGroundNow = anyGround; speedNow = speed;
        if (speed > 0.1f) rb.AddForce(-vel.normalized * cDrag * speed * speed);

        // control de guiñada (asistencia)
        if (assists && anyGround && vf > 4f && !rocketOn)
        {
            float yaw = Vector3.Dot(rb.angularVelocity, up);
            float expected = vf * Mathf.Tan(steerAngle * Mathf.Deg2Rad) / wheelbase;
            float excess = yaw - expected;
            if (Mathf.Abs(excess) > 0.15f) rb.AddTorque(-up * excess * rb.mass * 1.8f);
        }

        // gasolina
        if (thr > 0f) fuel = Mathf.Max(0f, fuel - fuelPerMeter * Mathf.Abs(vf) * dt * thr);
        // boxes: reparar y cargar quieta en el box
        if (inPitBox && speed < 1.5f)
        {
            damage = Mathf.Max(0f, damage - 40f * dt);
            fuel = Mathf.Min(1f, fuel + 0.45f * dt);
        }

        // vuelco / caída / muy afuera -> volver a la pista
        if (!anyGround && up.y < 0.3f) flipTimer += dt; else flipTimer = 0f;
        if (flipTimer > 2.5f || transform.position.y < -40f) Respawn();
        sThrottle = thr;
    }

    // ------------------------------------------------------------ carrera
    void RaceLogic()
    {
        if (track != null && Time.frameCount % 15 == 0)
        {
            nearIdx = track.Nearest(transform.position, nearIdx);
            float lat = Mathf.Abs(track.Lateral(transform.position, nearIdx));
            float dy = transform.position.y - track.pts[nearIdx].y;
            bool off = lat > track.widths[nearIdx] * 0.5f + 2f && !inPitLane;
            if (lat < track.widths[nearIdx] * 0.5f + 0.5f && dy > -1f && dy < 1.5f) lastGoodIdx = nearIdx;   // último punto bien en pista
            // sin barreras: si se cayó de la pista (más de 2,5 m abajo) o quedó varada afuera, vuelve sola
            float limit = 99f;
            if (off && dy < -2.5f) limit = 2f;
            else if (off && rb.velocity.magnitude < 2f) limit = 4f;
            else if (lat > track.widths[nearIdx] * 0.5f + 30f) limit = 3f;
            if (limit < 99f) offTimer += 0.25f; else offTimer = 0f;
            if (offTimer > limit) { offTimer = 0f; Respawn(); }
            progress = lap + (float)nearIdx / track.pts.Length;
            // frenado asistido: mira hasta ~1,8 s adelante; si la curva que viene exige frenar casi al límite, frena solo
            float needBrk = 0f;
            if (easy && !inPitLane && !wrongWay)
            {
                float vNow = rb.velocity.magnitude; int np = track.pts.Length;
                for (int la = 1; la <= 4; la++)
                {
                    float dist = vNow * 0.45f * la;
                    int i0 = (nearIdx + Mathf.RoundToInt(dist / 4f)) % np, i1 = (i0 + 3) % np;
                    float curv = Vector3.Angle(track.dirs[i0], track.dirs[i1]) * Mathf.Deg2Rad / 12f;
                    if (curv < 0.004f) continue;
                    float vSafe = Mathf.Sqrt(22f / curv);
                    if (vNow <= vSafe) continue;
                    float dec = (vNow * vNow - vSafe * vSafe) / (2f * Mathf.Max(dist, 4f));
                    if (dec / 26f > needBrk) needBrk = dec / 26f;
                }
            }
            assistBrk = Mathf.Clamp01((needBrk - 0.6f) * 2.5f);
            wrongWay = !inPitLane && Vector3.Dot(rb.velocity, track.dirs[nearIdx]) < -4f;
            float best = 0f;
            if (race != null && rb.velocity.sqrMagnitude > 400f)
            {
                Vector3 fw = transform.forward, rt = transform.right, me = transform.position;
                for (int k = 0; k < race.cars.Length; k++)
                {
                    BMCar o = race.cars[k];
                    if (o == null || o == this || !o.occupied) continue;
                    Vector3 d = o.transform.position - me;
                    float ahead = Vector3.Dot(d, fw);
                    if (ahead < 2f || ahead > 30f) continue;
                    float side = Mathf.Abs(Vector3.Dot(d, rt));
                    if (side > 2.5f || Vector3.Dot(o.transform.forward, fw) < 0.7f) continue;
                    float kk = (1f - ahead / 30f) * (1f - side / 2.5f) * 1.6f;
                    if (kk > best) best = kk;
                }
            }
            draft = Mathf.Clamp01(best);
        }
        if (race == null) return;
        int st = race.state;
        int key = st == 1 ? race.startMs : 0;          // una carrera nueva (o reiniciada) cambia la hora de largada
        if (key != raceStateSeen)
        {
            raceStateSeen = key;
            if (st == 1)   // largada: a la grilla y quieta hasta que se apaguen las luces
            {
                Transform g = race.gridSlots[slot % race.gridSlots.Length];
                Teleport(g.position + Vector3.up * 0.5f, g.rotation);
                lap = 0; nextCp = 0; lapStartMs = 0; lastLap = 0f; bestLap = 0f; finishMs = 0; fuel = 1f; damage = 0f;
                frozen = true; RequestSerialization();
            }
            else frozen = false;
        }
        int toGoMs = race.startMs - Networking.GetServerTimeInMilliseconds();
        bool c = st == 1 && toGoMs > 7000;
        if (c && !cine) { cineIdx = track != null ? track.Nearest(transform.position, nearIdx) : -1f; cinePos = seat.position; cineYaw = transform.eulerAngles.y; }
        cine = c && cineIdx >= 0f;
        if (st == 1 && toGoMs <= 0) frozen = false;
    }

    void OnTriggerEnter(Collider other)
    {
        if (!Networking.IsOwner(gameObject) || race == null) return;
        if (other == race.pitLane) { inPitLane = true; return; }
        for (int k = 0; k < race.pitBoxes.Length; k++) if (other == race.pitBoxes[k]) { inPitBox = true; return; }
        for (int z = 0; z < race.drsOn.Length; z++)
        {
            if (other == race.drsOn[z]) { drsAvailable = true; return; }
            if (other == race.drsOff[z]) { drsAvailable = false; sDrs = false; return; }
        }
        for (int c = 0; c < race.cps.Length; c++) if (other == race.cps[c]) { HitCp(c); return; }
    }

    void OnTriggerExit(Collider other)
    {
        if (!Networking.IsOwner(gameObject) || race == null) return;
        if (other == race.pitLane) inPitLane = false;
        for (int k = 0; k < race.pitBoxes.Length; k++) if (other == race.pitBoxes[k]) inPitBox = false;
    }

    void HitCp(int c)
    {
        if (autoTest) Debug.Log("[BMCar] CP " + c.ToString() + " (esperaba " + nextCp.ToString() + ") lap=" + lap.ToString());
        if (c != nextCp) return;
        int n = race.cps.Length;
        nextCp = (c + 1) % n;
        if (c != 0) return;
        int now = Networking.GetServerTimeInMilliseconds();
        bool racing = race.state == 1 && now >= race.startMs;
        if (racing)
        {
            if (lap == 0) { lap = 1; lapStartMs = race.startMs; }
            else
            {
                float t = (now - lapStartMs) / 1000f; lastLap = t;
                if (bestLap <= 0f || t < bestLap) bestLap = t;
                if (lap >= race.laps) { finishMs = now; race._CarFinished(); }
                lap++; lapStartMs = now;
            }
        }
        else
        {   // práctica libre: cada pasada por la meta es una vuelta cronometrada
            if (lapStartMs != 0)
            {
                float t = (now - lapStartMs) / 1000f; lastLap = t;
                if (bestLap <= 0f || t < bestLap) bestLap = t;
                lap++;
            }
            lapStartMs = now;
        }
        if (fx != null && drsClip != null) fx.PlayOneShot(drsClip, 0.35f);
        RequestSerialization();
    }

    public void Respawn()
    {
        if (!Networking.IsOwner(gameObject)) return;
        if (track == null) { Teleport(homePos, homeRot); return; }
        // vuelve al último punto donde estaba bien en pista (2 muestras = 8 m atrás): así no se saltea ningún checkpoint
        int n = track.pts.Length;
        int i = lastGoodIdx >= 0 ? (lastGoodIdx - 2 + n) % n : track.Nearest(transform.position, nearIdx);
        nearIdx = i; offTimer = 0f;
        Teleport(track.pts[i] + Vector3.up * 0.6f, Quaternion.LookRotation(track.dirs[i], Vector3.up));
    }

    void Teleport(Vector3 p, Quaternion r)
    {
        rb.velocity = Vector3.zero; rb.angularVelocity = Vector3.zero;
        rb.position = p; rb.rotation = r; transform.SetPositionAndRotation(p, r);
        chasePos = p; flipTimer = 0f; sDrs = false; sRocket = false; rocketLeft = 0f;
        if (objSync != null) objSync.FlagDiscontinuity();
    }

    /// Fragmento de la batalla espacial: lo llama BMMeteor en la clienta dueña del auto.
    public void _MeteorHit(Vector3 p)
    {
        if (!driving || !Networking.IsOwner(gameObject)) return;
        Vector3 away = transform.position - p; away.y = 0f;
        if (away.sqrMagnitude < 0.01f) away = transform.right;
        rb.velocity = rb.velocity * 0.6f + away.normalized * 5f + Vector3.up * 3.5f;
        rb.angularVelocity = rb.angularVelocity + transform.up * 2.5f;
        damage = Mathf.Min(100f, damage + 18f);
        Haptic(0.45f, 1f);
        if (sparks != null) { sparks.transform.position = transform.position; sparks.Emit(50); }
        if (fx != null && hitClip != null) fx.PlayOneShot(hitClip, 1f);
    }

    public void _ParkHome()
    {
        if (!Networking.IsOwner(gameObject) || occupied) return;
        Teleport(homePos, homeRot); fuel = 1f; damage = 0f; lap = 0; lapStartMs = 0; hasRocket = false; RequestSerialization();
    }

    void OnCollisionEnter(Collision c)
    {
        float dv = c.impulse.magnitude / rb.mass;
        if (dv < 2.5f) return;
        ContactPoint[] cps = c.contacts;
        // roces contra el piso (rampas, cordones, aterrizajes) no cuentan como choque
        if (autoTest) Debug.Log("[BMCar] choque con " + c.collider.name + " dv=" + dv.ToString("0.0") + " normal=" + (cps.Length > 0 ? cps[0].normal.ToString() : "-") + " pos=" + transform.position.ToString());
        if (cps.Length > 0 && Mathf.Abs(Vector3.Dot(cps[0].normal, Vector3.up)) > 0.6f) return;
        // daño según la velocidad de impacto perpendicular: rozar una pared en ángulo no rompe el auto
        float dvN = cps.Length > 0 ? Mathf.Abs(Vector3.Dot(c.relativeVelocity, cps[0].normal)) : dv;
        if (cps.Length > 0 && sparks != null) { sparks.transform.position = cps[0].point; sparks.Emit(Mathf.Clamp((int)(dv * 6f), 6, 60)); }
        if (fx != null && hitClip != null) fx.PlayOneShot(hitClip, Mathf.Clamp01(dv / 12f));
        if (driving) Haptic(0.25f, Mathf.Clamp01(dv / 9f));
        if (Networking.IsOwner(gameObject) && dvN > 4f) damage = Mathf.Min(100f, damage + (dvN - 4f) * 5f);
    }

    // ------------------------------------------------------------ visuales y sonido (todas las clientas)
    float remoteSpeed;
    void Visuals(float dt, bool owner)
    {
        Vector3 v = (transform.position - lastPos) / Mathf.Max(dt, 0.0001f); lastPos = transform.position;
        remoteSpeed = Mathf.Lerp(remoteSpeed, Vector3.Dot(v, transform.forward), 1f - Mathf.Exp(-8f * dt));
        Quaternion carRot = transform.rotation;
        for (int i = 0; i < 4; i++)
        {
            if (!owner) { spin[i] += remoteSpeed / radius[i] * dt * Mathf.Rad2Deg; wheelDist[i] = restLen; }
            float st = i < 2 ? sSteer : 0f;
            wheels[i].position = transform.TransformPoint(wLocal[i]) + transform.up * (restLen - wheelDist[i]);
            wheels[i].rotation = carRot * Quaternion.Euler(0f, st, 0f) * Quaternion.Euler(spin[i] % 360f, 0f, 0f) * Quaternion.Euler(0f, 180f, 0f);
        }
        if (steeringWheel != null) steeringWheel.localRotation = Quaternion.Euler(-20f, 0f, sSteer * 1.6f);
        if (dashOk) { dashT.position = steeringWheel.TransformPoint(dashOff); dashT.rotation = steeringWheel.rotation * dashRot; }
        bool burn = sRocket && occupied;
        if (flames != null)
            for (int f = 0; f < flames.Length; f++)
            {
                if (flames[f] == null) continue;
                if (burn && !flames[f].isEmitting) flames[f].Play();
                else if (!burn && flames[f].isEmitting) flames[f].Stop();
            }
        if (fanGlow != null && fanGlow.activeSelf != burn) fanGlow.SetActive(burn);
        if (vapor != null)
        {
            if (sJump && !vapor.isEmitting) vapor.Play();
            else if (!sJump && vapor.isEmitting) vapor.Stop();
        }
        if (rocketSrc != null)
        {
            if (burn && !rocketSrc.isPlaying) { rocketSrc.Play(); if (igniteClip != null && fx != null) fx.PlayOneShot(igniteClip, 0.9f); }
            rocketSrc.volume = Mathf.MoveTowards(rocketSrc.volume, burn ? 0.9f : 0f, dt * 3f);
            if (!burn && rocketSrc.isPlaying && rocketSrc.volume <= 0.01f) rocketSrc.Stop();
        }
        if (rearFlap != null) rearFlap.localRotation = Quaternion.Slerp(rearFlap.localRotation, Quaternion.Euler(sDrs ? -4f : -28f, 0f, 0f), 1f - Mathf.Exp(-12f * dt));
    }

    void Livery(float dt)
    {
        if (liveryCtl != null)
        {
            if (liveryCtl.livery != shownLivery && liveryMat != null) { shownLivery = liveryCtl.livery; liveryMat.SetFloat("_Flag", shownLivery); }
            if (liveryCtl.number != shownNumber) { shownNumber = liveryCtl.number; shownNick = ""; nickTimer = 0f; }
        }
        nickTimer -= dt;
        if (nickTimer > 0f) return;
        nickTimer = 1f;
        string nick = dollName;
        if (occupied && !bot) { VRCPlayerApi o = Networking.GetOwner(gameObject); if (o != null) nick = o.displayName; }
        if (nick == shownNick) return;
        shownNick = nick;
        string num = (shownNumber < 0 ? slot + 1 : shownNumber).ToString();
        if (numberTexts != null) for (int i = 0; i < numberTexts.Length; i++) if (numberTexts[i] != null) numberTexts[i].text = num;
        if (nickTexts != null) for (int i = 0; i < nickTexts.Length; i++) if (nickTexts[i] != null) nickTexts[i].text = "<size=150%><b>" + num + "</b></size>  " + nick.ToUpper();
    }

    void Sound(float dt)
    {
        if (engine == null) return;
        float sp = Mathf.Abs(remoteSpeed);
        // 7 marchas falsas para el tono
        float g = Mathf.Clamp(sp / 10f, 0f, 6.99f);
        float inGear = g - Mathf.Floor(g);
        float rpm = (sp < 1f) ? 0.15f : 0.35f + inGear * 0.6f + Mathf.Floor(g) * 0.02f;
        engine.pitch = Mathf.Lerp(engine.pitch, Mathf.Lerp(0.55f, 2.1f, rpm), 1f - Mathf.Exp(-10f * dt));
        float targetVol = occupied ? 0.22f + 0.5f * sThrottle : 0f;
        engine.volume = Mathf.MoveTowards(engine.volume, targetVol, dt * 1.5f);
    }

    string Clock(float s)
    {
        if (s <= 0f) return "--:--.--";
        int m = Mathf.FloorToInt(s / 60f); float r = s - m * 60f;
        return m.ToString() + ":" + (r < 10f ? "0" : "") + r.ToString("0.00");
    }

    void UpdateDash()
    {
        if (dash == null) return;
        int kmh = Mathf.RoundToInt(Mathf.Abs(remoteSpeed) * 3.6f);
        int gear = Mathf.Clamp(Mathf.FloorToInt(Mathf.Abs(remoteSpeed) / 10f) + 1, 1, 7);
        float gf = Mathf.Clamp(Mathf.Abs(remoteSpeed) / 10f, 0f, 6.99f); int rev = Mathf.Clamp(Mathf.RoundToInt((gf - Mathf.Floor(gf)) * 14f), 0, 14);
        string revBar = "<color=#3FF3FF>"; for (int q = 0; q < 14; q++) { if (q == 8) revBar += "</color><color=#FF4FB8>"; if (q == 12) revBar += "</color><color=#FF5F5F>"; revBar += q < rev ? "█" : "░"; }
        revBar += "</color>";
        string t = "<size=170%><b><color=#FFFFFF>" + kmh.ToString() + "</color></b></size><size=70%> KM/H</size>   <size=130%><b><color=#3FF3FF>" + gear.ToString() + "</color></b></size>\n" + revBar + "\n";
        int now = Networking.GetServerTimeInMilliseconds();
        float cur = lapStartMs != 0 ? (now - lapStartMs) / 1000f : 0f;
        string lapTxt = "PRÁCTICA";
        if (race != null && race.state == 1)
        {
            int pos = 1, tot = 0;
            for (int k = 0; k < race.cars.Length; k++)
            {
                BMCar c = race.cars[k];
                if (c == null || (!c.occupied && c.lap == 0)) continue;
                tot++;
                if (c == this) continue;
                if (finishMs != 0) { if (c.finishMs != 0 && c.finishMs < finishMs) pos++; }
                else if (c.finishMs != 0 || c.progress > progress) pos++;
            }
            lapTxt = "<color=#FF4FB8>P" + pos.ToString() + "/" + Mathf.Max(tot, 1).ToString() + "</color>  V " + Mathf.Clamp(lap, 1, race.laps).ToString() + "/" + race.laps.ToString();
            if (finishMs != 0) lapTxt = "<color=#FFD040>¡LLEGASTE! P" + pos.ToString() + "</color>";
        }
        t += lapTxt + "  " + Clock(cur) + "\n";
        int fb = Mathf.Clamp(Mathf.RoundToInt(fuel * 8f), 0, 8), db = Mathf.Clamp(Mathf.RoundToInt(damage / 12.5f), 0, 8);
        string fBar = "", dBar = ""; for (int q = 0; q < 8; q++) { fBar += q < fb ? "█" : "░"; dBar += q < db ? "█" : "░"; }
        t += "<size=80%><color=#FFD040>NAFTA " + fBar + "</color>  <color=#FF5F5F>DAÑO " + dBar + "</color>  <color=#B0B0C0>MEJOR " + Clock(bestLap) + "</color> </size>\n";
        if (driving && hintT > 0f) hintT -= 0.1f;
        if (driving && inPitBox && speedNow < 1.5f && (fuel < 0.999f || damage > 0.5f))
        {   // repostaje: barra de nafta y reparación
            int fill = Mathf.RoundToInt(fuel * 12f); string bar = "";
            for (int q = 0; q < 12; q++) bar += q < fill ? "█" : "░";
            t += "<color=#FFD040>REPOSTANDO " + bar + " " + Mathf.RoundToInt(fuel * 100f).ToString() + "%</color>" + (damage > 0.5f ? " <color=#FF5F5F>REPARANDO</color>" : "");
        }
        else if (driving && inPitBox && speedNow < 1.5f) t += "<color=#7CFF8A>LISTA · TANQUE LLENO · ¡SALÍ!</color>";
        else if (driving && wrongWay) t += "<color=#FF5F5F>¡SENTIDO CONTRARIO!</color>";
        else if (sRocket) t += "<color=#FF4FB8>COHETE BLACKROSE · METANO " + Mathf.RoundToInt(100f * rocketLeft / rocketTime).ToString() + "%" + (sJump ? " · ¡SALTO!" : (hopUsed ? "" : " · ↑ SALTO")) + "</color>";
        else if (hasRocket) t += "<color=#FF4FB8>COHETE LISTO · stick der. ↑ / E</color>";
        else if (sDrs) t += "<color=#3FF3FF>DRS ABIERTO</color>";
        else if (drsAvailable) t += "<color=#3FF3FF>DRS · tocá A / Espacio</color>";
        else if (assistBrk > 0.2f) t += "<color=#FFD040>FRENADO ASISTIDO</color>";
        else if (draftSm > 0.25f) t += "<color=#3FF3FF>REBUFO »»</color>";
        else if (driving && hintT > 0f)
        {
            int h = Mathf.FloorToInt(hintT / 3.5f);
            if (vr) t += "<color=#3FF3FF>" + (h >= 3 ? "gatillo DER. acelera · IZQ. frena" : h == 2 ? "stick IZQ. = volante · A = DRS" : h == 1 ? "grip DER. = cámara (3 vistas) · grip IZQ. 1 s = volver" : "mantené A = bajarte · stick der. ↑ = cohete") + "</color>";
            else t += "<color=#3FF3FF>" + (h >= 3 ? "W/S acelera y frena · A/D volante" : h == 2 ? "Espacio = DRS · E = cohete" : h == 1 ? "C = cámara · R = volver a la pista" : "L = trazada · T = frenado asistido") + "</color>";
        }
        else if (inPitLane) t += "<color=#FFD040>BOXES · " + Mathf.RoundToInt(pitLimit * 3.6f).ToString() + " km/h</color>";
        else if (fuel < 0.25f) t += "<color=#FFD040>poca nafta: entrá a boxes</color>";
        else t += dollName.ToUpper();
        dash.text = t;
    }
}
