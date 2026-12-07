#import <AppKit/AppKit.h>

#include "mac_editor.h"
#include "pluginterfaces/base/funknownimpl.h"
#include <utility>

@interface RMVst3PanelDelegate : NSObject <NSWindowDelegate>
@end

@implementation RMVst3PanelDelegate
- (BOOL)windowShouldClose:(NSWindow*)sender {
    [sender orderOut:nil];
    return NO;
}
@end

namespace RadioMaker {
class MacEditor::Window {
    class Frame final : public Steinberg::U::Implements<Steinberg::U::Directly<Steinberg::IPlugFrame>> {
    public:
        explicit Frame(Window& window) : owner(&window) {}
        Window* owner;

        Steinberg::tresult PLUGIN_API resizeView(Steinberg::IPlugView* view, Steinberg::ViewRect* size) override {
            if (!owner || view != owner->view.get() || !size || !owner->resize(*size))
                return Steinberg::kResultFalse;
            return view->onSize(size);
        }
    };

public:
    Window() : frame(Steinberg::owned(new Frame(*this))) {}
    ~Window() {
        if (view) {
            if (attached) view->removed();
            view->setFrame(nullptr);
            view = nullptr;
        }

        frame->owner = nullptr;
        [panel.parentWindow removeChildWindow:panel];
        panel.delegate = nil;
        [panel close];
    }

    bool show(NSWindow* owner, Steinberg::IPtr<Steinberg::IPlugView> editorView) {
        if (!editorView ||
            editorView->isPlatformTypeSupported(Steinberg::kPlatformTypeNSView) != Steinberg::kResultTrue)
            return false;

        Steinberg::ViewRect size;
        if (editorView->getSize(&size) != Steinberg::kResultOk || !validSize(size))
            return false;

        panel = [[NSPanel alloc] initWithContentRect:NSMakeRect(0, 0, size.getWidth(), size.getHeight())
            styleMask:NSWindowStyleMaskTitled | NSWindowStyleMaskClosable
            backing:NSBackingStoreBuffered defer:NO];
        if (!panel) return false;

        hostWindow = owner;
        panel.title = @"VST3";
        panel.releasedWhenClosed = NO;
        panel.hidesOnDeactivate = NO;
        delegate = [[RMVst3PanelDelegate alloc] init];
        panel.delegate = delegate;
        panel.contentView = [[NSView alloc] initWithFrame:NSMakeRect(0, 0, size.getWidth(), size.getHeight())];

        view = std::move(editorView);
        view->setFrame(frame.get());
        if (view->attached((__bridge void*)panel.contentView, Steinberg::kPlatformTypeNSView)
                != Steinberg::kResultOk)
            return false;
        attached = true;

        if (owner) {
            const auto ownerBounds = owner.frame;
            const auto editorBounds = panel.frame;
            [panel setFrameOrigin:NSMakePoint(NSMidX(ownerBounds) - NSWidth(editorBounds) / 2,
                NSMidY(ownerBounds) - NSHeight(editorBounds) / 2)];
        } else {
            [panel center];
        }
        return bringToFront();
    }

    bool bringToFront() const {
        NSWindow* owner = hostWindow;
        if (!panel) return false;
        if (owner && panel.parentWindow != owner)
            [owner addChildWindow:panel ordered:NSWindowAbove];
        if (!owner) [NSApp activateIgnoringOtherApps:YES];
        [panel makeKeyAndOrderFront:nil];
        return true;
    }
    bool isOpen() const { return panel && panel.isVisible; }

private:
    static bool validSize(const Steinberg::ViewRect& size) {
        return size.getWidth() > 0 && size.getHeight() > 0 &&
            size.getWidth() <= 16384 && size.getHeight() <= 16384;
    }

    bool resize(const Steinberg::ViewRect& size) {
        if (!panel || ![NSThread isMainThread] || !validSize(size)) return false;
        [panel setContentSize:NSMakeSize(size.getWidth(), size.getHeight())];
        return true;
    }

    NSPanel* panel = nil;
    __weak NSWindow* hostWindow = nil;
    RMVst3PanelDelegate* delegate = nil;
    bool attached = false;
    Steinberg::IPtr<Steinberg::IPlugView> view;
    Steinberg::IPtr<Frame> frame;
};

MacEditor::MacEditor() : window(std::make_unique<Window>()) {}
MacEditor::~MacEditor() = default;

bool MacEditor::show(void* owner, Steinberg::IPtr<Steinberg::IPlugView> view) {
    if (![NSThread isMainThread]) return false;
    return window->show((__bridge NSWindow*)owner, std::move(view));
}

bool MacEditor::bringToFront() const {
    return [NSThread isMainThread] && window->bringToFront();
}
bool MacEditor::isOpen() const {
    return [NSThread isMainThread] && window->isOpen();
}
}
