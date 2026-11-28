#nullable enable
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

        [Header("Identificación y Controlador")]
        [SerializeField] private TipoElementoTablero _tipoElemento = TipoElementoTablero.SeccionadorPrincipal;
        [SerializeField] private SimuladorTableroController? _controlador;
        [Header("Resaltado Visual")]
        [SerializeField] private Renderer? _rendererObjetivo;
        [SerializeField] private Color _colorEmisionResaltado = new Color(0.55f, 0.42f, 0.08f, 1f);
        [SerializeField] private Color _colorResaltadoFallback = new Color(1f, 0.9f, 0.45f, 1f);
        [SerializeField] private bool _resaltarEnHoverXR = true;

        private XRSimpleInteractable? _xrInteractable;
        private MaterialPropertyBlock? _propertyBlock;
        private bool _hoverDesktop;
        private bool _hoverXR;
        private float _intensidadAyuda;
        private Color _colorEstado;
        private Color _emisionEstado;
        private bool _estadoVisualInicializado;
        private bool _soportaEmision;
        private int _colorId;

        public TipoElementoTablero TipoElemento => _tipoElemento;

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
            _intensidadAyuda = 0;
            AplicarComposicionVisual();
        }

        public bool AplicarColorEstado(Renderer objetivo, Color colorBase, Color emision)
        {
            InicializarEstadoVisual();
            if (objetivo != _rendererObjetivo) return false;
            _colorEstado = colorBase;
            _emisionEstado = emision;
            AplicarComposicionVisual();
            return true;
        }

        private void InicializarEstadoVisual()
        {
            if (_estadoVisualInicializado) return;
            if (_rendererObjetivo == null) _rendererObjetivo = GetComponentInChildren<Renderer>();
            if (_rendererObjetivo == null) return;
            _propertyBlock = new MaterialPropertyBlock();
            _rendererObjetivo.GetPropertyBlock(_propertyBlock);
            Material material = _rendererObjetivo.sharedMaterial;
            _colorId = material != null && material.HasProperty(BaseColorId) ? BaseColorId : LegacyColorId;
            _colorEstado = _propertyBlock.HasColor(_colorId) ? _propertyBlock.GetColor(_colorId)
                : material != null && material.HasProperty(_colorId) ? material.GetColor(_colorId) : Color.white;
            _emisionEstado = _propertyBlock.HasColor(EmissionColorId) ? _propertyBlock.GetColor(EmissionColorId)
                : material != null && material.HasProperty(EmissionColorId) ? material.GetColor(EmissionColorId) : Color.black;
            _soportaEmision = material != null && material.IsKeywordEnabled("_EMISSION");
            _estadoVisualInicializado = true;
        }

        private void AplicarComposicionVisual()
        {
            InicializarEstadoVisual();
            if (_rendererObjetivo == null || _propertyBlock == null) return;
            bool hover = (_hoverDesktop || _hoverXR) && _controlador != null && _controlador.SesionActiva;
            Color ayuda = new Color(0.08f, 0.65f, 1f, 1f) * _intensidadAyuda;
            _rendererObjetivo.GetPropertyBlock(_propertyBlock);
            _propertyBlock.SetColor(EmissionColorId, _emisionEstado + ayuda + (hover ? _colorEmisionResaltado : Color.black));
            Color colorBase = _colorEstado;
            if (!_soportaEmision)
                colorBase = Color.Lerp(_colorEstado, hover ? _colorResaltadoFallback : Color.cyan,
                    hover ? 0.5f : _intensidadAyuda * 0.4f);
            _propertyBlock.SetColor(_colorId, colorBase);
            _rendererObjetivo.SetPropertyBlock(_propertyBlock);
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
