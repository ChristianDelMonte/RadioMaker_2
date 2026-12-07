#include "x11_editor.h"
#include "pluginterfaces/base/funknownimpl.h"

#include <X11/Xlib.h>
#include <X11/Xutil.h>
#include <poll.h>
#include <algorithm>
#include <chrono>
#include <cstdint>
#include <utility>
#include <vector>

namespace RadioMaker {
namespace {
using namespace Steinberg;
using Clock = std::chrono::steady_clock;

template<class Handler>
struct Registration {
    IPtr<Handler> handler;
    bool active = true;
};

struct Descriptor : Registration<Linux::IEventHandler> {
    int fd = -1;
};

struct Timer : Registration<Linux::ITimerHandler> {
    std::chrono::milliseconds interval{};
    Clock::time_point due{};
};

template<class Entry, class Handler>
tresult unregisterHandler(std::vector<std::shared_ptr<Entry>>& entries, Handler* handler) {
    const auto before = entries.size();
    entries.erase(std::remove_if(entries.begin(), entries.end(), [handler](const auto& entry) {
        if (entry->handler.get() != handler) return false;
        entry->active = false;
        return true;
    }), entries.end());
    return entries.size() != before ? kResultOk : kResultFalse;
}
}

class X11Editor::Window {
    class Frame final : public U::Implements<U::Directly<IPlugFrame, Linux::IRunLoop>> {
    public:
        explicit Frame(Window& window) : owner(&window) {}
        Window* owner;

        tresult PLUGIN_API resizeView(IPlugView* view, ViewRect* size) override {
            if (!owner || view != owner->view.get() || !size || !owner->resize(*size))
                return kResultFalse;
            return view->onSize(size);
        }

        tresult PLUGIN_API registerEventHandler(Linux::IEventHandler* handler, int fd) override {
            if (!owner || !handler || fd < 0) return kInvalidArgument;
            auto entry = std::make_shared<Descriptor>();
            entry->handler = handler;
            entry->fd = fd;
            descriptors.push_back(std::move(entry));
            return kResultOk;
        }

        tresult PLUGIN_API unregisterEventHandler(Linux::IEventHandler* handler) override {
            return unregisterHandler(descriptors, handler);
        }

        tresult PLUGIN_API registerTimer(Linux::ITimerHandler* handler, Linux::TimerInterval milliseconds) override {
            if (!owner || !handler || milliseconds == 0 || milliseconds > 86400000) return kInvalidArgument;
            auto entry = std::make_shared<Timer>();
            entry->handler = handler;
            entry->interval = std::chrono::milliseconds(milliseconds);
            entry->due = Clock::now() + entry->interval;
            timers.push_back(std::move(entry));
            return kResultOk;
        }

        tresult PLUGIN_API unregisterTimer(Linux::ITimerHandler* handler) override {
            return unregisterHandler(timers, handler);
        }

        void pump() {
            // A plugin can unregister a callback while handling it.
            for (const auto& entry : std::vector(descriptors)) {
                if (!entry->active) continue;
                pollfd fd{entry->fd, POLLIN, 0};
                if (::poll(&fd, 1, 0) > 0 && (fd.revents & POLLIN))
                    entry->handler->onFDIsSet(entry->fd);
            }
            const auto now = Clock::now();
            for (const auto& entry : std::vector(timers)) {
                if (!entry->active || now < entry->due) continue;
                entry->due = now + entry->interval;
                entry->handler->onTimer();
            }
        }

        void invalidate() {
            owner = nullptr;
            descriptors.clear();
            timers.clear();
        }

    private:
        std::vector<std::shared_ptr<Descriptor>> descriptors;
        std::vector<std::shared_ptr<Timer>> timers;
    };

public:
    Window() : frame(owned(new Frame(*this))) {}

    ~Window() {
        if (view) {
            if (attached) view->removed();
            view->setFrame(nullptr);
            view = nullptr;
        }
        frame->invalidate();
        if (display) {
            if (shell) XDestroyWindow(display, shell);
            XCloseDisplay(display);
        }
    }

    bool show(void* owner, IPtr<IPlugView> pluginView) {
        if (!pluginView ||
            pluginView->isPlatformTypeSupported(kPlatformTypeX11EmbedWindowID) != kResultTrue)
            return false;

        ViewRect size;
        if (pluginView->getSize(&size) != kResultOk || !validSize(size)) return false;

        display = XOpenDisplay(nullptr);
        if (!display) return false;

        width = size.getWidth();
        height = size.getHeight();
        shell = XCreateSimpleWindow(display, DefaultRootWindow(display), 0, 0, width, height, 0, 0, 0);
        container = XCreateSimpleWindow(display, shell, 0, 0, width, height, 0, 0, 0);
        if (!shell || !container) return false;

        XStoreName(display, shell, "VST3");
        if (owner)
            XSetTransientForHint(display, shell, static_cast<::Window>(reinterpret_cast<std::uintptr_t>(owner)));
        XSelectInput(display, shell, StructureNotifyMask | FocusChangeMask);
        XSelectInput(display, container, SubstructureNotifyMask);
        protocols = XInternAtom(display, "WM_PROTOCOLS", False);
        deleteWindow = XInternAtom(display, "WM_DELETE_WINDOW", False);
        embed = XInternAtom(display, "_XEMBED", False);
        embedInfo = XInternAtom(display, "_XEMBED_INFO", False);
        XSetWMProtocols(display, shell, &deleteWindow, 1);
        updateSizeHints();

        // The plugin may use another X connection to create its child window.
        XMapWindow(display, container);
        XSync(display, False);
        view = std::move(pluginView);
        view->setFrame(frame.get());
        if (view->attached(reinterpret_cast<void*>(static_cast<std::uintptr_t>(container)),
                kPlatformTypeX11EmbedWindowID) != kResultOk)
            return false;
        attached = true;
        return bringToFront();
    }

    bool bringToFront() const {
        if (!display || !shell || closing) return false;
        XMapRaised(display, shell);
        XFlush(display);
        return true;
    }

    bool pump() {
        if (!display || !shell || closing) return false;
        for (int count = 0; count < 64 && XPending(display) > 0; ++count) {
            XEvent event{};
            XNextEvent(display, &event);
            if (event.type == ClientMessage && event.xclient.format == 32) {
                if (event.xclient.window == shell && event.xclient.message_type == protocols &&
                    static_cast<Atom>(event.xclient.data.l[0]) == deleteWindow) {
                    closing = true;
                    return false;
                }
                if (event.xclient.window == container && event.xclient.message_type == embed &&
                    event.xclient.data.l[1] == 3 && child) {
                    XSetInputFocus(display, child, RevertToParent, CurrentTime);
                    sendEmbed(4);
                }
            } else if (event.type == CreateNotify && event.xcreatewindow.parent == container) {
                attachChild(event.xcreatewindow.window);
            } else if (event.type == ReparentNotify && event.xreparent.parent == container) {
                attachChild(event.xreparent.window);
            } else if (event.type == PropertyNotify && event.xproperty.window == child &&
                       event.xproperty.atom == embedInfo) {
                updateChildMapping();
            } else if (event.type == DestroyNotify) {
                if (event.xdestroywindow.window == child) child = 0;
                if (event.xdestroywindow.window == shell) {
                    shell = 0;
                    return false;
                }
            } else if (event.type == FocusIn && event.xfocus.window == shell) {
                sendEmbed(1);
                sendEmbed(4);
            } else if (event.type == FocusOut && event.xfocus.window == shell &&
                       event.xfocus.detail != NotifyInferior) {
                sendEmbed(5);
                sendEmbed(2);
            }
        }
        frame->pump();
        XFlush(display);
        return true;
    }

private:
    static bool validSize(const ViewRect& size) {
        return size.getWidth() > 0 && size.getHeight() > 0 &&
            size.getWidth() <= 16384 && size.getHeight() <= 16384;
    }

    bool resize(const ViewRect& size) {
        if (!display || !shell || !validSize(size)) return false;
        width = size.getWidth();
        height = size.getHeight();
        updateSizeHints();
        XResizeWindow(display, shell, width, height);
        XResizeWindow(display, container, width, height);
        if (child) XResizeWindow(display, child, width, height);
        XFlush(display);
        return true;
    }

    void updateSizeHints() {
        XSizeHints hints{};
        hints.flags = PMinSize | PMaxSize;
        hints.min_width = hints.max_width = width;
        hints.min_height = hints.max_height = height;
        XSetWMNormalHints(display, shell, &hints);
    }

    void attachChild(::Window window) {
        if (child) return;
        child = window;
        XSelectInput(display, child, PropertyChangeMask);
        sendEmbed(0, static_cast<long>(container)); // XEMBED_EMBEDDED_NOTIFY, version 0.
        XResizeWindow(display, child, width, height);
        updateChildMapping();
    }

    void updateChildMapping() {
        Atom type{};
        int format{};
        unsigned long count{}, remaining{};
        unsigned char* data = nullptr;
        if (XGetWindowProperty(display, child, embedInfo, 0, 2, False, embedInfo,
                &type, &format, &count, &remaining, &data) == Success && data) {
            if (type == embedInfo && format == 32 && count >= 2) {
                const auto* values = reinterpret_cast<const unsigned long*>(data);
                if (values[1] & 1) XMapWindow(display, child);
                else XUnmapWindow(display, child);
            }
        }
        if (data) XFree(data);
    }

    void sendEmbed(long message, long detail = 0) {
        if (!child) return;
        XEvent event{};
        event.xclient.type = ClientMessage;
        event.xclient.window = child;
        event.xclient.message_type = embed;
        event.xclient.format = 32;
        event.xclient.data.l[0] = CurrentTime;
        event.xclient.data.l[1] = message;
        event.xclient.data.l[3] = detail;
        XSendEvent(display, child, False, NoEventMask, &event);
    }

    Display* display = nullptr;
    ::Window shell = 0, container = 0, child = 0;
    Atom protocols = 0, deleteWindow = 0, embed = 0, embedInfo = 0;
    int width = 0, height = 0;
    bool attached = false, closing = false;
    IPtr<IPlugView> view;
    IPtr<Frame> frame;
};

X11Editor::X11Editor() : window(std::make_unique<Window>()) {}
X11Editor::~X11Editor() = default;

bool X11Editor::show(void* owner, IPtr<IPlugView> view) { return window->show(owner, std::move(view)); }
bool X11Editor::bringToFront() const { return window->bringToFront(); }
bool X11Editor::pump() { return window->pump(); }
}
