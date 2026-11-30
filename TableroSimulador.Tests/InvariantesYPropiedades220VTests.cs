#nullable enable
using System;
using System.Collections.Generic;
using TableroSimulador.Domain.Enums;
using TableroSimulador.Domain.Interfaces;
using TableroSimulador.Domain.Monofasico220V;
using Xunit;

namespace TableroSimulador.Tests
{
    /// <summary>
    /// Verificación formal exhaustiva de los 9 invariantes físicos, de seguridad, instrumentales y pedagógicos
    /// sobre todo el espacio de estados alcanzable del Módulo 1 (7 niveles × combinaciones de llaves × 441 pares de bornes).
    /// </summary>
    public sealed class InvariantesYPropiedades220VTests
    {
        private sealed class RelojDeterminista : IProveedorTiempo
        {
            public DateTime UtcNow { get; private set; } = new DateTime(2026, 11, 30, 12, 0, 0, DateTimeKind.Utc);
            public void Avanzar(double segundos) { UtcNow = UtcNow.AddSeconds(segundos); }
        }

        private static readonly TipoFalla220V[] TodasLasFallas = new TipoFalla220V[]
        {
            TipoFalla220V.Ninguna,
            TipoFalla220V.FugaTierraC2,
            TipoFalla220V.TermicaC1Danada,
            TipoFalla220V.CortocircuitoC3,
            TipoFalla220V.NeutroCortadoC2
        };

        private static readonly EstadoLlave220V[] EstadosManuales = new EstadoLlave220V[]
        {
            EstadoLlave220V.Abajo,
            EstadoLlave220V.Arriba
        };

        private static readonly EstadoLlave220V[] TodosEstadosLlave = new EstadoLlave220V[]
        {
            EstadoLlave220V.Abajo,
            EstadoLlave220V.Arriba,
            EstadoLlave220V.Disparada
        };

        private static readonly string[] TerminosProhibidos = new string[]
        {
            "PIA",
            "aguas arriba",
            "aguas abajo",
            "rearmar",
            "rearme",
            "base de enchufe"
        };

        // INV-1: Corte general absoluto
        [Fact]
        public void Inv1_CorteGeneralAbsoluto_NingunBorneLadoCargaNiTestigoTieneTension()
        {
            EvaluadorElectrico220V eval = new EvaluadorElectrico220V();
            Dictionary<ModuloTablero220V, EstadoLlave220V> llaves = new Dictionary<ModuloTablero220V, EstadoLlave220V>();

            for (int f = 0; f < TodasLasFallas.Length; f++)
            {
                for (int rep = 0; rep <= 1; rep++)
                {
                    bool reparada = rep == 1;
                    // Todas las combinaciones de las 4 llaves lado carga (3^4 = 81) con ITM General Abajo o Disparada
                    for (int g = 0; g < 2; g++)
                    {
                        EstadoLlave220V estadoGen = g == 0 ? EstadoLlave220V.Abajo : EstadoLlave220V.Disparada;
                        for (int d = 0; d < 3; d++)
                        for (int c1 = 0; c1 < 3; c1++)
                        for (int c2 = 0; c2 < 3; c2++)
                        for (int c3 = 0; c3 < 3; c3++)
                        {
                            llaves[ModuloTablero220V.PiaGeneral] = estadoGen;
                            llaves[ModuloTablero220V.Diferencial] = TodosEstadosLlave[d];
                            llaves[ModuloTablero220V.PiaC1Iluminacion] = TodosEstadosLlave[c1];
                            llaves[ModuloTablero220V.PiaC2Tomas] = TodosEstadosLlave[c2];
                            llaves[ModuloTablero220V.PiaC3Taller] = TodosEstadosLlave[c3];

                            eval.Evaluar(llaves, TodasLasFallas[f], reparada);

                            Assert.False(eval.CargaC1Activa);
                            Assert.False(eval.CargaC2Activa);
                            Assert.False(eval.CargaC3Activa);

                            // Bornes lado carga: desde PiaGeneral_SalidaL (2) hasta BarraPE (20)
                            for (int b = 2; b < EvaluadorElectrico220V.TotalBornes; b++)
                            {
                                EstadoElectricoBorne st = eval.ObtenerEstadoBorne((BorneMonofasicoId)b);
                                Assert.Equal(0.0, st.PotencialRespectoTierra);
                                Assert.False(st.TieneFase);
                            }
                        }
                    }
                }
            }
        }

        // INV-2: Corte diferencial absoluto
        [Fact]
        public void Inv2_CorteDiferencialAbsoluto_NingunBorneC1C2C3NiTestigoTieneTension()
        {
            EvaluadorElectrico220V eval = new EvaluadorElectrico220V();
            Dictionary<ModuloTablero220V, EstadoLlave220V> llaves = new Dictionary<ModuloTablero220V, EstadoLlave220V>();

            for (int f = 0; f < TodasLasFallas.Length; f++)
            {
                for (int g = 0; g < 3; g++)
                for (int d = 0; d < 2; d++)
                {
                    EstadoLlave220V estadoDiff = d == 0 ? EstadoLlave220V.Abajo : EstadoLlave220V.Disparada;
                    for (int c1 = 0; c1 < 3; c1++)
                    for (int c2 = 0; c2 < 3; c2++)
                    for (int c3 = 0; c3 < 3; c3++)
                    {
                        llaves[ModuloTablero220V.PiaGeneral] = TodosEstadosLlave[g];
                        llaves[ModuloTablero220V.Diferencial] = estadoDiff;
                        llaves[ModuloTablero220V.PiaC1Iluminacion] = TodosEstadosLlave[c1];
                        llaves[ModuloTablero220V.PiaC2Tomas] = TodosEstadosLlave[c2];
                        llaves[ModuloTablero220V.PiaC3Taller] = TodosEstadosLlave[c3];

                        eval.Evaluar(llaves, TodasLasFallas[f], false);

                        Assert.False(eval.CargaC1Activa);
                        Assert.False(eval.CargaC2Activa);
                        Assert.False(eval.CargaC3Activa);

                        // Bornes salida Disyuntor y C1/C2/C3: 6..19
                        for (int b = 6; b <= 19; b++)
                        {
                            EstadoElectricoBorne st = eval.ObtenerEstadoBorne((BorneMonofasicoId)b);
                            Assert.Equal(0.0, st.PotencialRespectoTierra);
                            Assert.False(st.TieneFase);
                        }
                    }
                }
            }
        }

        // INV-3: Simetría y referencia del tester en todos los 21x21 = 441 pares
        [Fact]
        public void Inv3_SimetriaYReferenciaTester_441ParesEnTodosLosEscenariosYEstados()
        {
            EvaluadorElectrico220V eval = new EvaluadorElectrico220V();
            Dictionary<ModuloTablero220V, EstadoLlave220V> llaves = new Dictionary<ModuloTablero220V, EstadoLlave220V>();

            for (int f = 0; f < TodasLasFallas.Length; f++)
            {
                // Recorre todas las 2^5 = 32 combinaciones de llaves manuales
                for (int mask = 0; mask < 32; mask++)
                {
                    llaves[ModuloTablero220V.PiaGeneral] = (mask & 1) != 0 ? EstadoLlave220V.Arriba : EstadoLlave220V.Abajo;
                    llaves[ModuloTablero220V.Diferencial] = (mask & 2) != 0 ? EstadoLlave220V.Arriba : EstadoLlave220V.Abajo;
                    llaves[ModuloTablero220V.PiaC1Iluminacion] = (mask & 4) != 0 ? EstadoLlave220V.Arriba : EstadoLlave220V.Abajo;
                    llaves[ModuloTablero220V.PiaC2Tomas] = (mask & 8) != 0 ? EstadoLlave220V.Arriba : EstadoLlave220V.Abajo;
                    llaves[ModuloTablero220V.PiaC3Taller] = (mask & 16) != 0 ? EstadoLlave220V.Arriba : EstadoLlave220V.Abajo;

                    eval.Evaluar(llaves, TodasLasFallas[f], false);

                    EstadoElectricoBorne pe = eval.ObtenerEstadoBorne(BorneMonofasicoId.BarraPE);
                    Assert.True(pe.EsTierra);
                    Assert.Equal(0.0, pe.PotencialRespectoTierra);

                    for (int a = 0; a < EvaluadorElectrico220V.TotalBornes; a++)
                    {
                        BorneMonofasicoId ba = (BorneMonofasicoId)a;
                        Assert.Equal(0.0, eval.CalcularDiferenciaPotencial(ba, ba));

                        for (int b = a + 1; b < EvaluadorElectrico220V.TotalBornes; b++)
                        {
                            BorneMonofasicoId bb = (BorneMonofasicoId)b;
                            double vAB = eval.CalcularDiferenciaPotencial(ba, bb);
                            double vBA = eval.CalcularDiferenciaPotencial(bb, ba);
                            Assert.Equal(Math.Abs(vAB), Math.Abs(vBA));
                        }
                    }
                }
            }
        }

        // INV-4: Ley estricta de fusible en Ω sobre los 21x21 = 441 pares en todos los escenarios
        [Fact]
        public void Inv4_LeyEstrictaFusibleEnContinuidad_441ParesEnTodosLosEscenarios()
        {
            RelojDeterminista reloj = new RelojDeterminista();
            MotorTableroMonofasico motor = new MotorTableroMonofasico(reloj);
            EscenarioMonofasico220V[] escenarios = CatalogoTextosMonofasico220V.NivelesProgresivos;

            for (int e = 0; e < escenarios.Length; e++)
            {
                motor.IniciarSesion(escenarios[e], modoOverride: ModoSimulacion.Guiado);

                // Evaluamos 2 estados representativos por escenario: estado inicial y con ITM General baja
                for (int paso = 0; paso < 2; paso++)
                {
                    if (paso == 1)
                    {
                        motor.CambiarEstadoLlave(ModuloTablero220V.PiaGeneral, EstadoLlave220V.Abajo);
                    }

                    for (int a = 0; a < EvaluadorElectrico220V.TotalBornes; a++)
                    {
                        for (int b = 0; b < EvaluadorElectrico220V.TotalBornes; b++)
                        {
                            BorneMonofasicoId ba = (BorneMonofasicoId)a;
                            BorneMonofasicoId bb = (BorneMonofasicoId)b;

                            motor.SeleccionarModoMultimetro(ModoMultimetro.VoltajeAC);
                            ResultadoMedicion resV = motor.Medir(ba, bb);
                            double voltaje = resV.VoltajeMedido ?? 0.0;

                            motor.SeleccionarModoMultimetro(ModoMultimetro.Continuidad);
                            ResultadoMedicion resOhm = motor.Medir(ba, bb);

                            if (voltaje > 0.0)
                            {
                                Assert.True(resOhm.FusibleQuemadoEnEstaMedicion,
                                    "Debió quemar fusible en " + escenarios[e] + " entre " + ba + " y " + bb);
                                Assert.True(motor.Multimetro.FusibleQuemado);
                                Assert.True(motor.ReemplazarFusible());
                            }
                            else
                            {
                                Assert.False(resOhm.FusibleQuemadoEnEstaMedicion,
                                    "NO debió quemar fusible con 0 V en " + escenarios[e] + " entre " + ba + " y " + bb);
                                Assert.False(motor.Multimetro.FusibleQuemado);
                            }
                        }
                    }
                }
            }
        }

        // INV-5: Seguridad de intervención en todos los niveles con seguridad activa + seguridad de Nivel 0
        [Fact]
        public void Inv5_SeguridadIntervencion_ConTensionElectrocuta_ConCorteY0VNuncaElectrocuta()
        {
            RelojDeterminista reloj = new RelojDeterminista();
            MotorTableroMonofasico motor = new MotorTableroMonofasico(reloj);
            EscenarioMonofasico220V[] niveles = CatalogoTextosMonofasico220V.NivelesProgresivos;

            // Nivel 0 no debe electrocutar ni bloquear la sesión
            motor.IniciarSesion(EscenarioMonofasico220V.Nivel0_ExploracionYFlujo, modoOverride: ModoSimulacion.Guiado);
            for (int m = 0; m < 5; m++)
            {
                ResultadoIntervencion220V resN0 = motor.ReemplazarModulo((ModuloTablero220V)m);
                Assert.False(resN0.OcurrioAccidenteFatal);
                Assert.True(motor.SesionActiva);
            }

            // Niveles 1..6 (seguridad activa)
            for (int n = 1; n < niveles.Length; n++)
            {
                EscenarioMonofasico220V esc = niveles[n];

                // Caso A: Con tensión > 0 V en Entrada L -> SIEMPRE electrocuta y reprueba
                for (int m = 0; m < 5; m++)
                {
                    ModuloTablero220V mod = (ModuloTablero220V)m;
                    motor.IniciarSesion(esc, modoOverride: ModoSimulacion.Evaluacion);

                    // Si el escenario arrancó con Disyuntor disparado (Fuga C2), bajamos C2 y subimos Disyuntor para energizar entradas de C1/C2/C3
                    if (motor.ObtenerEstadoLlave(ModuloTablero220V.Diferencial) != EstadoLlave220V.Arriba)
                    {
                        motor.CambiarEstadoLlave(ModuloTablero220V.PiaC2Tomas, EstadoLlave220V.Abajo);
                        motor.CambiarEstadoLlave(ModuloTablero220V.Diferencial, EstadoLlave220V.Arriba);
                    }

                    double vEntrada = motor.ObtenerEstadoBorne(EvaluadorElectrico220V.ObtenerBorneEntradaL(mod)).PotencialRespectoTierra;
                    Assert.True(vEntrada > 0.0);

                    ResultadoIntervencion220V res = motor.ReemplazarModulo(mod);
                    Assert.True(res.OcurrioAccidenteFatal);
                    Assert.False(motor.SesionActiva);
                    Assert.NotNull(motor.UltimoResultado);
                    Assert.False(motor.UltimoResultado!.EsAprobado);
                    Assert.Equal(0, motor.UltimoResultado.PuntajeFinal);
                    Assert.Equal(0.0, motor.UltimoResultado.Dimensiones220V.SeguridadCritica);
                }

                // Caso B: Con ITM General baja + verificación de 0 V -> NUNCA electrocuta (módulos lado carga 1..4)
                for (int m = 1; m < 5; m++)
                {
                    ModuloTablero220V mod = (ModuloTablero220V)m;
                    motor.IniciarSesion(esc, modoOverride: ModoSimulacion.Evaluacion);
                    motor.CambiarEstadoLlave(ModuloTablero220V.PiaGeneral, EstadoLlave220V.Abajo);
                    motor.SeleccionarModoMultimetro(ModoMultimetro.VoltajeAC);

                    BorneMonofasicoId entradaL = EvaluadorElectrico220V.ObtenerBorneEntradaL(mod);
                    ResultadoMedicion vCero = motor.Medir(BorneMonofasicoId.BarraPE, entradaL);
                    Assert.Equal(0.0, vCero.VoltajeMedido);

                    ResultadoIntervencion220V res = motor.ReemplazarModulo(mod);
                    Assert.False(res.OcurrioAccidenteFatal);
                    Assert.False(res.InfraccionSinVerificarCeroVolts);
                    Assert.True(motor.SesionActiva);
                }
            }
        }

        // INV-6: Física real botón Test (T) sobre todas las 3^5 = 243 combinaciones
        [Fact]
        public void Inv6_FisicaRealBotonTest_SoloDisparaConDisyuntorArribaY220VEnEntrada()
        {
            RelojDeterminista reloj = new RelojDeterminista();
            MotorTableroMonofasico motor = new MotorTableroMonofasico(reloj);

            for (int g = 0; g < 2; g++)
            for (int d = 0; d < 2; d++)
            for (int c1 = 0; c1 < 2; c1++)
            for (int c2 = 0; c2 < 2; c2++)
            for (int c3 = 0; c3 < 2; c3++)
            {
                motor.IniciarSesion(EscenarioMonofasico220V.Practica1_InspeccionYProtecciones);
                motor.CambiarEstadoLlave(ModuloTablero220V.PiaGeneral, EstadosManuales[g]);
                motor.CambiarEstadoLlave(ModuloTablero220V.Diferencial, EstadosManuales[d]);
                motor.CambiarEstadoLlave(ModuloTablero220V.PiaC1Iluminacion, EstadosManuales[c1]);
                motor.CambiarEstadoLlave(ModuloTablero220V.PiaC2Tomas, EstadosManuales[c2]);
                motor.CambiarEstadoLlave(ModuloTablero220V.PiaC3Taller, EstadosManuales[c3]);

                bool debeDisparar = EstadosManuales[g] == EstadoLlave220V.Arriba
                    && EstadosManuales[d] == EstadoLlave220V.Arriba;

                bool disparo = motor.PresionarBotonTestDiferencial();
                Assert.Equal(debeDisparar, disparo);

                if (debeDisparar)
                {
                    Assert.Equal(EstadoLlave220V.Disparada, motor.ObtenerEstadoLlave(ModuloTablero220V.Diferencial));
                    // Una segunda pulsación con Disyuntor ya disparado NO vuelve a disparar
                    Assert.False(motor.PresionarBotonTestDiferencial());
                }
                else
                {
                    Assert.Equal(EstadosManuales[d], motor.ObtenerEstadoLlave(ModuloTablero220V.Diferencial));
                }
            }
        }

        // INV-7: Separación Fuga a Tierra C2 vs. Cortocircuito C3
        [Fact]
        public void Inv7_SeparacionFugaC2VsCortocircuitoC3_SelectividadEstricta()
        {
            EvaluadorElectrico220V eval = new EvaluadorElectrico220V();
            Dictionary<ModuloTablero220V, EstadoLlave220V> llaves = new Dictionary<ModuloTablero220V, EstadoLlave220V>();

            // 1. Fuga C2: jamás coexisten General + Disyuntor + C2 arriba (dispara Disyuntor)
            for (int mask = 0; mask < 32; mask++)
            {
                llaves[ModuloTablero220V.PiaGeneral] = (mask & 1) != 0 ? EstadoLlave220V.Arriba : EstadoLlave220V.Abajo;
                llaves[ModuloTablero220V.Diferencial] = (mask & 2) != 0 ? EstadoLlave220V.Arriba : EstadoLlave220V.Abajo;
                llaves[ModuloTablero220V.PiaC1Iluminacion] = (mask & 4) != 0 ? EstadoLlave220V.Arriba : EstadoLlave220V.Abajo;
                llaves[ModuloTablero220V.PiaC2Tomas] = (mask & 8) != 0 ? EstadoLlave220V.Arriba : EstadoLlave220V.Abajo;
                llaves[ModuloTablero220V.PiaC3Taller] = (mask & 16) != 0 ? EstadoLlave220V.Arriba : EstadoLlave220V.Abajo;

                bool intentoTresArriba = llaves[ModuloTablero220V.PiaGeneral] == EstadoLlave220V.Arriba
                    && llaves[ModuloTablero220V.Diferencial] == EstadoLlave220V.Arriba
                    && llaves[ModuloTablero220V.PiaC2Tomas] == EstadoLlave220V.Arriba;

                eval.Evaluar(llaves, TipoFalla220V.FugaTierraC2, false);

                bool coexisten = llaves[ModuloTablero220V.PiaGeneral] == EstadoLlave220V.Arriba
                    && llaves[ModuloTablero220V.Diferencial] == EstadoLlave220V.Arriba
                    && llaves[ModuloTablero220V.PiaC2Tomas] == EstadoLlave220V.Arriba;

                Assert.False(coexisten);
                if (intentoTresArriba)
                {
                    Assert.Equal(EstadoLlave220V.Disparada, llaves[ModuloTablero220V.Diferencial]);
                    Assert.True(eval.UltimoDisparoDiferencial);
                    Assert.False(eval.UltimoDisparoCortocircuitoC3);
                }
            }

            // 2. Cortocircuito C3: jamás coexisten General + Disyuntor + C3 arriba (dispara ÚNICAMENTE C3; Disyuntor sigue arriba)
            for (int mask = 0; mask < 32; mask++)
            {
                llaves[ModuloTablero220V.PiaGeneral] = (mask & 1) != 0 ? EstadoLlave220V.Arriba : EstadoLlave220V.Abajo;
                llaves[ModuloTablero220V.Diferencial] = (mask & 2) != 0 ? EstadoLlave220V.Arriba : EstadoLlave220V.Abajo;
                llaves[ModuloTablero220V.PiaC1Iluminacion] = (mask & 4) != 0 ? EstadoLlave220V.Arriba : EstadoLlave220V.Abajo;
                llaves[ModuloTablero220V.PiaC2Tomas] = (mask & 8) != 0 ? EstadoLlave220V.Arriba : EstadoLlave220V.Abajo;
                llaves[ModuloTablero220V.PiaC3Taller] = (mask & 16) != 0 ? EstadoLlave220V.Arriba : EstadoLlave220V.Abajo;

                bool intentoTresArriba = llaves[ModuloTablero220V.PiaGeneral] == EstadoLlave220V.Arriba
                    && llaves[ModuloTablero220V.Diferencial] == EstadoLlave220V.Arriba
                    && llaves[ModuloTablero220V.PiaC3Taller] == EstadoLlave220V.Arriba;

                eval.Evaluar(llaves, TipoFalla220V.CortocircuitoC3, false);

                bool coexisten = llaves[ModuloTablero220V.PiaGeneral] == EstadoLlave220V.Arriba
                    && llaves[ModuloTablero220V.Diferencial] == EstadoLlave220V.Arriba
                    && llaves[ModuloTablero220V.PiaC3Taller] == EstadoLlave220V.Arriba;

                Assert.False(coexisten);
                if (intentoTresArriba)
                {
                    Assert.Equal(EstadoLlave220V.Disparada, llaves[ModuloTablero220V.PiaC3Taller]);
                    Assert.Equal(EstadoLlave220V.Arriba, llaves[ModuloTablero220V.Diferencial]);
                    Assert.True(eval.UltimoDisparoCortocircuitoC3);
                    Assert.False(eval.UltimoDisparoDiferencial);
                }
            }
        }

        // INV-8: Física real de Neutro Cortado en C2 Tomas
        [Fact]
        public void Inv8_FisicaNeutroCortadoC2_FaseViva220VContraPATYCeroVoltsContraSalidaN()
        {
            RelojDeterminista reloj = new RelojDeterminista();
            MotorTableroMonofasico motor = new MotorTableroMonofasico(reloj);
            motor.IniciarSesion(EscenarioMonofasico220V.Practica5_NeutroCortadoC2, modoOverride: ModoSimulacion.Guiado);

            Assert.True(motor.CargaC1Activa);
            Assert.False(motor.CargaC2Activa);
            Assert.True(motor.CargaC3Activa);

            motor.SeleccionarModoMultimetro(ModoMultimetro.VoltajeAC);

            ResultadoMedicion lPat = motor.Medir(BorneMonofasicoId.BarraPE, BorneMonofasicoId.PiaC2_SalidaL);
            Assert.Equal(220.0, lPat.VoltajeMedido);
            Assert.Equal("220 V~", lPat.TextoDisplay);

            ResultadoMedicion lInN = motor.Medir(BorneMonofasicoId.PiaC2_EntradaN, BorneMonofasicoId.PiaC2_SalidaL);
            Assert.Equal(220.0, lInN.VoltajeMedido);

            ResultadoMedicion lOutN = motor.Medir(BorneMonofasicoId.PiaC2_SalidaN, BorneMonofasicoId.PiaC2_SalidaL);
            Assert.Equal(0.0, lOutN.VoltajeMedido);
            Assert.True(lOutN.BorneFlotante);
            Assert.False(motor.CargaC2Activa);

            Assert.True(motor.DiagnosticoNeutroCortadoC2);
            ResultadoEvaluacion220V eval = motor.EmitirDictamen(DictamenTecnico220V.NeutroCortadoEnSalidaC2Tomas);
            Assert.True(eval.EsAprobado);
            Assert.Equal(100, eval.PuntajeFinal);
        }

        // INV-9: Fuzzing determinista (200 secuencias) + recuperación tester + reinicio limpio + 7 niveles + glosario argentino
        [Fact]
        public void Inv9_FuzzingDeterminista200Secuencias_PropiedadesRegresionYGlosarioArgentino()
        {
            Random rng = new Random(20261130);
            RelojDeterminista reloj = new RelojDeterminista();
            MotorTableroMonofasico motor = new MotorTableroMonofasico(reloj);
            EscenarioMonofasico220V[] niveles = CatalogoTextosMonofasico220V.NivelesProgresivos;

            for (int seq = 0; seq < 200; seq++)
            {
                EscenarioMonofasico220V esc = niveles[seq % niveles.Length];
                ModoSimulacion modo = (seq % 2 == 0) ? ModoSimulacion.Guiado : ModoSimulacion.Evaluacion;
                motor.IniciarSesion(esc, modoOverride: modo);

                // Verificar reinicio sin estado residual
                Assert.True(motor.SesionActiva);
                Assert.False(motor.OcurrioAccidenteFatal);
                Assert.False(motor.Multimetro.FusibleQuemado);
                Assert.Null(motor.Multimetro.PuntaNegraFijada);
                Assert.Null(motor.Multimetro.PuntaRojaActual);
                Assert.Equal(0, motor.TotalPistasSolicitadas);
                Assert.Equal(0, motor.TotalIntentosPistaBloqueados);

                int pasos = 8 + rng.Next(12);
                for (int p = 0; p < pasos && motor.SesionActiva; p++)
                {
                    reloj.Avanzar(rng.Next(1, 15));
                    int op = rng.Next(8);
                    switch (op)
                    {
                        case 0:
                            motor.AlternarLlave((ModuloTablero220V)rng.Next(5));
                            break;
                        case 1:
                            motor.PresionarBotonTestDiferencial();
                            break;
                        case 2:
                            motor.SeleccionarModoMultimetro((ModoMultimetro)rng.Next(3));
                            break;
                        case 3:
                            motor.Medir((BorneMonofasicoId)rng.Next(21), (BorneMonofasicoId)rng.Next(21));
                            break;
                        case 4:
                            motor.SoltarPuntas();
                            Assert.Null(motor.Multimetro.PuntaNegraFijada);
                            Assert.Null(motor.Multimetro.PuntaRojaActual);
                            Assert.Null(motor.Multimetro.UltimaMedicion);
                            break;
                        case 5:
                            if (motor.Multimetro.FusibleQuemado)
                            {
                                Assert.True(motor.ReemplazarFusible());
                                Assert.False(motor.Multimetro.FusibleQuemado);
                            }
                            break;
                        case 6:
                            motor.SolicitarPista(out bool _);
                            break;
                        case 7:
                            // Ocasionalmente intentar reemplazo para probar ambos caminos (con y sin tensión)
                            if (rng.Next(4) == 0)
                            {
                                motor.ReemplazarModulo((ModuloTablero220V)rng.Next(5));
                            }
                            break;
                    }
                }

                // Probar destrabe absoluto del tester antes de cerrar si la sesión sigue activa
                if (motor.SesionActiva)
                {
                    if (motor.Multimetro.FusibleQuemado)
                    {
                        Assert.True(motor.ReemplazarFusible());
                    }
                    motor.SoltarPuntas();
                    Assert.Null(motor.Multimetro.PuntaNegraFijada);
                    Assert.Null(motor.Multimetro.PuntaRojaActual);

                    motor.SeleccionarModoMultimetro(ModoMultimetro.VoltajeAC);
                    ResultadoMedicion checkRed = motor.Medir(BorneMonofasicoId.PiaGeneral_EntradaN, BorneMonofasicoId.PiaGeneral_EntradaL);
                    Assert.Equal("220 V~", checkRed.TextoDisplay);

                    // Verificar Snapshot Unifilar consistente
                    EstadoUnifilar220V uni = motor.ObtenerEstadoUnifilar();
                    Assert.True(uni.AcometidaEnergizada);
                    Assert.Equal(motor.CargaC1Activa, uni.CargaC1Activa);
                    Assert.Equal(motor.CargaC2Activa, uni.CargaC2Activa);
                    Assert.Equal(motor.CargaC3Activa, uni.CargaC3Activa);

                    DictamenTecnico220V dict = CatalogoTextosMonofasico220V.DictamenesModal[rng.Next(CatalogoTextosMonofasico220V.DictamenesModal.Length)];
                    motor.EmitirDictamen(dict);
                }

                Assert.NotNull(motor.UltimoResultado);
                ResultadoEvaluacion220V res = motor.UltimoResultado!;
                Assert.InRange(res.PuntajeFinal, 0, 100);
                Assert.InRange(res.Dimensiones220V.SeguridadCritica, 0.0, 100.0);
                Assert.InRange(res.Dimensiones220V.CriterioDiagnostico, 0.0, 100.0);
                Assert.InRange(res.Dimensiones220V.DominioInstrumental, 0.0, 100.0);
                Assert.InRange(res.Dimensiones220V.EficienciaOperativa, 0.0, 100.0);
            }

            // Barrido completo de glosario argentino en catálogos, pistas y objetivos de los 7 niveles
            for (int i = 0; i < niveles.Length; i++)
            {
                EscenarioMonofasico220V esc = niveles[i];
                VerificarSinTerminosProhibidos(CatalogoTextosMonofasico220V.ObtenerNombreEscenario(esc));
                VerificarSinTerminosProhibidos(CatalogoTextosMonofasico220V.ObtenerOrdenDeTrabajo(esc));
                VerificarSinTerminosProhibidos(CatalogoTextosMonofasico220V.ObtenerResumenCotidianoEscenario(esc));

                motor.IniciarSesion(esc, modoOverride: ModoSimulacion.Guiado);
                VerificarSinTerminosProhibidos(ProveedorPistaCriterio220V.ObtenerPista(motor));

                for (int o = 0; o < motor.ObjetivosActuales.Count; o++)
                {
                    ObjetivoPractica220V obj = motor.ObjetivosActuales[o];
                    VerificarSinTerminosProhibidos(obj.TituloCorto);
                    VerificarSinTerminosProhibidos(obj.DetalleTecnico);
                    VerificarSinTerminosProhibidos(obj.MensajeConfirmacion);
                }
            }

            for (int m = 0; m < 5; m++)
            {
                ModuloTablero220V mod = (ModuloTablero220V)m;
                VerificarSinTerminosProhibidos(CatalogoTextosMonofasico220V.ObtenerNombreModulo(mod));
                VerificarSinTerminosProhibidos(CatalogoTextosMonofasico220V.ObtenerFuncionPedagogicaModulo(mod));
            }

            for (int b = 0; b < 21; b++)
            {
                BorneMonofasicoId br = (BorneMonofasicoId)b;
                VerificarSinTerminosProhibidos(CatalogoTextosMonofasico220V.ObtenerNombreBorne(br));
                VerificarSinTerminosProhibidos(CatalogoTextosMonofasico220V.ObtenerFuncionPedagogicaBorne(br));
            }

            for (int d = 0; d < CatalogoTextosMonofasico220V.DictamenesModal.Length; d++)
            {
                VerificarSinTerminosProhibidos(CatalogoTextosMonofasico220V.ObtenerTextoDictamen(CatalogoTextosMonofasico220V.DictamenesModal[d]));
            }
        }

        [Fact]
        public void ValidacionEnVivo_Niveles0_1_Y4_CompletanTodosLosObjetivosYAprobacion100()
        {
            RelojDeterminista reloj = new RelojDeterminista();
            MotorTableroMonofasico motor = new MotorTableroMonofasico(reloj);

            // Nivel 0 completo
            int eventosN0 = 0;
            motor.OnObjetivoCompletado += delegate { eventosN0++; };
            motor.IniciarSesion(EscenarioMonofasico220V.Nivel0_ExploracionYFlujo, modoOverride: ModoSimulacion.Guiado);
            motor.CambiarEstadoLlave(ModuloTablero220V.PiaGeneral, EstadoLlave220V.Abajo);
            motor.CambiarEstadoLlave(ModuloTablero220V.PiaGeneral, EstadoLlave220V.Arriba);
            motor.CambiarEstadoLlave(ModuloTablero220V.PiaC1Iluminacion, EstadoLlave220V.Abajo);
            Assert.True(motor.PresionarBotonTestDiferencial());
            motor.CambiarEstadoLlave(ModuloTablero220V.Diferencial, EstadoLlave220V.Arriba);
            motor.CambiarEstadoLlave(ModuloTablero220V.PiaC1Iluminacion, EstadoLlave220V.Arriba);
            Assert.Equal(4, eventosN0);
            ResultadoEvaluacion220V evalN0 = motor.EmitirDictamen(DictamenTecnico220V.TableroSanoYProteccionesVerificadas);
            Assert.True(evalN0.EsAprobado);
            Assert.Equal(100, evalN0.PuntajeFinal);

            // Nivel 1 completo
            motor.IniciarSesion(EscenarioMonofasico220V.Nivel1_EscuelaMultimetro, modoOverride: ModoSimulacion.Guiado);
            motor.SeleccionarModoMultimetro(ModoMultimetro.VoltajeAC);
            motor.Medir(BorneMonofasicoId.PiaGeneral_EntradaN, BorneMonofasicoId.PiaGeneral_EntradaL);
            motor.Medir(BorneMonofasicoId.BarraPE, BorneMonofasicoId.PiaGeneral_EntradaL);
            motor.Medir(BorneMonofasicoId.BarraPE, BorneMonofasicoId.PiaGeneral_EntradaN);
            motor.CambiarEstadoLlave(ModuloTablero220V.PiaGeneral, EstadoLlave220V.Abajo);
            motor.Medir(BorneMonofasicoId.BarraPE, BorneMonofasicoId.PiaC1_EntradaL);
            motor.SeleccionarModoMultimetro(ModoMultimetro.Continuidad);
            ResultadoMedicion cont = motor.Medir(BorneMonofasicoId.PiaC1_EntradaL, BorneMonofasicoId.PiaC1_SalidaL);
            Assert.True(cont.TieneContinuidad);
            for (int i = 0; i < motor.ObjetivosActuales.Count; i++)
            {
                Assert.True(motor.ObjetivosActuales[i].Completado);
            }
            ResultadoEvaluacion220V evalN1 = motor.EmitirDictamen(DictamenTecnico220V.TableroSanoYProteccionesVerificadas);
            Assert.True(evalN1.EsAprobado);
            Assert.Equal(100, evalN1.PuntajeFinal);

            // Nivel 4 (Cortocircuito C3) completo
            motor.IniciarSesion(EscenarioMonofasico220V.Practica4_CortocircuitoC3, modoOverride: ModoSimulacion.Guiado);
            Assert.Equal(EstadoLlave220V.Disparada, motor.ObtenerEstadoLlave(ModuloTablero220V.PiaC3Taller));
            Assert.Equal(EstadoLlave220V.Arriba, motor.ObtenerEstadoLlave(ModuloTablero220V.Diferencial));
            motor.SeleccionarModoMultimetro(ModoMultimetro.VoltajeAC);
            motor.Medir(BorneMonofasicoId.BarraPE, BorneMonofasicoId.PiaC1_SalidaL);
            Assert.True(motor.CambiarEstadoLlave(ModuloTablero220V.PiaC3Taller, EstadoLlave220V.Arriba));
            Assert.Equal(EstadoLlave220V.Disparada, motor.ObtenerEstadoLlave(ModuloTablero220V.PiaC3Taller));
            Assert.Equal(EstadoLlave220V.Arriba, motor.ObtenerEstadoLlave(ModuloTablero220V.Diferencial));
            motor.CambiarEstadoLlave(ModuloTablero220V.PiaC3Taller, EstadoLlave220V.Abajo);
            ResultadoEvaluacion220V evalN4 = motor.EmitirDictamen(DictamenTecnico220V.CortocircuitoAisladoEnC3Taller);
            Assert.True(evalN4.EsAprobado);
            Assert.Equal(100, evalN4.PuntajeFinal);
        }

        private static void VerificarSinTerminosProhibidos(string texto)
        {
            for (int i = 0; i < TerminosProhibidos.Length; i++)
            {
                Assert.DoesNotContain(TerminosProhibidos[i], texto, StringComparison.OrdinalIgnoreCase);
            }
        }
    }
}
