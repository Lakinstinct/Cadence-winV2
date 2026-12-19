#ifndef CADENCE_SHIM_H
#define CADENCE_SHIM_H
#if !defined(_WIN32)
#include <spawn.h>
/// Glibc declares posix_spawn_file_actions_addchdir_np only under _GNU_SOURCE, which the Swift Glibc module does
/// not set. This wrapper is compiled with it set. Linux only; Apple platforms have the unsuffixed function.
int cadence_spawn_addchdir(posix_spawn_file_actions_t *actions, const char *path);
#endif
#endif
