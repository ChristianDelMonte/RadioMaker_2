#include "pluginterfaces/vst/ivstaudioprocessor.h"
#include "pluginterfaces/vst/ivstcomponent.h"
#include "pluginterfaces/vst/ivsteditcontroller.h"
#include "public.sdk/source/common/memorystream.h"
#include "public.sdk/source/vst/hosting/connectionproxy.h"
#include "public.sdk/source/vst/hosting/hostclasses.h"
#include "public.sdk/source/vst/hosting/module.h"
#include "public.sdk/source/vst/hosting/parameterchanges.h"
#include "pluginterfaces/base/funknownimpl.h"

#if defined(_WIN32)
#include "win_editor.h"
#elif defined(__APPLE__)
#include "mac_editor.h"
#elif defined(__linux__)
#include "x11_editor.h"
#endif

#include <algorithm>
#include <array>
#include <atomic>
#include <cmath>
#include <cstdio>
#include <functional>
#include <memory>
#include <stdexcept>
#include <vector>

#if defined(_WIN32)
#define RM_EXPORT extern "C" __declspec(dllexport)
#else
#define RM_EXPORT extern "C" __attribute__((visibility("default")))
#endif

namespace {
using namespace Steinberg;
using namespace Steinberg::Vst;
using VST3::Hosting::Module;
#if defined(_WIN32)
using PlatformEditor = RadioMaker::WinEditor;
#elif defined(__APPLE__)
using PlatformEditor = RadioMaker::MacEditor;
#elif defined(__linux__)
using PlatformEditor = RadioMaker::X11Editor;
#endif
constexpr int blockSize = 512;
constexpr int parameterTextSize = 128;
constexpr int maxStateBytes = 4 * 1024 * 1024;

class EditHandler final : public U::Implements<U::Directly<IComponentHandler>> {
public:
    std::function<bool(ParamID, ParamValue)> enqueue;

    tresult PLUGIN_API beginEdit(ParamID) override { return kResultOk; }
    tresult PLUGIN_API endEdit(ParamID) override { return kResultOk; }
    tresult PLUGIN_API restartComponent(int32) override { return kNotImplemented; }

    tresult PLUGIN_API performEdit(ParamID id, ParamValue value) override {
        return enqueue && enqueue(id, value) ? kResultOk : kResultFalse;
    }
};

class Effect {
public:
    ~Effect() {
        closeEditor();
        if (editHandler) {
            editHandler->enqueue = {};
            controller->setComponentHandler(nullptr);
        }
        if (processing) processor->setProcessing(false);
        if (active) component->setActive(false);
        if (controllerConnection) controllerConnection->disconnect();
        if (componentConnection) componentConnection->disconnect();
        if (separateController) controller->terminate();
        if (initialized) component->terminate();
    }

    void open(const char* path, double sampleRate) {
        std::string error;
        module = Module::create(path, error);
        if (!module) throw std::runtime_error(error.empty() ? "Cannot open VST3 module." : error);

        host = owned(new HostApplication());
        const auto& factory = module->getFactory();
        factory.setHostContext(host.get());
        for (const auto& info : factory.classInfos()) {
            const auto& categories = info.subCategories();
            if (info.category() != kVstAudioEffectClass ||
                std::find(categories.begin(), categories.end(), "Instrument") != categories.end())
                continue;
            component = factory.createInstance<IComponent>(info.ID());
            if (component) break;
        }
        if (!component || component->initialize(host.get()) != kResultOk)
            throw std::runtime_error("Cannot initialize a VST3 effect.");
        initialized = true;
        prepareParameters(factory);
        processor = FUnknownPtr<IAudioProcessor>(component.get());
        if (!processor || processor->canProcessSampleSize(kSample32) != kResultTrue ||
            component->getBusCount(kAudio, kInput) != 1 || component->getBusCount(kAudio, kOutput) != 1)
            throw std::runtime_error("The preview requires one stereo input and output with float processing.");

        SpeakerArrangement stereo = SpeakerArr::kStereo;
        processor->setBusArrangements(&stereo, 1, &stereo, 1);
        SpeakerArrangement input{}, output{};
        if (processor->getBusArrangement(kInput, 0, input) != kResultOk || input != SpeakerArr::kStereo ||
            processor->getBusArrangement(kOutput, 0, output) != kResultOk || output != SpeakerArr::kStereo)
            throw std::runtime_error("The effect does not accept stereo input and output.");

        component->activateBus(kAudio, kInput, 0, true);
        component->activateBus(kAudio, kOutput, 0, true);
        ProcessSetup setup{kRealtime, kSample32, blockSize, sampleRate};
        if (processor->setupProcessing(setup) != kResultOk || component->setActive(true) != kResultOk)
            throw std::runtime_error("Cannot start VST3 audio processing.");
        active = true;
        const auto result = processor->setProcessing(true);
        if (result != kResultOk && result != kNotImplemented)
            throw std::runtime_error("The VST3 effect refused to start processing.");
        processing = true;
    }

    bool process(float* samples, int frames) {
        while (frames > 0) {
            const auto count = std::min(frames, blockSize);
            for (int n = 0; n < count; ++n) {
                leftIn[n] = samples[n * 2];
                rightIn[n] = samples[n * 2 + 1];
            }
            std::fill_n(leftOut.begin(), count, 0.f);
            std::fill_n(rightOut.begin(), count, 0.f);

            Sample32* inputs[] = {leftIn.data(), rightIn.data()};
            Sample32* outputs[] = {leftOut.data(), rightOut.data()};
            AudioBusBuffers inputBus, outputBus;
            inputBus.numChannels = outputBus.numChannels = 2;
            inputBus.channelBuffers32 = inputs;
            outputBus.channelBuffers32 = outputs;
            ProcessData data{};
            data.processMode = kRealtime;
            data.symbolicSampleSize = kSample32;
            data.numSamples = count;
            data.numInputs = data.numOutputs = 1;
            data.inputs = &inputBus;
            data.outputs = &outputBus;
            if (parameterUpdatePending.exchange(false, std::memory_order_acquire)) {
                for (size_t i = 0; i < parameters.size(); ++i) {
                    const auto value = pendingValues[i].exchange(-1.0, std::memory_order_relaxed);
                    if (value < 0) continue;
                    int32 index{};
                    if (auto* queue = parameterChanges.addParameterData(parameters[i].id, index))
                        queue->addPoint(0, value, index);
                }
            }
            if (parameterChanges.getParameterCount() > 0)
                data.inputParameterChanges = &parameterChanges;

            const auto result = processor->process(data);
            parameterChanges.clearQueue();
            if (result != kResultOk) return false;
            for (int n = 0; n < count; ++n) {
                samples[n * 2] = leftOut[n];
                samples[n * 2 + 1] = rightOut[n];
            }
            samples += count * 2;
            frames -= count;
        }
        return true;
    }

    int parameterCount() const noexcept { return static_cast<int>(visibleParameters.size()); }

    bool getParameter(int index, char16_t* title, int* steps, double* value) {
        if (index < 0 || index >= parameterCount()) return false;
        const auto& info = parameters[visibleParameters[index]];
        std::copy_n(info.title, parameterTextSize - 1, title);
        title[parameterTextSize - 1] = 0;
        *steps = info.stepCount;
        const auto edited = editedValues[visibleParameters[index]];
        *value = edited >= 0 ? edited : normalized(controller->getParamNormalized(info.id), info.defaultNormalizedValue);
        return true;
    }

    bool formatParameter(int index, double value, char16_t* text) {
        if (index < 0 || index >= parameterCount()) return false;
        String128 formatted{};
        if (controller->getParamStringByValue(parameters[visibleParameters[index]].id, normalized(value, 0), formatted) != kResultOk)
            return false;
        std::copy_n(formatted, parameterTextSize - 1, text);
        text[parameterTextSize - 1] = 0;
        return true;
    }

    bool setParameter(int index, double value) {
        if (index < 0 || index >= parameterCount() || !std::isfinite(value)) return false;
        return setParameterSlot(visibleParameters[index], value);
    }

    bool setParameterById(ParamID id, double value) {
        const auto slot = findParameter(id);
        return slot < parameters.size() && std::isfinite(value) && setParameterSlot(slot, value);
    }

    bool getEditedParameter(int slot, ParamID* id, double* value) const {
        if (slot < 0 || static_cast<size_t>(slot) >= parameters.size() || editedValues[slot] < 0) return false;
        *id = parameters[slot].id;
        *value = editedValues[slot];
        return true;
    }

    int writableParameterCount() const noexcept { return static_cast<int>(parameters.size()); }

    int getState(int part, char* buffer, int capacity) {
        if (part < 0 || part > 1) return -1;
        auto& saved = capturedState[part];
        if (!buffer) {
            saved.clear();
            auto stream = owned(new MemoryStream());
            const auto result = part == 0 ? component->getState(stream.get())
                : controller ? controller->getState(stream.get()) : kNotImplemented;
            if (result != kResultOk || stream->getSize() == 0) return 0;
            if (stream->getSize() < 0 || stream->getSize() > maxStateBytes) return -1;
            saved.assign(stream->getData(), stream->getData() + stream->getSize());
        } else {
            if (capacity < 0 || static_cast<size_t>(capacity) != saved.size()) return -1;
            std::copy(saved.begin(), saved.end(), buffer);
        }
        return static_cast<int>(saved.size());
    }

    bool setState(int part, char* buffer, int length) {
        if (part < 0 || part > 1 || !buffer || length <= 0 || length > maxStateBytes)
            return false;
        auto stream = owned(new MemoryStream(buffer, length));
        if (part == 1) return controller && controller->setState(stream.get()) == kResultOk;
        if (component->setState(stream.get()) != kResultOk) return false;
        if (!controller) return true;
        stream->seek(0, IBStream::kIBSeekSet, nullptr);
        const auto result = controller->setComponentState(stream.get());
        return result == kResultOk || result == kNotImplemented;
    }

private:
    bool setParameterSlot(size_t slot, double value) {
        const auto& info = parameters[slot];
        value = normalized(value, info.defaultNormalizedValue);
        if (info.stepCount > 0) value = std::round(value * info.stepCount) / info.stepCount;
        if (controller->setParamNormalized(info.id, value) != kResultOk) return false;
        editedValues[slot] = value;
        enqueueParameter(slot, value);
        return true;
    }

    size_t findParameter(ParamID id) const {
        const auto match = std::find_if(parameters.begin(), parameters.end(),
            [id](const auto& info) { return info.id == id; });
        return static_cast<size_t>(match - parameters.begin());
    }

public:
    int openEditor(void* owner) {
#if defined(_WIN32) || defined(__APPLE__) || defined(__linux__)
        if (editor && editor->bringToFront()) return 1;
        editor.reset();
        if (!controller) return 0;
        auto view = owned(controller->createView(ViewType::kEditor));
        if (!view) return 0;
        auto window = std::make_unique<PlatformEditor>();
        if (!window->show(owner, std::move(view))) return -1;
        editor = std::move(window);
        return 1;
#else
        (void)owner;
        return -1;
#endif
    }

    void closeEditor() {
#if defined(_WIN32) || defined(__APPLE__) || defined(__linux__)
        editor.reset();
#endif
    }

    bool pumpEditor() {
#if defined(__linux__)
        return editor && editor->pump();
#elif defined(_WIN32) || defined(__APPLE__)
        return editor && editor->isOpen();
#else
        return false;
#endif
    }

private:
    static double normalized(double value, double fallback) {
        return std::clamp(std::isfinite(value) ? value : fallback, 0.0, 1.0);
    }

    void enqueueParameter(size_t slot, double value) {
        pendingValues[slot].store(value, std::memory_order_relaxed);
        parameterUpdatePending.store(true, std::memory_order_release);
    }

    void prepareParameters(const VST3::Hosting::PluginFactory& factory) {
        if (auto embedded = FUnknownPtr<IEditController>(component.get())) {
            controller = embedded;
        } else {
            TUID controllerId{};
            if (component->getControllerClassId(controllerId) != kResultOk) return;
            auto candidate = factory.createInstance<IEditController>(VST3::UID(controllerId));
            if (!candidate || candidate->initialize(host.get()) != kResultOk) return;
            controller = std::move(candidate);
            separateController = true;

            auto componentPoint = FUnknownPtr<IConnectionPoint>(component.get());
            auto controllerPoint = FUnknownPtr<IConnectionPoint>(controller.get());
            if (componentPoint && controllerPoint) {
                auto fromComponent = owned(new ConnectionProxy(componentPoint));
                auto fromController = owned(new ConnectionProxy(controllerPoint));
                if (fromComponent->connect(controllerPoint) == kResultOk) {
                    if (fromController->connect(componentPoint) == kResultOk) {
                        componentConnection = std::move(fromComponent);
                        controllerConnection = std::move(fromController);
                    } else {
                        fromComponent->disconnect();
                    }
                }
            }
        }

        auto componentState = owned(new MemoryStream());
        if (component->getState(componentState.get()) == kResultOk &&
            componentState->seek(0, IBStream::kIBSeekSet, nullptr) == kResultOk)
            controller->setComponentState(componentState.get());

        const auto count = controller->getParameterCount();
        for (int32 i = 0; i < count; ++i) {
            ParameterInfo info{};
            if (controller->getParameterInfo(i, info) == kResultOk &&
                (info.flags & ParameterInfo::kIsReadOnly) == 0) {
                if ((info.flags & (ParameterInfo::kIsHidden | ParameterInfo::kIsBypass)) == 0)
                    visibleParameters.push_back(parameters.size());
                parameters.push_back(info);
            }
        }

        pendingValues = std::make_unique<std::atomic<double>[]>(parameters.size());
        editedValues.assign(parameters.size(), -1.0);
        parameterChanges.setMaxParameters(static_cast<int32>(parameters.size()));
        for (size_t i = 0; i < parameters.size(); ++i) {
            pendingValues[i].store(-1.0, std::memory_order_relaxed);
            int32 index{};
            // Reserve one point per queue before the audio callback starts.
            if (auto* queue = parameterChanges.addParameterData(parameters[i].id, index))
                queue->addPoint(0, 0.0, index);
        }
        parameterChanges.clearQueue();

        editHandler = owned(new EditHandler());
        editHandler->enqueue = [this](ParamID id, ParamValue value) {
            if (!std::isfinite(value)) return false;
            const auto slot = findParameter(id);
            if (slot == parameters.size()) return false;
            editedValues[slot] = normalized(value, 0);
            enqueueParameter(slot, editedValues[slot]);
            return true;
        };
        controller->setComponentHandler(editHandler.get());
    }

    Module::Ptr module;
    IPtr<HostApplication> host;
    IPtr<IComponent> component;
    FUnknownPtr<IAudioProcessor> processor;
    IPtr<IEditController> controller;
    IPtr<ConnectionProxy> componentConnection;
    IPtr<ConnectionProxy> controllerConnection;
    IPtr<EditHandler> editHandler;
    std::vector<ParameterInfo> parameters;
    std::vector<size_t> visibleParameters;
    std::vector<double> editedValues;
    std::array<std::vector<char>, 2> capturedState;
    std::unique_ptr<std::atomic<double>[]> pendingValues;
    std::atomic<bool> parameterUpdatePending{false};
    ParameterChanges parameterChanges;
    bool separateController = false;
    bool initialized = false;
    bool active = false;
    bool processing = false;
#if defined(_WIN32) || defined(__APPLE__) || defined(__linux__)
    std::unique_ptr<PlatformEditor> editor;
#endif
    std::array<float, blockSize> leftIn{}, rightIn{}, leftOut{}, rightOut{};
};
}

RM_EXPORT int rm_vst3_get_state(void* effect, int part, char* buffer, int capacity) noexcept {
    try { return effect ? static_cast<Effect*>(effect)->getState(part, buffer, capacity) : -1; }
    catch (...) { return -1; }
}

RM_EXPORT int rm_vst3_set_state(void* effect, int part, char* buffer, int length) noexcept {
    try { return effect && static_cast<Effect*>(effect)->setState(part, buffer, length); }
    catch (...) { return 0; }
}

RM_EXPORT int rm_vst3_writable_parameter_count(void* effect) noexcept {
    return effect ? static_cast<Effect*>(effect)->writableParameterCount() : 0;
}

RM_EXPORT int rm_vst3_get_edited_parameter(void* effect, int slot, uint32_t* id, double* value) noexcept {
    return effect && id && value && static_cast<Effect*>(effect)->getEditedParameter(slot, id, value);
}

RM_EXPORT int rm_vst3_set_parameter_by_id(void* effect, uint32_t id, double value) noexcept {
    try { return effect && static_cast<Effect*>(effect)->setParameterById(id, value); }
    catch (...) { return 0; }
}

RM_EXPORT void* rm_vst3_open(const char* path, double sampleRate, char* error, int errorSize) noexcept {
    try {
        auto effect = std::make_unique<Effect>();
        effect->open(path, sampleRate);
        return effect.release();
    } catch (const std::exception& ex) {
        std::snprintf(error, errorSize, "%s", ex.what());
    } catch (...) {
        std::snprintf(error, errorSize, "Unknown VST3 error.");
    }
    return nullptr;
}

RM_EXPORT int rm_vst3_process(void* effect, float* samples, int frames) noexcept {
    try {
        return static_cast<Effect*>(effect)->process(samples, frames) ? 1 : 0;
    } catch (...) {
        return 0;
    }
}

RM_EXPORT void rm_vst3_close(void* effect) noexcept {
    delete static_cast<Effect*>(effect);
}

RM_EXPORT int rm_vst3_parameter_count(void* effect) noexcept {
    return static_cast<Effect*>(effect)->parameterCount();
}

RM_EXPORT int rm_vst3_get_parameter(void* effect, int index, char16_t* title, int* steps, double* value) noexcept {
    try { return static_cast<Effect*>(effect)->getParameter(index, title, steps, value); }
    catch (...) { return 0; }
}

RM_EXPORT int rm_vst3_format_parameter(void* effect, int index, double value, char16_t* text) noexcept {
    try { return static_cast<Effect*>(effect)->formatParameter(index, value, text); }
    catch (...) { return 0; }
}

RM_EXPORT int rm_vst3_set_parameter(void* effect, int index, double value) noexcept {
    try { return static_cast<Effect*>(effect)->setParameter(index, value); }
    catch (...) { return 0; }
}

RM_EXPORT int rm_vst3_open_editor(void* effect, void* owner) noexcept {
    try { return owner && static_cast<Effect*>(effect)->openEditor(owner) == 1 ? 1 : 0; }
    catch (...) { return 0; }
}

RM_EXPORT int rm_vst3_open_standalone_editor(void* effect) noexcept {
    try { return static_cast<Effect*>(effect)->openEditor(nullptr); }
    catch (...) { return -1; }
}

RM_EXPORT void rm_vst3_close_editor(void* effect) noexcept {
    static_cast<Effect*>(effect)->closeEditor();
}

RM_EXPORT int rm_vst3_pump_editor(void* effect) noexcept {
    try { return static_cast<Effect*>(effect)->pumpEditor() ? 1 : 0; }
    catch (...) { return 0; }
}
