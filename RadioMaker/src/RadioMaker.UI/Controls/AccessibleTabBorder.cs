using Avalonia.Automation.Peers;
using Avalonia.Automation.Provider;
using Avalonia.Threading;
using Avalonia.VisualTree;
using RadioMaker.UI.ViewModels;

namespace RadioMaker.UI.Controls;

public sealed class AccessibleTabBorder : AccessibleActionBorder
{
    protected override AutomationPeer OnCreateAutomationPeer() => new TabPeer(this);

    private sealed class TabPeer(AccessibleTabBorder owner) : ControlAutomationPeer(owner), ISelectionItemProvider
    {
        protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.TabItem;
        public bool IsSelected => owner.DataContext is TabItemViewModel tab && tab.IsSelected;
        public ISelectionProvider? SelectionContainer =>
            owner.GetVisualAncestors().OfType<TabHost>().FirstOrDefault() is { } host
                ? ControlAutomationPeer.CreatePeerForElement(host) as ISelectionProvider : null;
        public void Select()
        {
            if (!owner.IsEnabled) return;
            Dispatcher.UIThread.Post(owner.InvokeAction);
        }
        public void AddToSelection() => Select();
        public void RemoveFromSelection() { }
    }
}
