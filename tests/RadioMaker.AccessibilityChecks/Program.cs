using Avalonia;
using Avalonia.Automation.Peers;
using Avalonia.Automation.Provider;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Threading;
using RadioMaker.UI.Controls;

AppBuilder.Configure<Application>().UseHeadless(new AvaloniaHeadlessPlatformOptions()).SetupWithoutStarting();
void Check(bool ok, string message) { if (!ok) throw new Exception(message); }

var dial = new RotaryDial { Minimum = 0, Maximum = 1, Step = .01, Value = .5 };
var peer = ControlAutomationPeer.CreatePeerForElement(dial);
Check(peer.GetAutomationControlType() == AutomationControlType.Slider, "dial role");
var range = (IRangeValueProvider)peer;
range.SetValue(.75);
Check(Math.Abs(dial.Value - .75) < .001, "range set");
dial.RaiseEvent(new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = Key.Left });
Check(Math.Abs(dial.Value - .74) < .001, "keyboard step");

var action = new AccessibleActionBorder();
int calls = 0;
action.Invoked += (_, _) => calls++;
var actionPeer = ControlAutomationPeer.CreatePeerForElement(action);
Check(actionPeer.GetAutomationControlType() == AutomationControlType.Button, "action role");
((IInvokeProvider)actionPeer).Invoke();
Dispatcher.UIThread.RunJobs();
Check(calls == 1, "invoke");
Console.WriteLine("Accessibility peer and keyboard checks passed.");
