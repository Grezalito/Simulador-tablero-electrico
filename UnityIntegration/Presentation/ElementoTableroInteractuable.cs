using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace TableroSimulador.Presentation
{
    /// <summary>
    /// Componente unificado para elementos interactuables del tablero eléctrico.
    /// Funciona nativamente en VR mediante XRI 3.x (<see cref="XRSimpleInteractable"/>) y en escritorio
    /// mediante el método público <see cref="Interactuar"/>.
    /// Utiliza <see cref="MaterialPropertyBlock"/> para resaltado visual sin instanciar materiales (óptimo para Quest).
    /// </summary>
    [RequireComponent(typeof(Collider))]
    [RequireComponent(typeof(XRSimpleInteractable))]
    public sealed class ElementoTableroInteractuable : MonoBehaviour
    {
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int LegacyColorId = Shader.PropertyToID("_Color");

        [Header("Identificación y Controlador")]
        [SerializeField]
        [Tooltip("Elemento funcional del tablero que representa este objeto 3D.")]
        private TipoElementoTablero _tipoElemento = TipoElementoTablero.SeccionadorPrincipal;

        [SerializeField]
        [Tooltip("Controlador principal del simulador al cual se delega la interacción.")]
        private SimuladorTableroController? _controlador;

        [Header("Resaltado Visual (MaterialPropertyBlock / URP)")]
        [SerializeField]
        [Tooltip("Renderer que recibirá el resaltado al apuntar. Si está vacío, se busca en el objeto o sus hijos.")]
        private Renderer? _rendererObjetivo;

        [SerializeField]
        [Tooltip("Color de emisión aplicado al resaltar en materiales URP con _EMISSION habilitado.")]
        private Color _colorEmisionResaltado = new Color(0.55f, 0.42f, 0.08f, 1f);

        [SerializeField]
        [Tooltip("Tinte alternativo sobre _BaseColor si el material no tiene _EMISSION habilitado.")]
        private Color _colorResaltadoFallback = new Color(1f, 0.9f, 0.45f, 1f);

        [SerializeField]
        [Tooltip("Si está activo, resalta automáticamente el objeto al recibir hover de un interactor XR.")]
        private bool _resaltarEnHoverXR = true;

        private XRSimpleInteractable? _xrInteractable;
        private MaterialPropertyBlock? _propertyBlock;
        private bool _resaltadoActivo;
        private bool _usoFallbackColorBase;
        private Color _colorBasePrevioAlResaltado;

        /// <summary>Tipo de elemento del tablero configurado para este interactuable.</summary>
        public TipoElementoTablero TipoElemento
        {
            get { return _tipoElemento; }
        }

        private void Awake()
        {
            _xrInteractable = GetComponent<XRSimpleInteractable>();

            if (_rendererObjetivo == null)
            {
                _rendererObjetivo = GetComponentInChildren<Renderer>();
            }

            _propertyBlock = new MaterialPropertyBlock();
        }

        private void OnEnable()
        {
            if (_xrInteractable != null)
            {
                _xrInteractable.selectEntered.AddListener(ManejarSelectEnteredXR);

                if (_resaltarEnHoverXR)
                {
                    _xrInteractable.hoverEntered.AddListener(ManejarHoverEnteredXR);
                    _xrInteractable.hoverExited.AddListener(ManejarHoverExitedXR);
                }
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

            if (_resaltadoActivo)
            {
                SetResaltado(false);
            }
        }

        /// <summary>
        /// Ejecuta la acción correspondiente a este elemento del tablero.
        /// Invocado tanto por XR Interaction Toolkit (VR) como por <see cref="DesktopMouseInteractor"/> (escritorio).
        /// </summary>
        public void Interactuar()
        {
            if (_controlador == null)
            {
                Debug.LogWarning(
                    "[ElementoTableroInteractuable] No hay SimuladorTableroController asignado en '" + name + "'.",
                    this);
                return;
            }

            _controlador.EjecutarAccionPorElemento(_tipoElemento);
        }

        /// <summary>
        /// Activa o desactiva el resaltado visual usando <see cref="MaterialPropertyBlock"/> sin clonar materiales
        /// y preservando el color de estado asignado por <see cref="FeedbackVisualTablero"/>.
        /// </summary>
        public void SetResaltado(bool activo)
        {
            if (_resaltadoActivo == activo)
            {
                return;
            }

            _resaltadoActivo = activo;

            if (_rendererObjetivo == null)
            {
                return;
            }

            if (_propertyBlock == null)
            {
                _propertyBlock = new MaterialPropertyBlock();
            }

            Material? materialCompartido = _rendererObjetivo.sharedMaterial;
            bool soportaEmision = materialCompartido != null && materialCompartido.IsKeywordEnabled("_EMISSION");

            _rendererObjetivo.GetPropertyBlock(_propertyBlock);

            if (activo)
            {
                _propertyBlock.SetColor(EmissionColorId, _colorEmisionResaltado);

                if (!soportaEmision && materialCompartido != null)
                {
                    int colorId = ObtenerColorPropertyId(materialCompartido);
                    _colorBasePrevioAlResaltado = ObtenerColorActual(_propertyBlock, materialCompartido, colorId);
                    _propertyBlock.SetColor(colorId, Color.Lerp(_colorBasePrevioAlResaltado, _colorResaltadoFallback, 0.5f));
                    _usoFallbackColorBase = true;
                }
                else
                {
                    _usoFallbackColorBase = false;
                }
            }
            else
            {
                _propertyBlock.SetColor(EmissionColorId, Color.black);

                if (_usoFallbackColorBase && materialCompartido != null)
                {
                    int colorId = ObtenerColorPropertyId(materialCompartido);
                    _propertyBlock.SetColor(colorId, _colorBasePrevioAlResaltado);
                    _usoFallbackColorBase = false;
                }
            }

            _rendererObjetivo.SetPropertyBlock(_propertyBlock);
        }

        private void ManejarSelectEnteredXR(SelectEnterEventArgs args)
        {
            Interactuar();
        }

        private void ManejarHoverEnteredXR(HoverEnterEventArgs args)
        {
            SetResaltado(true);
        }

        private void ManejarHoverExitedXR(HoverExitEventArgs args)
        {
            SetResaltado(false);
        }

        private static int ObtenerColorPropertyId(Material material)
        {
            return material.HasProperty(BaseColorId) ? BaseColorId : LegacyColorId;
        }

        private static Color ObtenerColorActual(MaterialPropertyBlock block, Material material, int colorId)
        {
            if (block.HasColor(colorId))
            {
                return block.GetColor(colorId);
            }

            return material.HasProperty(colorId) ? material.GetColor(colorId) : Color.white;
        }
    }
}
