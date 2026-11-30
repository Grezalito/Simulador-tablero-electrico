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
        BorneMedicion = 3,
        MultimetroFisico3D = 4,
        RanuraArmadoDin = 5,
        BorneSalidaPatObra = 6,
        PuntoAbrazoPinza = 7
    }

    /// <summary>
    /// Componente interactuable unificado (Desktop + XRI 3.x) para palancas DIN, botón Test (T),
    /// cuerpos de módulos, los 21 bornes y el multímetro físico 3D.
    /// Usa exclusivamente <see cref="MaterialPropertyBlock"/> para resaltado y anillos IRAM en runtime.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    [RequireComponent(typeof(XRSimpleInteractable))]
    public sealed class ElementoInteractuable220V : MonoBehaviour
    {
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        private static readonly Color ColorAnilloFase = new Color(0.84f, 0.44f, 0.16f, 1f);     // IRAM Marrón luminoso
        private static readonly Color ColorAnilloNeutro = new Color(0.16f, 0.72f, 0.98f, 1f);   // IRAM Celeste luminoso
        private static readonly Color ColorAnilloTierra = new Color(0.52f, 0.94f, 0.20f, 1f);   // IRAM Verde-Amarillo
        private static readonly Color ColorOrigenCableadoCyan = new Color(0.10f, 0.95f, 1.0f, 1f);
        private static readonly Color ColorPinzaAmarillo = new Color(1.0f, 0.76f, 0.14f, 1f);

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
        [SerializeField] private int _indiceSlotDin = 0;
        [SerializeField] private PuntoConexionObra220V _puntoConexionObra = PuntoConexionObra220V.BorneraPAT;
        [SerializeField] private PuntoPinza220V _puntoPinza = PuntoPinza220V.CabeceraGeneral;
        [SerializeField] private TableroMonofasicoController? _controlador;

        [Header("Resaltado y Pads de Contacto")]
        [SerializeField] private Renderer[] _renderersResaltado = new Renderer[0];
        [SerializeField] private GameObject? _padContactoTester;
        [SerializeField] private Renderer? _rendererPadContacto;
        [SerializeField] private Vector3 _escalaColliderBase = Vector3.one;
        [SerializeField] private float _factorEscalaBorneTester = 1.45f;
        [SerializeField] private float _factorHoverPad = 1.28f;

        private readonly List<EntradaRenderer> _entradas = new List<EntradaRenderer>();
        private XRSimpleInteractable? _xrInteractable;
        private MaterialPropertyBlock? _mpb;
        private BoxCollider? _boxCollider;
        private SphereCollider? _sphereCollider;
        private Vector3 _escalaPadBase = Vector3.one;
        private float _radioEsferaBase;
        private bool _hoverDesktop;
        private bool _hoverXR;
        private bool _inicializado;

        public TipoElemento220V TipoElemento => _tipoElemento;
        public ModuloTablero220V Modulo => _modulo;
        public BorneMonofasicoId Borne => _borne;
        public int IndiceSlotDin => _indiceSlotDin;

        private void Awake()
        {
            _xrInteractable = GetComponent<XRSimpleInteractable>();
            _boxCollider = GetComponent<BoxCollider>();
            _sphereCollider = GetComponent<SphereCollider>();
            if (_boxCollider != null) _escalaColliderBase = _boxCollider.size;
            if (_sphereCollider != null) _radioEsferaBase = _sphereCollider.radius;
            if (_padContactoTester != null) _escalaPadBase = _padContactoTester.transform.localScale;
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
                _controlador.OnEstadoTableroActualizado += ManejarEstadoActualizado;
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
                _controlador.OnEstadoTableroActualizado -= ManejarEstadoActualizado;
            }

            _hoverDesktop = false;
            _hoverXR = false;
            AplicarResaltado();
        }

        public void InteractuarClicIzquierdo()
        {
            if (!isActiveAndEnabled || _controlador == null || !_controlador.SesionActiva) return;

            if (_tipoElemento == TipoElemento220V.RanuraArmadoDin)
            {
                _controlador.InteractuarRanuraDin(_indiceSlotDin);
                return;
            }

            if (_tipoElemento == TipoElemento220V.PuntoAbrazoPinza)
            {
                _controlador.MedirTramoConPinza(_puntoPinza);
                return;
            }

            if (_controlador.ModoCableadoObraActivo)
            {
                if (_tipoElemento == TipoElemento220V.BorneMedicion)
                {
                    _controlador.InteractuarBorneEnCableado((PuntoConexionObra220V)(int)_borne);
                    return;
                }
                if (_tipoElemento == TipoElemento220V.BorneSalidaPatObra)
                {
                    _controlador.InteractuarBorneEnCableado(_puntoConexionObra);
                    return;
                }
                return;
            }

            if (_controlador.ModoArmadoDinActivo
                && (_tipoElemento == TipoElemento220V.CuerpoModulo
                    || _tipoElemento == TipoElemento220V.PalancaModulo
                    || _tipoElemento == TipoElemento220V.BotonTestDiferencial))
            {
                _controlador.InteractuarModuloEnArmadoDin(_modulo);
                return;
            }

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
                case TipoElemento220V.MultimetroFisico3D:
                    _controlador.AlternarEscalaMultimetroDesde3D();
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
            else if (_tipoElemento == TipoElemento220V.MultimetroFisico3D)
            {
                _controlador.SoltarPuntasTester();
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
                    return _controlador != null
                        ? _controlador.ObtenerNombreModuloDinamico(_modulo)
                        : CatalogoTextosMonofasico220V.ObtenerNombreModulo(_modulo);
                case TipoElemento220V.BotonTestDiferencial:
                    return "Botón Test (T) · Disyuntor Diferencial (ID 40A / 30mA)";
                case TipoElemento220V.BorneMedicion:
                    return _controlador != null
                        ? _controlador.ObtenerNombreBorneDinamico(_borne)
                        : CatalogoTextosMonofasico220V.ObtenerNombreBorne(_borne);
                case TipoElemento220V.MultimetroFisico3D:
                    return "Multímetro Digital CAT III 600V";
                case TipoElemento220V.RanuraArmadoDin:
                    return "Ranura Riel DIN · POS " + (_indiceSlotDin + 1) + (_indiceSlotDin == 0 ? " (Entrada lado línea)" : string.Empty);
                case TipoElemento220V.BorneSalidaPatObra:
                    return "Bajada PAT / PE · " + ValidadorCableadoAEA.ObtenerCodigoBorneArgentino(_puntoConexionObra);
                case TipoElemento220V.PuntoAbrazoPinza:
                    return "Tramo Fase (A~) · " + CatalogoCargas220V.ObtenerNombreTramoPinza(_puntoPinza);
                default:
                    return name;
            }
        }

        public string ObtenerFuncionTooltip()
        {
            switch (_tipoElemento)
            {
                case TipoElemento220V.PalancaModulo:
                case TipoElemento220V.CuerpoModulo:
                    return CatalogoTextosMonofasico220V.ObtenerFuncionPedagogicaModulo(_modulo);
                case TipoElemento220V.BotonTestDiferencial:
                    return "Simula una fuga interna para comprobar el disparo real (requiere 220 V en entrada).";
                case TipoElemento220V.BorneMedicion:
                    return CatalogoTextosMonofasico220V.ObtenerFuncionPedagogicaBorne(_borne);
                case TipoElemento220V.MultimetroFisico3D:
                    return "Instrumento de medición V~ 600V y Ω Continuidad con fusible de protección real.";
                case TipoElemento220V.RanuraArmadoDin:
                    return "Posición de montaje en riel DIN Omega 35 mm según normativa AEA 90364.";
                case TipoElemento220V.BorneSalidaPatObra:
                    return "Terminal de puesta a tierra (PAT / PE) del circuito terminal (IRAM 2183 Verde-Amarillo >= 2,5 mm²).";
                case TipoElemento220V.PuntoAbrazoPinza:
                    return "Conductor de Fase L medible sin interrumpir el circuito mediante Pinza Amperométrica (A~).";
                default:
                    return "Elemento interactuable del tablero monofásico 220 V.";
            }
        }

        public string ObtenerAccionTooltip(ModoHerramienta220V herramienta)
        {
            if (_tipoElemento == TipoElemento220V.PuntoAbrazoPinza)
            {
                return "Clic izq.: Abrazar conductor con Pinza Amperométrica (A~)";
            }

            if (_controlador != null && _controlador.ModoCableadoObraActivo
                && (_tipoElemento == TipoElemento220V.BorneMedicion || _tipoElemento == TipoElemento220V.BorneSalidaPatObra))
            {
                if (_controlador.BorneOrigenCableadoSeleccionado.HasValue)
                {
                    return "Clic izq.: Conectar cable "
                        + ValidadorCableadoAEA.ObtenerEtiquetaColorIRAM(_controlador.ColorCableSeleccionado)
                        + " (" + ValidadorCableadoAEA.ObtenerEtiquetaSeccion(_controlador.SeccionCableSeleccionada) + ")";
                }
                return "Clic izq.: Fijar como borne origen para tender cable (Etapa 2)";
            }

            if (_tipoElemento == TipoElemento220V.RanuraArmadoDin)
            {
                if (_controlador != null && _controlador.ModuloSeleccionadoParaArmado.HasValue)
                {
                    return "Clic izq.: Montar " + _controlador.ObtenerNombreModuloDinamico(_controlador.ModuloSeleccionadoParaArmado.Value)
                        + " en POS " + (_indiceSlotDin + 1);
                }
                return "Elegí un módulo en la bandeja inferior y hacé clic aquí para montarlo";
            }

            if (_controlador != null && _controlador.ModoArmadoDinActivo
                && (_tipoElemento == TipoElemento220V.CuerpoModulo
                    || _tipoElemento == TipoElemento220V.PalancaModulo
                    || _tipoElemento == TipoElemento220V.BotonTestDiferencial))
            {
                if (_controlador.ModuloSeleccionadoParaArmado.HasValue)
                {
                    return "Clic izq.: Intercambiar por " + _controlador.ObtenerNombreModuloDinamico(_controlador.ModuloSeleccionadoParaArmado.Value);
                }
                return "Clic izq.: Devolver este módulo a la bandeja inferior";
            }

            switch (_tipoElemento)
            {
                case TipoElemento220V.PalancaModulo:
                    if (herramienta == ModoHerramienta220V.ReemplazarModulo)
                        return "Clic izq.: Reemplazar módulo DIN (¡verificá corte y 0 V antes!)";
                    if (herramienta == ModoHerramienta220V.TesterMultimetro)
                        return "Modo Tester activo · Usá [1] MANO o [Esc] para mover palancas";
                    return "Clic izq.: Subir / Bajar palanca";

                case TipoElemento220V.CuerpoModulo:
                    if (herramienta == ModoHerramienta220V.ReemplazarModulo)
                        return "Clic izq.: Reemplazar módulo DIN (¡verificá corte y 0 V antes!)";
                    if (herramienta == ModoHerramienta220V.TesterMultimetro)
                        return "Modo Tester activo · Tocá los bornes de entrada/salida para medir";
                    return "Clic izq.: Subir / Bajar palanca · [3] Reemplazar módulo";

                case TipoElemento220V.BotonTestDiferencial:
                    return "Clic izq.: Probar disparo del Disyuntor (requiere 220 V en entrada)";

                case TipoElemento220V.BorneMedicion:
                    return "Clic der.: Fijar / Soltar Punta Negra  |  Clic izq.: Medir con Punta Roja";

                case TipoElemento220V.MultimetroFisico3D:
                    return "Clic izq.: Activar Tester / Cambiar escala (V~ / Ω / OFF)  |  Clic der.: Soltar puntas";

                default:
                    return "Clic izq.: Operar";
            }
        }

        private void ManejarEstadoActualizado()
        {
            if (_controlador != null)
            {
                ActualizarModoTesterBorne(_controlador.HerramientaActual);
            }
        }

        private void ActualizarModoTesterBorne(ModoHerramienta220V herramienta)
        {
            if (_tipoElemento != TipoElemento220V.BorneMedicion && _tipoElemento != TipoElemento220V.BorneSalidaPatObra)
            {
                AplicarResaltado();
                return;
            }

            bool enCableado = _controlador != null && _controlador.ModoCableadoObraActivo;
            bool mostrarPad = herramienta == ModoHerramienta220V.TesterMultimetro || enCableado;
            if (_padContactoTester != null)
            {
                _padContactoTester.SetActive(mostrarPad);
                if (!mostrarPad)
                {
                    _padContactoTester.transform.localScale = _escalaPadBase;
                }
            }

            if (_sphereCollider != null && _radioEsferaBase > 0f)
            {
                _sphereCollider.radius = mostrarPad ? _radioEsferaBase * _factorEscalaBorneTester : _radioEsferaBase;
            }
            else if (_boxCollider != null)
            {
                _boxCollider.size = mostrarPad ? _escalaColliderBase * _factorEscalaBorneTester : _escalaColliderBase;
            }

            AplicarResaltado();
        }

        private bool EsBorneOrigenCableadoActual()
        {
            if (_controlador == null || !_controlador.ModoCableadoObraActivo || !_controlador.BorneOrigenCableadoSeleccionado.HasValue)
            {
                return false;
            }

            PuntoConexionObra220V actual = _tipoElemento == TipoElemento220V.BorneSalidaPatObra
                ? _puntoConexionObra
                : (PuntoConexionObra220V)(int)_borne;
            return _controlador.BorneOrigenCableadoSeleccionado.Value == actual;
        }

        private Color ObtenerColorAnilloIRAM()
        {
            if (_tipoElemento == TipoElemento220V.BorneSalidaPatObra || _borne == BorneMonofasicoId.BarraPE)
            {
                return ColorAnilloTierra;
            }

            return EvaluadorElectrico220V.EsBorneFase(_borne) ? ColorAnilloFase : ColorAnilloNeutro;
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
            bool esOrigenCableado = EsBorneOrigenCableadoActual();
            Color emisionExtra = esOrigenCableado
                ? ColorOrigenCableadoCyan * 1.45f
                : (hover
                    ? (_tipoElemento == TipoElemento220V.BorneMedicion || _tipoElemento == TipoElemento220V.BorneSalidaPatObra
                        ? ObtenerColorAnilloIRAM() * 0.85f
                        : (_tipoElemento == TipoElemento220V.PuntoAbrazoPinza
                            ? ColorPinzaAmarillo * 1.35f
                            : new Color(0.55f, 0.42f, 0.10f, 1f)))
                    : (_tipoElemento == TipoElemento220V.PuntoAbrazoPinza
                        ? ColorPinzaAmarillo * 0.55f
                        : Color.black));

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
                Color colorPad = esOrigenCableado ? ColorOrigenCableadoCyan : ObtenerColorAnilloIRAM();
                _padContactoTester.transform.localScale = (hover || esOrigenCableado) ? _escalaPadBase * _factorHoverPad : _escalaPadBase;
                _rendererPadContacto.GetPropertyBlock(_mpb);
                _mpb.SetColor(BaseColorId, (hover || esOrigenCableado) ? Color.Lerp(colorPad, Color.white, 0.35f) : colorPad);
                _mpb.SetColor(EmissionColorId, colorPad * (esOrigenCableado ? 1.85f : (hover ? 1.55f : 0.48f)));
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
