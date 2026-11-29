#nullable enable
using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace TableroSimulador.Presentation
{
    /// <summary>
    /// Interactor de escritorio basado exclusivamente en el New Input System (<see cref="Mouse.current"/> y
    /// <see cref="Keyboard.current"/>) para probar la simulación con mouse y teclado desde la Main Camera.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public sealed class DesktopMouseInteractor : MonoBehaviour
    {
        [Header("Referencias")]
        [SerializeField]
        [Tooltip("Cámara desde la cual se lanza el Physics.Raycast hacia el cursor.")]
        private Camera? _camara;

        [SerializeField]
        [Tooltip("Controlador del simulador para permitir el reinicio con la tecla R.")]
        private SimuladorTableroController? _controlador;

        [SerializeField]
        [Tooltip("Sistema de audio procedural para alternar silencio con la tecla M.")]
        private AudioFeedbackTablero? _audioFeedback;

        [Header("Configuración de Raycast")]
        [SerializeField]
        [Tooltip("Distancia máxima de detección del raycast desde la cámara.")]
        private float _distanciaMaximaRaycast = 15f;

        [SerializeField]
        [Tooltip("Capas físicas consideradas para detectar elementos del tablero.")]
        private LayerMask _capasInteractuables = ~0;

        private ElementoTableroInteractuable? _elementoActualBajoCursor;

        public event Action<ElementoTableroInteractuable?, Vector2>? OnElementoHoverCambiado;
        public ElementoTableroInteractuable? ElementoActualBajoCursor => _elementoActualBajoCursor;

        private void Awake()
        {
            if (_camara == null)
            {
                _camara = GetComponent<Camera>();
            }
            if (_audioFeedback == null)
            {
                _audioFeedback = FindAnyObjectByType<AudioFeedbackTablero>();
            }
        }

        private void OnDisable()
        {
            LimpiarResaltadoActual();
        }

        private void Update()
        {
            ProcesarAtajos();
            ProcesarCursorEInteraccion();
        }

        private void ProcesarAtajos()
        {
            Keyboard? teclado = Keyboard.current;
            if (teclado == null || _controlador == null || !_controlador.SesionActiva) return;
            GameObject? seleccionado = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
            if (seleccionado != null && seleccionado.GetComponentInParent<InputField>() != null) return;

            if (teclado.rKey.wasPressedThisFrame)
            {
                LimpiarResaltadoActual();
                _controlador.ReiniciarSimulacion();
            }
            else if (teclado.hKey.wasPressedThisFrame)
            {
                _controlador.SolicitarAyuda();
            }
            else if (teclado.mKey.wasPressedThisFrame && _audioFeedback != null)
            {
                _audioFeedback.AlternarAudio();
            }
        }

        private void ProcesarCursorEInteraccion()
        {
            Mouse? mouse = Mouse.current;
            if (mouse == null || _camara == null || _controlador == null || !_controlador.SesionActiva
                || (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()))
            {
                LimpiarResaltadoActual();
                return;
            }

            Vector2 posicionCursor = mouse.position.ReadValue();
            Ray rayo = _camara.ScreenPointToRay(posicionCursor);

            ElementoTableroInteractuable? elementoDetectado = null;
            if (Physics.Raycast(rayo, out RaycastHit impacto, _distanciaMaximaRaycast, _capasInteractuables))
            {
                elementoDetectado = impacto.collider.GetComponentInParent<ElementoTableroInteractuable>();
                if (elementoDetectado != null && !elementoDetectado.isActiveAndEnabled) elementoDetectado = null;
            }

            ActualizarResaltado(elementoDetectado, posicionCursor);

            if (mouse.leftButton.wasPressedThisFrame && _elementoActualBajoCursor != null)
            {
                _elementoActualBajoCursor.Interactuar();
            }
        }

        private void ActualizarResaltado(ElementoTableroInteractuable? nuevoElemento, Vector2 posicionCursor)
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

            OnElementoHoverCambiado?.Invoke(_elementoActualBajoCursor, posicionCursor);
        }

        private void LimpiarResaltadoActual()
        {
            if (_elementoActualBajoCursor != null)
            {
                _elementoActualBajoCursor.SetResaltado(false);
                _elementoActualBajoCursor = null;
                OnElementoHoverCambiado?.Invoke(null, Vector2.zero);
            }
        }
    }
}
