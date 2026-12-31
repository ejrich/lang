#import wayland
#import compiler
#import standard

main() {
    if ci() return;

    window := create_window();

    close_window(window);
}

struct Window {
    display: wl_display*;
    registry: wl_registry*;
    compositor: wl_compositor*;
    wm_base: xdg_wm_base*;
    surface: wl_surface*;
    xdg_surface: xdg_surface*;
    xdg_toplevel: xdg_toplevel*;
    configured: bool;
}

registry_listener: wl_registry_listener;
wm_base_listener: xdg_wm_base_listener;
xdg_surface_listener_instance: xdg_surface_listener;

registry_global(void* data, wl_registry* registry, u32 name, u8* iface, u32 version) {
    window := cast(Window*, data);
    name_str := convert_c_string(iface);

    if name_str == "wl_compositor" {
        window.compositor = cast(wl_compositor*, wl_registry_bind(registry, name, &wl_compositor_interface, 1));
    }
    else if name_str == "xdg_wm_base" {
        window.wm_base = cast(xdg_wm_base*, wl_registry_bind(registry, name, &xdg_wm_base_interface, 1));
    }
}

registry_global_remove(void* data, wl_registry* registry, u32 name) {
}

wm_base_ping(void* data, xdg_wm_base* wm_base, u32 serial) {
    xdg_wm_base_pong(wm_base, serial);
}

xdg_surface_configure(void* data, xdg_surface* surface, u32 serial) {
    window := cast(Window*, data);
    xdg_surface_ack_configure(surface, serial);
    window.configured = true;
}

Window create_window() {
    window: Window;

    window.display = wl_display_connect(null);
    if window.display == null return window;

    registry_listener = {
        global = registry_global;
        global_remove = registry_global_remove;
    }

    window.registry = wl_display_get_registry(window.display);
    wl_registry_add_listener(window.registry, &registry_listener, &window);
    wl_display_roundtrip(window.display);

    if window.compositor == null || window.wm_base == null return window;

    wm_base_listener = {
        ping = wm_base_ping;
    }
    xdg_wm_base_add_listener(window.wm_base, &wm_base_listener, &window);

    window.surface = wl_compositor_create_surface(window.compositor);
    window.xdg_surface = xdg_wm_base_get_xdg_surface(window.wm_base, window.surface);

    xdg_surface_listener_instance = {
        configure = xdg_surface_configure;
    }
    xdg_surface_add_listener(window.xdg_surface, &xdg_surface_listener_instance, &window);

    window.xdg_toplevel = xdg_surface_get_toplevel(window.xdg_surface);
    xdg_toplevel_set_title(window.xdg_toplevel, "My Window".data);

    wl_surface_commit(window.surface);
    wl_display_roundtrip(window.display);

    return window;
}

close_window(Window window) {
    if window.xdg_toplevel != null xdg_toplevel_destroy(window.xdg_toplevel);
    if window.xdg_surface != null xdg_surface_destroy(window.xdg_surface);
    if window.surface != null wl_surface_destroy(window.surface);
    if window.wm_base != null xdg_wm_base_destroy(window.wm_base);
    if window.compositor != null wl_compositor_destroy(window.compositor);
    if window.registry != null wl_registry_destroy(window.registry);
    if window.display != null wl_display_disconnect(window.display);
}

#run {
    set_linker(LinkerType.Dynamic);
}

bool ci() {
    ci := get_environment_variable("CI");
    if ci.length {
        defer default_free(ci.data);
        return ci == "true";
    }

    return false;
}
