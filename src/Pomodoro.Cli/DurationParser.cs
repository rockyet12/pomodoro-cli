namespace Pomodoro.Cli;

/// <summary>
/// Parser de duraciones para <c>--focus</c> y <c>--break</c>.
///
/// Gramática: un número entero no negativo seguido, opcionalmente, de una
/// unidad (<c>ms</c>, <c>s</c>, <c>m</c>, <c>h</c>). Un número sin unidad se
/// interpreta como minutos, así que <c>25</c> y <c>25m</c> son equivalentes.
/// El cero, los negativos y el texto libre se rechazan.
/// </summary>
internal static class DurationParser
{
    /// <summary>
    /// Intenta interpretar <paramref name="text"/> como duración.
    /// </summary>
    /// <param name="text">Texto tal como llegó por la línea de comandos.</param>
    /// <param name="duration">Duración resultante, o <see cref="TimeSpan.Zero"/> si falló.</param>
    /// <param name="error">Motivo del rechazo (en inglés, como el resto de la UI), o null si todo bien.</param>
    /// <returns><c>true</c> si la duración es válida y mayor que cero.</returns>
    public static bool TryParse(string? text, out TimeSpan duration, out string? error)
    {
        duration = TimeSpan.Zero;
        error = null;

        var span = text.AsSpan().Trim();

        if (span.IsEmpty)
        {
            error = "expected a duration such as 25m, 90s or 1h";
            return false;
        }

        var digits = 0;
        while (digits < span.Length && char.IsAsciiDigit(span[digits]))
        {
            digits++;
        }

        if (digits == 0 || !long.TryParse(span[..digits], out var amount))
        {
            error = $"'{span}' is not a duration (use a whole number with an optional unit: ms, s, m, h)";
            return false;
        }

        if (amount <= 0)
        {
            error = $"'{span}' must be greater than zero";
            return false;
        }

        var unit = span[digits..].ToString().ToLowerInvariant();

        try
        {
            switch (unit)
            {
                case "" or "m":
                    duration = TimeSpan.FromMinutes(amount);
                    break;
                case "ms":
                    duration = TimeSpan.FromMilliseconds(amount);
                    break;
                case "s":
                    duration = TimeSpan.FromSeconds(amount);
                    break;
                case "h":
                    duration = TimeSpan.FromHours(amount);
                    break;
                default:
                    error = $"'{span}' uses an unknown unit '{unit}' (valid units: ms, s, m, h)";
                    return false;
            }
        }
        catch (OverflowException)
        {
            error = $"'{span}' is out of the supported range";
            return false;
        }
        catch (ArgumentException)
        {
            // TimeSpan.FromMilliseconds rechaza valores no finitos.
            error = $"'{span}' is out of the supported range";
            return false;
        }

        if (duration <= TimeSpan.Zero)
        {
            error = $"'{span}' must be greater than zero";
            return false;
        }

        return true;
    }
}
