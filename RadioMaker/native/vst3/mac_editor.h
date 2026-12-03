#pragma once

#include "pluginterfaces/gui/iplugview.h"
#include "pluginterfaces/base/smartpointer.h"
#include <memory>

namespace RadioMaker {
class MacEditor {
public:
    MacEditor();
    ~MacEditor();

    bool show(void* owner, Steinberg::IPtr<Steinberg::IPlugView> view);
    bool bringToFront() const;
    bool isOpen() const;

private:
    class Window;
    std::unique_ptr<Window> window;
};
}
