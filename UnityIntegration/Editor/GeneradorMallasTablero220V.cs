#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace TableroSimulador.Editor
{
    public sealed class MallasTablero220V
    {
        public Mesh CuerpoModuloDin = null!;
        public Mesh PalancaBipolar = null!;
        public Mesh TornilloRanurado = null!;
        public Mesh RielDinOmega = null!;
        public Mesh GabineteBiselado = null!;
        public Mesh CuerpoMultimetro3D = null!;
        public Mesh PerillaMultimetro3D = null!;
        public Mesh BotonTestEsculpido = null!;
    }

    /// <summary>
    /// Generador procedural de mallas 3D esculpidas reales (normales limpias, biseles, cavidades de bornes,
    /// perfil riel DIN Omega 35 mm, cables curvos tubulares y multímetro 3D) persistidas en
    /// <c>Assets/_Project/GeneratedMeshes/</c> con costo $0 y 100% reutilizables (GPU Instancing / MR-Ready).
    /// </summary>
    public static class GeneradorMallasTablero220V
    {
        public const string CarpetaMallas = "Assets/_Project/GeneratedMeshes";

        private sealed class ConstructorMalla
        {
            private readonly List<Vector3> _verts = new List<Vector3>(1024);
            private readonly List<Vector3> _norms = new List<Vector3>(1024);
            private readonly List<Vector2> _uvs = new List<Vector2>(1024);
            private readonly List<int> _tris = new List<int>(2048);

            public void AgregarQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector2 uvMin, Vector2 uvMax)
            {
                Vector3 n = Vector3.Cross(b - a, c - a);
                if (n.sqrMagnitude < 1e-10f) return;
                n.Normalize();

                int baseIdx = _verts.Count;
                _verts.Add(a);
                _verts.Add(b);
                _verts.Add(c);
                _verts.Add(d);

                _norms.Add(n);
                _norms.Add(n);
                _norms.Add(n);
                _norms.Add(n);

                _uvs.Add(new Vector2(uvMin.x, uvMin.y));
                _uvs.Add(new Vector2(uvMax.x, uvMin.y));
                _uvs.Add(new Vector2(uvMax.x, uvMax.y));
                _uvs.Add(new Vector2(uvMin.x, uvMax.y));

                _tris.Add(baseIdx + 0);
                _tris.Add(baseIdx + 1);
                _tris.Add(baseIdx + 2);
                _tris.Add(baseIdx + 0);
                _tris.Add(baseIdx + 2);
                _tris.Add(baseIdx + 3);
            }

            public void AgregarCaja(Vector3 centro, Vector3 tamano)
            {
                Vector3 h = tamano * 0.5f;
                Vector3 p000 = centro + new Vector3(-h.x, -h.y, -h.z);
                Vector3 p100 = centro + new Vector3(h.x, -h.y, -h.z);
                Vector3 p110 = centro + new Vector3(h.x, h.y, -h.z);
                Vector3 p010 = centro + new Vector3(-h.x, h.y, -h.z);

                Vector3 p001 = centro + new Vector3(-h.x, -h.y, h.z);
                Vector3 p101 = centro + new Vector3(h.x, -h.y, h.z);
                Vector3 p111 = centro + new Vector3(h.x, h.y, h.z);
                Vector3 p011 = centro + new Vector3(-h.x, h.y, h.z);

                Vector2 z = Vector2.zero;
                Vector2 o = Vector2.one;

                // Frente (-Z)
                AgregarQuad(p000, p010, p110, p100, z, o);
                // Fondo (+Z)
                AgregarQuad(p101, p111, p011, p001, z, o);
                // Izquierda (-X)
                AgregarQuad(p001, p011, p010, p000, z, o);
                // Derecha (+X)
                AgregarQuad(p100, p110, p111, p101, z, o);
                // Arriba (+Y)
                AgregarQuad(p010, p011, p111, p110, z, o);
                // Abajo (-Y)
                AgregarQuad(p001, p000, p100, p101, z, o);
            }

            /// <summary>
            /// Agrega una caja con bisel frontal/perimetral (tronco de pirámide frontal + cuerpo base).
            /// </summary>
            public void AgregarCajaBiseladaFrontal(Vector3 centro, Vector3 tamano, float bisel)
            {
                float b = Mathf.Min(bisel, Mathf.Min(tamano.x, Mathf.Min(tamano.y, tamano.z)) * 0.25f);
                Vector3 h = tamano * 0.5f;
                float zFrente = centro.z - h.z;
                float zBisel = zFrente + b;
                float zAtras = centro.z + h.z;

                // Cuerpo principal desde zBisel hasta zAtras
                Vector3 tamBase = new Vector3(tamano.x, tamano.y, tamano.z - b);
                Vector3 cenBase = new Vector3(centro.x, centro.y, (zBisel + zAtras) * 0.5f);
                AgregarCaja(cenBase, tamBase);

                // Cara frontal reducida por el bisel
                float x0 = centro.x - h.x + b;
                float x1 = centro.x + h.x - b;
                float y0 = centro.y - h.y + b;
                float y1 = centro.y + h.y - b;

                float bx0 = centro.x - h.x;
                float bx1 = centro.x + h.x;
                float by0 = centro.y - h.y;
                float by1 = centro.y + h.y;

                Vector3 f00 = new Vector3(x0, y0, zFrente);
                Vector3 f10 = new Vector3(x1, y0, zFrente);
                Vector3 f11 = new Vector3(x1, y1, zFrente);
                Vector3 f01 = new Vector3(x0, y1, zFrente);

                Vector3 b00 = new Vector3(bx0, by0, zBisel);
                Vector3 b10 = new Vector3(bx1, by0, zBisel);
                Vector3 b11 = new Vector3(bx1, by1, zBisel);
                Vector3 b01 = new Vector3(bx0, by1, zBisel);

                Vector2 z = Vector2.zero;
                Vector2 o = Vector2.one;

                AgregarQuad(f00, f01, f11, f10, z, o);       // Cara frontal
                AgregarQuad(b01, f01, f11, b11, z, o);       // Bisel superior
                AgregarQuad(f00, b00, b10, f10, z, o);       // Bisel inferior
                AgregarQuad(b00, f00, f01, b01, z, o);       // Bisel izquierdo
                AgregarQuad(f10, b10, b11, f11, z, o);       // Bisel derecho
            }

            /// <summary>
            /// Extruye un polígono 2D (en plano YZ) a lo largo del eje X desde xMin hasta xMax.
            /// </summary>
            public void AgregarExtrusionX(Vector2[] perfilYZ, float xMin, float xMax)
            {
                int n = perfilYZ.Length;
                if (n < 3) return;

                // Caras laterales a lo largo del perímetro
                for (int i = 0; i < n; i++)
                {
                    Vector2 pA = perfilYZ[i];
                    Vector2 pB = perfilYZ[(i + 1) % n];

                    Vector3 a0 = new Vector3(xMin, pA.x, pA.y);
                    Vector3 b0 = new Vector3(xMin, pB.x, pB.y);
                    Vector3 b1 = new Vector3(xMax, pB.x, pB.y);
                    Vector3 a1 = new Vector3(xMax, pA.x, pA.y);

                    AgregarQuad(a0, a1, b1, b0, Vector2.zero, Vector2.one);
                }

                // Tapas izquierda y derecha (fan desde centroide)
                Vector2 centro = Vector2.zero;
                for (int i = 0; i < n; i++) centro += perfilYZ[i];
                centro /= n;

                AgregarTapaExtrusionX(perfilYZ, centro, xMin, -1f);
                AgregarTapaExtrusionX(perfilYZ, centro, xMax, 1f);
            }

            private void AgregarTapaExtrusionX(Vector2[] perfilYZ, Vector2 centro, float x, float dirNormalX)
            {
                int n = perfilYZ.Length;
                Vector3 normal = new Vector3(dirNormalX, 0f, 0f);
                int cIdx = _verts.Count;
                _verts.Add(new Vector3(x, centro.x, centro.y));
                _norms.Add(normal);
                _uvs.Add(new Vector2(0.5f, 0.5f));

                for (int i = 0; i < n; i++)
                {
                    _verts.Add(new Vector3(x, perfilYZ[i].x, perfilYZ[i].y));
                    _norms.Add(normal);
                    _uvs.Add(new Vector2(0.5f + perfilYZ[i].x * 5f, 0.5f + perfilYZ[i].y * 5f));
                }

                for (int i = 0; i < n; i++)
                {
                    int i0 = cIdx + 1 + i;
                    int i1 = cIdx + 1 + ((i + 1) % n);
                    if (dirNormalX < 0f)
                    {
                        _tris.Add(cIdx);
                        _tris.Add(i0);
                        _tris.Add(i1);
                    }
                    else
                    {
                        _tris.Add(cIdx);
                        _tris.Add(i1);
                        _tris.Add(i0);
                    }
                }
            }

            public void AgregarCilindroZ(Vector3 centro, float radio, float largo, int lados)
            {
                float z0 = centro.z - largo * 0.5f;
                float z1 = centro.z + largo * 0.5f;

                for (int i = 0; i < lados; i++)
                {
                    float a0 = (i / (float)lados) * Mathf.PI * 2f;
                    float a1 = ((i + 1) / (float)lados) * Mathf.PI * 2f;
                    float c0 = Mathf.Cos(a0), s0 = Mathf.Sin(a0);
                    float c1 = Mathf.Cos(a1), s1 = Mathf.Sin(a1);

                    Vector3 p00 = new Vector3(centro.x + c0 * radio, centro.y + s0 * radio, z0);
                    Vector3 p10 = new Vector3(centro.x + c1 * radio, centro.y + s1 * radio, z0);
                    Vector3 p11 = new Vector3(centro.x + c1 * radio, centro.y + s1 * radio, z1);
                    Vector3 p01 = new Vector3(centro.x + c0 * radio, centro.y + s0 * radio, z1);

                    AgregarQuad(p00, p10, p11, p01, Vector2.zero, Vector2.one);

                    // Tapa frontal (-Z)
                    int baseF = _verts.Count;
                    _verts.Add(new Vector3(centro.x, centro.y, z0));
                    _verts.Add(p10);
                    _verts.Add(p00);
                    _norms.Add(Vector3.back);
                    _norms.Add(Vector3.back);
                    _norms.Add(Vector3.back);
                    _uvs.Add(new Vector2(0.5f, 0.5f));
                    _uvs.Add(new Vector2(0.5f + c1 * 0.5f, 0.5f + s1 * 0.5f));
                    _uvs.Add(new Vector2(0.5f + c0 * 0.5f, 0.5f + s0 * 0.5f));
                    _tris.Add(baseF);
                    _tris.Add(baseF + 1);
                    _tris.Add(baseF + 2);

                    // Tapa trasera (+Z)
                    int baseB = _verts.Count;
                    _verts.Add(new Vector3(centro.x, centro.y, z1));
                    _verts.Add(p01);
                    _verts.Add(p11);
                    _norms.Add(Vector3.forward);
                    _norms.Add(Vector3.forward);
                    _norms.Add(Vector3.forward);
                    _uvs.Add(new Vector2(0.5f, 0.5f));
                    _uvs.Add(new Vector2(0.5f + c0 * 0.5f, 0.5f + s0 * 0.5f));
                    _uvs.Add(new Vector2(0.5f + c1 * 0.5f, 0.5f + s1 * 0.5f));
                    _tris.Add(baseB);
                    _tris.Add(baseB + 1);
                    _tris.Add(baseB + 2);
                }
            }

            public void AgregarTuboSuave(List<Vector3> espina, float radio, int lados)
            {
                if (espina.Count < 2) return;

                int n = espina.Count;
                Vector3[] tangentes = new Vector3[n];
                for (int i = 0; i < n; i++)
                {
                    if (i == 0) tangentes[i] = (espina[1] - espina[0]).normalized;
                    else if (i == n - 1) tangentes[i] = (espina[n - 1] - espina[n - 2]).normalized;
                    else tangentes[i] = (espina[i + 1] - espina[i - 1]).normalized;

                    if (tangentes[i].sqrMagnitude < 1e-6f) tangentes[i] = Vector3.up;
                }

                // Marco de transporte paralelo (Bishop frame) sin torsión brusca
                Vector3[] normales = new Vector3[n];
                Vector3[] binormales = new Vector3[n];
                Vector3 refVec = Mathf.Abs(Vector3.Dot(tangentes[0], Vector3.forward)) < 0.9f ? Vector3.forward : Vector3.right;
                normales[0] = Vector3.Cross(tangentes[0], refVec).normalized;
                binormales[0] = Vector3.Cross(tangentes[0], normales[0]).normalized;

                for (int i = 1; i < n; i++)
                {
                    Quaternion rot = Quaternion.FromToRotation(tangentes[i - 1], tangentes[i]);
                    normales[i] = (rot * normales[i - 1]).normalized;
                    binormales[i] = Vector3.Cross(tangentes[i], normales[i]).normalized;
                }

                int inicioAnillos = _verts.Count;
                int stride = lados + 1;

                for (int i = 0; i < n; i++)
                {
                    float v = i / (float)(n - 1);
                    for (int j = 0; j <= lados; j++)
                    {
                        float u = j / (float)lados;
                        float ang = u * Mathf.PI * 2f;
                        Vector3 dir = Mathf.Cos(ang) * normales[i] + Mathf.Sin(ang) * binormales[i];
                        _verts.Add(espina[i] + dir * radio);
                        _norms.Add(dir);
                        _uvs.Add(new Vector2(u, v * 4f));
                    }
                }

                for (int i = 0; i < n - 1; i++)
                {
                    int r0 = inicioAnillos + i * stride;
                    int r1 = inicioAnillos + (i + 1) * stride;
                    for (int j = 0; j < lados; j++)
                    {
                        _tris.Add(r0 + j);
                        _tris.Add(r1 + j);
                        _tris.Add(r1 + j + 1);

                        _tris.Add(r0 + j);
                        _tris.Add(r1 + j + 1);
                        _tris.Add(r0 + j + 1);
                    }
                }
            }

            public void RellenarMalla(Mesh malla, string nombre)
            {
                malla.Clear();
                malla.name = nombre;
                malla.SetVertices(_verts);
                malla.SetNormals(_norms);
                malla.SetUVs(0, _uvs);
                malla.SetTriangles(_tris, 0);
                malla.RecalculateBounds();
                malla.RecalculateTangents();
            }
        }

        public static MallasTablero220V GenerarTodasLasMallas()
        {
            AsegurarCarpetaMallas();

            MallasTablero220V m = new MallasTablero220V();
            m.CuerpoModuloDin = PersistirMalla("Mesh_CuerpoModuloDIN_Bipolar", ConstruirCuerpoModuloDIN);
            m.PalancaBipolar = PersistirMalla("Mesh_PalancaBipolar_Ergonomica", ConstruirPalancaBipolar);
            m.TornilloRanurado = PersistirMalla("Mesh_TornilloBorne_Ranurado", ConstruirTornilloRanurado);
            m.RielDinOmega = PersistirMalla("Mesh_RielDIN_Omega35mm", ConstruirRielDinOmega);
            m.GabineteBiselado = PersistirMalla("Mesh_GabineteSeccional_Biselado", ConstruirGabineteBiselado);
            m.CuerpoMultimetro3D = PersistirMalla("Mesh_CuerpoMultimetro3D", ConstruirCuerpoMultimetro3D);
            m.PerillaMultimetro3D = PersistirMalla("Mesh_PerillaSelectorMultimetro3D", ConstruirPerillaMultimetro3D);
            m.BotonTestEsculpido = PersistirMalla("Mesh_BotonTest_Esculpido", ConstruirBotonTestEsculpido);
            return m;
        }

        public static Mesh CrearOCargarMallaCableCurvo(
            string nombreAsset,
            Vector3[] puntosControl,
            float radio,
            int pasosPorCurva = 7,
            int lados = 10)
        {
            AsegurarCarpetaMallas();
            return PersistirMalla(nombreAsset, delegate(ConstructorMalla cm)
            {
                List<Vector3> espina = MuestrearCurvaSuave(puntosControl, pasosPorCurva);
                cm.AgregarTuboSuave(espina, radio, lados);
            });
        }

        private static List<Vector3> MuestrearCurvaSuave(Vector3[] pts, int pasosPorCurva)
        {
            List<Vector3> resultado = new List<Vector3>(pts.Length * pasosPorCurva);
            if (pts.Length == 0) return resultado;
            if (pts.Length == 1)
            {
                resultado.Add(pts[0]);
                return resultado;
            }
            if (pts.Length == 2)
            {
                for (int i = 0; i <= pasosPorCurva; i++)
                {
                    resultado.Add(Vector3.Lerp(pts[0], pts[1], i / (float)pasosPorCurva));
                }
                return resultado;
            }

            // Redondeo con curvas cuadráticas Bézier en cada esquina interna (radio de curvatura realista de cableado eléctrico)
            resultado.Add(pts[0]);
            for (int i = 1; i < pts.Length - 1; i++)
            {
                Vector3 prev = pts[i - 1];
                Vector3 curr = pts[i];
                Vector3 next = pts[i + 1];

                Vector3 dIn = curr - prev;
                Vector3 dOut = next - curr;
                float lenIn = dIn.magnitude;
                float lenOut = dOut.magnitude;
                float radioEsquina = Mathf.Min(0.016f, Mathf.Min(lenIn, lenOut) * 0.42f);

                Vector3 pInicio = curr - dIn.normalized * radioEsquina;
                Vector3 pFin = curr + dOut.normalized * radioEsquina;

                for (int s = 0; s <= pasosPorCurva; s++)
                {
                    float t = s / (float)pasosPorCurva;
                    float u = 1f - t;
                    Vector3 q = (u * u) * pInicio + (2f * u * t) * curr + (t * t) * pFin;
                    if (resultado.Count == 0 || (resultado[resultado.Count - 1] - q).sqrMagnitude > 1e-7f)
                    {
                        resultado.Add(q);
                    }
                }
            }

            if ((resultado[resultado.Count - 1] - pts[pts.Length - 1]).sqrMagnitude > 1e-7f)
            {
                resultado.Add(pts[pts.Length - 1]);
            }

            return resultado;
        }

        private static void ConstruirCuerpoModuloDIN(ConstructorMalla cm)
        {
            // Módulo DIN bipolar estándar IEC 60898 / DIN 43880 (82 mm ancho x 136 mm alto x 68 mm prof)
            // 1. Base trasera de montaje sobre riel DIN con muesca trasera
            cm.AgregarCaja(new Vector3(0f, 0.044f, 0.024f), new Vector3(0.082f, 0.046f, 0.026f));
            cm.AgregarCaja(new Vector3(0f, -0.044f, 0.024f), new Vector3(0.082f, 0.046f, 0.026f));
            cm.AgregarCaja(new Vector3(0f, 0f, 0.018f), new Vector3(0.082f, 0.044f, 0.014f));

            // 2. Cuerpo intermedio escalonado (hombros superior e inferior donde se alojan las cavidades de bornes)
            // Dividido con 3 tabiques verticales (izquierdo, divisor central aislante L|N, derecho) dejando cavidades reales para tornillos
            // Hombro superior (Y = +0.036 .. +0.068)
            cm.AgregarCajaBiseladaFrontal(new Vector3(-0.037f, 0.052f, -0.002f), new Vector3(0.008f, 0.032f, 0.036f), 0.002f);
            cm.AgregarCajaBiseladaFrontal(new Vector3(0.000f, 0.052f, -0.003f), new Vector3(0.008f, 0.032f, 0.038f), 0.002f); // Tabique central aislante L|N
            cm.AgregarCajaBiseladaFrontal(new Vector3(0.037f, 0.052f, -0.002f), new Vector3(0.008f, 0.032f, 0.036f), 0.002f);
            cm.AgregarCaja(new Vector3(0f, 0.052f, 0.008f), new Vector3(0.082f, 0.030f, 0.014f)); // Fondo de cavidad superior

            // Hombro inferior (Y = -0.068 .. -0.036)
            cm.AgregarCajaBiseladaFrontal(new Vector3(-0.037f, -0.052f, -0.002f), new Vector3(0.008f, 0.032f, 0.036f), 0.002f);
            cm.AgregarCajaBiseladaFrontal(new Vector3(0.000f, -0.052f, -0.003f), new Vector3(0.008f, 0.032f, 0.038f), 0.002f); // Tabique central aislante L|N
            cm.AgregarCajaBiseladaFrontal(new Vector3(0.037f, -0.052f, -0.002f), new Vector3(0.008f, 0.032f, 0.036f), 0.002f);
            cm.AgregarCaja(new Vector3(0f, -0.052f, 0.008f), new Vector3(0.082f, 0.030f, 0.014f)); // Fondo de cavidad inferior

            // 3. Bloque central y nariz frontal biselada de 45 mm (Y = -0.035 .. +0.035, sobresale a Z = -0.034)
            cm.AgregarCajaBiseladaFrontal(new Vector3(0f, 0f, -0.011f), new Vector3(0.081f, 0.072f, 0.046f), 0.0035f);

            // 4. Marco sutil hundido alrededor del canal de la palanca + lengüeta de fijación inferior
            cm.AgregarCaja(new Vector3(0f, -0.068f, 0.032f), new Vector3(0.018f, 0.006f, 0.012f));
        }

        private static void ConstruirPalancaBipolar(ConstructorMalla cm)
        {
            // Dos brazos laterales ergonómicos + travesaño frontal curvado/biselado con nervadura táctil
            cm.AgregarCajaBiseladaFrontal(new Vector3(-0.018f, 0f, 0.005f), new Vector3(0.012f, 0.011f, 0.022f), 0.002f);
            cm.AgregarCajaBiseladaFrontal(new Vector3(0.018f, 0f, 0.005f), new Vector3(0.012f, 0.011f, 0.022f), 0.002f);

            // Travesaño acoplador biselado con reborde ergonómico superior/inferior
            cm.AgregarCajaBiseladaFrontal(new Vector3(0f, 0f, -0.006f), new Vector3(0.052f, 0.013f, 0.011f), 0.003f);
            cm.AgregarCajaBiseladaFrontal(new Vector3(0f, 0.003f, -0.010f), new Vector3(0.048f, 0.004f, 0.004f), 0.001f);
            cm.AgregarCajaBiseladaFrontal(new Vector3(0f, -0.003f, -0.010f), new Vector3(0.048f, 0.004f, 0.004f), 0.001f);
        }

        private static void ConstruirTornilloRanurado(ConstructorMalla cm)
        {
            // Cabeza cilíndrica de bronce/acero + 4 cuadrantes frontales dejando ranura real en cruz/plana
            cm.AgregarCilindroZ(new Vector3(0f, 0f, 0.0015f), 0.0052f, 0.0042f, 14);
            // 4 sectores elevados dejando ranura vertical y horizontal de 1.2 mm
            float s = 0.0026f;
            float off = 0.0020f;
            cm.AgregarCajaBiseladaFrontal(new Vector3(-off, off, -0.0014f), new Vector3(s, s, 0.0018f), 0.0004f);
            cm.AgregarCajaBiseladaFrontal(new Vector3(off, off, -0.0014f), new Vector3(s, s, 0.0018f), 0.0004f);
            cm.AgregarCajaBiseladaFrontal(new Vector3(-off, -off, -0.0014f), new Vector3(s, s, 0.0018f), 0.0004f);
            cm.AgregarCajaBiseladaFrontal(new Vector3(off, -off, -0.0014f), new Vector3(s, s, 0.0018f), 0.0004f);
        }

        private static void ConstruirRielDinOmega(ConstructorMalla cm)
        {
            // Perfil sombrero Omega 35 mm x 7.5 mm (IEC 60715) extruido 54 cm en X
            const float largo = 0.54f;
            const float espesor = 0.0022f;
            // Base trasera (fondo del sombrero)
            cm.AgregarCaja(new Vector3(0f, 0f, 0.0038f), new Vector3(largo, 0.025f, espesor));
            // Paredes superior e inferior del sombrero
            cm.AgregarCaja(new Vector3(0f, 0.0125f, 0f), new Vector3(largo, espesor, 0.0092f));
            cm.AgregarCaja(new Vector3(0f, -0.0125f, 0f), new Vector3(largo, espesor, 0.0092f));
            // Labios exteriores (alas de 35 mm totales)
            cm.AgregarCajaBiseladaFrontal(new Vector3(0f, 0.0160f, -0.0038f), new Vector3(largo, 0.0065f, espesor), 0.0005f);
            cm.AgregarCajaBiseladaFrontal(new Vector3(0f, -0.0160f, -0.0038f), new Vector3(largo, 0.0065f, espesor), 0.0005f);
        }

        private static void ConstruirGabineteBiselado(ConstructorMalla cm)
        {
            // Fondo profundo y 4 paredes perimetrales del gabinete (0.62 m x 0.56 m x 0.13 m) centrado en origen local
            cm.AgregarCaja(new Vector3(0f, 0f, 0.058f), new Vector3(0.62f, 0.56f, 0.016f));
            cm.AgregarCaja(new Vector3(-0.302f, 0f, 0.002f), new Vector3(0.016f, 0.56f, 0.124f));
            cm.AgregarCaja(new Vector3(0.302f, 0f, 0.002f), new Vector3(0.016f, 0.56f, 0.124f));
            cm.AgregarCaja(new Vector3(0f, 0.272f, 0.002f), new Vector3(0.62f, 0.016f, 0.124f));
            cm.AgregarCaja(new Vector3(0f, -0.272f, 0.002f), new Vector3(0.62f, 0.016f, 0.124f));

            // Tapas de terminación biseladas superior e inferior + marco frontal biselado
            cm.AgregarCajaBiseladaFrontal(new Vector3(0f, 0.266f, -0.056f), new Vector3(0.632f, 0.028f, 0.016f), 0.004f);
            cm.AgregarCajaBiseladaFrontal(new Vector3(0f, -0.266f, -0.056f), new Vector3(0.632f, 0.024f, 0.016f), 0.004f);
            cm.AgregarCajaBiseladaFrontal(new Vector3(-0.306f, 0f, -0.056f), new Vector3(0.020f, 0.556f, 0.016f), 0.004f);
            cm.AgregarCajaBiseladaFrontal(new Vector3(0.306f, 0f, -0.056f), new Vector3(0.020f, 0.556f, 0.016f), 0.004f);
        }

        private static void ConstruirCuerpoMultimetro3D(ConstructorMalla cm)
        {
            // Funda protectora industrial amarilla biselada (10.8 cm x 19.6 cm x 4.4 cm) con borde perimetral y agarres laterales
            cm.AgregarCajaBiseladaFrontal(new Vector3(0f, 0f, 0.005f), new Vector3(0.108f, 0.196f, 0.036f), 0.007f);
            // Grips laterales ergonómicos
            cm.AgregarCajaBiseladaFrontal(new Vector3(-0.055f, -0.015f, 0.004f), new Vector3(0.008f, 0.110f, 0.028f), 0.002f);
            cm.AgregarCajaBiseladaFrontal(new Vector3(0.055f, -0.015f, 0.004f), new Vector3(0.008f, 0.110f, 0.028f), 0.002f);
            // Reborde protector superior sobre la pantalla LCD
            cm.AgregarCajaBiseladaFrontal(new Vector3(0f, 0.094f, -0.010f), new Vector3(0.098f, 0.012f, 0.014f), 0.003f);
            // Reborde inferior protector de jacks COM / VΩ
            cm.AgregarCajaBiseladaFrontal(new Vector3(0f, -0.094f, -0.010f), new Vector3(0.098f, 0.012f, 0.014f), 0.003f);
        }

        private static void ConstruirPerillaMultimetro3D(ConstructorMalla cm)
        {
            // Disco rotativo circular + cresta indicadora biselada apuntando hacia +Y
            cm.AgregarCilindroZ(new Vector3(0f, 0f, 0f), 0.026f, 0.010f, 20);
            cm.AgregarCajaBiseladaFrontal(new Vector3(0f, 0.004f, -0.007f), new Vector3(0.009f, 0.044f, 0.012f), 0.002f);
        }

        private static void ConstruirBotonTestEsculpido(ConstructorMalla cm)
        {
            cm.AgregarCajaBiseladaFrontal(Vector3.zero, new Vector3(0.016f, 0.012f, 0.010f), 0.0022f);
        }

        private static Mesh PersistirMalla(string nombreAsset, Action<ConstructorMalla> generador)
        {
            string ruta = CarpetaMallas + "/" + nombreAsset + ".asset";
            Mesh? malla = AssetDatabase.LoadAssetAtPath<Mesh>(ruta);
            bool nueva = malla == null;
            if (malla == null)
            {
                malla = new Mesh();
                malla.name = nombreAsset;
            }

            ConstructorMalla cm = new ConstructorMalla();
            generador(cm);
            cm.RellenarMalla(malla, nombreAsset);

            if (nueva)
            {
                AssetDatabase.CreateAsset(malla, ruta);
            }
            else
            {
                EditorUtility.SetDirty(malla);
            }

            return malla;
        }

        private static void AsegurarCarpetaMallas()
        {
            if (!AssetDatabase.IsValidFolder("Assets/_Project"))
            {
                AssetDatabase.CreateFolder("Assets", "_Project");
            }
            if (!AssetDatabase.IsValidFolder(CarpetaMallas))
            {
                AssetDatabase.CreateFolder("Assets/_Project", "GeneratedMeshes");
            }
            if (!Directory.Exists(Path.GetFullPath(CarpetaMallas)))
            {
                Directory.CreateDirectory(Path.GetFullPath(CarpetaMallas));
            }
        }
    }
}
