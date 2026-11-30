#nullable enable
using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace TableroSimulador.Presentation.Monofasico220V
{
    /// <summary>
    /// Interactor Desktop Zero-GC para el Módulo 1 (Tablero Monofásico 220 V) usando exclusivamente New Input System.
    /// Usa <see cref="Physics.RaycastNonAlloc"/> con buffer fijo para cero alocaciones por frame.
    /// Atajos: [1] Mano, [2] Tester, [3] Reemplazar, [F] Flujo 220V, [U] Unifilar AEA, [O] Objetivos, [X] Soltar Puntas, [Esc], [H], [M], [R].
    /// </summary>
    [DefaultExecutionOrder(100)]
    public sealed class DesktopInteractor220V : MonoBehaviour
    {
        [Header("Referencias")]
        [SerializeField] private Camera? _camara;
        [SerializeField] private TableroMonofasicoController? _controlador;
        [SerializeField] private AudioFeedback220V? _audioFeedback;
        [SerializeField] private Tablero220VHudController? _hud;

        [Header("Raycast")]
        [SerializeField] private float _distanciaMaximaRaycast = 8f;
        [SerializeField] private LayerMask _capasInteractuables = ~0;

        private readonly RaycastHit[] _bufferImpactos = new RaycastHit[16];
        private ElementoInteractuable220V? _hoverActual;

        public event Action<ElementoInteractuable220V?, Vector2>? OnElementoHoverCambiado;
        public ElementoInteractuable220V? HoverActual => _hoverActual;

        private void Awake()
        {
            if (_camara == null) _camara = GetComponent<Camera>();
            if (_audioFeedback == null) _audioFeedback = FindAnyObjectByType<AudioFeedback220V>();
            if (_hud == null) _hud = FindAnyObjectByType<Tablero220VHudController>();
        }

        private void OnDisable()
        {
            LimpiarHover();
        }

        private void Update()
        {
            ProcesarAtajosTeclado();
            ProcesarMouseYRaycast();
        }

        private void ProcesarAtajosTeclado()
        {
            Keyboard? teclado = Keyboard.current;
            if (teclado == null || _controlador == null || !_controlador.SesionActiva) return;

            GameObject? seleccionado = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
            if (seleccionado != null && seleccionado.GetComponentInParent<InputField>() != null) return;

            if (teclado.escapeKey.wasPressedThisFrame)
            {
                if (_hud != null)
                {
                    _hud.ProcesarEscapeUniversal();
                }
                else
                {
                    _controlador.EstablecerHerramienta(ModoHerramienta220V.ManoOperar);
                }
                return;
            }

            if (teclado.hKey.wasPressedThisFrame)
            {
                if (_hud != null)
                {
                    _hud.AlternarPanelAyuda();
                }
                return;
            }

            if (_hud != null && _hud.TieneModalBloqueanteAbierto)
            {
                return;
            }

            if (teclado.digit1Key.wasPressedThisFrame || teclado.numpad1Key.wasPressedThisFrame)
            {
                _controlador.EstablecerHerramienta(ModoHerramienta220V.ManoOperar);
            }
            else if (teclado.digit2Key.wasPressedThisFrame || teclado.numpad2Key.wasPressedThisFrame)
            {
                _controlador.EstablecerHerramienta(ModoHerramienta220V.TesterMultimetro);
            }
            else if (teclado.digit3Key.wasPressedThisFrame || teclado.numpad3Key.wasPressedThisFrame)
            {
                _controlador.EstablecerHerramienta(ModoHerramienta220V.ReemplazarModulo);
            }
            else if (teclado.digit4Key.wasPressedThisFrame || teclado.numpad4Key.wasPressedThisFrame)
            {
                _controlador.EstablecerHerramienta(ModoHerramienta220V.PinzaAmperometrica);
            }
            else if (teclado.cKey.wasPressedThisFrame && _hud != null)
            {
                _hud.AlternarPanelCargas();
            }
            else if (teclado.zKey.wasPressedThisFrame && _controlador.ModoCableadoObraActivo)
            {
                _controlador.DeshacerUltimoCableObra();
            }
            else if (teclado.fKey.wasPressedThisFrame)
            {
                _controlador.AlternarVisionFlujo220V();
            }
            else if (teclado.uKey.wasPressedThisFrame && _hud != null)
            {
                _hud.AlternarPanelUnifilar();
            }
            else if (teclado.oKey.wasPressedThisFrame && _hud != null)
            {
                _hud.AlternarColapsoObjetivos();
            }
            else if (teclado.xKey.wasPressedThisFrame)
            {
                _controlador.SoltarPuntasTester();
            }
            else if (teclado.mKey.wasPressedThisFrame && _audioFeedback != null)
            {
                _audioFeedback.AlternarAudio();
            }
            else if (teclado.rKey.wasPressedThisFrame)
            {
                LimpiarHover();
                _controlador.ReiniciarSesionActual();
            }
        }

        private void ProcesarMouseYRaycast()
        {
            Mouse? mouse = Mouse.current;
            if (mouse == null || _camara == null || _controlador == null || !_controlador.SesionActiva
                || (_hud != null && _hud.TieneModalBloqueanteAbierto)
                || (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()))
            {
                LimpiarHover();
                return;
            }

            Keyboard? teclado = Keyboard.current;
            bool altPresionado = teclado != null && (teclado.leftAltKey.isPressed || teclado.rightAltKey.isPressed);
            if (altPresionado || mouse.middleButton.isPressed)
            {
                LimpiarHover();
                return;
            }

            Vector2 posCursor = mouse.position.ReadValue();
            Ray rayo = _camara.ScreenPointToRay(posCursor);

            ElementoInteractuable220V? detectado = ResolverImpactoPrioritario(rayo);
            ActualizarHover(detectado, posCursor);

            if (_hoverActual != null)
            {
                if (mouse.leftButton.wasPressedThisFrame)
                {
                    _hoverActual.InteractuarClicIzquierdo();
                }
                else if (mouse.rightButton.wasPressedThisFrame)
                {
                    _hoverActual.InteractuarClicDerecho();
                }
            }
            else if (mouse.rightButton.wasPressedThisFrame && _hud != null)
            {
                _hud.ProcesarEscapeUniversal();
            }
        }

        private ElementoInteractuable220V? ResolverImpactoPrioritario(Ray rayo)
        {
            int cantidad = Physics.RaycastNonAlloc(rayo, _bufferImpactos, _distanciaMaximaRaycast, _capasInteractuables);
            if (cantidad == 0) return null;

            // Ordenamiento por inserción in-place sobre el rango activo (Zero-GC, sin delegados)
            for (int i = 1; i < cantidad; i++)
            {
                RaycastHit actual = _bufferImpactos[i];
                int j = i - 1;
                while (j >= 0 && _bufferImpactos[j].distance > actual.distance)
                {
                    _bufferImpactos[j + 1] = _bufferImpactos[j];
                    j--;
                }
                _bufferImpactos[j + 1] = actual;
            }

            bool modoTester = _controlador != null && _controlador.HerramientaActual == ModoHerramienta220V.TesterMultimetro;
            bool modoCableado = _controlador != null && _controlador.ModoCableadoObraActivo;
            bool modoPinza = _controlador != null && _controlador.HerramientaActual == ModoHerramienta220V.PinzaAmperometrica;
            ElementoInteractuable220V? primeroValido = null;

            for (int i = 0; i < cantidad; i++)
            {
                Collider? col = _bufferImpactos[i].collider;
                if (col == null) continue;
                ElementoInteractuable220V? elem = col.GetComponentInParent<ElementoInteractuable220V>();
                if (elem == null || !elem.isActiveAndEnabled) continue;

                if (primeroValido == null) primeroValido = elem;

                if (modoPinza && elem.TipoElemento == TipoElemento220V.PuntoAbrazoPinza)
                {
                    return elem;
                }
                if (modoCableado && (elem.TipoElemento == TipoElemento220V.BorneMedicion || elem.TipoElemento == TipoElemento220V.BorneSalidaPatObra))
                {
                    return elem;
                }
                if (modoTester && elem.TipoElemento == TipoElemento220V.BorneMedicion)
                {
                    return elem;
                }
                if (!modoTester && !modoCableado && !modoPinza && (elem.TipoElemento == TipoElemento220V.PalancaModulo || elem.TipoElemento == TipoElemento220V.BotonTestDiferencial))
                {
                    return elem;
                }
            }

            return primeroValido;
        }

        private void ActualizarHover(ElementoInteractuable220V? nuevo, Vector2 posCursor)
        {
            if (_hoverActual == nuevo) return;

            if (_hoverActual != null) _hoverActual.SetHoverDesktop(false);
            _hoverActual = nuevo;
            if (_hoverActual != null) _hoverActual.SetHoverDesktop(true);

            OnElementoHoverCambiado?.Invoke(_hoverActual, posCursor);
        }

        private void LimpiarHover()
        {
            if (_hoverActual != null)
            {
                _hoverActual.SetHoverDesktop(false);
                _hoverActual = null;
                OnElementoHoverCambiado?.Invoke(null, Vector2.zero);
            }
        }
    }
}
