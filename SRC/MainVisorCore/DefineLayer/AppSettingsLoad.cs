using System;
using System.IO;
using Microsoft.Extensions.Configuration;
using Serilog;

namespace MainVisorCore.DefineLayer;

/// <summary>
///  アプリケーション設定の読み込みとログ設定を行うクラス
/// </summary>
///  <remarks>
///  このクラスは、アプリケーションの設定を読み込みます。
/// ここで読み込む設定値は、アプリケーションの再起動が必要な領域を記述します。
/// アプリケーションを再起動せずに変更可能な要素は <see cref="MainVisorCore.RuntimeLayer.VisorCoreRuntime"/> で管理されます。
/// </remarks> 
/// <seealso cref="appsettings.json"/>
public static class AppSettingsLoad
{
    #region  Configuration Properties
    public static string AppName { get; private set; } = string.Empty;
    public static string LogOutputPath { get; private set; } = string.Empty;
    #endregion // Configuration Properties

    public static UiEventQueueSettings LoadUiEventQueueSettings()
    {
        var configuration = LoadConfiguration("appsettings.json");
        var queueConfiguration = configuration.GetSection("UiEventQueue");

        return new UiEventQueueSettings(
            ReadQueueCapacity(queueConfiguration["HighCapacity"], nameof(UiEventQueueSettings.HighCapacity)),
            ReadQueueCapacity(queueConfiguration["MiddleCapacity"], nameof(UiEventQueueSettings.MiddleCapacity)),
            ReadQueueCapacity(queueConfiguration["LowCapacity"], nameof(UiEventQueueSettings.LowCapacity)));
    }

    /// <summary>
    /// 指定された構成ファイル名からアプリケーションの構成を読み込みます。
    /// </summary>
    /// <param name="configFileName"></param>
    /// <returns></returns>
    /// <exception cref="FileNotFoundException"></exception>
    public static IConfiguration LoadConfiguration(string configFileName)
    {
        var configFilePath = Path.Combine(AppContext.BaseDirectory, configFileName);

        if (!File.Exists(configFilePath))
        {
            throw new FileNotFoundException($"Configuration file was not found: {configFileName}", configFilePath);
        }

        var configurationBuilder = new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile(configFileName, optional: false, reloadOnChange: false);

        return configurationBuilder.Build();
    }

    private static string ResolveSettingValue(string? value, string fallback)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return fallback;
        }

        return value.Replace("${workspaceFolderBasename}", fallback, StringComparison.OrdinalIgnoreCase);
    }

    private static int ReadQueueCapacity(string? value, string settingName)
    {
        if (value is null)
        {
            return 3000;
        }

        if (!int.TryParse(value, out var capacity) || capacity <= 0)
        {
            throw new InvalidOperationException(
                $"UiEventQueue:{settingName} must be a positive integer.");
        }

        return capacity;
    }

    #region Logging Configuration
    /// <summary>
    /// アプリケーションのログ設定を構成します。
    /// </summary>
    public static void ConfigureLogging()
    {
        var configuration = LoadConfiguration("appsettings.json");
        var applicationConfiguration = configuration.GetSection("AppSettings");
        var workspaceName = new DirectoryInfo(Environment.CurrentDirectory).Name;
        AppName = ResolveSettingValue(
            applicationConfiguration["AppName"],
            workspaceName);

        var logFileTemplate = applicationConfiguration["LogDirectory"]
            ?? throw new InvalidOperationException("AppSettings:LogDirectory is required.");

        logFileTemplate = logFileTemplate
            .Replace("${workspaceFolderBasename}", AppName, StringComparison.OrdinalIgnoreCase)
            .Replace("YYYYMMDD", DateTime.Now.ToString("yyyyMMdd"), StringComparison.OrdinalIgnoreCase)
            .Replace("YYYY-MM-DD", DateTime.Now.ToString("yyyy-MM-dd"), StringComparison.OrdinalIgnoreCase);
        logFileTemplate = Environment.ExpandEnvironmentVariables(logFileTemplate);

        if (!Path.IsPathRooted(logFileTemplate))
        {
            logFileTemplate = Path.Combine(AppContext.BaseDirectory, logFileTemplate);
        }

        LogOutputPath = logFileTemplate;
        var logDirectory = Path.GetDirectoryName(LogOutputPath);


        if (!string.IsNullOrWhiteSpace(logDirectory))
        {
            if (!Directory.Exists(logDirectory))
            {
                Directory.CreateDirectory(logDirectory);
            }
        }

        Log.Logger = new LoggerConfiguration()
            .MinimumLevel.Information()
            .Enrich.WithProperty("Application", AppName)
            .WriteTo.File(
                LogOutputPath,
                shared: true,
                outputTemplate: "[{Level:u3}] {Timestamp:yyyy/MM/dd HH:mm:ss.fffzzz} {Message:lj}{NewLine}{Exception}")
            .CreateLogger();
    }
    #endregion // Logging Configuration



}