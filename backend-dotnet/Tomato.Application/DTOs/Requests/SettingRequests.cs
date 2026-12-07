using System.Text.Json;

namespace Tomato.Application.DTOs.Requests;

public sealed record SettingEntryUpdate(string Key, string Value, string? Description = null);
