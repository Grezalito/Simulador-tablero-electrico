using System;
using System.Collections.Generic;
using TableroSimulador.Domain.Config;
using TableroSimulador.Domain.Enums;
using TableroSimulador.Domain.Models;

namespace TableroSimulador.Domain.Interfaces
{
    /// <summary>
    /// Contrato principal del simulador de las 5 Reglas de Oro para trabajos sin tensión en un tablero eléctrico trifásico.
    /// Diseñado para desacoplar la lógica de dominio de cualquier interfaz UI o entorno VR (Unity 6).
    /// </summary>
    public interface ISimuladorCincoReglas
    {
        /// <summary>Estado global actual de la simulación.</summary>
        EstadoSimulacion EstadoActual { get; }

        /// <summary>Puntaje acumulado actual de la sesión.</summary>
        int PuntajeActual { get; }

        /// <summary>Indica si el seccionador principal fue abierto (Regla 1).</summary>
        bool SeccionadorAbierto { get; }

        /// <summary>Indica si el candado y la tarjeta de bloqueo fueron colocados (Regla 2).</summary>
        bool BloqueoColocado { get; }

        /// <summary>Indica si se verificó ausencia de tensión en las 3 fases (Regla 3).</summary>
        bool AusenciaTensionVerificada { get; }

        /// <summary>Indica si las pinzas de puesta a tierra y en cortocircuito fueron colocadas (Regla 4).</summary>
        bool PuestaATierraColocada { get; }

        /// <summary>Indica si el vallado y cartel de zona segura fueron colocados (Regla 5).</summary>
        bool ZonaDelimitada { get; }

        /// <summary>Indica si existe tensión eléctrica presente en las barras del tablero.</summary>
        bool HayTensionEnBarras { get; }

        /// <summary>Siguiente Regla de Oro esperada en el flujo, o null si la simulación no está en progreso.</summary>
        ReglaDeOro? ProximaReglaEsperada { get; }

        /// <summary>Lista de pasos completados hasta el momento en orden cronológico.</summary>
        IReadOnlyList<ReglaDeOro> PasosCompletados { get; }

        /// <summary>Fases trifásicas verificadas válidamente hasta el momento.</summary>
        IReadOnlyList<FaseElectrica> FasesVerificadas { get; }

        /// <summary>Historial de infracciones registradas en la sesión.</summary>
        IReadOnlyList<RegistroInfraccion> Infracciones { get; }

        /// <summary>Información del accidente ocurrido, o null si no hubo accidente.</summary>
        RegistroAccidente? AccidenteOcurrido { get; }

        /// <summary>Modo de entrenamiento configurado para esta sesión (Guiado o Evaluación).</summary>
        ModoSimulacion ModoActual { get; }

        /// <summary>Escenario eléctrico activo en la simulación (Estándar o con falla oculta).</summary>
        ConfiguracionEscenario EscenarioActual { get; }

        /// <summary>Indica si el operador ya detectó una condición insegura por retorno inesperado de tensión.</summary>
        bool CondicionInseguraDetectada { get; }

        /// <summary>Se dispara cuando se completa satisfactoriamente una de las 5 Reglas de Oro.</summary>
        event Action<ReglaDeOro>? OnPasoCompletado;

        /// <summary>Se dispara cuando se comete un error de secuencia o una acción repetida innecesariamente.</summary>
        event Action<RegistroInfraccion>? OnErrorSecuencia;

        /// <summary>Se dispara inmediatamente cuando ocurre un accidente eléctrico fatal.</summary>
        event Action<RegistroAccidente>? OnAccidenteOcurrido;

        /// <summary>Se dispara cuando se verifica válidamente la ausencia de tensión en una fase (L1, L2 o L3).</summary>
        event Action<ResultadoVerificacionFase>? OnFaseVerificada;

        /// <summary>Se dispara al finalizar la simulación (tanto por éxito como por accidente fatal).</summary>
        event Action<ResultadoEvaluacion>? OnSimulacionFinalizada;

        /// <summary>Se dispara cuando se detecta retorno de tensión inesperado en un escenario de falla con seccionador abierto.</summary>
        event Action<ResultadoVerificacionFase>? OnTensionDetectadaEnFalla;

        /// <summary>Se dispara cuando el operador reporta la condición insegura y detiene la maniobra a tiempo.</summary>
        event Action<string>? OnCondicionInseguraReportada;

        /// <summary>Inicia la simulación pasando del estado NoIniciada a EnProgreso.</summary>
        void IniciarSimulacion();

        /// <summary>Reinicia por completo la máquina de estados y la evaluación al estado NoIniciada.</summary>
        void Reiniciar();

        /// <summary>Regla 1: Abre el seccionador principal para cortar las fuentes de tensión.</summary>
        ResultadoAccion AbrirSeccionadorPrincipal();

        /// <summary>Regla 2: Coloca candado y tarjeta de bloqueo y señalización (requiere Regla 1).</summary>
        ResultadoAccion ColocarBloqueoYSeñalizacion();

        /// <summary>Regla 3: Utiliza el detector de tensión sobre una fase específica (L1, L2 o L3).</summary>
        ResultadoVerificacionFase VerificarAusenciaTensionEnFase(FaseElectrica fase);

        /// <summary>Regla 4: Coloca las pinzas de puesta a tierra y en cortocircuito (requiere Regla 3 completa).</summary>
        ResultadoAccion ColocarPuestaATierraYCortocircuito();

        /// <summary>Regla 5: Coloca el vallado y cartel de zona segura (requiere Regla 4).</summary>
        ResultadoAccion DelimitarYSeñalizarZonaTrabajo();

        /// <summary>
        /// Simula el contacto directo con las barras colectoras para trabajar.
        /// Si no se completó hasta la Regla 4 inclusive, provoca un accidente fatal inmediato.
        /// </summary>
        ResultadoAccion InteractuarConBarras();

        /// <summary>
        /// Reporta una condición insegura detectada (por ejemplo retorno inesperado de tensión) y detiene la maniobra de forma segura.
        /// </summary>
        ResultadoAccion ReportarCondicionInseguraYDetener(string? observacion = null);

        /// <summary>Genera una instantánea inmutable de la evaluación actual o final de la simulación.</summary>
        ResultadoEvaluacion ObtenerEvaluacion();
    }
}
