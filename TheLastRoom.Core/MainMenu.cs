namespace TheLastRoom.Core;

public enum MenuScreen
{
    Title,
    Options,
    Playing
}

public enum MenuAction
{
    None,
    Start,
    ToggleFullscreen,
    Exit
}

public readonly record struct MenuBounds(int X, int Y, int Width, int Height)
{
    public bool Contains(float x, float y) =>
        x >= X && x < X + Width && y >= Y && y < Y + Height;
}

public readonly record struct MenuPoint(float X, float Y);

public sealed class MainMenu
{
    public MenuScreen Screen { get; private set; } = MenuScreen.Title;
    public int SelectedIndex { get; private set; }

    public void ReturnFromGame()
    {
        if (Screen != MenuScreen.Playing)
            return;

        Screen = MenuScreen.Title;
        SelectedIndex = 0;
    }

    public static MenuBounds GetButtonBounds(MenuScreen screen, int index) =>
        GetButtons(screen)[index];

    public MenuAction Update(int navigation, bool confirmPressed, bool backPressed, MenuPoint? pointer,
        bool mouseMoved, bool clickPressed)
    {
        if (Screen == MenuScreen.Playing)
            return MenuAction.None;

        if (backPressed && Screen == MenuScreen.Options)
        {
            ReturnToTitle();
            return MenuAction.None;
        }

        var buttons = GetButtons(Screen);
        if ((mouseMoved || clickPressed) && pointer is MenuPoint point)
        {
            for (int index = 0; index < buttons.Length; index++)
            {
                if (!buttons[index].Contains(point.X, point.Y))
                    continue;

                SelectedIndex = index;
                if (clickPressed)
                    return Activate();

                break;
            }
        }

        if (navigation != 0)
        {
            int offset = Math.Sign(navigation) * Tuning.MenuNavigationStep;
            SelectedIndex = (SelectedIndex + offset + buttons.Length) % buttons.Length;
        }

        return confirmPressed ? Activate() : MenuAction.None;
    }

    public static bool TryMapPointer(float mouseX, float mouseY, int windowWidth, int windowHeight,
        int bufferWidth, int bufferHeight, MenuBounds viewport, out MenuPoint mapped)
    {
        mapped = default;
        if (windowWidth <= 0 || windowHeight <= 0 || bufferWidth <= 0 || bufferHeight <= 0
            || mouseX < 0 || mouseX >= windowWidth || mouseY < 0 || mouseY >= windowHeight)
        {
            return false;
        }

        // Mouse coordinates are window-relative, while the letterbox rectangle is in back-buffer pixels.
        float bufferX = mouseX * bufferWidth / windowWidth;
        float bufferY = mouseY * bufferHeight / windowHeight;
        if (!viewport.Contains(bufferX, bufferY))
            return false;

        mapped = new(
            (bufferX - viewport.X) * Tuning.MenuWidth / viewport.Width,
            (bufferY - viewport.Y) * Tuning.MenuHeight / viewport.Height);
        return true;
    }

    private MenuAction Activate()
    {
        if (Screen == MenuScreen.Options)
        {
            if (SelectedIndex == 0)
                return MenuAction.ToggleFullscreen;

            ReturnToTitle();
            return MenuAction.None;
        }

        if (SelectedIndex == 0)
        {
            Screen = MenuScreen.Playing;
            return MenuAction.Start;
        }

        if (SelectedIndex == 1)
        {
            Screen = MenuScreen.Options;
            SelectedIndex = 0;
            return MenuAction.None;
        }

        return MenuAction.Exit;
    }

    private void ReturnToTitle()
    {
        Screen = MenuScreen.Title;
        SelectedIndex = 1;
    }

    private static MenuBounds[] GetButtons(MenuScreen screen) => screen switch
    {
        MenuScreen.Title => Tuning.TitleMenuButtons,
        MenuScreen.Options => Tuning.OptionsMenuButtons,
        _ => throw new ArgumentOutOfRangeException(nameof(screen))
    };
}
