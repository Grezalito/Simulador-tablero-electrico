using System;
using System.Collections.Generic;
using TableroSimulador.Domain.Config;
using TableroSimulador.Domain.Enums;
using TableroSimulador.Domain.Models;
using TableroSimulador.Domain.Services;
using TableroSimulador.Tests.Fakes;

namespace TableroSimulador.Tests
{
    public class SimuladorErroresSecuenciaTests
    {
        [Fact]
        public void AccionesFueraDeOrden_RegistranInfraccionDescuentanPuntosYNoAvanzanEstado()
        {
            var reloj = new ProveedorTiempoFalso(new DateTime(2026, 11, 27, 15, 30, 0, DateTimeKind.Utc));
            var config = new ConfiguracionEvaluacion(
                puntajeInicial: 100,
                penalizacionErrorSecuencia: 15,
                penalizacionAccionRepetida: 5,
                puntajeMinimoAprobacion: 70);
            var simulador = new SimuladorTableroElectrico(config, reloj);

            var infraccionesCapturadas = new List<RegistroInfraccion>();
            simulador.OnErrorSecuencia += infraccion => infraccionesCapturadas.Add(infraccion);

            simulador.IniciarSimulacion();

            // Intento Regla 2 sin Regla 1
            ResultadoAccion res2 = simulador.ColocarBloqueoYSeñalizacion();
            Assert.False(res2.Exito);
            Assert.NotNull(res2.Infraccion);
            Assert.Equal(TipoInfraccion.AccionFueraDeOrden, res2.Infraccion!.Tipo);
            Assert.Equal(ReglaDeOro.BloquearYSeñalizar, res2.Infraccion.PasoRelacionado);
            Assert.Equal(reloj.UtcNow, res2.Infraccion.TimestampUtc);
            Assert.Equal(15, res2.Infraccion.PenalizacionPuntos);
            Assert.False(simulador.BloqueoColocado);
            Assert.Equal(85, simulador.PuntajeActual);

            reloj.Avanzar(TimeSpan.FromSeconds(5));

            // Intento Regla 4 sin pasos previos
            ResultadoAccion res4 = simulador.ColocarPuestaATierraYCortocircuito();
            Assert.False(res4.Exito);
            Assert.Equal(TipoInfraccion.AccionFueraDeOrden, res4.Infraccion!.Tipo);
            Assert.Equal(ReglaDeOro.PonerATierraYEnCortocircuito, res4.Infraccion.PasoRelacionado);
            Assert.False(simulador.PuestaATierraColocada);
            Assert.Equal(70, simulador.PuntajeActual);

            reloj.Avanzar(TimeSpan.FromSeconds(5));

            // Intento Regla 5 sin Regla 4
            ResultadoAccion res5 = simulador.DelimitarYSeñalizarZonaTrabajo();
            Assert.False(res5.Exito);
            Assert.Equal(TipoInfraccion.AccionFueraDeOrden, res5.Infraccion!.Tipo);
            Assert.Equal(ReglaDeOro.DelimitarYSeñalizarZona, res5.Infraccion.PasoRelacionado);
            Assert.False(simulador.ZonaDelimitada);
            Assert.Equal(55, simulador.PuntajeActual);

            Assert.Equal(EstadoSimulacion.EnProgreso, simulador.EstadoActual);
            Assert.Empty(simulador.PasosCompletados);
            Assert.Equal(3, simulador.Infracciones.Count);
            Assert.Equal(3, infraccionesCapturadas.Count);
        }

        [Fact]
        public void VerificarFaseConRegla1HechaPeroSinRegla2_RegistraErrorDeSecuenciaYNoValidaFase()
        {
            var simulador = new SimuladorTableroElectrico();
            bool eventoFaseDisparado = false;
            RegistroInfraccion? errorEvento = null;

            simulador.OnFaseVerificada += _ => eventoFaseDisparado = true;
            simulador.OnErrorSecuencia += inf => errorEvento = inf;

            simulador.IniciarSimulacion();
            simulador.AbrirSeccionadorPrincipal();

            ResultadoVerificacionFase resultado = simulador.VerificarAusenciaTensionEnFase(FaseElectrica.L1);

            Assert.False(resultado.HayTension);
            Assert.False(resultado.VerificacionValida);
            Assert.False(resultado.AccionBloqueada);
            Assert.Equal(0, resultado.FasesVerificadasTotales);
            Assert.NotNull(resultado.Infraccion);
            Assert.Equal(TipoInfraccion.AccionFueraDeOrden, resultado.Infraccion!.Tipo);
            Assert.Equal(ReglaDeOro.VerificarAusenciaTension, resultado.Infraccion.PasoRelacionado);

            Assert.False(eventoFaseDisparado);
            Assert.NotNull(errorEvento);
            Assert.Empty(simulador.FasesVerificadas);
            Assert.False(simulador.AusenciaTensionVerificada);
            Assert.Equal(EstadoSimulacion.EnProgreso, simulador.EstadoActual);
            Assert.Equal(90, simulador.PuntajeActual);
        }

        [Fact]
        public void AccionesRepetidasInnecesariamente_RegistranInfraccionYNoDuplicanPasos()
        {
            var simulador = new SimuladorTableroElectrico();
            simulador.IniciarSimulacion();

            // Regla 1 y repetición
            Assert.True(simulador.AbrirSeccionadorPrincipal().Exito);
            ResultadoAccion r1Rep = simulador.AbrirSeccionadorPrincipal();
            Assert.False(r1Rep.Exito);
            Assert.Equal(TipoInfraccion.AccionRepetida, r1Rep.Infraccion!.Tipo);
            Assert.Equal(95, simulador.PuntajeActual);

            // Regla 2 y repetición
            Assert.True(simulador.ColocarBloqueoYSeñalizacion().Exito);
            ResultadoAccion r2Rep = simulador.ColocarBloqueoYSeñalizacion();
            Assert.False(r2Rep.Exito);
            Assert.Equal(TipoInfraccion.AccionRepetida, r2Rep.Infraccion!.Tipo);
            Assert.Equal(90, simulador.PuntajeActual);

            // Fase L1 y repetición
            Assert.True(simulador.VerificarAusenciaTensionEnFase(FaseElectrica.L1).VerificacionValida);
            ResultadoVerificacionFase f1Rep = simulador.VerificarAusenciaTensionEnFase(FaseElectrica.L1);
            Assert.False(f1Rep.VerificacionValida);
            Assert.Equal(TipoInfraccion.AccionRepetida, f1Rep.Infraccion!.Tipo);
            Assert.Equal(1, f1Rep.FasesVerificadasTotales);
            Assert.Equal(85, simulador.PuntajeActual);

            // Completar Regla 3 y Regla 4 y repetir Regla 4
            Assert.True(simulador.VerificarAusenciaTensionEnFase(FaseElectrica.L2).VerificacionValida);
            Assert.True(simulador.VerificarAusenciaTensionEnFase(FaseElectrica.L3).VerificacionValida);
            Assert.True(simulador.ColocarPuestaATierraYCortocircuito().Exito);

            ResultadoAccion r4Rep = simulador.ColocarPuestaATierraYCortocircuito();
            Assert.False(r4Rep.Exito);
            Assert.Equal(TipoInfraccion.AccionRepetida, r4Rep.Infraccion!.Tipo);
            Assert.Equal(80, simulador.PuntajeActual);

            // Completar Regla 5 -> Aprobado con observaciones
            Assert.True(simulador.DelimitarYSeñalizarZonaTrabajo().Exito);

            ResultadoEvaluacion evaluacion = simulador.ObtenerEvaluacion();
            Assert.Equal(EstadoSimulacion.CompletadaConExito, evaluacion.EstadoFinal);
            Assert.Equal(80, evaluacion.PuntajeFinal);
            Assert.True(evaluacion.EsAprobado);
            Assert.Equal(5, evaluacion.PasosCompletados.Count);
            Assert.Equal(4, evaluacion.Infracciones.Count);
            Assert.Contains("APROBADO CON OBSERVACIONES", evaluacion.VeredictoFinal);
        }

        [Fact]
        public void MultiplesInfracciones_PuntajeNuncaBajaDeCeroYRepruebaSiQuedaBajoElMinimo()
        {
            var config = new ConfiguracionEvaluacion(
                puntajeInicial: 100,
                penalizacionErrorSecuencia: 35,
                penalizacionAccionRepetida: 10,
                puntajeMinimoAprobacion: 70);
            var simulador = new SimuladorTableroElectrico(config);
            simulador.IniciarSimulacion();

            // 4 errores de 35 pts -> debería quedar en piso 0 (no -40)
            simulador.ColocarBloqueoYSeñalizacion();
            simulador.ColocarPuestaATierraYCortocircuito();
            simulador.DelimitarYSeñalizarZonaTrabajo();
            simulador.ColocarBloqueoYSeñalizacion();

            Assert.Equal(0, simulador.PuntajeActual);

            // Completa el flujo correctamente después de los errores
            simulador.AbrirSeccionadorPrincipal();
            simulador.ColocarBloqueoYSeñalizacion();
            simulador.VerificarAusenciaTensionEnFase(FaseElectrica.L1);
            simulador.VerificarAusenciaTensionEnFase(FaseElectrica.L2);
            simulador.VerificarAusenciaTensionEnFase(FaseElectrica.L3);
            simulador.ColocarPuestaATierraYCortocircuito();
            simulador.DelimitarYSeñalizarZonaTrabajo();

            ResultadoEvaluacion evaluacion = simulador.ObtenerEvaluacion();
            Assert.Equal(EstadoSimulacion.CompletadaConExito, evaluacion.EstadoFinal);
            Assert.Equal(0, evaluacion.PuntajeFinal);
            Assert.False(evaluacion.EsAprobado);
            Assert.Contains("NO APROBADO", evaluacion.VeredictoFinal);
        }
    }
}
