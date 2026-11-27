using System.Collections.Generic;
using TableroSimulador.Domain.Enums;
using TableroSimulador.Domain.Models;
using TableroSimulador.Domain.Services;

namespace TableroSimulador.Tests
{
    public class SimuladorVerificacionFasesTests
    {
        [Fact]
        public void VerificacionParcialDeFases_SoloL1YL2_NoCompletaRegla3YBloqueaRegla4()
        {
            var simulador = new SimuladorTableroElectrico();
            var pasosCompletados = new List<ReglaDeOro>();
            var fasesVerificadas = new List<FaseElectrica>();

            simulador.OnPasoCompletado += regla => pasosCompletados.Add(regla);
            simulador.OnFaseVerificada += res => fasesVerificadas.Add(res.Fase);

            simulador.IniciarSimulacion();
            simulador.AbrirSeccionadorPrincipal();
            simulador.ColocarBloqueoYSeñalizacion();

            // Solo L1 y L2
            ResultadoVerificacionFase rL1 = simulador.VerificarAusenciaTensionEnFase(FaseElectrica.L1);
            ResultadoVerificacionFase rL2 = simulador.VerificarAusenciaTensionEnFase(FaseElectrica.L2);

            Assert.True(rL1.VerificacionValida);
            Assert.True(rL2.VerificacionValida);
            Assert.Equal(2, rL2.FasesVerificadasTotales);
            Assert.Equal(new[] { FaseElectrica.L1, FaseElectrica.L2 }, fasesVerificadas);
            Assert.False(simulador.AusenciaTensionVerificada);
            Assert.DoesNotContain(ReglaDeOro.VerificarAusenciaTension, pasosCompletados);
            Assert.Equal(ReglaDeOro.VerificarAusenciaTension, simulador.ProximaReglaEsperada);

            // Intentar Regla 4 sin verificar L3 -> error de secuencia
            ResultadoAccion intentoRegla4 = simulador.ColocarPuestaATierraYCortocircuito();
            Assert.False(intentoRegla4.Exito);
            Assert.NotNull(intentoRegla4.Infraccion);
            Assert.Equal(TipoInfraccion.AccionFueraDeOrden, intentoRegla4.Infraccion!.Tipo);
            Assert.Contains("2/3", intentoRegla4.Infraccion.Descripcion);
            Assert.False(simulador.PuestaATierraColocada);
            Assert.Equal(90, simulador.PuntajeActual);

            // Ahora verifica L3 -> completa Regla 3 y habilita Regla 4
            ResultadoVerificacionFase rL3 = simulador.VerificarAusenciaTensionEnFase(FaseElectrica.L3);
            Assert.True(rL3.VerificacionValida);
            Assert.Equal(3, rL3.FasesVerificadasTotales);
            Assert.True(simulador.AusenciaTensionVerificada);
            Assert.Contains(ReglaDeOro.VerificarAusenciaTension, pasosCompletados);

            ResultadoAccion regla4Valida = simulador.ColocarPuestaATierraYCortocircuito();
            Assert.True(regla4Valida.Exito);
            Assert.True(simulador.PuestaATierraColocada);
        }

        [Fact]
        public void MedicionConSeccionadorCerrado_InformaPresenciaDeTensionSinAccidenteYSinValidarFase()
        {
            var simulador = new SimuladorTableroElectrico();
            bool accidenteDisparado = false;
            bool faseVerificadaDisparada = false;
            RegistroInfraccion? infraccionEvento = null;

            simulador.OnAccidenteOcurrido += _ => accidenteDisparado = true;
            simulador.OnFaseVerificada += _ => faseVerificadaDisparada = true;
            simulador.OnErrorSecuencia += inf => infraccionEvento = inf;

            simulador.IniciarSimulacion();

            // Seccionador cerrado (Regla 1 NO hecha)
            Assert.False(simulador.SeccionadorAbierto);
            Assert.True(simulador.HayTensionEnBarras);

            ResultadoVerificacionFase resultado = simulador.VerificarAusenciaTensionEnFase(FaseElectrica.L1);

            Assert.True(resultado.HayTension);
            Assert.False(resultado.VerificacionValida);
            Assert.False(resultado.AccionBloqueada);
            Assert.Equal(0, resultado.FasesVerificadasTotales);
            Assert.Contains("Presencia de tensión", resultado.Mensaje);

            Assert.Equal(EstadoSimulacion.EnProgreso, simulador.EstadoActual);
            Assert.False(accidenteDisparado);
            Assert.False(faseVerificadaDisparada);
            Assert.Null(simulador.AccidenteOcurrido);
            Assert.Empty(simulador.FasesVerificadas);
            Assert.False(simulador.AusenciaTensionVerificada);

            Assert.NotNull(infraccionEvento);
            Assert.Equal(TipoInfraccion.MedicionConTensionPresente, infraccionEvento!.Tipo);
            Assert.Equal(90, simulador.PuntajeActual);

            // El operador aún puede recuperarse y completar correctamente las 5 reglas
            Assert.True(simulador.AbrirSeccionadorPrincipal().Exito);
            Assert.True(simulador.ColocarBloqueoYSeñalizacion().Exito);
            Assert.True(simulador.VerificarAusenciaTensionEnFase(FaseElectrica.L1).VerificacionValida);
            Assert.True(simulador.VerificarAusenciaTensionEnFase(FaseElectrica.L2).VerificacionValida);
            Assert.True(simulador.VerificarAusenciaTensionEnFase(FaseElectrica.L3).VerificacionValida);
            Assert.True(simulador.ColocarPuestaATierraYCortocircuito().Exito);
            Assert.True(simulador.DelimitarYSeñalizarZonaTrabajo().Exito);

            Assert.Equal(EstadoSimulacion.CompletadaConExito, simulador.EstadoActual);
            Assert.Equal(90, simulador.PuntajeActual);
        }
    }
}
