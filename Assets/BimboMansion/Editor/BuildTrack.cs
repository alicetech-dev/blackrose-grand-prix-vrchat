// Bimbo Grand Prix v2 — pista procedural (rally x Mónaco) que cruza el subnivel de la casa por la franja norte.
// Cintas continuas (sin cajas) desde puntos de control: Catmull-Rom centrípeta en planta (no se pasa de largo
// con puntos desiguales), altura y ancho interpolados por longitud y suavizados (curvas verticales).
// Menú: Bimbo Mansion > Rebuild Track v2. Idempotente: solo borra/regenera "Track_BimboGrandPrix_v2" y
// Assets/BimboMansion/Track/Meshes_v2. La pista vieja se DESACTIVA, no se borra.
// Requiere haber corrido antes "Rebuild Subnivel Norte" (subnivel ampliado, vidrios, Lot recortado).
using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEngine;

public static class BuildTrack
{
    const string RootName = "Track_BimboGrandPrix_v2";
    const string OldName = "Track_BimboGrandPrix";
    const string MeshDir = "Assets/BimboMansion/Track/Meshes_v2";
    const string MatDir = "Assets/BimboMansion/Materials";
    public const string CenterlinePath = "Assets/BimboMansion/Track/centerline.txt";

    const float GroundY = 0.05f;   // cara superior del Lot / suelo exterior
    const float G = 0.25f;         // rasante de la pista al aire libre
    const float TF = -4.08f;       // rasante dentro del subnivel (SubFloor termina en -4,10)
    const float TZ = 56.75f;       // eje del túnel (centrado entre vidrios z 52,7 y 60,8)
    const float RampTop = 72f, RampBot = 36f; // |x| donde empieza y termina cada rampa
    // riachuelo: canal N-S que nace en el infield, pasa bajo el puente y cae en cascada al mar
    const float CreekX0 = -141f, CreekX1 = -135f, CreekZN = 2f, CoastZ = -58f;
    const float CreekBed = -1.5f, CreekWater = -0.9f, SeaTop = -7.9f;

    // superficie de la sección que EMPIEZA en el punto:
    // A asfalto · R rampa en trinchera · U bajo tierra (túnel de vidrio) · D tierra · M barro · F vado
    struct CP { public float x, z, y, w; public char s; public CP(float x, float z, float y, float w, char s) { this.x = x; this.z = z; this.y = y; this.w = w; this.s = s; } }

    // 2026-11-09 (prueba en VR: "hay que hacer más ancho el circuito, te salís a cada rato"): +3 m en todo el asfalto
    // abierto. El túnel y las rampas (vidrios del subnivel) quedan como estaban. La recta de meta tope 13 m (muro de boxes en x -96).
    const float WidenA = 3f;
    static float Wd(CP c)
    {
        if (c.s != 'A') return c.w;
        float w = c.w + WidenA;
        if (Mathf.Abs(c.x + 88f) < 2f && c.z > -36f && c.z < 42f) w = Mathf.Min(w, 13f);
        return w;
    }

    static float RampY(float x) { return G + (TF - G) * Mathf.Clamp01((RampTop - Mathf.Abs(x)) / (RampTop - RampBot)); }

    // Inspirada en Mónaco: recta -> frenada fuerte -> curva lenta, 4 veces (zonas de adelantamiento / DRS).
    static readonly CP[] Pts = {
        new CP( -88, -28, G, 12, 'A'),   // recta de meta al borde del acantilado (boxes al oeste), rumbo norte  [DRS 1]
        new CP( -88,  -2, G, 12, 'A'),
        new CP( -88,  22, G, 12, 'A'),
        new CP( -88,  40, G, 11, 'A'),
        new CP( -85.5f, 50, G, 9, 'A'),  // Sainte Devote: derecha cerrada hacia la trinchera
        new CP( -78,  55.6f, G, 7, 'A'),
        new CP(-RampTop, TZ, RampY(-72), 6, 'R'),   // rampa oeste (baja)
        new CP( -66, TZ, RampY(-66), 6, 'R'),
        new CP( -51, TZ, RampY(-51), 6, 'R'),
        new CP(-RampBot, TZ, TF, 6, 'R'),
        new CP( -30, TZ, TF, 6, 'U'),    // túnel de vidrio bajo la casa  [DRS 2]
        new CP( -15, TZ, TF, 6, 'U'),
        new CP(   0, TZ, TF, 6, 'U'),
        new CP(  15, TZ, TF, 6, 'U'),
        new CP(  30, TZ, TF, 6, 'R'),    // rampa este (sube)
        new CP( RampBot, TZ, TF, 6, 'R'),
        new CP(  51, TZ, RampY(51), 6, 'R'),
        new CP(  66, TZ, RampY(66), 6, 'R'),
        new CP( RampTop, TZ, RampY(72), 7, 'A'),
        new CP(  82, TZ, G, 9, 'A'),     // Nouvelle Chicane (frenada al salir del túnel)
        new CP(  90,  52.2f, G, 8.5f, 'A'),
        new CP(  99,  52.2f, G, 8.5f, 'A'),
        // ---- EXTENSIÓN MÓNACO BLACKROSE (2026-11-09, prueba en VR: "el circuito es muy chico para la velocidad").
        // La chicane ya no dobla al norte: se abre hacia el este, baja a la carretera costera sobre el acantilado,
        // horquilla Grand Hotel en la punta del mapa, sube Massenet hasta la plaza del Casino, baja Mirabeau con la
        // horquilla Fairmont y entra a Beau Rivage al lado de donde salió. Antes: (105,60) y (108,68).
        new CP( 108,  49.6f, G, 9, 'A'),
        new CP( 117,  45, G, 10, 'A'),         // Sainte Dévote Blackrose: derecha rápida en bajada hacia el mar
        new CP( 130,  35, G, 10, 'A'),
        new CP( 140,  21, G + 0.3f, 10, 'A'),
        new CP( 147,   8, G + 0.6f, 10, 'A'),  // Tabac: izquierda que entra a la costanera
        new CP( 157,   0, G + 0.8f, 11, 'A'),
        new CP( 172,  -4, G + 1, 11, 'A'),     // Boulevard Louis II costero, a fondo sobre el acantilado  [DRS 5]
        new CP( 188,  -5, G + 1, 11, 'A'),
        new CP( 201,  -4, G + 1, 10, 'A'),
        new CP( 211,  -1, G + 1, 9, 'A'),      // Grand Hotel: horquilla izquierda en la punta del mapa
        new CP( 218,   7, G + 1.2f, 8, 'A'),
        new CP( 217,  17, G + 1.5f, 8, 'A'),
        new CP( 209,  23, G + 2, 9, 'A'),
        new CP( 199,  29, G + 2.8f, 9, 'A'),   // Massenet: subida larga con curva abierta  [DRS 6]
        new CP( 195,  46, G + 4.2f, 10, 'A'),
        new CP( 196,  66, G + 5.8f, 10, 'A'),
        new CP( 198,  88, G + 7.2f, 10, 'A'),
        new CP( 195, 106, G + 8, 10, 'A'),      // plaza del Casino
        new CP( 191, 128, G + 9.5f, 10, 'A'),
        new CP( 186, 158, G + 11.5f, 10, 'A'),  // la subida sigue hacia la cumbre
        new CP( 174, 187, G + 13.2f, 9, 'A'),
        new CP( 156, 199, G + 14, 9, 'A'),      // Belvedere: horquilla izquierda en la cumbre, con vista al mar y la casa
        new CP( 138, 192, G + 13.6f, 9, 'A'),
        new CP( 128, 172, G + 12.4f, 9, 'A'),
        new CP( 124, 150, G + 10.6f, 9, 'A'),
        new CP( 127, 128, G + 8.2f, 9, 'A'),    // Mirabeau: bajada rápida con curvas
        new CP( 135, 112, G + 5.8f, 9, 'A'),
        new CP( 137, 100, G + 4, 9, 'A'),
        new CP( 135,  88, G + 2.8f, 9, 'A'),
        new CP( 130,  78, G + 2.2f, 8, 'A'),   // horquilla Fairmont: izquierda lentísima
        new CP( 122,  72, G + 1.7f, 8, 'A'),
        new CP( 113,  73, G + 1.4f, 8.5f, 'A'),
        new CP( 108,  82, G + 1.6f, 10, 'A'),   // Beau Rivage: recta en subida (sigue el circuito original)
        new CP( 108,  96, G + 3.2f, 10, 'A'),
        new CP( 108, 102, G + 3.8f, 10, 'A'),
        new CP( 105, 111, G + 4, 9, 'A'),       // horquilla Loews (arriba), radio ~10 m
        new CP(  96, 119, G + 4, 8, 'A'),
        new CP(  86, 117, G + 4, 8, 'A'),
        new CP(  82, 107, G + 3.5f, 9, 'A'),    // bajada
        new CP(  83,  96, G + 2, 9, 'A'),
        new CP(  76,  86, G + 0.5f, 10, 'A'),   // Portier: derecha hacia el oeste
        new CP(  60,  86, G, 10, 'A'),
        new CP(  25,  90, G, 10, 'A'),          // Promenade: rápida con quiebres  [DRS 3]
        new CP( -15,  86, G, 10, 'A'),
        new CP( -55,  90, G, 10, 'A'),
        new CP( -92,  87, G, 10, 'A'),
        new CP(-108,  84, G, 9, 'A'),
        new CP(-118,  76, G, 9, 'A'),           // Tabac: izquierda cerrada
        new CP(-123,  64, G + 0.5f, 8, 'A'),    // Piscine: eses abiertas
        new CP(-135,  58, G + 1, 8, 'A'),
        new CP(-148,  64, G + 2.5f, 9, 'A'),
        new CP(-166,  60, G + 5, 9, 'A'),
        new CP(-182,  46, G + 8, 8, 'A'),       // ex rally de tierra: ahora asfalto (pedido 2026-11-09: el barro quitaba velocidad)
        new CP(-188,  28, G + 9, 8, 'A'),
        new CP(-184,  10, G + 7, 8, 'A'),
        new CP(-186,  -8, G + 5, 8, 'A'),
        new CP(-184, -27, G + 2, 9, 'A'),       // bajada de tierra
        new CP(-177, -38.0f, G, 9, 'A'),
        new CP(-150, -40.5f, G, 9, 'A'),        // puente sobre el riachuelo  [DRS 4]
        new CP(-130, -42.3f, G, 9, 'A'),
        new CP(-112, -43.9f, G, 10, 'A'),
        new CP( -99, -45.1f, G, 9, 'A'),        // Rascasse: lenta junto al mar (entrada a boxes)
        new CP( -92, -41, G, 9, 'A'),
        new CP( -88.5f, -34, G, 11, 'A'),          // Anthony Noghes -> recta de meta
    };

    // zonas DRS: (punto de activación, punto donde termina) por coordenadas x,z del punto de control
    // (por coordenadas y no por índice: insertar puntos no las corre)
    static readonly float[,] DrsXZ = {
        { -88, -28,  -85.5f, 50 },     // recta de meta
        { -51, TZ,   82, TZ },         // túnel
        {  25, 90,   -118, 76 },       // Promenade
        { -150, -40.5f, -99, -45.1f }, // puente
        {  157, 0,   201, -4 },        // costanera (Mónaco Blackrose)
        {  199, 29,  195, 106 },       // Massenet
    };
    static int PtIndex(float x, float z)
    {
        int best = 0; float bd = float.MaxValue;
        for (int i = 0; i < Pts.Length; i++) { float d = (Pts[i].x - x) * (Pts[i].x - x) + (Pts[i].z - z) * (Pts[i].z - z); if (d < bd) { bd = d; best = i; } }
        return best;
    }

    const bool EnergyBarrier = false;
    const int M_ASPH = 0, M_DIRT = 1, M_MUD = 2, M_CURB = 3, M_WALL = 4, M_SKIRT = 5, M_WATER = 6, M_TRENCH = 7;

    class MB
    {
        public List<Vector3> v = new List<Vector3>();
        public List<Vector2> uv = new List<Vector2>();
        public List<int>[] t = new List<int>[8];
        public MB() { for (int i = 0; i < 8; i++) t[i] = new List<int>(); }

        public void Strip(List<Vector3> a, List<Vector3> b, List<float> s, int mat, bool dbl)
        {
            Core(a, b, s, mat, false);
            if (dbl) Core(a, b, s, mat, true);
        }
        void Core(List<Vector3> a, List<Vector3> b, List<float> s, int mat, bool flip)
        {
            int baseI = v.Count;
            for (int i = 0; i < a.Count; i++)
            {
                v.Add(a[i]); uv.Add(new Vector2(0, s[i] / 4f));
                v.Add(b[i]); uv.Add(new Vector2(1, s[i] / 4f));
            }
            for (int i = 0; i < a.Count - 1; i++)
            {
                int i0 = baseI + 2 * i, i1 = i0 + 1, i2 = i0 + 2, i3 = i0 + 3;
                if (!flip) { t[mat].Add(i0); t[mat].Add(i2); t[mat].Add(i1); t[mat].Add(i1); t[mat].Add(i2); t[mat].Add(i3); }
                else { t[mat].Add(i0); t[mat].Add(i1); t[mat].Add(i2); t[mat].Add(i1); t[mat].Add(i3); t[mat].Add(i2); }
            }
        }
    }

    // Catmull-Rom centrípeta (Barry-Goldman), alpha = 0,5
    static Vector2 CCR(Vector2 p0, Vector2 p1, Vector2 p2, Vector2 p3, float u)
    {
        float t0 = 0f;
        float t1 = t0 + Mathf.Sqrt(Mathf.Max(1e-4f, Vector2.Distance(p0, p1)));
        float t2 = t1 + Mathf.Sqrt(Mathf.Max(1e-4f, Vector2.Distance(p1, p2)));
        float t3 = t2 + Mathf.Sqrt(Mathf.Max(1e-4f, Vector2.Distance(p2, p3)));
        float t = Mathf.Lerp(t1, t2, u);
        Vector2 a1 = (t1 - t) / (t1 - t0) * p0 + (t - t0) / (t1 - t0) * p1;
        Vector2 a2 = (t2 - t) / (t2 - t1) * p1 + (t - t1) / (t2 - t1) * p2;
        Vector2 a3 = (t3 - t) / (t3 - t2) * p2 + (t - t2) / (t3 - t2) * p3;
        Vector2 b1 = (t2 - t) / (t2 - t0) * a1 + (t - t0) / (t2 - t0) * a2;
        Vector2 b2 = (t3 - t) / (t3 - t1) * a2 + (t - t1) / (t3 - t1) * a3;
        return (t2 - t) / (t2 - t1) * b1 + (t - t1) / (t2 - t1) * b2;
    }

    // media móvil circular por longitud de arco
    static float[] Smooth(float[] val, float[] S, float length, float half)
    {
        int N = val.Length; var o = new float[N];
        for (int i = 0; i < N; i++)
        {
            float acc = 0, c = 0;
            for (int d = -N / 2; d < N / 2; d++)
            {
                int j = ((i + d) % N + N) % N;
                float ds = Mathf.Abs(S[j] - S[i]); ds = Mathf.Min(ds, length - ds);
                if (ds > half) { if (d > 0) break; else continue; }
                // peso = largo de arco que representa la muestra (las muestras no son equiespaciadas)
                float wj = S[(j + 1) % N] - S[(j + N - 1) % N]; if (wj < 0) wj += length; wj *= 0.5f * (1f - ds / half);   // ventana triangular: sin saltos al entrar/salir muestras
                acc += val[j] * wj; c += wj;
            }
            o[i] = acc / c;
        }
        return o;
    }

    [MenuItem("Bimbo Mansion/Rebuild Track v2")]
    public static void Menu() { Debug.Log(Build()); }

    public static string Build()
    {
        var mats = LoadMaterials();
        int n = Pts.Length;

        // ---- muestreo de la spline cerrada ----
        var posL = new List<Vector2>(); var yL = new List<float>(); var wL = new List<float>(); var segL = new List<int>();
        var segStart = new int[n + 1];
        for (int k = 0; k < n; k++)
        {
            CP q0 = Pts[(k + n - 1) % n], q1 = Pts[k], q2 = Pts[(k + 1) % n], q3 = Pts[(k + 2) % n];
            Vector2 p0 = new Vector2(q0.x, q0.z), p1 = new Vector2(q1.x, q1.z), p2 = new Vector2(q2.x, q2.z), p3 = new Vector2(q3.x, q3.z);
            int cnt = Mathf.Max(4, Mathf.CeilToInt(Vector2.Distance(p1, p2) / 1.0f));
            segStart[k] = posL.Count;
            for (int j = 0; j < cnt; j++)
            {
                float u = j / (float)cnt;
                posL.Add(CCR(p0, p1, p2, p3, u));
                yL.Add(Mathf.Lerp(q1.y, q2.y, u));
                wL.Add(Mathf.Lerp(Wd(q1), Wd(q2), u));
                segL.Add(k);
            }
        }
        segStart[n] = posL.Count;
        int N = posL.Count;

        var S = new float[N];
        for (int i = 1; i < N; i++) S[i] = S[i - 1] + Vector2.Distance(posL[i], posL[i - 1]);
        float length = S[N - 1] + Vector2.Distance(posL[N - 1], posL[0]);

        for (int k = 0; k < n; k++)
        {
            int i0 = segStart[k], i1 = segStart[k + 1];
            float s0 = S[i0], s1 = (k == n - 1) ? length : S[i1];
            CP q1 = Pts[k], q2 = Pts[(k + 1) % n];
            for (int i = i0; i < i1; i++)
            {
                float u = (S[i] - s0) / Mathf.Max(0.01f, s1 - s0);
                yL[i] = Mathf.Lerp(q1.y, q2.y, u); wL[i] = Mathf.Lerp(Wd(q1), Wd(q2), u);
            }
        }
        var ys = Smooth(yL.ToArray(), S, length, 5f);
        var wid = Smooth(wL.ToArray(), S, length, 5f);
        for (int i = 0; i < N; i++) if (Pts[segL[i]].s == 'U') ys[i] = TF;   // túnel exactamente sobre el piso
        // con la pista ensanchada, en las horquillas el borde interior se plegaría: el ancho se limita al radio local
        // (margen 1,5 m) y se suaviza la transición. Rectas anchas, horquillas un poco más angostas (como Mónaco).
        {
            var cap = new float[N];
            for (int i = 0; i < N; i++)
            {
                Vector2 a = posL[(i + N - 3) % N], b = posL[i], c = posL[(i + 3) % N];
                float ab = (b - a).magnitude, bc = (c - b).magnitude, ca = (a - c).magnitude;
                float cr = Mathf.Abs((b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x));
                float rad = cr < 1e-5f ? 1e6f : ab * bc * ca / (2f * cr);
                char sc = Pts[segL[i]].s; float edgeW = sc == 'U' ? 0.9f : 1.2f;
                cap[i] = Mathf.Max(6f, 2f * (rad - edgeW - 1.7f));
            }
            for (int pass = 0; pass < 2; pass++)
            {
                for (int i = 0; i < N; i++) wid[i] = Mathf.Min(wid[i], cap[i]);
                wid = Smooth(wid, S, length, 7f);
            }
            for (int i = 0; i < N; i++) wid[i] = Mathf.Min(wid[i], cap[i]);
        }

        var pos = new Vector3[N];
        for (int i = 0; i < N; i++) pos[i] = new Vector3(posL[i].x, ys[i], posL[i].y);
        var T = new Vector3[N]; var R = new Vector3[N];
        for (int i = 0; i < N; i++)
        {
            T[i] = (pos[(i + 1) % N] - pos[(i + N - 1) % N]).normalized;
            var flat = new Vector3(T[i].x, 0, T[i].z).normalized;
            R[i] = Vector3.Cross(Vector3.up, flat).normalized;
        }

        // línea central para otros builders (faroles, autos): x y z tx tz ancho superficie, una muestra por metro
        {
            var sbc = new System.Text.StringBuilder();
            for (int i = 0; i < N; i++)
                sbc.AppendLine(string.Format(System.Globalization.CultureInfo.InvariantCulture, "{0:0.###} {1:0.###} {2:0.###} {3:0.####} {4:0.####} {5:0.###} {6}",
                    pos[i].x, pos[i].y, pos[i].z, T[i].x, T[i].z, wid[i], Pts[segL[i]].s));
            System.IO.File.WriteAllText(CenterlinePath, sbc.ToString());
        }

        // ---- limpiar lo anterior (solo lo que genera este script) ----
        foreach (var r0 in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
            if (r0.name == RootName) Object.DestroyImmediate(r0);
        if (AssetDatabase.IsValidFolder(MeshDir)) AssetDatabase.DeleteAsset(MeshDir);
        AssetDatabase.CreateFolder("Assets/BimboMansion/Track", "Meshes_v2");

        // desactivar (no borrar) la pista vieja ANTES de los chequeos de choque
        string oldNote = "pista vieja no encontrada";
        foreach (var r0 in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
            if (r0.name == OldName) { r0.SetActive(false); oldNote = "pista vieja DESACTIVADA (no borrada)"; }

        var root = new GameObject(RootName);

        for (int k = 0; k < n; k++)
        {
            char surf = Pts[k].s;
            var ids = new List<int>();
            for (int i = segStart[k]; i <= segStart[k + 1]; i++) ids.Add(i % N);
            var s = new List<float>(); foreach (int i in ids) s.Add(S[i] + (i == 0 && k == n - 1 ? length : 0f));

            System.Func<System.Func<int, float>, System.Func<int, float>, List<Vector3>> L = (dist, yf) =>
            {
                var l = new List<Vector3>();
                foreach (int i in ids) { var p = pos[i] + R[i] * dist(i); p.y = yf(i); l.Add(p); }
                return l;
            };
            System.Func<float, System.Func<int, float>> rel = dy => (i => pos[i].y + dy);
            System.Func<float, System.Func<int, float>> abs = y => (i => y);

            var mb = new MB();
            bool paved = surf == 'A' || surf == 'F' || surf == 'R' || surf == 'U';
            int roadMat = surf == 'D' ? M_DIRT : surf == 'M' ? M_MUD : M_ASPH;
            float curbW = surf == 'U' ? 0.6f : 0.9f;
            float edge = !paved ? 0f : surf == 'U' ? 0.9f : 1.2f;
            System.Func<int, float> hw = i => wid[i] * 0.5f;

            mb.Strip(L(i => -hw(i), rel(0)), L(i => hw(i), rel(0)), s, roadMat, false);
            if (paved)
            {
                mb.Strip(L(i => -hw(i) - curbW, rel(0.03f)), L(i => -hw(i), rel(0.03f)), s, M_CURB, false);
                mb.Strip(L(i => hw(i), rel(0.03f)), L(i => hw(i) + curbW, rel(0.03f)), s, M_CURB, false);
                mb.Strip(L(i => -hw(i) - edge, rel(0)), L(i => -hw(i) - curbW, rel(0)), s, M_ASPH, false);
                mb.Strip(L(i => hw(i) + curbW, rel(0)), L(i => hw(i) + edge, rel(0)), s, M_ASPH, false);
            }

            if (surf == 'A' || surf == 'F' || surf == 'D' || surf == 'M')
            {
                // terraplén: el faldón baja en talud 1:1,5 hasta el suelo (en la subida de tierra se lee como loma)
                System.Func<int, float> spread = i => Mathf.Clamp(1.5f * (pos[i].y - GroundY), 0f, 12f);
                foreach (int side in new[] { -1, 1 })
                {
                    int sd = side;
                    var top = L(i => sd * (hw(i) + edge), rel(0));
                    var bot = L(i => sd * (hw(i) + edge + spread(i)), abs(GroundY - 0.02f));
                    if (sd < 0) mb.Strip(bot, top, s, M_SKIRT, false); else mb.Strip(top, bot, s, M_SKIRT, false);
                }
            }
            // 2026-11-09: barrera de energía APAGADA a pedido ("luces led pequeñas, no esa barrera"); el borde lo marcan las tachas LED de TrackLights
            if (EnergyBarrier && (surf == 'A' || surf == 'F'))
            {
                foreach (int side in new[] { -1, 1 })
                {
                    int sd = side;
                    mb.Strip(L(i => sd * (hw(i) + edge), rel(0)), L(i => sd * (hw(i) + edge), rel(0.9f)), s, M_WALL, true);
                }
            }
            if (surf == 'R')
            {
                // trinchera: muros desde la calzada hasta 0,9 m sobre el terreno + coronamiento a nivel de suelo
                foreach (int side in new[] { -1, 1 })
                {
                    int sd = side;
                    mb.Strip(L(i => sd * (hw(i) + edge), i => Mathf.Min(pos[i].y, GroundY)),
                             L(i => sd * (hw(i) + edge), i => Mathf.Max(pos[i].y, GroundY) + 0.9f), s, M_TRENCH, true);
                    var a = L(i => sd * (hw(i) + edge), abs(GroundY + 0.01f));
                    var b = L(i => sd * (hw(i) + edge + 2.5f), abs(GroundY + 0.01f));
                    if (sd < 0) mb.Strip(b, a, s, M_SKIRT, false); else mb.Strip(a, b, s, M_SKIRT, false);
                }
            }
            // U: solo calzada; las paredes son los vidrios del subnivel (BuildSubnivelNorte)

            var go = MakeMeshObject(string.Format("Sec_{0:00}_{1}", k, surf), root.transform, mb, mats, true);

            if (surf == 'F')
            {
                var wb = new MB();
                wb.Strip(L(i => -(hw(i) + edge), rel(0.15f)), L(i => hw(i) + edge, rel(0.15f)), s, M_WATER, false);
                MakeMeshObject(string.Format("Water_{0:00}", k), go.transform, wb, mats, false);
            }
        }

        // ---- suelo exterior (fuera del Lot, sin tapar el mar ni la trinchera) ----
        var grass = LoadOrCreateGrass();
        float zS = BuildSubnivelNorte.LotEdgeS, zN = BuildSubnivelNorte.LotEdgeN;
        Ground("Track_Ground_W1", root, -205, CreekX0, -58, 130, grass);
        Ground("Track_Ground_W2", root, CreekX1, -80, -58, 130, grass);
        Ground("Track_Ground_W3", root, CreekX0, CreekX1, CreekZN, 130, grass);
        Ground("Track_Ground_WM", root, -80, -55, -14, zS, grass);
        Ground("Track_Ground_WMN", root, -80, -RampTop, zS, zN, grass);
        Ground("Track_Ground_N", root, -80, 125, zN, 130, grass);
        Ground("Track_Ground_E", root, RampTop, 125, -14, zN, grass);
        Ground("Track_Ground_EM", root, 55, RampTop, -14, zS, grass);
        var cliffMat = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/GB_Sand.mat");
        MakeCube("Track_Cliff_W", root.transform, new Vector3(-80.1f, -4.2f, -36f), new Vector3(0.2f, 8.5f, 44f), cliffMat);
        BuildCoast(root, cliffMat, grass);
        BuildTunnelPortals(root);
        MakeCube("Track_Cliff_SW", root.transform, new Vector3(-70f, -4.2f, -14.1f), new Vector3(20f, 8.5f, 0.2f), cliffMat);
        MakeCube("Track_Cliff_SE", root.transform, new Vector3(70f, -4.2f, -14.1f), new Vector3(20f, 8.5f, 0.2f), cliffMat);

        // ---- línea de meta + 12 checkpoints (desde la meta, por longitud) ----
        int startI = 0; float bd = float.MaxValue;
        for (int i = 0; i < N; i++) { float d = Vector2.Distance(posL[i], new Vector2(-80, 20)); if (d < bd) { bd = d; startI = i; } }
        var line0 = GameObject.CreatePrimitive(PrimitiveType.Cube); line0.name = "StartFinishLine";
        line0.transform.SetParent(root.transform);
        line0.transform.position = pos[startI] + Vector3.up * 0.04f;
        line0.transform.rotation = Quaternion.LookRotation(new Vector3(T[startI].x, 0, T[startI].z));
        line0.transform.localScale = new Vector3(wid[startI], 0.02f, 1.2f);
        line0.GetComponent<Renderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/BimboMansion/Materials/Interior/Neon_Pink.mat");
        Object.DestroyImmediate(line0.GetComponent<Collider>());

        var cpMat = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/Track_CP.mat");
        for (int c = 0; c < 12; c++)
        {
            float target = (S[startI] + length * c / 12f) % length;
            int idx = 0; float best = float.MaxValue;
            for (int i = 0; i < N; i++) { float d = Mathf.Abs(S[i] - target); if (d < best) { best = d; idx = i; } }
            var cp = GameObject.CreatePrimitive(PrimitiveType.Cube); cp.name = string.Format("CP_{0:00}", c);
            cp.transform.SetParent(root.transform);
            cp.transform.position = pos[idx] + Vector3.up * 1.5f;
            cp.transform.rotation = Quaternion.LookRotation(new Vector3(T[idx].x, 0, T[idx].z));
            cp.transform.localScale = new Vector3(wid[idx] + 2f, 3f, 0.6f);
            var col = cp.GetComponent<BoxCollider>(); col.isTrigger = true;
            var r = cp.GetComponent<Renderer>(); r.sharedMaterial = cpMat; r.enabled = false;
        }

        // ---- zonas DRS (triggers invisibles; la lógica Udon los usará después) ----
        var drsMat = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/Track_CP.mat");
        for (int z = 0; z < DrsXZ.GetLength(0); z++)
            for (int e = 0; e < 2; e++)
            {
                int idx = segStart[PtIndex(DrsXZ[z, 2 * e], DrsXZ[z, 2 * e + 1])];
                var d = GameObject.CreatePrimitive(PrimitiveType.Cube);
                d.name = string.Format("DRS_{0}_{1}", z + 1, e == 0 ? "Activa" : "Fin");
                d.transform.SetParent(root.transform);
                d.transform.position = pos[idx] + Vector3.up * 1.5f;
                d.transform.rotation = Quaternion.LookRotation(new Vector3(T[idx].x, 0, T[idx].z));
                d.transform.localScale = new Vector3(wid[idx] + 2f, 3f, 0.6f);
                d.GetComponent<BoxCollider>().isTrigger = true;
                var rr = d.GetComponent<Renderer>(); rr.sharedMaterial = drsMat; rr.enabled = false;
            }

        // ---- métricas ----
        var sb = new StringBuilder();
        var cnt2 = new Dictionary<char, float>();
        for (int i = 0; i < N; i++)
        {
            char c = Pts[segL[i]].s; float d = Vector3.Distance(pos[i], pos[(i + 1) % N]);
            cnt2[c] = (cnt2.ContainsKey(c) ? cnt2[c] : 0f) + d;
        }
        sb.AppendFormat("Longitud {0:F1} m, {1} muestras, {2} secciones; {3}\n", length, N, n, oldNote);
        foreach (var kv in cnt2) sb.AppendFormat("  {0}: {1:F0} m\n", kv.Key, kv.Value);

        // radio de curvatura vs. medio ancho total (si el radio es menor, el borde interior se pliega)
        float worst = 1e9f; int wi = 0; float minR = 1e9f; int ri = 0;
        for (int i = 0; i < N; i++)
        {
            Vector3 a = T[(i + N - 2) % N], b = T[(i + 2) % N];
            float ang = Mathf.Deg2Rad * Vector3.Angle(new Vector3(a.x, 0, a.z), new Vector3(b.x, 0, b.z));
            float ds = S[(i + 2) % N] - S[(i + N - 2) % N]; if (ds < 0) ds += length;
            if (ang < 1e-4f) continue;
            float rad = ds / ang;
            char c = Pts[segL[i]].s;
            float half = wid[i] * 0.5f + (c == 'U' ? 0.9f : c == 'D' || c == 'M' ? 0f : 1.2f);
            float margin = rad - half;
            if (rad < minR) { minR = rad; ri = i; }
            if (margin < worst) { worst = margin; wi = i; }
        }
        sb.AppendFormat("Radio mínimo {0:F1} m en sección {1} ({2:F0},{3:F0}); margen mínimo radio - medio ancho {4:F1} m en sección {5} {6}\n",
            minR, segL[ri], pos[ri].x, pos[ri].z, worst, segL[wi], worst < 1.5f ? "<<< BORDE INTERIOR SE PLEGA" : "OK");

        // rectas a fondo (radio > 50 m sostenido) y la curva más cerrada en los 60 m siguientes = zonas de frenada
        var radArr = new float[N];
        for (int i = 0; i < N; i++)
        {
            Vector3 a = T[(i + N - 3) % N], b = T[(i + 3) % N];
            float ang = Mathf.Deg2Rad * Vector3.Angle(new Vector3(a.x, 0, a.z), new Vector3(b.x, 0, b.z));
            float ds = S[(i + 3) % N] - S[(i + N - 3) % N]; if (ds < 0) ds += length;
            radArr[i] = ang < 1e-4f ? 1e6f : ds / ang;
        }
        int st = 0; while (radArr[st] > 50f) st++;
        var straights = new List<(float len, int end)>();
        float run = 0; int cur = -1;
        for (int q = 1; q <= N; q++)
        {
            int i = (st + q) % N; float d = S[i] - S[(i + N - 1) % N]; if (d < 0) d += length;
            if (radArr[i] > 50f) { run += d; cur = i; }
            else { if (run > 0) straights.Add((run, cur)); run = 0; }
        }
        straights.Sort((p, q2) => q2.len.CompareTo(p.len));
        sb.Append("Rectas -> frenada (radio mínimo en los 60 m siguientes):\n");
        int zonas = 0;
        for (int q = 0; q < Mathf.Min(6, straights.Count); q++)
        {
            int e = straights[q].end; float rmin = 1e6f; float acc = 0; int k2 = e;
            while (acc < 60f) { int nx = (k2 + 1) % N; float d = S[nx] - S[k2]; if (d < 0) d += length; acc += d; k2 = nx; rmin = Mathf.Min(rmin, radArr[k2]); }
            bool zona = straights[q].len >= 60f && rmin < 25f; if (zona) zonas++;
            sb.AppendFormat("  {0,5:F0} m hasta sección {1} ({2:F0},{3:F0}) -> curva R {4:F0} m {5}\n", straights[q].len, segL[e], pos[e].x, pos[e].z, rmin, zona ? "ZONA DE ADELANTAMIENTO" : "");
        }
        sb.AppendFormat("Zonas de adelantamiento (recta a fondo >= 60 m + frenada a R < 25 m): {0} {1}\n", zonas, zonas < 4 ? "<<< POCAS" : "OK");

        float minClear = 1e9f; int ci = 0, cj = 0;
        for (int i = 0; i < N; i++)
            for (int j = i + 1; j < N; j++)
            {
                float da = Mathf.Abs(S[j] - S[i]); da = Mathf.Min(da, length - da);
                if (da < 40f) continue;
                float d = Vector2.Distance(posL[i], posL[j]) - (wid[i] + wid[j]) * 0.5f - 2.4f;
                if (d < minClear) { minClear = d; ci = i; cj = j; }
            }
        sb.AppendFormat("Separación mínima entre tramos lejanos (borde a borde) {0:F1} m (secciones {1} y {2}) {3}\n", minClear, segL[ci], segL[cj], minClear < 4f ? "<<< MUY CERCA" : "OK");

        float maxSlope = 0; int si = 0;
        for (int i = 0; i < N; i++) { float sl = Mathf.Abs(T[i].y) / Mathf.Max(0.01f, new Vector2(T[i].x, T[i].z).magnitude); if (sl > maxSlope) { maxSlope = sl; si = i; } }
        sb.AppendFormat("Pendiente máxima {0:P0} en sección {1} ({2}) en ({4:F1},{5:F2},{6:F1}) {3}\n", maxSlope, segL[si], Pts[segL[si]].s, maxSlope > 0.2f ? "<<< DEMASIADO EMPINADA" : "OK", pos[si].x, pos[si].y, pos[si].z);
        for (int d = -2; d <= 2; d++) { int j = (si + d + N) % N; sb.AppendFormat("    muestra {0}: S={1:F1} y={2:F2} yLin={5:F2} xz=({3:F1},{4:F1})\n", j, S[j], pos[j].y, pos[j].x, pos[j].z, yL[j]); }

        float minU = 1e9f, maxU = -1e9f;
        for (int i = 0; i < N; i++) { char c = Pts[segL[i]].s; if (c == 'U' || (c == 'R' && Mathf.Abs(pos[i].x) < 30.5f)) { minU = Mathf.Min(minU, pos[i].y); maxU = Mathf.Max(maxU, pos[i].y); } }
        sb.AppendFormat("Altura dentro del subnivel {0:F2}..{1:F2} (piso -4,10, techo -0,45) {2}\n", minU, maxU, minU < -4.1f ? "<<< BAJO EL PISO" : "OK");

        // choque con la casa/escenario: caja del vehículo (ancho de calzada x 2,2 m de alto) a lo largo del eje
        Physics.SyncTransforms();
        var hits = new Dictionary<string, string>();
        for (int i = 0; i < N; i += 2)
        {
            var rot = Quaternion.LookRotation(new Vector3(T[i].x, 0, T[i].z));
            var cols = Physics.OverlapBox(pos[i] + Vector3.up * 1.5f, new Vector3(wid[i] * 0.5f, 1.1f, 0.5f), rot, ~0, QueryTriggerInteraction.Ignore);
            foreach (var col in cols)
            {
                if (col.transform.IsChildOf(root.transform)) continue;
                string key = GetPath(col.transform);
                if (!hits.ContainsKey(key)) hits[key] = string.Format("sección {0} ({1:F0},{2:F0})", segL[i], pos[i].x, pos[i].z);
            }
        }
        if (hits.Count == 0) sb.Append("Choques con la escena: ninguno OK\n");
        else foreach (var kv in hits) sb.AppendFormat("<<< CHOCA con {0} en {1}\n", kv.Key, kv.Value);

        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        AssetDatabase.SaveAssets();
        return sb.ToString();
    }

    // costa oeste: mar, acantilado, riachuelo con puente y cascada, marina tipo Mónaco
    static void BuildCoast(GameObject root, Material cliffMat, Material grass)
    {
        System.Func<string, Material> M = n => AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/" + n + ".mat");
        var ocean = GameObject.Find("BimboMansion_Graybox/01_TerrainSea/Ocean");
        var seaMat = ocean != null ? ocean.GetComponent<Renderer>().sharedMaterial : M("GB_Water");
        var water = M("GB_Water"); var white = M("GB_Floor"); var wall = M("GB_Wall"); var pink = M("GB_Pink");
        var chrome = M("GB_Chrome"); var dark = M("GB_Dark"); var barbie = M("GB_Barbie");

        var coast = new GameObject("Costa"); coast.transform.SetParent(root.transform);
        System.Action<string, Vector3, Vector3, Material, bool> B = (n, c, sz, m, col) =>
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cube); g.name = n;
            g.transform.SetParent(coast.transform); g.transform.position = c; g.transform.localScale = sz;
            g.GetComponent<Renderer>().sharedMaterial = m;
            if (!col) Object.DestroyImmediate(g.GetComponent<Collider>());
        };
        System.Action<string, float, float, float, float, float, float, Material, bool> Box = (n, x0, x1, y0, y1, z0, z1, m, col) =>
            B(n, new Vector3((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2), new Vector3(x1 - x0, y1 - y0, z1 - z0), m, col);

        // mar ampliado (el Ocean original cubre x -80..80, z -40..-15)
        Box("Mar_Oeste", -230, -80, SeaTop - 0.3f, SeaTop, -120, CoastZ, seaMat, false);
        Box("Mar_Sur", -80, 80, SeaTop - 0.3f, SeaTop, -120, -40, seaMat, false);
        // acantilado sur (con hueco para la cascada)
        Box("Acantilado_S1", -205, CreekX0, SeaTop - 0.3f, GroundY, CoastZ - 0.2f, CoastZ, cliffMat, true);
        Box("Acantilado_S2", CreekX1, -80, SeaTop - 0.3f, GroundY, CoastZ - 0.2f, CoastZ, cliffMat, true);
        Box("Acantilado_S3", CreekX0, CreekX1, SeaTop - 0.3f, CreekBed, CoastZ - 0.2f, CoastZ, cliffMat, true);

        // riachuelo
        Box("Riachuelo_Lecho", CreekX0, CreekX1, CreekBed - 0.2f, CreekBed, CoastZ, CreekZN, cliffMat, true);
        Box("Riachuelo_OrillaW", CreekX0 - 0.3f, CreekX0, CreekBed, GroundY, CoastZ, CreekZN, cliffMat, true);
        Box("Riachuelo_OrillaE", CreekX1, CreekX1 + 0.3f, CreekBed, GroundY, CoastZ, CreekZN, cliffMat, true);
        Box("Riachuelo_Naciente", CreekX0, CreekX1, CreekBed, GroundY, CreekZN, CreekZN + 0.3f, cliffMat, true);
        Box("Riachuelo_Agua", CreekX0, CreekX1, CreekWater - 0.02f, CreekWater, CoastZ, CreekZN, water, false);
        // puente (la pista cruza en z ~ -41,6): tablero bajo la calzada
        Box("Puente_Tablero", CreekX0 - 0.6f, CreekX1 + 0.6f, -0.45f, 0.2f, -48.5f, -35f, wall, true);
        Box("Puente_ArcoNeon_S", CreekX0, CreekX1, -0.6f, -0.45f, -48.4f, -48.2f, pink, false);
        Box("Puente_ArcoNeon_N", CreekX0, CreekX1, -0.6f, -0.45f, -35.3f, -35.1f, pink, false);
        // cascada: lámina de agua por la cara del acantilado + espuma abajo
        Box("Cascada", CreekX0 + 0.2f, CreekX1 - 0.2f, SeaTop, CreekWater, CoastZ - 0.35f, CoastZ - 0.25f, water, false);
        Box("Cascada_Espuma", CreekX0 - 2f, CreekX1 + 2f, SeaTop, SeaTop + 0.08f, CoastZ - 5f, CoastZ - 0.2f, white, false);

        BuildMarina(coast, Box);
    }

    // ---- MARINA (2026-11-09, prueba en VR: "la marina está a desnivel con la pista, no se ve y queda sumergida") ----
    // Antes: muelle a 1 m sobre el mar (-6,9), 8 m bajo la recta, y las olas Gerstner la tapaban.
    // Ahora: dársena cerrada como el puerto de Mónaco, con su propia agua calma a 1,1 m bajo la recta de meta,
    // rompeolas al sur, muelles transitables al ras del jardín, pantalanes y yates 2049 flotando junto a la pista.
    public const float MarinaWater = -1.1f;
    static void BuildMarina(GameObject coast, System.Action<string, float, float, float, float, float, float, Material, bool> Box)
    {
        System.Func<string, Material> I = n => AssetDatabase.LoadAssetAtPath<Material>("Assets/BimboMansion/Materials/Interior/" + n + ".mat");
        var black = I("M_BlackLacquer"); var marble = I("M_MarbleFloor"); var chrome = I("M_Chrome"); var glass = I("M_Glass");
        var pink = I("Neon_Pink"); var cyan = I("Neon_Cyan");
        var calm = MarinaWaterMat();
        float W = MarinaWater, quayTop = -0.15f, x0 = -79.9f, x1 = -42f, zS = -42f, zN = -14.5f;

        var mg = new GameObject("Marina"); mg.transform.SetParent(coast.transform);
        System.Action<string, float, float, float, float, float, float, Material, bool> MB2 = (n, a, b, c, d, e, f, m, col) =>
        {
            Box(n, a, b, c, d, e, f, m, col);
            var g = coast.transform.Find(n); if (g != null) g.SetParent(mg.transform, true);
        };
        // fondo de la dársena (tapa el mar de abajo) y agua calma (Plane subdividido: las olas suaves del shader necesitan vértices)
        MB2("Marina_Fondo", x0, x1, SeaTop - 0.6f, W - 2.6f, zS + 2.5f, zN, black, true);
        for (float px = x0; px < x1 - 0.01f; px += 9.5f)
            for (float pz = zS + 2.5f; pz < zN - 0.01f; pz += 9.5f)
            {
                var wp = GameObject.CreatePrimitive(PrimitiveType.Plane); wp.name = "Marina_Agua";
                wp.transform.SetParent(mg.transform);
                float sx = Mathf.Min(9.5f, x1 - px), sz = Mathf.Min(9.5f, zN - pz);
                wp.transform.position = new Vector3(px + sx * 0.5f, W, pz + sz * 0.5f); wp.transform.localScale = new Vector3(sx / 10f, 1, sz / 10f);
                wp.GetComponent<Renderer>().sharedMaterial = calm; Object.DestroyImmediate(wp.GetComponent<Collider>());
            }
        // muros de la dársena: rompeolas al sur (con paseo arriba) y espigón al este; el oeste es el acantilado de la recta
        MB2("Marina_Rompeolas", x0, x1, SeaTop - 1f, quayTop + 0.5f, zS, zS + 2.5f, black, true);
        MB2("Marina_Rompeolas_Paseo", x0, x1, quayTop + 0.5f, quayTop + 0.55f, zS + 0.1f, zS + 2.4f, marble, true);
        MB2("Marina_Rompeolas_LED", x0, x1, quayTop + 0.3f, quayTop + 0.36f, zS + 2.5f, zS + 2.56f, pink, false);
        MB2("Marina_Espigon", x1 - 2.5f, x1, SeaTop - 1f, quayTop + 0.5f, zS, zN, black, true);
        MB2("Marina_Espigon_Paseo", x1 - 2.4f, x1 - 0.1f, quayTop + 0.5f, quayTop + 0.55f, zS, zN, marble, true);
        MB2("Marina_Espigon_LED", x1 - 2.56f, x1 - 2.5f, quayTop + 0.3f, quayTop + 0.36f, zS + 2.5f, zN, pink, false);
        // muelles al ras del jardín: norte (pegado a la casa) y oeste (pegado a la recta de meta)
        MB2("Marina_Muelle_N", x0, x1 - 2.5f, W - 2.6f, quayTop, -18.5f, zN, marble, true);
        MB2("Marina_Muelle_N_LED", x0, x1 - 2.5f, quayTop - 0.35f, quayTop - 0.29f, -18.56f, -18.5f, cyan, false);
        MB2("Marina_Muelle_O", x0, x0 + 4f, W - 2.6f, quayTop, zS + 2.5f, -18.5f, marble, true);
        MB2("Marina_Muelle_O_LED", x0 + 4f, x0 + 4.06f, quayTop - 0.35f, quayTop - 0.29f, zS + 2.5f, -18.5f, cyan, false);
        // pantalanes flotantes con borde LED
        foreach (float px in new[] { -71f, -61.5f, -52f })
        {
            MB2("Marina_Pantalan_" + (int)-px, px - 1f, px + 1f, W - 0.3f, W + 0.35f, -35.5f, -18.5f, marble, true);
            MB2("Marina_Pantalan_LED_" + (int)-px, px - 1.03f, px + 1.03f, W + 0.12f, W + 0.17f, -35.5f, -18.5f, cyan, false);
        }
        // faro en la punta del rompeolas, con anillo neón y luz
        var faro = GameObject.CreatePrimitive(PrimitiveType.Cylinder); faro.name = "Marina_Faro";
        faro.transform.SetParent(mg.transform); faro.transform.position = new Vector3(x1 - 1.25f, quayTop + 0.55f + 3.5f, zS + 1.25f);
        faro.transform.localScale = new Vector3(1.5f, 3.5f, 1.5f); faro.GetComponent<Renderer>().sharedMaterial = black;
        var anillo = GameObject.CreatePrimitive(PrimitiveType.Cylinder); anillo.name = "Marina_Faro_Neon";
        anillo.transform.SetParent(mg.transform); anillo.transform.position = new Vector3(x1 - 1.25f, quayTop + 0.55f + 7.2f, zS + 1.25f);
        anillo.transform.localScale = new Vector3(1.7f, 0.25f, 1.7f); anillo.GetComponent<Renderer>().sharedMaterial = pink; Object.DestroyImmediate(anillo.GetComponent<Collider>());
        var fl = new GameObject("Marina_Faro_Luz"); fl.transform.SetParent(mg.transform); fl.transform.position = anillo.transform.position + Vector3.up * 0.6f;
        var l = fl.AddComponent<Light>(); l.type = LightType.Point; l.range = 18f; l.intensity = 2f; l.color = new Color(1f, 0.3f, 0.75f); l.lightmapBakeType = LightmapBakeType.Baked; l.shadows = LightShadows.None;
        // luces de la dársena (horneadas): charcos rosa y cian sobre el agua
        int nl = 0;
        foreach (var lp in new[] { new Vector3(-72f, 3f, -20f), new Vector3(-56f, 3f, -20f), new Vector3(-64f, 3f, -33f), new Vector3(-48f, 3f, -33f) })
        {
            var lg = new GameObject("Marina_Luz_" + nl); lg.transform.SetParent(mg.transform); lg.transform.position = lp;
            var ll = lg.AddComponent<Light>(); ll.type = LightType.Point; ll.range = 14f; ll.intensity = 1.6f; ll.lightmapBakeType = LightmapBakeType.Baked; ll.shadows = LightShadows.None;
            ll.color = nl % 2 == 0 ? new Color(1f, 0.3f, 0.75f) : new Color(0.25f, 0.95f, 1f); nl++;
        }
        // yates 2049: casco de laca negra con proa, franja de neón, cubierta cromada y cabina de vidrio
        var yates = new[] { (-66.2f, -23.5f, 9f, 0f), (-66.2f, -30.5f, 8f, 0f), (-56.8f, -23.5f, 8f, 180f), (-56.8f, -31f, 10f, 180f), (-47.2f, -26f, 9f, 0f), (-62f, -38f, 16f, 90f) };
        var neons = new[] { pink, cyan };
        for (int k = 0; k < yates.Length; k++)
        {
            var y = yates[k];
            Yacht(mg.transform, "Yate_" + k, new Vector3(y.Item1, W, y.Item2), y.Item3, y.Item3 > 12f ? 4.2f : 3f, y.Item4, black, chrome, glass, neons[k % 2]);
        }
    }

    // ---- PORTALES DEL TÚNEL (2026-11-09, prueba en VR: "el túnel tiene el techo sin collider y no se ve la entrada") ----
    // Cada boca (x = ±30) era una ranura oscura al fondo de la trinchera. Ahora: techo transitable de 8 m sobre la
    // trinchera (con collider, al ras del jardín), frente negro con marco de neón alrededor de la boca, arco con letrero
    // que asoma 5 m sobre el suelo (se ve desde lejos) y luces en la entrada.
    static void BuildTunnelPortals(GameObject root)
    {
        System.Func<string, Material> I = n => AssetDatabase.LoadAssetAtPath<Material>("Assets/BimboMansion/Materials/Interior/" + n + ".mat");
        var black = I("M_BlackLacquer"); var pink = I("Neon_Pink"); var cyan = I("Neon_Cyan"); var marble = I("M_MarbleFloor");
        var pg = new GameObject("Tunel_Portales"); pg.transform.SetParent(root.transform);
        const float zA = 52.2f, zB = 61.3f, roofTop = GroundY, roofBot = -0.45f, depth = 8f;
        foreach (int side in new[] { -1, 1 })
        {
            string sfx = side < 0 ? "Oeste" : "Este";
            float xin = side * 30f, xout = side * (30f + depth);
            float xa = Mathf.Min(xin, xout), xb = Mathf.Max(xin, xout);
            var g = new GameObject("Portal_" + sfx); g.transform.SetParent(pg.transform);
            System.Action<string, Vector3, Vector3, Material, bool> P = (n, c, s, m, col) =>
            {
                var q = GameObject.CreatePrimitive(PrimitiveType.Cube); q.name = n; q.transform.SetParent(g.transform);
                q.transform.position = c; q.transform.localScale = s; q.GetComponent<Renderer>().sharedMaterial = m;
                if (!col) Object.DestroyImmediate(q.GetComponent<Collider>());
            };
            float zc = (zA + zB) * 0.5f, zl = zB - zA;
            // techo (losa transitable) y cielorraso con barras de luz
            P("Techo", new Vector3((xa + xb) * 0.5f, (roofTop + roofBot) * 0.5f, zc), new Vector3(xb - xa, roofTop - roofBot, zl), black, true);
            P("Techo_Piso", new Vector3((xa + xb) * 0.5f, roofTop + 0.01f, zc), new Vector3(xb - xa, 0.02f, zl), marble, false);
            for (int b = 0; b < 3; b++)
                P("Techo_Luz_" + b, new Vector3(xin + side * (1.5f + b * 2.5f), roofBot - 0.03f, zc), new Vector3(0.25f, 0.05f, zl - 1.2f), b == 1 ? pink : cyan, false);
            // frente: dintel grueso sobre la boca + marco de neón rosa alrededor de la abertura
            float xf = xout;
            P("Frente_Dintel", new Vector3(xf, roofBot + 0.3f, zc), new Vector3(0.6f, 0.6f, zl + 0.6f), black, true);
            P("Frente_Neon_Arriba", new Vector3(xf - side * 0.31f, roofBot - 0.05f, zc), new Vector3(0.06f, 0.1f, zl - 0.4f), pink, false);
            foreach (float zz in new[] { zA + 0.25f, zB - 0.25f })
                P("Frente_Neon_Lado", new Vector3(xf - side * 0.31f, (roofBot + TF) * 0.5f, zz), new Vector3(0.06f, roofBot - TF - 0.1f, 0.1f), pink, false);
            // arco que asoma sobre el jardín: dos pilares y viga con letrero, filo cian
            foreach (float zz in new[] { zA - 0.6f, zB + 0.6f })
            {
                P("Arco_Pilar", new Vector3(xf, roofTop + 2.6f, zz), new Vector3(0.7f, 5.2f, 0.7f), black, true);
                P("Arco_Pilar_Neon", new Vector3(xf - side * 0.36f, roofTop + 2.6f, zz), new Vector3(0.04f, 5.0f, 0.12f), cyan, false);
            }
            P("Arco_Viga", new Vector3(xf, roofTop + 4.6f, zc), new Vector3(0.7f, 1.4f, zl + 1.9f), black, false);
            P("Arco_Viga_Neon_Abajo", new Vector3(xf - side * 0.36f, roofTop + 3.92f, zc), new Vector3(0.04f, 0.06f, zl + 1.9f), pink, false);
            P("Arco_Viga_Neon_Arriba", new Vector3(xf - side * 0.36f, roofTop + 5.28f, zc), new Vector3(0.04f, 0.06f, zl + 1.9f), pink, false);
            var tg = new GameObject("Arco_Letrero"); tg.transform.SetParent(g.transform);
            tg.transform.SetPositionAndRotation(new Vector3(xf - side * 0.4f, roofTop + 4.6f, zc), Quaternion.Euler(0, side < 0 ? 90f : -90f, 0));
            var tm = tg.AddComponent<TMPro.TextMeshPro>(); tm.text = "BLACKROSE TUNNEL"; tm.fontSize = 9f; tm.alignment = TMPro.TextAlignmentOptions.Center;
            tm.color = new Color(1f, 0.45f, 0.85f); tm.enableWordWrapping = false; tm.rectTransform.sizeDelta = new Vector2(zl + 1.5f, 1.2f);
            // luces en la boca (horneadas)
            foreach (float zz in new[] { zA + 1.5f, zB - 1.5f })
            {
                var lg = new GameObject("Boca_Luz"); lg.transform.SetParent(g.transform); lg.transform.position = new Vector3(xf + side * 1.5f, roofBot - 0.6f, zz);
                var l = lg.AddComponent<Light>(); l.type = LightType.Point; l.range = 11f; l.intensity = 1.8f; l.color = new Color(1f, 0.4f, 0.8f);
                l.lightmapBakeType = LightmapBakeType.Baked; l.shadows = LightShadows.None;
            }
        }
    }

    static Material MarinaWaterMat()
    {
        string p = "Assets/BimboMansion/Exterior/Marina_Water.mat";
        var src = AssetDatabase.LoadAssetAtPath<Material>("Assets/BimboMansion/Exterior/Ocean.mat");
        var m = AssetDatabase.LoadAssetAtPath<Material>(p);
        if (m == null) { m = src != null ? new Material(src) : new Material(Shader.Find("Standard")); AssetDatabase.CreateAsset(m, p); }
        else if (src != null) m.CopyPropertiesFromMaterial(src);
        if (m.HasProperty("_WaveAmp")) m.SetFloat("_WaveAmp", 0.04f);     // agua de puerto: casi quieta
        if (m.HasProperty("_FoamAmount")) m.SetFloat("_FoamAmount", 0f);
        if (m.HasProperty("_NormalScale")) m.SetFloat("_NormalScale", 0.18f);
        EditorUtility.SetDirty(m); return m;
    }

    // casco con proa en punta (loft de cubierta a quilla), franja neón, cubierta y cabina
    static void Yacht(Transform parent, string name, Vector3 waterPos, float L, float Wd, float yaw, Material hull, Material deck, Material glass, Material neon)
    {
        var g = new GameObject(name); g.transform.SetParent(parent); g.transform.SetPositionAndRotation(waterPos, Quaternion.Euler(0, yaw, 0));
        System.Func<float, float, Vector2[]> Outline = (w, l) => new[] {
            new Vector2(-w / 2, -l / 2), new Vector2(w / 2, -l / 2), new Vector2(w / 2, l * 0.12f), new Vector2(w * 0.32f, l * 0.36f),
            new Vector2(0, l / 2), new Vector2(-w * 0.32f, l * 0.36f), new Vector2(-w / 2, l * 0.12f) };
        var top = Outline(Wd, L); var bot = Outline(Wd * 0.55f, L * 0.86f);
        float yTop = 0.95f, yBot = -0.55f;
        var v = new List<Vector3>(); var t = new List<int>();
        int n = top.Length;
        for (int i = 0; i < n; i++)
        {
            int j = (i + 1) % n; int b0 = v.Count;
            v.Add(new Vector3(top[i].x, yTop, top[i].y)); v.Add(new Vector3(top[j].x, yTop, top[j].y));
            v.Add(new Vector3(bot[i].x, yBot, bot[i].y)); v.Add(new Vector3(bot[j].x, yBot, bot[j].y));
            t.AddRange(new[] { b0, b0 + 2, b0 + 1, b0 + 1, b0 + 2, b0 + 3 });
        }
        int c0 = v.Count; foreach (var p in top) v.Add(new Vector3(p.x, yTop, p.y));
        for (int i = 1; i < n - 1; i++) t.AddRange(new[] { c0, c0 + i + 1, c0 + i });
        // orientación: si la cara apunta adentro, invertir (se chequea con la primera cara lateral)
        var nrm0 = Vector3.Cross(v[t[1]] - v[t[0]], v[t[2]] - v[t[0]]);
        var mid0 = (v[t[0]] + v[t[1]] + v[t[2]]) / 3f;
        if (Vector3.Dot(nrm0, new Vector3(mid0.x, 0, mid0.z)) < 0) for (int q = 0; q < t.Count; q += 3) { int tmp = t[q + 1]; t[q + 1] = t[q + 2]; t[q + 2] = tmp; }
        var mesh = new Mesh { name = name + "_Casco" }; mesh.SetVertices(v); mesh.SetTriangles(t, 0); mesh.RecalculateNormals(); mesh.RecalculateBounds();
        AssetDatabase.CreateAsset(mesh, MeshDir + "/" + name + "_Casco.asset");
        var hg = new GameObject("Casco"); hg.transform.SetParent(g.transform, false);
        hg.AddComponent<MeshFilter>().sharedMesh = mesh; hg.AddComponent<MeshRenderer>().sharedMaterial = hull;
        var mc = hg.AddComponent<MeshCollider>(); mc.sharedMesh = mesh; mc.convex = true;
        System.Action<string, Vector3, Vector3, Material, bool> P = (pn, c, s, m, col) =>
        {
            var q = GameObject.CreatePrimitive(PrimitiveType.Cube); q.name = pn; q.transform.SetParent(g.transform, false);
            q.transform.localPosition = c; q.transform.localScale = s; q.GetComponent<Renderer>().sharedMaterial = m;
            if (!col) Object.DestroyImmediate(q.GetComponent<Collider>());
        };
        P("Franja", new Vector3(0, 0.55f, -L * 0.1f), new Vector3(Wd + 0.04f, 0.08f, L * 0.62f), neon, false);
        P("Cubierta", new Vector3(0, yTop + 0.03f, -L * 0.18f), new Vector3(Wd * 0.92f, 0.06f, L * 0.6f), deck, false);
        P("Cabina", new Vector3(0, yTop + 0.6f, -L * 0.1f), new Vector3(Wd * 0.7f, 1.1f, L * 0.42f), hull, true);
        P("Cabina_Vidrio", new Vector3(0, yTop + 0.7f, -L * 0.1f), new Vector3(Wd * 0.72f, 0.45f, L * 0.43f), glass, false);
        P("Cabina_Neon", new Vector3(0, yTop + 1.17f, -L * 0.1f), new Vector3(Wd * 0.72f, 0.05f, L * 0.43f), neon, false);
    }

    static string GetPath(Transform t) { return t.parent == null ? t.name : GetPath(t.parent) + "/" + t.name; }

    static void Ground(string name, GameObject root, float x0, float x1, float z0, float z1, Material m)
    {
        MakeCube(name, root.transform, new Vector3((x0 + x1) * 0.5f, GroundY - 0.5f, (z0 + z1) * 0.5f), new Vector3(x1 - x0, 1f, z1 - z0), m);
    }

    static GameObject MakeMeshObject(string name, Transform parent, MB mb, Material[] mats, bool collider)
    {
        var go = new GameObject(name); go.transform.SetParent(parent, false);
        var mesh = new Mesh { name = name };
        mesh.indexFormat = mb.v.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;
        mesh.SetVertices(mb.v); mesh.SetUVs(0, mb.uv);
        var used = new List<int>();
        for (int m = 0; m < 8; m++) if (mb.t[m].Count > 0) used.Add(m);
        mesh.subMeshCount = used.Count;
        var matArr = new Material[used.Count];
        for (int q = 0; q < used.Count; q++) { mesh.SetTriangles(mb.t[used[q]], q); matArr[q] = mats[used[q]]; }
        mesh.RecalculateNormals(); mesh.RecalculateBounds();
        AssetDatabase.CreateAsset(mesh, MeshDir + "/" + name + ".asset");
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterials = matArr;
        if (collider) go.AddComponent<MeshCollider>().sharedMesh = mesh;
        return go;
    }

    static void MakeCube(string name, Transform parent, Vector3 pos, Vector3 scale, Material m)
    {
        var c = GameObject.CreatePrimitive(PrimitiveType.Cube); c.name = name;
        c.transform.SetParent(parent); c.transform.position = pos; c.transform.localScale = scale;
        c.GetComponent<Renderer>().sharedMaterial = m;
    }

    static Material LoadOrCreateGrass()
    {
        string p = MatDir + "/Track_Grass.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(p);
        if (m == null)
        {
            m = new Material(Shader.Find("Standard")); m.color = new Color(0.55f, 0.85f, 0.62f); m.SetFloat("_Glossiness", 0.1f);
            AssetDatabase.CreateAsset(m, p);
        }
        return m;
    }

    static Material[] LoadMaterials()
    {
        System.Func<string, Material> L = n =>
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(MatDir + "/" + n + ".mat");
            if (m == null) throw new System.Exception("Falta el material " + n);
            return m;
        };
        Theme2049.Track(MatDir);   // 2049: asfalto nocturno con cuadrícula, pianos LED, barrera de energía
        return new[] { L("Track_Asphalt"), L("Track_Dirt"), L("Track_Mud"), L("Track_Curb"), L("Track_Barrier"), L("Track_Skirt"), L("Track_Water"), L("Track_Tunnel") };
    }
}
