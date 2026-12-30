namespace Pulsebar.Bar;

internal static class BarMenu
{
    public static IReadOnlyList<BarCommand> GetCommands(BarMode mode, bool reservesSpace)
    {
        return mode switch
        {
            BarMode.Moving => [BarCommand.Fix, BarCommand.Exit],
            BarMode.Hidden => [BarCommand.Show, BarCommand.Configure, BarCommand.About, BarCommand.Exit],
            _ =>
            [
                .. reservesSpace ? Array.Empty<BarCommand>() : [BarCommand.Move],
                BarCommand.ReserveSpace,
                BarCommand.Hide,
                BarCommand.Configure,
                BarCommand.About,
                BarCommand.Exit,
            ],
        };
    }

    public static string GetText(BarCommand command)
    {
        return command switch
        {
            BarCommand.Move => "Mover",
            BarCommand.Fix => "Fijar",
            BarCommand.ReserveSpace => "Reservar espacio",
            BarCommand.Hide => "Ocultar",
            BarCommand.Show => "Mostrar",
            BarCommand.Configure => "Configuración",
            BarCommand.About => "Acerca de",
            BarCommand.Exit => "Salir",
            _ => throw new ArgumentOutOfRangeException(nameof(command)),
        };
    }
}
