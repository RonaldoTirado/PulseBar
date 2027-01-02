using System.Text.Json;
using Pulsebar.Core.Settings;

namespace Pulsebar.Storage;

internal static class SettingsJsonWriter
{
    private static readonly JsonWriterOptions Options = new() { Indented = true };

    public static void Write(Stream stream, BarSettings settings)
    {
        using var writer = new Utf8JsonWriter(stream, Options);

        writer.WriteStartObject();
        WriteThresholds(writer, settings);
        writer.WriteString(
            SettingsFields.Background,
            SettingsFields.Backgrounds.Single(pair => pair.Key == settings.Background).Value);
        WriteHiddenComponents(writer, settings.Visibility);
        writer.WriteBoolean(SettingsFields.ReservesSpace, settings.ReservesSpace);
        writer.WriteBoolean(SettingsFields.ShowsInternet, settings.ShowsInternet);
        writer.WriteBoolean(SettingsFields.ShowsDateTime, settings.ShowsDateTime);
        writer.WriteBoolean(SettingsFields.CentersWindow, settings.CentersWindow);
        writer.WriteBoolean(SettingsFields.SearchesUpdates, settings.SearchesUpdates);
        writer.WriteString(
            SettingsFields.TaskbarBackground,
            SettingsFields.TaskbarBackgrounds.Single(pair => pair.Key == settings.TaskbarBackground).Value);
        WritePlacement(writer, settings.Placement);
        writer.WriteEndObject();
    }

    private static void WriteThresholds(Utf8JsonWriter writer, BarSettings settings)
    {
        writer.WriteStartObject(SettingsFields.Thresholds);

        foreach (var (metric, name) in SettingsFields.Metrics)
        {
            var thresholds = settings.GetThresholds(metric);

            writer.WriteStartObject(name);
            writer.WriteNumber(SettingsFields.High, thresholds.High);
            writer.WriteNumber(SettingsFields.Critical, thresholds.Critical);
            writer.WriteEndObject();
        }

        writer.WriteEndObject();
    }

    private static void WritePlacement(Utf8JsonWriter writer, BarPlacement placement)
    {
        writer.WriteStartObject(SettingsFields.Placement);
        writer.WriteString(
            SettingsFields.Anchor,
            SettingsFields.Anchors.Single(pair => pair.Key == placement.Anchor).Value);

        if (placement.MonitorId is not null)
        {
            writer.WriteString(SettingsFields.Monitor, placement.MonitorId);
        }

        writer.WriteStartObject(SettingsFields.Positions);

        foreach (var (monitorId, position) in placement.Positions.OrderBy(pair => pair.Key, StringComparer.Ordinal))
        {
            writer.WriteStartObject(monitorId);
            writer.WriteNumber(SettingsFields.Left, position.Left);
            writer.WriteNumber(SettingsFields.Top, position.Top);
            writer.WriteEndObject();
        }

        writer.WriteEndObject();
        writer.WriteEndObject();
    }

    private static void WriteHiddenComponents(Utf8JsonWriter writer, ComponentVisibility visibility)
    {
        writer.WriteStartArray(SettingsFields.HiddenComponents);

        foreach (var id in visibility.HiddenIds.Order(StringComparer.Ordinal))
        {
            writer.WriteStringValue(id);
        }

        writer.WriteEndArray();
    }
}
