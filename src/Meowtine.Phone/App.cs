using Meowtine.Phone.Components;
using Microsoft.AspNetCore.Components.WebView.Maui;

namespace Meowtine.Phone;

// One window with one page, filled by a web view that shows the Blazor screens.
public class App : Application
{
    protected override Window CreateWindow(IActivationState? state)
    {
        var web = new BlazorWebView { HostPage = "wwwroot/index.html" };
        web.RootComponents.Add(new RootComponent { Selector = "#app", ComponentType = typeof(Routes) });

#if IOS
        web.BlazorWebViewInitialized += (_, ready) =>
        {
            // The page below and meowtine.css already keep clear of the edges. Without this, the phone does it twice.
            ready.WebView.ScrollView.ContentInsetAdjustmentBehavior = UIKit.UIScrollViewContentInsetAdjustmentBehavior.Never;
            ready.WebView.ScrollView.Bounces = false; // only the lists inside should scroll
            // See-through until the page is ready, so the sky colour below shows instead of a white flash.
            ready.WebView.Opaque = false;
            ready.WebView.BackgroundColor = UIKit.UIColor.Clear;
        };
#endif

        return new Window(new ContentPage
        {
            BackgroundColor = Color.FromArgb("#63C5F2"),
            // Start below the clock, and shrink when the keyboard opens so it never pushes the page up.
            // meowtine.css looks after the bar at the bottom.
            SafeAreaEdges = new SafeAreaEdges(SafeAreaRegions.None, SafeAreaRegions.Container, SafeAreaRegions.None, SafeAreaRegions.SoftInput),
            Content = web,
        }) { Title = "Meowtine" };
    }
}
