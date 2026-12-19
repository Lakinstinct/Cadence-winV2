#ifndef CADENCE_CRED_H
#define CADENCE_CRED_H
#if defined(_WIN32)
/* Windows Credential Manager, generic credentials, current user. This is the Windows twin of the Mac's Keychain
 * for Cadence: one named secret, kept by the OS, readable only by this user's processes. All strings are UTF-8
 * and converted to wide characters inside. Every function returns 0 on success or the Win32 error code. */
int ccred_write(const char *target, const char *secret);
/* On success *out_secret is a malloc'd, NUL-terminated UTF-8 string the caller releases with ccred_free. */
int ccred_read(const char *target, char **out_secret);
int ccred_delete(const char *target);
void ccred_free(void *p);
#endif
#endif
