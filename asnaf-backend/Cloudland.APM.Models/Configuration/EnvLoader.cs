using System;
using System.IO;

namespace Cloudland.APM.Models.Configuration;

public static class EnvLoader
{
    private static bool _loaded = false;
    private static readonly object _lock = new();

    public static void Load(string? explicitPath = null)
    {
        if (_loaded) return;

        lock (_lock)
        {
            if (_loaded) return;

            string? envPath = explicitPath;

            if (string.IsNullOrEmpty(envPath))
            {
                // Search upward starting from CurrentDirectory
                envPath = FindEnvFile(Directory.GetCurrentDirectory());

                // If not found, search upward starting from BaseDirectory
                if (string.IsNullOrEmpty(envPath))
                {
                    envPath = FindEnvFile(AppContext.BaseDirectory);
                }
            }

            if (!string.IsNullOrEmpty(envPath) && File.Exists(envPath))
            {
                Console.WriteLine($"[INFO] EnvLoader: Successfully loaded environment from: {envPath}");
                foreach (var line in File.ReadAllLines(envPath))
                {
                    var trimmed = line.Trim();
                    if (string.IsNullOrWhiteSpace(trimmed) || trimmed.StartsWith('#'))
                        continue;

                    var equalsIndex = trimmed.IndexOf('=');
                    if (equalsIndex <= 0) continue;

                    var key = trimmed[..equalsIndex].Trim();
                    var val = trimmed[(equalsIndex + 1)..].Trim();

                    // Strip surrounding quotes
                    if ((val.StartsWith('"') && val.EndsWith('"')) || 
                        (val.StartsWith('\'') && val.EndsWith('\'')))
                    {
                        val = val[1..^1];
                    }

                    // Set standard environment variable
                    Environment.SetEnvironmentVariable(key, val);

                    // Map ASP.NET Core conventions
                    if (key.Contains("__"))
                    {
                        Environment.SetEnvironmentVariable(key.Replace("__", ":"), val);
                    }
                    else if (key.Contains(':'))
                    {
                        Environment.SetEnvironmentVariable(key.Replace(":", "__"), val);
                    }
                }
                _loaded = true;
            }
            else
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine($"[CRITICAL] EnvLoader: No .env file found in search paths starting from '{Directory.GetCurrentDirectory()}' and '{AppContext.BaseDirectory}'.");
                Console.ResetColor();
                throw new FileNotFoundException($"[CRITICAL] EnvLoader: .env file is required but was not found. Searched from '{Directory.GetCurrentDirectory()}' and '{AppContext.BaseDirectory}'.");
            }
        }
    }

    private static string? FindEnvFile(string startDirectory)
    {
        try
        {
            var candidate = Path.Combine(startDirectory, ".env");
            if (File.Exists(candidate))
            {
                return candidate;
            }
        }
        catch
        {
            // Ignore access errors during search
        }
        return null;
    }
}

