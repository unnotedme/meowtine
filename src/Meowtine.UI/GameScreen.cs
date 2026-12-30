using Meowtine.Core;
using Microsoft.AspNetCore.Components;

namespace Meowtine.UI;

// A screen that redraws itself whenever the game changes.
// Shell only shows a screen once the game has loaded, so Game is always there.
public abstract class GameScreen : ComponentBase, IDisposable
{
    [Inject] protected GameState State { get; set; } = default!;
    [Inject] protected NavigationManager Nav { get; set; } = default!;

    protected Game Game => State.Game!;
    protected static DateOnly Today => GameState.Today;

    protected override void OnInitialized() => State.Changed += Redraw;

    private void Redraw() => InvokeAsync(StateHasChanged);

    // Blazor calls this when the screen closes. Stop listening.
    public void Dispose() => State.Changed -= Redraw;
}
