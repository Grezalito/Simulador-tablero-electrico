using System;
using System.Collections.Generic;
using TableroSimulador.Domain.Enums;
using TableroSimulador.Domain.Models;
using TableroSimulador.Domain.Services;
using TableroSimulador.Tests.Fakes;

namespace TableroSimulador.Tests
{
    public class SimuladorCaminoFelizTests
    {
        [Fact]
        public void CaminoFelizCompleto_EjecutaLasCincoReglasEnOrden_CompletaCon100PuntosYDisparaEventos()
        {
            var reloj = new ProveedorTiempoFalso(new DateTime(2026, 11, 27, 12, 0, 0, DateTimeKind.Utc));
            var simulador = new SimuladorTableroElectrico(proveedorTiempo: reloj);

            var pasosCompletadosEventos = new List<ReglaDeOro>();
            var fasesVerificadasEventos = new List<ResultadoVerificacionFase>();
            var erroresEventos = new List<RegistroInfraccion>();
            RegistroAccidente? accidenteEvento = null;
            ResultadoEvaluacion? evaluacionFinalEvento = null;

            simulador.OnPasoCompletado += regla => pasosCompletadosEventos.Add(regla);
            simulador.OnFaseVerificada += resultado => fasesVerificadasEventos.Add(resultado);
            simulador.OnErrorSecuencia += infraccion => erroresEventos.Add(infraccion);
            simulador.OnAccidenteOcurrido += accidente => accidenteEvento = accidente;
            simulador.OnSimulacionFinalizada += evaluacion => evaluacionFinalEvento = evaluacion;

            Assert.Equal(EstadoSimulacion.NoIniciada, simulador.EstadoActual);
            Assert.True(simulador.HayTensionEnBarras);

            simulador.IniciarSimulacion();
            Assert.Equal(EstadoSimulacion.EnProgreso, simulador.EstadoActual);
            Assert.Equal(ReglaDeOro.CortarFuentesTension, simulador.ProximaReglaEsperada);

            // Regla 1
            ResultadoAccion r1 = simulador.AbrirSeccionadorPrincipal();
            Assert.True(r1.Exito);
            Assert.True(simulador.SeccionadorAbierto);
            Assert.False(simulador.HayTensionEnBarras);
            Assert.Equal(ReglaDeOro.BloquearYSeñalizar, simulador.ProximaReglaEsperada);

            // Regla 2
            ResultadoAccion r2 = simulador.ColocarBloqueoYSeñalizacion();
            Assert.True(r2.Exito);
            Assert.True(simulador.BloqueoColocado);
            Assert.Equal(ReglaDeOro.VerificarAusenciaTension, simulador.ProximaReglaEsperada);

            // Regla 3: L1, L2, L3
            ResultadoVerificacionFase f1 = simulador.VerificarAusenciaTensionEnFase(FaseElectrica.L1);
            ResultadoVerificacionFase f2 = simulador.VerificarAusenciaTensionEnFase(FaseElectrica.L2);
            ResultadoVerificacionFase f3 = simulador.VerificarAusenciaTensionEnFase(FaseElectrica.L3);

            Assert.True(f1.VerificacionValida);
            Assert.False(f1.HayTension);
            Assert.Equal(1, f1.FasesVerificadasTotales);

            Assert.True(f2.VerificacionValida);
            Assert.False(f2.HayTension);
            Assert.Equal(2, f2.FasesVerificadasTotales);

            Assert.True(f3.VerificacionValida);
            Assert.False(f3.HayTension);
            Assert.Equal(3, f3.FasesVerificadasTotales);

            Assert.True(simulador.AusenciaTensionVerificada);
            Assert.Equal(ReglaDeOro.PonerATierraYEnCortocircuito, simulador.ProximaReglaEsperada);

            // Regla 4
            ResultadoAccion r4 = simulador.ColocarPuestaATierraYCortocircuito();
            Assert.True(r4.Exito);
            Assert.True(simulador.PuestaATierraColocada);
            Assert.Equal(ReglaDeOro.DelimitarYSeñalizarZona, simulador.ProximaReglaEsperada);

            // Regla 5
            ResultadoAccion r5 = simulador.DelimitarYSeñalizarZonaTrabajo();
            Assert.True(r5.Exito);
            Assert.True(simulador.ZonaDelimitada);
            Assert.Equal(EstadoSimulacion.CompletadaConExito, simulador.EstadoActual);
            Assert.Null(simulador.ProximaReglaEsperada);

            // Interacción posterior con barras es segura y no genera accidente
            ResultadoAccion interaccionSegura = simulador.InteractuarConBarras();
            Assert.True(interaccionSegura.Exito);
            Assert.Null(interaccionSegura.Accidente);
            Assert.Null(interaccionSegura.Infraccion);

            // Validación de eventos
            Assert.Equal(
                new[]
                {
                    ReglaDeOro.CortarFuentesTension,
                    ReglaDeOro.BloquearYSeñalizar,
                    ReglaDeOro.VerificarAusenciaTension,
                    ReglaDeOro.PonerATierraYEnCortocircuito,
                    ReglaDeOro.DelimitarYSeñalizarZona
                },
                pasosCompletadosEventos);

            Assert.Equal(3, fasesVerificadasEventos.Count);
            Assert.Empty(erroresEventos);
            Assert.Null(accidenteEvento);
            Assert.NotNull(evaluacionFinalEvento);

            // Validación de evaluación final
            ResultadoEvaluacion evaluacion = simulador.ObtenerEvaluacion();
            Assert.Equal(EstadoSimulacion.CompletadaConExito, evaluacion.EstadoFinal);
            Assert.Equal(100, evaluacion.PuntajeInicial);
            Assert.Equal(100, evaluacion.PuntajeFinal);
            Assert.True(evaluacion.EsAprobado);
            Assert.Equal(5, evaluacion.PasosCompletados.Count);
            Assert.Equal(3, evaluacion.FasesVerificadas.Count);
            Assert.Empty(evaluacion.Infracciones);
            Assert.Null(evaluacion.Accidente);
            Assert.Contains("APROBADO CON EXCELENCIA", evaluacion.VeredictoFinal);
        }

        [Fact]
        public void CaminoFeliz_PermiteVerificarFasesEnCualquierOrden()
        {
            var simulador = new SimuladorTableroElectrico();
            simulador.IniciarSimulacion();
            simulador.AbrirSeccionadorPrincipal();
            simulador.ColocarBloqueoYSeñalizacion();

            Assert.True(simulador.VerificarAusenciaTensionEnFase(FaseElectrica.L3).VerificacionValida);
            Assert.True(simulador.VerificarAusenciaTensionEnFase(FaseElectrica.L1).VerificacionValida);
            Assert.True(simulador.VerificarAusenciaTensionEnFase(FaseElectrica.L2).VerificacionValida);

            Assert.True(simulador.AusenciaTensionVerificada);
            Assert.Equal(
                new[] { FaseElectrica.L3, FaseElectrica.L1, FaseElectrica.L2 },
                simulador.FasesVerificadas);
        }
    }
}
