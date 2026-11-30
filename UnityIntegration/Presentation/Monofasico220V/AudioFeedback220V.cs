#nullable enable
using System;
using System.Collections.Generic;
using TableroSimulador.Domain.Enums;
using TableroSimulador.Domain.Models;
using TableroSimulador.Domain.Monofasico220V;
using UnityEngine;

namespace TableroSimulador.Presentation.Monofasico220V
{
    /// <summary>
    /// Síntesis de audio industrial procedural (44100 Hz, mono, costo $0) para el Módulo 1:
    /// clic mecánico de térmica DIN, disparo seco de Disyuntor/cortocircuito, pitido de continuidad 2 kHz,
    /// chispazo de fusible quemado, zumbido sutil 50 Hz, arco eléctrico, chime suave de objetivo completado (✓) y acorde de aprobación.
    /// </summary>
    public sealed class AudioFeedback220V : MonoBehaviour
    {
        private const int FrecuenciaMuestreo = 44100;

        [Header("Referencias")]
        [SerializeField] private TableroMonofasicoController? _controlador;
        [SerializeField] private AudioSource? _fuenteZumbido;
        [SerializeField] private AudioSource? _fuenteEfectos;

        [Header("Mezcla")]
        [SerializeField] private bool _audioActivo = true;
        [SerializeField] private float _volumenMaestro = 0.72f;
        [SerializeField] private float _volumenZumbido = 0.08f;

        private readonly List<AudioClip> _clips = new List<AudioClip>();
        private AudioClip? _clipZumbido50Hz;
        private AudioClip? _clipClicTermica;
        private AudioClip? _clipDisparoDiferencial;
        private AudioClip? _clipBeepContinuidad;
        private AudioClip? _clipChispazoFusible;
        private AudioClip? _clipArcoElectrico;
        private AudioClip? _clipObjetivoCompletado;
        private AudioClip? _clipAprobado;

        public bool AudioActivo => _audioActivo;
        public event Action<bool>? OnAudioEstadoCambiado;

        private void Awake()
        {
            AsegurarFuentes();
            GenerarClips();
        }

        private void OnEnable()
        {
            if (_controlador != null)
            {
                _controlador.OnLlaveAccionada += ManejarLlaveAccionada;
                _controlador.OnMedicionRealizada += ManejarMedicion;
                _controlador.OnFusibleQuemado += ManejarFusibleQuemado;
                _controlador.OnAccidenteElectrico += ManejarAccidente;
                _controlador.OnObjetivoCompletado += ManejarObjetivoCompletado;
                _controlador.OnArmadoDinValidado += ManejarArmadoDinValidado;
                _controlador.OnCortocircuitoPorCableado += ManejarCortocircuitoPorCableado;
                _controlador.OnCableadoObraValidado += ManejarCableadoObraValidado;
                _controlador.OnSesionFinalizada += ManejarSesionFinalizada;
            }
        }

        private void OnDisable()
        {
            if (_controlador != null)
            {
                _controlador.OnLlaveAccionada -= ManejarLlaveAccionada;
                _controlador.OnMedicionRealizada -= ManejarMedicion;
                _controlador.OnFusibleQuemado -= ManejarFusibleQuemado;
                _controlador.OnAccidenteElectrico -= ManejarAccidente;
                _controlador.OnObjetivoCompletado -= ManejarObjetivoCompletado;
                _controlador.OnArmadoDinValidado -= ManejarArmadoDinValidado;
                _controlador.OnCortocircuitoPorCableado -= ManejarCortocircuitoPorCableado;
                _controlador.OnCableadoObraValidado -= ManejarCableadoObraValidado;
                _controlador.OnSesionFinalizada -= ManejarSesionFinalizada;
            }

            if (_fuenteZumbido != null && _fuenteZumbido.isPlaying) _fuenteZumbido.Stop();
        }

        private void Update()
        {
            ActualizarZumbido();
        }

        private void OnDestroy()
        {
            for (int i = 0; i < _clips.Count; i++)
            {
                if (_clips[i] != null) Destroy(_clips[i]);
            }
            _clips.Clear();
        }

        public bool AlternarAudio()
        {
            _audioActivo = !_audioActivo;
            if (!_audioActivo)
            {
                if (_fuenteZumbido != null) _fuenteZumbido.volume = 0f;
                if (_fuenteEfectos != null) _fuenteEfectos.Stop();
            }
            OnAudioEstadoCambiado?.Invoke(_audioActivo);
            return _audioActivo;
        }

        public void ReproducirChimeObjetivo()
        {
            Reproducir(_clipObjetivoCompletado, 0.58f);
        }

        private void AsegurarFuentes()
        {
            AudioSource[] existentes = GetComponents<AudioSource>();
            if (_fuenteZumbido == null && existentes.Length > 0) _fuenteZumbido = existentes[0];
            if (_fuenteEfectos == null && existentes.Length > 1) _fuenteEfectos = existentes[1];
            if (_fuenteZumbido == null) _fuenteZumbido = gameObject.AddComponent<AudioSource>();
            if (_fuenteEfectos == null) _fuenteEfectos = gameObject.AddComponent<AudioSource>();

            _fuenteZumbido.loop = true;
            _fuenteZumbido.playOnAwake = false;
            _fuenteZumbido.spatialBlend = 0f;
            _fuenteZumbido.volume = 0f;

            _fuenteEfectos.loop = false;
            _fuenteEfectos.playOnAwake = false;
            _fuenteEfectos.spatialBlend = 0f;
            _fuenteEfectos.volume = _volumenMaestro;
        }

        private void GenerarClips()
        {
            _clipZumbido50Hz = CrearZumbido50Hz();
            _clipClicTermica = CrearClicTermica();
            _clipDisparoDiferencial = CrearDisparoDiferencial();
            _clipBeepContinuidad = CrearBeepContinuidad2kHz();
            _clipChispazoFusible = CrearChispazoFusible();
            _clipArcoElectrico = CrearArcoElectrico();
            _clipObjetivoCompletado = CrearChimeObjetivo();
            _clipAprobado = CrearAcordeAprobado();

            if (_fuenteZumbido != null) _fuenteZumbido.clip = _clipZumbido50Hz;
        }

        private void ActualizarZumbido()
        {
            if (_fuenteZumbido == null || _clipZumbido50Hz == null) return;

            float objetivo = (_audioActivo && _controlador != null && _controlador.SesionActiva && _controlador.HayTensionEnTablero())
                ? _volumenZumbido * _volumenMaestro
                : 0f;

            if (objetivo > 0.001f && !_fuenteZumbido.isPlaying)
            {
                _fuenteZumbido.clip = _clipZumbido50Hz;
                _fuenteZumbido.Play();
            }

            _fuenteZumbido.volume = Mathf.MoveTowards(_fuenteZumbido.volume, objetivo, Time.unscaledDeltaTime * 0.5f);
            if (_fuenteZumbido.volume <= 0.0005f && objetivo <= 0.0005f && _fuenteZumbido.isPlaying)
            {
                _fuenteZumbido.Stop();
            }
        }

        private void ManejarLlaveAccionada(ModuloTablero220V modulo, EstadoLlave220V estado, bool disparo)
        {
            if (disparo || estado == EstadoLlave220V.Disparada)
            {
                Reproducir(_clipDisparoDiferencial, 0.95f);
            }
            else
            {
                Reproducir(_clipClicTermica, 0.85f);
            }
        }

        private void ManejarMedicion(ResultadoMedicion med)
        {
            if (med.SuenaBeep && !med.FusibleQuemadoActivo)
            {
                Reproducir(_clipBeepContinuidad, 0.72f);
            }
        }

        private void ManejarFusibleQuemado(ResultadoMedicion _)
        {
            Reproducir(_clipChispazoFusible, 0.95f);
        }

        private void ManejarAccidente(RegistroAccidente _)
        {
            if (_fuenteZumbido != null && _fuenteZumbido.isPlaying) _fuenteZumbido.Stop();
            Reproducir(_clipArcoElectrico, 1.0f);
        }

        private void ManejarObjetivoCompletado(ObjetivoPractica220V _)
        {
            if (_controlador != null && _controlador.ModoActual == ModoSimulacion.Guiado)
            {
                Reproducir(_clipObjetivoCompletado, 0.58f);
            }
        }

        private void ManejarArmadoDinValidado(ResultadoValidacionArmadoDin resultado)
        {
            if (resultado.EsValido)
            {
                Reproducir(_clipObjetivoCompletado, 0.70f);
            }
            else
            {
                Reproducir(_clipDisparoDiferencial, 0.55f);
            }
        }

        private void ManejarCortocircuitoPorCableado(ResultadoValidacionCableado220V _)
        {
            Reproducir(_clipChispazoFusible, 0.95f);
        }

        private void ManejarCableadoObraValidado(ResultadoValidacionCableado220V resultado)
        {
            if (resultado.EsNormativamenteAprobado)
            {
                Reproducir(_clipObjetivoCompletado, 0.75f);
            }
            else if (!resultado.HayCortocircuito)
            {
                Reproducir(_clipDisparoDiferencial, 0.50f);
            }
        }

        private void ManejarSesionFinalizada(ResultadoEvaluacion220V res, string _)
        {
            if (res.EsAprobado)
            {
                Reproducir(_clipAprobado, 0.78f);
            }
        }

        private void Reproducir(AudioClip? clip, float escala)
        {
            if (!_audioActivo || clip == null || _fuenteEfectos == null) return;
            _fuenteEfectos.PlayOneShot(clip, Mathf.Clamp01(_volumenMaestro * escala));
        }

        private AudioClip CrearZumbido50Hz()
        {
            float[] datos = new float[FrecuenciaMuestreo];
            for (int i = 0; i < datos.Length; i++)
            {
                float t = i / (float)FrecuenciaMuestreo;
                datos[i] = 0.60f * Mathf.Sin(2f * Mathf.PI * 50f * t)
                    + 0.25f * Mathf.Sin(2f * Mathf.PI * 100f * t)
                    + 0.15f * Mathf.Sin(2f * Mathf.PI * 150f * t);
            }
            return ConstruirClip("Proc220_Zumbido50Hz", datos);
        }

        private AudioClip CrearClicTermica()
        {
            int n = (int)(FrecuenciaMuestreo * 0.10f);
            float[] datos = new float[n];
            System.Random rng = new System.Random(11);
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)FrecuenciaMuestreo;
                float env = Mathf.Exp(-t * 95f);
                float plastico = Mathf.Sin(2f * Mathf.PI * 1950f * t) * env;
                float resorte = Mathf.Sin(2f * Mathf.PI * 420f * t) * Mathf.Exp(-t * 55f);
                float golpe = ((float)rng.NextDouble() * 2f - 1f) * Mathf.Exp(-t * 140f) * 0.55f;
                datos[i] = 0.6f * plastico + 0.5f * resorte + golpe;
            }
            return ConstruirClip("Proc220_ClicTermica", datos);
        }

        private AudioClip CrearDisparoDiferencial()
        {
            int n = (int)(FrecuenciaMuestreo * 0.18f);
            float[] datos = new float[n];
            System.Random rng = new System.Random(22);
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)FrecuenciaMuestreo;
                float golpeSeco = Mathf.Sin(2f * Mathf.PI * 165f * t) * Mathf.Exp(-t * 38f);
                float trinquete = Mathf.Sin(2f * Mathf.PI * 2450f * t) * Mathf.Exp(-t * 115f) * 0.7f;
                float ruido = ((float)rng.NextDouble() * 2f - 1f) * Mathf.Exp(-t * 80f) * 0.65f;
                datos[i] = golpeSeco + trinquete + ruido;
            }
            return ConstruirClip("Proc220_DisparoDiferencial", datos);
        }

        private AudioClip CrearBeepContinuidad2kHz()
        {
            float dur = 0.24f;
            int n = (int)(FrecuenciaMuestreo * dur);
            float[] datos = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)FrecuenciaMuestreo;
                float env = t < 0.008f ? t / 0.008f : (t > dur - 0.012f ? (dur - t) / 0.012f : 1f);
                datos[i] = (0.82f * Mathf.Sin(2f * Mathf.PI * 2000f * t) + 0.18f * Mathf.Sin(2f * Mathf.PI * 4000f * t)) * env;
            }
            return ConstruirClip("Proc220_Beep2kHz", datos);
        }

        private AudioClip CrearChispazoFusible()
        {
            int n = (int)(FrecuenciaMuestreo * 0.42f);
            float[] datos = new float[n];
            System.Random rng = new System.Random(33);
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)FrecuenciaMuestreo;
                float chispa = ((float)rng.NextDouble() * 2f - 1f) * Mathf.Exp(-t * 24f);
                float pop = Mathf.Sin(2f * Mathf.PI * 120f * t) * Mathf.Exp(-t * 32f);
                float alarma = t > 0.12f ? Mathf.Sin(2f * Mathf.PI * 880f * t) * Mathf.Exp(-(t - 0.12f) * 8f) * 0.55f : 0f;
                datos[i] = chispa + pop + alarma;
            }
            return ConstruirClip("Proc220_ChispazoFusible", datos);
        }

        private AudioClip CrearArcoElectrico()
        {
            int n = (int)(FrecuenciaMuestreo * 1.15f);
            float[] datos = new float[n];
            System.Random rng = new System.Random(44);
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)FrecuenciaMuestreo;
                float blanco = (float)rng.NextDouble() * 2f - 1f;
                float mod = 0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * 100f * t);
                float impacto = Mathf.Sin(2f * Mathf.PI * 65f * t) * Mathf.Exp(-t * 10f);
                float arco = blanco * mod * Mathf.Exp(-t * 3.0f);
                datos[i] = impacto + arco;
            }
            return ConstruirClip("Proc220_ArcoElectrico", datos);
        }

        private AudioClip CrearChimeObjetivo()
        {
            float dur = 0.28f;
            int n = (int)(FrecuenciaMuestreo * dur);
            float[] datos = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)FrecuenciaMuestreo;
                float e1 = Mathf.Exp(-t * 9.0f);
                float e2 = t >= 0.06f ? Mathf.Exp(-(t - 0.06f) * 8.0f) : 0f;
                datos[i] = 0.55f * Mathf.Sin(2f * Mathf.PI * 659.25f * t) * e1
                    + 0.55f * Mathf.Sin(2f * Mathf.PI * 987.77f * t) * e2;
            }
            return ConstruirClip("Proc220_ChimeObjetivo", datos);
        }

        private AudioClip CrearAcordeAprobado()
        {
            float dur = 0.58f;
            int n = (int)(FrecuenciaMuestreo * dur);
            float[] datos = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)FrecuenciaMuestreo;
                float e1 = Mathf.Exp(-t * 3.5f);
                float e2 = t >= 0.08f ? Mathf.Exp(-(t - 0.08f) * 3.5f) : 0f;
                float e3 = t >= 0.16f ? Mathf.Exp(-(t - 0.16f) * 3.2f) : 0f;
                datos[i] = 0.45f * Mathf.Sin(2f * Mathf.PI * 523.25f * t) * e1
                    + 0.40f * Mathf.Sin(2f * Mathf.PI * 659.25f * t) * e2
                    + 0.40f * Mathf.Sin(2f * Mathf.PI * 783.99f * t) * e3;
            }
            return ConstruirClip("Proc220_Aprobado", datos);
        }

        private AudioClip ConstruirClip(string nombre, float[] datos)
        {
            float max = 0.0001f;
            for (int i = 0; i < datos.Length; i++)
            {
                float abs = Mathf.Abs(datos[i]);
                if (abs > max) max = abs;
            }

            float k = 0.90f / max;
            for (int i = 0; i < datos.Length; i++)
            {
                datos[i] = Mathf.Clamp(datos[i] * k, -0.95f, 0.95f);
            }

            AudioClip clip = AudioClip.Create(nombre, datos.Length, 1, FrecuenciaMuestreo, false);
            clip.SetData(datos, 0);
            _clips.Add(clip);
            return clip;
        }
    }
}
