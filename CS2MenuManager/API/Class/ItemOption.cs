using CounterStrikeSharp.API.Core;
using CS2MenuManager.API.Enum;

namespace CS2MenuManager.API.Class;

/// <summary>
/// Represents an item option in the menu.
/// </summary>
/// <param name="display">The display text for the item.</param>
/// <param name="option">The disable option for the item.</param>
/// <param name="onSelect">The action to perform when the item is selected.</param>
public class ItemOption(string display, DisableOption option, Action<CCSPlayerController, ItemOption>? onSelect)
{
    /// <summary>
    /// Gets or sets the display text for the item.
    /// </summary>
    public string Text { get; set; } = display;

    /// <summary>
    /// Gets or sets the disable option for the item.
    /// </summary>
    public DisableOption DisableOption { get; set; } = option;

    /// <summary>
    /// Gets or sets the action to execute after a menu item is selected.
    /// </summary>
    public PostSelectAction PostSelectAction { get; set; } = PostSelectAction.Close;

    /// <summary>
    /// Gets or sets the action to perform when the item is selected.
    /// </summary>
    public Action<CCSPlayerController, ItemOption>? OnSelect { get; set; } = onSelect;

    /// <summary>
    /// Gets the text a menu shows for this item to a given player.
    /// </summary>
    /// <param name="player">The player the menu is drawn for.</param>
    /// <param name="rich">True for menus drawn on screen (center HTML, WASD); false for chat and console.</param>
    public virtual string GetText(CCSPlayerController player, bool rich) => Text;

    /// <summary>
    /// Changes the item's value one step down (<paramref name="direction"/> below zero) or up.
    /// WASD menus call this for the page keys while the item is highlighted.
    /// </summary>
    /// <returns>True when the item consumed the key; false to let the menu change page instead.</returns>
    public virtual bool Adjust(CCSPlayerController player, int direction) => false;
}