using CommunityToolkit.Mvvm.ComponentModel;

namespace TimeTracker.App.ViewModels;

/// <summary>Base for every navigable page. <see cref="Activate"/> runs each time the page is shown.</summary>
public abstract partial class PageViewModel : ObservableObject
{
    /// <summary>Sidebar label.</summary>
    public abstract string Title { get; }

    /// <summary>Segoe Fluent / MDL2 glyph shown in the sidebar.</summary>
    public abstract string Icon { get; }

    /// <summary>Called by the shell whenever this page becomes the active one. Refresh data here.</summary>
    public virtual void Activate() { }

    // Drives the accessible name of the sidebar item (and UI-automation lookups).
    public override string ToString() => Title;
}
