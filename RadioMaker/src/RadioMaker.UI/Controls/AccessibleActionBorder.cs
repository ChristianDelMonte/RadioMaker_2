using Avalonia.Automation.Peers;
using Avalonia.Automation.Provider;
using Avalonia.Controls;
using Avalonia.Threading;

namespace RadioMaker.UI.Controls;

// Keeps the visual border used by the cart wall and tab strip while exposing an action.
public class AccessibleActionBorder : Border
{
    protected override Type StyleKeyOverride => typeof(Border);
    public event EventHandler? Invoked;
    internal void InvokeAction() => Invoked?.Invoke(this, EventArgs.Empty);

    protected override AutomationPeer OnCreateAutomationPeer() => new ActionPeer(this);

    private sealed class ActionPeer(AccessibleActionBorder owner) : ControlAutomationPeer(owner), IInvokeProvider
    {
        protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Button;

        public void Invoke()
        {
            if (!owner.IsEnabled) return;
            Dispatcher.UIThread.Post(() =>
            {
                if (owner.IsEnabled) owner.Invoked?.Invoke(owner, EventArgs.Empty);
            });
        }
    }
}
