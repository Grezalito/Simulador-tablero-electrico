#nullable enable
using System;
using System.Text.Json;
using TableroSimulador.Domain.Enums;
using TableroSimulador.Domain.Interfaces;
using TableroSimulador.Domain.Models;
using TableroSimulador.Domain.Monofasico220V;
using TableroSimulador.Domain.Services;
using Xunit;

namespace TableroSimulador.Tests
{
    public sealed class Monofasico220VTests
    {
        private sealed class RelojSimulado : IProveedorTiempo
        {
            public DateTime UtcNow { get; private set; } = new DateTime(2026, 11, 28, 12, 0, 0, DateTimeKind.Utc);

            public void AvanzarSegundos(double segundos)
            {
                UtcNow = UtcNow.AddSeconds(segundos);
            }
        }

        [Fact]
        public void Topologia_21Bornes_ExistenYBarraPEEsTierra0V()
        {
            MotorTableroMonofasico motor = new MotorTableroMonofasico(new RelojSimulado());
            motor.IniciarSesion(EscenarioMonofasico220V.Practica1_InspeccionYProtecciones);

            Assert.Equal(21, Enum.GetValues(typeof(BorneMonofasicoId)).Length);
            EstadoElectricoBorne pe = motor.ObtenerEstadoBorne(BorneMonofasicoId.BarraPE);
            Assert.True(pe.EsTierra);
            Assert.False(pe.TieneFase);
            Assert.False(pe.TieneNeutro);
            Assert.Equal(0.0, pe.PotencialRespectoTierra);
            Assert.False(pe.EstaFlotante);
        }

        [Fact]
        public void PropagacionElectrica_TableroSanoTodoArriba_EnergizaC1C2C3A220V()
        {
            MotorTableroMonofasico motor = new MotorTableroMonofasico(new RelojSimulado());
            motor.IniciarSesion(EscenarioMonofasico220V.Practica1_InspeccionYProtecciones);

            Assert.True(motor.CargaC1Activa);
            Assert.True(motor.CargaC2Activa);
            Assert.True(motor.CargaC3Activa);
            Assert.Equal(220.0, motor.ObtenerEstadoBorne(BorneMonofasicoId.PiaC1_SalidaL).PotencialRespectoTierra);
            Assert.Equal(220.0, motor.ObtenerEstadoBorne(BorneMonofasicoId.PiaC2_SalidaL).PotencialRespectoTierra);
            Assert.Equal(220.0, motor.ObtenerEstadoBorne(BorneMonofasicoId.PiaC3_SalidaL).PotencialRespectoTierra);
            Assert.True(motor.ObtenerEstadoBorne(BorneMonofasicoId.PiaC1_SalidaN).TieneNeutro);
        }

        [Fact]
        public void PropagacionElectrica_CortePiaGeneral_DesenergizaDiferencialYCircuitosSeccionales()
        {
            MotorTableroMonofasico motor = new MotorTableroMonofasico(new RelojSimulado());
            motor.IniciarSesion(EscenarioMonofasico220V.Practica1_InspeccionYProtecciones);

            motor.CambiarEstadoLlave(ModuloTablero220V.PiaGeneral, EstadoLlave220V.Abajo);

            Assert.True(motor.ObtenerEstadoBorne(BorneMonofasicoId.PiaGeneral_EntradaL).TieneFase);
            Assert.False(motor.ObtenerEstadoBorne(BorneMonofasicoId.PiaGeneral_SalidaL).TieneFase);
            Assert.False(motor.ObtenerEstadoBorne(BorneMonofasicoId.Diferencial_EntradaL).TieneFase);
            Assert.False(motor.ObtenerEstadoBorne(BorneMonofasicoId.PiaC1_EntradaL).TieneFase);
            Assert.False(motor.CargaC1Activa);
            Assert.False(motor.CargaC2Activa);
            Assert.False(motor.CargaC3Activa);
        }

        [Fact]
        public void PropagacionElectrica_CorteDiferencial_Mantiene220VEnEntradaDiferencialY0VAguasAbajo()
        {
            MotorTableroMonofasico motor = new MotorTableroMonofasico(new RelojSimulado());
            motor.IniciarSesion(EscenarioMonofasico220V.Practica1_InspeccionYProtecciones);

            motor.CambiarEstadoLlave(ModuloTablero220V.Diferencial, EstadoLlave220V.Abajo);

            Assert.Equal(220.0, motor.ObtenerEstadoBorne(BorneMonofasicoId.Diferencial_EntradaL).PotencialRespectoTierra);
            Assert.Equal(0.0, motor.ObtenerEstadoBorne(BorneMonofasicoId.Diferencial_SalidaL).PotencialRespectoTierra);
            Assert.Equal(0.0, motor.ObtenerEstadoBorne(BorneMonofasicoId.PiaC1_EntradaL).PotencialRespectoTierra);
            Assert.False(motor.CargaC1Activa);
            Assert.False(motor.CargaC2Activa);
            Assert.False(motor.CargaC3Activa);
        }

        [Fact]
        public void BotonTestDiferencial_ConTension220V_DisparaDiferencialACorte()
        {
            MotorTableroMonofasico motor = new MotorTableroMonofasico(new RelojSimulado());
            motor.IniciarSesion(EscenarioMonofasico220V.Practica1_InspeccionYProtecciones);

            bool disparo = motor.PresionarBotonTestDiferencial();

            Assert.True(disparo);
            Assert.Equal(EstadoLlave220V.Disparada, motor.ObtenerEstadoLlave(ModuloTablero220V.Diferencial));
            Assert.True(motor.ProboBotonTestDiferencial);
            Assert.False(motor.CargaC1Activa);
        }

        [Fact]
        public void BotonTestDiferencial_SinTensionAguasArriba_NoDisparaDiferencial()
        {
            MotorTableroMonofasico motor = new MotorTableroMonofasico(new RelojSimulado());
            motor.IniciarSesion(EscenarioMonofasico220V.Practica1_InspeccionYProtecciones);

            motor.CambiarEstadoLlave(ModuloTablero220V.PiaGeneral, EstadoLlave220V.Abajo);
            bool disparo = motor.PresionarBotonTestDiferencial();

            Assert.False(disparo);
            Assert.Equal(EstadoLlave220V.Arriba, motor.ObtenerEstadoLlave(ModuloTablero220V.Diferencial));
            Assert.False(motor.ProboBotonTestDiferencial);
        }

        [Fact]
        public void EscenarioFugaTierraC2_ArrancaConDiferencialDisparadoYSeccionalesArriba()
        {
            MotorTableroMonofasico motor = new MotorTableroMonofasico(new RelojSimulado());
            motor.IniciarSesion(EscenarioMonofasico220V.Practica2_FugaTierraC2);

            Assert.Equal(EstadoLlave220V.Arriba, motor.ObtenerEstadoLlave(ModuloTablero220V.PiaGeneral));
            Assert.Equal(EstadoLlave220V.Disparada, motor.ObtenerEstadoLlave(ModuloTablero220V.Diferencial));
            Assert.Equal(EstadoLlave220V.Arriba, motor.ObtenerEstadoLlave(ModuloTablero220V.PiaC1Iluminacion));
            Assert.Equal(EstadoLlave220V.Arriba, motor.ObtenerEstadoLlave(ModuloTablero220V.PiaC2Tomas));
            Assert.Equal(EstadoLlave220V.Arriba, motor.ObtenerEstadoLlave(ModuloTablero220V.PiaC3Taller));
            Assert.False(motor.CargaC1Activa);
        }

        [Fact]
        public void FugaTierraC2_IntentarSubirDiferencialConC2Arriba_DisparaInstantaneamenteYRegistraInfraccionDescarte()
        {
            MotorTableroMonofasico motor = new MotorTableroMonofasico(new RelojSimulado());
            motor.IniciarSesion(EscenarioMonofasico220V.Practica2_FugaTierraC2);

            bool disparo = motor.CambiarEstadoLlave(ModuloTablero220V.Diferencial, EstadoLlave220V.Arriba);

            Assert.True(disparo);
            Assert.Equal(EstadoLlave220V.Disparada, motor.ObtenerEstadoLlave(ModuloTablero220V.Diferencial));
            Assert.Equal(1, motor.IntentosRearmeSinDescarte);
            Assert.False(motor.CargaC1Activa);
        }

        [Fact]
        public void FugaTierraC2_MetodoDescarte_BajarSeccionalesRearmarDiferencialYSubirC1YC3_MantieneServicioEstable()
        {
            MotorTableroMonofasico motor = new MotorTableroMonofasico(new RelojSimulado());
            motor.IniciarSesion(EscenarioMonofasico220V.Practica2_FugaTierraC2);

            motor.CambiarEstadoLlave(ModuloTablero220V.PiaC1Iluminacion, EstadoLlave220V.Abajo);
            motor.CambiarEstadoLlave(ModuloTablero220V.PiaC2Tomas, EstadoLlave220V.Abajo);
            motor.CambiarEstadoLlave(ModuloTablero220V.PiaC3Taller, EstadoLlave220V.Abajo);

            bool disparoRearme = motor.CambiarEstadoLlave(ModuloTablero220V.Diferencial, EstadoLlave220V.Arriba);
            Assert.False(disparoRearme);
            Assert.True(motor.AplicoMetodoDescarte);

            Assert.False(motor.CambiarEstadoLlave(ModuloTablero220V.PiaC1Iluminacion, EstadoLlave220V.Arriba));
            Assert.False(motor.CambiarEstadoLlave(ModuloTablero220V.PiaC3Taller, EstadoLlave220V.Arriba));

            Assert.True(motor.CargaC1Activa);
            Assert.False(motor.CargaC2Activa);
            Assert.True(motor.CargaC3Activa);
        }

        [Fact]
        public void FugaTierraC2_SubirC2TrasRearme_VuelveADispararDiferencial()
        {
            MotorTableroMonofasico motor = new MotorTableroMonofasico(new RelojSimulado());
            motor.IniciarSesion(EscenarioMonofasico220V.Practica2_FugaTierraC2);

            motor.CambiarEstadoLlave(ModuloTablero220V.PiaC2Tomas, EstadoLlave220V.Abajo);
            motor.CambiarEstadoLlave(ModuloTablero220V.Diferencial, EstadoLlave220V.Arriba);
            Assert.Equal(EstadoLlave220V.Arriba, motor.ObtenerEstadoLlave(ModuloTablero220V.Diferencial));

            bool disparo = motor.CambiarEstadoLlave(ModuloTablero220V.PiaC2Tomas, EstadoLlave220V.Arriba);

            Assert.True(disparo);
            Assert.Equal(EstadoLlave220V.Disparada, motor.ObtenerEstadoLlave(ModuloTablero220V.Diferencial));
            Assert.False(motor.CargaC1Activa);
            Assert.False(motor.CargaC3Activa);
        }

        [Fact]
        public void Multimetro_ModoVoltajeAC_MideLN220V_LPE220V_NPE0V_YBorneAbiertoFlotante()
        {
            MotorTableroMonofasico motor = new MotorTableroMonofasico(new RelojSimulado());
            motor.IniciarSesion(EscenarioMonofasico220V.Practica1_InspeccionYProtecciones);
            motor.SeleccionarModoMultimetro(ModoMultimetro.VoltajeAC);

            ResultadoMedicion ln = motor.Medir(BorneMonofasicoId.PiaGeneral_EntradaN, BorneMonofasicoId.PiaGeneral_EntradaL);
            Assert.Equal(220.0, ln.VoltajeMedido);
            Assert.Equal("220 V~", ln.TextoDisplay);
            Assert.False(ln.BorneFlotante);

            ResultadoMedicion lpe = motor.Medir(BorneMonofasicoId.BarraPE, BorneMonofasicoId.PiaC1_SalidaL);
            Assert.Equal(220.0, lpe.VoltajeMedido);
            Assert.Equal("220 V~", lpe.TextoDisplay);

            ResultadoMedicion npe = motor.Medir(BorneMonofasicoId.BarraPE, BorneMonofasicoId.PiaGeneral_EntradaN);
            Assert.Equal(0.0, npe.VoltajeMedido);
            Assert.Equal("0 V~", npe.TextoDisplay);
            Assert.False(npe.BorneFlotante);

            motor.CambiarEstadoLlave(ModuloTablero220V.PiaC3Taller, EstadoLlave220V.Abajo);
            ResultadoMedicion flotante = motor.Medir(BorneMonofasicoId.BarraPE, BorneMonofasicoId.PiaC3_SalidaL);
            Assert.Equal(0.0, flotante.VoltajeMedido);
            Assert.True(flotante.BorneFlotante);
        }

        [Fact]
        public void Multimetro_ModoContinuidad_SinTension_MideCaminoCerradoBeepYCircuitoAbiertoOL()
        {
            MotorTableroMonofasico motor = new MotorTableroMonofasico(new RelojSimulado());
            motor.IniciarSesion(EscenarioMonofasico220V.Practica1_InspeccionYProtecciones);

            // Cortar general para trabajar sin tensión
            motor.CambiarEstadoLlave(ModuloTablero220V.PiaGeneral, EstadoLlave220V.Abajo);
            motor.SeleccionarModoMultimetro(ModoMultimetro.Continuidad);

            // C1 arriba y sana: continuidad cerrada entre Entrada L y Salida L
            ResultadoMedicion cerrado = motor.Medir(BorneMonofasicoId.PiaC1_EntradaL, BorneMonofasicoId.PiaC1_SalidaL);
            Assert.True(cerrado.TieneContinuidad);
            Assert.True(cerrado.SuenaBeep);
            Assert.Equal(0.2, cerrado.ResistenciaOhms);
            Assert.Equal("0.2 Ω · BEEP", cerrado.TextoDisplay);

            // C1 abajo: circuito abierto OL
            motor.CambiarEstadoLlave(ModuloTablero220V.PiaC1Iluminacion, EstadoLlave220V.Abajo);
            ResultadoMedicion abierto = motor.Medir(BorneMonofasicoId.PiaC1_EntradaL, BorneMonofasicoId.PiaC1_SalidaL);
            Assert.False(abierto.TieneContinuidad);
            Assert.False(abierto.SuenaBeep);
            Assert.Null(abierto.ResistenciaOhms);
            Assert.Equal("OL", abierto.TextoDisplay);
        }

        [Fact]
        public void Multimetro_ModoContinuidad_Con220VEnVivo_QuemaFusibleMuestraFuseErrYPermiteReemplazo()
        {
            MotorTableroMonofasico motor = new MotorTableroMonofasico(new RelojSimulado());
            motor.IniciarSesion(EscenarioMonofasico220V.Practica1_InspeccionYProtecciones);
            motor.SeleccionarModoMultimetro(ModoMultimetro.Continuidad);

            bool eventoFusible = false;
            motor.OnFusibleQuemado += delegate { eventoFusible = true; };

            ResultadoMedicion med = motor.Medir(BorneMonofasicoId.PiaGeneral_EntradaN, BorneMonofasicoId.PiaGeneral_EntradaL);

            Assert.True(eventoFusible);
            Assert.True(med.FusibleQuemadoEnEstaMedicion);
            Assert.True(motor.Multimetro.FusibleQuemado);
            Assert.Equal("FUSE ERR", med.TextoDisplay);

            // Mientras esté quemado, incluso cambiando a VoltajeAC devuelve FUSE ERR
            motor.SeleccionarModoMultimetro(ModoMultimetro.VoltajeAC);
            ResultadoMedicion bloqueada = motor.Medir(BorneMonofasicoId.PiaGeneral_EntradaN, BorneMonofasicoId.PiaGeneral_EntradaL);
            Assert.Equal("FUSE ERR", bloqueada.TextoDisplay);

            // Reemplazar fusible habilita nuevamente el tester
            Assert.True(motor.ReemplazarFusibleMultimetro());
            Assert.False(motor.Multimetro.FusibleQuemado);
            ResultadoMedicion restaurada = motor.Medir(BorneMonofasicoId.PiaGeneral_EntradaN, BorneMonofasicoId.PiaGeneral_EntradaL);
            Assert.Equal("220 V~", restaurada.TextoDisplay);
        }

        [Fact]
        public void EscenarioTermicaC1Danada_EntradaC1Tiene220VYSalidaC1Tiene0VConLuzApagada()
        {
            MotorTableroMonofasico motor = new MotorTableroMonofasico(new RelojSimulado());
            motor.IniciarSesion(EscenarioMonofasico220V.Practica3_TermicaC1Danada);

            Assert.Equal(EstadoLlave220V.Arriba, motor.ObtenerEstadoLlave(ModuloTablero220V.PiaC1Iluminacion));
            Assert.Equal(220.0, motor.ObtenerEstadoBorne(BorneMonofasicoId.PiaC1_EntradaL).PotencialRespectoTierra);
            Assert.Equal(0.0, motor.ObtenerEstadoBorne(BorneMonofasicoId.PiaC1_SalidaL).PotencialRespectoTierra);
            Assert.False(motor.CargaC1Activa);
            Assert.True(motor.CargaC2Activa);
            Assert.True(motor.CargaC3Activa);
        }

        [Fact]
        public void TermicaC1Danada_ContinuidadSinTensionConLlaveArriba_DaCircuitoAbiertoOL()
        {
            MotorTableroMonofasico motor = new MotorTableroMonofasico(new RelojSimulado());
            motor.IniciarSesion(EscenarioMonofasico220V.Practica3_TermicaC1Danada);

            motor.CambiarEstadoLlave(ModuloTablero220V.PiaGeneral, EstadoLlave220V.Abajo);
            motor.SeleccionarModoMultimetro(ModoMultimetro.Continuidad);

            // Aunque C1 está Arriba, su contacto interno L está dañado -> OL
            ResultadoMedicion faseC1 = motor.Medir(BorneMonofasicoId.PiaC1_EntradaL, BorneMonofasicoId.PiaC1_SalidaL);
            Assert.False(faseC1.TieneContinuidad);
            Assert.Equal("OL", faseC1.TextoDisplay);
            Assert.True(motor.DiagnosticoC1ConTester);
        }

        [Fact]
        public void Intervencion_ReemplazarModuloConTensionEnEntrada_DisparaAccidenteElectrocucionYReprueba()
        {
            MotorTableroMonofasico motor = new MotorTableroMonofasico(new RelojSimulado());
            motor.IniciarSesion(EscenarioMonofasico220V.Practica3_TermicaC1Danada);

            bool eventoAccidente = false;
            motor.OnAccidenteElectrico += delegate { eventoAccidente = true; };

            ResultadoIntervencion220V res = motor.ReemplazarModulo(ModuloTablero220V.PiaC1Iluminacion);

            Assert.True(eventoAccidente);
            Assert.True(res.OcurrioAccidenteFatal);
            Assert.False(res.Exito);
            Assert.False(motor.SesionActiva);
            Assert.NotNull(motor.UltimoResultado);
            Assert.False(motor.UltimoResultado!.EsAprobado);
            Assert.Equal(0, motor.UltimoResultado.PuntajeFinal);
            Assert.Equal(0.0, motor.UltimoResultado.Dimensiones220V.SeguridadCritica);
        }

        [Fact]
        public void Intervencion_ReemplazarModuloSinTensionPeroSinVerificar0V_RegistraInfraccionGraveSeguridad()
        {
            MotorTableroMonofasico motor = new MotorTableroMonofasico(new RelojSimulado());
            motor.IniciarSesion(EscenarioMonofasico220V.Practica3_TermicaC1Danada);

            // Corta PIA General, pero NO verifica 0 V con multímetro antes de reemplazar
            motor.CambiarEstadoLlave(ModuloTablero220V.PiaGeneral, EstadoLlave220V.Abajo);
            ResultadoIntervencion220V res = motor.ReemplazarModulo(ModuloTablero220V.PiaC1Iluminacion);

            Assert.False(res.OcurrioAccidenteFatal);
            Assert.True(res.InfraccionSinVerificarCeroVolts);
            Assert.True(res.FallaReparada);
            Assert.Equal(1, motor.VecesIntervencionSinVerificarCeroVolts);
            Assert.True(motor.SesionActiva);

            motor.CambiarEstadoLlave(ModuloTablero220V.PiaGeneral, EstadoLlave220V.Arriba);
            ResultadoEvaluacion220V eval = motor.EmitirDictamen(DictamenTecnico220V.TermicaC1DanadaReemplazadaConCorteSeguro);
            Assert.True(eval.Dimensiones220V.SeguridadCritica < 60.0);
            Assert.False(eval.EsAprobado);
        }

        [Fact]
        public void Intervencion_ReemplazarTermicaC1TrasCorteYVerificacion0V_ReparaFallaYRestituyeCargaC1()
        {
            RelojSimulado reloj = new RelojSimulado();
            MotorTableroMonofasico motor = new MotorTableroMonofasico(reloj);
            motor.IniciarSesion(EscenarioMonofasico220V.Practica3_TermicaC1Danada);

            // 1. Diagnosticar C1 con tester (220 V entrada / 0 V salida)
            motor.SeleccionarModoMultimetro(ModoMultimetro.VoltajeAC);
            Assert.Equal(220.0, motor.Medir(BorneMonofasicoId.BarraPE, BorneMonofasicoId.PiaC1_EntradaL).VoltajeMedido);
            Assert.Equal(0.0, motor.Medir(BorneMonofasicoId.BarraPE, BorneMonofasicoId.PiaC1_SalidaL).VoltajeMedido);
            Assert.True(motor.DiagnosticoC1ConTester);

            // 2. Cortar PIA General y verificar 0 V en Entrada L de C1
            motor.CambiarEstadoLlave(ModuloTablero220V.PiaGeneral, EstadoLlave220V.Abajo);
            Assert.Equal(0.0, motor.Medir(BorneMonofasicoId.BarraPE, BorneMonofasicoId.PiaC1_EntradaL).VoltajeMedido);

            // 3. Reemplazar PIA C1 con seguridad
            ResultadoIntervencion220V intervencion = motor.ReemplazarModulo(ModuloTablero220V.PiaC1Iluminacion);
            Assert.True(intervencion.Exito);
            Assert.False(intervencion.OcurrioAccidenteFatal);
            Assert.False(intervencion.InfraccionSinVerificarCeroVolts);
            Assert.True(intervencion.FallaReparada);

            // 4. Rearmar y verificar las 3 cargas encendidas
            motor.CambiarEstadoLlave(ModuloTablero220V.PiaGeneral, EstadoLlave220V.Arriba);
            Assert.True(motor.CargaC1Activa);
            Assert.True(motor.CargaC2Activa);
            Assert.True(motor.CargaC3Activa);

            reloj.AvanzarSegundos(42.0);
            ResultadoEvaluacion220V eval = motor.EmitirDictamen(DictamenTecnico220V.TermicaC1DanadaReemplazadaConCorteSeguro);
            Assert.True(eval.EsAprobado);
            Assert.Equal(100, eval.PuntajeFinal);
        }

        [Fact]
        public void Intervencion_ReemplazarModuloSano_PenalizaCambiapiezasEnCriterioDiagnostico()
        {
            MotorTableroMonofasico motor = new MotorTableroMonofasico(new RelojSimulado());
            motor.IniciarSesion(EscenarioMonofasico220V.Practica3_TermicaC1Danada);

            motor.CambiarEstadoLlave(ModuloTablero220V.PiaGeneral, EstadoLlave220V.Abajo);
            motor.SeleccionarModoMultimetro(ModoMultimetro.VoltajeAC);
            motor.Medir(BorneMonofasicoId.BarraPE, BorneMonofasicoId.PiaC2_EntradaL);

            ResultadoIntervencion220V res = motor.ReemplazarModulo(ModuloTablero220V.PiaC2Tomas);

            Assert.True(res.PenalizacionCambiapiezas);
            Assert.False(res.FallaReparada);
            Assert.Equal(1, motor.VecesCambiapiezas);
        }

        [Fact]
        public void TelemetriaJson_CierreConDictamenCorrecto_SerializaSchemaVersion10YSimuladorIdMonofasico220V()
        {
            RelojSimulado reloj = new RelojSimulado();
            MotorTableroMonofasico motor = new MotorTableroMonofasico(reloj);
            motor.IniciarSesion(EscenarioMonofasico220V.Practica1_InspeccionYProtecciones);

            motor.SeleccionarModoMultimetro(ModoMultimetro.VoltajeAC);
            motor.Medir(BorneMonofasicoId.PiaGeneral_EntradaN, BorneMonofasicoId.PiaGeneral_EntradaL);
            motor.Medir(BorneMonofasicoId.BarraPE, BorneMonofasicoId.PiaGeneral_EntradaL);
            motor.Medir(BorneMonofasicoId.BarraPE, BorneMonofasicoId.PiaGeneral_EntradaN);
            Assert.True(motor.PresionarBotonTestDiferencial());
            motor.CambiarEstadoLlave(ModuloTablero220V.Diferencial, EstadoLlave220V.Arriba);

            reloj.AvanzarSegundos(55.0);
            ResultadoEvaluacion220V eval = motor.EmitirDictamen(DictamenTecnico220V.TableroSanoYProteccionesVerificadas);

            Assert.True(eval.EsAprobado);
            Assert.Equal(100, eval.PuntajeFinal);

            string json = SerializadorTelemetriaJson.Serializar(eval.ReporteTelemetria, true);
            using (JsonDocument doc = JsonDocument.Parse(json))
            {
                JsonElement root = doc.RootElement;
                Assert.Equal("1.0", root.GetProperty("schemaVersion").GetString());
                Assert.Equal("tablero-monofasico-220v", root.GetProperty("metadatos").GetProperty("simuladorId").GetString());
                Assert.True(root.GetProperty("resumen").GetProperty("esAprobado").GetBoolean());
                Assert.Equal(100, root.GetProperty("resumen").GetProperty("puntajeFinal").GetInt32());
                Assert.Equal(100.0, root.GetProperty("dimensiones").GetProperty("seguridadCritica").GetDouble());
            }
        }
    }
}
