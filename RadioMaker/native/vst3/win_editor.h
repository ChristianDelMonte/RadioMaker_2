#pragma once

#ifndef NOMINMAX
#define NOMINMAX
#endif
#include <windows.h>
#include "pluginterfaces/base/funknownimpl.h"
#include "pluginterfaces/gui/iplugview.h"

namespace RadioMaker {
class WinEditor {
    class Frame final : public Steinberg::U::Implements<Steinberg::U::Directly<Steinberg::IPlugFrame>> {
    public:
        explicit Frame(WinEditor& editor) : owner(&editor) {}
        WinEditor* owner;

        Steinberg::tresult PLUGIN_API resizeView(Steinberg::IPlugView* view, Steinberg::ViewRect* size) override {
            if (!owner || view != owner->view.get() || !size || !owner->resize(*size))
                return Steinberg::kResultFalse;
            return view->onSize(size);
        }
    };

public:
    WinEditor() : frame(Steinberg::owned(new Frame(*this))) {}
    ~WinEditor() { close(); }

    bool show(void* ownerHandle, Steinberg::IPtr<Steinberg::IPlugView> editorView) {
        const auto owner = static_cast<HWND>(ownerHandle);
        if (!editorView || !IsWindow(owner) || !registerWindowClass() ||
            editorView->isPlatformTypeSupported(Steinberg::kPlatformTypeHWND) != Steinberg::kResultTrue)
            return false;

        Steinberg::ViewRect size;
        if (editorView->getSize(&size) != Steinberg::kResultOk) return false;

        window = CreateWindowExW(windowExStyle, className, L"VST3", windowStyle,
            CW_USEDEFAULT, CW_USEDEFAULT, 200, 150, owner, nullptr, GetModuleHandleW(nullptr), this);
        if (!window) return false;

        view = std::move(editorView);
        if (!resize(size)) return false;
        view->setFrame(frame.get());
        if (view->attached(window, Steinberg::kPlatformTypeHWND) != Steinberg::kResultOk) return false;
        attached = true;
        ShowWindow(window, SW_SHOWNORMAL);
        return true;
    }

    bool bringToFront() const {
        if (!window) return false;
        ShowWindow(window, SW_SHOWNORMAL);
        SetForegroundWindow(window);
        return true;
    }

    bool isOpen() const { return window && !closed; }

private:
    static constexpr auto className = L"RadioMakerVst3Editor";
    static constexpr DWORD windowStyle = WS_OVERLAPPED | WS_CAPTION | WS_SYSMENU | WS_CLIPCHILDREN;
    static constexpr DWORD windowExStyle = WS_EX_TOOLWINDOW;

    static bool registerWindowClass() {
        static const bool registered = [] {
            WNDCLASSW wc{};
            wc.lpfnWndProc = windowProc;
            wc.hInstance = GetModuleHandleW(nullptr);
            wc.hCursor = LoadCursorW(nullptr, MAKEINTRESOURCEW(32512));
            wc.lpszClassName = className;
            return RegisterClassW(&wc) != 0;
        }();
        return registered;
    }

    static LRESULT CALLBACK windowProc(HWND window, UINT message, WPARAM wParam, LPARAM lParam) {
        if (message == WM_NCCREATE) {
            auto* create = reinterpret_cast<CREATESTRUCTW*>(lParam);
            SetWindowLongPtrW(window, GWLP_USERDATA, reinterpret_cast<LONG_PTR>(create->lpCreateParams));
        } else if (message == WM_CLOSE) {
            auto* editor = reinterpret_cast<WinEditor*>(GetWindowLongPtrW(window, GWLP_USERDATA));
            if (editor) editor->closed = true;
            ShowWindow(window, SW_HIDE);
            return 0;
        } else if (message == WM_NCDESTROY) {
            auto* editor = reinterpret_cast<WinEditor*>(GetWindowLongPtrW(window, GWLP_USERDATA));
            if (editor) editor->window = nullptr;
        }
        return DefWindowProcW(window, message, wParam, lParam);
    }

    bool resize(const Steinberg::ViewRect& size) {
        const auto width = size.getWidth();
        const auto height = size.getHeight();
        if (!window || width <= 0 || height <= 0 || width > 16384 || height > 16384)
            return false;

        RECT bounds{0, 0, width, height};
        if (!AdjustWindowRectEx(&bounds, windowStyle, FALSE, windowExStyle)) return false;
        return SetWindowPos(window, nullptr, 0, 0, bounds.right - bounds.left, bounds.bottom - bounds.top,
            SWP_NOMOVE | SWP_NOACTIVATE | SWP_NOZORDER) != 0;
    }

    void close() {
        if (view) {
            if (attached) view->removed();
            view->setFrame(nullptr);
            view = nullptr;
        }
        frame->owner = nullptr;
        if (window) DestroyWindow(window);
    }

    HWND window = nullptr;
    bool attached = false;
    bool closed = false;
    Steinberg::IPtr<Steinberg::IPlugView> view;
    Steinberg::IPtr<Frame> frame;
};
}
