// For the macOS workflow only, never shipped. GitHub's Macs are virtual machines without accelerated OpenGL,
// and GLFW insists on it. This drops that demand, so Apple's software renderer can draw the game.
#import <AppKit/AppKit.h>
#import <objc/runtime.h>
#include <stdio.h>

static id (*original)(id, SEL, const NSOpenGLPixelFormatAttribute *);

static id initWithoutAcceleration(id self, SEL name, const NSOpenGLPixelFormatAttribute *asked) {
    NSOpenGLPixelFormatAttribute kept[64];
    int n = 0;
    for (; *asked && n < 60; asked++) {
        if (*asked == NSOpenGLPFAAccelerated) continue;
        kept[n++] = *asked;
        // These are followed by a value, which could look like another attribute.
        switch (*asked) {
            case NSOpenGLPFAAuxBuffers: case NSOpenGLPFAColorSize: case NSOpenGLPFAAlphaSize: case NSOpenGLPFADepthSize:
            case NSOpenGLPFAStencilSize: case NSOpenGLPFAAccumSize: case NSOpenGLPFASampleBuffers: case NSOpenGLPFASamples:
            case NSOpenGLPFARendererID: case NSOpenGLPFAScreenMask: case NSOpenGLPFAOpenGLProfile:
                kept[n++] = *++asked;
        }
    }
    kept[n] = 0;
    id format = original(self, name, kept);
    if (!format) fprintf(stderr, "SoftwareGL: still no pixel format\n");
    return format;
}

__attribute__((constructor)) static void install(void) {
    Method method = class_getInstanceMethod([NSOpenGLPixelFormat class], @selector(initWithAttributes:));
    original = (void *)method_getImplementation(method);
    method_setImplementation(method, (IMP)initWithoutAcceleration);
}
