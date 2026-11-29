#nullable enable
using System;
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
    /// Gestiona Briefing (3 escenarios), HUD En Vivo sin obstruir el tablero, Multímetro Digital Industrial lateral,
    /// Tooltip dinámico en hover, Modal de Dictamen Técnico (5 opciones) y Debriefing en 4 dimensiones.
    /// </summary>
    public sealed class Tablero220VHudController : MonoBehaviour
    {
        private static readonly Color FondoLcdNormal = new Color(0.11f, 0.17f, 0.12f, 1f);
        private static readonly Color FondoLcdPeligro = new Color(0.32f, 0.06f, 0.06f, 1f);
        private static readonly Color ColorTextoLcd = new Color(0.68f, 0.98f, 0.72f, 1f);
        private static readonly Color ColorToolActiva = new Color(0.18f, 0.62f, 0.78f, 1f);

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
        [SerializeField] private Text _errorInicio = null!;
        [SerializeField] private Button _botonIniciar = null!;

        [Header("En Vivo — Franja Superior")]
        [SerializeField] private Text _textoOrdenTrabajo = null!;
        [SerializeField] private Text _textoCronometro = null!;
        [SerializeField] private Button _botonAbrirDictamen = null!;
        [SerializeField] private Button _botonAudio = null!;
        [SerializeField] private Text _textoAudio = null!;

        [Header("En Vivo — Franja Inferior y Herramientas")]
        [SerializeField] private Button _botonMano = null!;
        [SerializeField] private Button _botonTester = null!;
        [SerializeField] private Button _botonReemplazar = null!;
        [SerializeField] private Button _botonPista = null!;
        [SerializeField] private Button _botonReiniciar = null!;
        [SerializeField] private Image _bordeFeedback = null!;
        [SerializeField] private Text _textoFeedback = null!;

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
        [SerializeField] private Button _botonReemplazarFusible = null!;

        [Header("Tooltip Dinámico")]
        [SerializeField] private RectTransform _panelTooltip = null!;
        [SerializeField] private Image _bordeTooltip = null!;
        [SerializeField] private Text _textoTooltipTitulo = null!;
        [SerializeField] private Text _textoTooltipAccion = null!;

        [Header("Modal Dictamen (5 opciones)")]
        [SerializeField] private Button[] _botonesDictamen = new Button[5];
        [SerializeField] private Button _botonCancelarDictamen = null!;

        [Header("Debriefing (Cierre)")]
        [SerializeField] private Image _bannerVeredicto = null!;
        [SerializeField] private Text _textoVeredicto = null!;
        [SerializeField] private Text _textoResumenFinal = null!;
        [SerializeField] private Text[] _textosDimensiones = new Text[4];
        [SerializeField] private Text _textoHallazgos = null!;
        [SerializeField] private Text _textoRutaTelemetria = null!;
        [SerializeField] private Button _botonAbrirCarpeta = null!;
        [SerializeField] private Button _botonNuevaSesion = null!;

        private Canvas? _canvas;
        private ElementoInteractuable220V? _hoverActual;
        private int _ultimoSegundo = -1;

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
            _botonAbrirDictamen.onClick.AddListener(AbrirModalDictamen);
            _botonAudio.onClick.AddListener(AlternarAudio);
            _botonMano.onClick.AddListener(SeleccionarMano);
            _botonTester.onClick.AddListener(SeleccionarTester);
            _botonReemplazar.onClick.AddListener(SeleccionarReemplazar);
            _botonPista.onClick.AddListener(SolicitarPista);
            _botonReiniciar.onClick.AddListener(ReiniciarSesion);

            _botonEscalaOff.onClick.AddListener(EscalaOff);
            _botonEscalaVoltaje.onClick.AddListener(EscalaVoltaje);
            _botonEscalaContinuidad.onClick.AddListener(EscalaContinuidad);
            _botonReemplazarFusible.onClick.AddListener(ReemplazarFusible);

            _botonCancelarDictamen.onClick.AddListener(CerrarModalDictamen);
            for (int i = 0; i < _botonesDictamen.Length; i++)
            {
                int indice = i;
                if (_botonesDictamen[i] != null)
                {
                    _botonesDictamen[i].onClick.AddListener(delegate { ElegirDictamen((DictamenTecnico220V)indice); });
                }
            }

            _botonAbrirCarpeta.onClick.AddListener(AbrirCarpeta);
            _botonNuevaSesion.onClick.AddListener(VolverABriefing);

            _controlador.OnSesionIniciada += MostrarEnVivo;
            _controlador.OnEstadoTableroActualizado += RefrescarHudEnVivo;
            _controlador.OnHerramientaCambiada += ManejarHerramientaCambiada;
            _controlador.OnMensajeFeedback += MostrarFeedback;
            _controlador.OnSesionFinalizada += MostrarCierre;

            if (_interactor != null) _interactor.OnElementoHoverCambiado += ManejarHoverCambiado;
            if (_audioFeedback != null) _audioFeedback.OnAudioEstadoCambiado += ActualizarTextoAudio;

            ActualizarTextoAudio(_audioFeedback == null || _audioFeedback.AudioActivo);
            OcultarTooltip();
        }

        private void OnDisable()
        {
            _botonIniciar.onClick.RemoveListener(IniciarDesdeBriefing);
            _botonAbrirDictamen.onClick.RemoveListener(AbrirModalDictamen);
            _botonAudio.onClick.RemoveListener(AlternarAudio);
            _botonMano.onClick.RemoveListener(SeleccionarMano);
            _botonTester.onClick.RemoveListener(SeleccionarTester);
            _botonReemplazar.onClick.RemoveListener(SeleccionarReemplazar);
            _botonPista.onClick.RemoveListener(SolicitarPista);
            _botonReiniciar.onClick.RemoveListener(ReiniciarSesion);

            _botonEscalaOff.onClick.RemoveListener(EscalaOff);
            _botonEscalaVoltaje.onClick.RemoveListener(EscalaVoltaje);
            _botonEscalaContinuidad.onClick.RemoveListener(EscalaContinuidad);
            _botonReemplazarFusible.onClick.RemoveListener(ReemplazarFusible);

            _botonCancelarDictamen.onClick.RemoveListener(CerrarModalDictamen);
            for (int i = 0; i < _botonesDictamen.Length; i++)
            {
                if (_botonesDictamen[i] != null) _botonesDictamen[i].onClick.RemoveAllListeners();
            }

            _botonAbrirCarpeta.onClick.RemoveListener(AbrirCarpeta);
            _botonNuevaSesion.onClick.RemoveListener(VolverABriefing);

            _controlador.OnSesionIniciada -= MostrarEnVivo;
            _controlador.OnEstadoTableroActualizado -= RefrescarHudEnVivo;
            _controlador.OnHerramientaCambiada -= ManejarHerramientaCambiada;
            _controlador.OnMensajeFeedback -= MostrarFeedback;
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
            }

            if (_hoverActual != null && _panelTooltip != null && _panelTooltip.gameObject.activeSelf)
            {
                if (!_controlador.SesionActiva || (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()))
                {
                    OcultarTooltip();
                }
                else if (Mouse.current != null)
                {
                    PosicionarTooltip(Mouse.current.position.ReadValue());
                }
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
                versionSimulador: "2.1.0");

            _errorInicio.text = string.Empty;
            _controlador.IniciarNuevaSesion(escenario, modo, meta);
        }

        private void MostrarPantalla(GameObject activa)
        {
            _pantallaInicio.SetActive(activa == _pantallaInicio);
            _pantallaEnVivo.SetActive(activa == _pantallaEnVivo);
            _pantallaCierre.SetActive(activa == _pantallaCierre);
            _modalDictamen.SetActive(false);
            OcultarTooltip();
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
        }

        private void MostrarEnVivo()
        {
            MostrarPantalla(_pantallaEnVivo);
            _ultimoSegundo = -1;
            _textoCronometro.text = "TIEMPO  00:00";
            _textoOrdenTrabajo.text = CatalogoTextosMonofasico220V.ObtenerOrdenDeTrabajo(_controlador.EscenarioActual);
            MostrarFeedback("Orden activa. Operá llaves con [1] Mano, medí con [2] Tester o intervení con [3] Reemplazar.", EstiloHud.Acento);
            RefrescarHudEnVivo();
        }

        private void RefrescarHudEnVivo()
        {
            ModoHerramienta220V h = _controlador.HerramientaActual;
            ColorearBotonHerramienta(_botonMano, h == ModoHerramienta220V.ManoOperar);
            ColorearBotonHerramienta(_botonTester, h == ModoHerramienta220V.TesterMultimetro);
            ColorearBotonHerramienta(_botonReemplazar, h == ModoHerramienta220V.ReemplazarModulo);

            if (_botonPista != null)
            {
                _botonPista.gameObject.SetActive(_controlador.ModoActual == ModoSimulacion.Guiado);
            }

            // Mostrar el Multímetro Digital lateral cuando está activo [2] TESTER (nunca tapa el centro)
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

        private void RefrescarPanelMultimetro()
        {
            EstadoMultimetro m = _controlador.Multimetro;

            ColorearBotonEscala(_botonEscalaOff, m.ModoActual == ModoMultimetro.Off);
            ColorearBotonEscala(_botonEscalaVoltaje, m.ModoActual == ModoMultimetro.VoltajeAC);
            ColorearBotonEscala(_botonEscalaContinuidad, m.ModoActual == ModoMultimetro.Continuidad);

            if (_botonReemplazarFusible != null)
            {
                _botonReemplazarFusible.gameObject.SetActive(m.FusibleQuemado);
            }

            _textoPuntaNegra.text = "NEGRA (Der.): " + (m.PuntaNegraFijada.HasValue
                ? FormatearNombreCortoBorne(m.PuntaNegraFijada.Value)
                : "Sin fijar");
            _textoPuntaRoja.text = "ROJA (Izq.): " + (m.PuntaRojaActual.HasValue
                ? FormatearNombreCortoBorne(m.PuntaRojaActual.Value)
                : "Sin apoyar");

            if (m.FusibleQuemado)
            {
                _fondoLcd.color = FondoLcdPeligro;
                _textoLcd.color = EstiloHud.Peligro;
                _textoLcd.text = "FUSE ERR";
                _textoSubLcd.text = "FUSIBLE QUEMADO · Reemplazá fusible";
                return;
            }

            _fondoLcd.color = FondoLcdNormal;
            _textoLcd.color = ColorTextoLcd;

            if (m.ModoActual == ModoMultimetro.Off)
            {
                _textoLcd.text = "OFF";
                _textoSubLcd.text = "Seleccioná V~ 600V o Ω CONT.";
            }
            else if (m.UltimaMedicion != null && m.PuntaNegraFijada.HasValue && m.PuntaRojaActual.HasValue)
            {
                _textoLcd.text = m.UltimaMedicion.TextoDisplay;
                _textoSubLcd.text = m.ModoActual == ModoMultimetro.VoltajeAC ? "AC VOLTS · 600 V~ MAX" : "CONTINUIDAD · Ω / BEEP";
            }
            else
            {
                _textoLcd.text = m.ModoActual == ModoMultimetro.VoltajeAC ? "--- V~" : "OL";
                _textoSubLcd.text = !m.PuntaNegraFijada.HasValue
                    ? "Clic der. en borne = Punta Negra"
                    : "Clic izq. en borne = Medir con Roja";
            }
        }

        private void ManejarHerramientaCambiada(ModoHerramienta220V _)
        {
            RefrescarHudEnVivo();
        }

        private void MostrarFeedback(string texto, Color color)
        {
            _textoFeedback.text = texto;
            _textoFeedback.color = color;
            if (_bordeFeedback != null) _bordeFeedback.color = color;
        }

        private void AbrirModalDictamen()
        {
            if (!_controlador.SesionActiva) return;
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
                + "   |   ESCENARIO: " + CatalogoTextosMonofasico220V.ObtenerNombreEscenario(res.Escenario);

            DimensionesDesempeno220V d = res.Dimensiones220V;
            AsignarDimension(0, "SEGURIDAD CRÍTICA", d.SeguridadCritica);
            AsignarDimension(1, "CRITERIO DIAGNÓSTICO", d.CriterioDiagnostico);
            AsignarDimension(2, "DOMINIO INSTRUMENTAL", d.DominioInstrumental);
            AsignarDimension(3, "EFICIENCIA OPERATIVA", d.EficienciaOperativa);

            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < res.HallazgosTecnicos.Count; i++)
            {
                sb.Append("• ").AppendLine(res.HallazgosTecnicos[i]);
            }
            _textoHallazgos.text = sb.ToString();
            _textoHallazgos.rectTransform.sizeDelta = new Vector2(_textoHallazgos.rectTransform.sizeDelta.x, Mathf.Max(180f, _textoHallazgos.preferredHeight + 16f));

            _textoRutaTelemetria.text = string.IsNullOrEmpty(rutaJson)
                ? "Telemetría JSON v1.0 (simuladorId: tablero-monofasico-220v) generada en memoria."
                : "Telemetría JSON v1.0 exportada en:\n" + rutaJson;

            _botonAbrirCarpeta.gameObject.SetActive(_controlador.PuedeAbrirCarpetaTelemetria);
        }

        private void AsignarDimension(int idx, string titulo, double valor)
        {
            if (idx >= _textosDimensiones.Length || _textosDimensiones[idx] == null) return;
            _textosDimensiones[idx].text = titulo + "\n" + valor.ToString("0.0") + " / 100";
            _textosDimensiones[idx].color = valor >= 75.0 ? EstiloHud.Exito : (valor >= 50.0 ? EstiloHud.Alerta : EstiloHud.Peligro);
        }

        private void ManejarHoverCambiado(ElementoInteractuable220V? elemento, Vector2 posCursor)
        {
            _hoverActual = elemento;
            if (elemento == null || !_controlador.SesionActiva || _modalDictamen.activeSelf)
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
            _textoTooltipAccion.text = elemento.ObtenerAccionTooltip(_controlador.HerramientaActual);
            _bordeTooltip.color = _controlador.HerramientaActual == ModoHerramienta220V.ReemplazarModulo
                ? EstiloHud.Alerta
                : EstiloHud.Acento;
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
        private void EscalaOff() { _controlador.SeleccionarModoMultimetro(ModoMultimetro.Off); }
        private void EscalaVoltaje() { _controlador.SeleccionarModoMultimetro(ModoMultimetro.VoltajeAC); }
        private void EscalaContinuidad() { _controlador.SeleccionarModoMultimetro(ModoMultimetro.Continuidad); }
        private void ReemplazarFusible() { _controlador.ReemplazarFusibleTester(); }
        private void AlternarAudio() { _audioFeedback?.AlternarAudio(); }
        private void AbrirCarpeta() { _controlador.AbrirCarpetaTelemetria(); }
        private void VolverABriefing() { MostrarPantalla(_pantallaInicio); }

        private void ActualizarTextoAudio(bool activo)
        {
            if (_textoAudio != null) _textoAudio.text = activo ? "Audio: ON [M]" : "Audio: OFF [M]";
        }

        private static void ColorearBotonHerramienta(Button boton, bool activo)
        {
            if (boton == null || boton.image == null) return;
            boton.image.color = activo ? ColorToolActiva : EstiloHud.Control;
            Text? txt = boton.GetComponentInChildren<Text>(true);
            if (txt != null) txt.color = activo ? Color.white : EstiloHud.Secundario;
        }

        private static void ColorearBotonEscala(Button boton, bool activo)
        {
            if (boton == null || boton.image == null) return;
            boton.image.color = activo ? EstiloHud.Alerta : EstiloHud.Control;
            Text? txt = boton.GetComponentInChildren<Text>(true);
            if (txt != null) txt.color = activo ? EstiloHud.Fondo : EstiloHud.Texto;
        }

        private static string FormatearNombreCortoBorne(BorneMonofasicoId borne)
        {
            return borne.ToString().Replace("_", " · ");
        }

        private static string FormatearTiempo(int totalSegundos)
        {
            int mins = totalSegundos / 60;
            int segs = totalSegundos % 60;
            return mins.ToString("00") + ":" + segs.ToString("00");
        }
    }
}
