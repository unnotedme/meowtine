using Bunit;
using Meowtine.UI;

namespace Meowtine.UI.Tests;

public class CatTests : BunitContext
{
    [Fact]
    public void Tuxedo_cat_uses_tuxedo_fur()
    {
        var cat = Render<Cat>(settings => settings.Add(c => c.Breed, "tuxedo"));

        Assert.Contains("#3D3D43", cat.Markup);
        Assert.Contains("tuxedo cat", cat.Markup);
    }
}
