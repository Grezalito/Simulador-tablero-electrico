#nullable enable
using TableroSimulador.Domain.Enums;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace TableroSimulador.Presentation
{
    /// <summary>
    /// Tarjeta flotante de alto contraste junto al cursor que explica el elemento del tablero
    /// y la acción disponible en menos de 5 segundos, con alerta de peligro si hay tensión en barras.
    /// </summary>
    public sealed class TooltipInteractuableHud : MonoBehaviour
    {
        private static readonly Color FondoPeligro = new Color(0.24f, 0.04f, 0.05f, 0.96f);

        [Header("Referencias")]
        [SerializeField] private SimuladorTableroController? _controlador;
        [SerializeField] private DesktopMouseInteractor? _interactor;
        [SerializeField] private RectTransform? _canvasRect;
        [SerializeField] private RectTransform? _panelTooltip;
        [SerializeField] private Image? _fondoTooltip;
        [SerializeField] private Image? _bordeAcento;
        [SerializeField] private Text? _textoNombre;
        [SerializeField] private Text? _textoAccion;

        [Header("Posicionamiento en Canvas")]
        [SerializeField] private Vector2 _desplazamientoCursor = new Vector2(22f, -22f);
        [SerializeField] private float _margenPantalla = 14f;

        private Canvas? _canvas;
        private ElementoTableroInteractuable? _elementoActual;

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

            OcultarTooltip();
        }

        private void OnEnable()
        {
            if (_interactor != null) _interactor.OnElementoHoverCambiado += ManejarHoverCambiado;
            if (_controlador != null)
            {
                _controlador.OnEstadoActualizado += RefrescarContenidoActual;
                _controlador.OnSimulacionFinalizada += ManejarFinSimulacion;
                _controlador.OnSimulacionReiniciada += OcultarTooltip;
            }

            OcultarTooltip();
        }

        private void OnDisable()
        {
            if (_interactor != null) _interactor.OnElementoHoverCambiado -= ManejarHoverCambiado;
            if (_controlador != null)
            {
                _controlador.OnEstadoActualizado -= RefrescarContenidoActual;
                _controlador.OnSimulacionFinalizada -= ManejarFinSimulacion;
                _controlador.OnSimulacionReiniciada -= OcultarTooltip;
            }

            OcultarTooltip();
        }

        private void LateUpdate()
        {
            if (_elementoActual == null) return;

            if (_controlador == null || !_controlador.SesionActiva
                || (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()))
            {
                OcultarTooltip();
                return;
            }

            Mouse? mouse = Mouse.current;
            if (mouse != null)
            {
                PosicionarTooltip(mouse.position.ReadValue());
            }
        }

        private void ManejarHoverCambiado(ElementoTableroInteractuable? elemento, Vector2 posicionCursor)
        {
            _elementoActual = elemento;
            if (elemento == null || _controlador == null || !_controlador.SesionActiva)
            {
                OcultarTooltip();
                return;
            }

            ActualizarTextosYEstilo(elemento);
            if (_panelTooltip != null && !_panelTooltip.gameObject.activeSelf)
            {
                _panelTooltip.gameObject.SetActive(true);
            }
            PosicionarTooltip(posicionCursor);
        }

        private void RefrescarContenidoActual()
        {
            if (_elementoActual == null) return;
            if (_controlador == null || !_controlador.SesionActiva)
            {
                OcultarTooltip();
                return;
            }

            ActualizarTextosYEstilo(_elementoActual);
        }

        private void ManejarFinSimulacion(Domain.Models.ResultadoEvaluacion _)
        {
            OcultarTooltip();
        }

        private void OcultarTooltip()
        {
            _elementoActual = null;
            if (_panelTooltip != null && _panelTooltip.gameObject.activeSelf)
            {
                _panelTooltip.gameObject.SetActive(false);
            }
        }

        private void ActualizarTextosYEstilo(ElementoTableroInteractuable elemento)
        {
            if (_textoNombre != null)
            {
                _textoNombre.text = string.IsNullOrEmpty(elemento.NombreLegible)
                    ? elemento.name
                    : elemento.NombreLegible;
            }

            if (_controlador == null) return;

            bool esBarras = elemento.TipoElemento == TipoElementoTablero.BarrasColectoras;
            Color colorFondo = EstiloHud.Panel;
            Color colorBorde = EstiloHud.Acento;
            Color colorNombre = EstiloHud.Texto;
            Color colorAccion = EstiloHud.Secundario;
            string accion = elemento.AccionSugerida;

            if (esBarras)
            {
                if (_controlador.HayTensionEnBarras)
                {
                    accion = "¡PELIGRO! Tocar con tensión provoca arco eléctrico";
                    colorFondo = FondoPeligro;
                    colorBorde = EstiloHud.Peligro;
                    colorAccion = EstiloHud.Peligro;
                }
                else if (!_controlador.PuestaATierraColocada)
                {
                    accion = "¡PELIGRO! Colocá Puesta a Tierra (Regla 4) antes de tocar";
                    colorFondo = FondoPeligro;
                    colorBorde = EstiloHud.Peligro;
                    colorAccion = EstiloHud.Alerta;
                }
                else
                {
                    accion = "Zona desenergizada y puesta a tierra · Contacto seguro";
                    colorBorde = EstiloHud.Exito;
                    colorAccion = EstiloHud.Exito;
                }
            }

            if (_fondoTooltip != null) _fondoTooltip.color = colorFondo;
            if (_bordeAcento != null) _bordeAcento.color = colorBorde;
            if (_textoNombre != null) _textoNombre.color = colorNombre;
            if (_textoAccion != null)
            {
                _textoAccion.color = colorAccion;
                _textoAccion.text = accion;
            }
        }

        private void PosicionarTooltip(Vector2 posicionPantalla)
        {
            if (_panelTooltip == null || _canvasRect == null) return;

            Camera? camaraCanvas = _canvas != null && _canvas.renderMode != RenderMode.ScreenSpaceOverlay
                ? _canvas.worldCamera
                : null;

            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                _canvasRect, posicionPantalla, camaraCanvas, out Vector2 puntoLocal))
            {
                return;
            }

            Rect limites = _canvasRect.rect;
            Vector2 tamano = _panelTooltip.rect.size;
            if (tamano.x <= 1f || tamano.y <= 1f)
            {
                tamano = _panelTooltip.sizeDelta;
            }

            float posX = puntoLocal.x + _desplazamientoCursor.x;
            float posY = puntoLocal.y + _desplazamientoCursor.y;

            if (posX + tamano.x > limites.xMax - _margenPantalla)
            {
                posX = puntoLocal.x - Mathf.Abs(_desplazamientoCursor.x) - tamano.x;
            }

            if (posY - tamano.y < limites.yMin + _margenPantalla)
            {
                posY = puntoLocal.y + Mathf.Abs(_desplazamientoCursor.y) + tamano.y;
            }

            float maxX = Mathf.Max(limites.xMin + _margenPantalla, limites.xMax - tamano.x - _margenPantalla);
            float minY = Mathf.Min(limites.yMax - _margenPantalla, limites.yMin + tamano.y + _margenPantalla);

            posX = Mathf.Clamp(posX, limites.xMin + _margenPantalla, maxX);
            posY = Mathf.Clamp(posY, minY, limites.yMax - _margenPantalla);

            _panelTooltip.anchoredPosition = new Vector2(posX, posY);
        }
    }
}
