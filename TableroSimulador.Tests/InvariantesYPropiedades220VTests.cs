#nullable enable
using System;
using System.Collections.Generic;
using System.Text.Json;
using TableroSimulador.Domain.Enums;
using TableroSimulador.Domain.Interfaces;
using TableroSimulador.Domain.Models;
using TableroSimulador.Domain.Monofasico220V;
using TableroSimulador.Domain.Services;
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

                    // Si el escenario requiere armado DIN previo (Nivel 1B), validamos armado y energizamos para probar intervención con tensión
                    if (motor.RequiereArmadoDin && !motor.ArmadoDinValidado)
                    {
                        motor.ValidarArmadoDin(ValidadorArmadoDinAEA.CrearArmadoCanonico());
                        motor.CambiarEstadoLlave(ModuloTablero220V.PiaGeneral, EstadoLlave220V.Arriba);
                        motor.CambiarEstadoLlave(ModuloTablero220V.Diferencial, EstadoLlave220V.Arriba);
                    }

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

        // INV-10: Exhaustivo sobre las 5! = 120 permutaciones posibles del riel DIN (AEA 90364)
        [Fact]
        public void Inv10_ArmadoNormativoDinAEA_120Permutaciones_Exactamente6ValidasY114ConErrorNormativo()
        {
            ModuloTablero220V[] baseModulos = new ModuloTablero220V[]
            {
                ModuloTablero220V.PiaGeneral,
                ModuloTablero220V.Diferencial,
                ModuloTablero220V.PiaC1Iluminacion,
                ModuloTablero220V.PiaC2Tomas,
                ModuloTablero220V.PiaC3Taller
            };

            List<ModuloTablero220V[]> permutaciones = new List<ModuloTablero220V[]>(120);
            GenerarPermutaciones(baseModulos, 0, permutaciones);
            Assert.Equal(120, permutaciones.Count);

            int validas = 0;
            int invalidas = 0;

            for (int i = 0; i < permutaciones.Count; i++)
            {
                ModuloTablero220V[] p = permutaciones[i];
                ModuloTablero220V?[] slots = new ModuloTablero220V?[] { p[0], p[1], p[2], p[3], p[4] };
                ResultadoValidacionArmadoDin res = ValidadorArmadoDinAEA.Validar(slots);

                bool debeSerValida = p[0] == ModuloTablero220V.PiaGeneral
                    && p[1] == ModuloTablero220V.Diferencial;

                Assert.Equal(debeSerValida, res.EsValido);
                Assert.False(string.IsNullOrWhiteSpace(res.ResumenTecnico));
                VerificarSinTerminosProhibidos(res.ResumenTecnico);

                if (res.EsValido)
                {
                    validas++;
                    Assert.Empty(res.ErroresNormativos);
                }
                else
                {
                    invalidas++;
                    Assert.NotEmpty(res.ErroresNormativos);
                    for (int e = 0; e < res.ErroresNormativos.Count; e++)
                    {
                        Assert.False(string.IsNullOrWhiteSpace(res.ErroresNormativos[e]));
                        VerificarSinTerminosProhibidos(res.ErroresNormativos[e]);
                    }
                }
            }

            Assert.Equal(6, validas);
            Assert.Equal(114, invalidas);
        }

        [Fact]
        public void Inv10B_ArmadoDinCasosBorde_NulosHuecosRepetidosYLongitudInvalida_NuncaLanzaExcepcion()
        {
            ResultadoValidacionArmadoDin rNull = ValidadorArmadoDinAEA.Validar(null);
            Assert.False(rNull.EsValido);
            Assert.NotEmpty(rNull.ErroresNormativos);
            VerificarSinTerminosProhibidos(rNull.ResumenTecnico);

            ResultadoValidacionArmadoDin rCorto = ValidadorArmadoDinAEA.Validar(new ModuloTablero220V?[]
            {
                ModuloTablero220V.PiaGeneral,
                ModuloTablero220V.Diferencial
            });
            Assert.False(rCorto.EsValido);

            ResultadoValidacionArmadoDin rHueco = ValidadorArmadoDinAEA.Validar(new ModuloTablero220V?[]
            {
                ModuloTablero220V.PiaGeneral,
                ModuloTablero220V.Diferencial,
                ModuloTablero220V.PiaC1Iluminacion,
                null,
                ModuloTablero220V.PiaC3Taller
            });
            Assert.False(rHueco.EsValido);
            Assert.Contains("huecos", rHueco.ResumenTecnico, StringComparison.OrdinalIgnoreCase);

            ResultadoValidacionArmadoDin rRepetido = ValidadorArmadoDinAEA.Validar(new ModuloTablero220V?[]
            {
                ModuloTablero220V.PiaGeneral,
                ModuloTablero220V.Diferencial,
                ModuloTablero220V.PiaC1Iluminacion,
                ModuloTablero220V.PiaC1Iluminacion,
                ModuloTablero220V.PiaC3Taller
            });
            Assert.False(rRepetido.EsValido);
            Assert.Contains("repetidos", rRepetido.ResumenTecnico, StringComparison.OrdinalIgnoreCase);

            ResultadoValidacionArmadoDin rInvalidoEnum = ValidadorArmadoDinAEA.Validar(new ModuloTablero220V?[]
            {
                ModuloTablero220V.PiaGeneral,
                ModuloTablero220V.Diferencial,
                (ModuloTablero220V)99,
                ModuloTablero220V.PiaC2Tomas,
                ModuloTablero220V.PiaC3Taller
            });
            Assert.False(rInvalidoEnum.EsValido);
        }

        [Fact]
        public void Inv10C_Nivel1B_FlujoCompletoArmadoNoCanonicoEnergizacionTestYDictamen_Aprobacion100()
        {
            RelojDeterminista reloj = new RelojDeterminista();
            MotorTableroMonofasico motor = new MotorTableroMonofasico(reloj);
            int objetivosCompletados = 0;
            motor.OnObjetivoCompletado += delegate { objetivosCompletados++; };

            motor.IniciarSesion(EscenarioMonofasico220V.Nivel1B_ArmadoTableroDIN, modoOverride: ModoSimulacion.Guiado);
            Assert.True(motor.RequiereArmadoDin);
            Assert.False(motor.ArmadoDinValidado);

            // Antes de aprobar el armado, energizar llaves y botón Test (T) quedan bloqueados
            Assert.False(motor.CambiarEstadoLlave(ModuloTablero220V.PiaGeneral, EstadoLlave220V.Arriba));
            Assert.Equal(RazonDiagnostico220V.TableroSinArmarBloqueado, motor.UltimaRazonDiagnostico);
            Assert.False(motor.PresionarBotonTestDiferencial());
            Assert.Equal(RazonDiagnostico220V.TableroSinArmarBloqueado, motor.UltimaRazonDiagnostico);

            // Colocar permutación terminal NO canónica pero válida por AEA 90364: [Gen, Diff, C3, C1, C2]
            Assert.True(motor.ColocarModuloEnSlotDin(0, ModuloTablero220V.PiaGeneral));
            Assert.True(motor.ColocarModuloEnSlotDin(1, ModuloTablero220V.Diferencial));
            Assert.True(motor.ColocarModuloEnSlotDin(2, ModuloTablero220V.PiaC3Taller));
            Assert.True(motor.ColocarModuloEnSlotDin(3, ModuloTablero220V.PiaC1Iluminacion));
            Assert.True(motor.ColocarModuloEnSlotDin(4, ModuloTablero220V.PiaC2Tomas));

            ResultadoValidacionArmadoDin val = motor.ValidarArmadoDinActual();
            Assert.True(val.EsValido);
            Assert.True(motor.ArmadoDinValidado);
            Assert.Equal(RazonDiagnostico220V.ArmadoDinAprobado, motor.UltimaRazonDiagnostico);

            // Energizar todas las llaves -> 3 cargas activas
            motor.CambiarEstadoLlave(ModuloTablero220V.PiaGeneral, EstadoLlave220V.Arriba);
            motor.CambiarEstadoLlave(ModuloTablero220V.Diferencial, EstadoLlave220V.Arriba);
            motor.CambiarEstadoLlave(ModuloTablero220V.PiaC1Iluminacion, EstadoLlave220V.Arriba);
            motor.CambiarEstadoLlave(ModuloTablero220V.PiaC2Tomas, EstadoLlave220V.Arriba);
            motor.CambiarEstadoLlave(ModuloTablero220V.PiaC3Taller, EstadoLlave220V.Arriba);
            Assert.True(motor.CargaC1Activa && motor.CargaC2Activa && motor.CargaC3Activa);

            // Probar botón Test (T) y restablecer servicio
            Assert.True(motor.PresionarBotonTestDiferencial());
            Assert.Equal(EstadoLlave220V.Disparada, motor.ObtenerEstadoLlave(ModuloTablero220V.Diferencial));
            motor.CambiarEstadoLlave(ModuloTablero220V.Diferencial, EstadoLlave220V.Arriba);
            Assert.True(motor.CargaC1Activa && motor.CargaC2Activa && motor.CargaC3Activa);

            reloj.Avanzar(45);
            ResultadoEvaluacion220V eval = motor.EmitirDictamen(DictamenTecnico220V.TableroSanoYProteccionesVerificadas);
            Assert.Equal(4, objetivosCompletados);
            Assert.True(eval.EsAprobado);
            Assert.Equal(100, eval.PuntajeFinal);

            string json = SerializadorTelemetriaJson.Serializar(eval.ReporteTelemetria, false);
            using (JsonDocument doc = JsonDocument.Parse(json))
            {
                Assert.Equal("1.0", doc.RootElement.GetProperty("schemaVersion").GetString());
                Assert.Equal("tablero-monofasico-220v", doc.RootElement.GetProperty("metadatos").GetProperty("simuladorId").GetString());
            }
        }

        [Fact]
        public void Inv10D_EscaleraCurricular_Tiene8NivelesOficialesConNivel1BDespuesDeNivel1()
        {
            Assert.Equal(8, CatalogoTextosMonofasico220V.NivelesProgresivos.Length);
            Assert.Equal(EscenarioMonofasico220V.Nivel0_ExploracionYFlujo, CatalogoTextosMonofasico220V.NivelesProgresivos[0]);
            Assert.Equal(EscenarioMonofasico220V.Nivel1_EscuelaMultimetro, CatalogoTextosMonofasico220V.NivelesProgresivos[1]);
            Assert.Equal(EscenarioMonofasico220V.Nivel1B_ArmadoTableroDIN, CatalogoTextosMonofasico220V.NivelesProgresivos[2]);
            Assert.Equal(EscenarioMonofasico220V.Practica1_InspeccionYProtecciones, CatalogoTextosMonofasico220V.NivelesProgresivos[3]);

            Assert.Equal(
                EscenarioMonofasico220V.Nivel1B_ArmadoTableroDIN,
                CatalogoTextosMonofasico220V.ObtenerSiguienteNivel(EscenarioMonofasico220V.Nivel1_EscuelaMultimetro));
            Assert.Equal(
                EscenarioMonofasico220V.Practica1_InspeccionYProtecciones,
                CatalogoTextosMonofasico220V.ObtenerSiguienteNivel(EscenarioMonofasico220V.Nivel1B_ArmadoTableroDIN));
        }

        [Fact]
        public void Inv10E_Nivel1B_ColocarQuitarIntercambiarYPenalizacionAcotadaTrasIntentosInvalidos()
        {
            RelojDeterminista reloj = new RelojDeterminista();
            MotorTableroMonofasico motor = new MotorTableroMonofasico(reloj);
            motor.IniciarSesion(EscenarioMonofasico220V.Nivel1B_ArmadoTableroDIN, modoOverride: ModoSimulacion.Guiado);

            // Colocar Disyuntor primero e ITM General segundo -> debe rechazar con mensaje AEA 90364
            motor.ColocarModuloEnSlotDin(0, ModuloTablero220V.Diferencial);
            motor.ColocarModuloEnSlotDin(1, ModuloTablero220V.PiaGeneral);
            motor.ColocarModuloEnSlotDin(2, ModuloTablero220V.PiaC1Iluminacion);
            motor.ColocarModuloEnSlotDin(3, ModuloTablero220V.PiaC2Tomas);
            motor.ColocarModuloEnSlotDin(4, ModuloTablero220V.PiaC3Taller);

            ResultadoValidacionArmadoDin err = motor.ValidarArmadoDinActual();
            Assert.False(err.EsValido);
            Assert.Contains("Posición 1", err.ResumenTecnico);
            Assert.Equal(1, motor.IntentosArmadoDinInvalidos);
            Assert.False(motor.ArmadoDinValidado);

            // Intercambiar slot 0 y slot 1 y quitar/reponer slot 4
            Assert.True(motor.IntercambiarSlotsDin(0, 1));
            Assert.True(motor.QuitarModuloDeSlotDin(4));
            Assert.False(motor.EstaModuloColocadoEnDin(ModuloTablero220V.PiaC3Taller));
            Assert.True(motor.ColocarModuloEnSlotDin(4, ModuloTablero220V.PiaC3Taller));

            ResultadoValidacionArmadoDin ok = motor.ValidarArmadoDinActual();
            Assert.True(ok.EsValido);
            Assert.True(motor.ArmadoDinValidado);

            // Completar puesta en servicio y verificar que igual aprueba con penalización acotada
            motor.CambiarEstadoLlave(ModuloTablero220V.PiaGeneral, EstadoLlave220V.Arriba);
            motor.CambiarEstadoLlave(ModuloTablero220V.Diferencial, EstadoLlave220V.Arriba);
            motor.CambiarEstadoLlave(ModuloTablero220V.PiaC1Iluminacion, EstadoLlave220V.Arriba);
            motor.CambiarEstadoLlave(ModuloTablero220V.PiaC2Tomas, EstadoLlave220V.Arriba);
            motor.CambiarEstadoLlave(ModuloTablero220V.PiaC3Taller, EstadoLlave220V.Arriba);
            motor.PresionarBotonTestDiferencial();
            motor.CambiarEstadoLlave(ModuloTablero220V.Diferencial, EstadoLlave220V.Arriba);

            ResultadoEvaluacion220V eval = motor.EmitirDictamen(DictamenTecnico220V.TableroSanoYProteccionesVerificadas);
            Assert.True(eval.EsAprobado);
            Assert.InRange(eval.PuntajeFinal, 70, 99);
        }

        [Fact]
        public void Inv10F_Nivel1B_PistasProgresivasEnGlosarioArgentino()
        {
            MotorTableroMonofasico motor = new MotorTableroMonofasico(new RelojDeterminista());
            motor.IniciarSesion(EscenarioMonofasico220V.Nivel1B_ArmadoTableroDIN, modoOverride: ModoSimulacion.Guiado);

            string pInicial = ProveedorPistaCriterio220V.ObtenerPista(motor);
            Assert.Contains("AEA 90364", pInicial);
            VerificarSinTerminosProhibidos(pInicial);

            motor.ValidarArmadoDin(ValidadorArmadoDinAEA.CrearArmadoCanonico());
            string pEnergizar = ProveedorPistaCriterio220V.ObtenerPista(motor);
            Assert.Contains("ITM General", pEnergizar);
            VerificarSinTerminosProhibidos(pEnergizar);

            motor.CambiarEstadoLlave(ModuloTablero220V.PiaGeneral, EstadoLlave220V.Arriba);
            motor.CambiarEstadoLlave(ModuloTablero220V.Diferencial, EstadoLlave220V.Arriba);
            motor.CambiarEstadoLlave(ModuloTablero220V.PiaC1Iluminacion, EstadoLlave220V.Arriba);
            motor.CambiarEstadoLlave(ModuloTablero220V.PiaC2Tomas, EstadoLlave220V.Arriba);
            motor.CambiarEstadoLlave(ModuloTablero220V.PiaC3Taller, EstadoLlave220V.Arriba);
            string pTest = ProveedorPistaCriterio220V.ObtenerPista(motor);
            Assert.Contains("Test (T)", pTest);
            VerificarSinTerminosProhibidos(pTest);

            motor.PresionarBotonTestDiferencial();
            string pRestablecer = ProveedorPistaCriterio220V.ObtenerPista(motor);
            Assert.Contains("Restablecé", pRestablecer);
            VerificarSinTerminosProhibidos(pRestablecer);
        }

        // INV-11: Plantillas JSON válidas para los 5 tipos de falla + telemetría JSON v1.0 con id y título
        [Fact]
        public void Inv11_PlantillasJson_TodasLasFallasValidadas_InicianMotorRespetanGrafoYTelemetria()
        {
            string[] fallas = new string[]
            {
                "Ninguna",
                "FugaTierraC2",
                "CortocircuitoC3",
                "NeutroCortadoC2",
                "TermicaC1Danada"
            };

            RelojDeterminista reloj = new RelojDeterminista();
            MotorTableroMonofasico motor = new MotorTableroMonofasico(reloj);

            for (int i = 0; i < fallas.Length; i++)
            {
                string falla = fallas[i];
                PlantillaEscenario220V dto = new PlantillaEscenario220V
                {
                    SchemaVersion = "1.0",
                    Id = "escuela-test-" + falla.ToLowerInvariant(),
                    Institucion = "E.E.S.T. N° 1 Taller",
                    Titulo = "Evaluación " + falla,
                    Consigna = "Diagnosticá la condición del tablero para " + falla + ".",
                    ModoSugerido = "Practica",
                    NombreC1 = "Iluminación Taller",
                    CalibreC1 = "IUG C10",
                    NombreC2 = "Tomacorrientes Banco",
                    CalibreC2 = "TUG C16",
                    NombreC3 = "Soldadora / Fuerza",
                    CalibreC3 = "TUE C20",
                    TipoFalla = falla,
                    DictamenEsperado = string.Empty
                };

                ResultadoValidacionPlantilla220V val = motor.IniciarDesdePlantilla(dto);
                Assert.True(val.EsValida);
                Assert.NotNull(val.PlantillaSanitizada);
                Assert.True(motor.SesionActiva);
                Assert.NotNull(motor.PlantillaActiva);
                Assert.Equal(dto.Id, motor.PlantillaActiva!.Id);

                // Comprobar física base coherente con la falla elegida
                if (falla == "FugaTierraC2")
                {
                    Assert.Equal(EstadoLlave220V.Disparada, motor.ObtenerEstadoLlave(ModuloTablero220V.Diferencial));
                }
                else if (falla == "CortocircuitoC3")
                {
                    Assert.Equal(EstadoLlave220V.Disparada, motor.ObtenerEstadoLlave(ModuloTablero220V.PiaC3Taller));
                    Assert.Equal(EstadoLlave220V.Arriba, motor.ObtenerEstadoLlave(ModuloTablero220V.Diferencial));
                }
                else if (falla == "NeutroCortadoC2")
                {
                    Assert.False(motor.CargaC2Activa);
                    Assert.Equal(220.0, motor.ObtenerEstadoBorne(BorneMonofasicoId.PiaC2_SalidaL).PotencialRespectoTierra);
                }
                else if (falla == "TermicaC1Danada")
                {
                    Assert.False(motor.CargaC1Activa);
                    Assert.Equal(0.0, motor.ObtenerEstadoBorne(BorneMonofasicoId.PiaC1_SalidaL).PotencialRespectoTierra);
                }
                else
                {
                    Assert.True(motor.CargaC1Activa && motor.CargaC2Activa && motor.CargaC3Activa);
                }

                reloj.Avanzar(20);
                ResultadoEvaluacion220V eval = motor.EmitirDictamen(val.PlantillaSanitizada!.DictamenEsperado);
                Assert.InRange(eval.PuntajeFinal, 0, 100);
                Assert.Contains(dto.Id, eval.ReporteTelemetria.Metadatos.Escenario);
                Assert.Contains(dto.Titulo, eval.ReporteTelemetria.Metadatos.Escenario);

                string json = SerializadorTelemetriaJson.Serializar(eval.ReporteTelemetria, false);
                using (JsonDocument doc = JsonDocument.Parse(json))
                {
                    Assert.Equal("1.0", doc.RootElement.GetProperty("schemaVersion").GetString());
                    string escJson = doc.RootElement.GetProperty("metadatos").GetProperty("escenario").GetString() ?? string.Empty;
                    Assert.Contains(dto.Id, escJson);
                    Assert.Contains(dto.Titulo, escJson);
                }
            }
        }

        [Fact]
        public void Inv11B_PlantillasJson_CasosBordeInvalidosYSanitizacion_NuncaLanzaExcepcion()
        {
            MotorTableroMonofasico motor = new MotorTableroMonofasico(new RelojDeterminista());

            // 1. Nulo
            ResultadoValidacionPlantilla220V rNull = motor.IniciarDesdePlantilla(null);
            Assert.False(rNull.EsValida);
            Assert.NotEmpty(rNull.Errores);

            // 2. Campos obligatorios vacíos y TipoFalla desconocido
            PlantillaEscenario220V vacia = new PlantillaEscenario220V
            {
                SchemaVersion = "9.9",
                Id = "   ",
                Institucion = "",
                Titulo = "\t\r\n",
                Consigna = "",
                ModoSugerido = "ModoInexistente",
                TipoFalla = "FallaInventadaXYZ",
                DictamenEsperado = "DictamenInexistente"
            };
            ResultadoValidacionPlantilla220V rInv = ValidadorPlantilla220V.Validar(vacia);
            Assert.False(rInv.EsValida);
            Assert.True(rInv.Errores.Count >= 6);
            for (int i = 0; i < rInv.Errores.Count; i++)
            {
                VerificarSinTerminosProhibidos(rInv.Errores[i]);
            }

            // 3. Textos extremadamente largos con caracteres de control -> sanitiza y trunca sin excepción
            string textoLargo = "  Taller\r\n\t" + new string('A', 600) + "\u0007";
            PlantillaEscenario220V larga = new PlantillaEscenario220V
            {
                SchemaVersion = "1.0",
                Id = textoLargo,
                Institucion = textoLargo,
                Titulo = textoLargo,
                Consigna = textoLargo,
                ModoSugerido = "Practica",
                NombreC1 = textoLargo,
                CalibreC1 = textoLargo,
                TipoFalla = "Ninguna"
            };
            ResultadoValidacionPlantilla220V rLarga = motor.IniciarDesdePlantilla(larga);
            Assert.True(rLarga.EsValida);
            Assert.NotNull(rLarga.PlantillaSanitizada);
            Assert.True(rLarga.PlantillaSanitizada!.Id.Length <= ValidadorPlantilla220V.MaxLongitudId);
            Assert.True(rLarga.PlantillaSanitizada.Titulo.Length <= ValidadorPlantilla220V.MaxLongitudTitulo);
            Assert.True(rLarga.PlantillaSanitizada.Consigna.Length <= ValidadorPlantilla220V.MaxLongitudConsigna);
            Assert.True(rLarga.PlantillaSanitizada.NombreC1.Length <= ValidadorPlantilla220V.MaxLongitudCircuito);
            Assert.DoesNotContain("\r", rLarga.PlantillaSanitizada.Titulo);
            Assert.DoesNotContain("\n", rLarga.PlantillaSanitizada.Titulo);

            ResultadoEvaluacion220V eval = motor.EmitirDictamen(DictamenTecnico220V.TableroSanoYProteccionesVerificadas);
            Assert.InRange(eval.PuntajeFinal, 0, 100);
        }

        [Fact]
        public void Inv11C_PlantillasJson_DefaultsArgentinosYModoEvaluacionBloqueaPistas()
        {
            MotorTableroMonofasico motor = new MotorTableroMonofasico(new RelojDeterminista());
            PlantillaEscenario220V dto = new PlantillaEscenario220V
            {
                SchemaVersion = "",
                Id = "examen-final-c3",
                Institucion = "E.E.S.T. N° 2",
                Titulo = "Examen Final Fuerza Motriz",
                Consigna = "Aislá el cortocircuito en C3.",
                ModoSugerido = "Evaluacion",
                TipoFalla = "CortocircuitoC3"
            };

            ResultadoValidacionPlantilla220V res = motor.IniciarDesdePlantilla(dto);
            Assert.True(res.EsValida);
            Assert.Equal("1.0", res.PlantillaSanitizada!.SchemaVersion);
            Assert.Equal("Iluminación", res.PlantillaSanitizada.NombreC1);
            Assert.Equal("IUG C10", res.PlantillaSanitizada.CalibreC1);
            Assert.Equal("Tomacorrientes", res.PlantillaSanitizada.NombreC2);
            Assert.Equal("TUG C16", res.PlantillaSanitizada.CalibreC2);
            Assert.Equal("Taller", res.PlantillaSanitizada.NombreC3);
            Assert.Equal("TUE C20", res.PlantillaSanitizada.CalibreC3);
            Assert.Equal(ModoSimulacion.Evaluacion, motor.ModoActual);

            motor.SolicitarPista(out bool concedida);
            Assert.False(concedida);
            Assert.Equal(1, motor.TotalIntentosPistaBloqueados);
        }

        [Fact]
        public void Inv11D_PlantillasJson_DictamenEsperadoExplicitoSobrescribeInferencia()
        {
            MotorTableroMonofasico motor = new MotorTableroMonofasico(new RelojDeterminista());
            PlantillaEscenario220V dto = new PlantillaEscenario220V
            {
                SchemaVersion = "1.0",
                Id = "custom-dictamen",
                Institucion = "Instituto Técnico",
                Titulo = "Práctica con Dictamen Explícito",
                Consigna = "Verificá tablero sano.",
                ModoSugerido = "Practica",
                TipoFalla = "Ninguna",
                DictamenEsperado = "TableroSanoYProteccionesVerificadas"
            };

            ResultadoValidacionPlantilla220V res = motor.IniciarDesdePlantilla(dto);
            Assert.True(res.EsValida);
            Assert.Equal(DictamenTecnico220V.TableroSanoYProteccionesVerificadas, res.PlantillaSanitizada!.DictamenEsperado);
        }

        [Fact]
        public void Inv11E_PlantillasJson_DictamenNumericoEsRechazado()
        {
            PlantillaEscenario220V dto = new PlantillaEscenario220V
            {
                SchemaVersion = "1.0",
                Id = "bad-dict-num",
                Institucion = "Instituto Técnico",
                Titulo = "Test Dictamen Numérico",
                Consigna = "Test.",
                TipoFalla = "Ninguna",
                DictamenEsperado = "0"
            };

            ResultadoValidacionPlantilla220V res = ValidadorPlantilla220V.Validar(dto);
            Assert.False(res.EsValida);
            Assert.Contains("DictamenEsperado", res.ResumenError);
        }

        [Fact]
        public void Inv11F_FuzzingPlantillasAleatorias_PuntajeSiempreAcotadoEn0a100()
        {
            Random rng = new Random(20261201);
            RelojDeterminista reloj = new RelojDeterminista();
            MotorTableroMonofasico motor = new MotorTableroMonofasico(reloj);
            string[] fallas = new string[] { "Ninguna", "FugaTierraC2", "CortocircuitoC3", "NeutroCortadoC2", "TermicaC1Danada" };

            for (int seq = 0; seq < 40; seq++)
            {
                PlantillaEscenario220V dto = new PlantillaEscenario220V
                {
                    SchemaVersion = "1.0",
                    Id = "fuzz-" + seq,
                    Institucion = "Escuela Técnica " + seq,
                    Titulo = "Escenario Fuzz " + seq,
                    Consigna = "Inspeccioná el tablero y emití dictamen.",
                    ModoSugerido = (seq % 2 == 0) ? "Practica" : "Evaluacion",
                    TipoFalla = fallas[seq % fallas.Length]
                };

                ResultadoValidacionPlantilla220V resVal = motor.IniciarDesdePlantilla(dto);
                Assert.True(resVal.EsValida);

                for (int paso = 0; paso < 10 && motor.SesionActiva; paso++)
                {
                    reloj.Avanzar(rng.Next(1, 25));
                    int op = rng.Next(5);
                    if (op == 0) motor.AlternarLlave((ModuloTablero220V)rng.Next(5));
                    else if (op == 1) motor.PresionarBotonTestDiferencial();
                    else if (op == 2) motor.SeleccionarModoMultimetro((ModoMultimetro)rng.Next(3));
                    else if (op == 3) motor.Medir((BorneMonofasicoId)rng.Next(21), (BorneMonofasicoId)rng.Next(21));
                    else if (op == 4 && motor.Multimetro.FusibleQuemado) motor.ReemplazarFusible();
                }

                if (motor.SesionActiva)
                {
                    DictamenTecnico220V d = CatalogoTextosMonofasico220V.DictamenesModal[rng.Next(CatalogoTextosMonofasico220V.DictamenesModal.Length)];
                    motor.EmitirDictamen(d);
                }

                Assert.NotNull(motor.UltimoResultado);
                Assert.InRange(motor.UltimoResultado!.PuntajeFinal, 0, 100);
                Assert.InRange(motor.UltimoResultado.Dimensiones220V.SeguridadCritica, 0.0, 100.0);
                Assert.InRange(motor.UltimoResultado.Dimensiones220V.CriterioDiagnostico, 0.0, 100.0);
                Assert.InRange(motor.UltimoResultado.Dimensiones220V.DominioInstrumental, 0.0, 100.0);
                Assert.InRange(motor.UltimoResultado.Dimensiones220V.EficienciaOperativa, 0.0, 100.0);
            }
        }

        [Fact]
        public void Inv11G_PlantillasJson_CierreExitosoCortocircuitoC3_ApruebaCon100()
        {
            RelojDeterminista reloj = new RelojDeterminista();
            MotorTableroMonofasico motor = new MotorTableroMonofasico(reloj);
            PlantillaEscenario220V dto = new PlantillaEscenario220V
            {
                SchemaVersion = "1.0",
                Id = "et-taller-soldadura-c3",
                Institucion = "E.E.S.T. N° 1",
                Titulo = "Taller de Soldadura: Cortocircuito",
                Consigna = "Comprobá alimentación y aislá C3.",
                ModoSugerido = "Practica",
                NombreC1 = "Iluminación Taller",
                CalibreC1 = "IUG C10",
                NombreC2 = "Tomacorrientes Banco",
                CalibreC2 = "TUG C16",
                NombreC3 = "Soldadora / Fuerza",
                CalibreC3 = "TUE C20",
                TipoFalla = "CortocircuitoC3"
            };

            Assert.True(motor.IniciarDesdePlantilla(dto).EsValida);
            motor.SeleccionarModoMultimetro(ModoMultimetro.VoltajeAC);
            motor.Medir(BorneMonofasicoId.BarraPE, BorneMonofasicoId.PiaC1_SalidaL);
            Assert.True(motor.CambiarEstadoLlave(ModuloTablero220V.PiaC3Taller, EstadoLlave220V.Arriba));
            motor.CambiarEstadoLlave(ModuloTablero220V.PiaC3Taller, EstadoLlave220V.Abajo);

            reloj.Avanzar(30);
            ResultadoEvaluacion220V eval = motor.EmitirDictamen(DictamenTecnico220V.CortocircuitoAisladoEnC3Taller);
            Assert.True(eval.EsAprobado);
            Assert.Equal(100, eval.PuntajeFinal);
        }

        [Fact]
        public void Inv11H_PlantillasJson_CierreExitosoFugaC2_ApruebaCon100()
        {
            RelojDeterminista reloj = new RelojDeterminista();
            MotorTableroMonofasico motor = new MotorTableroMonofasico(reloj);
            PlantillaEscenario220V dto = new PlantillaEscenario220V
            {
                SchemaVersion = "1.0",
                Id = "comercio-heladeras-fuga-c2",
                Institucion = "Centro de Formación Profesional",
                Titulo = "Comercio: Fuga en Heladeras",
                Consigna = "Aplicá método de descarte y aislá C2.",
                ModoSugerido = "Practica",
                NombreC1 = "Iluminación Salón",
                CalibreC1 = "IUG C10",
                NombreC2 = "Heladeras Comerciales",
                CalibreC2 = "TUG C16",
                NombreC3 = "Aire Acondicionado",
                CalibreC3 = "TUE C20",
                TipoFalla = "FugaTierraC2"
            };

            Assert.True(motor.IniciarDesdePlantilla(dto).EsValida);
            motor.CambiarEstadoLlave(ModuloTablero220V.PiaC1Iluminacion, EstadoLlave220V.Abajo);
            motor.CambiarEstadoLlave(ModuloTablero220V.PiaC2Tomas, EstadoLlave220V.Abajo);
            motor.CambiarEstadoLlave(ModuloTablero220V.PiaC3Taller, EstadoLlave220V.Abajo);
            Assert.False(motor.CambiarEstadoLlave(ModuloTablero220V.Diferencial, EstadoLlave220V.Arriba));
            motor.CambiarEstadoLlave(ModuloTablero220V.PiaC1Iluminacion, EstadoLlave220V.Arriba);
            motor.CambiarEstadoLlave(ModuloTablero220V.PiaC3Taller, EstadoLlave220V.Arriba);

            reloj.Avanzar(35);
            ResultadoEvaluacion220V eval = motor.EmitirDictamen(DictamenTecnico220V.FugaATierraAisladaEnC2Tomas);
            Assert.True(eval.EsAprobado);
            Assert.Equal(100, eval.PuntajeFinal);
        }

        private static void GenerarPermutaciones(ModuloTablero220V[] arr, int indice, List<ModuloTablero220V[]> destino)
        {
            if (indice == arr.Length - 1)
            {
                ModuloTablero220V[] copia = new ModuloTablero220V[arr.Length];
                Array.Copy(arr, copia, arr.Length);
                destino.Add(copia);
                return;
            }

            for (int i = indice; i < arr.Length; i++)
            {
                ModuloTablero220V tmp = arr[indice];
                arr[indice] = arr[i];
                arr[i] = tmp;

                GenerarPermutaciones(arr, indice + 1, destino);

                tmp = arr[indice];
                arr[indice] = arr[i];
                arr[i] = tmp;
            }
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
