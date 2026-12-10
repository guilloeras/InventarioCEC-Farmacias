using Bunit;
using Inventario.Web.Components.Layout;

namespace Inventario.Web.Tests;

public class ReconnectModalTests
{
    [Fact]
    public void ModalOfreceRecargarPaginaEnCualquierEstado()
    {
        using var context = new BunitContext();

        var cut = context.Render<ReconnectModal>();

        Assert.Contains("Recargar página", cut.Markup);
        Assert.Contains("components-reload-button", cut.Markup);
        Assert.Contains("Reconectando con el servidor", cut.Markup);
    }
}
