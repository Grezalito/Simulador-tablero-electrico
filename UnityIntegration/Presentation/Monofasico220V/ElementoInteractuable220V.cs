#nullable enable
using System.Collections.Generic;
using TableroSimulador.Domain.Monofasico220V;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace TableroSimulador.Presentation.Monofasico220V
{
    public enum TipoElemento220V
    {
        PalancaModulo = 0,
        BotonTestDiferencial = 1,
        CuerpoModulo = 2,
        BorneMedicion = 3
    }

    /// <summary>
    /// Componente interactuable unificado (Desktop + XRI 3.x) para palancas DIN, botón T, cuerpos de módulos y los 21 bornes.
    /// Usa exclusivamente <see cref="MaterialPropertyBlock"/> para resaltado en runtime.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    [RequireComponent(typeof(XRSimpleInteractable))]
    public sealed class ElementoInteractuable220V : MonoBehaviour
    {
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        private sealed class EntradaRenderer
        {
            public readonly Renderer Renderer;
            public readonly Color ColorBase;
            public readonly Color EmisionBase;

            public EntradaRenderer(Renderer renderer, Color colorBase, Color emisionBase)
            {
                Renderer = renderer;
                ColorBase = colorBase;
                EmisionBase = emisionBase;
            }
        }

        [Header("Identificación")]
        [SerializeField] private TipoElemento220V _tipoElemento = TipoElemento220V.PalancaModulo;
        [SerializeField] private ModuloTablero220V _modulo = ModuloTablero220V.PiaGeneral;
        [SerializeField] private BorneMonofasicoId _borne = BorneMonofasicoId.BarraPE;
        [SerializeField] private TableroMonofasicoController? _controlador;

        [Header("Resaltado y Pads de Contacto")]
        [SerializeField] private Renderer[] _renderersResaltado = new Renderer[0];
        [SerializeField] private GameObject? _padContactoTester;
        [SerializeField] private Renderer? _rendererPadContacto;
        [SerializeField] private Vector3 _escalaColliderBase = Vector3.one;
        [SerializeField] private float _factorEscalaBorneTester = 1.45f;

        private readonly List<EntradaRenderer> _entradas = new List<EntradaRenderer>();
        private XRSimpleInteractable? _xrInteractable;
        private MaterialPropertyBlock? _mpb;
        private BoxCollider? _boxCollider;
        private SphereCollider? _sphereCollider;
        private float _radioEsferaBase;
        private bool _hoverDesktop;
        private bool _hoverXR;
        private bool _inicializado;

        public TipoElemento220V TipoElemento => _tipoElemento;
        public ModuloTablero220V Modulo => _modulo;
        public BorneMonofasicoId Borne => _borne;

        private void Awake()
        {
            _xrInteractable = GetComponent<XRSimpleInteractable>();
            _boxCollider = GetComponent<BoxCollider>();
            _sphereCollider = GetComponent<SphereCollider>();
            if (_boxCollider != null) _escalaColliderBase = _boxCollider.size;
            if (_sphereCollider != null) _radioEsferaBase = _sphereCollider.radius;
            InicializarRenderers();
        }

        private void OnEnable()
        {
            if (_xrInteractable != null)
            {
                _xrInteractable.selectEntered.AddListener(ManejarSelectXR);
                _xrInteractable.hoverEntered.AddListener(ManejarHoverEnterXR);
                _xrInteractable.hoverExited.AddListener(ManejarHoverExitXR);
            }

            if (_controlador != null)
            {
                _controlador.OnHerramientaCambiada += ActualizarModoTesterBorne;
                ActualizarModoTesterBorne(_controlador.HerramientaActual);
            }
        }

        private void OnDisable()
        {
            if (_xrInteractable != null)
            {
                _xrInteractable.selectEntered.RemoveListener(ManejarSelectXR);
                _xrInteractable.hoverEntered.RemoveListener(ManejarHoverEnterXR);
                _xrInteractable.hoverExited.RemoveListener(ManejarHoverExitXR);
            }

            if (_controlador != null)
            {
                _controlador.OnHerramientaCambiada -= ActualizarModoTesterBorne;
            }

            _hoverDesktop = false;
            _hoverXR = false;
            AplicarResaltado();
        }

        public void InteractuarClicIzquierdo()
        {
            if (!isActiveAndEnabled || _controlador == null || !_controlador.SesionActiva) return;

            switch (_tipoElemento)
            {
                case TipoElemento220V.PalancaModulo:
                    _controlador.OperarPalancaModulo(_modulo);
                    break;
                case TipoElemento220V.BotonTestDiferencial:
                    _controlador.PresionarBotonTest();
                    break;
                case TipoElemento220V.CuerpoModulo:
                    if (_controlador.HerramientaActual == ModoHerramienta220V.ReemplazarModulo)
                    {
                        _controlador.EjecutarReemplazoModulo(_modulo);
                    }
                    else
                    {
                        _controlador.OperarPalancaModulo(_modulo);
                    }
                    break;
                case TipoElemento220V.BorneMedicion:
                    _controlador.ApoyarPuntaRoja(_borne);
                    break;
            }
        }

        public void InteractuarClicDerecho()
        {
            if (!isActiveAndEnabled || _controlador == null || !_controlador.SesionActiva) return;

            if (_tipoElemento == TipoElemento220V.BorneMedicion)
            {
                _controlador.FijarOSoltarPuntaNegra(_borne);
            }
        }

        public void SetHoverDesktop(bool activo)
        {
            if (_hoverDesktop == activo) return;
            _hoverDesktop = activo;
            AplicarResaltado();
        }

        public string ObtenerTituloTooltip()
        {
            switch (_tipoElemento)
            {
                case TipoElemento220V.PalancaModulo:
                case TipoElemento220V.CuerpoModulo:
                    return CatalogoTextosMonofasico220V.ObtenerNombreModulo(_modulo);
                case TipoElemento220V.BotonTestDiferencial:
                    return "Botón Test [T] · Diferencial 40A / 30mA";
                case TipoElemento220V.BorneMedicion:
                    return "Borne " + CatalogoTextosMonofasico220V.ObtenerNombreBorne(_borne);
                default:
                    return name;
            }
        }

        public string ObtenerAccionTooltip(ModoHerramienta220V herramienta)
        {
            switch (_tipoElemento)
            {
                case TipoElemento220V.PalancaModulo:
                    if (herramienta == ModoHerramienta220V.ReemplazarModulo)
                        return "Clic izq.: Reemplazar módulo DIN (requiere corte + 0 V)";
                    return "Clic izq.: Subir / Bajar llave";

                case TipoElemento220V.CuerpoModulo:
                    if (herramienta == ModoHerramienta220V.ReemplazarModulo)
                        return "Clic izq.: Reemplazar módulo DIN (requiere corte + 0 V)";
                    return "Clic izq.: Subir / Bajar llave · [3] Reemplazar módulo";

                case TipoElemento220V.BotonTestDiferencial:
                    return "Clic izq.: Probar disparo real del diferencial (requiere 220 V)";

                case TipoElemento220V.BorneMedicion:
                    return "Clic izq.: Punta Roja | Clic der.: Fijar / Soltar Punta Negra";

                default:
                    return "Clic izq.: Operar";
            }
        }

        private void ActualizarModoTesterBorne(ModoHerramienta220V herramienta)
        {
            if (_tipoElemento != TipoElemento220V.BorneMedicion) return;

            bool modoTester = herramienta == ModoHerramienta220V.TesterMultimetro;
            if (_padContactoTester != null)
            {
                _padContactoTester.SetActive(modoTester);
            }

            if (_sphereCollider != null && _radioEsferaBase > 0f)
            {
                _sphereCollider.radius = modoTester ? _radioEsferaBase * _factorEscalaBorneTester : _radioEsferaBase;
            }
            else if (_boxCollider != null)
            {
                _boxCollider.size = modoTester ? _escalaColliderBase * _factorEscalaBorneTester : _escalaColliderBase;
            }

            AplicarResaltado();
        }

        private void InicializarRenderers()
        {
            if (_inicializado) return;
            _mpb = new MaterialPropertyBlock();
            _entradas.Clear();

            if (_renderersResaltado != null && _renderersResaltado.Length > 0)
            {
                for (int i = 0; i < _renderersResaltado.Length; i++)
                {
                    Registrar(_renderersResaltado[i]);
                }
            }
            else
            {
                Renderer? r = GetComponent<Renderer>();
                if (r != null) Registrar(r);
            }

            _inicializado = true;
        }

        private void Registrar(Renderer? r)
        {
            if (r == null || _mpb == null) return;
            Material? m = r.sharedMaterial;
            Color baseCol = m != null && m.HasProperty(BaseColorId) ? m.GetColor(BaseColorId) : Color.white;
            Color emiCol = m != null && m.HasProperty(EmissionColorId) ? m.GetColor(EmissionColorId) : Color.black;
            _entradas.Add(new EntradaRenderer(r, baseCol, emiCol));
        }

        private void AplicarResaltado()
        {
            InicializarRenderers();
            if (_mpb == null) return;

            bool hover = _hoverDesktop || _hoverXR;
            Color emisionExtra = hover
                ? (_tipoElemento == TipoElemento220V.BorneMedicion
                    ? new Color(0.18f, 0.72f, 0.95f, 1f)
                    : new Color(0.55f, 0.42f, 0.10f, 1f))
                : Color.black;

            for (int i = 0; i < _entradas.Count; i++)
            {
                EntradaRenderer e = _entradas[i];
                if (e.Renderer == null) continue;
                e.Renderer.GetPropertyBlock(_mpb);
                _mpb.SetColor(EmissionColorId, e.EmisionBase + emisionExtra);
                e.Renderer.SetPropertyBlock(_mpb);
            }

            if (_rendererPadContacto != null && _padContactoTester != null && _padContactoTester.activeSelf)
            {
                _rendererPadContacto.GetPropertyBlock(_mpb);
                Color colorPad = hover ? new Color(0.25f, 0.92f, 1f, 1f) : new Color(0.95f, 0.78f, 0.22f, 1f);
                _mpb.SetColor(BaseColorId, colorPad);
                _mpb.SetColor(EmissionColorId, colorPad * (hover ? 1.4f : 0.45f));
                _rendererPadContacto.SetPropertyBlock(_mpb);
            }
        }

        private void ManejarSelectXR(SelectEnterEventArgs args) { InteractuarClicIzquierdo(); }
        private void ManejarHoverEnterXR(HoverEnterEventArgs args) { _hoverXR = true; AplicarResaltado(); }
        private void ManejarHoverExitXR(HoverExitEventArgs args)
        {
            _hoverXR = _xrInteractable != null && _xrInteractable.isHovered;
            AplicarResaltado();
        }
    }
}
