using BotSharp.Abstraction.Plugins;
using BotSharp.Abstraction.Routing;
using BotSharp.Abstraction.Settings;
using BotSharp.Plugin.IntentSlotDemo.Providers;
using BotSharp.Plugin.IntentSlotDemo.Routers;
using BotSharp.Plugin.IntentSlotDemo.Handlers;
using BotSharp.Plugin.IntentSlotDemo.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using System.Collections.Generic;

namespace BotSharp.Plugin.IntentSlotDemo;

public class IntentSlotDemoPlugin : IBotSharpPlugin
{
    public string Id => "intent-slot-demo";
    public string Name => "Intent Recognition & Slot Filling Demo";
    public string Description => "A demo plugin showcasing intent recognition and slot filling with BotSharp";
    public string Assembly => GetType().Assembly.GetName().Name;
    
    public void RegisterDI(IServiceCollection services, IConfiguration config)
    {
        // 注册HTTP客户端用于豆包API
        services.AddHttpClient<DoubaoProvider>();
        
        // 注册豆包LLM Provider
        services.AddScoped<DoubaoProvider>();
        
        // 注册路由处理器
        services.AddScoped<IRoutingHandler, PizzaOrderRoutingHandler>();
        services.AddScoped<IRoutingHandler, RestaurantBookingRoutingHandler>();
        services.AddScoped<IRoutingHandler, WeatherQueryRoutingHandler>();
        
        // 注册对话状态管理器（使用持久化版本）
        services.AddScoped<Services.IExtendedConversationStateManager, Services.PersistentConversationStateManager>();
        services.AddScoped<Services.IConversationStateManager>(provider => provider.GetRequiredService<Services.IExtendedConversationStateManager>());
        
        // 注册槽位提取服务
        services.AddScoped<ISlotFillingService, SlotFillingService>();
        
        // 注册意图路由服务
        services.AddScoped<BotSharp.Plugin.IntentSlotDemo.IIntentRoutingService, BotSharp.Plugin.IntentSlotDemo.Routers.IntentRoutingService>();
    }
}

// 路由处理器接口
public interface IRoutingHandler
{
    string Name { get; }
    string Description { get; }
    Task<RoleDialogModel> Handle(Abstraction.Routing.IRoutingService routing, FunctionCallFromLlm inst);
}

// 槽位提取服务接口
public interface ISlotFillingService
{
    Task<SlotFillingResult> ExtractSlots(string agentId, string userMessage, Dictionary<string, object> currentStates);
    Task<bool> ValidateSlots(string agentId, Dictionary<string, object> slots);
    Task<string> GenerateFollowUpQuestion(string agentId, Dictionary<string, object> missingSlots);
}

// 意图路由服务接口
public interface IIntentRoutingService
{
    Task<RoleDialogModel> RouteToAgent(string conversationId, string userMessage, string currentAgentId);
    Task<IntentClassification> AnalyzeIntent(string userMessage);
    Task<RoleDialogModel> HandleSlotFilling(string conversationId, string userMessage, string agentId);
}

public class SlotFillingResult
{
    public Dictionary<string, object> ExtractedSlots { get; set; } = new();
    public List<string> MissingSlots { get; set; } = new();
    public bool IsComplete { get; set; }
    public string FollowUpQuestion { get; set; } = "";
}

public class RoleDialogModel
{
    public string Role { get; set; }
    public string Content { get; set; }
    public string CurrentAgentId { get; set; }
    public string FunctionName { get; set; }
    
    public RoleDialogModel(string role, string content)
    {
        Role = role;
        Content = content;
    }
    
    public RoleDialogModel()
    {
        Role = "";
        Content = "";
    }
}

public class FunctionCallFromLlm
{
    public string Function { get; set; } = "";
    public Dictionary<string, object> Arguments { get; set; } = new();
}

public class IntentClassification
{
    public string IntentType { get; set; } = "";
    public double Confidence { get; set; }
    
    public IntentClassification(string intentType, double confidence)
    {
        IntentType = intentType;
        Confidence = confidence;
    }
}

public class ConversationHistoryItem
{
    public string Role { get; set; } = "";
    public string Content { get; set; } = "";
    public string AgentId { get; set; } = "";
    public DateTime Timestamp { get; set; } = DateTime.Now;
}