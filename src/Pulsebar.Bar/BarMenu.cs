namespace Pulsebar.Bar;

internal static class BarMenu
{
    public static IReadOnlyList<BarCommand> GetCommands(BarMode mode, bool reservesSpace, bool hasUpdate)
    {
        var commands = GetCommands(mode, reservesSpace);

        return hasUpdate && mode != BarMode.Moving ? [BarCommand.Update, .. commands] : commands;
    }

    private static IReadOnlyList<BarCommand> GetCommands(BarMode mode, bool reservesSpace)
    {
        return mode switch
        {
            BarMode.Moving => [BarCommand.Fix, BarCommand.Exit],
            BarMode.Hidden =>
            [
                BarCommand.Show,
                BarCommand.Taskbar,
                BarCommand.Configure,
                BarCommand.About,
                BarCommand.Exit,
            ],
            _ =>
            [
                .. reservesSpace ? Array.Empty<BarCommand>() : [BarCommand.Move],
                BarCommand.ReserveSpace,
                BarCommand.Hide,
                BarCommand.Taskbar,
                BarCommand.Configure,
                BarCommand.About,
                BarCommand.Exit,
            ],
        };
    }

    public static IReadOnlyList<BarCommand> GetSubmenu(BarCommand command)
    {
        return command == BarCommand.Taskbar
            ? [BarCommand.NormalTaskbar, BarCommand.TransparentTaskbar, BarCommand.BlackTaskbar]
            : [];
    }

    public static string GetText(BarCommand command)
    {
        return command switch
        {
            BarCommand.Move => "Mover",
            BarCommand.Fix => "Fijar",
            BarCommand.ReserveSpace => "Barra completa",
            BarCommand.Hide => "Ocultar",
            BarCommand.Show => "Mostrar",
            BarCommand.Configure => "Configuración",
            BarCommand.About => "Acerca de",
            BarCommand.Exit => "Salir",
            BarCommand.Taskbar => "Barra de tareas",
            BarCommand.NormalTaskbar => "Normal",
            BarCommand.TransparentTaskbar => "Transparente",
            BarCommand.BlackTaskbar => "Negra",
            _ => throw new ArgumentOutOfRangeException(nameof(command)),
        };
    }
}
