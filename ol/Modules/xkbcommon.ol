#assert os == OS.Linux;

// Opaque structs
struct xkb_context {}
struct xkb_keymap {}
struct xkb_state {}

// Keysym constants
XK_BackSpace := 0xFF08; #const
XK_Tab       := 0xFF09; #const
XK_Return    := 0xFF0D; #const
XK_Escape    := 0xFF1B; #const
XK_Left      := 0xFF51; #const
XK_Up        := 0xFF52; #const
XK_Right     := 0xFF53; #const
XK_Down      := 0xFF54; #const
XK_F1        := 0xFFBE; #const
XK_F2        := 0xFFBF; #const
XK_F3        := 0xFFC0; #const
XK_F4        := 0xFFC1; #const
XK_F5        := 0xFFC2; #const
XK_F6        := 0xFFC3; #const
XK_F7        := 0xFFC4; #const
XK_F8        := 0xFFC5; #const
XK_F9        := 0xFFC6; #const
XK_F10       := 0xFFC7; #const
XK_F11       := 0xFFC8; #const
XK_F12       := 0xFFC9; #const
XK_Shift_L   := 0xFFE1; #const
XK_Shift_R   := 0xFFE2; #const
XK_Control_L := 0xFFE3; #const
XK_Control_R := 0xFFE4; #const
XK_Caps_Lock := 0xFFE5; #const
XK_Alt_L     := 0xFFE9; #const
XK_Alt_R     := 0xFFEA; #const
XK_Delete    := 0xFFFF; #const

// Predefined modifier and LED names
XKB_MOD_NAME_SHIFT  := "Shift"; #const
XKB_MOD_NAME_CAPS   := "Lock"; #const
XKB_MOD_NAME_CTRL   := "Control"; #const
XKB_MOD_NAME_MOD1   := "Mod1"; #const
XKB_MOD_NAME_MOD2   := "Mod2"; #const
XKB_MOD_NAME_MOD3   := "Mod3"; #const
XKB_MOD_NAME_MOD4   := "Mod4"; #const
XKB_MOD_NAME_MOD5   := "Mod5"; #const
XKB_MOD_NAME_ALT    := "Mod1"; #const
XKB_MOD_NAME_LOGO   := "Mod4"; #const
XKB_MOD_NAME_NUM    := "Mod2"; #const

XKB_VMOD_NAME_ALT    := "Alt"; #const
XKB_VMOD_NAME_HYPER  := "Hyper"; #const
XKB_VMOD_NAME_LEVEL3 := "LevelThree"; #const
XKB_VMOD_NAME_LEVEL5 := "LevelFive"; #const
XKB_VMOD_NAME_META   := "Meta"; #const
XKB_VMOD_NAME_NUM    := "NumLock"; #const
XKB_VMOD_NAME_SCROLL := "ScrollLock"; #const
XKB_VMOD_NAME_SUPER  := "Super"; #const

XKB_LED_NAME_NUM     := "Num Lock"; #const
XKB_LED_NAME_CAPS    := "Caps Lock"; #const
XKB_LED_NAME_SCROLL  := "Scroll Lock"; #const
XKB_LED_NAME_COMPOSE := "Compose"; #const
XKB_LED_NAME_KANA    := "Kana"; #const

XKB_KEYSYM_NO_SYMBOL: u32 = 0x000000; #const
XKB_MOD_INVALID: u32      = 0xFFFFFFFF; #const
XKB_LAYOUT_INVALID: u32   = 0xFFFFFFFF; #const
XKB_LEVEL_INVALID: u32    = 0xFFFFFFFF; #const
XKB_LED_INVALID: u32      = 0xFFFFFFFF; #const

// Enums
[flags]
enum xkb_keysym_flags : u32 {
    XKB_KEYSYM_NO_FLAGS         = 0;
    XKB_KEYSYM_CASE_INSENSITIVE = 0x1;
}

[flags]
enum xkb_context_flags : u32 {
    XKB_CONTEXT_NO_FLAGS             = 0;
    XKB_CONTEXT_NO_DEFAULT_INCLUDES  = 0x1;
    XKB_CONTEXT_NO_ENVIRONMENT_NAMES = 0x2;
    XKB_CONTEXT_NO_SECURE_GETENV     = 0x4;
}

enum xkb_log_level : u32 {
    XKB_LOG_LEVEL_CRITICAL = 10;
    XKB_LOG_LEVEL_ERROR    = 20;
    XKB_LOG_LEVEL_WARNING  = 30;
    XKB_LOG_LEVEL_INFO     = 40;
    XKB_LOG_LEVEL_DEBUG    = 50;
}

[flags]
enum xkb_keymap_compile_flags : u32 {
    XKB_KEYMAP_COMPILE_NO_FLAGS = 0;
}

enum xkb_keymap_format : u32 {
    XKB_KEYMAP_FORMAT_TEXT_V1 = 1;
    XKB_KEYMAP_FORMAT_TEXT_V2 = 2;
}

enum xkb_key_direction : u32 {
    XKB_KEY_UP   = 0;
    XKB_KEY_DOWN = 1;
}

[flags]
enum xkb_state_component : u32 {
    XKB_STATE_MODS_DEPRESSED   = 0x1;
    XKB_STATE_MODS_LATCHED     = 0x2;
    XKB_STATE_MODS_LOCKED      = 0x4;
    XKB_STATE_MODS_EFFECTIVE   = 0x8;
    XKB_STATE_LAYOUT_DEPRESSED = 0x10;
    XKB_STATE_LAYOUT_LATCHED   = 0x20;
    XKB_STATE_LAYOUT_LOCKED    = 0x40;
    XKB_STATE_LAYOUT_EFFECTIVE = 0x80;
    XKB_STATE_LEDS             = 0x100;
}

[flags]
enum xkb_state_match : u32 {
    XKB_STATE_MATCH_ANY           = 0x1;
    XKB_STATE_MATCH_ALL           = 0x2;
    XKB_STATE_MATCH_NON_EXCLUSIVE = 0x10000;
}

enum xkb_consumed_mode : u32 {
    XKB_CONSUMED_MODE_XKB = 0;
    XKB_CONSUMED_MODE_GTK = 1;
}

// Keysym functions
s32 xkb_keysym_get_name(u32 keysym, u8* buffer, u64 size) #extern "xkbcommon"
u32 xkb_keysym_from_name(u8* name, xkb_keysym_flags flags) #extern "xkbcommon"
s32 xkb_keysym_to_utf8(u32 keysym, u8* buffer, u64 size) #extern "xkbcommon"
u32 xkb_keysym_to_utf32(u32 keysym) #extern "xkbcommon"
u32 xkb_utf32_to_keysym(u32 ucs) #extern "xkbcommon"
u32 xkb_keysym_to_upper(u32 keysym) #extern "xkbcommon"
u32 xkb_keysym_to_lower(u32 keysym) #extern "xkbcommon"

// Context functions
xkb_context* xkb_context_new(xkb_context_flags flags) #extern "xkbcommon"
xkb_context* xkb_context_ref(xkb_context* context) #extern "xkbcommon"
xkb_context_unref(xkb_context* context) #extern "xkbcommon"
xkb_context_set_user_data(xkb_context* context, void* user_data) #extern "xkbcommon"
void* xkb_context_get_user_data(xkb_context* context) #extern "xkbcommon"
xkb_context_set_log_level(xkb_context* context, xkb_log_level level) #extern "xkbcommon"
xkb_log_level xkb_context_get_log_level(xkb_context* context) #extern "xkbcommon"
xkb_context_set_log_verbosity(xkb_context* context, s32 verbosity) #extern "xkbcommon"
s32 xkb_context_get_log_verbosity(xkb_context* context) #extern "xkbcommon"

// Keymap functions
xkb_keymap* xkb_keymap_new_from_string(xkb_context* context, u8* str, xkb_keymap_format format, xkb_keymap_compile_flags flags) #extern "xkbcommon"
xkb_keymap* xkb_keymap_new_from_buffer(xkb_context* context, u8* buffer, u64 length, xkb_keymap_format format, xkb_keymap_compile_flags flags) #extern "xkbcommon"
xkb_keymap* xkb_keymap_ref(xkb_keymap* keymap) #extern "xkbcommon"
xkb_keymap_unref(xkb_keymap* keymap) #extern "xkbcommon"
u32 xkb_keymap_min_keycode(xkb_keymap* keymap) #extern "xkbcommon"
u32 xkb_keymap_max_keycode(xkb_keymap* keymap) #extern "xkbcommon"
u8* xkb_keymap_key_get_name(xkb_keymap* keymap, u32 key) #extern "xkbcommon"
u32 xkb_keymap_key_by_name(xkb_keymap* keymap, u8* name) #extern "xkbcommon"
u32 xkb_keymap_num_mods(xkb_keymap* keymap) #extern "xkbcommon"
u8* xkb_keymap_mod_get_name(xkb_keymap* keymap, u32 idx) #extern "xkbcommon"
u32 xkb_keymap_mod_get_index(xkb_keymap* keymap, u8* name) #extern "xkbcommon"
u32 xkb_keymap_num_layouts(xkb_keymap* keymap) #extern "xkbcommon"
u8* xkb_keymap_layout_get_name(xkb_keymap* keymap, u32 idx) #extern "xkbcommon"
u32 xkb_keymap_layout_get_index(xkb_keymap* keymap, u8* name) #extern "xkbcommon"
u32 xkb_keymap_num_leds(xkb_keymap* keymap) #extern "xkbcommon"
u8* xkb_keymap_led_get_name(xkb_keymap* keymap, u32 idx) #extern "xkbcommon"
u32 xkb_keymap_led_get_index(xkb_keymap* keymap, u8* name) #extern "xkbcommon"
u32 xkb_keymap_num_layouts_for_key(xkb_keymap* keymap, u32 key) #extern "xkbcommon"
u32 xkb_keymap_num_levels_for_key(xkb_keymap* keymap, u32 key, u32 layout) #extern "xkbcommon"
s32 xkb_keymap_key_get_syms_by_level(xkb_keymap* keymap, u32 key, u32 layout, u32 level, u32** syms_out) #extern "xkbcommon"
s32 xkb_keymap_key_repeats(xkb_keymap* keymap, u32 key) #extern "xkbcommon"

// State functions
xkb_state* xkb_state_new(xkb_keymap* keymap) #extern "xkbcommon"
xkb_state* xkb_state_ref(xkb_state* state) #extern "xkbcommon"
xkb_state_unref(xkb_state* state) #extern "xkbcommon"
xkb_keymap* xkb_state_get_keymap(xkb_state* state) #extern "xkbcommon"
xkb_state_component xkb_state_update_key(xkb_state* state, u32 key, xkb_key_direction direction) #extern "xkbcommon"
xkb_state_component xkb_state_update_mask(xkb_state* state, u32 depressed_mods, u32 latched_mods, u32 locked_mods, u32 depressed_layout, u32 latched_layout, u32 locked_layout) #extern "xkbcommon"
s32 xkb_state_key_get_syms(xkb_state* state, u32 key, u32** syms_out) #extern "xkbcommon"
s32 xkb_state_key_get_utf8(xkb_state* state, u32 key, u8* buffer, u64 size) #extern "xkbcommon"
u32 xkb_state_key_get_utf32(xkb_state* state, u32 key) #extern "xkbcommon"
u32 xkb_state_key_get_one_sym(xkb_state* state, u32 key) #extern "xkbcommon"
u32 xkb_state_key_get_layout(xkb_state* state, u32 key) #extern "xkbcommon"
u32 xkb_state_key_get_level(xkb_state* state, u32 key, u32 layout) #extern "xkbcommon"
u32 xkb_state_serialize_mods(xkb_state* state, xkb_state_component components) #extern "xkbcommon"
u32 xkb_state_serialize_layout(xkb_state* state, xkb_state_component components) #extern "xkbcommon"
s32 xkb_state_mod_name_is_active(xkb_state* state, u8* name, xkb_state_component type) #extern "xkbcommon"
s32 xkb_state_mod_index_is_active(xkb_state* state, u32 idx, xkb_state_component type) #extern "xkbcommon"
u32 xkb_state_key_get_consumed_mods2(xkb_state* state, u32 key, xkb_consumed_mode mode) #extern "xkbcommon"
u32 xkb_state_key_get_consumed_mods(xkb_state* state, u32 key) #extern "xkbcommon"
s32 xkb_state_mod_index_is_consumed2(xkb_state* state, u32 key, u32 idx, xkb_consumed_mode mode) #extern "xkbcommon"
s32 xkb_state_mod_index_is_consumed(xkb_state* state, u32 key, u32 idx) #extern "xkbcommon"
u32 xkb_state_mod_mask_remove_consumed(xkb_state* state, u32 key, u32 mask) #extern "xkbcommon"
s32 xkb_state_layout_name_is_active(xkb_state* state, u8* name, xkb_state_component type) #extern "xkbcommon"
s32 xkb_state_layout_index_is_active(xkb_state* state, u32 idx, xkb_state_component type) #extern "xkbcommon"
s32 xkb_state_led_name_is_active(xkb_state* state, u8* name) #extern "xkbcommon"
s32 xkb_state_led_index_is_active(xkb_state* state, u32 idx) #extern "xkbcommon"
