using CounterStrikeSharp.API;
using CounterStrikeSharp.API.Core;
using CS2MenuManager.API.Enum;
using CS2MenuManager.API.Interface;
using CS2MenuManager.API.Menu;

namespace CS2MenuManager.API.Class;

/// <summary>
/// Represents a base menu with common properties and methods.
/// </summary>
/// <param name="title">The title of the menu.</param>
/// <param name="plugin">The plugin associated with the menu.</param>
public abstract partial class BaseMenu(string title, BasePlugin plugin) : IMenu
{
    /// <summary>
    /// Gets or sets the title of the menu.
    /// </summary>
    public string Title { get; set; } = title;

    /// <summary>
    /// Gets the list of item options in the menu.
    /// </summary>
    public List<ItemOption> ItemOptions { get; internal set; } = [];

    /// <summary>
    /// Gets or sets a value indicating whether the menu has an exit button.
    /// </summary>
    public bool ExitButton { get; set; } = true;

    /// <summary>
    /// Gets or sets the time duration for which the menu is displayed.
    /// </summary>
    [Obsolete("Pass the duration via Display(player, time). This menu-level property is no longer used for the auto-close timer (the instance's MenuTime is) and will be removed in a future version.")]
    public int MenuTime { get; set; }

    /// <summary>
    /// Gets or sets the previous menu.
    /// </summary>
    public IMenu? PrevMenu { get; set; }

    /// <summary>
    /// Gets the plugin instance.
    /// </summary>
    public BasePlugin Plugin { get; } = plugin;

    /// <summary>
    /// Adds an item to the menu with a specified display text and selection action.
    /// </summary>
    /// <param name="display">The text to display for the item.</param>
    /// <param name="onSelect">The action to perform when the item is selected.</param>
    /// <param name="disableOption">The disable option for the item.</param>
    /// <returns>The created item option.</returns>
    public virtual ItemOption AddItem(string display, Action<CCSPlayerController, ItemOption> onSelect, DisableOption disableOption = DisableOption.None)
    {
        ItemOption option = new(display, disableOption, onSelect);
        ItemOptions.Add(option);
        return option;
    }

    /// <summary>
    /// Adds an item to the menu with a specified display text and disable option.
    /// </summary>
    /// <param name="display">The text to display for the item.</param>
    /// <param name="disableOption">The disable option for the item.</param>
    /// <returns>The created item option.</returns>
    public virtual ItemOption AddItem(string display, DisableOption disableOption)
    {
        ItemOption option = new(display, disableOption, null);
        ItemOptions.Add(option);
        return option;
    }

    /// <summary>
    /// Adds an on/off item. The value is kept per player.
    /// </summary>
    public virtual ToggleOption AddToggle(string display, bool defaultValue = false, Action<CCSPlayerController, bool>? onChange = null)
    {
        ToggleOption option = new(display, defaultValue, onChange);
        ItemOptions.Add(option);
        return option;
    }

    /// <summary>
    /// Adds a numeric item that moves between <paramref name="min"/> and <paramref name="max"/>. The value is kept per player.
    /// </summary>
    public virtual SliderOption AddSlider(string display, float min, float max, float defaultValue, float step = 1, Action<CCSPlayerController, float>? onChange = null)
    {
        SliderOption option = new(display, min, max, defaultValue, step, onChange);
        ItemOptions.Add(option);
        return option;
    }

    /// <summary>
    /// Adds an item that picks one entry from <paramref name="choices"/>. The value is kept per player.
    /// </summary>
    public virtual ChoiceOption AddChoice(string display, IEnumerable<string> choices, string? defaultChoice = null, Action<CCSPlayerController, string>? onChange = null)
    {
        ChoiceOption option = new(display, choices, defaultChoice, onChange);
        ItemOptions.Add(option);
        return option;
    }

    /// <summary>
    /// Displays the menu to a specific player for a specified duration.
    /// </summary>
    /// <param name="player">The player to whom the menu is displayed.</param>
    /// <param name="time">The duration for which the menu is displayed.</param>
    public abstract void Display(CCSPlayerController player, int time);

    /// <summary>
    /// Displays the menu to a specific player for a specified duration, starting from the given item.
    /// </summary>
    /// <param name="player">The player to whom the menu is displayed.</param>
    /// <param name="firstItem">First item to begin drawing from.</param>
    /// <param name="time">The duration for which the menu is displayed.</param>
    public abstract void DisplayAt(CCSPlayerController player, int firstItem, int time);

    /// <summary>
    /// Displays the menu to all players for a specified duration.
    /// </summary>
    /// <param name="time">The duration for which the menu is displayed.</param>
    public void DisplayToAll(int time)
    {
        List<CCSPlayerController> players = Utilities.GetPlayers();
        foreach (CCSPlayerController player in players.Where(player => !player.IsBot))
        {
            Display(player, time);
        }
    }

    /// <summary>
    /// Displays the menu to all players for a specified duration, starting from the given item.
    /// </summary>
    /// <param name="firstItem">First item to begin drawing from.</param>
    /// <param name="time">The duration for which the menu is displayed.</param>
    public void DisplayAtToAll(int firstItem, int time)
    {
        List<CCSPlayerController> players = Utilities.GetPlayers();
        foreach (CCSPlayerController player in players)
        {
            if (player.IsBot)
                continue;

            DisplayAt(player, firstItem, time);
        }
    }
}

/// <summary>
/// Represents a base menu instance with player-specific data.
/// </summary>
/// <param name="player">The player associated with this menu instance.</param>
/// <param name="menu">The menu associated with this instance.</param>
public abstract class BaseMenuInstance(CCSPlayerController player, IMenu menu) : IMenuInstance
{
    private bool _disposed;

    /// <summary>
    /// Gets or the player associated with this menu instance.
    /// </summary>
    public CCSPlayerController Player { get; } = player;

    /// <summary>
    /// Gets the display duration (in seconds) this instance was opened with; 0 means no auto-close.
    /// </summary>
    public int MenuTime { get; internal set; }

    /// <summary>
    /// Gets or sets the current page number of the menu.
    /// </summary>
    public int Page { get; protected set; }

    /// <summary>
    /// Gets or sets the current offset of the menu items.
    /// </summary>
    public int CurrentOffset { get; protected set; }

    /// <summary>
    /// Gets the number of items displayed per page.
    /// </summary>
    public virtual int NumPerPage => 7;

    /// <summary>
    /// Gets the number of menu items displayed per page.
    /// </summary>
    protected virtual int MenuItemsPerPage => NumPerPage;

    /// <summary>
    /// Gets the stack of previous page offsets.
    /// </summary>
    public Stack<int> PrevPageOffsets { get; } = new();

    /// <summary>
    /// Gets the menu associated with this instance.
    /// </summary>
    public IMenu Menu => menu;

    /// <summary>
    /// Gets a value indicating whether the menu has a previous button.
    /// </summary>
    protected bool HasPrevButton => Page > 0 || Menu.PrevMenu != null;

    /// <summary>
    /// Gets a value indicating whether the menu has a next button.
    /// </summary>
    protected virtual bool HasNextButton => Menu.ItemOptions.Count > MenuItemsPerPage && CurrentOffset + MenuItemsPerPage < Menu.ItemOptions.Count;

    /// <summary>
    /// Gets a value indicating whether the menu has an exit button.
    /// </summary>
    protected bool HasExitButton => Menu.ExitButton;

    internal int CurrentChoiceIndex;

    /// <summary>
    /// Whether this instance is driven by the shared <c>css_0</c>..<c>css_9</c> commands
    /// (chat / console / center-HTML menus). WASD menus use movement keys instead.
    /// </summary>
    internal virtual bool UsesKeyCommands => Menu is not WasdMenu;

    /// <summary>
    /// Called once per server tick by <see cref="MenuManager"/> while this instance is the
    /// player's active menu. Instances no longer register their own <c>OnTick</c> listener;
    /// one listener per plugin dispatches here.
    /// </summary>
    internal virtual void OnTickInternal() { }

    internal void PrevSubMenu()
    {
        menu.PrevMenu?.Display(Player, MenuTime);
    }

    /// <summary>
    /// Navigates to the next page of the menu.
    /// </summary>
    public void NextPage()
    {
        PrevPageOffsets.Push(CurrentOffset);
        CurrentOffset += MenuItemsPerPage;
        Page++;
        Display();
    }

    /// <summary>
    /// Navigates to the previous page of the menu.
    /// </summary>
    public void PrevPage()
    {
        Page--;
        CurrentOffset = PrevPageOffsets.Pop();
        Display();
    }

    /// <summary>
    /// Resets the menu to its initial state.
    /// </summary>
    public virtual void Reset()
    {
        CurrentChoiceIndex = 0;
        Page = 0;
        CurrentOffset = 0;
        PrevPageOffsets.Clear();
        Display();
    }

    /// <summary>
    /// Closes the menu.
    /// </summary>
    public virtual void Close(bool exitSound)
    {
        ((IDisposable)this).Dispose();
    }

    /// <summary>
    /// Displays the menu to the player.
    /// </summary>
    public virtual void Display() { }

    /// <summary>
    /// Handles key press events for the menu.
    /// </summary>
    /// <param name="player">The player who pressed the key.</param>
    /// <param name="key">The key that was pressed.</param>
    public virtual void OnKeyPress(CCSPlayerController player, int key)
    {
        if (player.Handle != Player.Handle)
            return;

        switch (key)
        {
            case 8 when HasPrevButton:
                if (Page > 0) PrevPage();
                else PrevSubMenu();
                break;
            case 9 when HasNextButton:
                NextPage();
                break;
            case 0 when HasExitButton:
                Close(true);
                break;
            default:
                HandleMenuItemSelection(key);
                break;
        }
    }

    internal void HandleMenuItemSelection(int key)
    {
        int menuItemIndex = CurrentOffset + key - 1;
        if (menuItemIndex < 0 || menuItemIndex >= Menu.ItemOptions.Count) return;

        ItemOption menuOption = Menu.ItemOptions[menuItemIndex];
        if (menuOption.DisableOption != DisableOption.None) return;

        HandleSelectAction(menuOption);
    }

    internal void HandleSelectAction(ItemOption menuOption)
    {
        menuOption.OnSelect?.Invoke(Player, menuOption);

        switch (menuOption.PostSelectAction)
        {
            case PostSelectAction.Close: Close(false); break;
            case PostSelectAction.Reset: Reset(); break;
            case PostSelectAction.Nothing: Display(); break;
            default: throw new NotImplementedException($"The PostSelectAction value '{menuOption.PostSelectAction}' is not implemented.");
        }
    }

    void IDisposable.Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    /// <summary>
    /// Disposes the menu instance.
    /// </summary>
    private void Dispose(bool disposing)
    {
        if (_disposed)
            return;

        if (disposing)
        {
            // Key commands, the disconnect hook and the tick listener are per-plugin
            // (MenuManager.EnsureHooks), so there is nothing native to tear down here.
            MenuManager.DisposeActiveMenu(Player);
        }

        _disposed = true;
    }
}
