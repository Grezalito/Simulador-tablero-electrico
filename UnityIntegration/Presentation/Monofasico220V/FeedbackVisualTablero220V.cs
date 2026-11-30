#nullable enable
using TableroSimulador.Domain.Monofasico220V;
using UnityEngine;
using UnityEngine.UI;

namespace TableroSimulador.Presentation.Monofasico220V
{
    /// <summary>
    /// Retroalimentación visual 3D Zero-GC en tiempo real para el Módulo 1 (Tablero Monofásico 220 V · AEA 90364):
    /// palancas animadas con Quaternion.Slerp, ventanas mecánicas rojo/verde/ámbar, insignia del Disyuntor,
    /// 3 testigos de carga C1/C2/C3, Visión Flujo 220 V [F] sobre mallas tubulares de Fase, y Multímetro Físico 3D
    /// con perilla rotativa, LCD vivo y cables Bézier desde sus jacks COM / VΩ hacia las puntas.
    /// Usa exclusivamente <see cref="MaterialPropertyBlock"/> pre-alocado.
    /// </summary>
    public sealed class FeedbackVisualTablero220V : MonoBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        private static readonly Color ColorVentanaOn = new Color(0.84f, 0.14f, 0.12f, 1f);
        private static readonly Color ColorVentanaOff = new Color(0.14f, 0.72f, 0.30f, 1f);
        private static readonly Color ColorVentanaTrip = new Color(1.0f, 0.56f, 0.08f, 1f);

        private static readonly Color ColorTestigoEncendido = new Color(1.0f, 0.86f, 0.45f, 1f);
        private static readonly Color EmisionTestigoEncendido = new Color(2.4f, 1.85f, 0.65f, 1f);
        private static readonly Color ColorTestigoApagado = new Color(0.18f, 0.17f, 0.16f, 1f);

        private static readonly Color ColorSubtextoOk = new Color(0.42f, 0.96f, 0.58f, 1f);
        private static readonly Color ColorSubtextoOff = new Color(0.54f, 0.58f, 0.64f, 1f);
        private static readonly Color ColorBadgeDisparado = new Color(0.86f, 0.16f, 0.06f, 1f);
        private static readonly Color ColorBadgeOn = new Color(0.08f, 0.24f, 0.48f, 1f);
        private static readonly Color ColorBadgeOff = new Color(0.08f, 0.44f, 0.22f, 1f);

        private static readonly Color ColorFaseMarronBase = new Color(0.48f, 0.24f, 0.10f, 1f);
        private static readonly Color ColorFlujo220VBase = new Color(1.0f, 0.56f, 0.12f, 1f);
        private static readonly Color EmisionFlujo220V = new Color(2.15f, 0.92f, 0.12f, 1f);
        private static readonly Color ColorLcd3DNormal = new Color(0.68f, 0.98f, 0.72f, 1f);
        private static readonly Color ColorLcd3DPeligro = new Color(1.0f, 0.34f, 0.28f, 1f);
        private static readonly Color ColorRanuraLibreBase = new Color(0.16f, 0.24f, 0.34f, 1f);
        private static readonly Color ColorRanuraEsperandoBase = new Color(0.20f, 0.58f, 0.76f, 1f);
        private static readonly Color EmisionRanuraEsperando = new Color(0.15f, 0.65f, 0.88f, 1f);
        private static readonly float[] PosicionesXSlotsDin = new float[] { -0.20f, -0.10f, 0.00f, 0.10f, 0.20f };
        private static readonly string[] LecturasFluctuacion220V = new string[]
        {
            "219,3 V~", "219,8 V~", "220,2 V~", "220,6 V~", "220,9 V~",
            "220,4 V~", "219,9 V~", "219,5 V~", "219,1 V~"
        };

        private const int SegmentosCableSonda = 10;
        private const int SegmentosCableObra = 14;
        private const float IntervaloFluctuacionLcd = 0.40f;

        [Header("Controlador")]
        [SerializeField] private TableroMonofasicoController? _controlador;

        [Header("5 Módulos DIN (Orden: ITM General, Disyuntor, C1, C2, C3)")]
        [SerializeField] private Transform[] _modulosDinRoots = new Transform[5];
        [SerializeField] private Transform[] _pivotesPalancas = new Transform[5];
        [SerializeField] private Renderer[] _ventanasEstado = new Renderer[5];
        [SerializeField] private Transform? _botonTestVisual;
        [SerializeField] private Text? _textoEstadoDiferencial;
        [SerializeField] private Text? _textoEtiquetaModuloGeneral;
        [SerializeField] private Text? _textoEtiquetaModuloC1;
        [SerializeField] private Text? _textoEtiquetaModuloC2;
        [SerializeField] private Text? _textoEtiquetaModuloC3;
        [SerializeField] private float _anguloArribaX = -32f;
        [SerializeField] private float _anguloAbajoX = 32f;
        [SerializeField] private float _anguloDisparadaX = 12f;
        [SerializeField] private float _velocidadPalanca = 15f;

        [Header("Armado Normativo DIN y Cableado Interactivo 3D (Nivel 1B)")]
        [SerializeField] private GameObject? _raizCableadoCurvo;
        [SerializeField] private GameObject? _raizRanurasArmadoDin;
        [SerializeField] private Renderer[] _renderersRanurasDin = new Renderer[5];
        [SerializeField] private LineRenderer[] _poolCablesObra = new LineRenderer[24];
        [SerializeField] private Transform[] _puntosSalidaPatObra = new Transform[3];
        [SerializeField] private GameObject[] _objetosSalidaPatObra = new GameObject[3];
        [SerializeField] private Material? _matCableMarron;
        [SerializeField] private Material? _matCableCeleste;
        [SerializeField] private Material? _matCablePat;

        [Header("Pinza Amperométrica 3D (A~)")]
        [SerializeField] private Transform? _indicadorMordazaPinza3D;
        [SerializeField] private Transform[] _puntosPinza3D = new Transform[4];
        [SerializeField] private GameObject[] _objetosPuntoPinza = new GameObject[4];

        [Header("3 Testigos de Carga (C1 Luces, C2 Tomas, C3 Taller)")]
        [SerializeField] private Renderer? _testigoCargaC1;
        [SerializeField] private Renderer? _testigoCargaC2;
        [SerializeField] private Renderer? _testigoCargaC3;
        [SerializeField] private Text? _textoNombreTestigoC1;
        [SerializeField] private Text? _textoNombreTestigoC2;
        [SerializeField] private Text? _textoNombreTestigoC3;
        [SerializeField] private Text? _textoEstadoTestigoC1;
        [SerializeField] private Text? _textoEstadoTestigoC2;
        [SerializeField] private Text? _textoEstadoTestigoC3;

        [Header("Visión Flujo 220V [F] — Renderers de Tramos de Fase L")]
        [SerializeField] private Renderer[] _cablesFaseAcometida = new Renderer[0];
        [SerializeField] private Renderer[] _cablesFaseGeneralADisyuntor = new Renderer[0];
        [SerializeField] private Renderer[] _cablesFasePeineDistribucion = new Renderer[0];
        [SerializeField] private Renderer[] _cablesFaseSalidaC1 = new Renderer[0];
        [SerializeField] private Renderer[] _cablesFaseSalidaC2 = new Renderer[0];
        [SerializeField] private Renderer[] _cablesFaseSalidaC3 = new Renderer[0];

        [Header("21 Puntos de Contacto de Bornes (Orden enum BorneMonofasicoId)")]
        [SerializeField] private Transform[] _puntosBornes = new Transform[21];

        [Header("Multímetro Físico 3D y Puntas de Prueba")]
        [SerializeField] private Transform? _perillaMultimetro3D;
        [SerializeField] private Text? _textoLcdMultimetro3D;
        [SerializeField] private Text? _textoSubLcdMultimetro3D;
        [SerializeField] private Transform? _jackComMultimetro3D;
        [SerializeField] private Transform? _jackVOhmMultimetro3D;
        [SerializeField] private Transform? _puntaNegra3D;
        [SerializeField] private Transform? _puntaRoja3D;
        [SerializeField] private LineRenderer? _cablePuntaNegra;
        [SerializeField] private LineRenderer? _cablePuntaRoja;
        [SerializeField] private Vector3 _anclajeCableNegra = new Vector3(0.41f, 1.13f, -0.05f);
        [SerializeField] private Vector3 _anclajeCableRoja = new Vector3(0.47f, 1.13f, -0.05f);

        private readonly Quaternion[] _rotacionesObjetivo = new Quaternion[5];
        private readonly Vector3[] _bufferPuntosCable = new Vector3[SegmentosCableSonda];
        private readonly Vector3[] _bufferPuntosCableObra = new Vector3[SegmentosCableObra];
        private Quaternion _rotacionObjetivoPerilla = Quaternion.identity;
        private MaterialPropertyBlock? _mpb;
        private Vector3 _posBaseBotonTest;
        private bool _posBaseBotonGuardada;
        private float _tiempoPulsoBotonTest;
        private float _timerFluctuacionLcd;
        private int _indiceFluctuacionLcd;

        private void Awake()
        {
            _mpb = new MaterialPropertyBlock();
            if (_botonTestVisual != null)
            {
                _posBaseBotonTest = _botonTestVisual.localPosition;
                _posBaseBotonGuardada = true;
            }
            SincronizarVisualesInmediato();
        }

        private void OnEnable()
        {
            if (_controlador != null)
            {
                _controlador.OnEstadoTableroActualizado += SincronizarVisuales;
                _controlador.OnVisionFlujo220VCambiada += ManejarFlujo220VCambiado;
                _controlador.OnSesionIniciada += SincronizarVisualesInmediato;
                _controlador.OnBotonTestPresionado += ManejarBotonTest;
            }
            SincronizarVisuales();
        }

        private void OnDisable()
        {
            if (_controlador != null)
            {
                _controlador.OnEstadoTableroActualizado -= SincronizarVisuales;
                _controlador.OnVisionFlujo220VCambiada -= ManejarFlujo220VCambiado;
                _controlador.OnSesionIniciada -= SincronizarVisualesInmediato;
                _controlador.OnBotonTestPresionado -= ManejarBotonTest;
            }
        }

        private void Update()
        {
            float factor = 1f - Mathf.Exp(-_velocidadPalanca * Time.deltaTime);
            for (int i = 0; i < 5 && i < _pivotesPalancas.Length; i++)
            {
                if (_pivotesPalancas[i] != null)
                {
                    _pivotesPalancas[i].localRotation = Quaternion.Slerp(
                        _pivotesPalancas[i].localRotation,
                        _rotacionesObjetivo[i],
                        factor);
                }
            }

            if (_perillaMultimetro3D != null)
            {
                _perillaMultimetro3D.localRotation = Quaternion.Slerp(
                    _perillaMultimetro3D.localRotation,
                    _rotacionObjetivoPerilla,
                    factor);
            }

            if (_tiempoPulsoBotonTest > 0f && _botonTestVisual != null && _posBaseBotonGuardada)
            {
                _tiempoPulsoBotonTest = Mathf.Max(0f, _tiempoPulsoBotonTest - Time.deltaTime);
                float hunde = Mathf.Sin((_tiempoPulsoBotonTest / 0.16f) * Mathf.PI) * 0.0045f;
                _botonTestVisual.localPosition = _posBaseBotonTest + new Vector3(0f, 0f, hunde);
            }

            // Micro-fluctuación visual realista Zero-GC en el LCD 3D del multímetro cuando mide 220 V~
            if (_controlador != null && _textoLcdMultimetro3D != null)
            {
                EstadoMultimetro m = _controlador.Multimetro;
                if (!m.FusibleQuemado
                    && m.ModoActual == ModoMultimetro.VoltajeAC
                    && m.PuntaNegraFijada.HasValue
                    && m.PuntaRojaActual.HasValue
                    && m.UltimaMedicion != null
                    && m.UltimaMedicion.VoltajeMedido.HasValue
                    && m.UltimaMedicion.VoltajeMedido.Value >= 200.0)
                {
                    _timerFluctuacionLcd += Time.unscaledDeltaTime;
                    if (_timerFluctuacionLcd >= IntervaloFluctuacionLcd)
                    {
                        _timerFluctuacionLcd = 0f;
                        _indiceFluctuacionLcd = (_indiceFluctuacionLcd + 1) % LecturasFluctuacion220V.Length;
                        _textoLcdMultimetro3D.text = LecturasFluctuacion220V[_indiceFluctuacionLcd];
                    }
                }
            }
        }

        private void ManejarBotonTest(bool _)
        {
            _tiempoPulsoBotonTest = 0.16f;
        }

        private void ManejarFlujo220VCambiado(bool _)
        {
            SincronizarFlujo220V();
        }

        private void SincronizarVisualesInmediato()
        {
            SincronizarVisuales();
            for (int i = 0; i < 5 && i < _pivotesPalancas.Length; i++)
            {
                if (_pivotesPalancas[i] != null)
                {
                    _pivotesPalancas[i].localRotation = _rotacionesObjetivo[i];
                }
            }
            if (_perillaMultimetro3D != null)
            {
                _perillaMultimetro3D.localRotation = _rotacionObjetivoPerilla;
            }
        }

        private void SincronizarVisuales()
        {
            if (_controlador == null) return;
            if (_mpb == null) _mpb = new MaterialPropertyBlock();

            for (int i = 0; i < 5; i++)
            {
                ModuloTablero220V modulo = (ModuloTablero220V)i;
                EstadoLlave220V estado = _controlador.ObtenerEstadoLlave(modulo);

                float anguloX = estado == EstadoLlave220V.Arriba
                    ? _anguloArribaX
                    : (estado == EstadoLlave220V.Disparada ? _anguloDisparadaX : _anguloAbajoX);

                _rotacionesObjetivo[i] = Quaternion.Euler(anguloX, 0f, 0f);

                if (i < _ventanasEstado.Length && _ventanasEstado[i] != null)
                {
                    Color colorVentana = estado == EstadoLlave220V.Arriba
                        ? ColorVentanaOn
                        : (estado == EstadoLlave220V.Disparada ? ColorVentanaTrip : ColorVentanaOff);
                    float multEmision = estado == EstadoLlave220V.Disparada ? 0.95f : 0.30f;

                    AplicarColorMpb(_ventanasEstado[i], colorVentana, colorVentana * multEmision);
                }
            }

            ActualizarEtiquetaDiferencial(_controlador.ObtenerEstadoLlave(ModuloTablero220V.Diferencial));

            SincronizarArmadoDinYEtiquetas();

            ActualizarTestigo(_testigoCargaC1, _textoEstadoTestigoC1, _controlador.CargaC1Activa);
            ActualizarTestigo(_testigoCargaC2, _textoEstadoTestigoC2, _controlador.CargaC2Activa);
            ActualizarTestigo(_testigoCargaC3, _textoEstadoTestigoC3, _controlador.CargaC3Activa);

            SincronizarFlujo220V();
            SincronizarMultimetro3D();
            SincronizarCablesObra3D();
            SincronizarPinza3D();

            Vector3 origenNegra = _jackComMultimetro3D != null ? _jackComMultimetro3D.position : _anclajeCableNegra;
            Vector3 origenRoja = _jackVOhmMultimetro3D != null ? _jackVOhmMultimetro3D.position : _anclajeCableRoja;

            ActualizarPunta3D(_puntaNegra3D, _cablePuntaNegra, _controlador.Multimetro.PuntaNegraFijada, origenNegra, -14f, -18f);
            ActualizarPunta3D(_puntaRoja3D, _cablePuntaRoja, _controlador.Multimetro.PuntaRojaActual, origenRoja, -10f, 18f);
        }

        private void SincronizarArmadoDinYEtiquetas()
        {
            if (_controlador == null) return;

            bool enArmado = _controlador.ModoArmadoDinActivo;
            bool enCableado = _controlador.ModoCableadoObraActivo;
            bool usarCablesObraPropios = _controlador.Motor.ModoObraCompleta1BActivo && (enCableado || _controlador.Motor.CableadoObraValidado);
            bool mostrarCableadoFijo = !enArmado && !usarCablesObraPropios;

            if (_raizCableadoCurvo != null && _raizCableadoCurvo.activeSelf != mostrarCableadoFijo)
            {
                _raizCableadoCurvo.SetActive(mostrarCableadoFijo);
            }
            if (_raizRanurasArmadoDin != null && _raizRanurasArmadoDin.activeSelf != enArmado)
            {
                _raizRanurasArmadoDin.SetActive(enArmado);
            }

            if (_objetosSalidaPatObra != null)
            {
                for (int i = 0; i < _objetosSalidaPatObra.Length; i++)
                {
                    if (_objetosSalidaPatObra[i] != null && _objetosSalidaPatObra[i].activeSelf != enCableado)
                    {
                        _objetosSalidaPatObra[i].SetActive(enCableado);
                    }
                }
            }

            // Posicionar y mostrar/ocultar los 5 módulos DIN según las ranuras asignadas
            for (int m = 0; m < 5 && m < _modulosDinRoots.Length; m++)
            {
                Transform? modRoot = _modulosDinRoots[m];
                if (modRoot == null) continue;

                ModuloTablero220V modulo = (ModuloTablero220V)m;
                int slotEncontrado = -1;
                for (int s = 0; s < ValidadorArmadoDinAEA.CantidadRanuras; s++)
                {
                    ModuloTablero220V? enSlot = _controlador.Motor.ObtenerModuloEnSlotDin(s);
                    if (enSlot.HasValue && enSlot.Value == modulo)
                    {
                        slotEncontrado = s;
                        break;
                    }
                }

                if (enArmado)
                {
                    bool colocado = slotEncontrado >= 0;
                    if (modRoot.gameObject.activeSelf != colocado)
                    {
                        modRoot.gameObject.SetActive(colocado);
                    }
                    if (colocado)
                    {
                        Vector3 pos = modRoot.localPosition;
                        pos.x = PosicionesXSlotsDin[slotEncontrado];
                        modRoot.localPosition = pos;
                    }
                }
                else
                {
                    if (!modRoot.gameObject.activeSelf)
                    {
                        modRoot.gameObject.SetActive(true);
                    }
                    int slotFinal = slotEncontrado >= 0 ? slotEncontrado : m;
                    Vector3 pos = modRoot.localPosition;
                    pos.x = PosicionesXSlotsDin[slotFinal];
                    modRoot.localPosition = pos;
                }
            }

            // Resaltar ranuras libres con MaterialPropertyBlock cuando hay un módulo seleccionado en la bandeja
            if (enArmado && _renderersRanurasDin != null)
            {
                bool haySeleccion = _controlador.ModuloSeleccionadoParaArmado.HasValue;
                for (int s = 0; s < _renderersRanurasDin.Length && s < ValidadorArmadoDinAEA.CantidadRanuras; s++)
                {
                    Renderer? r = _renderersRanurasDin[s];
                    if (r == null) continue;
                    bool ocupada = _controlador.Motor.ObtenerModuloEnSlotDin(s).HasValue;
                    bool destacar = haySeleccion && !ocupada;
                    AplicarColorMpb(
                        r,
                        destacar ? ColorRanuraEsperandoBase : ColorRanuraLibreBase,
                        destacar ? EmisionRanuraEsperando : Color.black);
                }
            }

            // Adaptar etiquetas 3D de testigos inferiores y módulos C1/C2/C3 a la plantilla JSON activa o calibres elegidos en Obra 1B
            string nomC1 = _controlador.ObtenerNombreCircuito(1).ToUpperInvariant();
            string calC1 = _controlador.Motor.ModoObraCompleta1BActivo
                ? "IUG " + _controlador.Motor.ObtenerCalibreSeleccionado(ModuloTablero220V.PiaC1Iluminacion)
                : _controlador.ObtenerCalibreCircuito(1).ToUpperInvariant();
            string nomC2 = _controlador.ObtenerNombreCircuito(2).ToUpperInvariant();
            string calC2 = _controlador.Motor.ModoObraCompleta1BActivo
                ? "TUG " + _controlador.Motor.ObtenerCalibreSeleccionado(ModuloTablero220V.PiaC2Tomas)
                : _controlador.ObtenerCalibreCircuito(2).ToUpperInvariant();
            string nomC3 = _controlador.ObtenerNombreCircuito(3).ToUpperInvariant();
            string calC3 = _controlador.Motor.ModoObraCompleta1BActivo
                ? "TUE " + _controlador.Motor.ObtenerCalibreSeleccionado(ModuloTablero220V.PiaC3Taller)
                : _controlador.ObtenerCalibreCircuito(3).ToUpperInvariant();

            if (_textoEtiquetaModuloGeneral != null)
            {
                string calGen = _controlador.Motor.ModoObraCompleta1BActivo
                    ? _controlador.Motor.ObtenerCalibreSeleccionado(ModuloTablero220V.PiaGeneral).ToString()
                    : "C25";
                _textoEtiquetaModuloGeneral.text = "ITM GENERAL\n" + calGen + " · 220V~";
            }

            if (_textoNombreTestigoC1 != null) _textoNombreTestigoC1.text = "C1 " + nomC1 + " (" + calC1 + ")";
            if (_textoNombreTestigoC2 != null) _textoNombreTestigoC2.text = "C2 " + nomC2 + " (" + calC2 + ")";
            if (_textoNombreTestigoC3 != null) _textoNombreTestigoC3.text = "C3 " + nomC3 + " (" + calC3 + ")";

            if (_textoEtiquetaModuloC1 != null) _textoEtiquetaModuloC1.text = "TÉRMICA C1\n" + nomC1 + " · " + calC1;
            if (_textoEtiquetaModuloC2 != null) _textoEtiquetaModuloC2.text = "TÉRMICA C2\n" + nomC2 + " · " + calC2;
            if (_textoEtiquetaModuloC3 != null) _textoEtiquetaModuloC3.text = "TÉRMICA C3\n" + nomC3 + " · " + calC3;
        }

        private void SincronizarCablesObra3D()
        {
            if (_controlador == null || _poolCablesObra == null || _poolCablesObra.Length == 0) return;

            bool mostrar = _controlador.Motor.ModoObraCompleta1BActivo && !_controlador.ModoArmadoDinActivo;
            System.Collections.Generic.IReadOnlyList<ConexionCable220V> cables = _controlador.Motor.CablesObraActuales;
            int activos = mostrar ? Mathf.Min(cables.Count, _poolCablesObra.Length) : 0;

            for (int i = 0; i < _poolCablesObra.Length; i++)
            {
                LineRenderer? lr = _poolCablesObra[i];
                if (lr == null) continue;

                if (i >= activos)
                {
                    if (lr.gameObject.activeSelf) lr.gameObject.SetActive(false);
                    continue;
                }

                ConexionCable220V cable = cables[i];
                if (!IntentarObtenerPosicionPuntoObra(cable.Origen, out Vector3 p0)
                    || !IntentarObtenerPosicionPuntoObra(cable.Destino, out Vector3 p3))
                {
                    if (lr.gameObject.activeSelf) lr.gameObject.SetActive(false);
                    continue;
                }

                if (!lr.gameObject.activeSelf) lr.gameObject.SetActive(true);

                float grosor = cable.Seccion == SeccionConductorMm2.Seccion4_0
                    ? 0.0076f
                    : (cable.Seccion == SeccionConductorMm2.Seccion2_5 ? 0.0058f : 0.0042f);
                lr.startWidth = grosor;
                lr.endWidth = grosor;

                Material? mat = cable.Color == ColorConductorIRAM.MarronFase
                    ? _matCableMarron
                    : (cable.Color == ColorConductorIRAM.CelesteNeutro ? _matCableCeleste : _matCablePat);
                if (mat != null && lr.sharedMaterial != mat)
                {
                    lr.sharedMaterial = mat;
                }

                float arcoZ = -0.022f - (i % 5) * 0.0055f;
                float desvY = ((i % 3) - 1) * 0.012f;
                Vector3 medio = (p0 + p3) * 0.5f;
                Vector3 p1 = Vector3.Lerp(p0, medio, 0.55f) + new Vector3(0f, desvY, arcoZ);
                Vector3 p2 = Vector3.Lerp(medio, p3, 0.45f) + new Vector3(0f, desvY, arcoZ);

                for (int s = 0; s < SegmentosCableObra; s++)
                {
                    float t = s / (float)(SegmentosCableObra - 1);
                    float u = 1f - t;
                    _bufferPuntosCableObra[s] = (u * u * u) * p0
                        + (3f * u * u * t) * p1
                        + (3f * u * t * t) * p2
                        + (t * t * t) * p3;
                }

                lr.positionCount = SegmentosCableObra;
                lr.SetPositions(_bufferPuntosCableObra);
            }
        }

        private bool IntentarObtenerPosicionPuntoObra(PuntoConexionObra220V punto, out Vector3 posicion)
        {
            int idx = (int)punto;
            if (idx >= 0 && idx < _puntosBornes.Length && _puntosBornes[idx] != null)
            {
                posicion = _puntosBornes[idx].position;
                return true;
            }

            if (idx >= 21 && idx <= 23)
            {
                int patIdx = idx - 21;
                if (_puntosSalidaPatObra != null && patIdx < _puntosSalidaPatObra.Length && _puntosSalidaPatObra[patIdx] != null)
                {
                    posicion = _puntosSalidaPatObra[patIdx].position;
                    return true;
                }
            }

            posicion = Vector3.zero;
            return false;
        }

        private void SincronizarPinza3D()
        {
            if (_controlador == null) return;

            bool modoPinza = _controlador.SesionActiva
                && !_controlador.ModoArmadoDinActivo
                && !_controlador.ModoCableadoObraActivo
                && _controlador.HerramientaActual == ModoHerramienta220V.PinzaAmperometrica;

            if (_objetosPuntoPinza != null)
            {
                for (int i = 0; i < _objetosPuntoPinza.Length; i++)
                {
                    if (_objetosPuntoPinza[i] != null && _objetosPuntoPinza[i].activeSelf != modoPinza)
                    {
                        _objetosPuntoPinza[i].SetActive(modoPinza);
                    }
                }
            }

            if (_indicadorMordazaPinza3D != null)
            {
                PuntoPinza220V? p = _controlador.Motor.PuntoPinzaActual;
                bool mostrarMordaza = modoPinza && p.HasValue && (int)p.Value >= 0 && (int)p.Value < _puntosPinza3D.Length && _puntosPinza3D[(int)p.Value] != null;
                if (_indicadorMordazaPinza3D.gameObject.activeSelf != mostrarMordaza)
                {
                    _indicadorMordazaPinza3D.gameObject.SetActive(mostrarMordaza);
                }

                if (mostrarMordaza && p.HasValue)
                {
                    Transform objetivo = _puntosPinza3D[(int)p.Value];
                    _indicadorMordazaPinza3D.position = objetivo.position;
                    _indicadorMordazaPinza3D.rotation = objetivo.rotation;
                }
            }
        }

        private void SincronizarFlujo220V()
        {
            if (_controlador == null) return;
            bool activo = _controlador.VisionFlujo220VActiva;
            EstadoUnifilar220V uni = _controlador.Motor.ObtenerEstadoUnifilar();

            AplicarFlujoGrupo(_cablesFaseAcometida, activo && uni.AcometidaEnergizada);
            AplicarFlujoGrupo(_cablesFaseGeneralADisyuntor, activo && uni.TramoGeneralADisyuntorEnergizado);
            AplicarFlujoGrupo(_cablesFasePeineDistribucion, activo && uni.BarraDistribucionEnergizada);
            AplicarFlujoGrupo(_cablesFaseSalidaC1, activo && uni.SalidaFaseC1Energizada);
            AplicarFlujoGrupo(_cablesFaseSalidaC2, activo && uni.SalidaFaseC2Energizada);
            AplicarFlujoGrupo(_cablesFaseSalidaC3, activo && uni.SalidaFaseC3Energizada);
        }

        private void AplicarFlujoGrupo(Renderer[] grupo, bool iluminar220V)
        {
            if (grupo == null || grupo.Length == 0) return;
            Color baseCol = iluminar220V ? ColorFlujo220VBase : ColorFaseMarronBase;
            Color emiCol = iluminar220V ? EmisionFlujo220V : Color.black;

            for (int i = 0; i < grupo.Length; i++)
            {
                if (grupo[i] != null)
                {
                    AplicarColorMpb(grupo[i], baseCol, emiCol);
                }
            }
        }

        private void SincronizarMultimetro3D()
        {
            if (_controlador == null) return;
            EstadoMultimetro m = _controlador.Multimetro;

            float anguloZ = m.ModoActual == ModoMultimetro.Off
                ? 42f
                : (m.ModoActual == ModoMultimetro.VoltajeAC ? 0f : -42f);
            _rotacionObjetivoPerilla = Quaternion.Euler(0f, 0f, anguloZ);

            if (_textoLcdMultimetro3D == null) return;

            if (m.FusibleQuemado)
            {
                _textoLcdMultimetro3D.text = "FUSE ERR";
                _textoLcdMultimetro3D.color = ColorLcd3DPeligro;
                if (_textoSubLcdMultimetro3D != null) _textoSubLcdMultimetro3D.text = "FUSIBLE QUEMADO";
                return;
            }

            _textoLcdMultimetro3D.color = ColorLcd3DNormal;
            if (m.ModoActual == ModoMultimetro.Off)
            {
                _textoLcdMultimetro3D.text = "OFF";
                if (_textoSubLcdMultimetro3D != null) _textoSubLcdMultimetro3D.text = "SELECCIONE ESCALA";
            }
            else if (m.UltimaMedicion != null && m.PuntaNegraFijada.HasValue && m.PuntaRojaActual.HasValue)
            {
                _textoLcdMultimetro3D.text = m.UltimaMedicion.TextoDisplay;
                if (_textoSubLcdMultimetro3D != null)
                {
                    _textoSubLcdMultimetro3D.text = m.ModoActual == ModoMultimetro.VoltajeAC ? "AC V~ 600V" : "Ω CONTINUIDAD";
                }
            }
            else
            {
                _textoLcdMultimetro3D.text = m.ModoActual == ModoMultimetro.VoltajeAC ? "--- V~" : "--- Ω";
                if (_textoSubLcdMultimetro3D != null)
                {
                    _textoSubLcdMultimetro3D.text = m.ModoActual == ModoMultimetro.VoltajeAC ? "LISTO V~ 600V" : "LISTO Ω CONT.";
                }
            }
        }

        private void ActualizarEtiquetaDiferencial(EstadoLlave220V estado)
        {
            if (_textoEstadoDiferencial == null) return;

            if (estado == EstadoLlave220V.Disparada)
            {
                _textoEstadoDiferencial.text = "DISPARADO";
                _textoEstadoDiferencial.color = ColorBadgeDisparado;
            }
            else if (estado == EstadoLlave220V.Arriba)
            {
                _textoEstadoDiferencial.text = "ON · 30mA";
                _textoEstadoDiferencial.color = ColorBadgeOn;
            }
            else
            {
                _textoEstadoDiferencial.text = "OFF MANUAL";
                _textoEstadoDiferencial.color = ColorBadgeOff;
            }
        }

        private void ActualizarTestigo(Renderer? renderer, Text? textoEstado, bool encendido)
        {
            if (renderer != null)
            {
                AplicarColorMpb(
                    renderer,
                    encendido ? ColorTestigoEncendido : ColorTestigoApagado,
                    encendido ? EmisionTestigoEncendido : Color.black);
            }

            if (textoEstado != null)
            {
                textoEstado.text = encendido ? "220 V · OK" : "0 V · APAGADO";
                textoEstado.color = encendido ? ColorSubtextoOk : ColorSubtextoOff;
            }
        }

        private void ActualizarPunta3D(
            Transform? punta,
            LineRenderer? cable,
            BorneMonofasicoId? borne,
            Vector3 anclajeJack3D,
            float anguloX,
            float anguloY)
        {
            if (punta == null) return;

            if (!borne.HasValue)
            {
                if (punta.gameObject.activeSelf) punta.gameObject.SetActive(false);
                if (cable != null && cable.gameObject.activeSelf) cable.gameObject.SetActive(false);
                return;
            }

            int idx = (int)borne.Value;
            if (idx < 0 || idx >= _puntosBornes.Length || _puntosBornes[idx] == null)
            {
                if (punta.gameObject.activeSelf) punta.gameObject.SetActive(false);
                if (cable != null && cable.gameObject.activeSelf) cable.gameObject.SetActive(false);
                return;
            }

            if (!punta.gameObject.activeSelf) punta.gameObject.SetActive(true);
            punta.position = _puntosBornes[idx].position;
            punta.rotation = _puntosBornes[idx].rotation * Quaternion.Euler(anguloX, anguloY, 0f);

            if (cable != null)
            {
                if (!cable.gameObject.activeSelf) cable.gameObject.SetActive(true);
                Vector3 p0 = punta.TransformPoint(new Vector3(0f, 0f, -0.072f));
                Vector3 p3 = anclajeJack3D;
                Vector3 p1 = p0 + new Vector3(0.03f, -0.045f, -0.065f);
                Vector3 p2 = p3 + new Vector3(-0.04f, -0.085f, -0.055f);

                for (int i = 0; i < SegmentosCableSonda; i++)
                {
                    float t = i / (float)(SegmentosCableSonda - 1);
                    float u = 1f - t;
                    _bufferPuntosCable[i] = (u * u * u) * p0
                        + (3f * u * u * t) * p1
                        + (3f * u * t * t) * p2
                        + (t * t * t) * p3;
                }

                cable.positionCount = SegmentosCableSonda;
                cable.SetPositions(_bufferPuntosCable);
            }
        }

        private void AplicarColorMpb(Renderer renderer, Color colorBase, Color emision)
        {
            if (_mpb == null) _mpb = new MaterialPropertyBlock();
            renderer.GetPropertyBlock(_mpb);
            _mpb.SetColor(BaseColorId, colorBase);
            _mpb.SetColor(EmissionColorId, emision);
            renderer.SetPropertyBlock(_mpb);
        }
    }
}
