using UnityEngine;
using UnityEngine.InputSystem;

namespace TableroSimulador.Presentation
{
    /// <summary>
    /// Interactor de escritorio basado exclusivamente en el New Input System (<see cref="Mouse.current"/> y
    /// <see cref="Keyboard.current"/>) para probar la simulación con mouse y teclado desde la Main Camera.
    /// </summary>
    public sealed class DesktopMouseInteractor : MonoBehaviour
    {
        [Header("Referencias")]
        [SerializeField]
        [Tooltip("Cámara desde la cual se lanza el Physics.Raycast hacia el cursor.")]
        private Camera? _camara;

        [SerializeField]
        [Tooltip("Controlador del simulador para permitir el reinicio con la tecla R.")]
        private SimuladorTableroController? _controlador;

        [Header("Configuración de Raycast")]
        [SerializeField]
        [Tooltip("Distancia máxima de detección del raycast desde la cámara.")]
        private float _distanciaMaximaRaycast = 15f;

        [SerializeField]
        [Tooltip("Capas físicas consideradas para detectar elementos del tablero.")]
        private LayerMask _capasInteractuables = ~0;

        private ElementoTableroInteractuable? _elementoActualBajoCursor;

        private void Awake()
        {
            if (_camara == null)
            {
                _camara = GetComponent<Camera>();
            }
        }

        private void OnDisable()
        {
            LimpiarResaltadoActual();
        }

        private void Update()
        {
            ProcesarTecladoReinicio();
            ProcesarCursorEInteraccion();
        }

        private void ProcesarTecladoReinicio()
        {
            Keyboard? teclado = Keyboard.current;
            if (teclado != null && teclado.rKey.wasPressedThisFrame && _controlador != null)
            {
                LimpiarResaltadoActual();
                _controlador.ReiniciarSimulacion();
            }
        }

        private void ProcesarCursorEInteraccion()
        {
            Mouse? mouse = Mouse.current;
            if (mouse == null || _camara == null)
            {
                return;
            }

            Vector2 posicionCursor = mouse.position.ReadValue();
            Ray rayo = _camara.ScreenPointToRay(posicionCursor);

            ElementoTableroInteractuable? elementoDetectado = null;
            if (Physics.Raycast(rayo, out RaycastHit impacto, _distanciaMaximaRaycast, _capasInteractuables))
            {
                elementoDetectado = impacto.collider.GetComponentInParent<ElementoTableroInteractuable>();
            }

            ActualizarResaltado(elementoDetectado);

            if (mouse.leftButton.wasPressedThisFrame && _elementoActualBajoCursor != null)
            {
                _elementoActualBajoCursor.Interactuar();
            }
        }

        private void ActualizarResaltado(ElementoTableroInteractuable? nuevoElemento)
        {
            if (_elementoActualBajoCursor == nuevoElemento)
            {
                return;
            }

            if (_elementoActualBajoCursor != null)
            {
                _elementoActualBajoCursor.SetResaltado(false);
            }

            _elementoActualBajoCursor = nuevoElemento;

            if (_elementoActualBajoCursor != null)
            {
                _elementoActualBajoCursor.SetResaltado(true);
            }
        }

        private void LimpiarResaltadoActual()
        {
            if (_elementoActualBajoCursor != null)
            {
                _elementoActualBajoCursor.SetResaltado(false);
                _elementoActualBajoCursor = null;
            }
        }
    }
}
