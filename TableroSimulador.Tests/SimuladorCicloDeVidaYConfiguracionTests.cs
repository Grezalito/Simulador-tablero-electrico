using System;
using TableroSimulador.Domain.Config;
using TableroSimulador.Domain.Enums;
using TableroSimulador.Domain.Services;

namespace TableroSimulador.Tests
{
    public class SimuladorCicloDeVidaYConfiguracionTests
    {
        [Fact]
        public void AccionesAntesDeIniciarSimulacion_SonBloqueadasSinPenalizacion()
        {
            var simulador = new SimuladorTableroElectrico();

            Assert.Equal(EstadoSimulacion.NoIniciada, simulador.EstadoActual);
            Assert.Null(simulador.ProximaReglaEsperada);

            Assert.True(simulador.AbrirSeccionadorPrincipal().AccionBloqueada);
            Assert.True(simulador.ColocarBloqueoYSeñalizacion().AccionBloqueada);
            Assert.True(simulador.VerificarAusenciaTensionEnFase(FaseElectrica.L1).AccionBloqueada);
            Assert.True(simulador.ColocarPuestaATierraYCortocircuito().AccionBloqueada);
            Assert.True(simulador.DelimitarYSeñalizarZonaTrabajo().AccionBloqueada);
            Assert.True(simulador.InteractuarConBarras().AccionBloqueada);

            Assert.Equal(100, simulador.PuntajeActual);
            Assert.Empty(simulador.Infracciones);
            Assert.Null(simulador.AccidenteOcurrido);
        }

        [Fact]
        public void IniciarSimulacionDosVeces_LanzaInvalidOperationException()
        {
            var simulador = new SimuladorTableroElectrico();
            simulador.IniciarSimulacion();

            Assert.Throws<InvalidOperationException>(() => simulador.IniciarSimulacion());
        }

        [Fact]
        public void Reiniciar_LimpiaEstadoTrasAccidenteYPermiteNuevaSesionCompleta()
        {
            var simulador = new SimuladorTableroElectrico();
            simulador.IniciarSimulacion();
            simulador.InteractuarConBarras();

            Assert.Equal(EstadoSimulacion.FallidaPorAccidente, simulador.EstadoActual);
            Assert.Equal(0, simulador.PuntajeActual);
            Assert.NotNull(simulador.AccidenteOcurrido);

            simulador.Reiniciar();

            Assert.Equal(EstadoSimulacion.NoIniciada, simulador.EstadoActual);
            Assert.Equal(100, simulador.PuntajeActual);
            Assert.Null(simulador.AccidenteOcurrido);
            Assert.Empty(simulador.PasosCompletados);
            Assert.Empty(simulador.FasesVerificadas);
            Assert.Empty(simulador.Infracciones);
            Assert.True(simulador.HayTensionEnBarras);

            simulador.IniciarSimulacion();
            Assert.True(simulador.AbrirSeccionadorPrincipal().Exito);
            Assert.Equal(EstadoSimulacion.EnProgreso, simulador.EstadoActual);
        }

        [Fact]
        public void VerificarFaseInvalida_LanzaArgumentOutOfRangeException()
        {
            var simulador = new SimuladorTableroElectrico();
            simulador.IniciarSimulacion();

            Assert.Throws<ArgumentOutOfRangeException>(
                () => simulador.VerificarAusenciaTensionEnFase((FaseElectrica)99));
        }

        [Fact]
        public void ConfiguracionEvaluacion_ValidaParametrosInvalidos()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new ConfiguracionEvaluacion(puntajeInicial: 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => new ConfiguracionEvaluacion(penalizacionErrorSecuencia: -1));
            Assert.Throws<ArgumentOutOfRangeException>(() => new ConfiguracionEvaluacion(penalizacionAccionRepetida: -5));
            Assert.Throws<ArgumentOutOfRangeException>(() => new ConfiguracionEvaluacion(puntajeInicial: 100, puntajeMinimoAprobacion: 101));
        }
    }
}
