using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using BotSharp.Plugin.IntentSlotDemo;
using BotSharp.Plugin.IntentSlotDemo.Services;
using BotSharp.Plugin.IntentSlotDemo.Examples;
using Microsoft.Extensions.Configuration;
using System;

namespace BotSharp.Plugin.IntentSlotDemo;

public class Program
{
    public static async Task Main(string[] args)
    {
        // 配置依赖注入
        var services = new ServiceCollection();
        
        // 配置日志
        services.AddLogging(builder =>
        {
            builder.AddConsole();
            builder.SetMinimumLevel(LogLevel.Information);
        });

        // 注册HTTP客户端
        services.AddHttpClient();
        
        // 注册内存缓存
        services.AddMemoryCache();

        // 注册插件服务
        var plugin = new IntentSlotDemoPlugin();
        var configuration = new ConfigurationBuilder()
            .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
            .AddEnvironmentVariables()
            .Build();
        
        plugin.RegisterDI(services, configuration);

        // 注册演示程序
        services.AddTransient<InteractiveDemo>();

        var serviceProvider = services.BuildServiceProvider();

        // 运行演示
        var demo = serviceProvider.GetRequiredService<InteractiveDemo>();
        await demo.RunInteractiveDemo();
    }
}