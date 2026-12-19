#if defined(_WIN32)
#include "ccred.h"
#include <windows.h>
#include <wincred.h>
#include <stdlib.h>
#include <string.h>

static wchar_t *ccred_wide(const char *s) {
    int n = MultiByteToWideChar(CP_UTF8, 0, s, -1, NULL, 0);
    if (n <= 0) return NULL;
    wchar_t *w = (wchar_t *)malloc((size_t)n * sizeof(wchar_t));
    if (!w) return NULL;
    MultiByteToWideChar(CP_UTF8, 0, s, -1, w, n);
    return w;
}

int ccred_write(const char *target, const char *secret) {
    size_t n = strlen(secret);
    if (n > CRED_MAX_CREDENTIAL_BLOB_SIZE) return ERROR_INVALID_DATA;
    wchar_t *wtarget = ccred_wide(target);
    if (!wtarget) return ERROR_INVALID_DATA;
    CREDENTIALW cred;
    ZeroMemory(&cred, sizeof(cred));
    cred.Type = CRED_TYPE_GENERIC;
    cred.TargetName = wtarget;
    cred.Persist = CRED_PERSIST_LOCAL_MACHINE;
    cred.CredentialBlobSize = (DWORD)n;
    cred.CredentialBlob = (LPBYTE)secret;
    BOOL ok = CredWriteW(&cred, 0);
    DWORD err = ok ? 0 : GetLastError();
    free(wtarget);
    return (int)err;
}

int ccred_read(const char *target, char **out_secret) {
    *out_secret = NULL;
    wchar_t *wtarget = ccred_wide(target);
    if (!wtarget) return ERROR_INVALID_DATA;
    PCREDENTIALW cred = NULL;
    if (!CredReadW(wtarget, CRED_TYPE_GENERIC, 0, &cred)) {
        DWORD err = GetLastError();
        free(wtarget);
        return (int)err;
    }
    free(wtarget);
    DWORD n = cred->CredentialBlobSize;
    char *s = (char *)malloc((size_t)n + 1);
    if (!s) {
        CredFree(cred);
        return ERROR_NOT_ENOUGH_MEMORY;
    }
    memcpy(s, cred->CredentialBlob, n);
    s[n] = 0;
    CredFree(cred);
    *out_secret = s;
    return 0;
}

int ccred_delete(const char *target) {
    wchar_t *wtarget = ccred_wide(target);
    if (!wtarget) return ERROR_INVALID_DATA;
    BOOL ok = CredDeleteW(wtarget, CRED_TYPE_GENERIC, 0);
    DWORD err = ok ? 0 : GetLastError();
    free(wtarget);
    return (int)err;
}

void ccred_free(void *p) { free(p); }
#endif
