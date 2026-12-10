using TheLastRoom.Core;

namespace TheLastRoom.Tests;

internal static class MainMenuTests
{
    internal static readonly (string Name, Action Run)[] Cases =
    [
        ("Menu focuses Start by default and Down moves through Options and Exit", KeyboardNavigation),
        ("Menu dispatches Start, fullscreen and Exit, and Escape returns from Options", KeyboardActivation),
        ("Projected mouse clicks activate the title and options buttons", ProjectedClicks),
        ("Pointer mapping rejects widescreen and tall-window black bars", LetterboxBars),
        ("A parked pointer leaves keyboard focus alone and a click uses its own position", ParkedPointer),
        ("Returning from a game selects Start on the title and allows a new game", ReturnFromGame),
    ];

    private static void KeyboardNavigation()
    {
        var menu = new MainMenu();
        ExpectFocus(menu, MenuScreen.Title, 0);

        Key(menu, navigation: 1);
        ExpectFocus(menu, MenuScreen.Title, 1);
        Key(menu, navigation: 1);
        ExpectFocus(menu, MenuScreen.Title, 2);
        Key(menu, navigation: 1);
        ExpectFocus(menu, MenuScreen.Title, 0);
        Key(menu, navigation: -1);
        ExpectFocus(menu, MenuScreen.Title, 2);
    }

    private static void KeyboardActivation()
    {
        var menu = new MainMenu();
        Require(Key(menu, confirm: true) == MenuAction.Start, "Confirming Start should begin a new run.");
        ExpectFocus(menu, MenuScreen.Playing, 0);
        Require(Key(menu, confirm: true) == MenuAction.None, "Playing must ignore further menu input.");

        menu = new MainMenu();
        Key(menu, navigation: 1);
        Require(Key(menu, confirm: true) == MenuAction.None, "Opening Options should change the menu screen only.");
        ExpectFocus(menu, MenuScreen.Options, 0);
        Require(Key(menu, confirm: true) == MenuAction.ToggleFullscreen, "The first option should toggle fullscreen.");
        ExpectFocus(menu, MenuScreen.Options, 0);
        Key(menu, back: true);
        ExpectFocus(menu, MenuScreen.Title, 1);
        Key(menu, navigation: 1);
        Require(Key(menu, confirm: true) == MenuAction.Exit, "Confirming Exit should request a safe exit.");
    }

    private static void ProjectedClicks()
    {
        var menu = new MainMenu();
        Require(Click(menu, ProjectButton(MenuScreen.Title, 0)) == MenuAction.Start,
            "The projected Start button should start the run.");
        ExpectFocus(menu, MenuScreen.Playing, 0);

        menu = new MainMenu();
        Click(menu, ProjectButton(MenuScreen.Title, 1));
        ExpectFocus(menu, MenuScreen.Options, 0);
        Require(Click(menu, ProjectButton(MenuScreen.Options, 0)) == MenuAction.ToggleFullscreen,
            "The projected mode button should request fullscreen.");
        Click(menu, ProjectButton(MenuScreen.Options, 1));
        ExpectFocus(menu, MenuScreen.Title, 1);
        Require(Click(menu, ProjectButton(MenuScreen.Title, 2)) == MenuAction.Exit,
            "The projected Exit button should request a safe exit.");
    }

    private static void LetterboxBars()
    {
        var wideViewport = new MenuBounds(320, 0, 2560, 1440);
        Require(!MainMenu.TryMapPointer(120f, 360f, 1600, 720, 3200, 1440, wideViewport, out _),
            "A pointer in the left black bar must not reach the menu.");
        Require(!MainMenu.TryMapPointer(1450f, 360f, 1600, 720, 3200, 1440, wideViewport, out _),
            "A pointer in the right black bar must not reach the menu.");

        var tallViewport = new MenuBounds(0, 140, 1280, 720);
        Require(!MainMenu.TryMapPointer(640f, 139f, 1280, 1000, 1280, 1000, tallViewport, out _),
            "A pointer above a letterboxed image must not reach the menu.");
        Require(!MainMenu.TryMapPointer(640f, 860f, 1280, 1000, 1280, 1000, tallViewport, out _),
            "A pointer below a letterboxed image must not reach the menu.");
        Require(MainMenu.TryMapPointer(640f, 500f, 1280, 1000, 1280, 1000, tallViewport, out MenuPoint mapped)
                && mapped == new MenuPoint(640f, 360f),
            "The middle of the visible frame should map to the native menu centre.");
    }

    private static void ParkedPointer()
    {
        var menu = new MainMenu();
        MenuPoint exitCentre = Centre(MenuScreen.Title, 2);

        menu.Update(0, false, false, exitCentre, mouseMoved: false, clickPressed: false);
        ExpectFocus(menu, MenuScreen.Title, 0);
        menu.Update(0, false, false, exitCentre, mouseMoved: true, clickPressed: false);
        ExpectFocus(menu, MenuScreen.Title, 2);
        menu.Update(-1, false, false, exitCentre, mouseMoved: false, clickPressed: false);
        ExpectFocus(menu, MenuScreen.Title, 1);
        menu.Update(0, false, false, exitCentre, mouseMoved: false, clickPressed: false);
        ExpectFocus(menu, MenuScreen.Title, 1);
        Require(Click(menu, new MenuPoint(640f, 461f)) == MenuAction.None,
            "A click in the gap between Start and Options must do nothing.");
        Require(Click(menu, exitCentre) == MenuAction.Exit, "A click must activate the button under the pointer.");
    }

    private static void ReturnFromGame()
    {
        var menu = new MainMenu();
        Require(Key(menu, confirm: true) == MenuAction.Start, "Start should begin the first game.");
        ExpectFocus(menu, MenuScreen.Playing, 0);

        menu.ReturnFromGame();
        ExpectFocus(menu, MenuScreen.Title, 0);
        Require(Key(menu, confirm: true) == MenuAction.Start, "Start should begin a new game after returning to the title.");
        ExpectFocus(menu, MenuScreen.Playing, 0);
    }

    private static MenuPoint ProjectButton(MenuScreen screen, int index)
    {
        // A 1600 × 720 window with a 2× drawable has 320-pixel bars on its 3200 × 1440 back buffer.
        MenuPoint centre = Centre(screen, index);
        var viewport = new MenuBounds(320, 0, 2560, 1440);
        Require(MainMenu.TryMapPointer(160f + centre.X, centre.Y, 1600, 720, 3200, 1440, viewport,
            out MenuPoint mapped), "A button at the centre of its projected bounds must be reachable.");
        Require(mapped == centre, "High-density window coordinates should map back to the authored button centre.");
        return mapped;
    }

    private static MenuPoint Centre(MenuScreen screen, int index)
    {
        MenuBounds bounds = MainMenu.GetButtonBounds(screen, index);
        return new MenuPoint(bounds.X + bounds.Width / 2f, bounds.Y + bounds.Height / 2f);
    }

    private static MenuAction Key(MainMenu menu, int navigation = 0, bool confirm = false, bool back = false) =>
        menu.Update(navigation, confirm, back, pointer: null, mouseMoved: false, clickPressed: false);

    private static MenuAction Click(MainMenu menu, MenuPoint point) =>
        menu.Update(0, false, false, point, mouseMoved: false, clickPressed: true);

    private static void ExpectFocus(MainMenu menu, MenuScreen screen, int index)
    {
        Require(menu.Screen == screen && menu.SelectedIndex == index,
            $"Expected {screen} button {index}, found {menu.Screen} button {menu.SelectedIndex}.");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
