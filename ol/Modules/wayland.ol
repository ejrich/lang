#assert os == OS.Linux;

#system_library wayland "wayland-client"

// Core Wayland opaque structs
struct wl_object {}
struct wl_proxy {}
struct wl_display {}
struct wl_event_queue {}

// Core protocol proxy types
struct wl_registry {}
struct wl_callback {}
struct wl_compositor {}
struct wl_shm_pool {}
struct wl_shm {}
struct wl_buffer {}
struct wl_data_offer {}
struct wl_data_source {}
struct wl_data_device {}
struct wl_data_device_manager {}
struct wl_surface {}
struct wl_seat {}
struct wl_pointer {}
struct wl_keyboard {}
struct wl_touch {}
struct wl_output {}
struct wl_region {}
struct wl_subcompositor {}
struct wl_subsurface {}

// xdg-shell protocol proxy types
struct xdg_wm_base {}
struct xdg_positioner {}
struct xdg_surface {}
struct xdg_toplevel {}
struct xdg_popup {}

// xdg-decoration-unstable-v1 protocol proxy types
struct zxdg_decoration_manager_v1 {}
struct zxdg_toplevel_decoration_v1 {}

// xdg-toplevel-icon-v1 protocol proxy types
struct xdg_toplevel_icon_manager_v1 {}
struct xdg_toplevel_icon_v1 {}

// Core Wayland utility structs and unions
struct wl_message {
    name: u8*;
    signature: u8*;
    types: wl_interface**;
}

struct wl_interface {
    name: u8*;
    version: s32;
    method_count: s32;
    methods: wl_message*;
    event_count: s32;
    events: wl_message*;
}

struct wl_list {
    prev: wl_list*;
    next: wl_list*;
}

struct wl_array {
    size: u64;
    alloc: u64;
    data: void*;
}

union wl_argument {
    i: s32;
    u: u32;
    f: s32;
    s: u8*;
    o: wl_object*;
    n: u32;
    a: wl_array*;
    h: s32;
}

interface s32 wl_dispatcher_func_t(void* user_data, void* target, u32 opcode, wl_message* msg, wl_argument* args)

enum wl_iterator_result : s32 {
    WL_ITERATOR_STOP = 0;
    WL_ITERATOR_CONTINUE = 1;
}

WL_MAX_MESSAGE_SIZE: u32 = 4096; #const
WL_MARSHAL_FLAG_DESTROY: u32 = 1; #const

// Fixed-point 24.8 helpers
float64 wl_fixed_to_double(s32 fixed) #inline {
    return cast(float64, fixed) / 256.0;
}

s32 wl_fixed_from_double(float64 value) #inline {
    return cast(s32, value * 256.0);
}

s32 wl_fixed_to_int(s32 fixed) #inline {
    return fixed / 256;
}

s32 wl_fixed_from_int(s32 value) #inline {
    return value * 256;
}

// libwayland-client core externs
wl_event_queue_destroy(wl_event_queue* queue) #extern wayland

wl_proxy* wl_proxy_marshal_flags(wl_proxy* proxy, u32 opcode, wl_interface* iface, u32 version, u32 flags, ... args) #extern wayland
wl_proxy* wl_proxy_marshal_array_flags(wl_proxy* proxy, u32 opcode, wl_interface* iface, u32 version, u32 flags, wl_argument* args) #extern wayland
wl_proxy_marshal(wl_proxy* proxy, u32 opcode, ... args) #extern wayland
wl_proxy_marshal_array(wl_proxy* proxy, u32 opcode, wl_argument* args) #extern wayland
wl_proxy* wl_proxy_create(wl_proxy* factory, wl_interface* iface) #extern wayland
void* wl_proxy_create_wrapper(void* proxy) #extern wayland
wl_proxy_wrapper_destroy(void* proxy_wrapper) #extern wayland
wl_proxy* wl_proxy_marshal_constructor(wl_proxy* proxy, u32 opcode, wl_interface* iface, ... args) #extern wayland
wl_proxy* wl_proxy_marshal_constructor_versioned(wl_proxy* proxy, u32 opcode, wl_interface* iface, u32 version, ... args) #extern wayland
wl_proxy* wl_proxy_marshal_array_constructor(wl_proxy* proxy, u32 opcode, wl_argument* args, wl_interface* iface) #extern wayland
wl_proxy* wl_proxy_marshal_array_constructor_versioned(wl_proxy* proxy, u32 opcode, wl_argument* args, wl_interface* iface, u32 version) #extern wayland
wl_proxy_destroy(wl_proxy* proxy) #extern wayland
s32 wl_proxy_add_listener(wl_proxy* proxy, void* implementation, void* data) #extern wayland
void* wl_proxy_get_listener(wl_proxy* proxy) #extern wayland
s32 wl_proxy_add_dispatcher(wl_proxy* proxy, wl_dispatcher_func_t dispatcher_func, void* dispatcher_data, void* data) #extern wayland
wl_proxy_set_user_data(wl_proxy* proxy, void* user_data) #extern wayland
void* wl_proxy_get_user_data(wl_proxy* proxy) #extern wayland
u32 wl_proxy_get_version(wl_proxy* proxy) #extern wayland
u32 wl_proxy_get_id(wl_proxy* proxy) #extern wayland
wl_proxy_set_tag(wl_proxy* proxy, u8** tag) #extern wayland
u8** wl_proxy_get_tag(wl_proxy* proxy) #extern wayland
u8* wl_proxy_get_class(wl_proxy* proxy) #extern wayland
wl_interface* wl_proxy_get_interface(wl_proxy* proxy) #extern wayland
wl_display* wl_proxy_get_display(wl_proxy* proxy) #extern wayland
wl_proxy_set_queue(wl_proxy* proxy, wl_event_queue* queue) #extern wayland
wl_event_queue* wl_proxy_get_queue(wl_proxy* proxy) #extern wayland
u8* wl_event_queue_get_name(wl_event_queue* queue) #extern wayland

wl_display* wl_display_connect(u8* name) #extern wayland
wl_display* wl_display_connect_to_fd(s32 fd) #extern wayland
wl_display_disconnect(wl_display* display) #extern wayland
s32 wl_display_get_fd(wl_display* display) #extern wayland
s32 wl_display_dispatch(wl_display* display) #extern wayland
s32 wl_display_dispatch_queue(wl_display* display, wl_event_queue* queue) #extern wayland
s32 wl_display_dispatch_timeout(wl_display* display, Timespec* timeout) #extern wayland
s32 wl_display_dispatch_queue_timeout(wl_display* display, wl_event_queue* queue, Timespec* timeout) #extern wayland
s32 wl_display_dispatch_queue_pending(wl_display* display, wl_event_queue* queue) #extern wayland
s32 wl_display_dispatch_pending(wl_display* display) #extern wayland
s32 wl_display_get_error(wl_display* display) #extern wayland
u32 wl_display_get_protocol_error(wl_display* display, wl_interface** iface, u32* id) #extern wayland
s32 wl_display_flush(wl_display* display) #extern wayland
s32 wl_display_roundtrip_queue(wl_display* display, wl_event_queue* queue) #extern wayland
s32 wl_display_roundtrip(wl_display* display) #extern wayland
wl_event_queue* wl_display_create_queue(wl_display* display) #extern wayland
wl_event_queue* wl_display_create_queue_with_name(wl_display* display, u8* name) #extern wayland
s32 wl_display_prepare_read_queue(wl_display* display, wl_event_queue* queue) #extern wayland
s32 wl_display_prepare_read(wl_display* display) #extern wayland
wl_display_cancel_read(wl_display* display) #extern wayland
s32 wl_display_read_events(wl_display* display) #extern wayland
wl_display_set_max_buffer_size(wl_display* display, u64 max_buffer_size) #extern wayland

wl_list_init(wl_list* list) #extern wayland
wl_list_insert(wl_list* list, wl_list* element) #extern wayland
wl_list_remove(wl_list* element) #extern wayland
s32 wl_list_length(wl_list* list) #extern wayland
s32 wl_list_empty(wl_list* list) #extern wayland
wl_list_insert_list(wl_list* list, wl_list* other) #extern wayland

wl_array_init(wl_array* array) #extern wayland
wl_array_release(wl_array* array) #extern wayland
void* wl_array_add(wl_array* array, u64 size) #extern wayland
s32 wl_array_copy(wl_array* array, wl_array* source) #extern wayland

// Core protocol enums
enum wl_shm_format : u32 {
    WL_SHM_FORMAT_ARGB8888 = 0;
    WL_SHM_FORMAT_XRGB8888 = 1;
}

[flags]
enum wl_data_device_manager_dnd_action : u32 {
    WL_DATA_DEVICE_MANAGER_DND_ACTION_NONE = 0;
    WL_DATA_DEVICE_MANAGER_DND_ACTION_COPY = 1;
    WL_DATA_DEVICE_MANAGER_DND_ACTION_MOVE = 2;
    WL_DATA_DEVICE_MANAGER_DND_ACTION_ASK  = 4;
}

[flags]
enum wl_seat_capability : u32 {
    WL_SEAT_CAPABILITY_POINTER  = 1;
    WL_SEAT_CAPABILITY_KEYBOARD = 2;
    WL_SEAT_CAPABILITY_TOUCH    = 4;
}

enum wl_pointer_button_state : u32 {
    WL_POINTER_BUTTON_STATE_RELEASED = 0;
    WL_POINTER_BUTTON_STATE_PRESSED  = 1;
}

enum wl_pointer_axis : u32 {
    WL_POINTER_AXIS_VERTICAL_SCROLL   = 0;
    WL_POINTER_AXIS_HORIZONTAL_SCROLL = 1;
}

enum wl_pointer_axis_source : u32 {
    WL_POINTER_AXIS_SOURCE_WHEEL      = 0;
    WL_POINTER_AXIS_SOURCE_FINGER     = 1;
    WL_POINTER_AXIS_SOURCE_CONTINUOUS = 2;
    WL_POINTER_AXIS_SOURCE_WHEEL_TILT = 3;
}

enum wl_keyboard_keymap_format : u32 {
    WL_KEYBOARD_KEYMAP_FORMAT_NO_KEYMAP = 0;
    WL_KEYBOARD_KEYMAP_FORMAT_XKB_V1    = 1;
}

enum wl_keyboard_key_state : u32 {
    WL_KEYBOARD_KEY_STATE_RELEASED = 0;
    WL_KEYBOARD_KEY_STATE_PRESSED  = 1;
    WL_KEYBOARD_KEY_STATE_REPEATED = 2;
}

enum wl_output_subpixel : s32 {
    WL_OUTPUT_SUBPIXEL_UNKNOWN        = 0;
    WL_OUTPUT_SUBPIXEL_NONE           = 1;
    WL_OUTPUT_SUBPIXEL_HORIZONTAL_RGB = 2;
    WL_OUTPUT_SUBPIXEL_HORIZONTAL_BGR = 3;
    WL_OUTPUT_SUBPIXEL_VERTICAL_RGB   = 4;
    WL_OUTPUT_SUBPIXEL_VERTICAL_BGR   = 5;
}

enum wl_output_transform : s32 {
    WL_OUTPUT_TRANSFORM_NORMAL      = 0;
    WL_OUTPUT_TRANSFORM_90          = 1;
    WL_OUTPUT_TRANSFORM_180         = 2;
    WL_OUTPUT_TRANSFORM_270         = 3;
    WL_OUTPUT_TRANSFORM_FLIPPED     = 4;
    WL_OUTPUT_TRANSFORM_FLIPPED_90  = 5;
    WL_OUTPUT_TRANSFORM_FLIPPED_180 = 6;
    WL_OUTPUT_TRANSFORM_FLIPPED_270 = 7;
}

[flags]
enum wl_output_mode : u32 {
    WL_OUTPUT_MODE_CURRENT   = 0x1;
    WL_OUTPUT_MODE_PREFERRED = 0x2;
}

// xdg-shell enums
enum xdg_toplevel_resize_edge : u32 {
    XDG_TOPLEVEL_RESIZE_EDGE_NONE         = 0;
    XDG_TOPLEVEL_RESIZE_EDGE_TOP          = 1;
    XDG_TOPLEVEL_RESIZE_EDGE_BOTTOM       = 2;
    XDG_TOPLEVEL_RESIZE_EDGE_LEFT         = 4;
    XDG_TOPLEVEL_RESIZE_EDGE_TOP_LEFT     = 5;
    XDG_TOPLEVEL_RESIZE_EDGE_BOTTOM_LEFT  = 6;
    XDG_TOPLEVEL_RESIZE_EDGE_RIGHT        = 8;
    XDG_TOPLEVEL_RESIZE_EDGE_TOP_RIGHT    = 9;
    XDG_TOPLEVEL_RESIZE_EDGE_BOTTOM_RIGHT = 10;
}

enum xdg_toplevel_state : u32 {
    XDG_TOPLEVEL_STATE_MAXIMIZED    = 1;
    XDG_TOPLEVEL_STATE_FULLSCREEN   = 2;
    XDG_TOPLEVEL_STATE_RESIZING     = 3;
    XDG_TOPLEVEL_STATE_ACTIVATED    = 4;
    XDG_TOPLEVEL_STATE_TILED_LEFT   = 5;
    XDG_TOPLEVEL_STATE_TILED_RIGHT  = 6;
    XDG_TOPLEVEL_STATE_TILED_TOP    = 7;
    XDG_TOPLEVEL_STATE_TILED_BOTTOM = 8;
    XDG_TOPLEVEL_STATE_SUSPENDED    = 9;
}

// xdg-decoration-unstable-v1 enums
enum zxdg_toplevel_decoration_v1_mode : u32 {
    ZXDG_TOPLEVEL_DECORATION_V1_MODE_CLIENT_SIDE = 1;
    ZXDG_TOPLEVEL_DECORATION_V1_MODE_SERVER_SIDE = 2;
}

// Listener callback interfaces and structs
interface wl_display_error_callback(void* data, wl_display* display, void* object_id, u32 code, u8* message)
interface wl_display_delete_id_callback(void* data, wl_display* display, u32 id)

struct wl_display_listener {
    error: wl_display_error_callback;
    delete_id: wl_display_delete_id_callback;
}

interface wl_registry_global_callback(void* data, wl_registry* registry, u32 name, u8* iface, u32 version)
interface wl_registry_global_remove_callback(void* data, wl_registry* registry, u32 name)

struct wl_registry_listener {
    global: wl_registry_global_callback;
    global_remove: wl_registry_global_remove_callback;
}

interface wl_callback_done_callback(void* data, wl_callback* callback, u32 callback_data)

struct wl_callback_listener {
    done: wl_callback_done_callback;
}

interface wl_shm_format_callback(void* data, wl_shm* shm, u32 format)

struct wl_shm_listener {
    format: wl_shm_format_callback;
}

interface wl_buffer_release_callback(void* data, wl_buffer* buffer)

struct wl_buffer_listener {
    release: wl_buffer_release_callback;
}

interface wl_data_offer_offer_callback(void* data, wl_data_offer* data_offer, u8* mime_type)
interface wl_data_offer_source_actions_callback(void* data, wl_data_offer* data_offer, u32 source_actions)
interface wl_data_offer_action_callback(void* data, wl_data_offer* data_offer, u32 dnd_action)

struct wl_data_offer_listener {
    offer: wl_data_offer_offer_callback;
    source_actions: wl_data_offer_source_actions_callback;
    action: wl_data_offer_action_callback;
}

interface wl_data_source_target_callback(void* data, wl_data_source* data_source, u8* mime_type)
interface wl_data_source_send_callback(void* data, wl_data_source* data_source, u8* mime_type, s32 fd)
interface wl_data_source_cancelled_callback(void* data, wl_data_source* data_source)
interface wl_data_source_dnd_drop_performed_callback(void* data, wl_data_source* data_source)
interface wl_data_source_dnd_finished_callback(void* data, wl_data_source* data_source)
interface wl_data_source_action_callback(void* data, wl_data_source* data_source, u32 dnd_action)

struct wl_data_source_listener {
    target: wl_data_source_target_callback;
    send: wl_data_source_send_callback;
    cancelled: wl_data_source_cancelled_callback;
    dnd_drop_performed: wl_data_source_dnd_drop_performed_callback;
    dnd_finished: wl_data_source_dnd_finished_callback;
    action: wl_data_source_action_callback;
}

interface wl_data_device_data_offer_callback(void* data, wl_data_device* data_device, wl_data_offer* id)
interface wl_data_device_enter_callback(void* data, wl_data_device* data_device, u32 serial, wl_surface* surface, s32 x, s32 y, wl_data_offer* id)
interface wl_data_device_leave_callback(void* data, wl_data_device* data_device)
interface wl_data_device_motion_callback(void* data, wl_data_device* data_device, u32 time, s32 x, s32 y)
interface wl_data_device_drop_callback(void* data, wl_data_device* data_device)
interface wl_data_device_selection_callback(void* data, wl_data_device* data_device, wl_data_offer* id)

struct wl_data_device_listener {
    data_offer: wl_data_device_data_offer_callback;
    enter: wl_data_device_enter_callback;
    leave: wl_data_device_leave_callback;
    motion: wl_data_device_motion_callback;
    drop: wl_data_device_drop_callback;
    selection: wl_data_device_selection_callback;
}

interface wl_surface_enter_callback(void* data, wl_surface* surface, wl_output* output)
interface wl_surface_leave_callback(void* data, wl_surface* surface, wl_output* output)
interface wl_surface_preferred_buffer_scale_callback(void* data, wl_surface* surface, s32 factor)
interface wl_surface_preferred_buffer_transform_callback(void* data, wl_surface* surface, u32 transform)

struct wl_surface_listener {
    enter: wl_surface_enter_callback;
    leave: wl_surface_leave_callback;
    preferred_buffer_scale: wl_surface_preferred_buffer_scale_callback;
    preferred_buffer_transform: wl_surface_preferred_buffer_transform_callback;
}

interface wl_seat_capabilities_callback(void* data, wl_seat* seat, u32 capabilities)
interface wl_seat_name_callback(void* data, wl_seat* seat, u8* name)

struct wl_seat_listener {
    capabilities: wl_seat_capabilities_callback;
    name: wl_seat_name_callback;
}

interface wl_pointer_enter_callback(void* data, wl_pointer* pointer, u32 serial, wl_surface* surface, s32 surface_x, s32 surface_y)
interface wl_pointer_leave_callback(void* data, wl_pointer* pointer, u32 serial, wl_surface* surface)
interface wl_pointer_motion_callback(void* data, wl_pointer* pointer, u32 time, s32 surface_x, s32 surface_y)
interface wl_pointer_button_callback(void* data, wl_pointer* pointer, u32 serial, u32 time, u32 button, u32 state)
interface wl_pointer_axis_callback(void* data, wl_pointer* pointer, u32 time, u32 axis, s32 value)
interface wl_pointer_frame_callback(void* data, wl_pointer* pointer)
interface wl_pointer_axis_source_callback(void* data, wl_pointer* pointer, u32 axis_source)
interface wl_pointer_axis_stop_callback(void* data, wl_pointer* pointer, u32 time, u32 axis)
interface wl_pointer_axis_discrete_callback(void* data, wl_pointer* pointer, u32 axis, s32 discrete)
interface wl_pointer_axis_value120_callback(void* data, wl_pointer* pointer, u32 axis, s32 value120)
interface wl_pointer_axis_relative_direction_callback(void* data, wl_pointer* pointer, u32 axis, u32 direction)

struct wl_pointer_listener {
    enter: wl_pointer_enter_callback;
    leave: wl_pointer_leave_callback;
    motion: wl_pointer_motion_callback;
    button: wl_pointer_button_callback;
    axis: wl_pointer_axis_callback;
    frame: wl_pointer_frame_callback;
    axis_source: wl_pointer_axis_source_callback;
    axis_stop: wl_pointer_axis_stop_callback;
    axis_discrete: wl_pointer_axis_discrete_callback;
    axis_value120: wl_pointer_axis_value120_callback;
    axis_relative_direction: wl_pointer_axis_relative_direction_callback;
}

interface wl_keyboard_keymap_callback(void* data, wl_keyboard* keyboard, u32 format, s32 fd, u32 size)
interface wl_keyboard_enter_callback(void* data, wl_keyboard* keyboard, u32 serial, wl_surface* surface, wl_array* keys)
interface wl_keyboard_leave_callback(void* data, wl_keyboard* keyboard, u32 serial, wl_surface* surface)
interface wl_keyboard_key_callback(void* data, wl_keyboard* keyboard, u32 serial, u32 time, u32 key, u32 state)
interface wl_keyboard_modifiers_callback(void* data, wl_keyboard* keyboard, u32 serial, u32 mods_depressed, u32 mods_latched, u32 mods_locked, u32 group)
interface wl_keyboard_repeat_info_callback(void* data, wl_keyboard* keyboard, s32 rate, s32 delay)

struct wl_keyboard_listener {
    keymap: wl_keyboard_keymap_callback;
    enter: wl_keyboard_enter_callback;
    leave: wl_keyboard_leave_callback;
    key: wl_keyboard_key_callback;
    modifiers: wl_keyboard_modifiers_callback;
    repeat_info: wl_keyboard_repeat_info_callback;
}

interface wl_touch_down_callback(void* data, wl_touch* touch, u32 serial, u32 time, wl_surface* surface, s32 id, s32 x, s32 y)
interface wl_touch_up_callback(void* data, wl_touch* touch, u32 serial, u32 time, s32 id)
interface wl_touch_motion_callback(void* data, wl_touch* touch, u32 time, s32 id, s32 x, s32 y)
interface wl_touch_frame_callback(void* data, wl_touch* touch)
interface wl_touch_cancel_callback(void* data, wl_touch* touch)
interface wl_touch_shape_callback(void* data, wl_touch* touch, s32 id, s32 major, s32 minor)
interface wl_touch_orientation_callback(void* data, wl_touch* touch, s32 id, s32 orientation)

struct wl_touch_listener {
    down: wl_touch_down_callback;
    up: wl_touch_up_callback;
    motion: wl_touch_motion_callback;
    frame: wl_touch_frame_callback;
    cancel: wl_touch_cancel_callback;
    shape: wl_touch_shape_callback;
    orientation: wl_touch_orientation_callback;
}

interface wl_output_geometry_callback(void* data, wl_output* output, s32 x, s32 y, s32 physical_width, s32 physical_height, s32 subpixel, u8* make, u8* model, s32 transform)
interface wl_output_mode_callback(void* data, wl_output* output, u32 flags, s32 width, s32 height, s32 refresh)
interface wl_output_done_callback(void* data, wl_output* output)
interface wl_output_scale_callback(void* data, wl_output* output, s32 factor)
interface wl_output_name_callback(void* data, wl_output* output, u8* name)
interface wl_output_description_callback(void* data, wl_output* output, u8* description)

struct wl_output_listener {
    geometry: wl_output_geometry_callback;
    mode: wl_output_mode_callback;
    done: wl_output_done_callback;
    scale: wl_output_scale_callback;
    name: wl_output_name_callback;
    description: wl_output_description_callback;
}

interface xdg_wm_base_ping_callback(void* data, xdg_wm_base* wm_base, u32 serial)

struct xdg_wm_base_listener {
    ping: xdg_wm_base_ping_callback;
}

interface xdg_surface_configure_callback(void* data, xdg_surface* surface, u32 serial)

struct xdg_surface_listener {
    configure: xdg_surface_configure_callback;
}

interface xdg_toplevel_configure_callback(void* data, xdg_toplevel* toplevel, s32 width, s32 height, wl_array* states)
interface xdg_toplevel_close_callback(void* data, xdg_toplevel* toplevel)
interface xdg_toplevel_configure_bounds_callback(void* data, xdg_toplevel* toplevel, s32 width, s32 height)
interface xdg_toplevel_wm_capabilities_callback(void* data, xdg_toplevel* toplevel, wl_array* capabilities)

struct xdg_toplevel_listener {
    configure: xdg_toplevel_configure_callback;
    close: xdg_toplevel_close_callback;
    configure_bounds: xdg_toplevel_configure_bounds_callback;
    wm_capabilities: xdg_toplevel_wm_capabilities_callback;
}

interface xdg_popup_configure_callback(void* data, xdg_popup* popup, s32 x, s32 y, s32 width, s32 height)
interface xdg_popup_popup_done_callback(void* data, xdg_popup* popup)
interface xdg_popup_repositioned_callback(void* data, xdg_popup* popup, u32 token)

struct xdg_popup_listener {
    configure: xdg_popup_configure_callback;
    popup_done: xdg_popup_popup_done_callback;
    repositioned: xdg_popup_repositioned_callback;
}

interface zxdg_toplevel_decoration_v1_configure_callback(void* data, zxdg_toplevel_decoration_v1* decoration, u32 mode)

struct zxdg_toplevel_decoration_v1_listener {
    configure: zxdg_toplevel_decoration_v1_configure_callback;
}

// Protocol interface descriptors (populated by init_wayland_interfaces)
wl_display_interface: wl_interface;
wl_registry_interface: wl_interface;
wl_callback_interface: wl_interface;
wl_compositor_interface: wl_interface;
wl_shm_pool_interface: wl_interface;
wl_shm_interface: wl_interface;
wl_buffer_interface: wl_interface;
wl_data_offer_interface: wl_interface;
wl_data_source_interface: wl_interface;
wl_data_device_interface: wl_interface;
wl_data_device_manager_interface: wl_interface;
wl_surface_interface: wl_interface;
wl_seat_interface: wl_interface;
wl_pointer_interface: wl_interface;
wl_keyboard_interface: wl_interface;
wl_touch_interface: wl_interface;
wl_output_interface: wl_interface;
wl_region_interface: wl_interface;
wl_subcompositor_interface: wl_interface;
wl_subsurface_interface: wl_interface;

xdg_wm_base_interface: wl_interface;
xdg_positioner_interface: wl_interface;
xdg_surface_interface: wl_interface;
xdg_toplevel_interface: wl_interface;
xdg_popup_interface: wl_interface;

zxdg_decoration_manager_v1_interface: wl_interface;
zxdg_toplevel_decoration_v1_interface: wl_interface;

xdg_toplevel_icon_manager_v1_interface: wl_interface;
xdg_toplevel_icon_v1_interface: wl_interface;

interface xdg_toplevel_icon_manager_v1_icon_size_callback(void* data, xdg_toplevel_icon_manager_v1* manager, s32 size)
interface xdg_toplevel_icon_manager_v1_done_callback(void* data, xdg_toplevel_icon_manager_v1* manager)

struct xdg_toplevel_icon_manager_v1_listener {
    icon_size: xdg_toplevel_icon_manager_v1_icon_size_callback;
    done: xdg_toplevel_icon_manager_v1_done_callback;
}

init_wayland_interfaces() {
    if wayland_interfaces_initialized return;
    wayland_interfaces_initialized = true;

    // Shared type arrays
    wayland_types[8]  = &wl_callback_interface;
    wayland_types[9]  = &wl_registry_interface;
    wayland_types[10] = &wl_surface_interface;
    wayland_types[11] = &wl_region_interface;
    wayland_types[12] = &wl_buffer_interface;
    wayland_types[18] = &wl_shm_pool_interface;
    wayland_types[21] = &wl_data_source_interface;
    wayland_types[22] = &wl_surface_interface;
    wayland_types[23] = &wl_surface_interface;
    wayland_types[25] = &wl_data_source_interface;
    wayland_types[27] = &wl_data_offer_interface;
    wayland_types[29] = &wl_surface_interface;
    wayland_types[32] = &wl_data_offer_interface;
    wayland_types[33] = &wl_data_offer_interface;
    wayland_types[34] = &wl_data_source_interface;
    wayland_types[35] = &wl_data_device_interface;
    wayland_types[36] = &wl_seat_interface;
    wayland_types[37] = &wl_buffer_interface;
    wayland_types[40] = &wl_callback_interface;
    wayland_types[41] = &wl_region_interface;
    wayland_types[42] = &wl_region_interface;
    wayland_types[43] = &wl_output_interface;
    wayland_types[44] = &wl_output_interface;
    wayland_types[45] = &wl_pointer_interface;
    wayland_types[46] = &wl_keyboard_interface;
    wayland_types[47] = &wl_touch_interface;
    wayland_types[49] = &wl_surface_interface;
    wayland_types[53] = &wl_surface_interface;
    wayland_types[57] = &wl_surface_interface;
    wayland_types[59] = &wl_surface_interface;
    wayland_types[62] = &wl_surface_interface;
    wayland_types[65] = &wl_surface_interface;
    wayland_types[69] = &wl_subsurface_interface;
    wayland_types[70] = &wl_surface_interface;
    wayland_types[71] = &wl_surface_interface;
    wayland_types[72] = &wl_surface_interface;
    wayland_types[73] = &wl_surface_interface;

    // wl_display
    wl_display_requests[0] = { name = "sync".data;         signature = "n".data;   types = &wayland_types[8]; }
    wl_display_requests[1] = { name = "get_registry".data; signature = "n".data;   types = &wayland_types[9]; }
    wl_display_events[0]   = { name = "error".data;        signature = "ous".data; types = &wayland_types[0]; }
    wl_display_events[1]   = { name = "delete_id".data;    signature = "u".data;   types = &wayland_types[0]; }
    wl_display_interface = {
        name = "wl_display".data; version = 1;
        method_count = 2; methods = &wl_display_requests[0];
        event_count = 2;  events = &wl_display_events[0];
    }

    // wl_registry
    wl_registry_requests[0] = { name = "bind".data;          signature = "usun".data; types = &wayland_types[0]; }
    wl_registry_events[0]   = { name = "global".data;        signature = "usu".data;  types = &wayland_types[0]; }
    wl_registry_events[1]   = { name = "global_remove".data; signature = "u".data;    types = &wayland_types[0]; }
    wl_registry_interface = {
        name = "wl_registry".data; version = 1;
        method_count = 1; methods = &wl_registry_requests[0];
        event_count = 2;  events = &wl_registry_events[0];
    }

    // wl_callback
    wl_callback_events[0] = { name = "done".data; signature = "u".data; types = &wayland_types[0]; }
    wl_callback_interface = {
        name = "wl_callback".data; version = 1;
        method_count = 0; methods = null;
        event_count = 1;  events = &wl_callback_events[0];
    }

    // wl_compositor
    wl_compositor_requests[0] = { name = "create_surface".data; signature = "n".data; types = &wayland_types[10]; }
    wl_compositor_requests[1] = { name = "create_region".data;  signature = "n".data; types = &wayland_types[11]; }
    wl_compositor_interface = {
        name = "wl_compositor".data; version = 6;
        method_count = 2; methods = &wl_compositor_requests[0];
        event_count = 0;  events = null;
    }

    // wl_shm_pool
    wl_shm_pool_requests[0] = { name = "create_buffer".data; signature = "niiiiu".data; types = &wayland_types[12]; }
    wl_shm_pool_requests[1] = { name = "destroy".data;       signature = "".data;       types = &wayland_types[0]; }
    wl_shm_pool_requests[2] = { name = "resize".data;        signature = "i".data;      types = &wayland_types[0]; }
    wl_shm_pool_interface = {
        name = "wl_shm_pool".data; version = 2;
        method_count = 3; methods = &wl_shm_pool_requests[0];
        event_count = 0;  events = null;
    }

    // wl_shm
    wl_shm_requests[0] = { name = "create_pool".data; signature = "nhi".data; types = &wayland_types[18]; }
    wl_shm_requests[1] = { name = "release".data;     signature = "2".data;   types = &wayland_types[0]; }
    wl_shm_events[0]   = { name = "format".data;      signature = "u".data;   types = &wayland_types[0]; }
    wl_shm_interface = {
        name = "wl_shm".data; version = 2;
        method_count = 2; methods = &wl_shm_requests[0];
        event_count = 1;  events = &wl_shm_events[0];
    }

    // wl_buffer
    wl_buffer_requests[0] = { name = "destroy".data; signature = "".data; types = &wayland_types[0]; }
    wl_buffer_events[0]   = { name = "release".data; signature = "".data; types = &wayland_types[0]; }
    wl_buffer_interface = {
        name = "wl_buffer".data; version = 1;
        method_count = 1; methods = &wl_buffer_requests[0];
        event_count = 1;  events = &wl_buffer_events[0];
    }

    // wl_data_offer
    wl_data_offer_requests[0] = { name = "accept".data;      signature = "u?s".data; types = &wayland_types[0]; }
    wl_data_offer_requests[1] = { name = "receive".data;     signature = "sh".data;  types = &wayland_types[0]; }
    wl_data_offer_requests[2] = { name = "destroy".data;     signature = "".data;    types = &wayland_types[0]; }
    wl_data_offer_requests[3] = { name = "finish".data;      signature = "3".data;   types = &wayland_types[0]; }
    wl_data_offer_requests[4] = { name = "set_actions".data; signature = "3uu".data; types = &wayland_types[0]; }
    wl_data_offer_events[0]   = { name = "offer".data;          signature = "s".data;  types = &wayland_types[0]; }
    wl_data_offer_events[1]   = { name = "source_actions".data; signature = "3u".data; types = &wayland_types[0]; }
    wl_data_offer_events[2]   = { name = "action".data;         signature = "3u".data; types = &wayland_types[0]; }
    wl_data_offer_interface = {
        name = "wl_data_offer".data; version = 3;
        method_count = 5; methods = &wl_data_offer_requests[0];
        event_count = 3;  events = &wl_data_offer_events[0];
    }

    // wl_data_source
    wl_data_source_requests[0] = { name = "offer".data;       signature = "s".data;  types = &wayland_types[0]; }
    wl_data_source_requests[1] = { name = "destroy".data;     signature = "".data;   types = &wayland_types[0]; }
    wl_data_source_requests[2] = { name = "set_actions".data; signature = "3u".data; types = &wayland_types[0]; }
    wl_data_source_events[0]   = { name = "target".data;             signature = "?s".data; types = &wayland_types[0]; }
    wl_data_source_events[1]   = { name = "send".data;               signature = "sh".data; types = &wayland_types[0]; }
    wl_data_source_events[2]   = { name = "cancelled".data;          signature = "".data;   types = &wayland_types[0]; }
    wl_data_source_events[3]   = { name = "dnd_drop_performed".data; signature = "3".data;  types = &wayland_types[0]; }
    wl_data_source_events[4]   = { name = "dnd_finished".data;       signature = "3".data;  types = &wayland_types[0]; }
    wl_data_source_events[5]   = { name = "action".data;             signature = "3u".data; types = &wayland_types[0]; }
    wl_data_source_interface = {
        name = "wl_data_source".data; version = 3;
        method_count = 3; methods = &wl_data_source_requests[0];
        event_count = 6;  events = &wl_data_source_events[0];
    }

    // wl_data_device
    wl_data_device_requests[0] = { name = "start_drag".data;    signature = "?oo?ou".data; types = &wayland_types[21]; }
    wl_data_device_requests[1] = { name = "set_selection".data; signature = "?ou".data;    types = &wayland_types[25]; }
    wl_data_device_requests[2] = { name = "release".data;       signature = "2".data;      types = &wayland_types[0]; }
    wl_data_device_events[0]   = { name = "data_offer".data; signature = "n".data;      types = &wayland_types[27]; }
    wl_data_device_events[1]   = { name = "enter".data;      signature = "uoff?o".data; types = &wayland_types[28]; }
    wl_data_device_events[2]   = { name = "leave".data;      signature = "".data;       types = &wayland_types[0]; }
    wl_data_device_events[3]   = { name = "motion".data;     signature = "uff".data;    types = &wayland_types[0]; }
    wl_data_device_events[4]   = { name = "drop".data;       signature = "".data;       types = &wayland_types[0]; }
    wl_data_device_events[5]   = { name = "selection".data;  signature = "?o".data;     types = &wayland_types[33]; }
    wl_data_device_interface = {
        name = "wl_data_device".data; version = 3;
        method_count = 3; methods = &wl_data_device_requests[0];
        event_count = 6;  events = &wl_data_device_events[0];
    }

    // wl_data_device_manager
    wl_data_device_manager_requests[0] = { name = "create_data_source".data; signature = "n".data;  types = &wayland_types[34]; }
    wl_data_device_manager_requests[1] = { name = "get_data_device".data;    signature = "no".data; types = &wayland_types[35]; }
    wl_data_device_manager_interface = {
        name = "wl_data_device_manager".data; version = 3;
        method_count = 2; methods = &wl_data_device_manager_requests[0];
        event_count = 0;  events = null;
    }

    // wl_surface
    wl_surface_requests[0]  = { name = "destroy".data;              signature = "".data;      types = &wayland_types[0]; }
    wl_surface_requests[1]  = { name = "attach".data;               signature = "?oii".data;  types = &wayland_types[37]; }
    wl_surface_requests[2]  = { name = "damage".data;               signature = "iiii".data;  types = &wayland_types[0]; }
    wl_surface_requests[3]  = { name = "frame".data;                signature = "n".data;     types = &wayland_types[40]; }
    wl_surface_requests[4]  = { name = "set_opaque_region".data;    signature = "?o".data;    types = &wayland_types[41]; }
    wl_surface_requests[5]  = { name = "set_input_region".data;     signature = "?o".data;    types = &wayland_types[42]; }
    wl_surface_requests[6]  = { name = "commit".data;               signature = "".data;      types = &wayland_types[0]; }
    wl_surface_requests[7]  = { name = "set_buffer_transform".data; signature = "2i".data;    types = &wayland_types[0]; }
    wl_surface_requests[8]  = { name = "set_buffer_scale".data;     signature = "3i".data;    types = &wayland_types[0]; }
    wl_surface_requests[9]  = { name = "damage_buffer".data;        signature = "4iiii".data; types = &wayland_types[0]; }
    wl_surface_requests[10] = { name = "offset".data;               signature = "5ii".data;   types = &wayland_types[0]; }
    wl_surface_events[0]    = { name = "enter".data;                      signature = "o".data;  types = &wayland_types[43]; }
    wl_surface_events[1]    = { name = "leave".data;                      signature = "o".data;  types = &wayland_types[44]; }
    wl_surface_events[2]    = { name = "preferred_buffer_scale".data;     signature = "6i".data; types = &wayland_types[0]; }
    wl_surface_events[3]    = { name = "preferred_buffer_transform".data; signature = "6u".data; types = &wayland_types[0]; }
    wl_surface_interface = {
        name = "wl_surface".data; version = 6;
        method_count = 11; methods = &wl_surface_requests[0];
        event_count = 4;   events = &wl_surface_events[0];
    }

    // wl_seat
    wl_seat_requests[0] = { name = "get_pointer".data;  signature = "n".data; types = &wayland_types[45]; }
    wl_seat_requests[1] = { name = "get_keyboard".data; signature = "n".data; types = &wayland_types[46]; }
    wl_seat_requests[2] = { name = "get_touch".data;    signature = "n".data; types = &wayland_types[47]; }
    wl_seat_requests[3] = { name = "release".data;      signature = "5".data; types = &wayland_types[0]; }
    wl_seat_events[0]   = { name = "capabilities".data; signature = "u".data;  types = &wayland_types[0]; }
    wl_seat_events[1]   = { name = "name".data;         signature = "2s".data; types = &wayland_types[0]; }
    wl_seat_interface = {
        name = "wl_seat".data; version = 9;
        method_count = 4; methods = &wl_seat_requests[0];
        event_count = 2;  events = &wl_seat_events[0];
    }

    // wl_pointer
    wl_pointer_requests[0] = { name = "set_cursor".data; signature = "u?oii".data; types = &wayland_types[48]; }
    wl_pointer_requests[1] = { name = "release".data;    signature = "3".data;     types = &wayland_types[0]; }
    wl_pointer_events[0]   = { name = "enter".data;                   signature = "uoff".data; types = &wayland_types[52]; }
    wl_pointer_events[1]   = { name = "leave".data;                   signature = "uo".data;   types = &wayland_types[56]; }
    wl_pointer_events[2]   = { name = "motion".data;                  signature = "uff".data;  types = &wayland_types[0]; }
    wl_pointer_events[3]   = { name = "button".data;                  signature = "uuuu".data; types = &wayland_types[0]; }
    wl_pointer_events[4]   = { name = "axis".data;                    signature = "uuf".data;  types = &wayland_types[0]; }
    wl_pointer_events[5]   = { name = "frame".data;                   signature = "5".data;    types = &wayland_types[0]; }
    wl_pointer_events[6]   = { name = "axis_source".data;             signature = "5u".data;   types = &wayland_types[0]; }
    wl_pointer_events[7]   = { name = "axis_stop".data;               signature = "5uu".data;  types = &wayland_types[0]; }
    wl_pointer_events[8]   = { name = "axis_discrete".data;           signature = "5ui".data;  types = &wayland_types[0]; }
    wl_pointer_events[9]   = { name = "axis_value120".data;           signature = "8ui".data;  types = &wayland_types[0]; }
    wl_pointer_events[10]  = { name = "axis_relative_direction".data; signature = "9uu".data;  types = &wayland_types[0]; }
    wl_pointer_interface = {
        name = "wl_pointer".data; version = 9;
        method_count = 2; methods = &wl_pointer_requests[0];
        event_count = 11; events = &wl_pointer_events[0];
    }

    // wl_keyboard
    wl_keyboard_requests[0] = { name = "release".data; signature = "3".data; types = &wayland_types[0]; }
    wl_keyboard_events[0]   = { name = "keymap".data;      signature = "uhu".data;   types = &wayland_types[0]; }
    wl_keyboard_events[1]   = { name = "enter".data;       signature = "uoa".data;   types = &wayland_types[58]; }
    wl_keyboard_events[2]   = { name = "leave".data;       signature = "uo".data;    types = &wayland_types[61]; }
    wl_keyboard_events[3]   = { name = "key".data;         signature = "uuuu".data;  types = &wayland_types[0]; }
    wl_keyboard_events[4]   = { name = "modifiers".data;   signature = "uuuuu".data; types = &wayland_types[0]; }
    wl_keyboard_events[5]   = { name = "repeat_info".data; signature = "4ii".data;   types = &wayland_types[0]; }
    wl_keyboard_interface = {
        name = "wl_keyboard".data; version = 9;
        method_count = 1; methods = &wl_keyboard_requests[0];
        event_count = 6;  events = &wl_keyboard_events[0];
    }

    // wl_touch
    wl_touch_requests[0] = { name = "release".data; signature = "3".data; types = &wayland_types[0]; }
    wl_touch_events[0]   = { name = "down".data;        signature = "uuoiff".data; types = &wayland_types[63]; }
    wl_touch_events[1]   = { name = "up".data;          signature = "uui".data;    types = &wayland_types[0]; }
    wl_touch_events[2]   = { name = "motion".data;      signature = "uiff".data;   types = &wayland_types[0]; }
    wl_touch_events[3]   = { name = "frame".data;       signature = "".data;       types = &wayland_types[0]; }
    wl_touch_events[4]   = { name = "cancel".data;      signature = "".data;       types = &wayland_types[0]; }
    wl_touch_events[5]   = { name = "shape".data;       signature = "6iff".data;   types = &wayland_types[0]; }
    wl_touch_events[6]   = { name = "orientation".data; signature = "6if".data;    types = &wayland_types[0]; }
    wl_touch_interface = {
        name = "wl_touch".data; version = 9;
        method_count = 1; methods = &wl_touch_requests[0];
        event_count = 7;  events = &wl_touch_events[0];
    }

    // wl_output
    wl_output_requests[0] = { name = "release".data; signature = "3".data; types = &wayland_types[0]; }
    wl_output_events[0]   = { name = "geometry".data;    signature = "iiiiissi".data; types = &wayland_types[0]; }
    wl_output_events[1]   = { name = "mode".data;        signature = "uiii".data;     types = &wayland_types[0]; }
    wl_output_events[2]   = { name = "done".data;        signature = "2".data;        types = &wayland_types[0]; }
    wl_output_events[3]   = { name = "scale".data;       signature = "2i".data;       types = &wayland_types[0]; }
    wl_output_events[4]   = { name = "name".data;        signature = "4s".data;       types = &wayland_types[0]; }
    wl_output_events[5]   = { name = "description".data; signature = "4s".data;       types = &wayland_types[0]; }
    wl_output_interface = {
        name = "wl_output".data; version = 4;
        method_count = 1; methods = &wl_output_requests[0];
        event_count = 6;  events = &wl_output_events[0];
    }

    // wl_region
    wl_region_requests[0] = { name = "destroy".data;  signature = "".data;     types = &wayland_types[0]; }
    wl_region_requests[1] = { name = "add".data;      signature = "iiii".data; types = &wayland_types[0]; }
    wl_region_requests[2] = { name = "subtract".data; signature = "iiii".data; types = &wayland_types[0]; }
    wl_region_interface = {
        name = "wl_region".data; version = 1;
        method_count = 3; methods = &wl_region_requests[0];
        event_count = 0;  events = null;
    }

    // wl_subcompositor
    wl_subcompositor_requests[0] = { name = "destroy".data;        signature = "".data;    types = &wayland_types[0]; }
    wl_subcompositor_requests[1] = { name = "get_subsurface".data; signature = "noo".data; types = &wayland_types[69]; }
    wl_subcompositor_interface = {
        name = "wl_subcompositor".data; version = 1;
        method_count = 2; methods = &wl_subcompositor_requests[0];
        event_count = 0;  events = null;
    }

    // wl_subsurface
    wl_subsurface_requests[0] = { name = "destroy".data;      signature = "".data;   types = &wayland_types[0]; }
    wl_subsurface_requests[1] = { name = "set_position".data; signature = "ii".data; types = &wayland_types[0]; }
    wl_subsurface_requests[2] = { name = "place_above".data;  signature = "o".data;  types = &wayland_types[72]; }
    wl_subsurface_requests[3] = { name = "place_below".data;  signature = "o".data;  types = &wayland_types[73]; }
    wl_subsurface_requests[4] = { name = "set_sync".data;     signature = "".data;   types = &wayland_types[0]; }
    wl_subsurface_requests[5] = { name = "set_desync".data;   signature = "".data;   types = &wayland_types[0]; }
    wl_subsurface_interface = {
        name = "wl_subsurface".data; version = 1;
        method_count = 6; methods = &wl_subsurface_requests[0];
        event_count = 0;  events = null;
    }

    // xdg-shell type arrays
    xdg_types[4]  = &xdg_positioner_interface;
    xdg_types[5]  = &xdg_surface_interface;
    xdg_types[6]  = &wl_surface_interface;
    xdg_types[7]  = &xdg_toplevel_interface;
    xdg_types[8]  = &xdg_popup_interface;
    xdg_types[9]  = &xdg_surface_interface;
    xdg_types[10] = &xdg_positioner_interface;
    xdg_types[11] = &xdg_toplevel_interface;
    xdg_types[12] = &wl_seat_interface;
    xdg_types[16] = &wl_seat_interface;
    xdg_types[18] = &wl_seat_interface;
    xdg_types[21] = &wl_output_interface;
    xdg_types[22] = &wl_seat_interface;
    xdg_types[24] = &xdg_positioner_interface;

    // xdg_wm_base
    xdg_wm_base_requests[0] = { name = "destroy".data;           signature = "".data;   types = &xdg_types[0]; }
    xdg_wm_base_requests[1] = { name = "create_positioner".data; signature = "n".data;  types = &xdg_types[4]; }
    xdg_wm_base_requests[2] = { name = "get_xdg_surface".data;   signature = "no".data; types = &xdg_types[5]; }
    xdg_wm_base_requests[3] = { name = "pong".data;              signature = "u".data;  types = &xdg_types[0]; }
    xdg_wm_base_events[0]   = { name = "ping".data;              signature = "u".data;  types = &xdg_types[0]; }
    xdg_wm_base_interface = {
        name = "xdg_wm_base".data; version = 6;
        method_count = 4; methods = &xdg_wm_base_requests[0];
        event_count = 1;  events = &xdg_wm_base_events[0];
    }

    // xdg_positioner
    xdg_positioner_requests[0] = { name = "destroy".data;                   signature = "".data;     types = &xdg_types[0]; }
    xdg_positioner_requests[1] = { name = "set_size".data;                  signature = "ii".data;   types = &xdg_types[0]; }
    xdg_positioner_requests[2] = { name = "set_anchor_rect".data;           signature = "iiii".data; types = &xdg_types[0]; }
    xdg_positioner_requests[3] = { name = "set_anchor".data;                signature = "u".data;    types = &xdg_types[0]; }
    xdg_positioner_requests[4] = { name = "set_gravity".data;               signature = "u".data;    types = &xdg_types[0]; }
    xdg_positioner_requests[5] = { name = "set_constraint_adjustment".data; signature = "u".data;    types = &xdg_types[0]; }
    xdg_positioner_requests[6] = { name = "set_offset".data;                signature = "ii".data;   types = &xdg_types[0]; }
    xdg_positioner_requests[7] = { name = "set_reactive".data;              signature = "3".data;    types = &xdg_types[0]; }
    xdg_positioner_requests[8] = { name = "set_parent_size".data;           signature = "3ii".data;  types = &xdg_types[0]; }
    xdg_positioner_requests[9] = { name = "set_parent_configure".data;      signature = "3u".data;   types = &xdg_types[0]; }
    xdg_positioner_interface = {
        name = "xdg_positioner".data; version = 6;
        method_count = 10; methods = &xdg_positioner_requests[0];
        event_count = 0;   events = null;
    }

    // xdg_surface
    xdg_surface_requests[0] = { name = "destroy".data;             signature = "".data;     types = &xdg_types[0]; }
    xdg_surface_requests[1] = { name = "get_toplevel".data;        signature = "n".data;    types = &xdg_types[7]; }
    xdg_surface_requests[2] = { name = "get_popup".data;           signature = "n?oo".data; types = &xdg_types[8]; }
    xdg_surface_requests[3] = { name = "set_window_geometry".data; signature = "iiii".data; types = &xdg_types[0]; }
    xdg_surface_requests[4] = { name = "ack_configure".data;       signature = "u".data;    types = &xdg_types[0]; }
    xdg_surface_events[0]   = { name = "configure".data;           signature = "u".data;    types = &xdg_types[0]; }
    xdg_surface_interface = {
        name = "xdg_surface".data; version = 6;
        method_count = 5; methods = &xdg_surface_requests[0];
        event_count = 1;  events = &xdg_surface_events[0];
    }

    // xdg_toplevel
    xdg_toplevel_requests[0]  = { name = "destroy".data;          signature = "".data;     types = &xdg_types[0]; }
    xdg_toplevel_requests[1]  = { name = "set_parent".data;       signature = "?o".data;   types = &xdg_types[11]; }
    xdg_toplevel_requests[2]  = { name = "set_title".data;        signature = "s".data;    types = &xdg_types[0]; }
    xdg_toplevel_requests[3]  = { name = "set_app_id".data;       signature = "s".data;    types = &xdg_types[0]; }
    xdg_toplevel_requests[4]  = { name = "show_window_menu".data; signature = "ouii".data; types = &xdg_types[12]; }
    xdg_toplevel_requests[5]  = { name = "move".data;             signature = "ou".data;   types = &xdg_types[16]; }
    xdg_toplevel_requests[6]  = { name = "resize".data;           signature = "ouu".data;  types = &xdg_types[18]; }
    xdg_toplevel_requests[7]  = { name = "set_max_size".data;     signature = "ii".data;   types = &xdg_types[0]; }
    xdg_toplevel_requests[8]  = { name = "set_min_size".data;     signature = "ii".data;   types = &xdg_types[0]; }
    xdg_toplevel_requests[9]  = { name = "set_maximized".data;    signature = "".data;     types = &xdg_types[0]; }
    xdg_toplevel_requests[10] = { name = "unset_maximized".data;  signature = "".data;     types = &xdg_types[0]; }
    xdg_toplevel_requests[11] = { name = "set_fullscreen".data;   signature = "?o".data;   types = &xdg_types[21]; }
    xdg_toplevel_requests[12] = { name = "unset_fullscreen".data; signature = "".data;     types = &xdg_types[0]; }
    xdg_toplevel_requests[13] = { name = "set_minimized".data;    signature = "".data;     types = &xdg_types[0]; }
    xdg_toplevel_events[0]    = { name = "configure".data;        signature = "iia".data;  types = &xdg_types[0]; }
    xdg_toplevel_events[1]    = { name = "close".data;            signature = "".data;     types = &xdg_types[0]; }
    xdg_toplevel_events[2]    = { name = "configure_bounds".data; signature = "4ii".data;  types = &xdg_types[0]; }
    xdg_toplevel_events[3]    = { name = "wm_capabilities".data;  signature = "5a".data;   types = &xdg_types[0]; }
    xdg_toplevel_interface = {
        name = "xdg_toplevel".data; version = 6;
        method_count = 14; methods = &xdg_toplevel_requests[0];
        event_count = 4;   events = &xdg_toplevel_events[0];
    }

    // xdg_popup
    xdg_popup_requests[0] = { name = "destroy".data;    signature = "".data;    types = &xdg_types[0]; }
    xdg_popup_requests[1] = { name = "grab".data;       signature = "ou".data;  types = &xdg_types[22]; }
    xdg_popup_requests[2] = { name = "reposition".data; signature = "3ou".data; types = &xdg_types[24]; }
    xdg_popup_events[0]   = { name = "configure".data;    signature = "iiii".data; types = &xdg_types[0]; }
    xdg_popup_events[1]   = { name = "popup_done".data;   signature = "".data;     types = &xdg_types[0]; }
    xdg_popup_events[2]   = { name = "repositioned".data; signature = "3u".data;   types = &xdg_types[0]; }
    xdg_popup_interface = {
        name = "xdg_popup".data; version = 6;
        method_count = 3; methods = &xdg_popup_requests[0];
        event_count = 3;  events = &xdg_popup_events[0];
    }

    // xdg-decoration-unstable-v1
    xdg_decoration_types[2] = &zxdg_toplevel_decoration_v1_interface;
    xdg_decoration_types[3] = &xdg_toplevel_interface;

    zxdg_decoration_manager_v1_requests[0] = { name = "destroy".data;                 signature = "".data;   types = &xdg_decoration_types[0]; }
    zxdg_decoration_manager_v1_requests[1] = { name = "get_toplevel_decoration".data; signature = "no".data; types = &xdg_decoration_types[2]; }
    zxdg_decoration_manager_v1_interface = {
        name = "zxdg_decoration_manager_v1".data; version = 1;
        method_count = 2; methods = &zxdg_decoration_manager_v1_requests[0];
        event_count = 0;  events = null;
    }

    zxdg_toplevel_decoration_v1_requests[0] = { name = "destroy".data;    signature = "".data;  types = &xdg_decoration_types[0]; }
    zxdg_toplevel_decoration_v1_requests[1] = { name = "set_mode".data;   signature = "u".data; types = &xdg_decoration_types[0]; }
    zxdg_toplevel_decoration_v1_requests[2] = { name = "unset_mode".data; signature = "".data;  types = &xdg_decoration_types[0]; }
    zxdg_toplevel_decoration_v1_events[0]   = { name = "configure".data;  signature = "u".data; types = &xdg_decoration_types[0]; }
    zxdg_toplevel_decoration_v1_interface = {
        name = "zxdg_toplevel_decoration_v1".data; version = 1;
        method_count = 3; methods = &zxdg_toplevel_decoration_v1_requests[0];
        event_count = 1;  events = &zxdg_toplevel_decoration_v1_events[0];
    }

    // xdg-toplevel-icon-v1
    xdg_toplevel_icon_types[2] = &xdg_toplevel_icon_v1_interface;
    xdg_toplevel_icon_types[3] = &xdg_toplevel_interface;
    xdg_toplevel_icon_types[4] = &xdg_toplevel_icon_v1_interface;
    xdg_toplevel_icon_types[5] = &wl_buffer_interface;

    xdg_toplevel_icon_manager_v1_requests[0] = { name = "destroy".data;     signature = "".data;    types = &xdg_toplevel_icon_types[0]; }
    xdg_toplevel_icon_manager_v1_requests[1] = { name = "create_icon".data; signature = "n".data;   types = &xdg_toplevel_icon_types[2]; }
    xdg_toplevel_icon_manager_v1_requests[2] = { name = "set_icon".data;    signature = "o?o".data; types = &xdg_toplevel_icon_types[3]; }
    xdg_toplevel_icon_manager_v1_events[0]   = { name = "icon_size".data;   signature = "i".data;   types = &xdg_toplevel_icon_types[0]; }
    xdg_toplevel_icon_manager_v1_events[1]   = { name = "done".data;        signature = "".data;    types = &xdg_toplevel_icon_types[0]; }
    xdg_toplevel_icon_manager_v1_interface = {
        name = "xdg_toplevel_icon_manager_v1".data; version = 1;
        method_count = 3; methods = &xdg_toplevel_icon_manager_v1_requests[0];
        event_count = 2;  events = &xdg_toplevel_icon_manager_v1_events[0];
    }

    xdg_toplevel_icon_v1_requests[0] = { name = "destroy".data;    signature = "".data;   types = &xdg_toplevel_icon_types[0]; }
    xdg_toplevel_icon_v1_requests[1] = { name = "set_name".data;   signature = "s".data;  types = &xdg_toplevel_icon_types[0]; }
    xdg_toplevel_icon_v1_requests[2] = { name = "add_buffer".data; signature = "oi".data; types = &xdg_toplevel_icon_types[5]; }
    xdg_toplevel_icon_v1_interface = {
        name = "xdg_toplevel_icon_v1".data; version = 1;
        method_count = 3; methods = &xdg_toplevel_icon_v1_requests[0];
        event_count = 0;  events = null;
    }
}

// Protocol request wrappers
wl_callback* wl_display_sync(wl_display* display) {
    init_wayland_interfaces();
    proxy := cast(wl_proxy*, display);
    return cast(wl_callback*, wl_proxy_marshal_flags(proxy, 0, &wl_callback_interface, wl_proxy_get_version(proxy), 0, null));
}

wl_registry* wl_display_get_registry(wl_display* display) {
    init_wayland_interfaces();
    proxy := cast(wl_proxy*, display);
    return cast(wl_registry*, wl_proxy_marshal_flags(proxy, 1, &wl_registry_interface, wl_proxy_get_version(proxy), 0, null));
}

s32 wl_registry_add_listener(wl_registry* registry, wl_registry_listener* listener, void* data) {
    return wl_proxy_add_listener(cast(wl_proxy*, registry), listener, data);
}

void* wl_registry_bind(wl_registry* registry, u32 name, wl_interface* iface, u32 version) {
    init_wayland_interfaces();
    return wl_proxy_marshal_flags(cast(wl_proxy*, registry), 0, iface, version, 0, name, iface.name, version, null);
}

wl_registry_destroy(wl_registry* registry) {
    wl_proxy_destroy(cast(wl_proxy*, registry));
}

s32 wl_callback_add_listener(wl_callback* callback, wl_callback_listener* listener, void* data) {
    return wl_proxy_add_listener(cast(wl_proxy*, callback), listener, data);
}

wl_callback_destroy(wl_callback* callback) {
    wl_proxy_destroy(cast(wl_proxy*, callback));
}

wl_surface* wl_compositor_create_surface(wl_compositor* compositor) {
    init_wayland_interfaces();
    proxy := cast(wl_proxy*, compositor);
    return cast(wl_surface*, wl_proxy_marshal_flags(proxy, 0, &wl_surface_interface, wl_proxy_get_version(proxy), 0, null));
}

wl_region* wl_compositor_create_region(wl_compositor* compositor) {
    init_wayland_interfaces();
    proxy := cast(wl_proxy*, compositor);
    return cast(wl_region*, wl_proxy_marshal_flags(proxy, 1, &wl_region_interface, wl_proxy_get_version(proxy), 0, null));
}

wl_compositor_destroy(wl_compositor* compositor) {
    wl_proxy_destroy(cast(wl_proxy*, compositor));
}

wl_shm_pool* wl_shm_create_pool(wl_shm* shm, s32 fd, s32 size) {
    init_wayland_interfaces();
    proxy := cast(wl_proxy*, shm);
    return cast(wl_shm_pool*, wl_proxy_marshal_flags(proxy, 0, &wl_shm_pool_interface, wl_proxy_get_version(proxy), 0, null, fd, size));
}

wl_shm_destroy(wl_shm* shm) {
    wl_proxy_destroy(cast(wl_proxy*, shm));
}

wl_buffer* wl_shm_pool_create_buffer(wl_shm_pool* pool, s32 offset, s32 width, s32 height, s32 stride, u32 format) {
    init_wayland_interfaces();
    proxy := cast(wl_proxy*, pool);
    return cast(wl_buffer*, wl_proxy_marshal_flags(proxy, 0, &wl_buffer_interface, wl_proxy_get_version(proxy), 0, null, offset, width, height, stride, format));
}

wl_shm_pool_destroy(wl_shm_pool* pool) {
    proxy := cast(wl_proxy*, pool);
    wl_proxy_marshal_flags(proxy, 1, null, wl_proxy_get_version(proxy), WL_MARSHAL_FLAG_DESTROY);
}

wl_buffer_destroy(wl_buffer* buffer) {
    proxy := cast(wl_proxy*, buffer);
    wl_proxy_marshal_flags(proxy, 0, null, wl_proxy_get_version(proxy), WL_MARSHAL_FLAG_DESTROY);
}

s32 wl_surface_add_listener(wl_surface* surface, wl_surface_listener* listener, void* data) {
    return wl_proxy_add_listener(cast(wl_proxy*, surface), listener, data);
}

wl_surface_destroy(wl_surface* surface) {
    proxy := cast(wl_proxy*, surface);
    wl_proxy_marshal_flags(proxy, 0, null, wl_proxy_get_version(proxy), WL_MARSHAL_FLAG_DESTROY);
}

wl_surface_attach(wl_surface* surface, wl_buffer* buffer, s32 x, s32 y) {
    proxy := cast(wl_proxy*, surface);
    wl_proxy_marshal_flags(proxy, 1, null, wl_proxy_get_version(proxy), 0, buffer, x, y);
}

wl_surface_damage(wl_surface* surface, s32 x, s32 y, s32 width, s32 height) {
    proxy := cast(wl_proxy*, surface);
    wl_proxy_marshal_flags(proxy, 2, null, wl_proxy_get_version(proxy), 0, x, y, width, height);
}

wl_callback* wl_surface_frame(wl_surface* surface) {
    init_wayland_interfaces();
    proxy := cast(wl_proxy*, surface);
    return cast(wl_callback*, wl_proxy_marshal_flags(proxy, 3, &wl_callback_interface, wl_proxy_get_version(proxy), 0, null));
}

wl_surface_set_opaque_region(wl_surface* surface, wl_region* region) {
    proxy := cast(wl_proxy*, surface);
    wl_proxy_marshal_flags(proxy, 4, null, wl_proxy_get_version(proxy), 0, region);
}

wl_surface_set_input_region(wl_surface* surface, wl_region* region) {
    proxy := cast(wl_proxy*, surface);
    wl_proxy_marshal_flags(proxy, 5, null, wl_proxy_get_version(proxy), 0, region);
}

wl_surface_commit(wl_surface* surface) {
    proxy := cast(wl_proxy*, surface);
    wl_proxy_marshal_flags(proxy, 6, null, wl_proxy_get_version(proxy), 0);
}

wl_surface_set_buffer_transform(wl_surface* surface, s32 transform) {
    proxy := cast(wl_proxy*, surface);
    wl_proxy_marshal_flags(proxy, 7, null, wl_proxy_get_version(proxy), 0, transform);
}

wl_surface_set_buffer_scale(wl_surface* surface, s32 scale) {
    proxy := cast(wl_proxy*, surface);
    wl_proxy_marshal_flags(proxy, 8, null, wl_proxy_get_version(proxy), 0, scale);
}

wl_surface_damage_buffer(wl_surface* surface, s32 x, s32 y, s32 width, s32 height) {
    proxy := cast(wl_proxy*, surface);
    wl_proxy_marshal_flags(proxy, 9, null, wl_proxy_get_version(proxy), 0, x, y, width, height);
}

wl_region_destroy(wl_region* region) {
    proxy := cast(wl_proxy*, region);
    wl_proxy_marshal_flags(proxy, 0, null, wl_proxy_get_version(proxy), WL_MARSHAL_FLAG_DESTROY);
}

wl_region_add(wl_region* region, s32 x, s32 y, s32 width, s32 height) {
    proxy := cast(wl_proxy*, region);
    wl_proxy_marshal_flags(proxy, 1, null, wl_proxy_get_version(proxy), 0, x, y, width, height);
}

wl_region_subtract(wl_region* region, s32 x, s32 y, s32 width, s32 height) {
    proxy := cast(wl_proxy*, region);
    wl_proxy_marshal_flags(proxy, 2, null, wl_proxy_get_version(proxy), 0, x, y, width, height);
}

s32 wl_seat_add_listener(wl_seat* seat, wl_seat_listener* listener, void* data) {
    return wl_proxy_add_listener(cast(wl_proxy*, seat), listener, data);
}

wl_pointer* wl_seat_get_pointer(wl_seat* seat) {
    init_wayland_interfaces();
    proxy := cast(wl_proxy*, seat);
    return cast(wl_pointer*, wl_proxy_marshal_flags(proxy, 0, &wl_pointer_interface, wl_proxy_get_version(proxy), 0, null));
}

wl_keyboard* wl_seat_get_keyboard(wl_seat* seat) {
    init_wayland_interfaces();
    proxy := cast(wl_proxy*, seat);
    return cast(wl_keyboard*, wl_proxy_marshal_flags(proxy, 1, &wl_keyboard_interface, wl_proxy_get_version(proxy), 0, null));
}

wl_touch* wl_seat_get_touch(wl_seat* seat) {
    init_wayland_interfaces();
    proxy := cast(wl_proxy*, seat);
    return cast(wl_touch*, wl_proxy_marshal_flags(proxy, 2, &wl_touch_interface, wl_proxy_get_version(proxy), 0, null));
}

wl_seat_release(wl_seat* seat) {
    proxy := cast(wl_proxy*, seat);
    wl_proxy_marshal_flags(proxy, 3, null, wl_proxy_get_version(proxy), WL_MARSHAL_FLAG_DESTROY);
}

wl_seat_destroy(wl_seat* seat) {
    wl_proxy_destroy(cast(wl_proxy*, seat));
}

s32 wl_pointer_add_listener(wl_pointer* pointer, wl_pointer_listener* listener, void* data) {
    return wl_proxy_add_listener(cast(wl_proxy*, pointer), listener, data);
}

wl_pointer_set_cursor(wl_pointer* pointer, u32 serial, wl_surface* surface, s32 hotspot_x, s32 hotspot_y) {
    proxy := cast(wl_proxy*, pointer);
    wl_proxy_marshal_flags(proxy, 0, null, wl_proxy_get_version(proxy), 0, serial, surface, hotspot_x, hotspot_y);
}

wl_pointer_release(wl_pointer* pointer) {
    proxy := cast(wl_proxy*, pointer);
    wl_proxy_marshal_flags(proxy, 1, null, wl_proxy_get_version(proxy), WL_MARSHAL_FLAG_DESTROY);
}

wl_pointer_destroy(wl_pointer* pointer) {
    wl_proxy_destroy(cast(wl_proxy*, pointer));
}

s32 wl_keyboard_add_listener(wl_keyboard* keyboard, wl_keyboard_listener* listener, void* data) {
    return wl_proxy_add_listener(cast(wl_proxy*, keyboard), listener, data);
}

wl_keyboard_release(wl_keyboard* keyboard) {
    proxy := cast(wl_proxy*, keyboard);
    wl_proxy_marshal_flags(proxy, 0, null, wl_proxy_get_version(proxy), WL_MARSHAL_FLAG_DESTROY);
}

wl_keyboard_destroy(wl_keyboard* keyboard) {
    wl_proxy_destroy(cast(wl_proxy*, keyboard));
}

s32 wl_output_add_listener(wl_output* output, wl_output_listener* listener, void* data) {
    return wl_proxy_add_listener(cast(wl_proxy*, output), listener, data);
}

wl_output_release(wl_output* output) {
    proxy := cast(wl_proxy*, output);
    wl_proxy_marshal_flags(proxy, 0, null, wl_proxy_get_version(proxy), WL_MARSHAL_FLAG_DESTROY);
}

wl_output_destroy(wl_output* output) {
    wl_proxy_destroy(cast(wl_proxy*, output));
}

wl_data_source* wl_data_device_manager_create_data_source(wl_data_device_manager* manager) {
    init_wayland_interfaces();
    proxy := cast(wl_proxy*, manager);
    return cast(wl_data_source*, wl_proxy_marshal_flags(proxy, 0, &wl_data_source_interface, wl_proxy_get_version(proxy), 0, null));
}

wl_data_device* wl_data_device_manager_get_data_device(wl_data_device_manager* manager, wl_seat* seat) {
    init_wayland_interfaces();
    proxy := cast(wl_proxy*, manager);
    return cast(wl_data_device*, wl_proxy_marshal_flags(proxy, 1, &wl_data_device_interface, wl_proxy_get_version(proxy), 0, null, seat));
}

wl_data_device_manager_destroy(wl_data_device_manager* manager) {
    wl_proxy_destroy(cast(wl_proxy*, manager));
}

s32 wl_data_device_add_listener(wl_data_device* data_device, wl_data_device_listener* listener, void* data) {
    return wl_proxy_add_listener(cast(wl_proxy*, data_device), listener, data);
}

wl_data_device_set_selection(wl_data_device* data_device, wl_data_source* source, u32 serial) {
    proxy := cast(wl_proxy*, data_device);
    wl_proxy_marshal_flags(proxy, 1, null, wl_proxy_get_version(proxy), 0, source, serial);
}

wl_data_device_release(wl_data_device* data_device) {
    proxy := cast(wl_proxy*, data_device);
    wl_proxy_marshal_flags(proxy, 2, null, wl_proxy_get_version(proxy), WL_MARSHAL_FLAG_DESTROY);
}

wl_data_device_destroy(wl_data_device* data_device) {
    wl_proxy_destroy(cast(wl_proxy*, data_device));
}

s32 wl_data_source_add_listener(wl_data_source* data_source, wl_data_source_listener* listener, void* data) {
    return wl_proxy_add_listener(cast(wl_proxy*, data_source), listener, data);
}

wl_data_source_offer(wl_data_source* data_source, u8* mime_type) {
    proxy := cast(wl_proxy*, data_source);
    wl_proxy_marshal_flags(proxy, 0, null, wl_proxy_get_version(proxy), 0, mime_type);
}

wl_data_source_destroy(wl_data_source* data_source) {
    proxy := cast(wl_proxy*, data_source);
    wl_proxy_marshal_flags(proxy, 1, null, wl_proxy_get_version(proxy), WL_MARSHAL_FLAG_DESTROY);
}

s32 wl_data_offer_add_listener(wl_data_offer* data_offer, wl_data_offer_listener* listener, void* data) {
    return wl_proxy_add_listener(cast(wl_proxy*, data_offer), listener, data);
}

wl_data_offer_accept(wl_data_offer* data_offer, u32 serial, u8* mime_type) {
    proxy := cast(wl_proxy*, data_offer);
    wl_proxy_marshal_flags(proxy, 0, null, wl_proxy_get_version(proxy), 0, serial, mime_type);
}

wl_data_offer_receive(wl_data_offer* data_offer, u8* mime_type, s32 fd) {
    proxy := cast(wl_proxy*, data_offer);
    wl_proxy_marshal_flags(proxy, 1, null, wl_proxy_get_version(proxy), 0, mime_type, fd);
}

wl_data_offer_destroy(wl_data_offer* data_offer) {
    proxy := cast(wl_proxy*, data_offer);
    wl_proxy_marshal_flags(proxy, 2, null, wl_proxy_get_version(proxy), WL_MARSHAL_FLAG_DESTROY);
}

// xdg-shell wrappers
s32 xdg_wm_base_add_listener(xdg_wm_base* wm_base, xdg_wm_base_listener* listener, void* data) {
    return wl_proxy_add_listener(cast(wl_proxy*, wm_base), listener, data);
}

xdg_wm_base_destroy(xdg_wm_base* wm_base) {
    proxy := cast(wl_proxy*, wm_base);
    wl_proxy_marshal_flags(proxy, 0, null, wl_proxy_get_version(proxy), WL_MARSHAL_FLAG_DESTROY);
}

xdg_positioner* xdg_wm_base_create_positioner(xdg_wm_base* wm_base) {
    init_wayland_interfaces();
    proxy := cast(wl_proxy*, wm_base);
    return cast(xdg_positioner*, wl_proxy_marshal_flags(proxy, 1, &xdg_positioner_interface, wl_proxy_get_version(proxy), 0, null));
}

xdg_surface* xdg_wm_base_get_xdg_surface(xdg_wm_base* wm_base, wl_surface* surface) {
    init_wayland_interfaces();
    proxy := cast(wl_proxy*, wm_base);
    return cast(xdg_surface*, wl_proxy_marshal_flags(proxy, 2, &xdg_surface_interface, wl_proxy_get_version(proxy), 0, null, surface));
}

xdg_wm_base_pong(xdg_wm_base* wm_base, u32 serial) {
    proxy := cast(wl_proxy*, wm_base);
    wl_proxy_marshal_flags(proxy, 3, null, wl_proxy_get_version(proxy), 0, serial);
}

s32 xdg_surface_add_listener(xdg_surface* surface, xdg_surface_listener* listener, void* data) {
    return wl_proxy_add_listener(cast(wl_proxy*, surface), listener, data);
}

xdg_surface_destroy(xdg_surface* surface) {
    proxy := cast(wl_proxy*, surface);
    wl_proxy_marshal_flags(proxy, 0, null, wl_proxy_get_version(proxy), WL_MARSHAL_FLAG_DESTROY);
}

xdg_toplevel* xdg_surface_get_toplevel(xdg_surface* surface) {
    init_wayland_interfaces();
    proxy := cast(wl_proxy*, surface);
    return cast(xdg_toplevel*, wl_proxy_marshal_flags(proxy, 1, &xdg_toplevel_interface, wl_proxy_get_version(proxy), 0, null));
}

xdg_popup* xdg_surface_get_popup(xdg_surface* surface, xdg_surface* parent, xdg_positioner* positioner) {
    init_wayland_interfaces();
    proxy := cast(wl_proxy*, surface);
    return cast(xdg_popup*, wl_proxy_marshal_flags(proxy, 2, &xdg_popup_interface, wl_proxy_get_version(proxy), 0, null, parent, positioner));
}

xdg_surface_set_window_geometry(xdg_surface* surface, s32 x, s32 y, s32 width, s32 height) {
    proxy := cast(wl_proxy*, surface);
    wl_proxy_marshal_flags(proxy, 3, null, wl_proxy_get_version(proxy), 0, x, y, width, height);
}

xdg_surface_ack_configure(xdg_surface* surface, u32 serial) {
    proxy := cast(wl_proxy*, surface);
    wl_proxy_marshal_flags(proxy, 4, null, wl_proxy_get_version(proxy), 0, serial);
}

s32 xdg_toplevel_add_listener(xdg_toplevel* toplevel, xdg_toplevel_listener* listener, void* data) {
    return wl_proxy_add_listener(cast(wl_proxy*, toplevel), listener, data);
}

xdg_toplevel_destroy(xdg_toplevel* toplevel) {
    proxy := cast(wl_proxy*, toplevel);
    wl_proxy_marshal_flags(proxy, 0, null, wl_proxy_get_version(proxy), WL_MARSHAL_FLAG_DESTROY);
}

xdg_toplevel_set_parent(xdg_toplevel* toplevel, xdg_toplevel* parent) {
    proxy := cast(wl_proxy*, toplevel);
    wl_proxy_marshal_flags(proxy, 1, null, wl_proxy_get_version(proxy), 0, parent);
}

xdg_toplevel_set_title(xdg_toplevel* toplevel, u8* title) {
    proxy := cast(wl_proxy*, toplevel);
    wl_proxy_marshal_flags(proxy, 2, null, wl_proxy_get_version(proxy), 0, title);
}

xdg_toplevel_set_app_id(xdg_toplevel* toplevel, u8* app_id) {
    proxy := cast(wl_proxy*, toplevel);
    wl_proxy_marshal_flags(proxy, 3, null, wl_proxy_get_version(proxy), 0, app_id);
}

xdg_toplevel_set_max_size(xdg_toplevel* toplevel, s32 width, s32 height) {
    proxy := cast(wl_proxy*, toplevel);
    wl_proxy_marshal_flags(proxy, 7, null, wl_proxy_get_version(proxy), 0, width, height);
}

xdg_toplevel_set_min_size(xdg_toplevel* toplevel, s32 width, s32 height) {
    proxy := cast(wl_proxy*, toplevel);
    wl_proxy_marshal_flags(proxy, 8, null, wl_proxy_get_version(proxy), 0, width, height);
}

xdg_toplevel_set_maximized(xdg_toplevel* toplevel) {
    proxy := cast(wl_proxy*, toplevel);
    wl_proxy_marshal_flags(proxy, 9, null, wl_proxy_get_version(proxy), 0);
}

xdg_toplevel_unset_maximized(xdg_toplevel* toplevel) {
    proxy := cast(wl_proxy*, toplevel);
    wl_proxy_marshal_flags(proxy, 10, null, wl_proxy_get_version(proxy), 0);
}

xdg_toplevel_set_fullscreen(xdg_toplevel* toplevel, wl_output* output) {
    proxy := cast(wl_proxy*, toplevel);
    wl_proxy_marshal_flags(proxy, 11, null, wl_proxy_get_version(proxy), 0, output);
}

xdg_toplevel_unset_fullscreen(xdg_toplevel* toplevel) {
    proxy := cast(wl_proxy*, toplevel);
    wl_proxy_marshal_flags(proxy, 12, null, wl_proxy_get_version(proxy), 0);
}

xdg_toplevel_set_minimized(xdg_toplevel* toplevel) {
    proxy := cast(wl_proxy*, toplevel);
    wl_proxy_marshal_flags(proxy, 13, null, wl_proxy_get_version(proxy), 0);
}

// xdg-decoration-unstable-v1 wrappers
zxdg_decoration_manager_v1_destroy(zxdg_decoration_manager_v1* manager) {
    proxy := cast(wl_proxy*, manager);
    wl_proxy_marshal_flags(proxy, 0, null, wl_proxy_get_version(proxy), WL_MARSHAL_FLAG_DESTROY);
}

zxdg_toplevel_decoration_v1* zxdg_decoration_manager_v1_get_toplevel_decoration(zxdg_decoration_manager_v1* manager, xdg_toplevel* toplevel) {
    init_wayland_interfaces();
    proxy := cast(wl_proxy*, manager);
    return cast(zxdg_toplevel_decoration_v1*, wl_proxy_marshal_flags(proxy, 1, &zxdg_toplevel_decoration_v1_interface, wl_proxy_get_version(proxy), 0, null, toplevel));
}

s32 zxdg_toplevel_decoration_v1_add_listener(zxdg_toplevel_decoration_v1* decoration, zxdg_toplevel_decoration_v1_listener* listener, void* data) {
    return wl_proxy_add_listener(cast(wl_proxy*, decoration), listener, data);
}

zxdg_toplevel_decoration_v1_destroy(zxdg_toplevel_decoration_v1* decoration) {
    proxy := cast(wl_proxy*, decoration);
    wl_proxy_marshal_flags(proxy, 0, null, wl_proxy_get_version(proxy), WL_MARSHAL_FLAG_DESTROY);
}

zxdg_toplevel_decoration_v1_set_mode(zxdg_toplevel_decoration_v1* decoration, zxdg_toplevel_decoration_v1_mode mode) {
    proxy := cast(wl_proxy*, decoration);
    wl_proxy_marshal_flags(proxy, 1, null, wl_proxy_get_version(proxy), 0, cast(u32, mode));
}

zxdg_toplevel_decoration_v1_unset_mode(zxdg_toplevel_decoration_v1* decoration) {
    proxy := cast(wl_proxy*, decoration);
    wl_proxy_marshal_flags(proxy, 2, null, wl_proxy_get_version(proxy), 0);
}

// xdg-toplevel-icon-v1 wrappers
s32 xdg_toplevel_icon_manager_v1_add_listener(xdg_toplevel_icon_manager_v1* manager, xdg_toplevel_icon_manager_v1_listener* listener, void* data) {
    return wl_proxy_add_listener(cast(wl_proxy*, manager), listener, data);
}

xdg_toplevel_icon_manager_v1_destroy(xdg_toplevel_icon_manager_v1* manager) {
    proxy := cast(wl_proxy*, manager);
    wl_proxy_marshal_flags(proxy, 0, null, wl_proxy_get_version(proxy), WL_MARSHAL_FLAG_DESTROY);
}

xdg_toplevel_icon_v1* xdg_toplevel_icon_manager_v1_create_icon(xdg_toplevel_icon_manager_v1* manager) {
    init_wayland_interfaces();
    proxy := cast(wl_proxy*, manager);
    return cast(xdg_toplevel_icon_v1*, wl_proxy_marshal_flags(proxy, 1, &xdg_toplevel_icon_v1_interface, wl_proxy_get_version(proxy), 0, null));
}

xdg_toplevel_icon_manager_v1_set_icon(xdg_toplevel_icon_manager_v1* manager, xdg_toplevel* toplevel, xdg_toplevel_icon_v1* icon) {
    proxy := cast(wl_proxy*, manager);
    wl_proxy_marshal_flags(proxy, 2, null, wl_proxy_get_version(proxy), 0, toplevel, icon);
}

xdg_toplevel_icon_v1_destroy(xdg_toplevel_icon_v1* icon) {
    proxy := cast(wl_proxy*, icon);
    wl_proxy_marshal_flags(proxy, 0, null, wl_proxy_get_version(proxy), WL_MARSHAL_FLAG_DESTROY);
}

xdg_toplevel_icon_v1_set_name(xdg_toplevel_icon_v1* icon, u8* icon_name) {
    proxy := cast(wl_proxy*, icon);
    wl_proxy_marshal_flags(proxy, 1, null, wl_proxy_get_version(proxy), 0, icon_name);
}

xdg_toplevel_icon_v1_add_buffer(xdg_toplevel_icon_v1* icon, wl_buffer* buffer, s32 scale) {
    proxy := cast(wl_proxy*, icon);
    wl_proxy_marshal_flags(proxy, 2, null, wl_proxy_get_version(proxy), 0, buffer, scale);
}

#private

wayland_interfaces_initialized := false;

wayland_types: CArray<wl_interface*>[74];
wl_display_requests: CArray<wl_message>[2];
wl_display_events: CArray<wl_message>[2];
wl_registry_requests: CArray<wl_message>[1];
wl_registry_events: CArray<wl_message>[2];
wl_callback_events: CArray<wl_message>[1];
wl_compositor_requests: CArray<wl_message>[2];
wl_shm_pool_requests: CArray<wl_message>[3];
wl_shm_requests: CArray<wl_message>[2];
wl_shm_events: CArray<wl_message>[1];
wl_buffer_requests: CArray<wl_message>[1];
wl_buffer_events: CArray<wl_message>[1];
wl_data_offer_requests: CArray<wl_message>[5];
wl_data_offer_events: CArray<wl_message>[3];
wl_data_source_requests: CArray<wl_message>[3];
wl_data_source_events: CArray<wl_message>[6];
wl_data_device_requests: CArray<wl_message>[3];
wl_data_device_events: CArray<wl_message>[6];
wl_data_device_manager_requests: CArray<wl_message>[2];
wl_surface_requests: CArray<wl_message>[11];
wl_surface_events: CArray<wl_message>[4];
wl_seat_requests: CArray<wl_message>[4];
wl_seat_events: CArray<wl_message>[2];
wl_pointer_requests: CArray<wl_message>[2];
wl_pointer_events: CArray<wl_message>[11];
wl_keyboard_requests: CArray<wl_message>[1];
wl_keyboard_events: CArray<wl_message>[6];
wl_touch_requests: CArray<wl_message>[1];
wl_touch_events: CArray<wl_message>[7];
wl_output_requests: CArray<wl_message>[1];
wl_output_events: CArray<wl_message>[6];
wl_region_requests: CArray<wl_message>[3];
wl_subcompositor_requests: CArray<wl_message>[2];
wl_subsurface_requests: CArray<wl_message>[6];

xdg_types: CArray<wl_interface*>[26];
xdg_wm_base_requests: CArray<wl_message>[4];
xdg_wm_base_events: CArray<wl_message>[1];
xdg_positioner_requests: CArray<wl_message>[10];
xdg_surface_requests: CArray<wl_message>[5];
xdg_surface_events: CArray<wl_message>[1];
xdg_toplevel_requests: CArray<wl_message>[14];
xdg_toplevel_events: CArray<wl_message>[4];
xdg_popup_requests: CArray<wl_message>[3];
xdg_popup_events: CArray<wl_message>[3];

xdg_decoration_types: CArray<wl_interface*>[4];
zxdg_decoration_manager_v1_requests: CArray<wl_message>[2];
zxdg_toplevel_decoration_v1_requests: CArray<wl_message>[3];
zxdg_toplevel_decoration_v1_events: CArray<wl_message>[1];

xdg_toplevel_icon_types: CArray<wl_interface*>[7];
xdg_toplevel_icon_manager_v1_requests: CArray<wl_message>[3];
xdg_toplevel_icon_manager_v1_events: CArray<wl_message>[2];
xdg_toplevel_icon_v1_requests: CArray<wl_message>[3];
