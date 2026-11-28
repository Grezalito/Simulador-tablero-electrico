#nullable enable
using TableroSimulador.Domain.Enums;
using TableroSimulador.Domain.Models;
using UnityEngine;

namespace TableroSimulador.Presentation
{
    /// <summary>
    /// Escucha los eventos de <see cref="SimuladorTableroController"/> y refleja el estado físico y visual
    /// del tablero eléctrico en la escena 3D utilizando <see cref="MaterialPropertyBlock"/> (compatible con URP y Quest).
    /// </summary>
    public sealed class FeedbackVisualTablero : MonoBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int LegacyColorId = Shader.PropertyToID("_Color");
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        [Header("Controlador de Simulación")]
        [SerializeField]
        [Tooltip("Controlador principal del que se reciben los eventos de estado.")]
        private SimuladorTableroController? _controlador;

        [Header("Regla 1 - Seccionador Principal")]
        [SerializeField]
        [Tooltip("Transform pivote de la palanca del seccionador principal.")]
        private Transform? _pivotePalancaSeccionador;

        [SerializeField]
        [Tooltip("Ángulos locales de Euler cuando el seccionador está cerrado (energizado).")]
        private Vector3 _rotacionSeccionadorCerrado = new Vector3(-35f, 0f, 0f);

        [SerializeField]
        [Tooltip("Ángulos locales de Euler cuando el seccionador está abierto (desenergizado).")]
        private Vector3 _rotacionSeccionadorAbierto = new Vector3(35f, 0f, 0f);

        [Header("Reglas 2, 4 y 5 - Elementos de Seguridad Activables")]
        [SerializeField]
        [Tooltip("Objeto 3D del candado y tarjeta de bloqueo (visible al completar Regla 2).")]
        private GameObject? _visualCandadoYTarjeta;

        [SerializeField]
        [Tooltip("Objeto 3D de las pinzas de puesta a tierra y cortocircuito (visible al completar Regla 4).")]
        private GameObject? _visualPinzasPuestaATierra;

        [SerializeField]
        [Tooltip("Objeto 3D del vallado y cartel de delimitación de zona (visible al completar Regla 5).")]
        private GameObject? _visualValladoSeguridad;

        [Header("Regla 3 - Indicadores de Fases (L1, L2, L3)")]
        [SerializeField]
        [Tooltip("Renderer indicador visual de la fase L1.")]
        private Renderer? _indicadorFaseL1;

        [SerializeField]
        [Tooltip("Renderer indicador visual de la fase L2.")]
        private Renderer? _indicadorFaseL2;

        [SerializeField]
        [Tooltip("Renderer indicador visual de la fase L3.")]
        private Renderer? _indicadorFaseL3;

        [Header("Barras Colectoras")]
        [SerializeField]
        [Tooltip("Renderers de las barras colectoras trifásicas que cambian a color de alerta en caso de accidente.")]
        private Renderer[] _renderersBarrasColectoras = new Renderer[0];

        [Header("Paleta de Colores de Estado (URP)")]
        [SerializeField]
        private Color _colorFasePendiente = new Color(0.92f, 0.72f, 0.12f, 1f);

        [SerializeField]
        private Color _colorFaseVerificadaSinTension = new Color(0.12f, 0.82f, 0.25f, 1f);

        [SerializeField]
        private Color _colorFaseConTensionDetectada = new Color(0.95f, 0.22f, 0.1f, 1f);

        [SerializeField]
        private Color _colorBarrasNormal = new Color(0.80f, 0.44f, 0.20f, 1f);

        [SerializeField]
        private Color _colorBarrasAccidente = new Color(0.95f, 0.08f, 0.08f, 1f);

        [SerializeField]
        private Color _emisionBarrasAccidente = new Color(1.2f, 0.12f, 0.05f, 1f);

        private MaterialPropertyBlock? _propertyBlock;

        private void Awake()
        {
            _propertyBlock = new MaterialPropertyBlock();
        }

        private void OnEnable()
        {
            if (_controlador != null)
            {
                _controlador.OnPasoCompletado += ManejarPasoCompletado;
                _controlador.OnFaseVerificada += ManejarFaseVerificada;
                _controlador.OnTensionDetectadaEnFase += ManejarTensionDetectadaEnFase;
                _controlador.OnAccidenteOcurrido += ManejarAccidenteOcurrido;
                _controlador.OnSimulacionReiniciada += SincronizarEstadoVisualInicial;
            }
            SincronizarEstadoVisualActual();
        }

        private void OnDisable()
        {
            if (_controlador != null)
            {
                _controlador.OnPasoCompletado -= ManejarPasoCompletado;
                _controlador.OnFaseVerificada -= ManejarFaseVerificada;
                _controlador.OnTensionDetectadaEnFase -= ManejarTensionDetectadaEnFase;
                _controlador.OnAccidenteOcurrido -= ManejarAccidenteOcurrido;
                _controlador.OnSimulacionReiniciada -= SincronizarEstadoVisualInicial;
            }
        }

        private void Start()
        {
            SincronizarEstadoVisualActual();
        }

        private void SincronizarEstadoVisualActual()
        {
            SincronizarEstadoVisualInicial();
            if (_controlador == null) return;
            if (_controlador.SeccionadorAbierto) ManejarPasoCompletado(ReglaDeOro.CortarFuentesTension);
            if (_controlador.BloqueoColocado) ManejarPasoCompletado(ReglaDeOro.BloquearYSeñalizar);
            if (_controlador.PuestaATierraColocada) ManejarPasoCompletado(ReglaDeOro.PonerATierraYEnCortocircuito);
            if (_controlador.ZonaDelimitada) ManejarPasoCompletado(ReglaDeOro.DelimitarYSeñalizarZona);
            foreach (FaseElectrica fase in _controlador.FasesVerificadas)
                AplicarColorRenderer(ObtenerIndicadorFase(fase), _colorFaseVerificadaSinTension, new Color(0.05f, 0.25f, 0.08f, 1f));
            FaseElectrica? retorno = _controlador.EscenarioActual.FaseConRetorno;
            if (_controlador.CondicionInseguraDetectada && retorno.HasValue)
                AplicarColorRenderer(ObtenerIndicadorFase(retorno.Value), _colorFaseConTensionDetectada, new Color(0.6f, 0.1f, 0.02f, 1f));
            if (_controlador.EstadoActual == EstadoSimulacion.FallidaPorAccidente)
                AplicarColorBarras(_colorBarrasAccidente, _emisionBarrasAccidente);
        }

        /// <summary>
        /// Restablece todos los elementos visuales del tablero a su estado inicial energizado.
        /// </summary>
        public void SincronizarEstadoVisualInicial()
        {
            if (_pivotePalancaSeccionador != null)
            {
                _pivotePalancaSeccionador.localEulerAngles = _rotacionSeccionadorCerrado;
            }

            if (_visualCandadoYTarjeta != null)
            {
                _visualCandadoYTarjeta.SetActive(false);
            }

            if (_visualPinzasPuestaATierra != null)
            {
                _visualPinzasPuestaATierra.SetActive(false);
            }

            if (_visualValladoSeguridad != null)
            {
                _visualValladoSeguridad.SetActive(false);
            }

            AplicarColorRenderer(_indicadorFaseL1, _colorFasePendiente, Color.black);
            AplicarColorRenderer(_indicadorFaseL2, _colorFasePendiente, Color.black);
            AplicarColorRenderer(_indicadorFaseL3, _colorFasePendiente, Color.black);
            AplicarColorBarras(_colorBarrasNormal, Color.black);
        }

        private void ManejarPasoCompletado(ReglaDeOro regla)
        {
            switch (regla)
            {
                case ReglaDeOro.CortarFuentesTension:
                    if (_pivotePalancaSeccionador != null)
                    {
                        _pivotePalancaSeccionador.localEulerAngles = _rotacionSeccionadorAbierto;
                    }

                    // Si alguna fase quedó en alerta roja por medición previa con tensión, vuelve a pendiente.
                    AplicarColorRenderer(_indicadorFaseL1, _colorFasePendiente, Color.black);
                    AplicarColorRenderer(_indicadorFaseL2, _colorFasePendiente, Color.black);
                    AplicarColorRenderer(_indicadorFaseL3, _colorFasePendiente, Color.black);
                    break;

                case ReglaDeOro.BloquearYSeñalizar:
                    if (_visualCandadoYTarjeta != null)
                    {
                        _visualCandadoYTarjeta.SetActive(true);
                    }
                    break;

                case ReglaDeOro.PonerATierraYEnCortocircuito:
                    if (_visualPinzasPuestaATierra != null)
                    {
                        _visualPinzasPuestaATierra.SetActive(true);
                    }
                    break;

                case ReglaDeOro.DelimitarYSeñalizarZona:
                    if (_visualValladoSeguridad != null)
                    {
                        _visualValladoSeguridad.SetActive(true);
                    }
                    break;
            }
        }

        private void ManejarFaseVerificada(ResultadoVerificacionFase resultado)
        {
            if (!resultado.VerificacionValida)
            {
                return;
            }

            Renderer? indicador = ObtenerIndicadorFase(resultado.Fase);
            AplicarColorRenderer(indicador, _colorFaseVerificadaSinTension, new Color(0.05f, 0.25f, 0.08f, 1f));
        }

        private void ManejarTensionDetectadaEnFase(ResultadoVerificacionFase resultado)
        {
            Renderer? indicador = ObtenerIndicadorFase(resultado.Fase);
            AplicarColorRenderer(indicador, _colorFaseConTensionDetectada, new Color(0.6f, 0.1f, 0.02f, 1f));
        }

        private void ManejarAccidenteOcurrido(RegistroAccidente accidente)
        {
            AplicarColorBarras(_colorBarrasAccidente, _emisionBarrasAccidente);
        }

        private Renderer? ObtenerIndicadorFase(FaseElectrica fase)
        {
            switch (fase)
            {
                case FaseElectrica.L1:
                    return _indicadorFaseL1;
                case FaseElectrica.L2:
                    return _indicadorFaseL2;
                case FaseElectrica.L3:
                    return _indicadorFaseL3;
                default:
                    return null;
            }
        }

        private void AplicarColorBarras(Color colorBase, Color colorEmision)
        {
            if (_renderersBarrasColectoras == null)
            {
                return;
            }

            for (int i = 0; i < _renderersBarrasColectoras.Length; i++)
            {
                AplicarColorRenderer(_renderersBarrasColectoras[i], colorBase, colorEmision);
            }
        }

        private void AplicarColorRenderer(Renderer? renderer, Color colorBase, Color colorEmision)
        {
            if (renderer == null)
            {
                return;
            }

            if (_propertyBlock == null)
            {
                _propertyBlock = new MaterialPropertyBlock();
            }

            ElementoTableroInteractuable? elemento = renderer.GetComponentInParent<ElementoTableroInteractuable>();
            if (elemento != null && elemento.AplicarColorEstado(renderer, colorBase, colorEmision)) return;

            renderer.GetPropertyBlock(_propertyBlock);

            Material? materialCompartido = renderer.sharedMaterial;
            int colorPropertyId = materialCompartido != null && materialCompartido.HasProperty(BaseColorId)
                ? BaseColorId
                : LegacyColorId;

            _propertyBlock.SetColor(colorPropertyId, colorBase);
            _propertyBlock.SetColor(EmissionColorId, colorEmision);

            renderer.SetPropertyBlock(_propertyBlock);
        }
    }
}
