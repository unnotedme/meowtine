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

        return new Window(new ContentPage
        {
            BackgroundColor = Color.FromArgb("#CDE9F8"),
            SafeAreaEdges = SafeAreaEdges.None, // meowtine.css already keeps clear of the notch
            Content = web,
        }) { Title = "Meowtine" };
    }
}
