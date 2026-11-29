#nullable enable
using System.Text;
using TableroSimulador.Domain.Enums;
using TableroSimulador.Domain.Models;
using TableroSimulador.Domain.Monofasico220V;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace TableroSimulador.Presentation.Monofasico220V
{
    /// <summary>
    /// Controlador HUD uGUI (LegacyRuntime.ttf) para el Módulo 1: Tablero Seccional Monofásico 220 V ~ 50 Hz.
    /// Gestiona Briefing pedagógico, HUD En Vivo sin obstrucciones, Banner de herramienta activa,
    /// Multímetro Digital sin encierros, Escape Universal [Esc], Tarjeta de Pista de Criterio,
    /// Panel Ayuda [H], Toast de Feedback en vivo, Tooltip de 3 líneas, Modal Dictamen y Debriefing con barras.
    /// </summary>
    public sealed class Tablero220VHudController : MonoBehaviour
    {
        private static readonly Color FondoLcdNormal = new Color(0.11f, 0.17f, 0.12f, 1f);
        private static readonly Color FondoLcdPeligro = new Color(0.34f, 0.06f, 0.06f, 1f);
        private static readonly Color ColorTextoLcd = new Color(0.68f, 0.98f, 0.72f, 1f);
        private static readonly Color ColorToolActiva = new Color(0.16f, 0.58f, 0.76f, 1f);
        private static readonly Color ColorToolReemplazarActiva = new Color(0.84f, 0.52f, 0.10f, 1f);
        private static readonly Color FondoBannerMano = new Color(0.08f, 0.11f, 0.16f, 0.92f);
        private static readonly Color FondoBannerTester = new Color(0.06f, 0.22f, 0.30f, 0.95f);
        private static readonly Color FondoBannerIntervencion = new Color(0.36f, 0.20f, 0.04f, 0.96f);

        private const float DuracionToastSegundos = 3.5f;

        [Header("Controladores")]
        [SerializeField] private TableroMonofasicoController _controlador = null!;
        [SerializeField] private DesktopInteractor220V? _interactor;
        [SerializeField] private AudioFeedback220V? _audioFeedback;
        [SerializeField] private RectTransform? _canvasRect;

        [Header("Pantallas")]
        [SerializeField] private GameObject _pantallaInicio = null!;
        [SerializeField] private GameObject _pantallaEnVivo = null!;
        [SerializeField] private GameObject _modalDictamen = null!;
        [SerializeField] private GameObject _pantallaCierre = null!;

        [Header("Briefing (Inicio)")]
        [SerializeField] private InputField _nombre = null!;
        [SerializeField] private InputField _legajo = null!;
        [SerializeField] private InputField _institucion = null!;
        [SerializeField] private InputField _cohorte = null!;
        [SerializeField] private Dropdown _modo = null!;
        [SerializeField] private Dropdown _escenario = null!;
        [SerializeField] private Text _textoDescripcionEscenarioBriefing = null!;
        [SerializeField] private Text _textoDescripcionModoBriefing = null!;
        [SerializeField] private Text _errorInicio = null!;
        [SerializeField] private Button _botonIniciar = null!;

        [Header("En Vivo — Franja Superior")]
        [SerializeField] private Text _textoOrdenTrabajo = null!;
        [SerializeField] private Text _textoCronometro = null!;
        [SerializeField] private Button _botonAyuda = null!;
        [SerializeField] private Button _botonPista = null!;
        [SerializeField] private Button _botonReiniciar = null!;
        [SerializeField] private Button _botonEscenarios = null!;
        [SerializeField] private Button _botonAudio = null!;
        [SerializeField] private Text _textoAudio = null!;
        [SerializeField] private Button _botonAbrirDictamen = null!;

        [Header("En Vivo — Banner Herramienta Activa y Tarjeta Pista")]
        [SerializeField] private Image _fondoBannerHerramienta = null!;
        [SerializeField] private Image _bordeBannerHerramienta = null!;
        [SerializeField] private Text _textoBannerHerramienta = null!;
        [SerializeField] private GameObject _tarjetaPistaCriterio = null!;
        [SerializeField] private Text _textoPistaCriterio = null!;
        [SerializeField] private Button _botonCerrarPista = null!;

        [Header("En Vivo — Panel Desplegable Ayuda [H]")]
        [SerializeField] private GameObject _panelAyudaControles = null!;
        [SerializeField] private Button _botonCerrarAyuda = null!;
        [SerializeField] private Button? _fondoCerrarAyuda;

        [Header("En Vivo — Franja Inferior, Herramientas y Toast")]
        [SerializeField] private Button _botonMano = null!;
        [SerializeField] private Button _botonTester = null!;
        [SerializeField] private Button _botonReemplazar = null!;
        [SerializeField] private Image _bordeFeedback = null!;
        [SerializeField] private Text _textoFeedback = null!;
        [SerializeField] private GameObject _panelToast = null!;
        [SerializeField] private Image _bordeToast = null!;
        [SerializeField] private Text _textoToast = null!;

        [Header("Panel Lateral Multímetro Digital")]
        [SerializeField] private GameObject _panelMultimetro = null!;
        [SerializeField] private Image _fondoLcd = null!;
        [SerializeField] private Text _textoLcd = null!;
        [SerializeField] private Text _textoSubLcd = null!;
        [SerializeField] private Text _textoPuntaNegra = null!;
        [SerializeField] private Text _textoPuntaRoja = null!;
        [SerializeField] private Button _botonEscalaOff = null!;
        [SerializeField] private Button _botonEscalaVoltaje = null!;
        [SerializeField] private Button _botonEscalaContinuidad = null!;
        [SerializeField] private Button _botonSoltarPuntas = null!;
        [SerializeField] private Button _botonCerrarTester = null!;
        [SerializeField] private Button _botonReemplazarFusible = null!;
        [SerializeField] private Text _textoAlertaFusible = null!;

        [Header("Tooltip Dinámico (3 líneas)")]
        [SerializeField] private RectTransform _panelTooltip = null!;
        [SerializeField] private Image _bordeTooltip = null!;
        [SerializeField] private Text _textoTooltipTitulo = null!;
        [SerializeField] private Text _textoTooltipFuncion = null!;
        [SerializeField] private Text _textoTooltipAccion = null!;

        [Header("Modal Dictamen (5 opciones)")]
        [SerializeField] private Button[] _botonesDictamen = new Button[5];
        [SerializeField] private Button _botonCancelarDictamen = null!;
        [SerializeField] private Button? _fondoCerrarDictamen;

        [Header("Debriefing (Cierre)")]
        [SerializeField] private Image _bannerVeredicto = null!;
        [SerializeField] private Text _textoVeredicto = null!;
        [SerializeField] private Text _textoResumenFinal = null!;
        [SerializeField] private Text[] _textosDimensiones = new Text[4];
        [SerializeField] private Image[] _barrasDimensiones = new Image[4];
        [SerializeField] private Text _textoHallazgos = null!;
        [SerializeField] private Text _textoRutaTelemetria = null!;
        [SerializeField] private Button _botonAbrirCarpeta = null!;
        [SerializeField] private Button _botonReintentarDebriefing = null!;
        [SerializeField] private Button _botonNuevaSesion = null!;

        private Canvas? _canvas;
        private ElementoInteractuable220V? _hoverActual;
        private int _ultimoSegundo = -1;
        private float _tiempoRestanteToast;

        public bool TieneModalBloqueanteAbierto
        {
            get
            {
                return (_modalDictamen != null && _modalDictamen.activeSelf)
                    || (_panelAyudaControles != null && _panelAyudaControles.activeSelf);
            }
        }

        private void Awake()
        {
            if (_canvasRect == null)
            {
                _canvas = GetComponentInParent<Canvas>();
                if (_canvas != null) _canvasRect = _canvas.transform as RectTransform;
            }
            else
            {
                _canvas = _canvasRect.GetComponent<Canvas>();
            }
        }

        private void Start()
        {
            if (!Application.isPlaying) return;
            ActualizarDescripcionesBriefing();
            if (_controlador.UltimoResultado != null)
            {
                MostrarCierre(_controlador.UltimoResultado, _controlador.UltimaRutaJson);
            }
            else if (_controlador.SesionActiva)
            {
                MostrarEnVivo();
            }
            else
            {
                MostrarPantalla(_pantallaInicio);
            }
        }

        private void OnEnable()
        {
            _botonIniciar.onClick.AddListener(IniciarDesdeBriefing);
            _modo.onValueChanged.AddListener(ManejarCambioDropdownBriefing);
            _escenario.onValueChanged.AddListener(ManejarCambioDropdownBriefing);

            _botonAyuda.onClick.AddListener(AlternarPanelAyuda);
            _botonPista.onClick.AddListener(SolicitarPista);
            _botonReiniciar.onClick.AddListener(ReiniciarSesion);
            _botonEscenarios.onClick.AddListener(VolverABriefing);
            _botonAudio.onClick.AddListener(AlternarAudio);
            _botonAbrirDictamen.onClick.AddListener(AbrirModalDictamen);

            _botonCerrarPista.onClick.AddListener(CerrarTarjetaPista);
            _botonCerrarAyuda.onClick.AddListener(CerrarPanelAyuda);
            if (_fondoCerrarAyuda != null) _fondoCerrarAyuda.onClick.AddListener(CerrarPanelAyuda);

            _botonMano.onClick.AddListener(SeleccionarMano);
            _botonTester.onClick.AddListener(SeleccionarTester);
            _botonReemplazar.onClick.AddListener(SeleccionarReemplazar);

            _botonEscalaOff.onClick.AddListener(EscalaOff);
            _botonEscalaVoltaje.onClick.AddListener(EscalaVoltaje);
            _botonEscalaContinuidad.onClick.AddListener(EscalaContinuidad);
            _botonSoltarPuntas.onClick.AddListener(SoltarPuntas);
            _botonCerrarTester.onClick.AddListener(CerrarTester);
            _botonReemplazarFusible.onClick.AddListener(ReemplazarFusible);

            _botonCancelarDictamen.onClick.AddListener(CerrarModalDictamen);
            if (_fondoCerrarDictamen != null) _fondoCerrarDictamen.onClick.AddListener(CerrarModalDictamen);
            for (int i = 0; i < _botonesDictamen.Length; i++)
            {
                int indice = i;
                if (_botonesDictamen[i] != null)
                {
                    _botonesDictamen[i].onClick.AddListener(delegate { ElegirDictamen((DictamenTecnico220V)indice); });
                }
            }

            _botonAbrirCarpeta.onClick.AddListener(AbrirCarpeta);
            _botonReintentarDebriefing.onClick.AddListener(ReintentarDesdeDebriefing);
            _botonNuevaSesion.onClick.AddListener(VolverABriefing);

            _controlador.OnSesionIniciada += MostrarEnVivo;
            _controlador.OnEstadoTableroActualizado += RefrescarHudEnVivo;
            _controlador.OnHerramientaCambiada += ManejarHerramientaCambiada;
            _controlador.OnMensajeFeedback += MostrarFeedbackYToast;
            _controlador.OnPistaSolicitada += ManejarPistaSolicitada;
            _controlador.OnSesionFinalizada += MostrarCierre;

            if (_interactor != null) _interactor.OnElementoHoverCambiado += ManejarHoverCambiado;
            if (_audioFeedback != null) _audioFeedback.OnAudioEstadoCambiado += ActualizarTextoAudio;

            ActualizarTextoAudio(_audioFeedback == null || _audioFeedback.AudioActivo);
            ActualizarDescripcionesBriefing();
            OcultarTooltip();
        }

        private void OnDisable()
        {
            _botonIniciar.onClick.RemoveListener(IniciarDesdeBriefing);
            _modo.onValueChanged.RemoveListener(ManejarCambioDropdownBriefing);
            _escenario.onValueChanged.RemoveListener(ManejarCambioDropdownBriefing);

            _botonAyuda.onClick.RemoveListener(AlternarPanelAyuda);
            _botonPista.onClick.RemoveListener(SolicitarPista);
            _botonReiniciar.onClick.RemoveListener(ReiniciarSesion);
            _botonEscenarios.onClick.RemoveListener(VolverABriefing);
            _botonAudio.onClick.RemoveListener(AlternarAudio);
            _botonAbrirDictamen.onClick.RemoveListener(AbrirModalDictamen);

            _botonCerrarPista.onClick.RemoveListener(CerrarTarjetaPista);
            _botonCerrarAyuda.onClick.RemoveListener(CerrarPanelAyuda);
            if (_fondoCerrarAyuda != null) _fondoCerrarAyuda.onClick.RemoveListener(CerrarPanelAyuda);

            _botonMano.onClick.RemoveListener(SeleccionarMano);
            _botonTester.onClick.RemoveListener(SeleccionarTester);
            _botonReemplazar.onClick.RemoveListener(SeleccionarReemplazar);

            _botonEscalaOff.onClick.RemoveListener(EscalaOff);
            _botonEscalaVoltaje.onClick.RemoveListener(EscalaVoltaje);
            _botonEscalaContinuidad.onClick.RemoveListener(EscalaContinuidad);
            _botonSoltarPuntas.onClick.RemoveListener(SoltarPuntas);
            _botonCerrarTester.onClick.RemoveListener(CerrarTester);
            _botonReemplazarFusible.onClick.RemoveListener(ReemplazarFusible);

            _botonCancelarDictamen.onClick.RemoveListener(CerrarModalDictamen);
            if (_fondoCerrarDictamen != null) _fondoCerrarDictamen.onClick.RemoveListener(CerrarModalDictamen);
            for (int i = 0; i < _botonesDictamen.Length; i++)
            {
                if (_botonesDictamen[i] != null) _botonesDictamen[i].onClick.RemoveAllListeners();
            }

            _botonAbrirCarpeta.onClick.RemoveListener(AbrirCarpeta);
            _botonReintentarDebriefing.onClick.RemoveListener(ReintentarDesdeDebriefing);
            _botonNuevaSesion.onClick.RemoveListener(VolverABriefing);

            _controlador.OnSesionIniciada -= MostrarEnVivo;
            _controlador.OnEstadoTableroActualizado -= RefrescarHudEnVivo;
            _controlador.OnHerramientaCambiada -= ManejarHerramientaCambiada;
            _controlador.OnMensajeFeedback -= MostrarFeedbackYToast;
            _controlador.OnPistaSolicitada -= ManejarPistaSolicitada;
            _controlador.OnSesionFinalizada -= MostrarCierre;

            if (_interactor != null) _interactor.OnElementoHoverCambiado -= ManejarHoverCambiado;
            if (_audioFeedback != null) _audioFeedback.OnAudioEstadoCambiado -= ActualizarTextoAudio;

            OcultarTooltip();
        }

        private void Update()
        {
            if (_controlador.SesionActiva)
            {
                int seg = (int)_controlador.SegundosTranscurridos;
                if (seg != _ultimoSegundo)
                {
                    _ultimoSegundo = seg;
                    _textoCronometro.text = "TIEMPO  " + FormatearTiempo(seg);
                }

                // Pulso sutil en los botones de escala cuando el tester está abierto en OFF
                if (_controlador.HerramientaActual == ModoHerramienta220V.TesterMultimetro
                    && _controlador.Multimetro.ModoActual == ModoMultimetro.Off
                    && !_controlador.Multimetro.FusibleQuemado)
                {
                    float pulso = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 5.0f);
                    Color cPulso = Color.Lerp(EstiloHud.Control, new Color(0.24f, 0.52f, 0.64f, 1f), pulso * 0.75f);
                    if (_botonEscalaVoltaje != null && _botonEscalaVoltaje.image != null) _botonEscalaVoltaje.image.color = cPulso;
                    if (_botonEscalaContinuidad != null && _botonEscalaContinuidad.image != null) _botonEscalaContinuidad.image.color = cPulso;
                }
            }

            if (_tiempoRestanteToast > 0f)
            {
                _tiempoRestanteToast -= Time.unscaledDeltaTime;
                if (_tiempoRestanteToast <= 0f && _panelToast != null && _panelToast.activeSelf)
                {
                    _panelToast.SetActive(false);
                }
            }

            if (_hoverActual != null && _panelTooltip != null && _panelTooltip.gameObject.activeSelf)
            {
                if (!_controlador.SesionActiva || TieneModalBloqueanteAbierto || (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()))
                {
                    OcultarTooltip();
                }
                else if (Mouse.current != null)
                {
                    PosicionarTooltip(Mouse.current.position.ReadValue());
                }
            }
        }

        /// <summary>
        /// Escape Universal ([Esc] o clic derecho sobre fondo vacío):
        /// 1. Cierra modales abiertos (Dictamen, Ayuda o Tarjeta Pista).
        /// 2. Si está en [3] Reemplazar -> vuelve a [1] Mano.
        /// 3. Si está en [2] Tester -> si hay puntas apoyadas las suelta primero; si no, cierra el tester y vuelve a [1] Mano.
        /// </summary>
        public void ProcesarEscapeUniversal()
        {
            if (!_controlador.SesionActiva) return;

            if (_modalDictamen != null && _modalDictamen.activeSelf)
            {
                CerrarModalDictamen();
                return;
            }

            if (_panelAyudaControles != null && _panelAyudaControles.activeSelf)
            {
                CerrarPanelAyuda();
                return;
            }

            if (_tarjetaPistaCriterio != null && _tarjetaPistaCriterio.activeSelf)
            {
                CerrarTarjetaPista();
                return;
            }

            if (_controlador.HerramientaActual == ModoHerramienta220V.ReemplazarModulo)
            {
                _controlador.EstablecerHerramienta(ModoHerramienta220V.ManoOperar);
                MostrarFeedbackYToast("Modo Intervención cancelado. Volviste a [1] MANO.", EstiloHud.Secundario);
                return;
            }

            if (_controlador.HerramientaActual == ModoHerramienta220V.TesterMultimetro)
            {
                EstadoMultimetro m = _controlador.Multimetro;
                if (m.PuntaNegraFijada.HasValue || m.PuntaRojaActual.HasValue)
                {
                    _controlador.SoltarPuntasTester();
                    MostrarFeedbackYToast("Puntas desconectadas. Presioná [Esc] otra vez o 'Cerrar Tester' para volver a [1] MANO.", EstiloHud.Secundario);
                }
                else
                {
                    _controlador.CerrarTesterAVolverMano();
                }
            }
        }

        public void AlternarPanelAyuda()
        {
            if (!_controlador.SesionActiva || _panelAyudaControles == null) return;
            bool nuevoEstado = !_panelAyudaControles.activeSelf;
            if (nuevoEstado)
            {
                if (_modalDictamen != null) _modalDictamen.SetActive(false);
                OcultarTooltip();
            }
            _panelAyudaControles.SetActive(nuevoEstado);
        }

        private void CerrarPanelAyuda()
        {
            if (_panelAyudaControles != null) _panelAyudaControles.SetActive(false);
        }

        private void CerrarTarjetaPista()
        {
            if (_tarjetaPistaCriterio != null) _tarjetaPistaCriterio.SetActive(false);
        }

        private void ManejarCambioDropdownBriefing(int _)
        {
            ActualizarDescripcionesBriefing();
        }

        private void ActualizarDescripcionesBriefing()
        {
            if (_escenario != null && _textoDescripcionEscenarioBriefing != null)
            {
                EscenarioMonofasico220V esc = (EscenarioMonofasico220V)Mathf.Clamp(_escenario.value, 0, 2);
                _textoDescripcionEscenarioBriefing.text = CatalogoTextosMonofasico220V.ObtenerResumenCotidianoEscenario(esc);
            }

            if (_modo != null && _textoDescripcionModoBriefing != null)
            {
                ModoSimulacion modo = _modo.value == 0 ? ModoSimulacion.Guiado : ModoSimulacion.Evaluacion;
                _textoDescripcionModoBriefing.text = CatalogoTextosMonofasico220V.ObtenerDescripcionModo(modo);
            }
        }

        private void IniciarDesdeBriefing()
        {
            if (string.IsNullOrWhiteSpace(_nombre.text) || string.IsNullOrWhiteSpace(_legajo.text)
                || string.IsNullOrWhiteSpace(_institucion.text) || string.IsNullOrWhiteSpace(_cohorte.text))
            {
                _errorInicio.text = "Completá los cuatro campos de identificación para iniciar.";
                return;
            }

            EscenarioMonofasico220V escenario = (EscenarioMonofasico220V)Mathf.Clamp(_escenario.value, 0, 2);
            ModoSimulacion modo = _modo.value == 0 ? ModoSimulacion.Guiado : ModoSimulacion.Evaluacion;

            MetadatosSesion meta = new MetadatosSesion(
                sesionId: null,
                simuladorId: CatalogoTextosMonofasico220V.SimuladorIdMonofasico,
                schemaVersion: MetadatosSesion.SchemaVersionPorDefecto,
                nombreOperario: _nombre.text,
                identificadorOperario: _legajo.text,
                institucionOEmpresa: _institucion.text,
                cohorteOCurso: _cohorte.text,
                modo: modo,
                escenario: CatalogoTextosMonofasico220V.ObtenerNombreEscenario(escenario),
                plataforma: Application.platform == RuntimePlatform.Android ? "Quest/OpenXR" : "Desktop",
                versionSimulador: "2.2.0");

            _errorInicio.text = string.Empty;
            _controlador.IniciarNuevaSesion(escenario, modo, meta);
        }

        private void MostrarPantalla(GameObject activa)
        {
            _pantallaInicio.SetActive(activa == _pantallaInicio);
            _pantallaEnVivo.SetActive(activa == _pantallaEnVivo);
            _pantallaCierre.SetActive(activa == _pantallaCierre);
            _modalDictamen.SetActive(false);
            if (_panelAyudaControles != null) _panelAyudaControles.SetActive(false);
            if (_tarjetaPistaCriterio != null) _tarjetaPistaCriterio.SetActive(false);
            if (_panelToast != null) _panelToast.SetActive(false);
            _tiempoRestanteToast = 0f;
            OcultarTooltip();
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
        }

        private void MostrarEnVivo()
        {
            MostrarPantalla(_pantallaEnVivo);
            _ultimoSegundo = -1;
            _textoCronometro.text = "TIEMPO  00:00";
            _textoOrdenTrabajo.text = CatalogoTextosMonofasico220V.ObtenerOrdenDeTrabajo(_controlador.EscenarioActual);
            MostrarFeedbackYToast(
                "Sesión iniciada. Usá [1] Mano, [2] Tester o [3] Reemplazar · [H] Ayuda · [Esc] Salir de herramienta.",
                EstiloHud.Acento);
            RefrescarHudEnVivo();
        }

        private void RefrescarHudEnVivo()
        {
            ModoHerramienta220V h = _controlador.HerramientaActual;
            ColorearBotonHerramienta(_botonMano, h == ModoHerramienta220V.ManoOperar, ColorToolActiva);
            ColorearBotonHerramienta(_botonTester, h == ModoHerramienta220V.TesterMultimetro, ColorToolActiva);
            ColorearBotonHerramienta(_botonReemplazar, h == ModoHerramienta220V.ReemplazarModulo, ColorToolReemplazarActiva);

            ActualizarBannerHerramienta(h);

            if (_botonPista != null)
            {
                _botonPista.gameObject.SetActive(_controlador.ModoActual == ModoSimulacion.Guiado);
            }

            if (_panelMultimetro != null)
            {
                _panelMultimetro.SetActive(h == ModoHerramienta220V.TesterMultimetro);
            }

            RefrescarPanelMultimetro();

            if (_hoverActual != null)
            {
                ActualizarContenidoTooltip(_hoverActual);
            }
        }

        private void ActualizarBannerHerramienta(ModoHerramienta220V herramienta)
        {
            if (_textoBannerHerramienta == null || _fondoBannerHerramienta == null) return;

            if (herramienta == ModoHerramienta220V.ManoOperar)
            {
                _fondoBannerHerramienta.color = FondoBannerMano;
                if (_bordeBannerHerramienta != null) _bordeBannerHerramienta.color = EstiloHud.Secundario;
                _textoBannerHerramienta.color = EstiloHud.Texto;
                _textoBannerHerramienta.text = "HERRAMIENTA: MANO · Clic en palancas o botón Test (T)";
            }
            else if (herramienta == ModoHerramienta220V.TesterMultimetro)
            {
                _fondoBannerHerramienta.color = FondoBannerTester;
                if (_bordeBannerHerramienta != null) _bordeBannerHerramienta.color = EstiloHud.Acento;
                _textoBannerHerramienta.color = Color.white;
                _textoBannerHerramienta.text = "HERRAMIENTA: TESTER · Clic der.: Punta Negra | Clic izq.: Punta Roja | [X] Soltar | [Esc] Salir";
            }
            else
            {
                _fondoBannerHerramienta.color = FondoBannerIntervencion;
                if (_bordeBannerHerramienta != null) _bordeBannerHerramienta.color = EstiloHud.Alerta;
                _textoBannerHerramienta.color = EstiloHud.Alerta;
                _textoBannerHerramienta.text = "MODO INTERVENCIÓN · Clic en el módulo a reemplazar (¡verificá corte y 0 V antes!) · [Esc] Cancelar";
            }
        }

        private void RefrescarPanelMultimetro()
        {
            EstadoMultimetro m = _controlador.Multimetro;

            ColorearBotonEscala(_botonEscalaOff, m.ModoActual == ModoMultimetro.Off, "OFF");
            ColorearBotonEscala(_botonEscalaVoltaje, m.ModoActual == ModoMultimetro.VoltajeAC, "V~ 600V");
            ColorearBotonEscala(_botonEscalaContinuidad, m.ModoActual == ModoMultimetro.Continuidad, "Ω CONT.");

            bool tienePuntas = m.PuntaNegraFijada.HasValue || m.PuntaRojaActual.HasValue;
            if (_botonSoltarPuntas != null)
            {
                _botonSoltarPuntas.interactable = tienePuntas;
            }

            if (_botonReemplazarFusible != null)
            {
                _botonReemplazarFusible.gameObject.SetActive(m.FusibleQuemado);
            }

            if (_textoAlertaFusible != null)
            {
                _textoAlertaFusible.gameObject.SetActive(m.FusibleQuemado);
                if (m.FusibleQuemado)
                {
                    _textoAlertaFusible.text = "FUSIBLE QUEMADO: No midas Continuidad (Ω) con 220 V vivos";
                }
            }

            _textoPuntaNegra.text = "● NEGRA (Ref.): " + (m.PuntaNegraFijada.HasValue
                ? CatalogoTextosMonofasico220V.ObtenerNombreBorne(m.PuntaNegraFijada.Value)
                : "Sin apoyar — Clic der. en borne");
            _textoPuntaRoja.text = "● ROJA (Medir): " + (m.PuntaRojaActual.HasValue
                ? CatalogoTextosMonofasico220V.ObtenerNombreBorne(m.PuntaRojaActual.Value)
                : "Sin apoyar — Clic izq. en borne");

            if (m.FusibleQuemado)
            {
                _fondoLcd.color = FondoLcdPeligro;
                _textoLcd.color = EstiloHud.Peligro;
                _textoLcd.text = "FUSE ERR";
                _textoSubLcd.text = "FUSIBLE QUEMADO · Tocá 'Reemplazar Fusible'";
                return;
            }

            _fondoLcd.color = FondoLcdNormal;
            _textoLcd.color = ColorTextoLcd;

            if (m.ModoActual == ModoMultimetro.Off)
            {
                _textoLcd.text = "OFF";
                _textoSubLcd.text = "Elegí escala V~ 600V o Ω CONT. abajo";
            }
            else if (m.UltimaMedicion != null && m.PuntaNegraFijada.HasValue && m.PuntaRojaActual.HasValue)
            {
                _textoLcd.text = m.UltimaMedicion.TextoDisplay;
                _textoSubLcd.text = m.ModoActual == ModoMultimetro.VoltajeAC ? "AC VOLTS · 600 V~ MAX" : "CONTINUIDAD · Ω / BEEP";
            }
            else
            {
                _textoLcd.text = m.ModoActual == ModoMultimetro.VoltajeAC ? "--- V~" : "--- Ω";
                _textoSubLcd.text = !m.PuntaNegraFijada.HasValue
                    ? "Clic der. en borne = Punta Negra (Ref.)"
                    : "Clic izq. en borne = Medir con Roja";
            }
        }

        private void ManejarHerramientaCambiada(ModoHerramienta220V _)
        {
            RefrescarHudEnVivo();
        }

        private void ManejarPistaSolicitada(string pista, bool concedida)
        {
            if (concedida && _tarjetaPistaCriterio != null && _textoPistaCriterio != null)
            {
                _textoPistaCriterio.text = pista;
                _tarjetaPistaCriterio.SetActive(true);
            }
        }

        private void MostrarFeedbackYToast(string texto, Color color)
        {
            if (_textoFeedback != null)
            {
                _textoFeedback.text = texto;
                _textoFeedback.color = color;
            }
            if (_bordeFeedback != null) _bordeFeedback.color = color;

            if (_panelToast != null && _textoToast != null && _pantallaEnVivo.activeSelf)
            {
                _textoToast.text = texto;
                _textoToast.color = color;
                if (_bordeToast != null) _bordeToast.color = color;
                _panelToast.SetActive(true);
                _tiempoRestanteToast = DuracionToastSegundos;
            }
        }

        private void AbrirModalDictamen()
        {
            if (!_controlador.SesionActiva) return;
            if (_panelAyudaControles != null) _panelAyudaControles.SetActive(false);
            OcultarTooltip();
            _modalDictamen.SetActive(true);
        }

        private void CerrarModalDictamen()
        {
            _modalDictamen.SetActive(false);
        }

        private void ElegirDictamen(DictamenTecnico220V dictamen)
        {
            _modalDictamen.SetActive(false);
            _controlador.EmitirDictamen(dictamen);
        }

        private void MostrarCierre(ResultadoEvaluacion220V res, string rutaJson)
        {
            MostrarPantalla(_pantallaCierre);

            Color colorBanner = res.OcurrioAccidenteFatal
                ? new Color(0.55f, 0.10f, 0.10f, 1f)
                : (res.EsAprobado ? new Color(0.10f, 0.42f, 0.24f, 1f) : new Color(0.52f, 0.30f, 0.08f, 1f));

            _bannerVeredicto.color = colorBanner;
            _textoVeredicto.text = res.ReporteTelemetria.Evaluacion.VeredictoFinal;
            _textoResumenFinal.text = "PUNTAJE FINAL: " + res.PuntajeFinal + " / 100   |   TIEMPO: "
                + FormatearTiempo((int)res.ReporteTelemetria.DuracionTotalSegundos)
                + "   |   PISTAS USADAS: " + res.ReporteTelemetria.TotalAyudasSolicitadas
                + "   |   " + CatalogoTextosMonofasico220V.ObtenerNombreEscenario(res.Escenario);

            DimensionesDesempeno220V d = res.Dimensiones220V;
            AsignarDimension(0, "SEGURIDAD CRÍTICA", d.SeguridadCritica);
            AsignarDimension(1, "CRITERIO DIAGNÓSTICO", d.CriterioDiagnostico);
            AsignarDimension(2, "DOMINIO INSTRUMENTAL", d.DominioInstrumental);
            AsignarDimension(3, "EFICIENCIA OPERATIVA", d.EficienciaOperativa);

            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < res.HallazgosTecnicos.Count; i++)
            {
                sb.AppendLine(res.HallazgosTecnicos[i]);
            }
            _textoHallazgos.text = sb.ToString();
            _textoHallazgos.rectTransform.sizeDelta = new Vector2(_textoHallazgos.rectTransform.sizeDelta.x, Mathf.Max(190f, _textoHallazgos.preferredHeight + 18f));

            _textoRutaTelemetria.text = string.IsNullOrEmpty(rutaJson)
                ? "Telemetría JSON v1.0 (simuladorId: tablero-monofasico-220v) generada en memoria."
                : "Telemetría JSON v1.0 exportada en:\n" + rutaJson;

            _botonAbrirCarpeta.gameObject.SetActive(_controlador.PuedeAbrirCarpetaTelemetria);
        }

        private void AsignarDimension(int idx, string titulo, double valor)
        {
            Color color = valor >= 75.0 ? EstiloHud.Exito : (valor >= 50.0 ? EstiloHud.Alerta : EstiloHud.Peligro);
            if (idx < _textosDimensiones.Length && _textosDimensiones[idx] != null)
            {
                _textosDimensiones[idx].text = titulo + "\n" + valor.ToString("0.0") + " / 100";
                _textosDimensiones[idx].color = color;
            }

            if (idx < _barrasDimensiones.Length && _barrasDimensiones[idx] != null)
            {
                float ratio = Mathf.Clamp01((float)(valor / 100.0));
                RectTransform rt = _barrasDimensiones[idx].rectTransform;
                rt.anchorMin = new Vector2(0f, 0f);
                rt.anchorMax = new Vector2(ratio, 1f);
                rt.offsetMin = Vector2.zero;
                rt.offsetMax = Vector2.zero;
                _barrasDimensiones[idx].color = color;
            }
        }

        private void ManejarHoverCambiado(ElementoInteractuable220V? elemento, Vector2 posCursor)
        {
            _hoverActual = elemento;
            if (elemento == null || !_controlador.SesionActiva || TieneModalBloqueanteAbierto)
            {
                OcultarTooltip();
                return;
            }

            ActualizarContenidoTooltip(elemento);
            if (!_panelTooltip.gameObject.activeSelf) _panelTooltip.gameObject.SetActive(true);
            PosicionarTooltip(posCursor);
        }

        private void ActualizarContenidoTooltip(ElementoInteractuable220V elemento)
        {
            _textoTooltipTitulo.text = elemento.ObtenerTituloTooltip();
            if (_textoTooltipFuncion != null)
            {
                _textoTooltipFuncion.text = elemento.ObtenerFuncionTooltip();
            }
            _textoTooltipAccion.text = elemento.ObtenerAccionTooltip(_controlador.HerramientaActual);
            Color colorAcento = _controlador.HerramientaActual == ModoHerramienta220V.ReemplazarModulo
                ? EstiloHud.Alerta
                : EstiloHud.Acento;
            _bordeTooltip.color = colorAcento;
            _textoTooltipAccion.color = colorAcento;
        }

        private void OcultarTooltip()
        {
            _hoverActual = null;
            if (_panelTooltip != null && _panelTooltip.gameObject.activeSelf)
            {
                _panelTooltip.gameObject.SetActive(false);
            }
        }

        private void PosicionarTooltip(Vector2 posPantalla)
        {
            if (_panelTooltip == null || _canvasRect == null) return;
            Camera? cam = _canvas != null && _canvas.renderMode != RenderMode.ScreenSpaceOverlay ? _canvas.worldCamera : null;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(_canvasRect, posPantalla, cam, out Vector2 pt)) return;

            Rect lim = _canvasRect.rect;
            Vector2 tam = _panelTooltip.sizeDelta;
            float x = pt.x + 22f;
            float y = pt.y - 22f;
            if (x + tam.x > lim.xMax - 14f) x = pt.x - 22f - tam.x;
            if (y - tam.y < lim.yMin + 14f) y = pt.y + 22f + tam.y;

            _panelTooltip.anchoredPosition = new Vector2(
                Mathf.Clamp(x, lim.xMin + 14f, lim.xMax - tam.x - 14f),
                Mathf.Clamp(y, lim.yMin + tam.y + 14f, lim.yMax - 14f));
        }

        private void SeleccionarMano() { _controlador.EstablecerHerramienta(ModoHerramienta220V.ManoOperar); }
        private void SeleccionarTester() { _controlador.EstablecerHerramienta(ModoHerramienta220V.TesterMultimetro); }
        private void SeleccionarReemplazar() { _controlador.EstablecerHerramienta(ModoHerramienta220V.ReemplazarModulo); }
        private void SolicitarPista() { _controlador.SolicitarPista(); }
        private void ReiniciarSesion() { if (_controlador.SesionActiva) _controlador.ReiniciarSesionActual(); }
        private void ReintentarDesdeDebriefing() { _controlador.ReiniciarSesionActual(); }
        private void EscalaOff() { _controlador.SeleccionarModoMultimetro(ModoMultimetro.Off); }
        private void EscalaVoltaje() { _controlador.SeleccionarModoMultimetro(ModoMultimetro.VoltajeAC); }
        private void EscalaContinuidad() { _controlador.SeleccionarModoMultimetro(ModoMultimetro.Continuidad); }
        private void SoltarPuntas() { _controlador.SoltarPuntasTester(); }
        private void CerrarTester() { _controlador.CerrarTesterAVolverMano(); }
        private void ReemplazarFusible() { _controlador.ReemplazarFusibleTester(); }
        private void AlternarAudio() { _audioFeedback?.AlternarAudio(); }
        private void AbrirCarpeta() { _controlador.AbrirCarpetaTelemetria(); }
        private void VolverABriefing()
        {
            ActualizarDescripcionesBriefing();
            MostrarPantalla(_pantallaInicio);
        }

        private void ActualizarTextoAudio(bool activo)
        {
            if (_textoAudio != null) _textoAudio.text = activo ? "Audio: ON [M]" : "Audio: OFF [M]";
        }

        private static void ColorearBotonHerramienta(Button boton, bool activo, Color colorActivo)
        {
            if (boton == null || boton.image == null) return;
            boton.image.color = activo ? colorActivo : EstiloHud.Control;
            Text? txt = boton.GetComponentInChildren<Text>(true);
            if (txt != null)
            {
                txt.color = activo ? Color.white : EstiloHud.Secundario;
                txt.fontStyle = activo ? FontStyle.Bold : FontStyle.Normal;
            }
        }

        private static void ColorearBotonEscala(Button boton, bool activo, string etiquetaBase)
        {
            if (boton == null || boton.image == null) return;
            boton.image.color = activo ? EstiloHud.Alerta : EstiloHud.Control;
            Text? txt = boton.GetComponentInChildren<Text>(true);
            if (txt != null)
            {
                txt.text = activo ? ("● " + etiquetaBase) : etiquetaBase;
                txt.color = activo ? EstiloHud.Fondo : EstiloHud.Texto;
                txt.fontStyle = activo ? FontStyle.Bold : FontStyle.Normal;
            }
        }

        private static string FormatearTiempo(int totalSegundos)
        {
            int mins = totalSegundos / 60;
            int segs = totalSegundos % 60;
            return mins.ToString("00") + ":" + segs.ToString("00");
        }
    }
}
