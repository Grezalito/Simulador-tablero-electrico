#nullable enable
using TableroSimulador.Domain.Enums;
using TableroSimulador.Domain.Models;
using UnityEngine;

namespace TableroSimulador.Presentation
{
    public sealed class ResaltadorAyudaTablero : MonoBehaviour
    {
        [SerializeField] private SimuladorTableroController? _controlador;
        [SerializeField] private ElementoTableroInteractuable[] _elementos = new ElementoTableroInteractuable[0];
        private bool[] _objetivos = new bool[0];
        private float _inicioPulso;

        private void Awake() { _objetivos = new bool[_elementos.Length]; }

        private void OnEnable()
        {
            if (_controlador == null) return;
            _controlador.OnEstadoActualizado += ActualizarObjetivos;
            _controlador.OnSimulacionReiniciada += Reiniciar;
            _controlador.OnAyudaMostrada += MostrarAyuda;
            ActualizarObjetivos();
        }

        private void OnDisable()
        {
            if (_controlador != null)
            {
                _controlador.OnEstadoActualizado -= ActualizarObjetivos;
                _controlador.OnSimulacionReiniciada -= Reiniciar;
                _controlador.OnAyudaMostrada -= MostrarAyuda;
            }
            AsegurarArregloObjetivos();
            for (int i = 0; i < _elementos.Length; i++)
            {
                _objetivos[i] = false;
                if (_elementos[i] != null) _elementos[i].SetIntensidadAyuda(0);
            }
        }

        private void Update()
        {
            AsegurarArregloObjetivos();
            float intensidad = 0.35f + 0.35f * (0.5f + 0.5f * Mathf.Sin((Time.unscaledTime - _inicioPulso) * 3f));
            for (int i = 0; i < _elementos.Length; i++)
                if (_elementos[i] != null && _objetivos[i]) _elementos[i].SetIntensidadAyuda(intensidad);
        }

        private void Reiniciar()
        {
            Limpiar();
            _inicioPulso = Time.unscaledTime;
            ActualizarObjetivos();
        }

        private void MostrarAyuda(GuiaPaso guia)
        {
            _inicioPulso = Time.unscaledTime;
            ActualizarObjetivos();
        }

        private void ActualizarObjetivos()
        {
            AsegurarArregloObjetivos();
            bool guiado = _controlador != null
                && _controlador.SesionActiva
                && _controlador.ModoActual == ModoSimulacion.Guiado
                && !_controlador.CondicionInseguraDetectada;
            for (int i = 0; i < _elementos.Length; i++)
            {
                if (_elementos[i] == null) continue;
                _objetivos[i] = guiado && EsObjetivo(_elementos[i].TipoElemento);
                if (!guiado && (_controlador == null || !_controlador.SesionActiva)) _elementos[i].LimpiarResaltados();
                else if (!_objetivos[i]) _elementos[i].SetIntensidadAyuda(0);
            }
        }

        private void AsegurarArregloObjetivos()
        {
            if (_objetivos.Length != _elementos.Length)
            {
                _objetivos = new bool[_elementos.Length];
            }
        }

        private bool EsObjetivo(TipoElementoTablero tipo)
        {
            if (_controlador == null) return false;
            switch (_controlador.ProximaReglaEsperada)
            {
                case ReglaDeOro.CortarFuentesTension: return tipo == TipoElementoTablero.SeccionadorPrincipal;
                case ReglaDeOro.BloquearYSeñalizar: return tipo == TipoElementoTablero.BloqueoCandado;
                case ReglaDeOro.VerificarAusenciaTension:
                    return (tipo == TipoElementoTablero.PuntoMedicionL1 && !_controlador.EstaFaseVerificada(FaseElectrica.L1))
                        || (tipo == TipoElementoTablero.PuntoMedicionL2 && !_controlador.EstaFaseVerificada(FaseElectrica.L2))
                        || (tipo == TipoElementoTablero.PuntoMedicionL3 && !_controlador.EstaFaseVerificada(FaseElectrica.L3));
                case ReglaDeOro.PonerATierraYEnCortocircuito: return tipo == TipoElementoTablero.PinzasPuestaATierra;
                case ReglaDeOro.DelimitarYSeñalizarZona: return tipo == TipoElementoTablero.ValladoSeguridad;
                default: return false;
            }
        }

        private void Limpiar()
        {
            for (int i = 0; i < _elementos.Length; i++)
            {
                _objetivos[i] = false;
                if (_elementos[i] != null) _elementos[i].LimpiarResaltados();
            }
        }
    }
}
