using System;
using MainVisorCore;
using Serilog;

internal static class Startup
{
    [STAThread]
    private static void Main(string[] args)
    {

        try
        {
            // Configを取得 DefineLayerより
            var uiEventQueueSettings = MainVisorCore.DefineLayer.AppSettingsLoad.LoadUiEventQueueSettings();
            MainVisorCore.DefineLayer.AppSettingsLoad.ConfigureLogging();
            // VisorCoreRuntimeを作成し、各タスクを開始
            var visorCoreRuntime = new MainVisorCore.RuntimeLayer.VisorCoreRuntime(uiEventQueueSettings);

            /// 【0】アプリケーションの開始をログに記録
            visorCoreRuntime.Mailbox.Information(
                "Application",
                MainVisorCore.DefineLayer.CoreMailboxLogLevel.Information,
                "Application starting");

            /// 【1】Engineモジュールの開始
            var engineModule = MainVisorCore.DefineLayer.ModuleLoader.LoadModule<MainVisorCore.RuntimeLayer.IEngineModule>("Engine");
            engineModule.Start(visorCoreRuntime.Mailbox, visorCoreRuntime.UiEventProducer);

            /// 【2】UIモジュールの開始
            var uiModule = MainVisorCore.DefineLayer.ModuleLoader.LoadModule<MainVisorCore.RuntimeLayer.IUiModule>("UI");
            uiModule.Start(args, visorCoreRuntime.Mailbox, visorCoreRuntime.UiEventConsumer);

            /** ----------------------------------------
            || この間、恒常状態としてタスクを開始　||
            ---------------------------------------- **/

            /// 【3】アプリケーションの終了をログに記録
            visorCoreRuntime.Mailbox.Information(
                "Application",
                MainVisorCore.DefineLayer.CoreMailboxLogLevel.Information,
                "Application stopped");
        }
        catch (Exception exception)
        {
            Console.WriteLine(exception);
            Console.WriteLine("Application stopped because of an unhandled exception");
        }


    }
}
