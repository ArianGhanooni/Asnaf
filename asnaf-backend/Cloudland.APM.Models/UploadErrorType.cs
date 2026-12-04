namespace Cloudland.APM.Models;

public enum UploadErrorType
{
    None,
    UserNotFound,
    InvalidFile,
    FileTooLarge,
    InvalidFileType,
    FileSystemError,
    FusionAuthError,
    SystemError
}

