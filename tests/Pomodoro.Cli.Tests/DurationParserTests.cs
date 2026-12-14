using Pomodoro.Cli;

namespace Pomodoro.Cli.Tests;

/// <summary>
/// Pruebas del parser de duraciones (<c>--focus</c> y <c>--break</c>).
/// </summary>
public sealed class DurationParserTests
{
    [Theory]
    [InlineData("25", 1_500_000)]
    [InlineData("25m", 1_500_000)]
    [InlineData("90s", 90_000)]
    [InlineData("50ms", 50)]
    [InlineData("1h", 3_600_000)]
    [InlineData("2H", 7_200_000)]
    [InlineData(" 25m ", 1_500_000)]
    public void DuracionesValidas_SeInterpretanConSuUnidad(string text, int expectedMilliseconds)
    {
        Assert.True(DurationParser.TryParse(text, out var duration, out var error));
        Assert.Null(error);
        Assert.Equal(expectedMilliseconds, (int)Math.Round(duration.TotalMilliseconds));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("abc")]
    [InlineData("0")]
    [InlineData("0m")]
    [InlineData("-5")]
    [InlineData("-5m")]
    [InlineData("25x")]
    [InlineData("m")]
    [InlineData("1.5m")]
    [InlineData("25 m")]
    [InlineData("99999999999999999999h")]
    [InlineData("100000000000h")]
    public void DuracionesInvalidas_SeRechazanConMensaje(string text)
    {
        Assert.False(DurationParser.TryParse(text, out var duration, out var error));
        Assert.Equal(TimeSpan.Zero, duration);
        Assert.False(string.IsNullOrWhiteSpace(error));
    }

    [Fact]
    public void NumeroSinUnidad_SeInterpretaComoMinutos()
    {
        Assert.True(DurationParser.TryParse("25", out var duration, out _));

        Assert.Equal(TimeSpan.FromMinutes(25), duration);
    }
}
