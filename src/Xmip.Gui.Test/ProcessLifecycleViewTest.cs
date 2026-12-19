using Bunit;
using Xmip.Gui.Components;
using Xmip.Operate;

namespace Xmip.Gui.Test;

/// <summary>Only cluster totals belong to the Monitor card.</summary>
public sealed class ProcessLifecycleViewTest : BunitContext
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void TheCardNeverListsIndividualDefinitions(bool multiple)
    {
        MonitorDefinition orders = new("Orders", "7", "7 waiting", "Order details",
            "Order forecast", "Forecast details", []);
        ProcessMonitor model = new(multiple ? "9" : "7", "Unfinished", [
            new("all", "All captured history", "42", "Completion history retained"),
        ], multiple ? [orders, orders with { Name = "Returns", Active = "2" }] : [orders])
        {
            Standing = multiple ? "2 running · 7 waiting · 0 suspended" : "7 waiting",
            Labels = new("History", "Lifecycle", "History", "Choose a period",
                "Choose the window", "No facts", "active", "completed", "mean", "range"),
        };
        IRenderedComponent<ProcessLifecycleView> view = Render<ProcessLifecycleView>(parameters =>
            parameters.Add(component => component.Model, model));

        Assert.Equal(model.Active + " active", view.Find(".value").TextContent.Trim());
        Assert.Equal(model.Standing, view.Find(".lifecycle-standing").TextContent);
        Assert.Empty(view.FindAll(".lifecycle-completed"));
        view.Render(parameters => parameters.Add(component => component.Period, "all"));
        Assert.Equal("42 completed", view.Find(".lifecycle-completed").TextContent.Trim());
        Assert.DoesNotContain("Orders", view.Markup, StringComparison.Ordinal);
        Assert.DoesNotContain("Returns", view.Markup, StringComparison.Ordinal);
        Assert.DoesNotContain("Order forecast", view.Markup, StringComparison.Ordinal);
        Assert.Empty(view.FindAll("article, h2, strong, hr"));
    }
}
