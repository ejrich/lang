// This module contains functions and types only available when compiling and running programs in Linux

#assert os == OS.Linux;

// Linux system calls

s64 read(int fd, u8* buf, u64 count) #syscall 0
s64 write(int fd, u8* buf, u64 count) #syscall 1
int open(u8* pathname, OpenFlags flags, FileMode mode) #syscall 2
int close(int fd) #syscall 3
int stat(u8* path, Stat* buf) #syscall 4
int fstat(int fd, Stat* buf) #syscall 5
int lstat(u8* path, Stat* buf) #syscall 6
int poll(PollFd* ufds, u32 nfds, int timeout) #syscall 7
s64 lseek(int fd, u64 offset, Whence whence) #syscall 8
void* mmap(void* addr, u64 length, Prot prot, MmapFlags flags, int fd, u64 offset) #syscall 9
int mprotect(void* addr, u64 length, Prot prot) #syscall 10
int munmap(void* addr, u64 length) #syscall 11
int brk(void* addr) #syscall 12
int rt_sigaction(LinuxSignal sig, Sigaction* act, Sigaction* oact, u64 sigsetsize) #syscall 13
int rt_sigprocmask(Sighow how, Sigset* set, Sigset* oset, u64 sigsetsize) #syscall 14
int rt_sigreturn() #syscall 15
int ioctl(int fd, u32 cmd, u64 arg) #syscall 16
int pread64(int fd, u8* buf, u64 count, u64 pos) #syscall 17
int pwrite64(int fd, u8* buf, u64 count, u64 pos) #syscall 18
int readv(int fd, Iovec* vec, u64 vlen) #syscall 19
int writev(int fd, Iovec* vec, u64 vlen) #syscall 20
int access(u8* filename, int mode) #syscall 21
int pipe(int* fildes) #syscall 22
int select(int nfds, Fd_Set* inp, Fd_Set* outp, Fd_Set* exp, Timeval* tvp) #syscall 23
sched_yield() #syscall 24
void* mremap(void* old_address, u64 old_size, u64 new_size, MremapFlags flags) #syscall 25
int msync(void* start, u64 len, int flags) #syscall 26
int mincore(void* start, u64 len, u8* vec) #syscall 27
int madvise(void* start, u64 len_in, int behavior) #syscall 28
int shmget(int key, u64 size, int shmflg) #syscall 29
void* shmat(int shmid, void* shmaddr, int shmflg) #syscall 30
int shmctl(int shmid, int cmd, void* buf) #syscall 31
int dup(int oldfd) #syscall 32
int dup2(int oldfd, int newfd) #syscall 33
int pause() #syscall 34
int nanosleep(Timespec* req, Timespec* rem) #syscall 35
int getitimer(int which, Itimerval* value) #syscall 36
u32 alarm(u32 seconds) #syscall 37
int setitimer(int which, Itimerval* value, Itimerval* ovalue) #syscall 38
int getpid() #syscall 39
s64 sendfile(int out_fd, int in_fd, s64* offset, s64 count) #syscall 40
int socket(SocketDomain domain, SocketType type, SocketProtocol protocol) #syscall 41
int connect(int socket, sockaddr* addr, u64 addrlen) #syscall 42
int accept(int socket, sockaddr* addr, u64* addrlen) #syscall 43
int sendto(int socket, void* buf, u64 len, SocketMessageFlags flags, sockaddr* dest_addr, u64 addrlen) #syscall 44
int recvfrom(int socket, void* buf, u64 len, SocketMessageFlags flags, sockaddr* dest_addr, u64* addrlen) #syscall 45
int sendmsg(int socket, msghdr* msg, SocketMessageFlags flags) #syscall 46
int recvmsg(int socket, msghdr* msg, SocketMessageFlags flags) #syscall 47
int shutdown(int socket, SocketShutdownHow how) #syscall 48
int bind(int socket, sockaddr* dest_addr, u64 addrlen) #syscall 49
int listen(int socket, int backlog) #syscall 50
int getsockname(int socket, sockaddr* usockaddr, int* usockaddr_len) #syscall 51
int getpeername(int socket, sockaddr* usockaddr, int* usockaddr_len) #syscall 52
int socketpair(SocketDomain family, SocketType type, SocketProtocol protocol, int* usockvec) #syscall 53
int setsockopt(int fd, int level, int optname, void* optval, int optlen) #syscall 54
int getsockopt(int fd, int level, int optname, void* optval, int* optlen) #syscall 55
int clone(CloneFlags clone_flags, void* newsp, int* parent_tidptr, int* child_tidptr, u64 tls) #syscall 56
int fork() #syscall 57
int vfork() #syscall 58
int execve(u8* pathname, u8** argv, u8** envp) #syscall 59
exit(int status) #syscall 60
int wait4(int pid, int* status, int options, void* rusage) #syscall 61
int kill(int pid, LinuxSignal sig) #syscall 62
int uname(Utsname* name) #syscall 63
int semget(int key, int nsems, int semflg) #syscall 64
int semop(int semid, Sembuf* tsops, u32 nsops) #syscall 65
int semctl(int semid, int semnum, int cmd, u64 arg) #syscall 66
int shmdt(void* shmaddr) #syscall 67
int msgget(int key, int msgflg) #syscall 68
int msgsnd(int msqid, void* msgp, u64 msgsz, int msgflg) #syscall 69
s64 msgrcv(int msqid, void* msgp, u64 msgsz, s64 msgtyp, int msgflg) #syscall 70
int msgctl(int msqid, int cmd, void* buf) #syscall 71
int fcntl(int fd, u32 cmd, u64 arg) #syscall 72
int flock(int fd, u32 cmd) #syscall 73
int fsync(int fd) #syscall 74
int fdatasync(int fd) #syscall 75
int truncate(u8* path, s64 length) #syscall 76
int ftruncate(int fd, u64 length) #syscall 77
int getdents(u32 fd, void* dirent, u32 count) #syscall 78
u8* getcwd(u8* buf, u64 size) #syscall 79
int chdir(u8* path) #syscall 80
int fchdir(int fd) #syscall 81
int rename(u8* oldname, u8* newname) #syscall 82
int mkdir(u8* pathname, int mode) #syscall 83
int rmdir(u8* pathname) #syscall 84
int creat(u8* pathname, FileMode mode) #syscall 85
int link(u8* oldname, u8* newname) #syscall 86
int unlink(u8* path) #syscall 87
int symlink(u8* old, u8* new) #syscall 88
int readlink(u8* path, u8* buf, int bufsize) #syscall 89
int chmod(u8* filename, FileMode mode) #syscall 90
int fchmod(int fd, FileMode mode) #syscall 91
int chown(u8* filename, u32 user, u32 group) #syscall 92
int fchown(int fd, u32 user, u32 group) #syscall 93
int lchown(u8* filename, u32 user, u32 group) #syscall 94
FileMode umask(FileMode mask) #syscall 95
int gettimeofday(Timeval* tv, Timezone* tz) #syscall 96
int getrlimit(u32 resource, Rlimit* rlim) #syscall 97
int getrusage(int who, Rusage* ru) #syscall 98
int sysinfo(Sysinfo* info) #syscall 99
s64 times(Tms* tbuf) #syscall 100
s64 ptrace(s64 request, s64 pid, u64 addr, u64 data) #syscall 101
u32 getuid() #syscall 102
int syslog(int type, u8* buf, int len) #syscall 103
u32 getgid() #syscall 104
int setuid(u32 uid) #syscall 105
int setgid(u32 gid) #syscall 106
u32 geteuid() #syscall 107
u32 getegid() #syscall 108
int setpgid(int pid, int pgid) #syscall 109
int getppid() #syscall 110
int getpgrp() #syscall 111
int setsid() #syscall 112
int setreuid(u32 ruid, u32 euid) #syscall 113
int setregid(u32 rgid, u32 egid) #syscall 114
int getgroups(int gidsetsize, u32* grouplist) #syscall 115
int setgroups(int gidsetsize, u32* grouplist) #syscall 116
int setresuid(u32 ruid, u32 euid, u32 suid) #syscall 117
int getresuid(u32* ruidp, u32* euidp, u32* suidp) #syscall 118
int setresgid(u32 rgid, u32 egid, u32 sgid) #syscall 119
int getresgid(u32* rgidp, u32* egidp, u32* sgidp) #syscall 120
int getpgid(int pid) #syscall 121
int setfsuid(u32 uid) #syscall 122
int setfsgid(u32 gid) #syscall 123
int getsid(int pid) #syscall 124
int capget(void* header, void* dataptr) #syscall 125
int capset(void* header, void* data) #syscall 126
int rt_sigpending(Sigset* set, u64 sigsetsize) #syscall 127
int rt_sigtimedwait(Sigset* uthese, SigInfo* uinfo, Timespec* uts, u64 sigsetsize) #syscall 128
int rt_sigqueueinfo(int pid, LinuxSignal sig, SigInfo* uinfo) #syscall 129
int rt_sigsuspend(Sigset* unewset, u64 sigsetsize) #syscall 130
int sigaltstack(Stack_T* uss, Stack_T* uoss) #syscall 131
int utime(u8* filename, Utimbuf* times) #syscall 132
int mknod(u8* filename, FileMode mode, u32 dev) #syscall 133
int uselib(u8* library) #syscall 134
int personality(u32 personality) #syscall 135
int ustat(u32 dev, void* ubuf) #syscall 136
int statfs(u8* pathname, Statfs* buf) #syscall 137
int fstatfs(int fd, Statfs* buf) #syscall 138
int sysfs(int option, u64 arg1, u64 arg2) #syscall 139
int getpriority(int which, int who) #syscall 140
int setpriority(int which, int who, int niceval) #syscall 141
int sched_setparam(int pid, SchedParam* param) #syscall 142
int sched_getparam(int pid, SchedParam* param) #syscall 143
int sched_setscheduler(int pid, int policy, SchedParam* param) #syscall 144
int sched_getscheduler(int pid) #syscall 145
int sched_get_priority_max(int policy) #syscall 146
int sched_get_priority_min(int policy) #syscall 147
int sched_rr_get_interval(int pid, Timespec* interval) #syscall 148
int mlock(u64 start, u64 len) #syscall 149
int munlock(u64 start, u64 len) #syscall 150
int mlockall(int flags) #syscall 151
int munlockall() #syscall 152
int vhangup() #syscall 153
int modify_ldt(int func, void* ptr, u64 bytecount) #syscall 154
int pivot_root(u8* new_root, u8* put_old) #syscall 155
int _sysctl(void* args) #syscall 156
int prctl(int option, u64 arg2, u64 arg3, u64 arg4, u64 arg5) #syscall 157
int arch_prctl(int option, u64 arg2) #syscall 158
int adjtimex(void* txc_p) #syscall 159
int setrlimit(u32 resource, Rlimit* rlim) #syscall 160
int chroot(u8* filename) #syscall 161
sync() #syscall 162
int acct(u8* name) #syscall 163
int settimeofday(Timeval* tv, Timezone* tz) #syscall 164
int mount(u8* dev_name, u8* dir_name, u8* type, u64 flags, void* data) #syscall 165
int umount2(u8* name, int flags) #syscall 166
int swapon(u8* specialfile, int swap_flags) #syscall 167
int swapoff(u8* specialfile) #syscall 168
int reboot(int magic1, int magic2, u32 cmd, void* arg) #syscall 169
int sethostname(u8* name, int len) #syscall 170
int setdomainname(u8* name, int len) #syscall 171
int iopl(u32 level) #syscall 172
int ioperm(u64 from, u64 num, int turn_on) #syscall 173
int create_module() #syscall 174
int init_module(void* umod, u64 len, u8* uargs) #syscall 175
int delete_module(u8* name_user, u32 flags) #syscall 176
int get_kernel_syms() #syscall 177
int query_module() #syscall 178
int quotactl(u32 cmd, u8* special, u32 id, void* addr) #syscall 179
int nfsservctl() #syscall 180
int getpmsg() #syscall 181
int putpmsg() #syscall 182
int afs_syscall() #syscall 183
int tuxcall() #syscall 184
int security() #syscall 185
int gettid() #syscall 186
s64 readahead(int fd, s64 offset, u64 count) #syscall 187
int setxattr(u8* pathname, u8* name, void* value, u64 size, int flags) #syscall 188
int lsetxattr(u8* pathname, u8* name, void* value, u64 size, int flags) #syscall 189
int fsetxattr(int fd, u8* name, void* value, u64 size, int flags) #syscall 190
s64 getxattr(u8* pathname, u8* name, void* value, u64 size) #syscall 191
s64 lgetxattr(u8* pathname, u8* name, void* value, u64 size) #syscall 192
s64 fgetxattr(int fd, u8* name, void* value, u64 size) #syscall 193
s64 listxattr(u8* pathname, u8* list, u64 size) #syscall 194
s64 llistxattr(u8* pathname, u8* list, u64 size) #syscall 195
s64 flistxattr(int fd, u8* list, u64 size) #syscall 196
int removexattr(u8* pathname, u8* name) #syscall 197
int lremovexattr(u8* pathname, u8* name) #syscall 198
int fremovexattr(int fd, u8* name) #syscall 199
int tkill(int pid, LinuxSignal sig) #syscall 200
s64 time(s64* tloc) #syscall 201
int futex(u32* uaddr, FutexOperation op, u32 val, Timespec* timeout, u32* uaddr2, u32 val3) #syscall 202
int sched_setaffinity(int pid, u32 len, u64* user_mask_ptr) #syscall 203
int sched_getaffinity(int pid, u32 len, u64* user_mask_ptr) #syscall 204
int set_thread_area(void* u_info) #syscall 205
int io_setup(u32 nr_events, u64* ctxp) #syscall 206
int io_destroy(u64 ctx) #syscall 207
int io_getevents(u64 ctx_id, s64 min_nr, s64 nr, void* events, Timespec* timeout) #syscall 208
int io_submit(u64 ctx_id, s64 nr, void** iocbpp) #syscall 209
int io_cancel(u64 ctx_id, void* iocb, void* result) #syscall 210
int get_thread_area(void* u_info) #syscall 211
int lookup_dcookie(u64 cookie64, u8* buf, u64 len) #syscall 212
int epoll_create(int size) #syscall 213
int epoll_ctl_old() #syscall 214
int epoll_wait_old() #syscall 215
int remap_file_pages(u64 start, u64 size, u64 prot, u64 pgoff, u64 flags) #syscall 216
int getdents64(int fd, Dirent* dirp, u32 count) #syscall 217
int set_tid_address(int* tidptr) #syscall 218
int restart_syscall() #syscall 219
int semtimedop(int semid, Sembuf* tsops, u32 nsops, Timespec* timeout) #syscall 220
int fadvise64(int fd, s64 offset, u64 len, int advice) #syscall 221
int timer_create(ClockId which_clock, void* timer_event_spec, int* created_timer_id) #syscall 222
int timer_settime(int timer_id, int flags, Itimerspec* new_setting, Itimerspec* old_setting) #syscall 223
int timer_gettime(int timer_id, Itimerspec* setting) #syscall 224
int timer_getoverrun(int timer_id) #syscall 225
int timer_delete(int timer_id) #syscall 226
int clock_settime(ClockId clk_id, Timespec* tp) #syscall 227
int clock_gettime(ClockId clk_id, Timespec* tp) #syscall 228
int clock_getres(ClockId clk_id, Timespec* tp) #syscall 229
int clock_nanosleep(ClockId which_clock, int flags, Timespec* rqtp, Timespec* rmtp) #syscall 230
exit_group(int status) #syscall 231
int epoll_wait(int epfd, EpollEvent* events, int maxevents, int timeout) #syscall 232
int epoll_ctl(int epfd, int op, int fd, EpollEvent* event) #syscall 233
int tgkill(int tgid, int pid, LinuxSignal sig) #syscall 234
int utimes(u8* filename, Timeval* utimes) #syscall 235
int vserver() #syscall 236
int mbind(u64 start, u64 len, u64 mode, u64* nmask, u64 maxnode, u32 flags) #syscall 237
int set_mempolicy(int mode, u64* nmask, u64 maxnode) #syscall 238
int get_mempolicy(int* policy, u64* nmask, u64 maxnode, u64 addr, u64 flags) #syscall 239
int mq_open(u8* u_name, int oflag, FileMode mode, void* u_attr) #syscall 240
int mq_unlink(u8* u_name) #syscall 241
int mq_timedsend(int mqdes, u8* u_msg_ptr, u64 msg_len, u32 msg_prio, Timespec* u_abs_timeout) #syscall 242
s64 mq_timedreceive(int mqdes, u8* u_msg_ptr, u64 msg_len, u32* u_msg_prio, Timespec* u_abs_timeout) #syscall 243
int mq_notify(int mqdes, void* u_notification) #syscall 244
int mq_getsetattr(int mqdes, void* u_mqstat, void* u_omqstat) #syscall 245
int kexec_load(u64 entry, u64 nr_segments, void* segments, u64 flags) #syscall 246
int waitid(int which, int upid, SigInfo* infop, int options, Rusage* ru) #syscall 247
int add_key(u8* _type, u8* _description, void* _payload, u64 plen, int ringid) #syscall 248
int request_key(u8* _type, u8* _description, u8* _callout_info, int destringid) #syscall 249
s64 keyctl(int option, u64 arg2, u64 arg3, u64 arg4, u64 arg5) #syscall 250
int ioprio_set(int which, int who, int ioprio) #syscall 251
int ioprio_get(int which, int who) #syscall 252
int inotify_init() #syscall 253
int inotify_add_watch(int fd, u8* pathname, u32 mask) #syscall 254
int inotify_rm_watch(int fd, int wd) #syscall 255
int migrate_pages(int pid, u64 maxnode, u64* old_nodes, u64* new_nodes) #syscall 256
int openat(int dfd, u8* filename, OpenFlags flags, FileMode mode) #syscall 257
int mkdirat(int dfd, u8* pathname, FileMode mode) #syscall 258
int mknodat(int dfd, u8* filename, FileMode mode, u32 dev) #syscall 259
int fchownat(int dfd, u8* filename, u32 user, u32 group, int flag) #syscall 260
int futimesat(int dfd, u8* filename, Timeval* utimes) #syscall 261
int newfstatat(int dfd, u8* filename, Stat* statbuf, int flag) #syscall 262
int unlinkat(int dfd, u8* pathname, int flag) #syscall 263
int renameat(int olddfd, u8* oldname, int newdfd, u8* newname) #syscall 264
int linkat(int olddfd, u8* oldname, int newdfd, u8* newname, int flags) #syscall 265
int symlinkat(u8* oldname, int newdfd, u8* newname) #syscall 266
s64 readlinkat(int dfd, u8* pathname, u8* buf, int bufsiz) #syscall 267
int fchmodat(int dfd, u8* filename, FileMode mode) #syscall 268
int faccessat(int dfd, u8* filename, int mode) #syscall 269
int pselect6(int n, Fd_Set* inp, Fd_Set* outp, Fd_Set* exp, Timespec* tsp, void* sig) #syscall 270
int ppoll(PollFd* ufds, u32 nfds, Timespec* tsp, Sigset* sigmask, u64 sigsetsize) #syscall 271
int unshare(u64 unshare_flags) #syscall 272
int set_robust_list(void* head, u64 len) #syscall 273
int get_robust_list(int pid, void** head_ptr, u64* len_ptr) #syscall 274
s64 splice(int fd_in, s64* off_in, int fd_out, s64* off_out, u64 len, u32 flags) #syscall 275
s64 tee(int fdin, int fdout, u64 len, u32 flags) #syscall 276
int sync_file_range(int fd, s64 offset, s64 nbytes, u32 flags) #syscall 277
s64 vmsplice(int fd, Iovec* uiov, u64 nr_segs, u32 flags) #syscall 278
int move_pages(int pid, u64 nr_pages, void** pages, int* nodes, int* status, int flags) #syscall 279
int utimensat(int dfd, u8* filename, Timespec* utimes, int flags) #syscall 280
int epoll_pwait(int epfd, EpollEvent* events, int maxevents, int timeout, Sigset* sigmask, u64 sigsetsize) #syscall 281
int signalfd(int ufd, Sigset* user_mask, u64 sizemask) #syscall 282
int timerfd_create(ClockId clockid, int flags) #syscall 283
int eventfd(u32 count) #syscall 284
int fallocate(int fd, int mode, s64 offset, s64 len) #syscall 285
int timerfd_settime(int ufd, int flags, Itimerspec* utmr, Itimerspec* otmr) #syscall 286
int timerfd_gettime(int ufd, Itimerspec* otmr) #syscall 287
int accept4(int fd, sockaddr* upeer_sockaddr, u64* upeer_addrlen, int flags) #syscall 288
int signalfd4(int ufd, Sigset* user_mask, u64 sizemask, int flags) #syscall 289
int eventfd2(u32 count, int flags) #syscall 290
int epoll_create1(int flags) #syscall 291
int dup3(int oldfd, int newfd, int flags) #syscall 292
int pipe2(int* pipefd, int flags) #syscall 293
int inotify_init1(int flags) #syscall 294
s64 preadv(int fd, Iovec* vec, u64 vlen, u64 pos_l, u64 pos_h) #syscall 295
s64 pwritev(int fd, Iovec* vec, u64 vlen, u64 pos_l, u64 pos_h) #syscall 296
int rt_tgsigqueueinfo(int tgid, int pid, LinuxSignal sig, SigInfo* uinfo) #syscall 297
int perf_event_open(void* attr_uptr, int pid, int cpu, int group_fd, u64 flags) #syscall 298
int recvmmsg(int fd, Mmsghdr* mmsg, u32 vlen, SocketMessageFlags flags, Timespec* timeout) #syscall 299
int fanotify_init(u32 flags, u32 event_f_flags) #syscall 300
int fanotify_mark(int fanotify_fd, u32 flags, u64 mask, int dfd, u8* pathname) #syscall 301
int prlimit64(int pid, u32 resource, Rlimit* new_rlim, Rlimit* old_rlim) #syscall 302
int name_to_handle_at(int dfd, u8* name, void* handle, int* mnt_id, int flag) #syscall 303
int open_by_handle_at(int mountdirfd, void* handle, int flags) #syscall 304
int clock_adjtime(ClockId which_clock, void* utx) #syscall 305
int syncfs(int fd) #syscall 306
int sendmmsg(int fd, Mmsghdr* mmsg, u32 vlen, SocketMessageFlags flags) #syscall 307
int setns(int fd, int nstype) #syscall 308
int getcpu(u32* cpu, u32* node) #syscall 309
s64 process_vm_readv(int pid, Iovec* lvec, u64 liovcnt, Iovec* rvec, u64 riovcnt, u64 flags) #syscall 310
s64 process_vm_writev(int pid, Iovec* lvec, u64 liovcnt, Iovec* rvec, u64 riovcnt, u64 flags) #syscall 311
int kcmp(int pid1, int pid2, int type, u64 idx1, u64 idx2) #syscall 312
int finit_module(int fd, u8* uargs, int flags) #syscall 313
int sched_setattr(int pid, void* uattr, u32 flags) #syscall 314
int sched_getattr(int pid, void* uattr, u32 size, u32 flags) #syscall 315
int renameat2(int olddfd, u8* oldname, int newdfd, u8* newname, u32 flags) #syscall 316
int seccomp(u32 op, u32 flags, void* uargs) #syscall 317
s64 getrandom(void* buf, u64 buflen, RandomFlags flags) #syscall 318
int memfd_create(u8* uname, u32 flags) #syscall 319
int kexec_file_load(int kernel_fd, int initrd_fd, u64 cmdline_len, u8* cmdline_ptr, u64 flags) #syscall 320
int bpf(int cmd, void* uattr, u32 size) #syscall 321
int execveat(int dfd, u8* filename, u8** argv, u8** envp, int flags) #syscall 322
int userfaultfd(int flags) #syscall 323
int membarrier(int cmd, u32 flags, int cpu_id) #syscall 324
int mlock2(u64 start, u64 len, int flags) #syscall 325
s64 copy_file_range(int fd_in, s64* off_in, int fd_out, s64* off_out, u64 len, u32 flags) #syscall 326
s64 preadv2(int fd, Iovec* vec, u64 vlen, u64 pos_l, u64 pos_h, int flags) #syscall 327
s64 pwritev2(int fd, Iovec* vec, u64 vlen, u64 pos_l, u64 pos_h, int flags) #syscall 328
int pkey_mprotect(void* start, u64 len, Prot prot, int pkey) #syscall 329
int pkey_alloc(u64 flags, u64 init_val) #syscall 330
int pkey_free(int pkey) #syscall 331
int statx(int dfd, u8* filename, u32 flags, u32 mask, Statx* buffer) #syscall 332
int io_pgetevents(u64 ctx_id, s64 min_nr, s64 nr, void* events, Timespec* timeout, void* usig) #syscall 333
int rseq(void* rseq, u32 rseq_len, int flags, u32 sig) #syscall 334
int uretprobe() #syscall 335
int uprobe() #syscall 336
int pidfd_send_signal(int pidfd, LinuxSignal sig, SigInfo* info, u32 flags) #syscall 424
int io_uring_setup(u32 entries, void* params) #syscall 425
int io_uring_enter(u32 fd, u32 to_submit, u32 min_complete, u32 flags, void* argp, u64 argsz) #syscall 426
int io_uring_register(u32 fd, u32 opcode, void* arg, u32 nr_args) #syscall 427
int open_tree(int dfd, u8* filename, u32 flags) #syscall 428
int move_mount(int from_dfd, u8* from_pathname, int to_dfd, u8* to_pathname, u32 flags) #syscall 429
int fsopen(u8* _fs_name, u32 flags) #syscall 430
int fsconfig(int fd, u32 cmd, u8* _key, void* _value, int aux) #syscall 431
int fsmount(int fs_fd, u32 flags, u32 attr_flags) #syscall 432
int fspick(int dfd, u8* path, u32 flags) #syscall 433
int pidfd_open(int pid, u32 flags) #syscall 434
int clone3(clone_args* cl_args, u64 size) #syscall 435
int close_range(u32 fd, u32 max_fd, u32 flags) #syscall 436
int openat2(int dfd, u8* filename, OpenHow* how, u64 usize) #syscall 437
int pidfd_getfd(int pidfd, int fd, u32 flags) #syscall 438
int faccessat2(int dfd, u8* filename, int mode, int flags) #syscall 439
s64 process_madvise(int pidfd, Iovec* vec, u64 vlen, int behavior, u32 flags) #syscall 440
int epoll_pwait2(int epfd, EpollEvent* events, int maxevents, Timespec* timeout, Sigset* sigmask, u64 sigsetsize) #syscall 441
int mount_setattr(int dfd, u8* path, u32 flags, void* uattr, u64 usize) #syscall 442
int quotactl_fd(u32 fd, u32 cmd, u32 id, void* addr) #syscall 443
int landlock_create_ruleset(void* attr, u64 size, u32 flags) #syscall 444
int landlock_add_rule(int ruleset_fd, int rule_type, void* rule_attr, u32 flags) #syscall 445
int landlock_restrict_self(int ruleset_fd, u32 flags) #syscall 446
int memfd_secret(u32 flags) #syscall 447
int process_mrelease(int pidfd, u32 flags) #syscall 448
int futex_waitv(void* waiters, u32 nr_futexes, u32 flags, Timespec* timeout, ClockId clockid) #syscall 449
int set_mempolicy_home_node(u64 start, u64 len, u64 home_node, u64 flags) #syscall 450
int cachestat(u32 fd, void* cstat_range, void* cstat, u32 flags) #syscall 451
int fchmodat2(int dfd, u8* filename, FileMode mode, u32 flags) #syscall 452
void* map_shadow_stack(u64 addr, u64 size, u32 flags) #syscall 453
int futex_wake(void* uaddr, u64 mask, int nr, u32 flags) #syscall 454
int futex_wait(void* uaddr, u64 val, u64 mask, u32 flags, Timespec* timeout, ClockId clockid) #syscall 455
int futex_requeue(void* waiters, u32 flags, int nr_wake, int nr_requeue) #syscall 456
int statmount(void* req, void* buf, u64 bufsize, u32 flags) #syscall 457
s64 listmount(void* req, u64* mnt_ids, u64 nr_mnt_ids, u32 flags) #syscall 458
int lsm_get_self_attr(u32 attr, void* ctx, u32* size, u32 flags) #syscall 459
int lsm_set_self_attr(u32 attr, void* ctx, u32 size, u32 flags) #syscall 460
int lsm_list_modules(u64* ids, u32* size, u32 flags) #syscall 461
int mseal(u64 start, u64 len, u64 flags) #syscall 462
int setxattrat(int dfd, u8* pathname, u32 at_flags, u8* name, void* uargs, u64 usize) #syscall 463
s64 getxattrat(int dfd, u8* pathname, u32 at_flags, u8* name, void* uargs, u64 usize) #syscall 464
s64 listxattrat(int dfd, u8* pathname, u32 at_flags, u8* list, u64 size) #syscall 465
int removexattrat(int dfd, u8* pathname, u32 at_flags, u8* name) #syscall 466
int open_tree_attr(int dfd, u8* filename, u32 flags, void* uattr, u64 usize) #syscall 467
int file_getattr(int dfd, u8* filename, void* ufattr, u64 usize, u32 at_flags) #syscall 468
int file_setattr(int dfd, u8* filename, void* ufattr, u64 usize, u32 at_flags) #syscall 469
s64 listns(void* req, u64* ns_ids, u64 nr_ns_ids, u32 flags) #syscall 470
int rseq_slice_yield() #syscall 471
int fchroot(int fd) #syscall 472

home_environment_variable := "HOME"; #const

stdin  := 0; #const
stdout := 1; #const
stderr := 2; #const

enum OpenFlags {
    O_RDONLY    = 0x000000;
    O_WRONLY    = 0x000001;
    O_RDWR      = 0x000002;
    O_ACCMODE   = 0x000003;
    O_CREAT     = 0x000040;
    O_EXCL      = 0x000080;
    O_NOCTTY    = 0x000100;
    O_TRUNC     = 0x000200;
    O_APPEND    = 0x000400;
    O_NONBLOCK  = 0x000800;
    O_DSYNC     = 0x001000;
    O_ASYNC     = 0x002000;
    O_DIRECT    = 0x004000;
    O_LARGEFILE = 0x008000;
    O_DIRECTORY = 0x010000;
    O_NOFOLLOW  = 0x020000;
    O_NOATIME   = 0x040000;
    O_CLOEXEC   = 0x080000;
    O_SYNC      = 0x101000;
    O_PATH      = 0x200000;
    O_TMPFILE   = 0x410000;
}

enum FileMode : u32 {
    S_NONE  = 0x0;
    S_IXOTH = 0x1;
    S_IWOTH = 0x2;
    S_IROTH = 0x4;
    S_IRWXO = 0x7;
    S_IXGRP = 0x8;
    S_IWGRP = 0x10;
    S_IRGRP = 0x20;
    S_IRWXG = 0x38;
    S_IXUSR = 0x40;
    S_IWUSR = 0x80;
    S_IRUSR = 0x100;
    S_IRWXU = 0x1C0;
    S_RWALL = 0x1B6;
    S_ISVTX  = 0x200;
    S_ISGID  = 0x400;
    S_ISUID  = 0x800;
    S_IFIFO  = 0x1000;
    S_IFCHR  = 0x2000;
    S_IFDIR  = 0x4000;
    S_IFBLK  = 0x6000;
    S_IFREG  = 0x8000;
    S_IFLNK  = 0xA000;
    S_IFSOCK = 0xC000;
    S_IFMT   = 0xF000;
}

struct Stat {
    st_dev: u64;
    st_ino: u64;
    st_nlink: u64;
    st_mode: FileMode;
    st_uid: int;
    st_gid: int;
    __pad0: int;
    st_rdev: u64;
    st_size: u64;
    st_blksize: u64;
    st_blocks: u64;
    st_atim: Timespec;
    st_mtim: Timespec;
    st_ctim: Timespec;
    __reserved: CArray<u64>[3];
}

struct PollFd {
    fd: int;
    events: s16;
    revents: s16;
}

enum Whence {
    SEEK_SET;
    SEEK_CUR;
    SEEK_END;
}

enum Prot {
    PROT_NONE = 0;
    PROT_READ = 1;
    PROT_WRITE = 2;
    PROT_EXEC = 4;
}

enum MmapFlags {
    MAP_SHARED          = 0x1;
    MAP_PRIVATE         = 0x2;
    MAP_FIXED           = 0x10;
    MAP_ANONYMOUS       = 0x20;
    MAP_HUGE_SHIFT      = 0x1A;
    MAP_HUGE_MASK       = 0x3f;
    MAP_GROWSDOWN       = 0x100;
    MAP_DENYWRITE       = 0x800;
    MAP_EXECUTABLE      = 0x1000;
    MAP_LOCKED          = 0x2000;
    MAP_NORESERVE       = 0x4000;
    MAP_POPULATE        = 0x8000;
    MAP_NONBLOCK        = 0x10000;
    MAP_STACK           = 0x20000;
    MAP_HUGETLB         = 0x40000;
    MAP_SYNC            = 0x80000;
    MAP_FIXED_NOREPLACE = 0x100000;
}

enum LinuxSignal {
    SIGHUP    = 1;
    SIGINT    = 2;
    SIGQUIT   = 3;
    SIGILL    = 4;
    SIGTRAP   = 5;
    SIGABRT   = 6;
    SIGIOT    = 6;
    SIGBUS    = 7;
    SIGFPE    = 8;
    SIGKILL   = 9;
    SIGUSR1   = 10;
    SIGSEGV   = 11;
    SIGUSR2   = 12;
    SIGPIPE   = 13;
    SIGALRM   = 14;
    SIGTERM   = 15;
    SIGSTKFLT = 16;
    SIGCHLD   = 17;
    SIGCONT   = 18;
    SIGSTOP   = 19;
    SIGTSTP   = 20;
    SIGTTIN   = 21;
    SIGTTOU   = 22;
    SIGURG    = 23;
    SIGXCPU   = 24;
    SIGXFSZ   = 25;
    SIGVTALRM = 26;
    SIGPROF   = 27;
    SIGWINCH  = 28;
    SIGIO     = 29;
    SIGPOLL   = 29;
    SIGPWR    = 30;
    SIGSYS    = 31;
    SIGUNUSED = 31;
}

interface SigHandler(LinuxSignal signal)
interface SigHandlerWithInfo(LinuxSignal signal, SigInfo* info, UContext* ucontext)

union SigHandler_T {
    sa_handler: SigHandler;
    sigaction_handler: SigHandlerWithInfo;
}

interface SigRestorer()

struct Sigaction {
    sa_handler: SigHandler_T;
    sa_flags: int;
    sa_restorer: SigRestorer;
    sa_mask: u64;
}

struct SigInfo {
   si_signo: int;
   si_errno: int;
   si_code: int;
   si_trapno: int;
   si_fields: SigInfoFields;
}

union SigInfoFields {
    _pad: CArray<u8>[112];
    _kill: KillSigInfo;
    _timer: TimerSigInfo;
    _rt: RtSigInfo;
    _sigchld: SigchldSigInfo;
    _sigfault: SigfaultSigInfo;
    _sigpoll: SigpollSigInfo;
    _sigsys: SigsysSigInfo;
}

struct KillSigInfo {
    si_pid: int;
    si_uid: int;
}

struct TimerSigInfo {
    si_tid: int;
    si_overrun: int;
    si_sigval: Sigval;
}

struct RtSigInfo {
    si_pid: int;
    si_uid: int;
    si_sigval: Sigval;
}

union Sigval {
    sival_int: int;
    sival_ptr: void*;
}

struct SigchldSigInfo {
    si_pid: int;
    si_uid: int;
    si_status: int;
    si_utime: u64;
    si_stime: u64;
}

struct SigfaultSigInfo {
    si_addr: void*;
    si_addr_lsb: s16;
    _bounds: SigfaultSigInfoBounds;
}

union SigfaultSigInfoBounds {
    _addr_bnd: SigfaultSigInfoAddressBounds;
    _pkey: u32;
}

struct SigfaultSigInfoAddressBounds {
    _lower: void*;
    _upper: void*;
}

struct SigpollSigInfo {
    si_band: s64;
    si_fd: int;
}

struct SigsysSigInfo {
    _call_addr: void*;
    _syscall: int;
    _arch: u32;
}

struct UContext {
    uc_flags: u64;
    uc_link: UContext*;
    uc_stack: Stack_T;
    uc_mcontext: MContext;
    uc_sigmask: Sigset;
}

struct Stack_T {
    ss_sp: void*;
    ss_flags: int;
    ss_size: u64;
}

struct MContext {
    mc_gregs: CArray<u64>[23];
    mc_fp: FpState*;
    reserved1: CArray<u64>[8];
}

enum MContextRegister : u8 {
    REG_R8 = 0;
    REG_R9;
    REG_R10;
    REG_R11;
    REG_R12;
    REG_R13;
    REG_R14;
    REG_R15;
    REG_RDI;
    REG_RSI;
    REG_RBP;
    REG_RBX;
    REG_RDX;
    REG_RAX;
    REG_RCX;
    REG_RSP;
    REG_RIP;
    REG_EFL;
    REG_CSGSFS;
    REG_ERR;
    REG_TRAPNO;
    REG_OLDMASK;
    REG_CR2;
}

struct FpState {
        cwd: u16;
        swd: u16;
        twd: u16;
        fop: u16;
        rip: u64;
        rdp: u64;
        mxcsr: u32;
        mxcsr_mask: u32;
        st_space: CArray<u32>[32];    // 8x FP registers, 16 bytes each
        xmm_space: CArray<u32>[64];    // 16x XMM registers, 16 bytes each
        reserved: CArray<u32>[24];
}

struct Sigset {
    data: CArray<u64>[16];
}

enum Sighow {
    SIG_BLOCK;
    SIG_UNBLOCK;
    SIG_SETMASK;
}

struct Iovec {
    iov_base: void*;
    iov_len: u64;
}

struct Fd_Set {
    __fds_bits: CArray<u64>[16];
}

clear_fd_set(Fd_Set* fd_set) {
    each i in fd_set.__fds_bits.length {
        fd_set.__fds_bits[i] = 0;
    }
}

set_fd_set(Fd_Set* fd_set, int fd) {
    u64_bits := 64; #const
    index := fd / u64_bits;
    bit: u64 = cast(u64, 1) << (fd % u64_bits);
    fd_set.__fds_bits[index] |= bit;
}

bool is_fd_set(Fd_Set* fd_set, int fd) {
    u64_bits := 64; #const
    index := fd / u64_bits;
    bit: u64 = cast(u64, 1) << (fd % u64_bits);
    return (fd_set.__fds_bits[index] & bit) != 0;
}

struct Timeval {
    tv_sec: u64;
    tv_usec: u64;
}

enum MremapFlags {
    MREMAP_MAYMOVE   = 1;
    MREMAP_FIXED     = 2;
    MREMAP_DONTUNMAP = 4;
}

enum FutexOperation {
    FUTEX_WAIT            = 0;
    FUTEX_WAKE            = 1;
    FUTEX_REQUEUE         = 3;
    FUTEX_CMP_REQUEUE     = 4;
    FUTEX_WAKE_OP         = 5;
    FUTEX_LOCK_PI         = 6;
    FUTEX_UNLOCK_PI       = 7;
    FUTEX_TRYLOCK_PI      = 8;
    FUTEX_WAIT_BITSET     = 9;
    FUTEX_WAKE_BITSET     = 10;
    FUTEX_WAIT_REQUEUE_PI = 11;
    FUTEX_CMP_REQUEUE_PI  = 12;
    FUTEX_LOCK_PI2        = 13;
    FUTEX_PRIVATE_FLAG    = 128;
    FUTEX_CLOCK_REALTIME  = 256;
}

struct Dirent {
    d_ino: u64;
    d_off: u64;
    d_reclen: u16;
    d_type: DirentType;
    d_name: CArray<u8>[256];
}

enum DirentType : u8 {
    DT_UNKNOWN = 0;
    DT_FIFO = 1;
    DT_CHR = 2;
    DT_DIR = 4;
    DT_BLK = 6;
    DT_REG = 8;
    DT_LNK = 10;
    DT_SOCK = 12;
    DT_WHT = 14;
}

struct Timespec {
    tv_sec: u64;
    tv_nsec: u64;
}

enum ClockId {
    CLOCK_REALTIME;
    CLOCK_MONOTONIC;
    CLOCK_PROCESS_CPUTIME_ID;
    CLOCK_THREAD_CPUTIME_ID;
    CLOCK_MONOTONIC_RAW;
    CLOCK_REALTIME_COARSE;
    CLOCK_MONOTONIC_COARSE;
    CLOCK_BOOTTIME;
    CLOCK_REALTIME_ALARM;
    CLOCK_BOOTTIME_ALARM;
}

enum RandomFlags {
    GRND_NONBLOCK = 1;
    GRND_RANDOM   = 2;
    GRND_INSECURE = 4;
}

enum SocketDomain {
    AF_UNSPEC     = 0;
    AF_LOCAL      = 1;
    AF_UNIX       = 1;
    AF_FILE       = 1;
    AF_INET       = 2;
    AF_AX25       = 3;
    AF_IPX        = 4;
    AF_APPLETALK  = 5;
    AF_NETROM     = 6;
    AF_BRIDGE     = 7;
    AF_ATMPVC     = 8;
    AF_X25        = 9;
    AF_INET6      = 10;
    AF_ROSE       = 11;
    AF_DECnet     = 12;
    AF_NETBEUI    = 13;
    AF_SECURITY   = 14;
    AF_KEY        = 15;
    AF_NETLINK    = 16;
    AF_ROUTE      = 16;
    AF_PACKET     = 17;
    AF_ASH        = 18;
    AF_ECONET     = 19;
    AF_ATMSVC     = 20;
    AF_RDS        = 21;
    AF_SNA        = 22;
    AF_IRDA       = 23;
    AF_PPPOX      = 24;
    AF_WANPIPE    = 25;
    AF_LLC        = 26;
    AF_IB         = 27;
    AF_MPLS       = 28;
    AF_CAN        = 29;
    AF_TIPC       = 30;
    AF_BLUETOOTH  = 31;
    AF_IUCV       = 32;
    AF_RXRPC      = 33;
    AF_ISDN       = 34;
    AF_PHONET     = 35;
    AF_IEEE802154 = 36;
    AF_CAIF       = 37;
    AF_ALG        = 38;
    AF_NFC        = 39;
    AF_VSOCK      = 40;
    AF_KCM        = 41;
    AF_QIPCRTR    = 42;
    AF_SMC        = 43;
    AF_XDP        = 44;
    AF_MCTP       = 45;
    AF_MAX        = 46;
}

enum SocketType {
    SOCK_STREAM    = 1;
    SOCK_DGRAM     = 2;
    SOCK_RAW       = 3;
    SOCK_RDM       = 4;
    SOCK_SEQPACKET = 5;
    SOCK_DCCP      = 6;
    SOCK_PACKET    = 10;
    SOCK_CLOEXEC   = 02000000;
    SOCK_NONBLOCK  = 00004000;
}

enum SocketProtocol {
    IPPROTO_IP       = 0;
    IPPROTO_ICMP     = 1;
    IPPROTO_IGMP     = 2;
    IPPROTO_IPIP     = 4;
    IPPROTO_TCP      = 6;
    IPPROTO_EGP      = 8;
    IPPROTO_PUP      = 12;
    IPPROTO_UDP      = 17;
    IPPROTO_IDP      = 22;
    IPPROTO_TP       = 29;
    IPPROTO_DCCP     = 33;
    IPPROTO_IPV6     = 41;
    IPPROTO_RSVP     = 46;
    IPPROTO_GRE      = 47;
    IPPROTO_ESP      = 50;
    IPPROTO_AH       = 51;
    IPPROTO_MTP      = 92;
    IPPROTO_BEETPH   = 94;
    IPPROTO_ENCAP    = 98;
    IPPROTO_PIM      = 103;
    IPPROTO_COMP     = 108;
    IPPROTO_L2TP     = 115;
    IPPROTO_SCTP     = 132;
    IPPROTO_UDPLITE  = 136;
    IPPROTO_MPLS     = 137;
    IPPROTO_ETHERNET = 143;
    IPPROTO_RAW      = 255;
    IPPROTO_SMC      = 256;
    IPPROTO_MPTCP    = 262;
    IPPROTO_MAX;
}

struct sockaddr {
    sa_family: u16;
    sa_data: CArray<u8>[14];
}

struct sockaddr_in {
    sin_family: u16;
    sin_port: u16;
    sin_addr: in_addr;
    sin_zero: CArray<u8>[8];
}

struct in_addr {
    a: u8;
    b: u8;
    c: u8;
    d: u8;
}

struct sockaddr_in6 {
    sin6_family: u16;
    sin6_port: u16;
    sin6_flowinfo: u32;
    sin6_addr: in6_addr;
    sin6_scope_id: u32;
}

struct in6_addr {
    a: u16;
    b: u16;
    c: u16;
    d: u16;
    e: u16;
    f: u16;
    g: u16;
    h: u16;
}

struct addrinfo {
    ai_flags: int;
    ai_family: SocketDomain;
    ai_socktype: SocketType;
    ai_protocol: SocketProtocol;
    ai_addrlen: u64;
    ai_addr: sockaddr*;
    ai_canonname: u8*;
    ai_next: addrinfo*;
}

int getaddrinfo(string node, string service, addrinfo* hints, addrinfo** res) #extern "c"
freeaddrinfo(addrinfo* res) #extern "c"

[flags]
enum SocketMessageFlags {
    None             = 0x00;
    MSG_OOB          = 0x01;
    MSG_PEEK         = 0x02;
    MSG_DONTROUTE    = 0x04;
    MSG_CTRUNC       = 0x08;
    MSG_PROXY        = 0x10;
    MSG_TRUNC        = 0x20;
    MSG_DONTWAIT     = 0x40;
    MSG_EOR          = 0x80;
    MSG_WAITALL      = 0x100;
    MSG_FIN          = 0x200;
    MSG_SYN          = 0x400;
    MSG_CONFIRM      = 0x800;
    MSG_RST          = 0x1000;
    MSG_ERRQUEUE     = 0x2000;
    MSG_NOSIGNAL     = 0x4000;
    MSG_MORE         = 0x8000;
    MSG_WAITFORONE   = 0x10000;
    MSG_BATCH        = 0x40000;
    MSG_SOCK_DEVMEM  = 0x2000000;
    MSG_ZEROCOPY     = 0x4000000;
    MSG_FASTOPEN     = 0x20000000;
    MSG_CMSG_CLOEXEC = 0x40000000;
}

struct msghdr {
    msg_name: void*;
    msg_namelen: u32;
    msg_iov: iovec*;
    msg_iovlen: u64;
    msg_control: void*;
    msg_controllen: u64;
    msg_flags: int;
}

struct iovec {
    iov_base: void*;
    iov_len: u64;
}

enum SocketShutdownHow {
    SHUT_RD   = 0;
    SHUT_WR   = 1;
    SHUT_RDWR = 2;
}

[flags]
enum CloneFlags : u64 {
    CLONE_VM             = 0x000000100;
    CLONE_FS             = 0x000000200;
    CLONE_FILES          = 0x000000400;
    CLONE_SIGHAND        = 0x000000800;
    CLONE_PIDFD          = 0x000001000;
    CLONE_PTRACE         = 0x000002000;
    CLONE_VFORK          = 0x000004000;
    CLONE_PARENT         = 0x000008000;
    CLONE_THREAD         = 0x000010000;
    CLONE_NEWNS          = 0x000020000;
    CLONE_SYSVSEM        = 0x000040000;
    CLONE_SETTLS         = 0x000080000;
    CLONE_PARENT_SETTID  = 0x000100000;
    CLONE_CHILD_CLEARTID = 0x000200000;
    CLONE_DETACHED       = 0x000400000;
    CLONE_UNTRACED       = 0x000800000;
    CLONE_CHILD_SETTID   = 0x001000000;
    CLONE_NEWCGROUP      = 0x002000000;
    CLONE_NEWUTS         = 0x004000000;
    CLONE_NEWIPC         = 0x008000000;
    CLONE_NEWUSER        = 0x010000000;
    CLONE_NEWPID         = 0x020000000;
    CLONE_NEWNET         = 0x040000000;
    CLONE_IO             = 0x008000000;
    CLONE_CLEAR_SIGHAND  = 0x100000000;
}

struct clone_args {
    flags: CloneFlags;
    pidfd: int*;
    child_tid: int*;
    parent_tid: int*;
    exit_signal: u64;
    stack: void*;
    stack_size: u64;
    tls: u64;
    set_tid: int*;
    set_tid_size: u64;
    cgroup: int*;
}

struct CloneArguments {
    command: string;
    pipes: int*;
    procedure: ThreadProcedure;
    arg: void*;
}

int __clone_handler() {
    read_pipe := 0; #const
    write_pipe := 1; #const

    pid: int;
    arguments_pointer: CloneArguments*;

    asm {
        out pid, edi;
        out arguments_pointer, rsi;
    }

    arguments := *arguments_pointer;

    // Return the pid to the child process
    if pid != 0 {
        if pid > 0 && arguments.pipes != null {
            close(arguments.pipes[write_pipe]);
        }
        return pid;
    }

    if arguments.procedure != null {
        arguments.procedure(arguments.arg);
    }
    else if !string_is_empty(arguments.command) {
        if arguments.pipes {
            close(arguments.pipes[read_pipe]);
            dup2(arguments.pipes[write_pipe], stdout);
        }

        exec_args: Array<u8*>[5];
        exec_args[0] = "sh".data;
        exec_args[1] = "-c".data;
        exec_args[2] = "--".data;
        exec_args[3] = arguments.command.data;
        exec_args[4] = null;
        execve("/bin/sh".data, exec_args.data, __environment_variables_pointer);
    }

    exit(0);
    return 0;
}

int pthread_create(u64* thread, pthread_attr_t* attr, ThreadProcedure start_routine, void* arg) #extern "c"
struct pthread_attr_t {}

u8* setlocale(s32 category, u8* locale) #extern "c"

struct Itimerval {
    it_interval: Timeval;
    it_value: Timeval;
}

struct Itimerspec {
    it_interval: Timespec;
    it_value: Timespec;
}

struct Utsname {
    sysname: CArray<u8>[65];
    nodename: CArray<u8>[65];
    release: CArray<u8>[65];
    version: CArray<u8>[65];
    machine: CArray<u8>[65];
    domainname: CArray<u8>[65];
}

struct Sembuf {
    sem_num: u16;
    sem_op: s16;
    sem_flg: s16;
}

struct Timezone {
    tz_minuteswest: int;
    tz_dsttime: int;
}

struct Rlimit {
    rlim_cur: u64;
    rlim_max: u64;
}

struct Rusage {
    ru_utime: Timeval;
    ru_stime: Timeval;
    ru_maxrss: s64;
    ru_ixrss: s64;
    ru_idrss: s64;
    ru_isrss: s64;
    ru_minflt: s64;
    ru_majflt: s64;
    ru_nswap: s64;
    ru_inblock: s64;
    ru_oublock: s64;
    ru_msgsnd: s64;
    ru_msgrcv: s64;
    ru_nsignals: s64;
    ru_nvcsw: s64;
    ru_nivcsw: s64;
}

struct Sysinfo {
    uptime: s64;
    loads: CArray<u64>[3];
    totalram: u64;
    freeram: u64;
    sharedram: u64;
    bufferram: u64;
    totalswap: u64;
    freeswap: u64;
    procs: u16;
    pad: u16;
    totalhigh: u64;
    freehigh: u64;
    mem_unit: u32;
}

struct Tms {
    tms_utime: s64;
    tms_stime: s64;
    tms_cutime: s64;
    tms_cstime: s64;
}

struct Utimbuf {
    actime: s64;
    modtime: s64;
}

struct Statfs {
    f_type: s64;
    f_bsize: s64;
    f_blocks: u64;
    f_bfree: u64;
    f_bavail: u64;
    f_files: u64;
    f_ffree: u64;
    f_fsid: CArray<int>[2];
    f_namelen: s64;
    f_frsize: s64;
    f_flags: s64;
    f_spare: CArray<s64>[4];
}

struct SchedParam {
    sched_priority: int;
}

// On x86-64, struct epoll_event is packed (12 bytes): u32 events + 8-byte data union
struct EpollEvent {
    events: u32;
    data: CArray<u32>[2];
}

struct Mmsghdr {
    msg_hdr: msghdr;
    msg_len: u32;
}

struct StatxTimestamp {
    tv_sec: s64;
    tv_nsec: u32;
    __reserved: s32;
}

struct Statx {
    stx_mask: u32;
    stx_blksize: u32;
    stx_attributes: u64;
    stx_nlink: u32;
    stx_uid: u32;
    stx_gid: u32;
    stx_mode: u16;
    __spare0: CArray<u16>[1];
    stx_ino: u64;
    stx_size: u64;
    stx_blocks: u64;
    stx_attributes_mask: u64;
    stx_atime: StatxTimestamp;
    stx_btime: StatxTimestamp;
    stx_ctime: StatxTimestamp;
    stx_mtime: StatxTimestamp;
    stx_rdev_major: u32;
    stx_rdev_minor: u32;
    stx_dev_major: u32;
    stx_dev_minor: u32;
    stx_mnt_id: u64;
    stx_dio_mem_align: u32;
    stx_dio_offset_align: u32;
    stx_subvol: u64;
    stx_atomic_write_unit_min: u32;
    stx_atomic_write_unit_max: u32;
    stx_atomic_write_segments_max: u32;
    stx_dio_read_offset_align: u32;
    stx_atomic_write_unit_max_opt: u32;
    __spare2: CArray<u32>[1];
    __spare3: CArray<u64>[8];
}

struct OpenHow {
    flags: u64;
    mode: u64;
    resolve: u64;
}
