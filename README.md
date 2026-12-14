# pomodoro-cli

CLI en **.NET 10** para correr sesiones **Pomodoro** desde la terminal: bloques de foco y descanso, barra de progreso en vivo, controles de teclado y códigos de salida pensados para scripts.

No tiene dependencias externas (ni siquiera `System.CommandLine`): el parseo, el render y el bucle temporal son código propio sobre la BCL.

```console
$ pomodoro --focus 25m --break 5m --cycles 2
Focus 1/2 · 25:00
Focus session complete
Break 1/2 · 05:00
Break complete
Focus 2/2 · 25:00
Focus session complete
Session complete · 2 focus sessions · 50m focused
```

En una terminal real la misma corrida se ve en **una sola línea que se redibuja**:

```text
Focus 1/2  ████████████░░░░░░░░░░░░  14:32  space pause · s skip · q quit
```

Cuando la salida está redirigida (un pipe, un archivo, un test) el CLI apaga los colores y el `\r`, y emite una línea por fase: la salida es determinista y fácil de parsear.

---

## Instalación

Requisitos: **.NET SDK 10**.

Desde la raíz del repositorio:

```bash
dotnet build -c Release
```

Para ejecutarlo sin instalar nada:

```bash
dotnet run --project src/Pomodoro.Cli -- --focus 50m --break 10m --cycles 2
```

Aceptá que `dotnet run` recompila en cada arranque (un par de segundos). Para uso diario conviene el ejecutable ya compilado:

```bash
./src/Pomodoro.Cli/bin/Release/net10.0/pomodoro --help
```

### Instalarlo como comando global

El proyecto se empaqueta como `dotnet tool`:

```bash
dotnet pack src/Pomodoro.Cli -c Release -o ./nupkg
dotnet tool install --global pomodoro-cli --add-source ./nupkg

pomodoro --version   # pomodoro 1.0.0
```

Para desinstalarlo: `dotnet tool uninstall --global pomodoro-cli`.

---

## Uso

```
pomodoro [opciones]
```

| Opción | Efecto |
| --- | --- |
| `--focus <duración>` | Duración de cada bloque de foco. Por defecto `25m` |
| `--break <duración>` | Duración de cada descanso. Por defecto `5m` |
| `--cycles <n>` | Cantidad de sesiones de foco. Por defecto `4` |
| `--no-color` | Desactiva los colores ANSI (también si `NO_COLOR` está seteada) |
| `--no-input` | Desactiva los controles de teclado |
| `-h`, `--help` | Muestra la ayuda |
| `--version` | Muestra la versión |

Las opciones con valor aceptan las dos formas: `--focus 25m` y `--focus=25m`.

### Duraciones

Un número entero con unidad opcional: `ms`, `s`, `m` o `h`. Un número **sin unidad se interpreta como minutos**, así que `25` y `25m` son lo mismo.

```bash
pomodoro --focus 90s --break 20s --cycles 3   # ideal para probar
pomodoro --focus 50m --break 10m --cycles 2
pomodoro --focus=1h --break=15m --cycles=1
```

Se rechazan el texto libre, el cero y los negativos.

### Controles

Solo se activan cuando la entrada es una terminal interactiva (y no pasaste `--no-input`):

| Tecla | Efecto |
| --- | --- |
| `space` | Pausa o reanuda la fase actual (mientras está pausada no corre el tiempo) |
| `s` | Salta la fase actual |
| `q` | Corta la sesión y muestra lo completado |
| `Ctrl+C` | Corta de inmediato y sale con `130` |

### Exit codes

| Código | Significado |
| --- | --- |
| `0` | La sesión se completó, o la cortaste con `q` |
| `2` | Error de uso: opción desconocida, valor inválido o valor faltante |
| `130` | Interrumpida con `Ctrl+C` |

Pensado para scripts:

```bash
pomodoro --no-input --no-color --cycles 1 --focus 25m || echo "sesión interrumpida"
```

### Cómo se ve una sesión

- **Foco**: verde. **Descanso**: cyan. **Pausa**: amarillo. La barra de progreso va en gris (`dim`) y tiene 24 caracteres.
- El tiempo restante se muestra como `mm:ss` (o en milisegundos si la fase dura menos de un segundo).
- Al terminar cada fase se imprime un aviso (`Focus session complete`, `Break complete`).
- El resumen final es `Session complete · N focus sessions · Xm focused` (o `1h 05m focused` si pasa de la hora). Si cortaste antes, empieza con `Stopped early`.

---

## Arquitectura

```
src/
├── Pomodoro.Domain   # PomodoroPlan, PomodoroTimer y TimerEvent: el motor puro
└── Pomodoro.Cli      # Parseo de args, bucle temporal, render y exit codes
tests/
├── Pomodoro.Domain.Tests
└── Pomodoro.Cli.Tests
```

La dirección de dependencias es hacia adentro: `Cli → Domain`. El dominio no conoce la terminal, no usa relojes ni hilos: el tiempo entra únicamente por `Tick(elapsed)` o por `Skip()`, lo que lo hace determinista y trivial de testear. El CLI aporta el `Stopwatch`, el `CancellationToken` de `Ctrl+C` y el render.

Dentro del CLI cada pieza tiene una responsabilidad:

- `CliOptions` / `DurationParser`: gramática y validación de argumentos.
- `SessionRunner`: bucle temporal; traduce los eventos del dominio en avisos del render.
- `SessionRenderer` (`LiveSessionRenderer` y `PlainSessionRenderer`): una línea redibujada en terminal, líneas sueltas cuando la salida está redirigida.
- `HelpText` y `SessionText`: textos y formato, separados para poder testearlos.

Todo el flujo vive en `CliApplication.RunAsync(args, stdout, stderr, stdin, cancellationToken)`, así que los tests lo ejercitan con `StringWriter` / `StringReader` sin lanzar procesos.

---

## Tests

```bash
dotnet test
```

Los tests del CLI cubren la ayuda y la versión, los errores de uso (duración inválida, `--cycles 0`, opción desconocida, valor faltante), el parseo de duraciones (`25` = `25m`, `90s`, `50ms`, `1h`), una sesión rápida de extremo a extremo (`--focus 10ms --break 10ms --cycles 2`) y el formato del resumen final.
