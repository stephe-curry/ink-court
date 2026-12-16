#import <Metal/Metal.h>
#include "IUnityGraphicsMetal.h"
#include <atomic>
static IUnityGraphicsMetalV2 *metal;
static std::atomic<double> duration;
extern "C" void UNITY_INTERFACE_EXPORT UnityPluginLoad(IUnityInterfaces* api){metal=api->Get<IUnityGraphicsMetalV2>();}
static void mark(int end){
    if(!metal)return;
    metal->EndCurrentCommandEncoder();
    if(!end){metal->CommitCurrentCommandBuffer();duration=0;return;}
    id<MTLCommandBuffer> buf=metal->CurrentCommandBuffer();
    [buf addCompletedHandler:^(id<MTLCommandBuffer> b){duration.store((b.GPUEndTime-b.GPUStartTime)*1000); }];
    metal->CommitCurrentCommandBuffer();
}
extern "C" void* PaintMarker(){return (void*)&mark;}
extern "C" double Millis(){return duration.load();}
