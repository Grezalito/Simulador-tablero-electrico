#nullable enable
using System;
using System.IO;
using System.Text;
using TableroSimulador.Domain.Config;
using TableroSimulador.Domain.Enums;
using TableroSimulador.Domain.Models;
using TableroSimulador.Domain.Services;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TableroSimulador.Presentation
{
    public static class EstiloHud
    {
        public static readonly Color Fondo = new Color(0.035f, 0.055f, 0.08f, 0.93f);
        public static readonly Color Panel = new Color(0.065f, 0.09f, 0.13f, 0.97f);
        public static readonly Color Control = new Color(0.15f, 0.20f, 0.27f, 1f);
        public static readonly Color Texto = new Color(0.94f, 0.97f, 1f, 1f);
        public static readonly Color Secundario = new Color(0.70f, 0.78f, 0.86f, 1f);
        public static readonly Color Acento = new Color(0.25f, 0.82f, 0.94f, 1f);
        public static readonly Color Exito = new Color(0.36f, 0.91f, 0.62f, 1f);
        public static readonly Color Alerta = new Color(1f, 0.74f, 0.25f, 1f);
        public static readonly Color Peligro = new Color(1f, 0.38f, 0.38f, 1f);
    }

    public sealed class SimuladorHudController : MonoBehaviour
    {
        [SerializeField] private SimuladorTableroController _controlador = null!;
        [Header("Pantallas")]
        [SerializeField] private GameObject _pantallaInicio = null!;
        [SerializeField] private GameObject _pantallaEnVivo = null!;
        [SerializeField] private GameObject _pantallaCierre = null!;
        [Header("Briefing")]
        [SerializeField] private InputField _nombre = null!;
        [SerializeField] private InputField _legajo = null!;
        [SerializeField] private InputField _institucion = null!;
        [SerializeField] private InputField _cohorte = null!;
        [SerializeField] private Dropdown _modo = null!;
        [SerializeField] private Dropdown _escenario = null!;
        [SerializeField] private Text _errorInicio = null!;
        [SerializeField] private Button _iniciar = null!;
        [Header("En vivo")]
        [SerializeField] private Text _contexto = null!;
        [SerializeField] private Text _puntaje = null!;
        [SerializeField] private Text _cronometro = null!;
        [SerializeField] private Text[] _checklist = new Text[0];
        [SerializeField] private Text _fases = null!;
        [SerializeField] private Text _feedback = null!;
        [SerializeField] private Image _bordeFeedback = null!;
        [SerializeField] private GameObject _tarjetaAyuda = null!;
        [SerializeField] private Text _tituloAyuda = null!;
        [SerializeField] private Text _instruccionAyuda = null!;
        [SerializeField] private Text _fundamentoAyuda = null!;
        [SerializeField] private Button _ayuda = null!;
        [SerializeField] private Button _reportar = null!;
        [SerializeField] private Button _reiniciar = null!;
        [SerializeField] private Text _textoReportar = null!;
        [SerializeField] private AudioFeedbackTablero? _audioFeedback;
        [SerializeField] private Button? _botonAudio;
        [SerializeField] private Text? _textoAudio;
        [SerializeField] private Image? _flashAccidente;
        [Header("Brújula de Objetivo y Display Instrumento")]
        [SerializeField] private GameObject? _panelObjetivo;
        [SerializeField] private Image? _fondoObjetivo;
        [SerializeField] private Image? _bordeObjetivo;
        [SerializeField] private Text? _textoObjetivo;
        [SerializeField] private GameObject? _panelDisplayDetector;
        [SerializeField] private Image? _fondoDisplayDetector;
        [SerializeField] private Image? _bordeDisplayDetector;
        [SerializeField] private Text? _tituloDisplayDetector;
        [SerializeField] private Text? _lecturaDisplayDetector;
        [SerializeField] private float _duracionDisplayDetector = 2.8f;
        [Header("Debriefing")]
        [SerializeField] private Image _bannerVeredicto = null!;
        [SerializeField] private Text _veredicto = null!;
        [SerializeField] private Text _resumenFinal = null!;
        [SerializeField] private Text[] _dimensiones = new Text[0];
        [SerializeField] private Text _infracciones = null!;
        [SerializeField] private Text _rutaTelemetria = null!;
        [SerializeField] private Button _abrirCarpeta = null!;
        [SerializeField] private Button _nuevaSesion = null!;
        private int _ultimoSegundo = -1;
        private ReglaDeOro? _reglaAyudaVisible;
        private float _tiempoRestanteDisplay;
        private bool _displayEnPeligro;

        private void OnEnable()
        {
            _iniciar.onClick.AddListener(IniciarSesion);
            _ayuda.onClick.AddListener(PedirAyuda);
            _reportar.onClick.AddListener(Reportar);
            _reiniciar.onClick.AddListener(Reiniciar);
            _abrirCarpeta.onClick.AddListener(AbrirCarpeta);
            _nuevaSesion.onClick.AddListener(NuevaSesion);
            if (_botonAudio != null) _botonAudio.onClick.AddListener(AlternarAudio);
            if (_audioFeedback != null) _audioFeedback.OnAudioEstadoCambiado += ActualizarBotonAudio;
            _controlador.OnSimulacionReiniciada += MostrarEnVivo;
            _controlador.OnEstadoActualizado += ActualizarEstado;
            _controlador.OnPasoCompletado += MostrarPaso;
            _controlador.OnErrorSecuencia += MostrarInfraccion;
            _controlador.OnFaseVerificada += MostrarFase;
            _controlador.OnTensionDetectadaEnFase += MostrarTension;
            _controlador.OnAyudaMostrada += MostrarAyuda;
            _controlador.OnAyudaBloqueada += MostrarAyudaBloqueada;
            _controlador.OnReporteTelemetriaGenerado += MostrarCierre;
            ActualizarBotonAudio(_audioFeedback == null || _audioFeedback.AudioActivo);
            if (_controlador.UltimoReporte != null) MostrarCierre(_controlador.UltimoReporte, _controlador.UltimaRutaJson);
            else if (_controlador.SesionActiva) MostrarEnVivo();
            else MostrarPantalla(_pantallaInicio);
        }

        private void OnDisable()
        {
            _iniciar.onClick.RemoveListener(IniciarSesion);
            _ayuda.onClick.RemoveListener(PedirAyuda);
            _reportar.onClick.RemoveListener(Reportar);
            _reiniciar.onClick.RemoveListener(Reiniciar);
            _abrirCarpeta.onClick.RemoveListener(AbrirCarpeta);
            _nuevaSesion.onClick.RemoveListener(NuevaSesion);
            if (_botonAudio != null) _botonAudio.onClick.RemoveListener(AlternarAudio);
            if (_audioFeedback != null) _audioFeedback.OnAudioEstadoCambiado -= ActualizarBotonAudio;
            _controlador.OnSimulacionReiniciada -= MostrarEnVivo;
            _controlador.OnEstadoActualizado -= ActualizarEstado;
            _controlador.OnPasoCompletado -= MostrarPaso;
            _controlador.OnErrorSecuencia -= MostrarInfraccion;
            _controlador.OnFaseVerificada -= MostrarFase;
            _controlador.OnTensionDetectadaEnFase -= MostrarTension;
            _controlador.OnAyudaMostrada -= MostrarAyuda;
            _controlador.OnAyudaBloqueada -= MostrarAyudaBloqueada;
            _controlador.OnReporteTelemetriaGenerado -= MostrarCierre;
        }

        private void Update()
        {
            if (_panelDisplayDetector != null && _panelDisplayDetector.activeSelf)
            {
                _tiempoRestanteDisplay -= Time.unscaledDeltaTime;
                if (_tiempoRestanteDisplay <= 0f)
                {
                    OcultarDisplayDetector();
                }
                else if (_displayEnPeligro && _lecturaDisplayDetector != null && _bordeDisplayDetector != null)
                {
                    bool pulso = Mathf.Sin(Time.unscaledTime * Mathf.PI * 4f) >= 0f;
                    Color colorPulso = pulso ? EstiloHud.Peligro : new Color(1f, 0.72f, 0.65f, 1f);
                    _lecturaDisplayDetector.color = colorPulso;
                    _bordeDisplayDetector.color = colorPulso;
                }
            }

            if (!_controlador.SesionActiva) return;
            int segundos = (int)_controlador.SegundosTranscurridos;
            if (segundos == _ultimoSegundo) return;
            _ultimoSegundo = segundos;
            _cronometro.text = "TIEMPO  " + FormatoTiempo(segundos);
        }

        public void IniciarSesion()
        {
            if (string.IsNullOrWhiteSpace(_nombre.text) || string.IsNullOrWhiteSpace(_legajo.text)
                || string.IsNullOrWhiteSpace(_institucion.text) || string.IsNullOrWhiteSpace(_cohorte.text))
            {
                _errorInicio.text = "Completá los cuatro campos para iniciar la sesión.";
                return;
            }
            ConfiguracionEscenario escenario = _escenario.value == 0 ? ConfiguracionEscenario.Estandar()
                : ConfiguracionEscenario.FallaRetornoEnFase(FaseElectrica.L2);
            MetadatosSesion metadatos = new MetadatosSesion(
                nombreOperario: _nombre.text, identificadorOperario: _legajo.text,
                institucionOEmpresa: _institucion.text, cohorteOCurso: _cohorte.text,
                modo: _modo.value == 0 ? ModoSimulacion.Guiado : ModoSimulacion.Evaluacion,
                escenario: escenario.NombreEscenario,
                plataforma: Application.platform == RuntimePlatform.Android ? "Quest/OpenXR" : "Desktop");
            _errorInicio.text = string.Empty;
            _controlador.IniciarNuevaSesion(metadatos, escenario);
        }

        private void PedirAyuda() { _controlador.SolicitarAyuda(); }
        private void Reportar() { _controlador.EjecutarReporteCondicionInsegura(); }
        private void Reiniciar() { if (_controlador.SesionActiva) _controlador.ReiniciarSimulacion(); }
        private void AlternarAudio() { _audioFeedback?.AlternarAudio(); }
        private void AbrirCarpeta() { _controlador.AbrirCarpetaTelemetria(); }
        private void NuevaSesion()
        {
            _controlador.PrepararNuevaSesion();
            _tarjetaAyuda.SetActive(false);
            OcultarDisplayDetector();
            if (_flashAccidente != null) _flashAccidente.gameObject.SetActive(false);
            MostrarPantalla(_pantallaInicio);
        }

        private void ActualizarBotonAudio(bool activo)
        {
            if (_textoAudio != null)
            {
                _textoAudio.text = activo ? "Audio: ON [M]" : "Audio: OFF [M]";
                _textoAudio.color = activo ? EstiloHud.Texto : EstiloHud.Secundario;
            }
            if (_botonAudio != null && _botonAudio.image != null)
            {
                _botonAudio.image.color = activo ? EstiloHud.Control : new Color(0.11f, 0.14f, 0.19f, 1f);
            }
        }

        private void MostrarPantalla(GameObject pantalla)
        {
            _pantallaInicio.SetActive(pantalla == _pantallaInicio);
            _pantallaEnVivo.SetActive(pantalla == _pantallaEnVivo);
            _pantallaCierre.SetActive(pantalla == _pantallaCierre);
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
        }

        private void MostrarEnVivo()
        {
            MostrarPantalla(_pantallaEnVivo);
            _reglaAyudaVisible = null;
            _tarjetaAyuda.SetActive(false);
            OcultarDisplayDetector();
            if (_flashAccidente != null) _flashAccidente.gameObject.SetActive(false);
            _ultimoSegundo = -1;
            _cronometro.text = "TIEMPO  00:00";
            MostrarFeedback("Sesión iniciada. Ejecutá las 5 Reglas de Oro en orden; clic izquierdo para operar.", EstiloHud.Acento);
            ActualizarEstado();
        }

        private void ActualizarEstado()
        {
            _contexto.text = (_controlador.ModoActual == ModoSimulacion.Guiado ? "GUIADO" : "EVALUACIÓN")
                + "  /  " + _controlador.EscenarioActual.NombreEscenario;
            _puntaje.text = "PUNTAJE  " + _controlador.PuntajeActual + "/" + _controlador.PuntajeInicial;
            ActualizarRegla(0, "1. Corte", _controlador.SeccionadorAbierto);
            ActualizarRegla(1, "2. Bloqueo", _controlador.BloqueoColocado);
            ActualizarRegla(2, "3. Ausencia", _controlador.AusenciaTensionVerificada);
            ActualizarRegla(3, "4. Tierra", _controlador.PuestaATierraColocada);
            ActualizarRegla(4, "5. Delimitación", _controlador.ZonaDelimitada);
            _fases.text = EstadoFase(FaseElectrica.L1) + "  /  " + EstadoFase(FaseElectrica.L2) + "  /  " + EstadoFase(FaseElectrica.L3);
            bool insegura = _controlador.CondicionInseguraDetectada;
            _reportar.image.color = insegura ? EstiloHud.Alerta : EstiloHud.Control;
            _textoReportar.color = insegura ? EstiloHud.Fondo : EstiloHud.Texto;
            _ayuda.interactable = _controlador.SesionActiva;
            _reportar.interactable = _controlador.SesionActiva;
            _reiniciar.interactable = _controlador.SesionActiva;
            if (_reglaAyudaVisible != _controlador.ProximaReglaEsperada || !_controlador.SesionActiva)
                _tarjetaAyuda.SetActive(false);
            ActualizarBrujulaObjetivo();
        }

        private void ActualizarBrujulaObjetivo()
        {
            if (_panelObjetivo == null) return;
            if (!_controlador.SesionActiva)
            {
                _panelObjetivo.SetActive(false);
                return;
            }

            if (!_panelObjetivo.activeSelf) _panelObjetivo.SetActive(true);

            string texto;
            Color colorAcento;
            Color colorFondo;
            Color colorTexto;

            if (_controlador.CondicionInseguraDetectada)
            {
                bool guiado = _controlador.ModoActual == ModoSimulacion.Guiado;
                texto = guiado
                    ? "¡TENSIÓN DETECTADA TRAS CORTE! No avances: presioná \"Reportar Condición Insegura\"."
                    : "ALERTA DE PROTOCOLO · Se detectó tensión viva inesperada. Ejecutá detención segura.";
                colorAcento = EstiloHud.Peligro;
                colorFondo = new Color(0.24f, 0.05f, 0.05f, 0.96f);
                colorTexto = EstiloHud.Alerta;
            }
            else if (_controlador.ModoActual == ModoSimulacion.Evaluacion)
            {
                texto = "MODO EVALUACIÓN · Aplicá las 5 Reglas de Oro sin asistencia";
                colorAcento = EstiloHud.Alerta;
                colorFondo = EstiloHud.Panel;
                colorTexto = EstiloHud.Texto;
            }
            else
            {
                colorAcento = EstiloHud.Acento;
                colorFondo = EstiloHud.Panel;
                colorTexto = EstiloHud.Texto;

                switch (_controlador.ProximaReglaEsperada)
                {
                    case ReglaDeOro.CortarFuentesTension:
                        texto = "PASO 1/5 · CORTE EFECTIVO: Hacé clic en el Seccionador Principal para cortar los 380 V.";
                        break;
                    case ReglaDeOro.BloquearYSeñalizar:
                        texto = "PASO 2/5 · BLOQUEO LOTO: Hacé clic en el portacandado (2 · BLOQUEO LOTO) para bloquear y señalizar.";
                        break;
                    case ReglaDeOro.VerificarAusenciaTension:
                        texto = "PASO 3/5 · AUSENCIA DE TENSIÓN: Medí las fases pendientes (" + ObtenerFasesPendientesTexto() + ") con clic en cada borne.";
                        break;
                    case ReglaDeOro.PonerATierraYEnCortocircuito:
                        texto = "PASO 4/5 · PUESTA A TIERRA: Hacé clic en la barra verde-amarillo (4 · PE) para instalar pinzas.";
                        break;
                    case ReglaDeOro.DelimitarYSeñalizarZona:
                        texto = "PASO 5/5 · DELIMITAR ZONA: Hacé clic en la estación (5 · DELIMITAR ZONA) para desplegar el vallado.";
                        break;
                    default:
                        texto = "MANIOBRA SEGURA COMPLETA · Todas las reglas aplicadas.";
                        colorAcento = EstiloHud.Exito;
                        colorTexto = EstiloHud.Exito;
                        break;
                }
            }

            if (_fondoObjetivo != null) _fondoObjetivo.color = colorFondo;
            if (_bordeObjetivo != null) _bordeObjetivo.color = colorAcento;
            if (_textoObjetivo != null)
            {
                _textoObjetivo.text = texto;
                _textoObjetivo.color = colorTexto;
            }
        }

        private string ObtenerFasesPendientesTexto()
        {
            StringBuilder sb = new StringBuilder();
            AgregarFasePendiente(sb, FaseElectrica.L1);
            AgregarFasePendiente(sb, FaseElectrica.L2);
            AgregarFasePendiente(sb, FaseElectrica.L3);
            return sb.Length > 0 ? sb.ToString() : "L1, L2, L3";
        }

        private void AgregarFasePendiente(StringBuilder sb, FaseElectrica fase)
        {
            if (_controlador.EstaFaseVerificada(fase)) return;
            if (sb.Length > 0) sb.Append(", ");
            sb.Append(fase.ToString());
        }

        private string EstadoFase(FaseElectrica fase)
        {
            return fase + (_controlador.EstaFaseVerificada(fase) ? " OK" : " --");
        }

        private void ActualizarRegla(int indice, string etiqueta, bool completa)
        {
            _checklist[indice].text = (completa ? "[OK] " : "[--] ") + etiqueta;
            _checklist[indice].color = completa ? EstiloHud.Exito : EstiloHud.Secundario;
        }

        private void MostrarPaso(ReglaDeOro regla)
        {
            MostrarFeedback(ProveedorGuiaCincoReglas.ObtenerGuia(regla).Titulo + " — completada.", EstiloHud.Exito);
        }
        private void MostrarInfraccion(RegistroInfraccion infraccion)
        {
            MostrarFeedback("INFRACCIÓN (-" + infraccion.PenalizacionPuntos + ")  " + infraccion.Descripcion, EstiloHud.Alerta);
        }
        private void MostrarFase(ResultadoVerificacionFase resultado)
        {
            MostrarFeedback(resultado.Mensaje, EstiloHud.Exito);
            if (resultado.VerificacionValida)
            {
                MostrarDisplayDetector(resultado.Fase, false);
            }
        }
        private void MostrarTension(ResultadoVerificacionFase resultado)
        {
            MostrarFeedback(resultado.Mensaje, EstiloHud.Peligro);
            MostrarDisplayDetector(resultado.Fase, true);
        }
        private void MostrarAyudaBloqueada(string mensaje) { MostrarFeedback(mensaje, EstiloHud.Alerta); }
        private void MostrarFeedback(string mensaje, Color color)
        {
            _feedback.text = mensaje;
            _feedback.color = color;
            _bordeFeedback.color = color;
        }

        private void MostrarDisplayDetector(FaseElectrica fase, bool conTension)
        {
            if (_panelDisplayDetector == null) return;

            _displayEnPeligro = conTension;
            _tiempoRestanteDisplay = Mathf.Max(0.5f, _duracionDisplayDetector);
            string faseIram = NombreFaseIram(fase);
            Color colorAcento = conTension ? EstiloHud.Peligro : EstiloHud.Exito;

            if (_fondoDisplayDetector != null)
            {
                _fondoDisplayDetector.color = conTension
                    ? new Color(0.24f, 0.04f, 0.05f, 0.96f)
                    : new Color(0.04f, 0.14f, 0.09f, 0.96f);
            }
            if (_bordeDisplayDetector != null) _bordeDisplayDetector.color = colorAcento;
            if (_tituloDisplayDetector != null)
            {
                _tituloDisplayDetector.text = "DETECTOR · " + faseIram;
                _tituloDisplayDetector.color = EstiloHud.Texto;
            }
            if (_lecturaDisplayDetector != null)
            {
                _lecturaDisplayDetector.text = conTension
                    ? "→ 380 V ~ 50 Hz · ¡TENSIÓN PRESENTE!"
                    : "→ 0 V · AUSENCIA CONFIRMADA";
                _lecturaDisplayDetector.color = colorAcento;
            }

            _panelDisplayDetector.SetActive(true);
        }

        private void OcultarDisplayDetector()
        {
            _displayEnPeligro = false;
            _tiempoRestanteDisplay = 0f;
            if (_panelDisplayDetector != null && _panelDisplayDetector.activeSelf)
            {
                _panelDisplayDetector.SetActive(false);
            }
        }

        private static string NombreFaseIram(FaseElectrica fase)
        {
            switch (fase)
            {
                case FaseElectrica.L1: return "FASE L1 (MARRÓN)";
                case FaseElectrica.L2: return "FASE L2 (NEGRO)";
                case FaseElectrica.L3: return "FASE L3 (ROJO)";
                default: return fase.ToString();
            }
        }

        private void MostrarAyuda(GuiaPaso guia)
        {
            if (_controlador.ModoActual != ModoSimulacion.Guiado) return;
            _reglaAyudaVisible = guia.Regla;
            _tituloAyuda.text = guia.Titulo;
            _instruccionAyuda.text = guia.InstruccionOperativa;
            _fundamentoAyuda.text = guia.FundamentoNormativo;
            _tarjetaAyuda.SetActive(true);
        }

        private void MostrarCierre(ReporteTelemetriaSesion reporte, string ruta)
        {
            OcultarDisplayDetector();
            MostrarPantalla(_pantallaCierre);
            ResultadoEvaluacion evaluacion = reporte.Evaluacion;
            bool fatal = evaluacion.EstadoFinal == EstadoSimulacion.FallidaPorAccidente;
            Color color = fatal ? EstiloHud.Peligro : evaluacion.EsAprobado ? EstiloHud.Exito : EstiloHud.Alerta;
            _bannerVeredicto.color = new Color(color.r * 0.22f, color.g * 0.22f, color.b * 0.22f, 1f);
            _veredicto.color = color;
            _veredicto.text = fatal ? "ACCIDENTE FATAL" : !evaluacion.EsAprobado ? "REPROBADO"
                : evaluacion.EstadoFinal == EstadoSimulacion.DetenidaPorCondicionInsegura
                    ? "APROBADO · DETENIDA POR CONDICIÓN INSEGURA" : "APROBADO";
            _resumenFinal.text = "Puntaje final  " + evaluacion.PuntajeFinal + "/" + evaluacion.PuntajeInicial
                + "     |     Duración total  " + FormatoTiempo(reporte.DuracionTotalSegundos);
            _dimensiones[0].text = "SEGURIDAD CRÍTICA\n" + reporte.Dimensiones.SeguridadCritica.ToString("0.#") + "/100";
            _dimensiones[1].text = "DISCIPLINA SECUENCIA\n" + reporte.Dimensiones.DisciplinaSecuencia.ToString("0.#") + "/100";
            _dimensiones[2].text = "AUTONOMÍA\n" + reporte.Dimensiones.Autonomia.ToString("0.#") + "/100";
            _dimensiones[3].text = "EFICIENCIA OPERATIVA\n" + reporte.Dimensiones.EficienciaOperativa.ToString("0.#") + "/100";
            StringBuilder detalle = new StringBuilder();
            if (evaluacion.Accidente != null) detalle.AppendLine(evaluacion.Accidente.Descripcion);
            else detalle.AppendLine(evaluacion.VeredictoFinal);
            if (evaluacion.Infracciones.Count == 0) detalle.AppendLine("Sin infracciones registradas.");
            int visibles = Math.Min(4, evaluacion.Infracciones.Count);
            for (int i = 0; i < visibles; i++)
                detalle.AppendLine("- " + evaluacion.Infracciones[i].Descripcion);
            if (visibles < evaluacion.Infracciones.Count)
                detalle.AppendLine("+ " + (evaluacion.Infracciones.Count - visibles) + " infracciones adicionales. Detalle completo en el JSON.");
            _infracciones.text = detalle.ToString();
            _infracciones.rectTransform.sizeDelta = new Vector2(_infracciones.rectTransform.sizeDelta.x, _infracciones.preferredHeight + 24);
            ScrollRect scroll = _infracciones.GetComponentInParent<ScrollRect>();
            if (scroll != null) scroll.verticalNormalizedPosition = 1;
            _rutaTelemetria.color = string.IsNullOrEmpty(ruta) ? EstiloHud.Peligro : EstiloHud.Exito;
            _rutaTelemetria.text = string.IsNullOrEmpty(ruta)
                ? "TELEMETRÍA NO GUARDADA\n" + _controlador.UltimoErrorExportacion
                : "TELEMETRÍA GUARDADA · " + Path.GetFileName(ruta) + "\n" + ruta;
            _abrirCarpeta.interactable = !string.IsNullOrEmpty(ruta) && _controlador.PuedeAbrirCarpetaTelemetria;
        }

        private static string FormatoTiempo(double segundos)
        {
            int total = (int)Math.Max(0, segundos);
            return (total / 60).ToString("00") + ":" + (total % 60).ToString("00");
        }
    }
}
