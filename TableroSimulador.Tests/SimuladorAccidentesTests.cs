using System;
using TableroSimulador.Domain.Enums;
using TableroSimulador.Domain.Models;
using TableroSimulador.Domain.Services;
using TableroSimulador.Tests.Fakes;

namespace TableroSimulador.Tests
{
    public class SimuladorAccidentesTests
    {
        [Theory]
        [InlineData(0, ReglaDeOro.CortarFuentesTension)]
        [InlineData(1, ReglaDeOro.BloquearYSeñalizar)]
        [InlineData(2, ReglaDeOro.VerificarAusenciaTension)]
        [InlineData(3, ReglaDeOro.PonerATierraYEnCortocircuito)]
        public void InteractuarConBarrasAntesDeRegla4_DisparaAccidenteFatalPuntajeCeroYBloqueaAccionesPosteriores(
            int reglasCompletadasAntesDeTocar,
            ReglaDeOro reglaFaltanteEsperada)
        {
            var reloj = new ProveedorTiempoFalso(new DateTime(2026, 11, 27, 14, 0, 0, DateTimeKind.Utc));
            var simulador = new SimuladorTableroElectrico(proveedorTiempo: reloj);

            RegistroAccidente? accidenteEvento = null;
            ResultadoEvaluacion? finalizacionEvento = null;
            int eventosPasoPosteriores = 0;
            int eventosErrorPosteriores = 0;
            int eventosFasePosteriores = 0;

            simulador.OnAccidenteOcurrido += acc => accidenteEvento = acc;
            simulador.OnSimulacionFinalizada += eval => finalizacionEvento = eval;

            simulador.IniciarSimulacion();

            if (reglasCompletadasAntesDeTocar >= 1)
            {
                simulador.AbrirSeccionadorPrincipal();
            }

            if (reglasCompletadasAntesDeTocar >= 2)
            {
                simulador.ColocarBloqueoYSeñalizacion();
            }

            if (reglasCompletadasAntesDeTocar >= 3)
            {
                simulador.VerificarAusenciaTensionEnFase(FaseElectrica.L1);
                simulador.VerificarAusenciaTensionEnFase(FaseElectrica.L2);
                simulador.VerificarAusenciaTensionEnFase(FaseElectrica.L3);
            }

            // Contacto fatal con barras antes de completar Regla 4
            ResultadoAccion resultadoAccidente = simulador.InteractuarConBarras();

            Assert.False(resultadoAccidente.Exito);
            Assert.False(resultadoAccidente.AccionBloqueada);
            Assert.NotNull(resultadoAccidente.Accidente);
            Assert.Equal(TipoAccidente.ElectrocucionOArcoElectrico, resultadoAccidente.Accidente!.Tipo);
            Assert.Equal(reglaFaltanteEsperada, resultadoAccidente.Accidente.ReglaFaltante);
            Assert.Equal(reloj.UtcNow, resultadoAccidente.Accidente.TimestampUtc);

            Assert.Equal(EstadoSimulacion.FallidaPorAccidente, simulador.EstadoActual);
            Assert.Equal(0, simulador.PuntajeActual);
            Assert.Null(simulador.ProximaReglaEsperada);
            Assert.NotNull(accidenteEvento);
            Assert.NotNull(finalizacionEvento);
            Assert.Equal(EstadoSimulacion.FallidaPorAccidente, finalizacionEvento!.EstadoFinal);
            Assert.Equal(0, finalizacionEvento.PuntajeFinal);
            Assert.False(finalizacionEvento.EsAprobado);

            // Suscribimos contadores para verificar que ninguna acción posterior produce efectos ni eventos
            simulador.OnPasoCompletado += _ => eventosPasoPosteriores++;
            simulador.OnErrorSecuencia += _ => eventosErrorPosteriores++;
            simulador.OnFaseVerificada += _ => eventosFasePosteriores++;

            Assert.True(simulador.AbrirSeccionadorPrincipal().AccionBloqueada);
            Assert.True(simulador.ColocarBloqueoYSeñalizacion().AccionBloqueada);
            Assert.True(simulador.VerificarAusenciaTensionEnFase(FaseElectrica.L1).AccionBloqueada);
            Assert.True(simulador.ColocarPuestaATierraYCortocircuito().AccionBloqueada);
            Assert.True(simulador.DelimitarYSeñalizarZonaTrabajo().AccionBloqueada);
            Assert.True(simulador.InteractuarConBarras().AccionBloqueada);

            Assert.Equal(0, eventosPasoPosteriores);
            Assert.Equal(0, eventosErrorPosteriores);
            Assert.Equal(0, eventosFasePosteriores);
            Assert.Equal(EstadoSimulacion.FallidaPorAccidente, simulador.EstadoActual);
            Assert.Equal(0, simulador.PuntajeActual);
            Assert.Empty(simulador.Infracciones);
        }

        [Fact]
        public void InteractuarConBarrasConSoloDosFasesVerificadas_DisparaAccidenteFatal()
        {
            var simulador = new SimuladorTableroElectrico();
            simulador.IniciarSimulacion();
            simulador.AbrirSeccionadorPrincipal();
            simulador.ColocarBloqueoYSeñalizacion();
            simulador.VerificarAusenciaTensionEnFase(FaseElectrica.L1);
            simulador.VerificarAusenciaTensionEnFase(FaseElectrica.L2);

            ResultadoAccion resultado = simulador.InteractuarConBarras();

            Assert.False(resultado.Exito);
            Assert.NotNull(resultado.Accidente);
            Assert.Equal(ReglaDeOro.VerificarAusenciaTension, resultado.Accidente!.ReglaFaltante);
            Assert.Equal(EstadoSimulacion.FallidaPorAccidente, simulador.EstadoActual);
            Assert.Equal(0, simulador.PuntajeActual);
        }

        [Fact]
        public void InteractuarConBarrasDespuesDeRegla4PeroAntesDeRegla5_NoCausaAccidentePeroRegistraInfraccion()
        {
            var simulador = new SimuladorTableroElectrico();
            bool accidenteDisparado = false;
            RegistroInfraccion? infraccionEvento = null;

            simulador.OnAccidenteOcurrido += _ => accidenteDisparado = true;
            simulador.OnErrorSecuencia += inf => infraccionEvento = inf;

            simulador.IniciarSimulacion();
            simulador.AbrirSeccionadorPrincipal();
            simulador.ColocarBloqueoYSeñalizacion();
            simulador.VerificarAusenciaTensionEnFase(FaseElectrica.L1);
            simulador.VerificarAusenciaTensionEnFase(FaseElectrica.L2);
            simulador.VerificarAusenciaTensionEnFase(FaseElectrica.L3);
            simulador.ColocarPuestaATierraYCortocircuito();

            ResultadoAccion resultado = simulador.InteractuarConBarras();

            Assert.False(resultado.Exito);
            Assert.Null(resultado.Accidente);
            Assert.NotNull(resultado.Infraccion);
            Assert.Equal(TipoInfraccion.InteraccionSinDelimitacion, resultado.Infraccion!.Tipo);
            Assert.False(accidenteDisparado);
            Assert.NotNull(infraccionEvento);
            Assert.Equal(EstadoSimulacion.EnProgreso, simulador.EstadoActual);
            Assert.Equal(90, simulador.PuntajeActual);

            // Aún puede completar la Regla 5
            Assert.True(simulador.DelimitarYSeñalizarZonaTrabajo().Exito);
            Assert.Equal(EstadoSimulacion.CompletadaConExito, simulador.EstadoActual);
            Assert.Equal(90, simulador.PuntajeActual);
        }
    }
}
