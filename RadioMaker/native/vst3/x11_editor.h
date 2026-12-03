#pragma once

#include "pluginterfaces/base/smartpointer.h"
#include "pluginterfaces/gui/iplugview.h"
#include <memory>

namespace RadioMaker {
class X11Editor {
public:
    X11Editor();
    ~X11Editor();

    bool show(void* owner, Steinberg::IPtr<Steinberg::IPlugView> view);
    bool bringToFront() const;
    bool pump();

private:
    class Window;
    std::unique_ptr<Window> window;
};
}
