using Pomodoro.Domain;

namespace Pomodoro.Domain.Tests;

/// <summary>
/// Tests del plan de sesión: son la configuración de entrada del timer, así que
/// si la validación deja pasar valores imposibles, el motor arranca con
/// duraciones nulas o sin ciclos.
/// </summary>
public sealed class PomodoroPlanTests
{
    [Fact]
    public void Default_UsaLosValoresClasicos()
    {
        var plan = PomodoroPlan.Default;

        Assert.Equal(TimeSpan.FromMinutes(25), plan.FocusDuration);
        Assert.Equal(TimeSpan.FromMinutes(5), plan.BreakDuration);
        Assert.Equal(4, plan.Cycles);
    }

    [Fact]
    public void Validate_PlanValido_NoLanza()
    {
        var plan = new PomodoroPlan(TimeSpan.FromMinutes(1), TimeSpan.FromSeconds(30), 1);

        plan.Validate();
    }

    [Theory]
    [InlineData(0, 5, 4)]     // foco nulo
    [InlineData(-1, 5, 4)]    // foco negativo
    [InlineData(25, 0, 4)]    // descanso nulo
    [InlineData(25, -5, 4)]   // descanso negativo
    [InlineData(25, 5, 0)]    // sin ciclos
    [InlineData(25, 5, -2)]   // ciclos negativos
    public void Validate_RechazaDuracionesYCyclesInvalidos(int focoMinutos, int descansoMinutos, int ciclos)
    {
        var plan = new PomodoroPlan(
            TimeSpan.FromMinutes(focoMinutos),
            TimeSpan.FromMinutes(descansoMinutos),
            ciclos);

        Assert.Throws<ArgumentOutOfRangeException>(plan.Validate);
    }

    [Fact]
    public void Validate_IndicaQueDuracionEsLaInvalida()
    {
        var focoInvalido = new PomodoroPlan(TimeSpan.Zero, TimeSpan.FromMinutes(5), 4);
        var descansoInvalido = new PomodoroPlan(TimeSpan.FromMinutes(25), TimeSpan.Zero, 4);

        var errorFoco = Assert.Throws<ArgumentOutOfRangeException>(focoInvalido.Validate);
        var errorDescanso = Assert.Throws<ArgumentOutOfRangeException>(descansoInvalido.Validate);

        Assert.Equal("FocusDuration", errorFoco.ParamName);
        Assert.Equal("BreakDuration", errorDescanso.ParamName);
    }
}
