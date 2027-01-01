namespace Meowtine.Core;

// The choices on the Settings screen.
public class DisplaySettings
{
    public double TextSize { get; set; } = 1;   // 1, 1.15 or 1.3
    public bool PlainTitles { get; set; }       // "Solid panels" on screen. Renaming it here would lose the choice in old saves
    public bool HighContrast { get; set; }
    public bool ReduceMotion { get; set; }
}
