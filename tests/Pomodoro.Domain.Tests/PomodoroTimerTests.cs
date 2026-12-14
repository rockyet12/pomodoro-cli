using Pomodoro.Domain;

namespace Pomodoro.Domain.Tests;

/// <summary>
/// Tests del motor del temporizador. Cubren el estado inicial, el consumo de
/// tiempo con acarreo (varias fases en un solo <c>Tick</c>), el cierre de la
/// sesión en el último foco y los saltos de fase.
/// </summary>
public sealed class PomodoroTimerTests
{
    /// <summary>Crea un timer con duraciones en minutos para que los tests se lean solos.</summary>
    private static PomodoroTimer CrearTimer(int focoMinutos = 25, int descansoMinutos = 5, int ciclos = 4) =>
        new(new PomodoroPlan(
            TimeSpan.FromMinutes(focoMinutos),
            TimeSpan.FromMinutes(descansoMinutos),
            ciclos));

    [Fact]
    public void Constructor_ArrancaEnElPrimerFocoSinTiempoConsumido()
    {
        var timer = CrearTimer();

        Assert.Equal(PomodoroPlan.Default, timer.Plan);
        Assert.Equal(Phase.Focus, timer.Phase);
        Assert.Equal(1, timer.Cycle);
        Assert.Equal(TimeSpan.FromMinutes(25), timer.Remaining);
        Assert.Equal(TimeSpan.FromMinutes(25), timer.PhaseDuration);
        Assert.False(timer.IsCompleted);
        Assert.Equal(0, timer.CompletedFocusSessions);
        Assert.Equal(TimeSpan.Zero, timer.FocusedTime);
        Assert.Equal(0.0, timer.Progress, 3);
    }

    [Fact]
    public void Constructor_ValidaElPlan()
    {
        var planInvalido = new PomodoroPlan(TimeSpan.Zero, TimeSpan.FromMinutes(5), 4);

        Assert.Throws<ArgumentOutOfRangeException>(() => new PomodoroTimer(planInvalido));
    }

    [Fact]
    public void Tick_DescuentaElTiempoYAvazaElProgreso()
    {
        var timer = CrearTimer();

        var events = timer.Tick(TimeSpan.FromMinutes(10));

        Assert.Empty(events);
        Assert.Equal(TimeSpan.FromMinutes(15), timer.Remaining);
        Assert.Equal(10.0 / 25.0, timer.Progress, 3);
        Assert.Equal(Phase.Focus, timer.Phase);
        Assert.Equal(1, timer.Cycle);
        Assert.False(timer.IsCompleted);
    }

    [Fact]
    public void Tick_ConTiempoCero_NoCambiaElEstado()
    {
        var timer = CrearTimer();

        var events = timer.Tick(TimeSpan.Zero);

        Assert.Empty(events);
        Assert.Equal(TimeSpan.FromMinutes(25), timer.Remaining);
        Assert.Equal(0.0, timer.Progress, 3);
        Assert.Equal(0, timer.CompletedFocusSessions);
    }

    [Fact]
    public void Tick_ConTiempoNegativo_Lanza()
    {
        var timer = CrearTimer();

        Assert.Throws<ArgumentOutOfRangeException>(() => timer.Tick(TimeSpan.FromSeconds(-1)));
        Assert.Equal(TimeSpan.FromMinutes(25), timer.Remaining);
    }

    [Fact]
    public void Tick_CompletarFoco_EmiteFaseCompletadaYArrancaElDescanso()
    {
        var timer = CrearTimer();

        var events = timer.Tick(TimeSpan.FromMinutes(25));

        var evento = Assert.Single(events);
        Assert.Equal(TimerEventType.PhaseCompleted, evento.Type);
        Assert.Equal(Phase.Focus, evento.CompletedPhase);
        Assert.Equal(Phase.Break, evento.NextPhase);
        Assert.Equal(1, evento.Cycle);

        Assert.Equal(Phase.Break, timer.Phase);
        Assert.Equal(TimeSpan.FromMinutes(5), timer.Remaining);
        Assert.Equal(TimeSpan.FromMinutes(5), timer.PhaseDuration);
        Assert.Equal(1, timer.CompletedFocusSessions);
        Assert.Equal(0.0, timer.Progress, 3);
        Assert.Equal(1, timer.Cycle);
        Assert.False(timer.IsCompleted);
    }

    [Fact]
    public void Tick_CompletarDescanso_EmiteFaseCompletadaEIniciaElSiguienteFoco()
    {
        var timer = CrearTimer();
        timer.Tick(TimeSpan.FromMinutes(25));

        var events = timer.Tick(TimeSpan.FromMinutes(5));

        var evento = Assert.Single(events);
        Assert.Equal(TimerEventType.PhaseCompleted, evento.Type);
        Assert.Equal(Phase.Break, evento.CompletedPhase);
        Assert.Equal(Phase.Focus, evento.NextPhase);
        Assert.Equal(1, evento.Cycle); // ciclo del foco que ya terminó

        Assert.Equal(Phase.Focus, timer.Phase);
        Assert.Equal(2, timer.Cycle);
        Assert.Equal(TimeSpan.FromMinutes(25), timer.Remaining);
        Assert.Equal(TimeSpan.FromMinutes(25), timer.PhaseDuration);
        Assert.Equal(1, timer.CompletedFocusSessions);
        Assert.Equal(0.0, timer.Progress, 3);
    }

    [Fact]
    public void Tick_AlCompletarUnaFase_ElProgresoLlegaCasiAUnoYVuelveACero()
    {
        var timer = CrearTimer();

        // Se consume hasta un instante antes de terminar el foco.
        timer.Tick(TimeSpan.FromMinutes(25) - TimeSpan.FromSeconds(1));

        Assert.Equal(1.0 - (1.0 / 1500.0), timer.Progress, 3);
        Assert.Equal(TimeSpan.FromSeconds(1), timer.Remaining);

        timer.Tick(TimeSpan.FromSeconds(1));

        // Ya arrancó el descanso: el progreso vuelve a cero.
        Assert.Equal(Phase.Break, timer.Phase);
        Assert.Equal(0.0, timer.Progress, 3);
    }

    [Fact]
    public void Tick_ConExcedenteGrande_AtraviesaVariasFasesEnOrden()
    {
        var timer = CrearTimer(ciclos: 3);

        // 25 de foco + 5 de descanso + 25 de foco + 5 de descanso + 3 del tercer foco.
        var events = timer.Tick(TimeSpan.FromMinutes(63));

        Assert.Equal(4, events.Count);

        Assert.Equal((TimerEventType.PhaseCompleted, Phase.Focus, Phase.Break, 1), Resumir(events[0]));
        Assert.Equal((TimerEventType.PhaseCompleted, Phase.Break, Phase.Focus, 1), Resumir(events[1]));
        Assert.Equal((TimerEventType.PhaseCompleted, Phase.Focus, Phase.Break, 2), Resumir(events[2]));
        Assert.Equal((TimerEventType.PhaseCompleted, Phase.Break, Phase.Focus, 2), Resumir(events[3]));

        Assert.Equal(Phase.Focus, timer.Phase);
        Assert.Equal(3, timer.Cycle);
        Assert.Equal(TimeSpan.FromMinutes(22), timer.Remaining);
        Assert.Equal(2, timer.CompletedFocusSessions);
        Assert.False(timer.IsCompleted);
    }

    [Fact]
    public void Tick_QueSobrepasaElUltimoFoco_CierraLaSesionEIgnoraElExcedente()
    {
        var timer = CrearTimer(ciclos: 2);

        // 25 + 5 + 25 = 55; se piden 70, así que sobran 15 que deben descartarse.
        var events = timer.Tick(TimeSpan.FromMinutes(70));

        Assert.Equal(3, events.Count);
        Assert.Equal(TimerEventType.SessionCompleted, events[^1].Type);
        Assert.Equal((TimerEventType.SessionCompleted, Phase.Focus, (Phase?)null, 2), Resumir(events[^1]));

        Assert.True(timer.IsCompleted);
        Assert.Equal(Phase.Focus, timer.Phase);
        Assert.Equal(TimeSpan.Zero, timer.Remaining);
        Assert.Equal(2, timer.CompletedFocusSessions);
        Assert.Equal(1.0, timer.Progress, 3);
    }

    [Fact]
    public void SesionCompleta_EmiteSessionCompletedUnaSolaVezYNoArrancaDescansoFinal()
    {
        var timer = CrearTimer(ciclos: 3);
        var todos = new List<TimerEvent>();

        while (!timer.IsCompleted)
        {
            todos.AddRange(timer.Skip());
        }

        var eventosDeSesion = todos.FindAll(e => e.Type == TimerEventType.SessionCompleted);
        var sesion = Assert.Single(eventosDeSesion);

        Assert.Equal(Phase.Focus, sesion.CompletedPhase);
        Assert.Null(sesion.NextPhase);
        Assert.Equal(3, sesion.Cycle);

        // 3 focos + 2 descansos completados: el último foco no abre descanso.
        Assert.Equal(5, todos.Count);
        Assert.Equal(TimerEventType.SessionCompleted, todos[^1].Type);

        Assert.True(timer.IsCompleted);
        Assert.Equal(Phase.Focus, timer.Phase);
        Assert.Equal(TimeSpan.Zero, timer.Remaining);
        Assert.Equal(3, timer.CompletedFocusSessions);
        Assert.Equal(TimeSpan.FromMinutes(75), timer.FocusedTime);
        Assert.Equal(1.0, timer.Progress, 3);
    }

    [Fact]
    public void Skip_CompletaLaFaseActualComoSiHubieraTerminado()
    {
        var timer = CrearTimer();

        var events = timer.Skip();

        var evento = Assert.Single(events);
        Assert.Equal(TimerEventType.PhaseCompleted, evento.Type);
        Assert.Equal(Phase.Focus, evento.CompletedPhase);
        Assert.Equal(Phase.Break, evento.NextPhase);

        Assert.Equal(Phase.Break, timer.Phase);
        Assert.Equal(TimeSpan.FromMinutes(5), timer.Remaining);
        Assert.Equal(1, timer.CompletedFocusSessions);
    }

    [Fact]
    public void Skip_EnElDescanso_IniciaElSiguienteFoco()
    {
        var timer = CrearTimer();
        timer.Skip();

        var events = timer.Skip();

        var evento = Assert.Single(events);
        Assert.Equal(Phase.Break, evento.CompletedPhase);
        Assert.Equal(Phase.Focus, evento.NextPhase);

        Assert.Equal(Phase.Focus, timer.Phase);
        Assert.Equal(2, timer.Cycle);
        Assert.Equal(TimeSpan.FromMinutes(25), timer.Remaining);
    }

    [Fact]
    public void Skip_ConLaSesionCompleta_NoHaceNada()
    {
        var timer = CrearTimer(ciclos: 1);
        timer.Skip();

        Assert.True(timer.IsCompleted);

        Assert.Empty(timer.Skip());
        Assert.Equal(TimeSpan.Zero, timer.Remaining);
        Assert.Equal(1, timer.CompletedFocusSessions);
    }

    [Fact]
    public void FocusedTime_EsLaDuracionDelFocoPorLasSesionesCompletadas()
    {
        var timer = CrearTimer();

        timer.Skip(); // foco 1
        timer.Skip(); // descanso 1
        timer.Skip(); // foco 2

        Assert.Equal(2, timer.CompletedFocusSessions);
        Assert.Equal(TimeSpan.FromMinutes(50), timer.FocusedTime);
        Assert.Equal(timer.Plan.FocusDuration * timer.CompletedFocusSessions, timer.FocusedTime);
    }

    [Fact]
    public void Tick_DespuesDeCompletarLaSesion_DevuelveListaVacia()
    {
        var timer = CrearTimer(ciclos: 1);
        timer.Tick(TimeSpan.FromMinutes(25));

        var events = timer.Tick(TimeSpan.FromMinutes(10));

        Assert.Empty(events);
        Assert.True(timer.IsCompleted);
        Assert.Equal(Phase.Focus, timer.Phase);
        Assert.Equal(TimeSpan.Zero, timer.Remaining);
        Assert.Equal(1, timer.CompletedFocusSessions);
        Assert.Equal(TimeSpan.FromMinutes(25), timer.FocusedTime);
        Assert.Equal(1.0, timer.Progress, 3);
    }

    /// <summary>
    /// Reduce un evento a una tupla comparable, para poder afirmar tipo, fases
    /// y ciclo en una sola línea.
    /// </summary>
    private static (TimerEventType, Phase, Phase?, int) Resumir(TimerEvent evento) =>
        (evento.Type, evento.CompletedPhase, evento.NextPhase, evento.Cycle);
}
