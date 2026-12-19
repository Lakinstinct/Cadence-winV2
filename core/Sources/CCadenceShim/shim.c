#if !defined(_WIN32)
#define _GNU_SOURCE
#include <spawn.h>
#include "cadence_shim.h"

int cadence_spawn_addchdir(posix_spawn_file_actions_t *actions, const char *path) {
    return posix_spawn_file_actions_addchdir_np(actions, path);
}
#endif
