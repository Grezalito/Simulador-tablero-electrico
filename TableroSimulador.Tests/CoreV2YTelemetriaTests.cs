using System;
using System.Text.Json;
using TableroSimulador.Domain.Config;
using TableroSimulador.Domain.Enums;
using TableroSimulador.Domain.Models;
using TableroSimulador.Domain.Services;
using TableroSimulador.Tests.Fakes;
using Xunit.Abstractions;

namespace TableroSimulador.Tests
{
    public class CoreV2YTelemetriaTests
    {
        private readonly ITestOutputHelper _output;

        public CoreV2YTelemetriaTests(ITestOutputHelper output)
        {
            _output = output;
        }

        [Fact]
        public void CaminoFelizEstandarEnEvaluacion_CalculaTiemposExactosYDimensionesAl100()
        {
            var reloj = new ProveedorTiempoFalso(new DateTime(2026, 11, 28, 10, 0, 0, DateTimeKind.Utc));
            var config = new ConfiguracionEvaluacion(tiempoObjetivoTotalSegundos: 120.0);
            var simulador = new SimuladorTableroElectrico(
                configuracion: config,
                proveedorTiempo: reloj,
                escenario: ConfiguracionEscenario.Estandar(),
                modo: ModoSimulacion.Evaluacion);

            var metadatos = new MetadatosSesion(
                sesionId: "ses-eval-001",
                nombreOperario: "Lucía Fernández",
                identificadorOperario: "LEG-4021",
                institucionOEmpresa: "Instituto Técnico Eléctrico",
                cohorteOCurso: "Seguridad Industrial 2026",
                modo: ModoSimulacion.Evaluacion,
                escenario: simulador.EscenarioActual.NombreEscenario,
                plataforma: "Desktop",
                versionSimulador: "2.0.0");

            using var registrador = new RegistradorTelemetriaSesion(simulador, metadatos, reloj, config);

            simulador.IniciarSimulacion();
            registrador.IniciarRegistro();

            reloj.Avanzar(TimeSpan.FromSeconds(10));
            Assert.True(simulador.AbrirSeccionadorPrincipal().Exito);

            reloj.Avanzar(TimeSpan.FromSeconds(15));
            Assert.True(simulador.ColocarBloqueoYSeñalizacion().Exito);

            reloj.Avanzar(TimeSpan.FromSeconds(5));
            Assert.True(simulador.VerificarAusenciaTensionEnFase(FaseElectrica.L1).VerificacionValida);
            reloj.Avanzar(TimeSpan.FromSeconds(5));
            Assert.True(simulador.VerificarAusenciaTensionEnFase(FaseElectrica.L2).VerificacionValida);
            reloj.Avanzar(TimeSpan.FromSeconds(10));
            Assert.True(simulador.VerificarAusenciaTensionEnFase(FaseElectrica.L3).VerificacionValida);

            reloj.Avanzar(TimeSpan.FromSeconds(25));
            Assert.True(simulador.ColocarPuestaATierraYCortocircuito().Exito);

            reloj.Avanzar(TimeSpan.FromSeconds(20));
            Assert.True(simulador.DelimitarYSeñalizarZonaTrabajo().Exito);

            ReporteTelemetriaSesion reporte = registrador.GenerarReporte();

            Assert.Equal(EstadoSimulacion.CompletadaConExito, reporte.Evaluacion.EstadoFinal);
            Assert.True(reporte.Evaluacion.EsAprobado);
            Assert.Equal(90.0, reporte.DuracionTotalSegundos);
            Assert.Equal(0, reporte.TotalAyudasSolicitadas);
            Assert.Equal(0, reporte.TotalIntentosAyudaBloqueados);

            Assert.Equal(100.0, reporte.Dimensiones.SeguridadCritica);
            Assert.Equal(100.0, reporte.Dimensiones.DisciplinaSecuencia);
            Assert.Equal(100.0, reporte.Dimensiones.Autonomia);
            Assert.Equal(100.0, reporte.Dimensiones.EficienciaOperativa);

            Assert.Equal(5, reporte.MetricasPorRegla.Count);
            Assert.Equal(10.0, reporte.MetricasPorRegla[0].SegundosParaCompletar);
            Assert.Equal(15.0, reporte.MetricasPorRegla[1].SegundosParaCompletar);
            Assert.Equal(20.0, reporte.MetricasPorRegla[2].SegundosParaCompletar);
            Assert.Equal(25.0, reporte.MetricasPorRegla[3].SegundosParaCompletar);
            Assert.Equal(20.0, reporte.MetricasPorRegla[4].SegundosParaCompletar);
        }

        [Fact]
        public void EficienciaOperativa_DisminuyeProporcionalmenteSiSuperaTiempoObjetivo()
        {
            var reloj = new ProveedorTiempoFalso(new DateTime(2026, 11, 28, 10, 30, 0, DateTimeKind.Utc));
            var config = new ConfiguracionEvaluacion(tiempoObjetivoTotalSegundos: 60.0);
            var simulador = new SimuladorTableroElectrico(config, reloj);
            var metadatos = new MetadatosSesion(sesionId: "ses-lenta-001");

            using var registrador = new RegistradorTelemetriaSesion(simulador, metadatos, reloj, config);
            simulador.IniciarSimulacion();
            registrador.IniciarRegistro();

            reloj.Avanzar(TimeSpan.FromSeconds(30));
            simulador.AbrirSeccionadorPrincipal();
            reloj.Avanzar(TimeSpan.FromSeconds(30));
            simulador.ColocarBloqueoYSeñalizacion();
            reloj.Avanzar(TimeSpan.FromSeconds(20));
            simulador.VerificarAusenciaTensionEnFase(FaseElectrica.L1);
            simulador.VerificarAusenciaTensionEnFase(FaseElectrica.L2);
            simulador.VerificarAusenciaTensionEnFase(FaseElectrica.L3);
            reloj.Avanzar(TimeSpan.FromSeconds(20));
            simulador.ColocarPuestaATierraYCortocircuito();
            reloj.Avanzar(TimeSpan.FromSeconds(20));
            simulador.DelimitarYSeñalizarZonaTrabajo();

            ReporteTelemetriaSesion reporte = registrador.GenerarReporte();

            Assert.Equal(120.0, reporte.DuracionTotalSegundos);
            Assert.Equal(50.0, reporte.Dimensiones.EficienciaOperativa);
        }

        [Fact]
        public void ModoGuiadoVsEvaluacion_GestionaAyudasEImpactaAutonomia()
        {
            var reloj = new ProveedorTiempoFalso(new DateTime(2026, 11, 28, 11, 0, 0, DateTimeKind.Utc));
            var config = new ConfiguracionEvaluacion(penalizacionPorAyuda: 5);

            // Caso A: Modo Guiado concede guías y descuenta autonomía
            var simGuiado = new SimuladorTableroElectrico(
                config,
                reloj,
                ConfiguracionEscenario.Estandar(),
                ModoSimulacion.Guiado);
            var metaGuiado = new MetadatosSesion(sesionId: "ses-guiado", modo: ModoSimulacion.Guiado);

            using var regGuiado = new RegistradorTelemetriaSesion(simGuiado, metaGuiado, reloj, config);
            simGuiado.IniciarSimulacion();
            regGuiado.IniciarRegistro();

            GuiaPaso? guia1 = regGuiado.SolicitarAyuda();
            Assert.NotNull(guia1);
            Assert.Equal(ReglaDeOro.CortarFuentesTension, guia1!.Regla);
            simGuiado.AbrirSeccionadorPrincipal();

            GuiaPaso? guia2 = regGuiado.SolicitarAyuda();
            Assert.NotNull(guia2);
            Assert.Equal(ReglaDeOro.BloquearYSeñalizar, guia2!.Regla);
            simGuiado.ColocarBloqueoYSeñalizacion();

            ReporteTelemetriaSesion repGuiado = regGuiado.GenerarReporte();
            Assert.Equal(2, repGuiado.TotalAyudasSolicitadas);
            Assert.Equal(0, repGuiado.TotalIntentosAyudaBloqueados);
            Assert.Equal(90.0, repGuiado.Dimensiones.Autonomia);
            Assert.Equal(1, repGuiado.MetricasPorRegla[0].AyudasEnRegla);
            Assert.Equal(1, repGuiado.MetricasPorRegla[1].AyudasEnRegla);
            Assert.Contains(repGuiado.LineaDeTiempo, e => e.Tipo == TipoEventoTelemetria.AyudaSolicitada);

            // Caso B: Modo Evaluación bloquea ayuda y registra AyudaBloqueada
            var simEval = new SimuladorTableroElectrico(
                config,
                reloj,
                ConfiguracionEscenario.Estandar(),
                ModoSimulacion.Evaluacion);
            var metaEval = new MetadatosSesion(sesionId: "ses-eval-ayuda", modo: ModoSimulacion.Evaluacion);

            using var regEval = new RegistradorTelemetriaSesion(simEval, metaEval, reloj, config);
            simEval.IniciarSimulacion();
            regEval.IniciarRegistro();

            GuiaPaso? guiaBloqueada = regEval.SolicitarAyuda();
            Assert.Null(guiaBloqueada);

            ReporteTelemetriaSesion repEval = regEval.GenerarReporte();
            Assert.Equal(0, repEval.TotalAyudasSolicitadas);
            Assert.Equal(1, repEval.TotalIntentosAyudaBloqueados);
            Assert.Equal(95.0, repEval.Dimensiones.Autonomia);
            Assert.Contains(repEval.LineaDeTiempo, e => e.Tipo == TipoEventoTelemetria.AyudaBloqueada);
        }

        [Fact]
        public void FallaRetornoEnL2_DetectaTensionSinInfraccionYReportarDetieneYAprueba()
        {
            var reloj = new ProveedorTiempoFalso(new DateTime(2026, 11, 28, 12, 0, 0, DateTimeKind.Utc));
            var escenario = ConfiguracionEscenario.FallaRetornoEnFase(FaseElectrica.L2);
            var simulador = new SimuladorTableroElectrico(
                proveedorTiempo: reloj,
                escenario: escenario,
                modo: ModoSimulacion.Evaluacion);

            ResultadoVerificacionFase? eventoFalla = null;
            string? eventoReporte = null;
            ResultadoEvaluacion? eventoFin = null;

            simulador.OnTensionDetectadaEnFalla += res => eventoFalla = res;
            simulador.OnCondicionInseguraReportada += msg => eventoReporte = msg;
            simulador.OnSimulacionFinalizada += eval => eventoFin = eval;

            var metadatos = new MetadatosSesion(
                sesionId: "ses-falla-ok",
                escenario: escenario.NombreEscenario);

            using var registrador = new RegistradorTelemetriaSesion(simulador, metadatos, reloj);
            simulador.IniciarSimulacion();
            registrador.IniciarRegistro();

            reloj.Avanzar(TimeSpan.FromSeconds(5));
            Assert.True(simulador.AbrirSeccionadorPrincipal().Exito);
            Assert.True(simulador.HayTensionEnBarras);

            reloj.Avanzar(TimeSpan.FromSeconds(5));
            Assert.True(simulador.ColocarBloqueoYSeñalizacion().Exito);

            // Reportar antes de medir debe generar infracción sin detener
            ResultadoAccion reportePrematuro = registrador.ReportarCondicionInsegura("Sospecha sin medir");
            Assert.False(reportePrematuro.Exito);
            Assert.NotNull(reportePrematuro.Infraccion);
            Assert.Equal(TipoInfraccion.AccionFueraDeOrden, reportePrematuro.Infraccion!.Tipo);
            Assert.Equal(EstadoSimulacion.EnProgreso, simulador.EstadoActual);

            reloj.Avanzar(TimeSpan.FromSeconds(4));
            ResultadoVerificacionFase medL1 = simulador.VerificarAusenciaTensionEnFase(FaseElectrica.L1);
            Assert.False(medL1.HayTension);
            Assert.True(medL1.VerificacionValida);
            Assert.False(simulador.CondicionInseguraDetectada);

            reloj.Avanzar(TimeSpan.FromSeconds(4));
            ResultadoVerificacionFase medL2 = simulador.VerificarAusenciaTensionEnFase(FaseElectrica.L2);
            Assert.True(medL2.HayTension);
            Assert.False(medL2.VerificacionValida);
            Assert.Null(medL2.Infraccion);
            Assert.True(simulador.CondicionInseguraDetectada);
            Assert.NotNull(eventoFalla);
            Assert.Equal(90, simulador.PuntajeActual); // Solo la infracción del reporte prematuro

            reloj.Avanzar(TimeSpan.FromSeconds(3));
            ResultadoAccion detencion = registrador.ReportarCondicionInsegura("Retorno de tensión en L2 detectado con multímetro");
            Assert.True(detencion.Exito);
            Assert.Equal(EstadoSimulacion.DetenidaPorCondicionInsegura, simulador.EstadoActual);
            Assert.NotNull(eventoReporte);
            Assert.NotNull(eventoFin);
            Assert.True(eventoFin!.EsAprobado);

            ReporteTelemetriaSesion reporte = registrador.GenerarReporte();
            Assert.Equal(100.0, reporte.Dimensiones.SeguridadCritica);
            Assert.Contains(reporte.LineaDeTiempo, e => e.Tipo == TipoEventoTelemetria.TensionDetectadaEnFalla);
            Assert.Contains(reporte.LineaDeTiempo, e => e.Tipo == TipoEventoTelemetria.CondicionInseguraReportada);
            Assert.True(simulador.AbrirSeccionadorPrincipal().AccionBloqueada);
        }

        [Fact]
        public void FallaRetornoEnL2_IgnorarAlertaYPonerATierraOTocarBarras_CausaAccidenteFatal()
        {
            // Subcaso A: Colocar puesta a tierra con retorno vivo en L2 -> arco eléctrico fatal
            var relojA = new ProveedorTiempoFalso(new DateTime(2026, 11, 28, 13, 0, 0, DateTimeKind.Utc));
            var simTierra = new SimuladorTableroElectrico(
                proveedorTiempo: relojA,
                escenario: ConfiguracionEscenario.FallaRetornoEnFase(FaseElectrica.L2));
            using var regTierra = new RegistradorTelemetriaSesion(
                simTierra,
                new MetadatosSesion(sesionId: "ses-arco-tierra"),
                relojA);

            simTierra.IniciarSimulacion();
            regTierra.IniciarRegistro();
            simTierra.AbrirSeccionadorPrincipal();
            simTierra.ColocarBloqueoYSeñalizacion();
            simTierra.VerificarAusenciaTensionEnFase(FaseElectrica.L1);
            simTierra.VerificarAusenciaTensionEnFase(FaseElectrica.L2);

            ResultadoAccion resTierra = simTierra.ColocarPuestaATierraYCortocircuito();
            Assert.False(resTierra.Exito);
            Assert.NotNull(resTierra.Accidente);
            Assert.Equal(TipoAccidente.ElectrocucionOArcoElectrico, resTierra.Accidente!.Tipo);
            Assert.Equal(EstadoSimulacion.FallidaPorAccidente, simTierra.EstadoActual);
            Assert.Equal(0, simTierra.PuntajeActual);

            ReporteTelemetriaSesion repTierra = regTierra.GenerarReporte();
            Assert.Equal(0.0, repTierra.Dimensiones.SeguridadCritica);
            Assert.Equal(0.0, repTierra.Dimensiones.EficienciaOperativa);
            Assert.False(repTierra.Evaluacion.EsAprobado);

            // Subcaso B: Tocar barras ignorando retorno en L2 -> accidente fatal
            var relojB = new ProveedorTiempoFalso(new DateTime(2026, 11, 28, 13, 15, 0, DateTimeKind.Utc));
            var simBarras = new SimuladorTableroElectrico(
                proveedorTiempo: relojB,
                escenario: ConfiguracionEscenario.FallaRetornoEnFase(FaseElectrica.L2));
            using var regBarras = new RegistradorTelemetriaSesion(
                simBarras,
                new MetadatosSesion(sesionId: "ses-arco-barras"),
                relojB);

            simBarras.IniciarSimulacion();
            regBarras.IniciarRegistro();
            simBarras.AbrirSeccionadorPrincipal();
            simBarras.ColocarBloqueoYSeñalizacion();
            simBarras.VerificarAusenciaTensionEnFase(FaseElectrica.L2);

            ResultadoAccion resBarras = simBarras.InteractuarConBarras();
            Assert.False(resBarras.Exito);
            Assert.NotNull(resBarras.Accidente);
            Assert.Equal(EstadoSimulacion.FallidaPorAccidente, simBarras.EstadoActual);
            Assert.Equal(0, simBarras.PuntajeActual);
            Assert.Equal(0.0, regBarras.GenerarReporte().Dimensiones.SeguridadCritica);
        }

        [Fact]
        public void SerializadorTelemetriaJson_GeneraJsonRfc8259ValidoConCaracteresEspecialesYClavesEsperadas()
        {
            var reloj = new ProveedorTiempoFalso(new DateTime(2026, 11, 28, 14, 0, 0, DateTimeKind.Utc));
            var escenario = ConfiguracionEscenario.Estandar();
            var simulador = new SimuladorTableroElectrico(
                proveedorTiempo: reloj,
                escenario: escenario,
                modo: ModoSimulacion.Guiado);

            var metadatos = new MetadatosSesion(
                sesionId: "ses-json-20261128-001",
                nombreOperario: "José \"Pepe\" Núñez \\ Área Sur",
                identificadorOperario: "OP-9910",
                institucionOEmpresa: "Centro Formación Eléctrica Ñandú",
                cohorteOCurso: "Cohorte 2026-B",
                modo: ModoSimulacion.Guiado,
                escenario: escenario.NombreEscenario,
                plataforma: "Desktop",
                versionSimulador: "2.0.0");

            using var registrador = new RegistradorTelemetriaSesion(simulador, metadatos, reloj);
            simulador.IniciarSimulacion();
            registrador.IniciarRegistro();

            reloj.Avanzar(TimeSpan.FromSeconds(4));
            registrador.SolicitarAyuda();
            reloj.Avanzar(TimeSpan.FromSeconds(6));
            simulador.AbrirSeccionadorPrincipal();

            reloj.Avanzar(TimeSpan.FromSeconds(5));
            simulador.ColocarBloqueoYSeñalizacion();

            // Error repetido intencional para validar array de infracciones en el JSON
            reloj.Avanzar(TimeSpan.FromSeconds(2));
            simulador.ColocarBloqueoYSeñalizacion();

            reloj.Avanzar(TimeSpan.FromSeconds(5));
            simulador.VerificarAusenciaTensionEnFase(FaseElectrica.L1);
            reloj.Avanzar(TimeSpan.FromSeconds(4));
            simulador.VerificarAusenciaTensionEnFase(FaseElectrica.L2);
            reloj.Avanzar(TimeSpan.FromSeconds(4));
            simulador.VerificarAusenciaTensionEnFase(FaseElectrica.L3);

            reloj.Avanzar(TimeSpan.FromSeconds(12));
            simulador.ColocarPuestaATierraYCortocircuito();

            reloj.Avanzar(TimeSpan.FromSeconds(8));
            simulador.DelimitarYSeñalizarZonaTrabajo();

            ReporteTelemetriaSesion reporte = registrador.GenerarReporte();
            string jsonIndentado = SerializadorTelemetriaJson.Serializar(reporte, indentado: true);
            string jsonCompacto = SerializadorTelemetriaJson.Serializar(reporte, indentado: false);

            _output.WriteLine("=== JSON TELEMETRIA REAL ===");
            _output.WriteLine(jsonIndentado);
            _output.WriteLine("=== FIN JSON TELEMETRIA ===");

            Assert.DoesNotContain("\n", jsonCompacto);

            using JsonDocument doc = JsonDocument.Parse(jsonIndentado);
            JsonElement root = doc.RootElement;

            Assert.Equal("1.0", root.GetProperty("schemaVersion").GetString());

            JsonElement metaEl = root.GetProperty("metadatos");
            Assert.Equal("ses-json-20261128-001", metaEl.GetProperty("sesionId").GetString());
            Assert.Equal("José \"Pepe\" Núñez \\ Área Sur", metaEl.GetProperty("nombreOperario").GetString());
            Assert.Equal("Centro Formación Eléctrica Ñandú", metaEl.GetProperty("institucionOEmpresa").GetString());

            JsonElement resumenEl = root.GetProperty("resumen");
            Assert.Equal("CompletadaConExito", resumenEl.GetProperty("estadoFinal").GetString());
            Assert.True(resumenEl.GetProperty("esAprobado").GetBoolean());
            Assert.Equal(95, resumenEl.GetProperty("puntajeFinal").GetInt32());
            Assert.Equal(50.0, resumenEl.GetProperty("duracionTotalSegundos").GetDouble());

            JsonElement dimEl = root.GetProperty("dimensiones");
            Assert.Equal(100.0, dimEl.GetProperty("seguridadCritica").GetDouble());
            Assert.Equal(95.0, dimEl.GetProperty("disciplinaSecuencia").GetDouble());
            Assert.Equal(95.0, dimEl.GetProperty("autonomia").GetDouble());
            Assert.Equal(100.0, dimEl.GetProperty("eficienciaOperativa").GetDouble());

            Assert.Equal(5, root.GetProperty("metricasPorRegla").GetArrayLength());
            Assert.Equal(1, root.GetProperty("infracciones").GetArrayLength());
            Assert.Equal(JsonValueKind.Null, root.GetProperty("accidente").ValueKind);
            Assert.True(root.GetProperty("lineaDeTiempo").GetArrayLength() >= 10);
        }

        [Fact]
        public void Dispose_DesuscribeEventosYDejaDeRegistrarActividadPosterior()
        {
            var reloj = new ProveedorTiempoFalso(new DateTime(2026, 11, 28, 15, 0, 0, DateTimeKind.Utc));
            var simulador = new SimuladorTableroElectrico(proveedorTiempo: reloj);
            var registrador = new RegistradorTelemetriaSesion(
                simulador,
                new MetadatosSesion(sesionId: "ses-dispose"),
                reloj);

            simulador.IniciarSimulacion();
            registrador.IniciarRegistro();

            reloj.Avanzar(TimeSpan.FromSeconds(5));
            simulador.AbrirSeccionadorPrincipal();

            ReporteTelemetriaSesion reportePrevio = registrador.GenerarReporte();
            int eventosPrevios = reportePrevio.LineaDeTiempo.Count;

            registrador.Dispose();
            registrador.Dispose(); // Idempotente

            reloj.Avanzar(TimeSpan.FromSeconds(5));
            simulador.ColocarBloqueoYSeñalizacion();

            // Luego de Dispose() las operaciones de lectura/generación lanzan ObjectDisposedException
            Assert.Throws<ObjectDisposedException>(() => registrador.GenerarReporte());
            Assert.Throws<ObjectDisposedException>(() => registrador.SolicitarAyuda());

            // El snapshot previo permanece intacto y no creció por eventos posteriores
            Assert.Equal(eventosPrevios, reportePrevio.LineaDeTiempo.Count);
        }
    }
}
