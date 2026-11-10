using WindexBar.Core.Models;
using WindexBar.Core.Providers.Codex;

namespace WindexBar.Core.Presentation;

public sealed record GaugeWindowDisplay(string Percent, string Detail, double TargetValue, bool IsVisible)
{
    public DateTimeOffset? ResetsAt { get; init; }
}

public sealed record HudDisplayModel(
    string Header,
    string Meta,
    string Error,
    string Account,
    GaugeWindowDisplay Current,
    GaugeWindowDisplay Weekly,
    bool IsFastServiceTier);

public static class HudDisplayModelFactory
{
    public static HudDisplayModel Create(
        UsageSnapshot? snapshot,
        string? lastError,
        bool providerDisabled,
        string language,
        DateTimeOffset now)
    {
        var activeModel = snapshot?.ActiveModel;
        var currentSessionModel = FindCurrentSessionModel(snapshot?.Models, activeModel);
        var current = currentSessionModel is null ? snapshot?.Primary : currentSessionModel.Current;
        var weekly = currentSessionModel is null ? snapshot?.Secondary : currentSessionModel.Weekly;
        var hasRateLimitDisplay = currentSessionModel is not null
            || snapshot?.Primary is not null
            || snapshot?.Secondary is not null;
        var header = hasRateLimitDisplay ? FormatHeader(activeModel) : "Codex";

        return new HudDisplayModel(
            header,
            providerDisabled ? Text(language, "Provider disabled", "제공자 비활성화") : lastError ?? string.Empty,
            lastError ?? string.Empty,
            FormatIdentity(snapshot?.Identity, language),
            FormatWindow(current, language, now, visibleWhenMissing: false),
            FormatWindow(weekly, language, now, visibleWhenMissing: true),
            string.Equals(activeModel?.ServiceTier, "fast", StringComparison.OrdinalIgnoreCase));
    }

    private static GaugeWindowDisplay FormatWindow(
        RateWindow? window,
        string language,
        DateTimeOffset now,
        bool visibleWhenMissing)
    {
        if (window is null)
        {
            var unknown = Text(language, "unknown", "알 수 없음");
            return new GaugeWindowDisplay(unknown, unknown, 0, visibleWhenMissing);
        }

        var reset = window.ResetsAt is null
            ? string.Empty
            : IsKorean(language)
                ? $", 초기화 {FormatResetDescription(window.ResetsAt.Value, language, now)}"
                : $", resets {FormatResetDescription(window.ResetsAt.Value, language, now)}";
        var detail = IsKorean(language)
            ? $"{window.UsedPercent:0.#}% 사용{reset}"
            : $"Used {window.UsedPercent:0.#}%{reset}";
        return new GaugeWindowDisplay($"{window.RemainingPercent:0.#}%", detail, window.RemainingPercent, true)
        {
            ResetsAt = window.ResetsAt
        };
    }

    private static string FormatResetDescription(DateTimeOffset resetsAt, string language, DateTimeOffset now)
    {
        var delta = resetsAt - now;
        if (delta.TotalSeconds <= 0)
        {
            return Text(language, "now", "지금");
        }

        if (delta.TotalHours >= 24)
        {
            var days = delta.TotalDays >= 10 ? Math.Round(delta.TotalDays) : Math.Round(delta.TotalDays, 1);
            return IsKorean(language) ? $"{days:0.#}일 후" : $"in {days:0.#}d";
        }

        if (delta.TotalHours >= 1)
        {
            var hours = Math.Max(1, (int)Math.Round(delta.TotalHours));
            return IsKorean(language) ? $"{hours}시간 후" : $"in {hours}h";
        }

        var minutes = Math.Max(1, (int)Math.Round(delta.TotalMinutes));
        return IsKorean(language) ? $"{minutes}분 후" : $"in {minutes}m";
    }

    private static string FormatIdentity(ProviderIdentitySnapshot? identity, string language)
    {
        var unknown = Text(language, "unknown", "알 수 없음");
        if (identity is null || (string.IsNullOrWhiteSpace(identity.AccountEmail) && string.IsNullOrWhiteSpace(identity.LoginMethod)))
        {
            return unknown;
        }

        if (string.IsNullOrWhiteSpace(identity.AccountEmail))
        {
            return identity.LoginMethod ?? unknown;
        }

        return string.IsNullOrWhiteSpace(identity.LoginMethod)
            ? identity.AccountEmail
            : $"{identity.AccountEmail} ({identity.LoginMethod})";
    }

    internal static ModelUsageSnapshot? FindCurrentSessionModel(
        IReadOnlyList<ModelUsageSnapshot>? models,
        CodexModelSelection? activeModel)
    {
        var modelsWithLimits = models?.Where(model => model.HasRateLimitWindows).ToArray() ?? [];
        if (modelsWithLimits.Length == 0)
        {
            return null;
        }

        if (activeModel is not null)
        {
            var matching = modelsWithLimits.FirstOrDefault(model =>
                IsSameModelName(model.ModelName, activeModel.Model)
                || IsSameModelName(model.ModelName, activeModel.DisplayName));
            if (matching is not null)
            {
                return matching;
            }
        }

        return modelsWithLimits.FirstOrDefault(model => IsGenericCodexModel(model.ModelName))
            ?? modelsWithLimits[0];
    }

    private static bool IsSameModelName(string lhs, string rhs) =>
        string.Equals(CodexModelNaming.NormalizeModelKey(lhs), CodexModelNaming.NormalizeModelKey(rhs), StringComparison.OrdinalIgnoreCase);

    private static bool IsGenericCodexModel(string modelName) =>
        string.Equals(modelName.Trim(), "Codex", StringComparison.OrdinalIgnoreCase);

    private static string FirstNonBlank(params string?[] values) =>
        values.FirstOrDefault(value => !string.IsNullOrWhiteSpace(value)) ?? string.Empty;

    private static string FormatHeader(CodexModelSelection? activeModel)
    {
        var header = FirstNonBlank(activeModel?.DisplayName, activeModel?.Model, "Codex");
        const string fastSuffix = " Fast";
        return string.Equals(activeModel?.ServiceTier, "fast", StringComparison.OrdinalIgnoreCase)
            && header.EndsWith(fastSuffix, StringComparison.OrdinalIgnoreCase)
                ? header[..^fastSuffix.Length]
                : header;
    }

    private static bool IsKorean(string language) =>
        string.Equals(language, "ko", StringComparison.OrdinalIgnoreCase);

    private static string Text(string language, string english, string korean) =>
        IsKorean(language) ? korean : english;
}
