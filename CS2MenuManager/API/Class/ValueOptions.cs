using CounterStrikeSharp.API.Core;
using CS2MenuManager.API.Enum;
using System.Globalization;

namespace CS2MenuManager.API.Class;

/// <summary>
/// Base class for menu items that hold a value (toggle, slider, choice) instead of only running an action.
/// </summary>
/// <remarks>
/// The value is tracked per player, so one menu definition can be shown to several players.
/// Set <see cref="ValueProvider"/> when the plugin keeps the state itself (for example in its
/// own player settings); the item then always shows that value.
/// Selecting the item steps the value forward, which is how chat, console and center-HTML menus
/// use it. WASD menus additionally change it with the page keys while the item is highlighted.
/// </remarks>
/// <typeparam name="T">The value type.</typeparam>
public abstract class ValueOption<T> : ItemOption
{
    private readonly Dictionary<ulong, T> _values = [];

    /// <summary>
    /// Initializes a new value item.
    /// </summary>
    protected ValueOption(string display, T defaultValue, Action<CCSPlayerController, T>? onChange)
        : base(display, DisableOption.None, null)
    {
        DefaultValue = defaultValue;
        OnChange = onChange;
        PostSelectAction = PostSelectAction.Nothing;
        OnSelect = (player, _) => Adjust(player, 1, wrap: true);
    }

    /// <summary>
    /// Gets or sets the value shown to a player who has not changed the item yet.
    /// </summary>
    public T DefaultValue { get; set; }

    /// <summary>
    /// Gets or sets an optional source of truth for the value. When set it is used instead of
    /// the value remembered by the item.
    /// </summary>
    public Func<CCSPlayerController, T>? ValueProvider { get; set; }

    /// <summary>
    /// Gets or sets the callback invoked after a player changed the value.
    /// </summary>
    public Action<CCSPlayerController, T>? OnChange { get; set; }

    /// <summary>
    /// Gets the current value for a player.
    /// </summary>
    public T GetValue(CCSPlayerController player)
    {
        if (ValueProvider != null)
            return ValueProvider(player);

        return _values.TryGetValue(player.SteamID, out T? value) ? value : DefaultValue;
    }

    /// <summary>
    /// Sets the value for a player and raises <see cref="OnChange"/> when it actually changed.
    /// </summary>
    public void SetValue(CCSPlayerController player, T value)
    {
        if (EqualityComparer<T>.Default.Equals(GetValue(player), value))
            return;

        _values[player.SteamID] = value;
        OnChange?.Invoke(player, value);
    }

    /// <inheritdoc/>
    public override bool Adjust(CCSPlayerController player, int direction)
    {
        if (DisableOption != DisableOption.None)
            return false;

        Adjust(player, direction, wrap: false);
        return true;
    }

    /// <inheritdoc/>
    public override string GetText(CCSPlayerController player, bool rich)
    {
        return $"{Text}: {FormatValue(GetValue(player), rich)}";
    }

    /// <summary>
    /// Moves the value one step. <paramref name="wrap"/> is true when the item was selected
    /// (the only input chat/console menus have), so stepping past the end starts over.
    /// </summary>
    protected abstract void Adjust(CCSPlayerController player, int direction, bool wrap);

    /// <summary>
    /// Formats the value. <paramref name="rich"/> is true for menus drawn on screen
    /// (center HTML, WASD) and false for chat and console, which get plain ASCII.
    /// </summary>
    protected abstract string FormatValue(T value, bool rich);
}

/// <summary>
/// An on/off menu item.
/// </summary>
public class ToggleOption(string display, bool defaultValue = false, Action<CCSPlayerController, bool>? onChange = null)
    : ValueOption<bool>(display, defaultValue, onChange)
{
    /// <inheritdoc/>
    protected override void Adjust(CCSPlayerController player, int direction, bool wrap)
    {
        // Select flips the value; the WASD page keys set it explicitly (left = off, right = on).
        SetValue(player, wrap ? !GetValue(player) : direction > 0);
    }

    /// <inheritdoc/>
    protected override string FormatValue(bool value, bool rich)
    {
        if (rich)
            return value ? "✔" : "✘";

        return value ? "[ON]" : "[OFF]";
    }
}

/// <summary>
/// A numeric menu item that moves between <see cref="Min"/> and <see cref="Max"/> in <see cref="Step"/> increments.
/// </summary>
public class SliderOption : ValueOption<float>
{
    private const int BarLength = 10;

    /// <summary>
    /// Initializes a new slider item.
    /// </summary>
    public SliderOption(string display, float min, float max, float defaultValue, float step = 1, Action<CCSPlayerController, float>? onChange = null)
        : base(display, Math.Clamp(defaultValue, Math.Min(min, max), Math.Max(min, max)), onChange)
    {
        Min = Math.Min(min, max);
        Max = Math.Max(min, max);
        Step = step > 0 ? step : 1;
    }

    /// <summary>
    /// Gets the lowest value.
    /// </summary>
    public float Min { get; }

    /// <summary>
    /// Gets the highest value.
    /// </summary>
    public float Max { get; }

    /// <summary>
    /// Gets the amount one key press changes the value by.
    /// </summary>
    public float Step { get; }

    /// <summary>
    /// Gets or sets the numeric format of the displayed value.
    /// </summary>
    public string Format { get; set; } = "0.##";

    /// <inheritdoc/>
    protected override void Adjust(CCSPlayerController player, int direction, bool wrap)
    {
        float current = GetValue(player);
        float next = current + (direction > 0 ? Step : -Step);

        if (wrap && current >= Max)
            next = Min;

        SetValue(player, Math.Clamp(next, Min, Max));
    }

    /// <inheritdoc/>
    protected override string FormatValue(float value, bool rich)
    {
        string number = value.ToString(Format, CultureInfo.InvariantCulture);
        if (!rich)
            return $"[{number}/{Max.ToString(Format, CultureInfo.InvariantCulture)}]";

        float range = Max - Min;
        int filled = range <= 0 ? BarLength : (int)Math.Round((value - Min) / range * BarLength);
        filled = Math.Clamp(filled, 0, BarLength);
        return $"{new string('■', filled)}{new string('□', BarLength - filled)} {number}";
    }
}

/// <summary>
/// A menu item that picks one entry from a fixed list.
/// </summary>
public class ChoiceOption : ValueOption<string>
{
    private readonly List<string> _choices;

    /// <summary>
    /// Initializes a new choice item.
    /// </summary>
    public ChoiceOption(string display, IEnumerable<string> choices, string? defaultChoice = null, Action<CCSPlayerController, string>? onChange = null)
        : base(display, string.Empty, onChange)
    {
        _choices = [.. choices];
        if (_choices.Count == 0)
            throw new ArgumentException("A choice item needs at least one choice.", nameof(choices));

        DefaultValue = defaultChoice != null && Choices.Contains(defaultChoice) ? defaultChoice : Choices[0];
    }

    /// <summary>
    /// Gets the available choices.
    /// </summary>
    public IReadOnlyList<string> Choices => _choices;

    /// <inheritdoc/>
    protected override void Adjust(CCSPlayerController player, int direction, bool wrap)
    {
        // A value coming from ValueProvider may not be in the list; IndexOf then gives -1 and
        // stepping lands on the first or last choice.
        int index = _choices.IndexOf(GetValue(player));
        int next = index + (direction > 0 ? 1 : -1);
        next = ((next % Choices.Count) + Choices.Count) % Choices.Count;
        SetValue(player, Choices[next]);
    }

    /// <inheritdoc/>
    protected override string FormatValue(string value, bool rich)
    {
        return rich ? $"◀ {value} ▶" : $"[{value}]";
    }
}
