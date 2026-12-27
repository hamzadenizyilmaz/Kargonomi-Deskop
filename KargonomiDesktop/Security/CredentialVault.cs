using System.Security.Cryptography;
using KargonomiDesktop.Abstractions;
using KargonomiDesktop.DTOs;
using KargonomiDesktop.Errors;
using KargonomiDesktop.Storage;

namespace KargonomiDesktop.Security;

public sealed class CredentialVault(AppPaths paths) : ICredentialVault
{
    private readonly Lock _lock = new();

    public CredentialState State
    {
        get
        {
            try
            {
                Read();
                return CredentialState.Stored;
            }
            catch (AppException error)
            {
                return error.Code == ErrorCodes.ApiKeyMissing ? CredentialState.Missing : CredentialState.Unreadable;
            }
        }
    }

    public string Read()
    {
        lock (_lock)
        {
            if (!File.Exists(paths.ApiKeyFile))
                throw new AppException(ErrorCodes.ApiKeyMissing);
            try
            {
                return DataProtector.Unprotect(File.ReadAllBytes(paths.ApiKeyFile));
            }
            catch (Exception error) when (error is CryptographicException || AtomicFile.IsIoFailure(error))
            {
                throw new AppException(ErrorCodes.ApiKeyUnreadable, error);
            }
        }
    }

    public void Store(string apiKey)
    {
        lock (_lock)
        {
            try
            {
                AtomicFile.Write(paths.ApiKeyFile, DataProtector.Protect(apiKey));
            }
            catch (Exception error) when (error is CryptographicException || AtomicFile.IsIoFailure(error))
            {
                throw new AppException(ErrorCodes.ApiKeyStoreFailed, error);
            }
        }
    }

    public void Clear()
    {
        lock (_lock)
        {
            try
            {
                File.Delete(paths.ApiKeyFile);
            }
            catch (Exception error) when (AtomicFile.IsIoFailure(error))
            {
                throw new AppException(ErrorCodes.ApiKeyStoreFailed, error);
            }
        }
    }
}
