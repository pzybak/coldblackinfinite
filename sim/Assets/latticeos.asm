; ============================================================================
;  LatticeOS 1.3  -  (c) Lattice Systems. Licensed to the registered keel only.
;  The stock ship operating system. Read it, change it, replace it.
;
;  Memory:  0x0000 vectors   0x0010 ROM   0x1000 OS variables   0x1400 user program
;  Ports:   0 terminal  1 breakers  2 life support  3 doors
;           4 nav       5 flight    6 alarms        7 cockpit display
;  IRQs:    1 timer     2 keyboard  3 alarm change
; ============================================================================
.equ TTY,    0x0000
.equ TTY_LOCK, 0x000F   ; reads 1 when the access jumper is fitted
.equ PWR,    0x0100
.equ LIFE,   0x0200
.equ DOOR,   0x0300
.equ NAV,    0x0400
.equ FLT,    0x0500
.equ ALARM,  0x0602
.equ MFD,    0x0700
.equ TIMER,  0xFF00

; variables
.equ HOOK,   0x1000     ; address of the background routine, 0 = none
.equ TICKS,  0x1001
.equ OUTP,   0x1002     ; which display the print routines write to
.equ ARG1,   0x1003
.equ ARG2,   0x1004
.equ LINE,   0x1010     ; 64-word input buffer
.equ AUTH,   0x1050     ; nonzero once an operator has been let in
.equ USER,   0x1400

.org 0
        .word boot, tick, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0

boot:   mov r0, 0
        st [HOOK], r0
        st [TICKS], r0
        st [AUTH], r0
        mov r0, TTY
        st [OUTP], r0
        mov r0, 100             ; background tick every 100 ms
        out TIMER, r0
        ei
        mov r0, 12
        call putc
        mov r0, m_hello
        call puts
        in r0, TTY_LOCK
        cmp r0, 0
        jz shell

; ---- access check -----------------------------------------------------------
login:  mov r0, m_code
        call puts
        call getln
        mov r1, LINE
        mov r2, secret
lg_cmp: ld r3, [r1]
        ld r4, [r2]
        cmp r3, r4
        jnz lg_no
        cmp r3, 0
        jz lg_yes
        add r1, 1
        add r2, 1
        jmp lg_cmp
lg_yes: mov r0, 1
        st [AUTH], r0
lg_no:  ld r0, [AUTH]
        cmp r0, 0
        jnz lg_in
        mov r0, m_deny
        call puts
        jmp login
lg_in:  mov r0, m_grant
        call puts

; ---- command loop -----------------------------------------------------------
shell:  mov r0, m_prompt
        call puts
        call getln
        mov r1, LINE
        ld r0, [r1]
        cmp r0, 0
        jz shell
        mov r6, cmds
sh_nxt: ld r2, [r6]             ; r2 = command name
        cmp r2, 0
        jz sh_bad
        mov r1, LINE
sh_cmp: ld r3, [r2]
        ld r4, [r1]
        cmp r3, 0
        jz sh_end
        cmp r3, r4
        jnz sh_skp
        add r1, 1
        add r2, 1
        jmp sh_cmp
sh_end: cmp r4, 0
        jz sh_hit
        cmp r4, ' '
        jz sh_hit
sh_skp: add r6, 2
        jmp sh_nxt
sh_hit: call getnum
        st [ARG1], r0
        call getnum
        st [ARG2], r0
        ld r6, [r6+1]
        call r6
        jmp shell
sh_bad: mov r0, m_bad
        call puts
        jmp shell

; ---- keyboard ---------------------------------------------------------------
; Reads a line into LINE, zero terminated.
getln:  mov r1, LINE
gl_lp:  in r0, TTY
        cmp r0, 0
        jnz gl_got
        wait
        jmp gl_lp
gl_got: cmp r0, 10
        jz gl_end
        cmp r0, 8
        jz gl_bs
        out TTY, r0
        st [r1], r0             ; TODO: the buffer is 64 words, check for that
        add r1, 1
        jmp gl_lp
gl_bs:  cmp r1, LINE
        jz gl_lp
        sub r1, 1
        out TTY, r0
        jmp gl_lp
gl_end: mov r0, 0
        st [r1], r0
        mov r0, 10
        out TTY, r0
        ret

; Next number after r1 (decimal, or 0x hex). r0 = value, 0xFFFF if there is none.
getnum: ld r0, [r1]
        cmp r0, ' '
        jnz gn_chk
        add r1, 1
        jmp getnum
gn_chk: cmp r0, 0
        jnz gn_go
        mov r0, 0xFFFF
        ret
gn_go:  mov r2, 10
        mov r3, 0
        cmp r0, '0'
        jnz gn_st
        ld r0, [r1+1]
        cmp r0, 'x'
        jnz gn_st
        mov r2, 16
        add r1, 2
gn_st:  mov r5, r1              ; no digits at all is no number
gn_lp:  ld r0, [r1]
        or r0, 0x20
        sub r0, '0'
        cmp r0, 10
        jb gn_add
        sub r0, 39              ; 'a' - '0' - 10
        cmp r0, 10
        jb gn_end
        cmp r0, 16
        jae gn_end
gn_add: cmp r0, r2
        jae gn_end
        mul r3, r2
        add r3, r0
        add r1, 1
        jmp gn_lp
gn_end: cmp r1, r5
        jnz gn_ok
        mov r3, 0xFFFF
gn_ok:  mov r0, r3
gn_sk:  ld r2, [r1]             ; skip whatever is left of the word
        cmp r2, 0
        jz gn_x
        cmp r2, ' '
        jz gn_x
        add r1, 1
        jmp gn_sk
gn_x:   ret

; ---- printing (to the display in OUTP) --------------------------------------
putc:   push r1
        ld r1, [OUTP]
        out r1, r0
        pop r1
        ret
puts:   push r1
        push r2
        ld r2, [OUTP]
ps_lp:  ld r1, [r0]
        cmp r1, 0
        jz ps_x
        out r2, r1
        add r0, 1
        jmp ps_lp
ps_x:   pop r2
        pop r1
        ret
nl:     mov r0, 10
        jmp putc
; r0 as unsigned decimal, padded to width r1
putn:   push r2
        push r3
        mov r3, 0
pn_dg:  mov r2, r0
        mod r2, 10
        add r2, '0'
        push r2
        add r3, 1
        div r0, 10
        cmp r0, 0
        jnz pn_dg
pn_pad: cmp r3, r1
        jae pn_out
        mov r0, ' '
        call putc
        sub r1, 1
        jmp pn_pad
pn_out: pop r0
        call putc
        sub r3, 1
        jnz pn_out
        pop r3
        pop r2
        ret
; r0 as signed tenths, one decimal place, padded to width r1
putt:   push r2
        mov r2, r0
        cmp r0, 0
        jge pt_pos
        mov r0, '-'
        call putc
        neg r2
pt_pos: mov r0, r2
        div r0, 10
        call putn
        mov r0, '.'
        call putc
        mov r0, r2
        mod r0, 10
        mov r1, 1
        call putn
        pop r2
        ret
; r0 as four hex digits
puth:   push r2
        push r3
        mov r2, r0
        mov r3, 4
ph_lp:  mov r0, r2
        shr r0, 12
        cmp r0, 10
        jb ph_dg
        add r0, 7
ph_dg:  add r0, '0'
        call putc
        shl r2, 4
        sub r3, 1
        jnz ph_lp
        pop r3
        pop r2
        ret

; ---- commands ---------------------------------------------------------------
c_help: mov r0, m_help
        jmp puts
c_ver:  mov r0, m_hello
        jmp puts
c_cls:  mov r0, 12
        jmp putc

c_stat: mov r0, m_react
        call puts
        in r0, PWR+24
        mov r1, 5
        call putt
        mov r0, m_of
        call puts
        in r0, PWR+27
        mov r1, 2
        call putt
        mov r0, m_kw
        call puts
        mov r0, m_batt
        call puts
        in r0, PWR+25
        mov r1, 7
        call putn
        mov r0, m_pct
        call puts
        mov r0, m_tank
        call puts
        in r0, LIFE+1
        mov r1, 7
        call putn
        mov r0, m_pct
        call puts
        mov r0, m_water
        call puts
        in r0, LIFE+2
        mov r1, 7
        call putn
        mov r0, m_pct
        call puts
alarms: in r2, ALARM
        cmp r2, 0
        jnz al_any
        mov r0, m_nom
        jmp puts
al_any: mov r3, al_tab
al_lp:  ld r0, [r3]
        cmp r0, 0
        jz al_x
        tst r2, 1
        jz al_nx
        call puts
al_nx:  shr r2, 1
        add r3, 1
        jmp al_lp
al_x:   ret

c_room: mov r0, m_rooms
        call puts
        mov r4, 0
rm_lp:  mov r0, r4
        mov r1, 2
        call putn
        mov r0, ' '
        call putc
        mov r3, names
        add r3, r4
        ld r0, [r3]
        call puts
        mov r3, LIFE+16         ; pressure, thousandths of an atmosphere
        add r3, r4
        in r0, r3
        mov r1, 6
        call putn
        mov r0, ' '
        call putc
        mov r3, LIFE+32         ; temperature, tenths of a degree
        add r3, r4
        in r0, r3
        mov r1, 5
        call putt
        call nl
        add r4, 1
        cmp r4, 8
        jnz rm_lp
        ret

c_pwr:  mov r0, m_power
        call puts
        mov r4, 0
pw_lp:  mov r0, r4
        add r0, 1
        mov r1, 2
        call putn
        mov r3, PWR
        add r3, r4
        in r2, r3
        mov r0, m_off
        cmp r2, 0
        jz pw_st
        mov r0, m_on
pw_st:  call puts
        add r3, 8
        in r0, r3
        mov r1, 4
        call putt
        mov r0, m_of
        call puts
        add r3, 8
        in r0, r3
        mov r1, 3
        call putt
        call nl
        add r4, 1
        cmp r4, 6
        jnz pw_lp
        ret

; flip the on/off register at base r2 + (ARG1 - r3)
toggle: ld r0, [ARG1]
        cmp r0, 0xFFFF
        jz c_need
        sub r0, r3
        cmp r0, 16
        jae c_need
        add r2, r0
        in r0, r2
        xor r0, 1
        and r0, 1
        out r2, r0
        mov r0, m_ok
        jmp puts
c_need: mov r0, m_need
        jmp puts
c_brk:  mov r2, PWR
        mov r3, 1
        jmp toggle
c_door: mov r2, DOOR
        mov r3, 0
        jmp toggle
c_vent: mov r2, LIFE+48
        mov r3, 0
        jmp toggle

c_nav:  mov r0, m_dist
        call puts
        in r0, NAV+1
        mov r1, 7
        call putn
        mov r0, m_km
        call puts
        mov r0, m_spd
        call puts
        in r0, NAV+5
        mov r1, 5
        call putt
        mov r0, m_ms
        jmp puts
c_ap:   ld r0, [ARG1]
        cmp r0, 4
        jae ap_hlp
        out FLT+7, r0
        mov r0, m_ok
        jmp puts
ap_hlp: mov r0, m_ap
        jmp puts

c_peek: ld r1, [ARG1]
        ld r0, [r1]
        call puth
        jmp nl
c_poke: ld r1, [ARG1]
        ld r0, [ARG2]
        st [r1], r0
        ret
c_dump: ld r4, [ARG1]
        mov r3, 8
dm_ln:  mov r0, r4
        call puth
        mov r0, ':'
        call putc
        mov r2, 8
dm_wd:  mov r0, ' '
        call putc
        ld r0, [r4]
        call puth
        add r4, 1
        sub r2, 1
        jnz dm_wd
        call nl
        sub r3, 1
        jnz dm_ln
        ret
c_run:  ld r0, [USER]
        cmp r0, 0
        jz rn_no
        call USER
        mov r0, TTY
        st [OUTP], r0
        ret
rn_no:  mov r0, m_norun
        jmp puts
c_stop: mov r0, 0
        st [HOOK], r0
        mov r0, m_ok
        jmp puts
c_boot: jmp boot

; ---- background tick --------------------------------------------------------
tick:   push r0
        push r1
        push r2
        push r3
        push r4
        push r5
        push r6
        ld r0, [HOOK]
        cmp r0, 0
        jz tk_dsp
        call r0
tk_dsp: ld r0, [TICKS]
        add r0, 1
        st [TICKS], r0
        mod r0, 10
        jnz tk_x
        ld r0, [OUTP]
        push r0
        mov r0, MFD
        st [OUTP], r0
        mov r0, 12
        call putc
        call c_stat
        pop r0
        st [OUTP], r0
tk_x:   pop r6
        pop r5
        pop r4
        pop r3
        pop r2
        pop r1
        pop r0
        iret

; ---- data -------------------------------------------------------------------
cmds:   .word n_help, c_help, n_stat, c_stat, n_room, c_room, n_pwr, c_pwr
        .word n_brk, c_brk, n_door, c_door, n_vent, c_vent, n_nav, c_nav
        .word n_ap, c_ap, n_peek, c_peek, n_poke, c_poke, n_dump, c_dump
        .word n_run, c_run, n_stop, c_stop, n_cls, c_cls, n_ver, c_ver
        .word n_boot, c_boot, 0
n_help: .asciz "help"
n_stat: .asciz "stat"
n_room: .asciz "rooms"
n_pwr:  .asciz "power"
n_brk:  .asciz "brk"
n_door: .asciz "door"
n_vent: .asciz "vent"
n_nav:  .asciz "nav"
n_ap:   .asciz "ap"
n_peek: .asciz "peek"
n_poke: .asciz "poke"
n_dump: .asciz "dump"
n_run:  .asciz "run"
n_stop: .asciz "stop"
n_cls:  .asciz "cls"
n_ver:  .asciz "ver"
n_boot: .asciz "reboot"
m_hello: .asciz "LatticeOS 1.3  Lattice Systems\ntype help for commands\n"
m_code: .asciz "\nLOCKED. ACCESS CODE: "
m_deny: .asciz "denied\n"
m_grant: .asciz "welcome back, operator\n"
m_prompt: .asciz "\n> "
m_bad:  .asciz "unknown command\n"
m_need: .asciz "needs a valid number\n"
m_ok:   .asciz "ok\n"
m_norun: .asciz "no program at 0x1400. F2 opens the workbench\n"
m_help: .ascii "stat              ship summary\n"
        .ascii "rooms             pressure, temperature\n"
        .ascii "power             circuits and loads\n"
        .ascii "brk <1-6>         flip a breaker\n"
        .ascii "door <0-7>        open or close a door\n"
        .ascii "vent <0-7>        open or shut a room's vent\n"
        .ascii "nav               range and speed to target\n"
        .ascii "ap <0-3>          autopilot; ap alone explains\n"
        .ascii "run, stop         program at 0x1400\n"
        .ascii "peek <addr>       read a word\n"
        .ascii "poke <addr> <v>   write a word\n"
        .ascii "dump <addr>       show memory\n"
        .ascii "reboot  cls  ver\n"
        .asciz "<n>: type a number, as ap 1 or brk 3\n"
m_ap:   .ascii "ap <0-3>\n"
        .asciz "  0 off  1 approach target  2 dock  3 hold\n"
m_react: .asciz "REACTOR"
m_batt: .asciz "BATTERY"
m_tank: .asciz "AIR TANK"
m_water: .asciz "WATER   "
m_of:   .asciz " / "
m_kw:   .asciz " kW\n"
m_pct:  .asciz " %\n"
m_rooms: .asciz " # ROOM         mATM   TEMP C\n"
m_power: .asciz " #  STATE   LOAD / RATING kW\n"
m_on:   .asciz "  on   "
m_off:  .asciz "  OFF  "
m_dist: .asciz "TARGET"
m_km:   .asciz " km\n"
m_spd:  .asciz "SPEED "
m_ms:   .asciz " m/s\n"
m_nom:  .asciz "all nominal\n"
al_tab: .word a_br, a_fire, a_trip, a_air, a_cold, a_pow, a_grav, 0
a_br:   .asciz "!! PRESSURE LEAK\n"
a_fire: .asciz "!! FIRE\n"
a_trip: .asciz "!! BREAKER OPEN\n"
a_air:  .asciz "!! LOW AIR\n"
a_cold: .asciz "!! COLD\n"
a_pow:  .asciz "!! LOW POWER\n"
a_grav: .asciz "!! GRAVITY OFFLINE\n"
names:  .word r0n, r1n, r2n, r3n, r4n, r5n, r6n, r7n
r0n:    .asciz "cockpit    "
r1n:    .asciz "cabin      "
r2n:    .asciz "corridor   "
r3n:    .asciz "life supp. "
r4n:    .asciz "airlock    "
r5n:    .asciz "workshop   "
r6n:    .asciz "engineering"
r7n:    .asciz "cargo hold "
secret: .asciz "kestrel-9-umbra"
