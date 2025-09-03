using System;
using System.IO;
using Microsoft.Maui.Storage;

namespace Sakhi_Collection.Helpers
{
    public static class FilePathHelper
    {
        public static string GetExportFilePath(string fileName, string fileTypeFolder)
        {
#if WINDOWS
            // Windows वर: C:\Sakhi Collection\<fileTypeFolder>\fileName
            string mainFolder = @"C:\Sakhi Collection";
            if (!Directory.Exists(mainFolder))
                Directory.CreateDirectory(mainFolder);

            string typeFolder = Path.Combine(mainFolder, fileTypeFolder);
            if (!Directory.Exists(typeFolder))
                Directory.CreateDirectory(typeFolder);

            return Path.Combine(typeFolder, fileName);
#else
             //On Mobile : AppDataDirectory/Sakhi Collection/<fileTypeFolder>/fileName
            
            string mainFolder = Path.Combine(FileSystem.AppDataDirectory, "Sakhi Collection");
            if (!Directory.Exists(mainFolder))
                Directory.CreateDirectory(mainFolder);

            string typeFolder = Path.Combine(mainFolder, fileTypeFolder);
            if (!Directory.Exists(typeFolder))
                Directory.CreateDirectory(typeFolder);

            return Path.Combine(typeFolder, fileName);
#endif
        }
    }
}
