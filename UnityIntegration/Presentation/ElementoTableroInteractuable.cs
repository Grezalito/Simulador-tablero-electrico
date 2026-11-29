#nullable enable
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace TableroSimulador.Presentation
{
    [RequireComponent(typeof(Collider))]
    [RequireComponent(typeof(XRSimpleInteractable))]
    public sealed class ElementoTableroInteractuable : MonoBehaviour
    {
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int LegacyColorId = Shader.PropertyToID("_Color");

        private sealed class EstadoRenderer
        {
            public readonly Renderer Renderer;
            public readonly int ColorId;
            public readonly bool SoportaEmision;
            public Color ColorEstado;
            public Color EmisionEstado;

            public EstadoRenderer(Renderer renderer, int colorId, bool soportaEmision, Color colorEstado, Color emisionEstado)
            {
                Renderer = renderer;
                ColorId = colorId;
                SoportaEmision = soportaEmision;
                ColorEstado = colorEstado;
                EmisionEstado = emisionEstado;
            }
        }

        [Header("Identificación y Controlador")]
        [SerializeField] private TipoElementoTablero _tipoElemento = TipoElementoTablero.SeccionadorPrincipal;
        [SerializeField] private SimuladorTableroController? _controlador;
        [Header("Resaltado Visual (Asset-Swap Ready)")]
        [SerializeField] private Transform? _visualRoot;
        [SerializeField] private Renderer? _rendererObjetivo;
        [SerializeField] private Renderer[] _renderersObjetivo = new Renderer[0];
        [SerializeField] private Color _colorEmisionResaltado = new Color(0.55f, 0.42f, 0.08f, 1f);
        [SerializeField] private Color _colorResaltadoFallback = new Color(1f, 0.9f, 0.45f, 1f);
        [SerializeField] private bool _resaltarEnHoverXR = true;
        [Header("Metadatos UX (Tooltip)")]
        [SerializeField] private string _nombreLegible = string.Empty;
        [SerializeField] private string _accionSugerida = string.Empty;

        private readonly List<EstadoRenderer> _estadosRenderers = new List<EstadoRenderer>();
        private XRSimpleInteractable? _xrInteractable;
        private MaterialPropertyBlock? _propertyBlock;
        private bool _hoverDesktop;
        private bool _hoverXR;
        private float _intensidadAyuda;
        private bool _estadoVisualInicializado;

        public TipoElementoTablero TipoElemento => _tipoElemento;
        public string NombreLegible => _nombreLegible;
        public string AccionSugerida => _accionSugerida;
        public Transform? VisualRoot => _visualRoot != null ? _visualRoot : transform.Find("VisualRoot");

        private void Awake()
        {
            _xrInteractable = GetComponent<XRSimpleInteractable>();
            InicializarEstadoVisual();
        }

        private void OnEnable()
        {
            if (_xrInteractable == null) return;
            _xrInteractable.selectEntered.AddListener(ManejarSelectEnteredXR);
            if (_resaltarEnHoverXR)
            {
                _xrInteractable.hoverEntered.AddListener(ManejarHoverEnteredXR);
                _xrInteractable.hoverExited.AddListener(ManejarHoverExitedXR);
            }
        }

        private void OnDisable()
        {
            if (_xrInteractable != null)
            {
                _xrInteractable.selectEntered.RemoveListener(ManejarSelectEnteredXR);
                _xrInteractable.hoverEntered.RemoveListener(ManejarHoverEnteredXR);
                _xrInteractable.hoverExited.RemoveListener(ManejarHoverExitedXR);
            }
            LimpiarResaltados();
        }

        public void Interactuar()
        {
            if (isActiveAndEnabled && _controlador != null && _controlador.SesionActiva)
                _controlador.EjecutarAccionPorElemento(_tipoElemento);
        }

        public void SetResaltado(bool activo)
        {
            if (_hoverDesktop == activo) return;
            _hoverDesktop = activo;
            AplicarComposicionVisual();
        }

        public void SetIntensidadAyuda(float intensidad)
        {
            if (Mathf.Approximately(_intensidadAyuda, intensidad)) return;
            _intensidadAyuda = Mathf.Clamp01(intensidad);
            AplicarComposicionVisual();
        }

        public void LimpiarResaltados()
        {
            _hoverDesktop = false;
            _hoverXR = false;
            _intensidadAyuda = 0f;
            AplicarComposicionVisual();
        }

        public bool AplicarColorEstado(Renderer objetivo, Color colorBase, Color emision)
        {
            if (objetivo == null) return false;
            InicializarEstadoVisual();
            EstadoRenderer? entrada = BuscarEntrada(objetivo);
            if (entrada == null)
            {
                if (objetivo.transform != transform && !objetivo.transform.IsChildOf(transform)) return false;
                entrada = RegistrarRenderer(objetivo);
                if (entrada == null) return false;
            }

            entrada.ColorEstado = colorBase;
            entrada.EmisionEstado = emision;
            AplicarEnEntrada(entrada);
            return true;
        }

        private void InicializarEstadoVisual()
        {
            if (_estadoVisualInicializado) return;
            if (_propertyBlock == null) _propertyBlock = new MaterialPropertyBlock();

            _estadosRenderers.Clear();

            if (_renderersObjetivo != null && _renderersObjetivo.Length > 0)
            {
                for (int i = 0; i < _renderersObjetivo.Length; i++)
                {
                    Renderer? candidato = _renderersObjetivo[i];
                    if (candidato != null) RegistrarRenderer(candidato);
                }
            }
            else
            {
                Transform? raizVisual = _visualRoot != null ? _visualRoot : transform.Find("VisualRoot");
                if (raizVisual != null)
                {
                    Renderer[] hijos = raizVisual.GetComponentsInChildren<Renderer>(true);
                    for (int i = 0; i < hijos.Length; i++)
                    {
                        if (!(hijos[i] is ParticleSystemRenderer)) RegistrarRenderer(hijos[i]);
                    }
                }
                else if (_rendererObjetivo != null)
                {
                    RegistrarRenderer(_rendererObjetivo);
                }
                else
                {
                    Renderer[] hijos = GetComponentsInChildren<Renderer>(true);
                    for (int i = 0; i < hijos.Length; i++)
                    {
                        if (!(hijos[i] is ParticleSystemRenderer)) RegistrarRenderer(hijos[i]);
                    }
                }
            }

            if (_rendererObjetivo != null && BuscarEntrada(_rendererObjetivo) == null)
            {
                RegistrarRenderer(_rendererObjetivo);
            }

            _estadoVisualInicializado = true;
        }

        private EstadoRenderer? BuscarEntrada(Renderer objetivo)
        {
            for (int i = 0; i < _estadosRenderers.Count; i++)
            {
                if (_estadosRenderers[i].Renderer == objetivo) return _estadosRenderers[i];
            }
            return null;
        }

        private EstadoRenderer? RegistrarRenderer(Renderer renderer)
        {
            if (renderer == null || _propertyBlock == null) return null;
            EstadoRenderer? existente = BuscarEntrada(renderer);
            if (existente != null) return existente;

            renderer.GetPropertyBlock(_propertyBlock);
            Material? material = renderer.sharedMaterial;
            int colorId = material != null && material.HasProperty(BaseColorId) ? BaseColorId : LegacyColorId;
            Color colorEstado = _propertyBlock.HasColor(colorId) ? _propertyBlock.GetColor(colorId)
                : material != null && material.HasProperty(colorId) ? material.GetColor(colorId) : Color.white;
            Color emisionEstado = _propertyBlock.HasColor(EmissionColorId) ? _propertyBlock.GetColor(EmissionColorId)
                : material != null && material.HasProperty(EmissionColorId) ? material.GetColor(EmissionColorId) : Color.black;
            bool soportaEmision = material != null && material.IsKeywordEnabled("_EMISSION");

            EstadoRenderer entrada = new EstadoRenderer(renderer, colorId, soportaEmision, colorEstado, emisionEstado);
            _estadosRenderers.Add(entrada);
            return entrada;
        }

        private void AplicarComposicionVisual()
        {
            InicializarEstadoVisual();
            for (int i = 0; i < _estadosRenderers.Count; i++)
            {
                AplicarEnEntrada(_estadosRenderers[i]);
            }
        }

        private void AplicarEnEntrada(EstadoRenderer entrada)
        {
            if (entrada.Renderer == null || _propertyBlock == null) return;
            bool hover = (_hoverDesktop || _hoverXR) && _controlador != null && _controlador.SesionActiva;
            Color ayuda = new Color(0.08f, 0.65f, 1f, 1f) * _intensidadAyuda;

            entrada.Renderer.GetPropertyBlock(_propertyBlock);
            _propertyBlock.SetColor(EmissionColorId, entrada.EmisionEstado + ayuda + (hover ? _colorEmisionResaltado : Color.black));
            Color colorBase = entrada.ColorEstado;
            if (!entrada.SoportaEmision)
            {
                colorBase = Color.Lerp(
                    entrada.ColorEstado,
                    hover ? _colorResaltadoFallback : Color.cyan,
                    hover ? 0.5f : _intensidadAyuda * 0.4f);
            }
            _propertyBlock.SetColor(entrada.ColorId, colorBase);
            entrada.Renderer.SetPropertyBlock(_propertyBlock);
        }

        private void ManejarSelectEnteredXR(SelectEnterEventArgs args) { Interactuar(); }

        private void ManejarHoverEnteredXR(HoverEnterEventArgs args)
        {
            _hoverXR = true;
            AplicarComposicionVisual();
        }

        private void ManejarHoverExitedXR(HoverExitEventArgs args)
        {
            _hoverXR = _xrInteractable != null && _xrInteractable.isHovered;
            AplicarComposicionVisual();
        }
    }
}
