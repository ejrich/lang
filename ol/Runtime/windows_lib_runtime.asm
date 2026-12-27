    global __chkstk
    global _fltused

section .text

__chkstk:
    ret

_fltused:
    dw 0
